using Godot;
using System.Linq;

// Lines have a safe lower deck. Crossings have real voids and a checkpoint on approach.
public sealed record TraversalTile(string Name, FloorSegment[] Floor, Vector2 Prize,
    (int First, int Last)[] Chains, (int Left, int Right, int Y)[] Platforms,
    int LaunchX = 0, int BoostX = 0, int GrindX = 0, string Hint = "", RideEvent Event = RideEvent.None,
    int RopeSag = 0)
{
    public bool IsCrossing => Hint.Length > 0;
    public static readonly TraversalTile[] Crossings =
    [
        new("GapJump", [new(0,560,164,164),new(720,1280,164,164)],
            new(640,108), [], [(320,960,128)], Hint: "Gap   •   Charge a jump or hold grind to catch the rail"),
        new("StepUp", [new(0,560,164,164),new(710,940,122,122),new(940,1120,122,164),new(1120,1280,164,164)],
            new(636,42), [], [], Hint: "Raised ledge   •   Charge a jump, release near the edge"),
        new("IslandHop", [new(0,300,164,164),new(430,850,164,164),new(980,1280,164,164)],
            new(910,60), [], [], Hint: "Double gap   •   Land on the island, then jump again"),
        new("CableCrossing", [new(0,390,164,164),new(900,1280,164,164)],
            new(645,164), [], [(250,1030,128)], Hint: "Long gap   •   Jump onto the cable and hold grind", RopeSag: 56),
        new("DropGap", [new(0,530,164,164),new(720,920,238,238),new(920,1140,238,164),new(1140,1280,164,164)],
            new(630,74), [], [], Hint: "Drop gap   •   Release a full jump at the edge")
    ];
    private static FloorSegment[] Deck(params (int X, int Y)[] points) =>
        points.Zip(points.Skip(1), (a,b) => new FloorSegment(a.X,b.X,a.Y,b.Y)).ToArray();

    public static readonly TraversalTile Lockdown = new("Lockdown", Deck((0,164),(1280,164)),
        default, [], [(490,790,110)], Event: RideEvent.Lockdown);
    public static readonly TraversalTile Relay = new("RelaySprint",
        Deck((0,164),(260,164),(520,374),(700,374),(1040,164),(1280,164)),
        default, [(1,3)], [], BoostX: 190, Event: RideEvent.Relay);
    public static readonly TraversalTile CrystalRun = new("CrystalRun",
        Deck((0,164),(200,164),(440,32),(610,32),(850,242),(1080,164),(1280,164)),
        default, [], [(630,970,0)], Event: RideEvent.Crystals);
    public static readonly TraversalTile Intercept = new("Intercept",
        Deck((0,164),(220,164),(500,290),(780,290),(1060,164),(1280,164)),
        default, [], [(190,530,124),(640,1030,84)], Event: RideEvent.Intercept);
    public static readonly TraversalTile Ravine = new("Ravine",
        Deck((0,164),(190,164),(500,426),(730,426),(1090,164),(1280,164)),
        new(620,185), [], [(145,1135,116)], RopeSag: 88);

    public static readonly TraversalTile[][] Lines =
    {
        [Ravine],
        [new("SkyVault", Deck((0,164),(310,164),(600,-48),(760,-48),(1060,164),(1280,164)),
            new(680,-118), [(1,3)], [], LaunchX: 215)],
        new TraversalTile[]
        {
            new("Spillway", Deck((0,164),(180,164),(420,240),(660,240),(960,164),(1280,164)),
                new(550,180), [(1,4)], [], GrindX: 550),
            new("RollerExit", Deck((0,164),(220,164),(390,202),(560,164),(730,206),(920,164),(1280,164)),
                new(560,101), [(0,4)], [])
        },
        new TraversalTile[]
        {
            new("Viaduct", Deck((0,164),(240,164),(520,270),(780,270),(1060,164),(1280,164)),
                new(670,52), [], [(160,440,122),(540,880,72),(960,1280,122)]),
            new("DropSteps", Deck((0,164),(200,164),(450,246),(820,246),(1050,164),(1280,164)),
                new(700,113), [], [(0,340,122),(420,600,158),(680,880,134),(980,1160,90)])
        },
        new TraversalTile[]
        {
            new("LaunchCatch", Deck((0,164),(360,164),(610,234),(850,234),(1100,164),(1280,164)),
                new(570,36), [], [(390,700,56),(780,1040,108)], LaunchX: 240)
        },
        new TraversalTile[]
        {
            new("PumpTrack", Deck((0,164),(210,164),(350,118),(510,172),(670,112),(850,172),(1030,124),(1190,164),(1280,164)),
                new(670,50), [(1,2),(4,6)], [], BoostX: 134)
        },
        new TraversalTile[]
        {
            new("SplitBowl", Deck((0,164),(160,164),(400,244),(640,288),(880,244),(1120,164),(1280,164)),
                new(640,72), [(1,4)], [(340,940,92)])
        },
        new TraversalTile[]
        {
            new("Kicker", Deck((0,164),(350,164),(560,84),(820,190),(1000,190),(1120,164),(1280,164)),
                new(860,16), [(1,1)], [(700,1030,36)], BoostX: 200)
        }
    };

    public void Build(LevelTile tile, LevelTile previous)
    {
        foreach (var (first,last) in Chains)
            tile.AddRailChain(first,last,42,220,0);
        foreach (var (left,right,y) in Platforms)
        {
            var scene = GD.Load<PackedScene>("res://scenes/world/GrindRail.tscn");
            // Flat approaches keep the catch and release over solid deck.
            var start = new Vector2(left,y);
            GrindRail? prior = null;
            void Span(Vector2 end)
            {
                var rail = scene.Instantiate<GrindRail>();
                rail.Position = (start+end)*.5f;
                rail.Width = start.DistanceTo(end);
                rail.Rotation = (end-start).Angle();
                rail.BaseSpeed = 220;
                rail.Suspended = RopeSag > 0;
                if (Name == "GapJump") rail.SnapDistanceBelow = 48;
                tile.AddChild(rail);
                prior?.SetChainLinks(prior.PrevRail,rail);
                rail.SetChainLinks(prior,null);
                prior = rail;
                start = end;
            }
            if (RopeSag > 0)
            {
                float inset = IsCrossing ? Floor[0].EndX-left : 54;
                for (int i = 0; i <= 8; i++)
                {
                    float t = i/8f;
                    Span(new(Mathf.Lerp(left+inset,right-inset,t), y+4*RopeSag*t*(1-t)));
                }
            }
            Span(new(right,y));
        }
        if (LaunchX > 0) tile.AddChild(new LaunchPad { Position = new(LaunchX,159), LaunchVelocity = -540 });
        if (BoostX > 0) tile.AddChild(new BoostPad { Position = new(BoostX,159) });
        if (GrindX > 0) tile.AddChild(new GrindBoost { Position = new(GrindX,tile.GetGroundYAt(GrindX)-42) });

        foreach (var incoming in tile.GetChildren().OfType<GrindRail>())
        {
            if (Mathf.Abs(incoming.StartPoint.X-tile.GlobalPosition.X) > .02f) continue;
            var outgoing = previous.GetChildren().OfType<GrindRail>().Single(r =>
                r.EndPoint.DistanceTo(incoming.StartPoint) < .02f && r.Tangent.Dot(incoming.Tangent) > .999f);
            outgoing.SetChainLinks(outgoing.PrevRail,incoming);
            incoming.SetChainLinks(outgoing,incoming.NextRail);
        }
    }
}
