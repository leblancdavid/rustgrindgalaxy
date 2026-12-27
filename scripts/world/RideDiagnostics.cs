using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using File = System.IO.File;

// Created only for an opted-in debug ride. Keep engine objects out of the log.
internal sealed class RideDiagnostics
{
    internal sealed class Totals
    {
        public DateTime StartedUtc = DateTime.UtcNow;
        public string Seed = "", DestinationSeed = "", Goal = "", Outcome = "left";
        public int Tier, Power, Segment, Checkpoint, Defeated, Scrap, Minerals, Gear, Parts, ScrapFound, MineralsFound;
        public int Sector, Area, Retraces;
        public bool FirstVisit, CampaignObjective;
        public int Jumps, Attempts, Completed, CleanLandings, FailedLandings, Falls, Deaths;
        public int PerfectLandings;
        public double Seconds, MenuSeconds, GrindSeconds, GrindDistance, Distance;
        public float PeakSpeed, LastLandingError;
        public double MeanSpeed => Distance / Math.Max(.001, Seconds);
        public Dictionary<string,int> Damage = new();
        public Dictionary<string,float> Received = new();
    }

    internal readonly Totals Stats = new();
    private readonly World _world;
    private readonly MissionRunData _run;
    private readonly Label _panel;
    private readonly bool _record;
    private double _refresh;
    private bool _finished;
    private bool _spawnLanding = true;
    private ulong _sampleTime;
    private int _sampleFrames;
    private readonly ulong _started = Time.GetTicksMsec();
    private readonly ulong _initialFrame = Engine.GetProcessFrames();
    internal string? Attack;

    internal static RideDiagnostics? Start(World world, GameState state, MissionRunData run)
    {
        if (!OS.IsDebugBuild()) return null;
        var args = OS.GetCmdlineUserArgs();
        bool record = args.Contains("--ride-log");
        bool show = args.Contains("--ride-debug");
        if (!record && !show) return null;
        if (record)
        {
            try { state.CaptureLaunch(run); }
            catch (Exception e) { GD.PushWarning($"Launch capture failed: {e.Message}"); }
        }
        return new RideDiagnostics(world, state, run, record, show);
    }

