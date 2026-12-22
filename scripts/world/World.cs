using Godot;
using System.Collections.Generic;
using System.Linq;

public partial class World : Node2D
{
    private const string IndustrialLevelScenePath = "res://scenes/world/levels/TileLevelIndustrial.tscn";

    [Export] public PackedScene? ReturnScene;
    [Export] public float RestartDelaySeconds = 0.75f;
    [Export] public float FallRespawnThreshold = 500.0f;
    [Export] public int MissionMaterialTarget = 4;

    public PlayerController Player { get; private set; } = null!;

    public Hud HudLayer { get; private set; } = null!;

    public ExtractionZone ExtractionZone { get; private set; } = null!;

    public TileLevelIndustrial ActiveLevel { get; private set; } = null!;

    public Dictionary<MineralType, int> CollectedMinerals { get; } = new();

    private GameState _gameState = null!;
    private MissionRunData _mission = null!;
    private float _deathTimer;

    private bool _restartReady;

    private bool _missionComplete;
    private bool _abortPending;

    private Vector2 _respawnPosition;

    public override void _Ready()
    {
        _gameState = GetNode<GameState>("/root/GameState");
        _mission = _gameState.ActiveMission ?? MissionRunData.CreateFallback();
        Player = GetNode<PlayerController>("Player");
        HudLayer = GetNode<Hud>("Hud");
        ActiveLevel = GD.Load<PackedScene>(IndustrialLevelScenePath).Instantiate<TileLevelIndustrial>();
        GetNode("LevelRoot").AddChild(ActiveLevel);
        ExtractionZone = ActiveLevel.GetExtractionZone();
        _respawnPosition = Player.GlobalPosition;

        Player.SetLoadout(_gameState.Loadout());
        Player.ResolvedEffects.LaunchHeightBonus += 16f * _gameState.Data.OllieLevel;
        Player.LandedTricks += count => HudLayer.Notify($"Clean landing   ×{count}", 0.8f);
        Player.ApplyHullUpgrade(_gameState.Data.HullLevel);
        Player.GravityScale = _mission.GravityScale;
        MissionMaterialTarget = _mission.MaterialTarget;
        ApplyMissionModifiers();
        _mission.MaterialTarget = MissionMaterialTarget;
        ActiveLevel.ApplyMission(_mission);

        foreach (var mineral in System.Enum.GetValues<MineralType>())
        {
            CollectedMinerals[mineral] = 0;
        }

        UpdateExtractionState();
        Modulate = new Color(1, 1, 1, 0);
        var view = new MissionView3D();
        AddChild(view);
        view.Initialize(this, _mission);
    }

    private bool _inventoryOpen, _closedInventory;

    public override void _Input(InputEvent e)
    {
        if (_inventoryOpen || _abortPending || Player.IsDead || _missionComplete ||
            e is not InputEventKey { Pressed: true, Echo: false, Keycode: Key.I }) return;
        GetViewport().SetInputAsHandled();
        _inventoryOpen = true;
        SetSimulationEnabled(false);
        var screen = new InventoryScreen { Name = "Loadout" };
        HudLayer.AddChild(screen);
        screen.Open(_gameState, Player.Loadout, () =>
        {
            _inventoryOpen = false;
            _closedInventory = true;
            SetSimulationEnabled(true);
        });
    }

    public override void _Process(double delta)
    {
        if (_inventoryOpen || _closedInventory) { _closedInventory = false; return; }
        HudLayer.UpdatePlayerState(Player);

        if (!Player.IsDead && !_missionComplete && Input.IsActionJustPressed("ui_cancel"))
        {
            _abortPending = !_abortPending;
            SetSimulationEnabled(!_abortPending);
        }
        if (_abortPending)
        {
            HudLayer.ShowPausePrompt();
            if (Input.IsActionJustPressed("ui_accept")) ReturnToTerminal(false);
            return;
        }

        if (!Player.IsDead && !_missionComplete && Player.GlobalPosition.Y > ActiveLevel.FallLimit(Player.Position, FallRespawnThreshold))
        {
            RespawnAtLastTile();
            return;
        }

        if (_missionComplete)
        {
            if (Input.IsActionJustPressed("ui_accept"))
            {
                ReturnToTerminal(true);
                return;
            }

            return;
        }

        if (Player.IsDead)
        {
            if (_restartReady == false)
            {
                _deathTimer += (float)delta;
                if (_deathTimer >= RestartDelaySeconds)
                {
                    _restartReady = true;
                }
            }

            if (_restartReady && Input.IsActionJustPressed("ui_accept"))
            {
                ReturnToTerminal(false);
                return;
            }
        }
        else
        {
            _deathTimer = 0.0f;
            _restartReady = false;
        }
    }

