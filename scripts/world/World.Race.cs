using Godot;

public partial class World
{
    private int RaceLimitSeconds => _mission.Race.Solo ? TrialRecord.LimitSeconds : 120;
    private Label _racePanel = null!;
    private int _raceTick, _countdown, _finishTicks;
    private int _splitIndex = 1, _ghostTick;
    private bool _racing, _finishedTurn, _leavingRace;
    private static string RaceTime(int ticks) => ticks < 0 ? "DNF" : $"{(double)ticks/Engine.PhysicsTicksPerSecond:0.000}s";

    private MissionView3D _raceView = null!;

    // Keep the ghost's jump clear of the HUD and show the time to beat mid-ride.
    private string RaceClock(GhostRace race)
    {
        if (race.Solo) return $"{RaceTime(_raceTick)}   /   " + (race.PersonalBest is { } best ? $"Best   {best.Seconds:0.000}s" : $"Limit   {RaceLimitSeconds}s");
        string target = race.Turn == 1 ? $"Limit   {RaceLimitSeconds}s" : $"P1   {RaceTime(race.FirstTicks)}";
        return $"P{race.Turn}   {RaceTime(_raceTick)}      /      {target}";
    }

    private void PrepareRace(GhostRace race, MissionView3D view)
    {
        _raceView = view;
        SetSimulationEnabled(false);
        // The regular HUD update is suspended until the countdown finishes.
        HudLayer.UpdatePlayerState(Player);
        _racePanel = new Label { Name = "RacePanel", HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center, Size = new(560,112),
            GrowHorizontal = Control.GrowDirection.Both, GrowVertical = Control.GrowDirection.Both };
        var plate = new StyleBoxEmpty();
        plate.SetContentMarginAll(12);
        Hud.Caption(_racePanel);
        _racePanel.AddThemeStyleboxOverride("normal",plate);
        _racePanel.AddThemeFontOverride("font",GameUi.Italic);
        _racePanel.AddThemeColorOverride("font_color",GameUi.Cream);
        _racePanel.Draw += () => GameUi.Stripes(_racePanel,new(_racePanel.Size.X-49,24),4,GameUi.Amber);
        _racePanel.AddThemeFontSizeOverride("font_size",19);
        HudLayer.AddChild(_racePanel);
        _racePanel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center,Control.LayoutPresetMode.KeepSize);
        GameUi.FollowInput(_racePanel,_gameState.Settings,() => RacePrompts(race));
        if (race.AutoStart) _countdown = 3 * Engine.PhysicsTicksPerSecond;
    }

    private void RacePrompts(GhostRace race)
    {
        if (_racing || _countdown > 0) return;
        var accept = _gameState.Settings.AcceptHint;
        if (race.Solo)
        {
            string best = race.PersonalBest==null ? _finishedTurn ? "First attempt" : "Set a time" :
                $"{(_finishedTurn ? "Previous best" : "Best")}   {race.PersonalBest.Seconds:0.000}s";
            string retry = _gameState.SaveError.Length==0 ? $"[{(_gameState.Settings.Pad<0 ? "R" : _gameState.Settings.ButtonName(JoyButton.X))}]   Retry      " : "";
            _racePanel.Text = _finishedTurn
                ? $"{race.Verdict}   /   {RaceTime(_finishTicks)}\n{best}     ·     {_mission.Style.Score} style\n{retry}[{accept}]   Return to ship"
                : $"{_mission.MissionTitle}\n{best}   ·   Reach the gate within {RaceLimitSeconds}s\n[{accept}]   Ready      [{_gameState.Settings.BackHint}]   Quit";
            return;
        }
        if (!_finishedTurn)
        {
            string target = race.Turn == 1 ? "Set the time to beat" : $"Chase P1   /   {RaceTime(race.FirstTicks)}";
            _racePanel.Text = $"Rider {race.Turn}   ·   {target}\nRide right to the gate within {RaceLimitSeconds} seconds.\n[{accept}]   Ready      [{_gameState.Settings.BackHint}]   Quit";
            return;
        }
        int first = race.FirstTicks;
        if (race.Turn == 1)
        {
            _racePanel.Text = $"Rider 1   /   {RaceTime(first)}\nPass the controls to Rider 2\n[{accept}]   Continue";
            return;
        }
        int second = _finishTicks;
        string verdict = first == second ? second < 0 ? "Neither rider finished" : "Dead heat" :
            first < 0 || second >= 0 && second < first ? "Rider 2 wins" : "Rider 1 wins";
        _racePanel.Text = $"{verdict}\nP1   {RaceTime(first)}       P2   {RaceTime(second)}\n[{accept}]   Return to ship";
    }

    private void RaceInput(InputEvent e)
    {
        if (_leavingRace) return;
        if (_finishedTurn && _mission.Race.Solo && e is (InputEventKey { Pressed:true, Echo:false, Keycode:Key.R }
            or InputEventJoypadButton { Pressed:true, ButtonIndex:JoyButton.X }))
        {
            GetViewport().SetInputAsHandled();
            if (!_gameState.RetryTrial()) return;
            _leavingRace = true;
            if (GetTree().ReloadCurrentScene()!=Error.Ok) LeavePractice();
            return;
        }
        if (e.IsActionPressed(_racing || _countdown > 0 ? "ride_pause" : "ui_cancel"))
        {
            _leavingRace = true;
            GetViewport().SetInputAsHandled();
            LeavePractice();
            return;
        }
        if (!e.IsActionPressed("ui_accept") || _racing || _countdown > 0) return;
        GetViewport().SetInputAsHandled();
        if (!_finishedTurn) { _countdown = 3 * Engine.PhysicsTicksPerSecond; return; }
        _leavingRace = true;
        var race = _mission.Race!;
        if (race.Solo || race.Turn == 2) { LeavePractice(); return; }
        race.Turn = 2;
        if (GetTree().ReloadCurrentScene() != Error.Ok) LeavePractice();
    }

    // Compare the first crossing of each tile boundary. Never replay a split
    // on a reversal or respawn. The two cursors only move forward.
    private void CheckSplit(GhostRace race)
    {
        var ghost = race.Solo ? race.Previous : race.Trace;
        if (ghost.Count==0 || race.Turn==1 && !race.Solo || _splitIndex>=_mission.Route.Segments.Count) return;
        float x = _splitIndex * MissionRoute.Width;
        if (Player.Position.X<x) return;
        _splitIndex++;
        while (_ghostTick<ghost.Count && ghost[_ghostTick].Center.X<x) _ghostTick++;
        if (_ghostTick==ghost.Count) return;
        double diff = (double)(_raceTick-_ghostTick)/Engine.PhysicsTicksPerSecond;
        HudLayer.Style($"Split {_splitIndex-1:00}   /   {diff:+0.00;-0.00;0.00}s vs {(race.Solo ? "PB" : "P1")}",
            diff<=0 ? GameUi.Mint : GameUi.Amber);
    }

    public override void _PhysicsProcess(double delta)
    {
        RideFeedback((float)delta);
        if (_mission.Race is not {} race)
        {
            if (!_mission.TrainingDeck && !_missionComplete && !_inventoryOpen && !Player.IsDead &&
                Player.Position.X >= ExtractionZone.Position.X && Player.Position.Y <= ExtractionZone.Position.Y+18)
                TryCompleteMission();
            return;
        }
        if (_leavingRace) return;
        if (_countdown > 0)
        {
            if (_countdown % Engine.PhysicsTicksPerSecond == 0) Sounds.Play(GameAudio.Cue.Count);
            _racePanel.Text = $"Rider {race.Turn}   /   {1+(_countdown-1)/Engine.PhysicsTicksPerSecond}";
            if (--_countdown > 0) return;
            _racePanel.Hide();
            _racing = true;
            SetSimulationEnabled(true);
            Sounds.Play(GameAudio.Cue.Go);
        }
        if (!_racing) return;
        if (race.Turn == 1)
            race.Trace.Add(_raceView.RecordRider());
        bool crossed = Player.Position.X >= ExtractionZone.Position.X;
        if (!crossed) CheckSplit(race);
        if (!crossed && _raceTick < RaceLimitSeconds * Engine.PhysicsTicksPerSecond) { _raceTick++; return; }
        _racing = false;
        _finishedTurn = true;
        SetSimulationEnabled(false);
        _racePanel.Show();
        _finishTicks = crossed ? _raceTick : -1;
        if (race.Solo) race.Verdict = _gameState.FinishTrial(race,_finishTicks);
        else if (race.Turn == 1) race.FirstTicks = _finishTicks;
        RacePrompts(race);
        Sounds.StopRide();
        Sounds.Play(crossed ? GameAudio.Cue.Extract : GameAudio.Cue.Denied);
    }

    internal RiderModel.RacePose? GhostPose
    {
        get
        {
            if (!_racing || _raceTick<=0 || _mission.Race is not { } race) return null;
            var trace = race.Solo ? race.Previous : race.Trace;
            return _raceTick<=trace.Count ? trace[_raceTick-1] : null;
        }
    }
}
