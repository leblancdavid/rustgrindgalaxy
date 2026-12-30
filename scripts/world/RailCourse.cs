using Godot;
using Beam = GrindRail.Surface;

// Three separate lines. Each has a flat landing and takeoff on either side
// of a powered bank. The middle span carries a rival riding the same joints.
public sealed class RailCourse
{
    internal const float ChargeDistance = 195, JumpDistance = 68;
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
        // High step, dip and rise, or a pair of longer jumps. The next
        // landing is always higher than the preceding lip: coasting falls short.
        int first = variant==1 ? 438 : 454;
        int gap = variant==2 ? 116 : 94;
        int second = variant==2 ? 818 : 800;
        int middle = lip-(variant==0 ? 40 : 24);
        int exit = middle + (variant==1 ? (bank>0 ? -36 : 45) : bank);
        int last = exit-(variant==1 ? 44 : 26);
        _speed = variant==2 ? 310 : 280;
        _lines = [
            [new(90,128),new(198,128),new(314,lip),new(first,lip)],
            [new(first+gap,middle),new(628,middle),new(720,exit),new(second,exit)],
            [new(second+gap,last),new(995,last),new(1130,home),new(1210,home)]
        ];
    }

    // Only the powered takeoff strip governs the arc. Project a charged jump
    // 9.5–10.3 m forward at 2.5 m above takeoff. This leaves room to charge
    // again even in low gravity. Steering and tricks after takeoff are free.
    internal static Vector2 Launch(float speed,float gravity,float charge)
    {
        float range = Mathf.Lerp(190,206,charge);
        float time = range/speed;
        return new(speed,-(50/time+.5f*gravity*time));
    }

    internal static TraversalTile Design(Biome zone,int variant)
    {
        var course = new RailCourse(zone,variant);
        string name = variant switch { 0 => "High Step", 1 => "Switchback", _ => "Long Jump" };
        return new($"{zone} {name}",[new(0,266,164,164),new(1050,MissionRoute.Width,164,164)],
            course._lines[1][0]+new Vector2(5,-50),[],[],
            Hint:"Sticky rails   •   Hold grind and jump between pink rails",Variant:variant,Course:course);
    }

    internal void Build(LevelTile tile)
    {
        for (int line=0;line<_lines.Length;line++)
        {
            var path = _lines[line];
            GrindRail prior = null;
            for (int i=1;i<path.Length;i++)
            {
                var rail = GrindRail.Create();
                var start = path[i-1];
                var end = path[i];
                rail.Name = $"Transfer{line+1}_{i}";
                rail.CourseLine = line+1;
                rail.Position = (start+end)*.5f;
                rail.Width = start.DistanceTo(end);
                rail.Rotation = (end-start).Angle();
                rail.Finish = _finish;
                rail.IsSticky = true;
                rail.BaseSpeed = _speed;
                rail.SnapDistanceAbove = 23;
                rail.SnapDistanceBelow = 10;
                tile.AddChild(rail);
                tile.CourseEntry ??= rail;
                prior?.SetChainLinks(prior.PrevRail,rail);
                rail.SetChainLinks(prior,null);
                prior = rail;
            }
        }
    }
}