    private RideDiagnostics(World world, GameState state, MissionRunData run, bool record, bool show)
    {
        _world = world;
        _run = run;
        _record = record;
        Stats.Seed = run.RunSeed.ToString();
        Stats.DestinationSeed = state.GetDiscovery(run.DiscoveryId)?.Seed.ToString() ?? "";
        Stats.Goal = run.Goal.ToString();
        Stats.Tier = run.DifficultyTier;
        Stats.Power = run.Power;
        Stats.Sector = run.Sector+1;
        Stats.Area = run.AreaIndex+1;
        Stats.FirstVisit = run.FirstVisit;
        Stats.CampaignObjective = run.CampaignObjective;
        world.Player.Diagnostics = this;
        world.Player.RailTravelled += distance => Stats.GrindDistance += distance;
        _panel = new Label
        {
            Name = "RideDebug", Position = new(14, 108), Visible = show,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        _panel.AddThemeFontSizeOverride("font_size", 12);
        _panel.AddThemeColorOverride("font_color", new Color("b4edff"));
        _panel.AddThemeStyleboxOverride("normal", GameUi.Box("07111bea","407689",8));
        world.HudLayer.AddChild(_panel);
    }

    internal void Toggle()
    {
        _panel.Visible = !_panel.Visible;
        _refresh = 0;
        ResetFrameSample();
    }

    private void ResetFrameSample()
    {
        _sampleTime = Time.GetTicksUsec();
        _sampleFrames = 0;
    }

    internal void Menu(double dt)
    {
        Stats.MenuSeconds += dt;
        ResetFrameSample();
    }

    internal void Respawn(bool destroyed)
    {
        if (!destroyed) Stats.Falls++;
        _spawnLanding = true;
    }

    internal void Landing(float error, bool clean)
    {
        if (_spawnLanding) { _spawnLanding = false; return; }
        Stats.LastLandingError = Mathf.RadToDeg(error);
        if (clean) Stats.CleanLandings++;
        else Stats.FailedLandings++;
    }

    internal void Tick(double dt)
    {
        if (_finished) return;
        var p = _world.Player;
        float speed = Mathf.Abs(p.Velocity.X);
        Stats.Seconds += dt;
        Stats.PeakSpeed = Math.Max(Stats.PeakSpeed, speed);
        Stats.Distance += speed * dt;
        if (p.IsGrinding) Stats.GrindSeconds += dt;
        if (!_panel.Visible) return;
        _sampleFrames++;
        if ((_refresh -= dt) > 0) return;
        _refresh = .2;
        static double Monitor(Performance.Monitor m) => Performance.GetMonitor(m);
        int index = _world.SegmentIndex;
        var zone = _run.Route.Segments[index].Zone;
        int mobs = _world.GetTree().GetNodesInGroup("mobs").Count(n => n.CanProcess());
        double ms = (Time.GetTicksUsec() - _sampleTime) / (1000d * _sampleFrames);
        string timing = _sampleTime == 0 || ms <= 0 ? "Sampling…" : $"{1000/ms:0} fps   {ms:0.00} ms";
        ResetFrameSample();
        _panel.Text = $"F3   /   RIDE   {(_record ? "LOCAL LOG" : "LIVE")}\n" +
            $"{timing}   physics {1000 * Monitor(Performance.Monitor.TimePhysicsProcess):0.00} ms\n" +
            $"Draws {Monitor(Performance.Monitor.RenderTotalDrawCallsInFrame)}   nodes {_world.GetTree().GetNodeCount()}\n" +
            $"Seed {Stats.Seed}\n{zone}   {index+1}/{_run.Route.Segments.Count}   beacon {Stats.Checkpoint}   mobs {mobs}\n" +
            $"Velocity {p.Velocity.X:0}, {p.Velocity.Y:0}   peak {Stats.PeakSpeed:0} px/s\n" +
            $"Board {p.BoardDegrees:0}°   ground {p.GroundDegrees:0}°   balance {p.GrindBalance:0.00}\n" +
            $"Combo {p.CurrentComboTrickSequence.Count}   next {p.NextRepeatPower:0%}   ultimate {p.UltimateCharge:0%}\n" +
            $"Tricks {Stats.Completed}/{Stats.Attempts}   misses {Stats.FailedLandings}   last error {Stats.LastLandingError:0}°\n" +
            $"{Stats.Seconds:0.0}s   avg DPS {Stats.Damage.Values.Sum()/Math.Max(.01,Stats.Seconds):0.0}   taken {Stats.Received.Values.Sum():0.#}";
    }

    internal void Finish(string outcome)
    {
        if (_finished || !_record) return;
        _finished = true;
        Stats.Outcome = outcome;
        Stats.Segment = _world.SegmentIndex + 1;
        Stats.Defeated = _world.Defeated;
        Stats.Scrap = _world.ScrapCollected;
        Stats.Minerals = _world.GetTotalCollectedMinerals();
        Stats.Gear = _run.Cargo.Count;
        Stats.Parts = _run.Parts.Count;
        // Use real elapsed time only for displayed frame timing, never for gameplay stats.
        double elapsed = (Time.GetTicksMsec() - _started) / 1000d;
        var frames = Engine.GetProcessFrames() - _initialFrame;
        try
        {
            var path = ProjectSettings.GlobalizePath(GameState.Smoke ? "user://smoke-rides.jsonl" : "user://rides.jsonl");
            var line = JsonSerializer.Serialize(new { Ride = Stats, WallSeconds = elapsed, Frames = frames },
                new JsonSerializerOptions { IncludeFields = true });
            File.AppendAllText(path, line + "\n");
            GD.Print($"Ride log: {path}");
        }
        catch (Exception e) { GD.PushWarning($"Ride log failed: {e.Message}"); }
    }
}
