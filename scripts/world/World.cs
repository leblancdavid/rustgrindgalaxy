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
    private MissionView3D _view = null!;
    internal GameAudio Sounds => _gameState.Sounds;
    internal bool SoloTrial => _mission.Race is { Solo:true };
    internal bool InMine => _mission.Prologue;
    private bool _nearLockedGate;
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
    private float _practiceTime;
    private int _practiceDamage;
    private Node2D _movingTarget;
    public string EventStatus() => Player.BoostersActive && !Player.IsDead ?
        $"ZERO G   ·   Boosters   ·   [{_gameState.Settings.NameOf(3)}] brake" :
        _mission.Race != null || InMine ? "" : _mission.Practice ?
        $"Practice   ·   {_gameState.Settings.PauseHint} to return   ·   No rewards" :
        CanRetrace ? $"[{_gameState.Settings.InteractHint}] Return to unfinished task" : Events.Status;
    private int SegmentAt(float x) => Mathf.Clamp((int)(x / MissionRoute.Width), 0, _mission.Route.Segments.Count-1);
    public int SegmentIndex => SegmentAt(Player.Position.X);
    public string Objective() => _mission.StageLabel.Length == 0 ? ObjectiveText(false) :
        $"{_mission.StageLabel}   ·   {ObjectiveText(false).TrimStart()}";
    private string ObjectiveText(bool onHud)
    {
        if (_mission.Race is { } race) return RaceClock(race);
        if (InMine) return SegmentIndex switch
        {
            < 3 => "Find your family   /   Follow the knocks",
            < 6 => "Search the loading yard",
            _ => "Reach the green gate to beam up"
        };
        if (_mission.Practice) return $"{_practiceDamage} damage   ·   {_practiceDamage / Mathf.Max(.1f,_practiceTime):0.0} DPS";
        if (TimedOut) return _mission.Goal == MissionGoal.Escape ? $"{WaveName} caught you" : "Time expired";
        var goal = _mission.Goal;
        string clock = MissionRoute.Timed(goal) ? $"  {TimeSpanText(Remaining)}" : "";
        if (goal == MissionGoal.Courier)
            return $"Deliver case  ·  {_mission.BasePay} scrap + {_mission.CourierTip} tip" + clock;
        if (goal == MissionGoal.Escape) return $"{WaveName}  ·  {RideUnits.Meters(Mathf.Max(0,Player.Position.X-WaveX)):0.#} m behind" + clock;
        if (CanExtract()) return "Reach extraction" + clock;
        if (!TasksDone) return TaskHint() + clock;
        if (_mission.HasBoss && ActiveLevel.Boss is { } boss && IsInstanceValid(boss))
        {
            // The arena health bar already gives the full readout. Keep HP in the pause menu.
            if (onHud && boss.ShowArena) return boss.IsWarden ? "Defeat the guardian" : "Defeat the Sentinel";
            return $"{(boss.IsCrown ? "Crown of Rust" : boss.IsWarden ? "Warden" : "Sentinel")}   {boss.CurrentHealth}/{boss.MaxHealth} HP";
        }
        return "Defeat the guardian";
    }
    private static string TimeSpanText(float seconds) => $"{Mathf.CeilToInt(seconds)/60}:{Mathf.CeilToInt(seconds)%60:00}";
    public string ProgressText() => $"{RouteText()}   •   {HudObjective()}";
    internal string HudObjective() => ObjectiveText(true).TrimStart();
    internal string RouteText()
    {
        var route = _mission.Route;
        var zone = route.Segments[SegmentIndex].Zone;
        if (InMine) return $"Rill   /   {(zone == Biome.Caves ? "Shaft Nine" : "Loading yard")}   {SegmentIndex+1}/{route.Segments.Count}";
        // Leave room for the objective beside the guardian bar on the longest region name.
        string region = zone == Biome.Station && (_mission.StageLabel.Length > 0 ||
            IsInstanceValid(ActiveLevel.Boss) && ActiveLevel.Boss.ShowArena)
            ? "Station" : MissionRoute.Regions[(int)zone].Name;
        string stage = _mission.StageLabel.Length == 0 ? "" : _mission.StageLabel + "   ·   ";
        return $"{stage}{region}   {SegmentIndex+1}/{route.Segments.Count}";
    }

    private Vector2 _respawnPosition;
    private RideDiagnostics? _diagnostics;
    public override void _ExitTree()
    {
        RestoreSpeed();
        _diagnostics?.Finish("left");
        _gameState?.Sounds.StopScore();
    }

    public override void _Ready()
    {
        _gameState = GetNode<GameState>("/root/GameState");
        if (!_gameState.ConfirmLanding())
        {
            ProcessMode = ProcessModeEnum.Disabled;
            Callable.From(() => GetTree().ChangeSceneToFile("res://scenes/game/MissionTerminal.tscn")).CallDeferred();
            return;
        }
        _mission = _gameState.ActiveMission ?? MissionRunData.CreateFallback();
        _gameState.Sounds.StartScore(_mission.Sector,false);
        Player = GetNode<PlayerController>("Player");
        HudLayer = GetNode<Hud>("Hud");
        ActiveLevel = GD.Load<PackedScene>(IndustrialLevelScenePath).Instantiate<TileLevelIndustrial>();
        GetNode("LevelRoot").AddChild(ActiveLevel);
        ExtractionZone = ActiveLevel.GetExtractionZone();
        _respawnPosition = Player.GlobalPosition;

        Player.ConfigureRider(_gameState.Loadout(), _gameState.Data, Mathf.Max(1, _mission.Power));
        Events = new RideEvents(this,_mission);
        WireStyle();
        Player.HullImpact += hit =>
        {
            if (_mission.Goal == MissionGoal.Courier && hit.Through > 0 && _mission.CourierTip > 0)
                _view.Rider.SetCaseLights(--_mission.CourierTip);
            if (Player.IsDead)
            {
                HudLayer.MarkWreck(Player.Position.X,hit.Cause);
                Events.Cancel();
            }
        };
        Player.LandedTricks += count =>
        {
            var style = _mission.Style;
            bool moving = style.Land(Player.LastLandingPerfect,style.Travel(Player.Position.X),Player.Velocity.X,Player.IsManual);
            if (moving) Events.Landed(count);
            _gameState.Sounds.Landed(count,Player.LastLandingPerfect);
            if (Player.LastLandingPerfect) _mission.PerfectCount++;
            if (moving && _mission.Goal == MissionGoal.Freestyle)
                Credit(count + (Player.LastLandingPerfect ? 1 : 0));
            _mission.LongestCombo = Mathf.Max(_mission.LongestCombo,count);
            bool freestyle = _mission.Goal == MissionGoal.Freestyle || Events.Active == RideEvent.Freestyle;
            string detail = style.LinkedTricks>count ? $"MANUAL LINK   /   ×{style.LinkedTricks} tricks\n{style.ChainText}" : style.ChainText;
            if (!moving && freestyle) detail += $"\nTravel {RideUnits.Distance(RideStyle.MovingJump)} in the air to score";
            HudLayer.Landing(Player,detail,style.LastAward,style.LinkedTricks);
        };
        Player.GravityScale = _mission.GravityScale;
        if (_mission.Goal == MissionGoal.RailRush) Player.RailTravelled += Credit;
        MissionMaterialTarget = _mission.MaterialTarget;
        Remaining = MissionRoute.TimeLimit(_mission.Goal,_mission.DifficultyTier);
        ApplyMissionModifiers();
        _mission.MaterialTarget = MissionMaterialTarget;
        ActiveLevel.ApplyMission(_mission);
        if (_mission.Practice)
        {
            Player.GodMode = true;
            if (_mission.TrainingDeck)
            {
                Player.PracticeFeedback = true;
                _movingTarget = ActiveLevel.GetNode<Node2D>("SpawnedActors/MovingTarget");
                Player.DamageDealt += (_,_,amount,_,_,_,_,_,_) => _practiceDamage += amount;
            }
        }
        else Player.DamageDealt += (enemy,_,amount,_,_,_,_,_,_) => Events.Damage(enemy,amount);
        HudLayer.StartGuide(_mission.Opening);
        if (_mission.AreaIndex >= 0)
        {
            string name = _mission.Goal == MissionGoal.Boss ? Campaign.Guardians[_mission.Sector] :
                MissionRoute.Goals[(int)_mission.Goal];
            string prefix = _mission.FirstVisit ? "Discovered" : "Landing";
            if (_mission.Route.Boarding && _mission.Goal == MissionGoal.Siege)
                prefix = $"Defend your ship against {_mission.Route.Owner.Name}";
            if (_mission.StageLabel.Length > 0) prefix = _mission.StageLabel;
            HudLayer.Notify($"{prefix}   /   {name}   ·   {_mission.Brief}",3.5f);
        }

        foreach (var mineral in System.Enum.GetValues<MineralType>())
        {
            CollectedMinerals[mineral] = 0;
        }

        UpdateExtractionState();
        Modulate = new Color(1, 1, 1, 0);
        _view = new MissionView3D();
        AddChild(_view);
        _view.Initialize(this, _mission);
        if (_mission.Race != null) PrepareRace(_mission.Race,_view);
        if (!_mission.Practice) _diagnostics = RideDiagnostics.Start(this, _gameState, _mission);
    }

    private bool _inventoryOpen, _closedInventory;

    public override void _Input(InputEvent e)
    {
        if (_mission.Race != null) { RaceInput(e); return; }
        if (InMine) return; // Fixed tutorial kit, including a temporary grab.
        if (_diagnostics != null && !_inventoryOpen && e is InputEventKey { Keycode: Key.F3, Pressed: true, Echo: false }
            && !_gameState.Settings.Keys.Contains(Key.F3))
        {
            _diagnostics.Toggle();
            GetViewport().SetInputAsHandled();
            return;
        }
        if (_inventoryOpen || Player.IsDead || _missionComplete || TimedOut) return;
        if (e.IsActionPressed("interact") && CanRetrace)
        {
            GetViewport().SetInputAsHandled();
            Retrace();
            return;
        }
        if (!(e.IsActionPressed("inventory") || e.IsActionPressed("stats"))) return;
        GetViewport().SetInputAsHandled();
        _inventoryOpen = true;
        RestoreSpeed();
        Sounds.PauseRide(true);
        SetSimulationEnabled(false);
        var screen = new InventoryScreen { Name = "Loadout" };
        HudLayer.AddChild(screen);
        screen.Open(_gameState, Player, () =>
        {
            _inventoryOpen = false;
            _closedInventory = true;
            Sounds.PauseRide(false);
            SetSimulationEnabled(true);
        }, e.IsActionPressed("stats"));
    }

    public override void _Process(double delta)
    {
        FinishImpact((float)delta);
        if (InMine && _missionComplete)
        {
            if (_gameState.SaveError.Length > 0 && Input.IsActionJustPressed("ui_accept")) BeamUp();
            return;
        }
        if (_mission.Race != null && !_racing) return;
        if (_inventoryOpen || _closedInventory)
        {
            _diagnostics?.Menu(delta);
            _closedInventory = false;
            return;
        }
        if (!_missionComplete && !TimedOut)
        {
            _diagnostics?.Tick(delta);
            if (!_mission.Practice) _mission.RideSeconds += delta;
            Sounds.RideSound(Player,IsInstanceValid(ActiveLevel.Boss) && ActiveLevel.Boss.ShowArena,
                Events.Locked || MissionRoute.Timed(_mission.Goal) && Remaining < 20,
                Player.Position.X - WaveX,(float)delta);
            bool locked = CanRetrace;
            if (locked && !_nearLockedGate) Sounds.Play(GameAudio.Cue.Denied);
            _nearLockedGate = locked;
        }
        if (_mission.TrainingDeck)
        {
            if (_practiceDamage > 0) _practiceTime += (float)delta;
            if (IsInstanceValid(_movingTarget))
                _movingTarget.Position = new(660 + 95 * Mathf.Sin((float)Engine.GetPhysicsFrames() / 40),_movingTarget.Position.Y);
            Player.RefillPracticeUltimate();
        }
        if (TimedOut)
        {
            HudLayer.UpdatePlayerState(Player);
            if (Input.IsActionJustPressed("ui_accept")) ReturnToTerminal(false);
            return;
        }

        if (!Player.IsDead && !_missionComplete && Input.IsActionJustPressed("ride_pause"))
        {
            RestoreSpeed();
            if (_mission.TrainingDeck) LeavePractice();
            else GameMenu.Pause(this);
            return;
        }

        if (!_missionComplete && !Player.IsDead)
        {
            ActiveLevel.UpdateEncounters(Player.Position.X);
            if (_mission.Race==null) Events.Update((float)delta);
            if (!Events.Locked && MissionRoute.Timed(_mission.Goal) &&
                ((Remaining -= (float)delta) <= 0 || _mission.Goal == MissionGoal.Escape && Player.Position.X <= WaveX))
            {
                TimedOut = true;
                Sounds.StopRide();
                Sounds.Play(GameAudio.Cue.Denied, 2, .75f);
                Events.Cancel();
                _diagnostics?.Finish("timeout");
                SetSimulationEnabled(false);
                UpdateExtractionState();
            }
        }

        HudLayer.UpdatePlayerState(Player);
        if (TimedOut) return;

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
        return !TimedOut && (!_mission.HasBoss || _guardianDown) && TasksDone;
    }

    public int ScrapCollected { get; private set; }

    public void EnemyDefeated(EnemyBase enemy)
    {
        if (InMine) { HudLayer.Notify("Sentry offline",1.6f); return; }
        if (_mission.Practice) return;
        if (_missionComplete || TimedOut) return;
        if (_gameState.ActiveMission == null) return;
        // Reflections and contact hits resolve deferred. A dead rider can still
        // remove a unique objective permanently; settle its credit before loot.
        Defeated++;
        if (ActiveLevel.Marks.Remove(enemy)) _progress++;
        if (enemy == ActiveLevel.Boss)
        {
            if (enemy is CombatDroneEnemy { IsWarden:true }) FinishBlow(true);
            _guardianDown = true;
            _mission.BossPerfect = _mission.Goal == MissionGoal.Boss && !Player.HullDamaged && !Player.GodMode;
        }
        UpdateExtractionState();
        if (Player.IsDead) return;
        if (enemy is BiomeMob { Grinding:true } rival && _crossing!=null &&
            rival.GuardedTile==_crossing && (Player.CourseLine!=0 || TransferTarget!=null))
            RailAward(_crossing,0,Feat.Rival,"KING OF THE RAILS",125);
        Events.Defeated(enemy);
        LootPickup.Spawn(ActiveLevel, enemy.GlobalPosition, Player, LootPickupType.Scrap, MineralType.Cinder,
            enemy.Tagged > 0 || GD.Randf() < Player.Stats["extra_scrap"] ? 2 : 1);
        if (!_gameState.FullKit && _mission.Route.Owner is { } faction)
            LootPickup.Spawn(ActiveLevel, enemy.GlobalPosition, Player, LootPickupType.Mineral, faction.Mineral, 1, 65);
        Player.SpreadSpores(enemy);
        // Campaign finds are provisional; the full-kit fixture banks them directly.
        var cargo = _gameState.Data.CampaignVersion > 0 ? _mission.Cargo : _gameState.Data.Inventory;
        var parts = _gameState.Data.CampaignVersion > 0 ? _mission.Parts : _gameState.Data.Loose;
        int previous = cargo.Count, previousParts = parts.Count;
        var reward = _gameState.DropEquipment(_mission.DifficultyTier);
        for (int i = previous; i < cargo.Count; i++) _view.RevealGear(cargo[i],enemy.GlobalPosition);
        for (int i = previousParts; i < parts.Count; i++) _view.RevealPart(parts[i]);
        if (reward.Length > 0 && previous==cargo.Count && previousParts==parts.Count && _gameState.SaveError.Length == 0)
            Sounds.Play(GameAudio.Cue.Salvage);
        if (enemy is CombatDroneEnemy { IsWarden:true } warden)
            HudLayer.Notify($"{Campaign.Guardians[warden.Sector]} defeated   ·   Extract to claim rewards",3);
        else if (reward.Length > 0 && previous == cargo.Count && previousParts == parts.Count) HudLayer.Notify(reward);
        else if (reward.Length > 0 && _mission.Opening)
            HudLayer.Notify($"[{_gameState.Settings.InventoryHint}] Equip during the ride   ·   Extract to keep");
    }

    public void CollectMineral(MineralType mineral, int amount)
    {
        if (InMine) { Sounds.Play(GameAudio.Cue.Mineral); return; }
        if (_mission.Practice) return;
        if (_missionComplete || Player.IsDead) return;
        CollectedMinerals[mineral] = CollectedMinerals.GetValueOrDefault(mineral) + amount;
        _mineralsFound += amount;
        if (_diagnostics != null) _diagnostics.Stats.MineralsFound += amount;
        Sounds.Play(GameAudio.Cue.Mineral, pitch:.91f + .04f*(int)mineral);
        UpdateExtractionState();
    }

    public void CollectScrap(int amount)
    {
        if (_mission.Practice) return;
        if (_missionComplete || Player.IsDead) return;
        ScrapCollected += amount;
        if (_diagnostics != null) _diagnostics.Stats.ScrapFound += amount;
        _gameState.Sounds.Play(GameAudio.Cue.Loot);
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

    internal void TryPracticeKit(PlayerLoadout kit)
    {
        if (!_mission.Practice || !_inventoryOpen) return;
        Player.ResetTransientState();
        Player.SetLoadout(kit);
        Player.Position = _respawnPosition;
        Player.Velocity = Vector2.Zero;
        _practiceTime = _practiceDamage = 0;
    }

    private void LeavePractice()
    {
        _gameState.EndPractice();
        GetTree().ChangeSceneToFile("res://scenes/game/MissionTerminal.tscn");
    }

    private void BeamUp()
    {
        SetSimulationEnabled(false);
        Sounds.StopRide();
        if (!_gameState.FinishPrologue())
        {
            HudLayer.Notify($"Couldn’t save. Check disk space, then press [{_gameState.Settings.AcceptHint}] to retry.",float.PositiveInfinity);
            return;
        }
        Sounds.Play(GameAudio.Cue.Reform);
        if (_gameState.Settings.ReducedMotion) { LeavePractice(); return; }
        HudLayer.MineDeparture();
        _view.BeamUp();
        var fade = new ColorRect { Color = GameUi.Ink, Modulate = new Color(Colors.White,0) };
        HudLayer.AddChild(fade);
        fade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var tween = CreateTween();
        tween.TweenProperty(fade,"modulate",Colors.White,.32).SetDelay(.28);
        tween.TweenCallback(Callable.From(LeavePractice));
    }

    public void TryCompleteMission()
    {
        if (_mission.Race != null) return; // Races use the same finish plane at any jump height.
        // Crossing the gate runs inside Area2D.BodyEntered. Remove the ride
        // after the physics server has finished dispatching contacts.
        if (InMine)
        {
            if (_missionComplete || Player.IsDead) return;
            _missionComplete = true;
            Callable.From(BeamUp).CallDeferred();
            return;
        }
        if (_mission.Practice) { Callable.From(LeavePractice).CallDeferred(); return; }
        if (_missionComplete || Player.IsDead || CanExtract() == false)
        {
            return;
        }

        Events.Cancel();
        _missionComplete = true;
        RestoreSpeed();
        Sounds.StopRide();
        _mission.Undamaged = !Player.HullDamaged && !Player.GodMode;
        _gameState.CompleteActiveMission(CollectedMinerals, ScrapCollected);
        Sounds.Play(_gameState.SaveError.Length == 0 ? GameAudio.Cue.Extract : GameAudio.Cue.Denied);
        _diagnostics?.Finish("extracted");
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
            if (_gameState.LastMissionResult is { Succeeded:false } result)
            {
                int distance = Mathf.Max(0,Mathf.CeilToInt(ExtractionZone.Position.X-Player.Position.X));
                string tip = _mission.Goal switch
                {
                    MissionGoal.Escape => "Grind the crossings and skip detours to build a bigger lead.",
                    MissionGoal.Rush when !TasksDone => $"{TaskHint()}. Ride close to crystals to pull them in.",
                    _ => "Take the rails over gaps. You can skip optional fights."
                };
                result.RideSummary = $"{Objective()}   /   {_mission.RideSeconds:0.0}s   ·   {RideUnits.Distance(distance)} to gate   ·   {Defeated} defeats";
                result.Failure = $"Lost: {ScrapCollected} scrap, {GetTotalCollectedMinerals()} minerals, " +
                    $"{_mission.Cargo.Count+_mission.Parts.Count} items, {_mission.Tuners} tuners.\n{tip}";
            }
        }

        var targetScene = ReturnScene ?? GD.Load<PackedScene>("res://scenes/ui/MissionResults.tscn");
        GetTree().ChangeSceneToPacked(targetScene);
    }

    private void RespawnAtBeacon()
    {
        Events.Cancel();
        Sounds.Play(GameAudio.Cue.Reform);
        _diagnostics?.Respawn(Player.IsDead);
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
        // Carry fractions across types and round down once for the whole pack.
        decimal lossRate = .5m - (decimal)Player.Stats["mineral_retention"], carry = 0;
        int lostMinerals = 0;
        foreach (var (type, count) in CollectedMinerals)
        {
            carry += count * lossRate;
            int loss = (int)carry;
            carry -= loss;
            CollectedMinerals[type] -= loss;
            lostMinerals += loss;
        }

        Player.ReviveAt(_respawnPosition);
        if (lostScrap + lostMinerals > 0) Sounds.Play(GameAudio.Cue.Spill);
        HudLayer.UpdatePlayerState(Player);
        HudLayer.Notify(lostMinerals + lostScrap == 0 ? "Respawned   •   No cargo lost" :
            $"Respawned   •   Lost {lostMinerals} minerals and {lostScrap} scrap", 2.6f);
    }

    public void SetRespawnPoint(Vector2 position)
    {
        Sounds.Play(GameAudio.Cue.Beacon);
        _respawnPosition = position;
        if (_diagnostics != null) _diagnostics.Stats.Checkpoint = (int)(position.X / MissionRoute.Width) + 1;
    }
}
