using Godot;
using System.Collections.Generic;

public partial class World
{
    // Rewards belong to a gap, even where two different rails can catch the
    // jump. Returning to the beacon starts a new attempt, never a new payout.
    private enum Feat { Perfect, Trick, Clean, Rival, HighRoad }
    private readonly HashSet<(LevelTile Tile,int Line,Feat Award)> _railAwards = new();
    private bool _perfectTransfer, _transferTrick, _cleanCrossing;
    private LevelTile _crossing;
    internal GrindRail TransferTarget { get; private set; }
    public int TransferPoints { get; private set; }

    private void EndCrossing()
    {
        _crossing = null;
        TransferTarget = null;
        _cleanCrossing = false;
    }

    private void CatchTransfer(GrindRail rail)
    {
        var target = TransferTarget;
        TransferTarget = null;
        if (_missionComplete || TimedOut || Player.IsDead || rail.CourseLine==0 || Player.Velocity.X<=0 ||
            rail.GetParent() is not LevelTile tile)
        {
            EndCrossing();
            return;
        }
        var first = rail;
        while (first.PrevRail!=null) first = first.PrevRail;
        bool caught = first==target && _crossing==tile;
        _crossing = tile;
        if (!caught)
        {
            _cleanCrossing = rail.CourseLine==1;
            return;
        }
        if (_perfectTransfer)
        {
            RailAward(tile,rail.CourseLine,Feat.Perfect,"PERFECT TRANSFER",100);
            Sounds.Play(GameAudio.Cue.Perfect,1,1.19f);
            _gameState.Settings.BoardPulse(.65f,.29f,.12f);
        }
        if (_transferTrick) RailAward(tile,rail.CourseLine,Feat.Trick,"DEATH DEFYING",150);
        if (rail.Upper && !_mission.Practice && _railAwards.Add((tile,0,Feat.HighRoad)))
        {
            var mineral = MineralWheel.Opposite(_mission.PrimaryMineral);
            CollectMineral(mineral,2);
            HudLayer.Notify($"High Road   /   +2 {mineral}");
        }
        if (rail.Landing==null && _cleanCrossing)
        {
            RailAward(tile,0,Feat.Clean,"RAIL SURFER",200);
            Sounds.Play(GameAudio.Cue.Combo,0,1.32f);
        }
    }

    private void RailAward(LevelTile tile,int line,Feat award,string name,int points)
    {
        if (_missionComplete || TimedOut || Player.IsDead || !_railAwards.Add((tile,line,award))) return;
        TransferPoints += points;
        _mission.Style.RailBonus(points,name);
        HudLayer.RailAward($"{name}   +{points}");
    }
}
