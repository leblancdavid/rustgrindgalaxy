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
    private Label _racePanel = null!;
    private int _raceTick, _countdown;
    private bool _racing, _finishedTurn, _leavingRace;
    private static string RaceTime(int ticks) => ticks < 0 ? "DNF" : $"{(double)ticks/Engine.PhysicsTicksPerSecond:0.000}s";

    private MissionView3D _raceView = null!;

    private void PrepareRace(GhostRace race, MissionView3D view)
    {
        _raceView = view;
        SetSimulationEnabled(false);
        _racePanel = new Label { Name = "RacePanel", HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center, CustomMinimumSize = new(560,104),
            Modulate = new Color("a2faff") };
        _racePanel.AddThemeStyleboxOverride("normal",GameUi.Box("0e1725","398691"));
        _racePanel.AddThemeFontSizeOverride("font_size",19);
        HudLayer.AddChild(_racePanel);
        _racePanel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center,Control.LayoutPresetMode.Minsize);
        string target = race.Turn == 1 ? "Set the time to beat" : $"Chase P1   /   {RaceTime(race.FirstTicks)}";
        _racePanel.Text = $"Rider {race.Turn}   ·   {target}\nRide right to the gate within 120 seconds.\nEnter / A   Ready      Esc / Start   Quit";
    }

    private void RaceInput(InputEvent e)
    {
        if (_leavingRace) return;
        if (e.IsActionPressed("ui_cancel"))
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
        if (_mission.Race is not {} race || _leavingRace) return;
        if (_countdown > 0)
        {
            _racePanel.Text = $"Rider {race.Turn}   /   {1+(_countdown-1)/Engine.PhysicsTicksPerSecond}";
            if (--_countdown > 0) return;
            _racePanel.Hide();
            _racing = true;
            SetSimulationEnabled(true);
            _gameState.Sounds.Play(GameAudio.Cue.Click);
        }
        if (!_racing) return;
        if (race.Turn == 1)
            race.Trace.Add(_raceView.RecordRider());
        bool crossed = Player.Position.X >= ExtractionZone.Position.X;
        if (!crossed && _raceTick < 120 * Engine.PhysicsTicksPerSecond) { _raceTick++; return; }
        _racing = false;
        _finishedTurn = true;
        SetSimulationEnabled(false);
        _racePanel.Show();
        int ticks = crossed ? _raceTick : -1;
        if (race.Turn == 1)
        {
            race.FirstTicks = ticks;
            _racePanel.Text = $"Rider 1   /   {RaceTime(ticks)}\nPass the controls to Rider 2\nEnter / A   Continue";
        }
        else
        {
            int first = race.FirstTicks;
            string verdict = first == ticks ? ticks < 0 ? "Neither rider finished" : "Dead heat" :
                first < 0 || ticks >= 0 && ticks < first ? "Rider 2 wins" : "Rider 1 wins";
            _racePanel.Text = $"{verdict}\nP1   {RaceTime(first)}       P2   {RaceTime(ticks)}\nEnter / A   Return to ship";
        }
        _gameState.Sounds.Play(GameAudio.Cue.Extract);
    }

    internal RiderModel.RacePose? GhostPose => _mission.Race is { Turn:2 } race && _racing
        && _raceTick > 0 && _raceTick <= race.Trace.Count ? race.Trace[_raceTick-1] : null;
}
