using Godot;
using System.Collections.Generic;

internal sealed class GhostRace
{
    internal int Turn = 1;
    internal readonly List<RiderModel.RacePose> Trace = new();
    internal int FirstTicks;
}

public partial class World
{
    private const int RaceLimitSeconds = 120;
    private Label _racePanel = null!;
    private int _raceTick, _countdown, _finishTicks;
    private bool _racing, _finishedTurn, _leavingRace;
    private static string RaceTime(int ticks) => ticks < 0 ? "DNF" : $"{(double)ticks/Engine.PhysicsTicksPerSecond:0.000}s";

    private MissionView3D _raceView = null!;

    // Keep the ghost's jump clear of the HUD and show the time to beat mid-ride.
    private string RaceClock(GhostRace race)
    {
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
        var plate = GameUi.Box("0a1121f5","ff5827",12);
        plate.BorderWidthLeft = 7;
        plate.Skew = new(.17f,0);
        _racePanel.AddThemeStyleboxOverride("normal",plate);
        _racePanel.AddThemeFontOverride("font",GameUi.Italic);
        _racePanel.AddThemeColorOverride("font_color",GameUi.Cream);
        _racePanel.Draw += () => GameUi.Stripes(_racePanel,new(_racePanel.Size.X-49,24),4,GameUi.Amber);
        _racePanel.AddThemeFontSizeOverride("font_size",19);
        HudLayer.AddChild(_racePanel);
        _racePanel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center,Control.LayoutPresetMode.KeepSize);
        GameUi.FollowInput(_racePanel,_gameState.Settings,() => RacePrompts(race));
    }

    private void RacePrompts(GhostRace race)
    {
        if (_racing || _countdown > 0) return;
        var accept = _gameState.Settings.AcceptHint;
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
        if (race.Turn == 2) { LeavePractice(); return; }
        race.Turn = 2;
        if (GetTree().ReloadCurrentScene() != Error.Ok) LeavePractice();
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_mission.Race is not {} race)
        {
            if (!_mission.Practice && !_missionComplete && !_inventoryOpen && !Player.IsDead &&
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
        if (!crossed && _raceTick < RaceLimitSeconds * Engine.PhysicsTicksPerSecond) { _raceTick++; return; }
        _racing = false;
        _finishedTurn = true;
        SetSimulationEnabled(false);
        _racePanel.Show();
        _finishTicks = crossed ? _raceTick : -1;
        if (race.Turn == 1) race.FirstTicks = _finishTicks;
        RacePrompts(race);
        Sounds.StopRide();
        Sounds.Play(crossed ? GameAudio.Cue.Extract : GameAudio.Cue.Denied);
    }

    internal RiderModel.RacePose? GhostPose => _mission.Race is { Turn:2 } race && _racing
        && _raceTick > 0 && _raceTick <= race.Trace.Count ? race.Trace[_raceTick-1] : null;
}
