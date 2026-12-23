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

    // Pickups are finite. Losing cargo must not erase progress toward the collection quota.
    private int _mineralsFound;

    private bool _missionComplete;
    private bool _guardianDown;
    public int Defeated { get; private set; }
    public float Remaining { get; private set; }
    public bool TimedOut { get; private set; }
    public RideEvents Events { get; private set; } = null!;
    public string EventStatus() => Events.Status;
    public int SegmentIndex => Mathf.Clamp((int)(Player.Position.X / MissionRoute.Width), 0, _mission.Route.Segments.Count-1);
    public string Objective()
    {
        if (TimedOut) return "Time expired";
        var goal = _mission.Goal;
        string clock = MissionRoute.Timed(goal) ? $"  {TimeSpanText(Remaining)}" : "";
        if (CanExtract()) return "Reach extraction" + clock;
        string quota = "";
        if (MissionRoute.NeedsKills(goal) && Defeated < MissionRoute.Quota(_mission.DifficultyTier))
            quota = $"Defeats {Defeated}/{MissionRoute.Quota(_mission.DifficultyTier)}";
        if (MissionRoute.NeedsCargo(goal) && _mineralsFound < MissionMaterialTarget)
            quota += $" Found {_mineralsFound}/{MissionMaterialTarget} minerals";
        if (quota.Length > 0) return quota + clock;
        if (_mission.HasBoss && ActiveLevel.Boss is { } boss && IsInstanceValid(boss))
            return $"{(boss.IsCrown ? "Crown of Rust" : boss.IsWarden ? "Warden" : "Sentinel")}   {boss.CurrentHealth}/{boss.MaxHealth} HP";
        return $"Found {_mineralsFound}/{MissionMaterialTarget} minerals";
    }
    private static string TimeSpanText(float seconds) => $"{Mathf.CeilToInt(seconds)/60}:{Mathf.CeilToInt(seconds)%60:00}";
    public string ProgressText()
    {
        var route = _mission.Route;
        return $"{MissionRoute.Regions[(int)route.Segments[SegmentIndex].Zone].Name}   {SegmentIndex+1}/{route.Segments.Count}   •   {Objective()}";
    }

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

        Player.ConfigureRider(_gameState.Loadout(), _gameState.Data, Mathf.Max(1, _mission.Power));
        Player.LandedTricks += count => HudLayer.Notify($"Clean landing   ×{count}", 0.8f);
        Player.GravityScale = _mission.GravityScale;
        MissionMaterialTarget = _mission.MaterialTarget;
        Remaining = MissionRoute.TimeLimit(_mission.Goal,_mission.DifficultyTier);
        ApplyMissionModifiers();
        _mission.MaterialTarget = MissionMaterialTarget;
        ActiveLevel.ApplyMission(_mission);
        Events = new RideEvents(this,_mission);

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
        if (_inventoryOpen || Player.IsDead || _missionComplete || TimedOut ||
            !(e.IsActionPressed("inventory") || e.IsActionPressed("stats"))) return;
        GetViewport().SetInputAsHandled();
        _inventoryOpen = true;
        SetSimulationEnabled(false);
        var screen = new InventoryScreen { Name = "Loadout" };
        HudLayer.AddChild(screen);
        screen.Open(_gameState, Player, () =>
        {
            _inventoryOpen = false;
            _closedInventory = true;
            SetSimulationEnabled(true);
        }, e.IsActionPressed("stats"));
    }

    public override void _Process(double delta)
    {
        if (_inventoryOpen || _closedInventory) { _closedInventory = false; return; }
        HudLayer.UpdatePlayerState(Player);
        if (TimedOut)
        {
            if (Input.IsActionJustPressed("ui_accept")) ReturnToTerminal(false);
            return;
        }

        if (!Player.IsDead && !_missionComplete && Input.IsActionJustPressed("ui_cancel"))
        {
            GameMenu.Pause(this);
            return;
        }

        if (!_missionComplete && !Player.IsDead)
        {
            ActiveLevel.UpdateEncounters(Player.Position.X);
            Events.Update((float)delta);
            if (!Events.Locked && MissionRoute.Timed(_mission.Goal) && (Remaining -= (float)delta) <= 0)
            {
                TimedOut = true;
                SetSimulationEnabled(false);
                UpdateExtractionState();
                return;
            }
        }

        if (!Player.IsDead && !_missionComplete && Player.GlobalPosition.Y > ActiveLevel.FallLimit(Player.Position, FallRespawnThreshold))
        {
            RespawnAtBeacon();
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
            if (_deathTimer == 0) ActiveLevel.ProcessMode = ProcessModeEnum.Disabled;
            _deathTimer += (float)delta;
            if (_deathTimer >= RestartDelaySeconds)
            {
                _deathTimer = 0;
                RespawnAtBeacon();
                ActiveLevel.ProcessMode = ProcessModeEnum.Inherit;
            }
        }
    }

    public bool IsMissionComplete()
    {
        return _missionComplete;
    }

    public bool CanExtract()
    {
        return !TimedOut && (!_mission.HasBoss || _guardianDown)
            && (!MissionRoute.NeedsCargo(_mission.Goal) || _mineralsFound >= MissionMaterialTarget)
            && (!MissionRoute.NeedsKills(_mission.Goal) || Defeated >= MissionRoute.Quota(_mission.DifficultyTier));
    }

    public int ScrapCollected { get; private set; }

    public void EnemyDefeated(EnemyBase enemy)
    {
        if (_missionComplete || Player.IsDead || TimedOut || _gameState.ActiveMission == null) return;
        Defeated++;
        Events.Defeated(enemy);
        if (enemy == ActiveLevel.Boss) _guardianDown = true;
        UpdateExtractionState();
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
        _mineralsFound += amount;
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
        _mission.Undamaged = !Player.HullDamaged && !Player.GodMode;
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

    private void RespawnAtBeacon()
    {
        if (!Player.IsDead)
        {
            Player.ResetTransientState();
            Player.Velocity = Vector2.Zero;
            Player.GlobalPosition = _respawnPosition;
            HudLayer.ShowRespawnMessage();
            return;
        }

        int lostScrap = ScrapCollected / 2;
        ScrapCollected -= lostScrap;
        // Carry odd units across types so two single minerals still cost one.
        int lostMinerals = 0, carry = 0;
        foreach (var (type, count) in CollectedMinerals)
        {
            int loss = (count + carry) / 2;
            carry = (count + carry) % 2;
            CollectedMinerals[type] -= loss;
            lostMinerals += loss;
        }

        Player.ReviveAt(_respawnPosition);
        HudLayer.UpdatePlayerState(Player);
        HudLayer.Notify(lostMinerals + lostScrap == 0 ? "Respawned   •   No cargo lost" :
            $"Respawned   •   Lost {lostMinerals} minerals and {lostScrap} scrap", 2.6f);
    }

    public void SetRespawnPoint(Vector2 position)
    {
        _respawnPosition = position;
    }
}
