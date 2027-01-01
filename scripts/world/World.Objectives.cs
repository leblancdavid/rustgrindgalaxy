using Godot;
using System.Linq;

public partial class World
{
    private float _progress;
    private bool _heardApproach;

    internal string EnterRegion()
    {
        if (!_heardApproach && _mission.CampaignObjective && _mission.Goal == MissionGoal.Boss &&
            !Campaign.Finished(_gameState.Data))
        {
            _heardApproach = true;
            Sounds.Transmission(this, CampaignStory.Approach[_mission.Sector], _mission.Sector, 20, approach:true);
            return CampaignStory.Approach[_mission.Sector];
        }
        // The permanent route readout names the region. Leave the notice
        // available for the next crossing or a message from the crew.
        return "";
    }
    private int Target => _mission.Target;
    internal float WaveX => _mission.Goal == MissionGoal.Escape
        ? ExtractionZone.Position.X * (1 - Remaining / (MissionRoute.TimeLimit(_mission.Goal,_mission.DifficultyTier)-12f))
        : float.NegativeInfinity;
    // The threat can still be in the previous region after the rider crosses.
    internal int WaveSegment => SegmentAt(WaveX);
    private string WaveName => EscapeFront.NameOf(_mission.Route.Segments[WaveSegment].Zone);

    private bool TasksDone => _mission.Goal switch
    {
        MissionGoal.Hunt or MissionGoal.Bounty or MissionGoal.Siege or MissionGoal.Vault or
            MissionGoal.Freestyle or MissionGoal.RailRush => _progress >= Target,
        MissionGoal.Recovery => _mineralsFound >= MissionMaterialTarget && Defeated >= Target,
        MissionGoal.Salvage or MissionGoal.Rush => _mineralsFound >= MissionMaterialTarget,
        _ => true
    };

    // Falls and phase gates can make backtracking impossible. Offer a return
    // trip from the locked gate, without healing, resetting the clock or respawning loot.
    private bool CanRetrace => !TimedOut && !_missionComplete && !Player.IsDead && !TasksDone &&
        Player.Position.X >= ExtractionZone.Position.X-220 && Player.Position.Y <= ExtractionZone.Position.Y+18;

    private void Retrace()
    {
        int index = 0;
        if (ActiveLevel.Marks.Count > 0)
        {
            float x = ActiveLevel.Marks.Min(m => m.Position.X);
            index = Mathf.Clamp((int)((x-64)/MissionRoute.Width),0,SegmentIndex);
        }
        else if (_mission.Goal == MissionGoal.RailRush)
            index = _mission.Route.Segments.FindIndex(s => s.Traversal == TraversalTile.Grind);
        var tile = ActiveLevel.TileGenerator.ActiveTiles[Mathf.Max(0,index)];
        var spawn = tile.Position + new Vector2(40,tile.GetGroundYAt(40)-30);
        Events.Cancel();
        Player.ResetTransientState();
        Player.Velocity = Vector2.Zero;
        Player.Position = spawn;
        SetRespawnPoint(spawn);
        if (_diagnostics != null) _diagnostics.Stats.Retraces++;
        foreach (var node in GetTree().GetNodesInGroup("route_beacons"))
            if (node is RespawnBeacon beacon && beacon.GlobalPosition.X > spawn.X) beacon.Rearm();
        HudLayer.Notify($"Back on the route   /   {TaskHint()}");
    }

    internal void Credit(float amount)
    {
        if (TimedOut || _missionComplete || Player.IsDead || _progress >= Target) return;
        _progress = Mathf.Min(Target,_progress+amount);
        if (_progress >= Target) UpdateExtractionState();
    }

    private string TaskHint()
    {
        string tally = $"{(int)_progress}/{Target}";
        string cargo = $"Minerals {_mineralsFound}/{MissionMaterialTarget}";
        string marked = _mission.Goal switch
        {
            MissionGoal.Hunt => $"Hunt  ·  Marked {tally}",
            MissionGoal.Bounty => "Catch the elite",
            MissionGoal.Siege => _mission.Route.Boarding ? $"Raid defense  ·  Turrets {tally}" : $"Turrets {tally}",
            MissionGoal.Vault => $"Vault keys {tally}",
            _ => ""
        };
        if (marked.Length > 0)
        {
            float nearest = float.PositiveInfinity;
            foreach (var node in ActiveLevel.Marks)
            {
                if (!IsInstanceValid(node)) continue;
                float dx = node.Position.X-Player.Position.X;
                if (Mathf.Abs(dx) < Mathf.Abs(nearest)) nearest = dx;
            }
            if (float.IsFinite(nearest) && Mathf.Abs(nearest) > 200)
                marked += $"   {(nearest < 0 ? "←" : "→")} {RideUnits.Meters(Mathf.Abs(nearest)):0} m";
            return marked;
        }
        return _mission.Goal switch
        {
            MissionGoal.Freestyle => $"{RideStyle.FreestyleHint}  ·  {tally}",
            MissionGoal.RailRush => $"Rail rush  ·  Grind {RideUnits.GrindProgress(_progress,Target)}",
            MissionGoal.Recovery => $"{cargo}  ·  Defeats {Defeated}/{Target}",
            _ => cargo
        };
    }
}