    public bool IsRestartReady()
    {
        return _restartReady;
    }

    public bool IsMissionComplete()
    {
        return _missionComplete;
    }

    public bool CanExtract()
    {
        return GetTotalCollectedMinerals() >= MissionMaterialTarget;
    }

    public int ScrapCollected { get; private set; }

    public void EnemyDefeated(EnemyBase enemy)
    {
        if (_missionComplete || Player.IsDead || _gameState.ActiveMission == null) return;
        LootPickup.Spawn(ActiveLevel, enemy.GlobalPosition, Player, LootPickupType.Scrap, MineralType.Cinder,
            enemy.Tagged > 0 || GD.Randf() < Player.Stats["extra_scrap"] ? 2 : 1);
        Player.SpreadSpores(enemy);
        var reward = _gameState.DropEquipment(_mission.DifficultyTier);
        if (reward.Length > 0) HudLayer.Notify(reward);
    }

    public void CollectMineral(MineralType mineral, int amount)
    {
        if (_missionComplete || Player.IsDead) return;
        CollectedMinerals[mineral] = CollectedMinerals.GetValueOrDefault(mineral) + amount;
        UpdateExtractionState();
    }

    public void CollectScrap(int amount)
    {
        if (_missionComplete || Player.IsDead) return;
        ScrapCollected += amount;
    }

    public int GetTotalCollectedMinerals()
    {
        return CollectedMinerals.Values.Sum();
    }

    public string GetCollectedMineralSummary()
    {
        var collected = CollectedMinerals
            .Where(entry => entry.Value > 0)
            .Select(entry => $"{entry.Key}:{entry.Value}")
            .ToList();

        return collected.Count > 0 ? string.Join(" ", collected) : "None";
    }

    public void TryCompleteMission()
    {
        if (_missionComplete || Player.IsDead || CanExtract() == false)
        {
            return;
        }

        _missionComplete = true;
        _gameState.CompleteActiveMission(CollectedMinerals, ScrapCollected);
        Callable.From(() => SetSimulationEnabled(false)).CallDeferred();
    }

    private void SetSimulationEnabled(bool enabled)
    {
        var mode = enabled ? ProcessModeEnum.Inherit : ProcessModeEnum.Disabled;
        Player.ProcessMode = mode;
        ActiveLevel.ProcessMode = mode;
    }

    public string GetMissionTitle()
    {
        return _mission.MissionTitle;
    }

    public string GetMissionThemeLabel()
    {
        return _mission.ThemeLabel;
    }

    public int GetMissionDifficulty()
    {
        return _mission.DifficultyTier;
    }

    public string GetMissionModifierSummary()
    {
        return _mission.GetModifierSummary();
    }

    private void UpdateExtractionState()
    {
        ExtractionZone?.SetActive(CanExtract());
    }

    private void ApplyMissionModifiers()
    {
        foreach (var modifier in _mission.Modifiers)
        {
            switch (modifier)
            {
                case MissionModifierType.RichVeins:
                    MissionMaterialTarget = Mathf.Max(2, MissionMaterialTarget - 1);
                    break;
                case MissionModifierType.SignalInterference:
                    RestartDelaySeconds = 1.0f;
                    break;
                case MissionModifierType.UnstableRails:
                    Player.BalanceNoiseMagnitude *= 1.3f;
                    break;
            }
        }
    }

    private void ReturnToTerminal(bool missionSucceeded)
    {
        if (!missionSucceeded)
        {
            _gameState.FailActiveMission();
        }

        var targetScene = ReturnScene ?? GD.Load<PackedScene>("res://scenes/ui/MissionResults.tscn");
        GetTree().ChangeSceneToPacked(targetScene);
    }

    private void RespawnAtLastTile()
    {
        Player.ResetTransientState();
        Player.Velocity = Vector2.Zero;
        Player.GlobalPosition = _respawnPosition;
        HudLayer.ShowRespawnMessage();
    }

    public void SetRespawnPoint(Vector2 position)
    {
        _respawnPosition = position;
    }
}
