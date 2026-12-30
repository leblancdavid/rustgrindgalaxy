using Godot;
using System.Collections.Generic;
using System.Linq;
using Surface = GrindRail.Surface;

// Lines have a safe lower deck. Crossings have real voids; powered ones add an entrance beacon.
public sealed record TraversalTile(string Name, FloorSegment[] Floor, Vector2 Prize,
    (int First, int Last)[] Chains, (int Left, int Right, int Y)[] Platforms,
    int LaunchX = 0, int BoostX = 0, int GrindX = 0, string Hint = "", RideEvent Event = RideEvent.None,
    int RopeSag = 0, Surface[] Finishes = null, bool WornPlatforms = false, Passage Passage = Passage.None,
    int Variant = 0, RailCourse Course = null)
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
    public static readonly TraversalTile Parkour = new("Parkour",
        Deck((0,164),(200,164),(280,206),(380,164),(550,164),(640,226),(730,164),
            (910,164),(1000,206),(1090,164),(1280,164)),
        default, [], [], Event: RideEvent.Parkour);
    // Optional catches between hoops. The ordinary three-jump route stays open underneath.
    public static readonly TraversalTile UmbraParkour = Parkour with {
        Platforms = [(354,557,122),(714,917,122)], Finishes = [Surface.Geode]
    };
    public static readonly TraversalTile Grind = new("GrindLine",
        Deck((0,164),(290,164),(520,268),(780,268),(1040,164),(1280,164)),
        default, [], [(165,1110,116)], Event: RideEvent.Grind, Finishes: [Surface.Induction]);
    public static readonly TraversalTile Damage = new("DamageRush",
        Deck((0,164),(180,164),(340,198),(930,198),(1090,164),(1280,164)),
        default, [], [(460,820,126)], Event: RideEvent.Damage);
    public static readonly TraversalTile Freestyle = new("Freestyle",
        Deck((0,164),(300,164),(490,218),(820,218),(1030,164),(1280,164)),
        default, [], [], LaunchX: 230, Event: RideEvent.Freestyle);
    public static readonly TraversalTile[] BonusEvents =
        [Relay, CrystalRun, Intercept, Parkour, Grind, Damage, Freestyle];

    public static TraversalTile Signal(int sector) => new("RailSignal",Deck((0,164),(1280,164)),
        default, [], sector switch
        {
            0 => [(140,1140,116)],
            4 => [(145,470,116),(805,1140,116)],
            5 => [(475,810,116)],
            _ => []
        },Event:RideEvent.Signal,Finishes:[Surface.Induction]);

    public static readonly TraversalTile Ravine = new("Ravine",
        Deck((0,164),(190,164),(500,426),(730,426),(1090,164),(1280,164)),
        new(620,185), [], [(145,1135,116)], RopeSag: 88);

    // Local approaches to extraction. Every transfer has a continuous low route.
    public static readonly IReadOnlyDictionary<Biome,TraversalTile> RegionalLines =
        new Dictionary<Biome,TraversalTile>
    {
        [Biome.Asteroid] = new("CraterSling",
            Deck((0,164),(200,164),(426,332),(724,369),(884,309),(1110,164),(1280,164)),
            new(628,171), [], [(144,1112,116)], RopeSag:76, Finishes:[Surface.Cable]),
        [Biome.Barrens] = new("ShaleSteps",
            Deck((0,164),(208,164),(354,111),(501,111),(672,208),(852,208),(1018,126),(1176,164),(1280,164)),
            new(702,69), [(1,2),(5,6)], [(540,825,89)], BoostX:130, Finishes:[Surface.Stone]),
        [Biome.Outpost] = new("DishArray",
            Deck((0,164),(282,164),(489,260),(790,260),(1042,164),(1280,164)),
            new(690,1), [], [(318,510,104),(585,786,21),(851,1100,98)], LaunchX:174,
            Finishes:[Surface.Girder,Surface.Induction]),
        [Biome.Hangar] = new("LaunchSled",
            Deck((0,164),(275,164),(502,66),(687,186),(878,254),(1102,164),(1280,164)),
            new(844,-7), [(1,1)], [(644,969,13),(1030,1200,104)], BoostX:155,
            Finishes:[Surface.Induction,Surface.Truss]),
        [Biome.GunDeck] = new("RecoilTrack",
            Deck((0,164),(214,164),(365,223),(543,223),(717,125),(926,125),(1103,164),(1280,164)),
            new(814,34), [(1,3)], [(674,963,55),(1040,1230,103)], GrindX:457,
            Finishes:[Surface.Girder,Surface.Pipe], WornPlatforms:true),
        [Biome.Reactor] = new("CoilBypass",
            Deck((0,164),(195,164),(364,268),(557,186),(738,186),(953,307),(1120,164),(1280,164)),
            new(656,18), [(1,2),(4,5)], [(408,908,39)], LaunchX:134, Finishes:[Surface.Neon]),
        [Biome.Caldera] = new("LavaTubes",
            Deck((0,164),(200,164),(355,58),(506,203),(778,203),(938,53),(1101,164),(1280,164)),
            new(633,-2), [(1,1),(5,5)], [(421,869,19)], LaunchX:145, Finishes:[Surface.Spine]),
        [Biome.Dynamo] = new("FluxSwitch",
            Deck((0,164),(231,164),(412,298),(616,158),(800,158),(968,255),(1100,164),(1280,164)),
            new(682,31), [], [(122,447,113),(508,816,53),(921,1194,104)], BoostX:181, Finishes:[Surface.Induction]),
        [Biome.SunDunes] = new("SunCrest",
            Deck((0,164),(256,164),(526,33),(787,33),(1072,164),(1280,164)),
            new(685,-30), [(1,3)], [], BoostX:129, GrindX:682),
        [Biome.Abyss] = new("ShadowDrop",
            Deck((0,164),(229,164),(452,354),(701,419),(892,316),(1085,164),(1280,164)),
            new(590,189), [], [(160,1110,112)], RopeSag:102, Finishes:[Surface.Cable]),
        [Biome.IceFjord] = new("IceFloes",
            Deck((0,164),(212,164),(354,232),(584,159),(854,232),(1064,164),(1280,164)),
            new(594,47), [], [(162,328,112),(430,712,68),(814,1096,102)], Finishes:[Surface.IceShelf]),
        [Biome.Wildwood] = new("RootVault",
            Deck((0,164),(265,164),(431,238),(670,42),(798,42),(1093,164),(1280,164)),
            new(753,-23), [(2,4)], [(159,405,96)], LaunchX:199, Finishes:[Surface.Vine])
    };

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

    // The lower deck is continuous even when every upper span has given way.
    public static readonly TraversalTile WallRun = new("WallRun",
        Deck((0,164),(300,164),(430,124),(620,124),(750,84),(960,84),(1160,164),(1280,164)),
        new(845,22), [], [(120,344,122),(415,640,82),(715,982,42),(1060,1220,82)],
        Finishes: [Surface.Wall]);
    public static readonly TraversalTile LedgeTransfer = new("LedgeTransfer",
        Deck((0,164),(230,164),(460,240),(900,240),(1120,164),(1280,164)),
        new(700,20), [], [(130,360,112),(455,750,40),(845,1040,106),(1120,1250,62)],
        Finishes: [Surface.Ledge]);
    public static readonly TraversalTile SuspensionBridge = new("SuspensionBridge",
        Deck((0,164),(155,164),(410,320),(870,320),(1125,164),(1280,164)),
        new(640,84), [], [(116,416,108),(500,780,70),(864,1164,108)], RopeSag: 34);
    public static readonly TraversalTile CrumblingCrossing = new("CrumblingCrossing",
        Deck((0,164),(220,164),(500,260),(780,260),(1060,164),(1280,164)),
        new(1070,64), [], [(115,405,120),(492,788,62),(875,1170,84)], WornPlatforms: true);
    public static readonly TraversalTile FrozenDescent = new("FrozenDescent",
        Deck((0,164),(310,164),(910,344),(1280,344)),
        new(1050,244), [], [(135,355,112),(455,671,160),(765,930,212),(1010,1225,264)],
        Finishes: [Surface.IceShelf]);
    public static readonly TraversalTile CanopyRun = new("CanopyRun",
        Deck((0,164),(225,164),(480,265),(850,265),(1090,164),(1280,164)),
        new(640,18), [], [(120,560,96),(382,898,0),(720,1160,96)],
        RopeSag: 38, Finishes: [Surface.Vine]);
    public static readonly TraversalTile SplitPath = new("SplitPath",
        Deck((0,164),(210,164),(490,330),(790,330),(1070,164),(1280,164)),
        new(645,30), [(1,3)], [(174,417,84),(520,760,50),(863,1106,84)], WornPlatforms: true);
    public static readonly TraversalTile CollapsedViaduct = new("CollapsedViaduct",
        Deck((0,164),(320,164),(530,292),(725,292),(975,164),(1280,164)),
        new(795,52), [], [(108,320,122),(407,608,96),(710,900,72),(985,1190,122)],
        Finishes: [Surface.Wall,Surface.Pipe,Surface.Girder,Surface.Wall]);

    public static readonly TraversalTile[] GrindLines = [WallRun,LedgeTransfer,SuspensionBridge,
        CrumblingCrossing,FrozenDescent,CanopyRun,SplitPath,CollapsedViaduct];

    public static TraversalTile PickGrindLine(Biome zone, System.Random rng)
    {
        if (zone == Biome.Mountain && rng.Next(2) == 0) return FrozenDescent;
        if (zone is Biome.Jungle or Biome.Hills or Biome.Underwater && rng.Next(3) == 0) return CanopyRun;
        var choices = GrindLines.Where(t => t != FrozenDescent && t != CanopyRun).ToArray();
        return choices[rng.Next(choices.Length)];
    }

    public void Build(LevelTile tile, LevelTile? previous)
    {
        if (Course != null)
        {
            Course.Build(tile);
            return;
        }
        foreach (var (first,last) in Chains)
            tile.AddRailChain(first,last,42,220,0);
        for (int index = 0; index < Platforms.Length; index++)
        {
            var (left,right,y) = Platforms[index];
            // Flat approaches keep the catch and release over solid deck.
            var start = new Vector2(left,y);
            GrindRail? prior = null, firstSpan = null;
            void Span(Vector2 end)
            {
                var rail = GrindRail.Create();
                rail.Position = (start+end)*.5f;
                rail.Width = start.DistanceTo(end);
                rail.Rotation = (end-start).Angle();
                rail.BaseSpeed = 220;
                rail.Suspended = RopeSag > 0;
                if (Finishes != null) rail.Finish = Finishes[index % Finishes.Length];
                if (Name == "GapJump") rail.SnapDistanceBelow = 48;
                tile.AddChild(rail);
                firstSpan ??= rail;
                prior?.SetChainLinks(prior.PrevRail,rail);
                rail.SetChainLinks(prior,null);
                prior = rail;
                start = end;
            }
            if (RopeSag > 0)
            {
                float inset = IsCrossing ? Floor[0].EndX-left : Mathf.Min(54,(right-left)*.1f);
                for (int i = 0; i <= 8; i++)
                {
                    float t = i/8f;
                    Span(new(Mathf.Lerp(left+inset,right-inset,t), y+4*RopeSag*t*(1-t)));
                }
            }
            Span(new(right,y));
            if (WornPlatforms) firstSpan!.MarkWorn();
            if (this==UmbraParkour) firstSpan!.MakeMineral(MineralType.Umbra);
        }
        if (LaunchX > 0) tile.AddChild(new LaunchPad { Position = new(LaunchX,159), LaunchVelocity = -540 });
        if (BoostX > 0) tile.AddChild(new BoostPad { Position = new(BoostX,159) });
        if (GrindX > 0)
        {
            var target = tile.ToGlobal(new(GrindX,tile.GetGroundYAt(GrindX)-42));
            var rail = tile.GetChildren().OfType<GrindRail>()
                .Where(r => r.StartPoint.X <= target.X && target.X <= r.EndPoint.X)
                .MinBy(r => r.GetDistanceToPoint(target));
            rail?.AddBoost(GrindX);
        }

        if (previous == null) return; // An authored route can start here.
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
