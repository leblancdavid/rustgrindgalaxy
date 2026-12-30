using Godot;
using Beam = GrindRail.Surface;

// Each independent line has a flat catch and takeoff. Only the banks have
// chain links; a target across a gap is never a grind connection.
public sealed class RailCourse
{
    internal const float ChargeDistance = 195, JumpDistance = 68;
    internal const float MinCharge = .25f, HighCharge = .9f;
    internal const float PerfectNear = 18, PerfectFar = 46, Early = 12, LateSeconds = .065f;
    internal const int Helix = 3, Breakaway = 4, Split = 5, Vents = 6, Cascade = 7, Count = 8;
    private static readonly string[] Names = ["High Step","Switchback","Long Jump","Helix","Breakaway","High Road","Steam Lift","Cascade"];
    internal readonly int Variant;
    internal string Name => Names[Variant];
    private readonly Vector2[][] _lines;
    private readonly Beam _finish;
    private readonly int _speed;

    private RailCourse(Biome zone,int variant)
    {
        // Height of the first lip, middle bank and return; local grind profile.
        var (lip,bank,home,finish) = zone switch
        {
            Biome.Industrial => (74,-42,105,Beam.Girder),
            Biome.Station => (114,-64,87,Beam.Pipe),
            Biome.Jungle => (70,48,75,Beam.Vine),
            Biome.Hills => (98,-48,125,Beam.Timber),
            Biome.Desert => (76,58,95,Beam.Spine),
            Biome.Mountain => (145,-78,108,Beam.IceShelf),
            Biome.Underwater => (87,-34,122,Beam.Spine),
            Biome.Caves => (124,-70,90,Beam.Geode),
            Biome.Ruins => (82,37,127,Beam.Stone),
            Biome.City => (66,-29,102,Beam.Neon),
            Biome.Asteroid => (148,-82,88,Beam.Cable),
            Biome.Barrens => (93,48,116,Beam.Chain),
            Biome.Outpost => (106,-54,132,Beam.Truss),
            Biome.Hangar => (71,55,96,Beam.Truss),
            Biome.GunDeck => (133,-65,100,Beam.Girder),
            Biome.Reactor => (62,49,119,Beam.Induction),
            Biome.Caldera => (141,-77,128,Beam.Chain),
            Biome.Dynamo => (100,-53,83,Beam.Induction),
            Biome.SunDunes => (73,64,105,Beam.Stone),
            Biome.Abyss => (88,55,81,Beam.Geode),
            Biome.IceFjord => (68,66,129,Beam.IceShelf),
            Biome.Wildwood => (119,-73,106,Beam.Vine),
            _ => throw new System.ArgumentOutOfRangeException(nameof(zone))
        };
        _finish = finish;
        Variant = variant;
        // High step, dip and rise, or a pair of longer jumps. The next
        // landing is always higher than the preceding lip: coasting falls short.
        int first = variant switch { 1 => 438, Breakaway => 388, Vents => 430, _ => 454 };
        int gap = variant==2 ? 116 : 94;
        int second = variant switch { 2 => 818, Breakaway => 766, Vents => 792, _ => 800 };
        if (variant==Split) lip = 122;
        int middle = lip-(variant==0 ? 40 : 24);
        int exit = middle + (variant==1 ? (bank>0 ? -36 : 45) : bank);
        if (variant==Split) exit = 116;
        int last = exit-(variant==1 ? 44 : 26);
        if (variant==Split) last = 32;
        _speed = variant is 2 or Breakaway ? 310 : 280;
        if (variant==Cascade)
        {
            int crest = (lip-102)/3;
            _lines = [
                [new(90,128),new(170,128),new(278,crest),new(356,crest)],
                [new(448,crest-24),new(522,crest-24),new(596,crest+32),new(676,crest+32)],
                [new(768,crest+8),new(842,crest+8),new(916,crest+72),new(996,crest+72)],
                [new(1088,crest+48),new(1152,crest+48),new(1210,126),new(1250,126)]
            ];
            return;
        }
        _lines = [
            [new(90,128),new(198,128),new(314,lip),new(first,lip)],
            [new(first+gap,middle),new(first+174,middle),new(second-80,exit),new(second,exit)],
            [new(second+gap,last),new(995,last),new(1130,home),new(1210,home)]
        ];
        // Preserve the original switchback's bend for recorded times.
        if (variant==1) _lines[1][1].X = 628;
        if (variant==2) _lines[1][2].X = 720;
    }

    // Project a standard jump 9.5–10.3 m forward at 2.5 m above takeoff.
    // Steering and tricks after takeoff are free.
    internal Vector2 Launch(float speed,float gravity,float charge,GrindRail lip,GrindRail target,float x,bool late)
    {
        float rise = lip.EndPoint.Y-target.StartPoint.Y;
        float range = Mathf.Lerp(190,206,charge);
        // Stay inside the flat catch on a short downhill or late launch.
        // High Road's upper branch needs the full arc to clear the step.
        if ((late || Variant==Cascade) && !target.Upper)
            range = Mathf.Min(range,Mathf.Max(130,target.EndPoint.X-x-18));
        float time = range/speed;
        float height = Mathf.Max(Mathf.Lerp(32,50,Mathf.SmoothStep(130,190,range)),rise+6);
        return new(speed,-(height/time+.5f*gravity*time));
    }

    internal static TraversalTile Design(Biome zone,int variant)
    {
        var course = new RailCourse(zone,variant);
        int deck = variant==Cascade ? 1140 : 1050;
        return new($"{zone} {course.Name}",[new(0,266,164,164),new(deck,MissionRoute.Width,164,164)],
            course._lines[1][0]+new Vector2(5,-50),[],[],
            Hint:"Umbra rails   •   Hold grind and jump between black rails",Variant:variant,Course:course);
    }

    internal void Build(LevelTile tile)
    {
        tile.Course = this;
        GrindRail BuildLine(int line, Vector2[] path, GrindRail landing, bool upper = false)
        {
            GrindRail prior = null, first = null;
            bool worn = Variant==Breakaway && line==0;
            for (int i=1;i<path.Length;i++)
            {
                var rail = GrindRail.Create();
                var start = path[i-1];
                var end = path[i];
                rail.Name = $"{(upper ? "Upper" : "Transfer")}{line+1}_{i}";
                rail.CourseLine = line+1;
                rail.Landing = landing;
                rail.Upper = upper;
                rail.Position = (start+end)*.5f;
                rail.Width = start.DistanceTo(end);
                rail.Rotation = (end-start).Angle();
                rail.Finish = _finish;
                rail.BaseSpeed = _speed;
                rail.SnapDistanceAbove = 23;
                rail.SnapDistanceBelow = 10;
                tile.AddChild(rail);
                first ??= rail;
                prior?.SetChainLinks(prior.PrevRail,rail);
                rail.SetChainLinks(prior,null);
                prior = rail;
            }
            if (worn) first.MarkWorn();
            else first.MakeMineral(MineralType.Umbra);
            return first;
        }
        GrindRail next = null;
        for (int line=_lines.Length-1;line>=0;line--)
            next = BuildLine(line,_lines[line],next);
        tile.CourseEntry = next;
        if (Variant!=Split) return;
        var high = BuildLine(1,[new(566,-28),new(657,-28),new(720,58),new(800,58)],next.Landing.Landing,true);
        for (var span=next;span!=null;span=span.NextRail) span.HighLanding = high;
    }
}
