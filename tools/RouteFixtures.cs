using Godot;
using System;
using System.Linq;
using System.Collections.Generic;

public partial class RouteFixtures : Node
{
    public bool CheckScenery() => GameState.Smoke && new PlaceholderModels().CheckFootprints();

    public bool CheckRoutes()
    {
        var kinds = new HashSet<string>();
        var zones = new HashSet<Biome>();
        var grindZones = new HashSet<Biome>();
        var passageZones = new HashSet<Biome>();
        var passages = new HashSet<Passage>();
        var eventKinds = new HashSet<RideEvent>();
        var landings = new Random(731);
        for (int i = 1; i <= 1000; i++)
        {
            var d = new DiscoveryRecord { Seed = i, DifficultyTier = 1+i%5,
                DestinationType = i%7 == 0 ? DestinationType.AbandonedStation : DestinationType.Planet,
                EnvironmentTheme = (EnvironmentTheme)(i%4) };
            var goal = (MissionGoal)((i/5) % MissionRoute.Goals.Length);
            int area = landings.Next(Campaign.AreasPerSite);
            var route = new MissionRoute(d,i+10,goal:goal,area:area);
            if (Enumerable.Range(0,route.Segments.Count).Count(route.CanPlaceTarget) < MissionRoute.Quota(d.DifficultyTier))
                return false;
            if (route.Segments.Count != MissionRoute.Length(d.DifficultyTier) ||
                route.Segments.Count is < 18 or > 22 || route.Segments[^1].Kind != "FlatRun" ||
                route.Segments.Count(s => s.Traversal?.IsCrossing == true) != 1 ||
                route.Segments.Count(s => TraversalTile.GrindLines.Contains(s.Traversal)) != 1) return false;
            var grind = route.Segments.Single(s => TraversalTile.GrindLines.Contains(s.Traversal));
            grindZones.Add(grind.Zone);
            if (grind.Traversal == TraversalTile.FrozenDescent && grind.Zone != Biome.Mountain ||
                grind.Traversal == TraversalTile.CanopyRun && grind.Zone is not (Biome.Jungle or Biome.Hills or Biome.Underwater))
                return false;
            if (route.Segments[^3] != grind &&
                !TraversalTile.Lines.Any(line => line.All(t => route.Segments.Any(s => s.Traversal == t)))) return false;
            var events = route.Segments.Where(s => s.Traversal?.Event > RideEvent.None).ToList();
            foreach (var segment in events) eventKinds.Add(segment.Traversal.Event);
            bool lockdown = events.Any(s => s.Traversal.Event == RideEvent.Lockdown);
            if (route.Zones.Length < 2 || events.Count != 2 || events.Select(s => s.Kind).Distinct().Count() != 2 ||
                goal == MissionGoal.Siege && !lockdown || MissionRoute.Timed(goal) && lockdown ||
                goal == MissionGoal.RailRush && !events.Any(s => s.Traversal == TraversalTile.Grind)) return false;
            var intro = new MissionRoute(d,i+10,true);
            if (intro.Segments[1].Floor.Min(f => f.EndY) > 44 ||
                intro.Segments[9].Traversal != TraversalTile.Lockdown ||
                intro.Segments[5].Traversal != TraversalTile.Crossings[0]) return false;
            if (d.DestinationType == DestinationType.Planet &&
                (!route.Segments[2].Downhill || route.Segments.Count(s => s.Downhill) != DownhillRun.Tiles))
                return false;
            if (route.Itinerary != MissionRoute.Preview(d,area) || route.Itinerary != new MissionRoute(d,i+20,area:area).Itinerary ||
                route.Zones.Distinct().Count() != route.Zones.Length ||
                route.Segments.GroupBy(s => s.Zone).Any(g => g.Count() < 6 ||
                    !g.Any(s => s.Kind.Contains(' ')))) return false;
            int changes = 0;
            for (int j = 0; j < route.Segments.Count; j++)
            {
                var s = route.Segments[j];
                if (s.Traversal is { Passage: not Passage.None } line)
                {
                    passageZones.Add(s.Zone);
                    passages.Add(line.Passage);
                }
                else kinds.Add(s.Kind);
                zones.Add(s.Zone);
                if (s.Floor[0].StartX != 0 || s.Floor[^1].EndX != MissionRoute.Width) return false;
                if (s.Downhill || s.Trail)
                {
                    if (d.DestinationType != DestinationType.Planet) return false;
                    if (!route.Segments[j+1].Downhill && s.Floor[^1].StartY != s.Floor[^1].EndY) return false;
                    var prior = route.Segments[j-1].Floor[^1];
                    foreach (var f in s.Floor)
                    {
                        if (Math.Abs((f.EndY-f.StartY)/(f.EndX-f.StartX) -
                            (prior.EndY-prior.StartY)/(prior.EndX-prior.StartX)) > .04f) return false;
                        prior = f;
                    }
                }
                else if (s.Floor[0].StartY != s.Floor[0].EndY || s.Floor[^1].StartY != s.Floor[^1].EndY) return false;
                if (s.Traversal is { IsCrossing: false, Passage: Passage.None } && s.Floor.Zip(s.Floor.Skip(1)).Any(pair =>
                    pair.First.EndX != pair.Second.StartX || pair.First.EndY != pair.Second.StartY)) return false;
                if (s.Transition)
                {
                    if (s.Kind != "FlatRun") return false;
                    changes++;
                }
                if (s.Traversal is { IsCrossing: true })
                {
                    if (route.Segments[j-1].Transition || !s.Floor.Zip(s.Floor.Skip(1)).Any(p => p.First.EndX < p.Second.StartX)) return false;
                }
            }
            if (changes != route.Zones.Length-1) return false;
        }
        GD.Print($"1000 routes: {zones.Count} biomes, {kinds.Count} segment designs, {passages.Count} passages across {passageZones.Count} biomes");
        GD.Print("Grind biomes: ",string.Join(", ",grindZones),"; missing: ",
            string.Join(", ",TraversalTile.GrindLines.Where(t => !kinds.Contains(t.Name)).Select(t => t.Name)));
        return zones.Count == 10 && grindZones.Count == 10 && kinds.Count == 76 &&
            eventKinds.Count == Enum.GetValues<RideEvent>().Length-1 &&
            passageZones.Count == 10 && passages.Count == 5 &&
            TraversalTile.GrindLines.All(t => kinds.Contains(t.Name)) &&
            kinds.Contains("SteepRampDesc45") && kinds.Contains("SteepRampAsc45");
    }

    public Vector2[] Gaps(World world) => world.ActiveLevel.TileGenerator.ActiveTiles
        .Where(t => t.CrossingHint.Length > 0)
        .SelectMany(t => t.FloorSegments.Zip(t.FloorSegments.Skip(1))
            .Where(p => p.First.EndX < p.Second.StartX)
            .Select(p => new Vector2(t.Position.X+p.First.EndX,t.Position.X+p.Second.StartX))).ToArray();

    public bool PrepareSlope(GameState state, string name)
    {
        if (!OS.GetCmdlineUserArgs().Contains("--mission-smoke")) return false;
        var zone = Enum.Parse<Biome>(name);
        var d = state.GenerateDiscovery(ProbeTier.Basic);
        d.DifficultyTier = 2;
        d.DestinationType = DestinationType.Planet;
        d.EnvironmentTheme = zone switch
        {
            Biome.Mountain => EnvironmentTheme.Frozen,
            Biome.City or Biome.Industrial => EnvironmentTheme.Industrial,
            Biome.Ruins or Biome.Underwater => EnvironmentTheme.Derelict,
            _ => EnvironmentTheme.Rocky
        };
        for (int seed = 1; seed <= 100; seed++)
        {
            d.Seed = seed;
            var route = new MissionRoute(d,42);
            if (route.Zones[0] != zone) continue;
            if (!state.PrepareMission(d.Id)) return false;
            state.ActiveMission.Route = route;
            return true;
        }
        return false;
    }

    public void FillBenchmarkInventory(GameState state)
    {
        if (!GameState.Smoke || state.ActiveMission == null) return;
        var rng = new System.Random(731);
        for (int i = 0; i < 500; i++)
            state.Data.Inventory.Add(TrickModule.Drop(i % 2 == 0 ? ModuleType.Grab : ModuleType.Flip, 4, rng));
    }

    public bool PrepareEvents(GameState state)
    {
        if (!GameState.Smoke) return false;
        var site = state.GenerateDiscovery(ProbeTier.Basic);
        if (!state.PrepareMission(site.Id,Array.FindIndex(site.Areas,a => a.Goal == MissionGoal.Timed))) return false;
        var mission = state.ActiveMission;
        mission.GravityScale = 1;
        mission.Power = 100;
        mission.RunSeed = 731;
        var segments = mission.Route.Segments;
        segments.Clear();
        var flat = new MissionRoute.Segment(Biome.Industrial,"FlatRun",LevelTile.GetDefaultFloorSegments("FlatRun"),false);
        segments.Add(flat);
        void Add(TraversalTile line) => segments.Add(new(flat.Zone,line.Name,line.Floor,false,line));
        Add(TraversalTile.Lockdown);
        Add(TraversalTile.Lockdown);
        foreach (var line in TraversalTile.BonusEvents) Add(line);
        Add(TraversalTile.Parkour);
        Add(TraversalTile.Damage);
        segments.Add(flat);
        return true;
    }

    public bool PreparePassages(GameState state)
    {
        if (!PrepareGallery(state)) return false;
        var route = state.ActiveMission.Route.Segments;
        route.Clear();
        route.Add(new(Biome.Hills,"FlatRun",LevelTile.GetDefaultFloorSegments("FlatRun"),false));
        foreach (var (zone,kind) in new[] { (Biome.Jungle,Passage.Falls),(Biome.Industrial,Passage.Lift),
            (Biome.Station,Passage.Gravity),(Biome.City,Passage.Portal),(Biome.Caves,Passage.Hatch) })
        {
            var line = PassageTile.Design(kind,zone);
            route.Add(new(zone,line.Name,line.Floor,false,line));
        }
        var gap = TraversalTile.Crossings[0];
        route.Add(new(Biome.Hills,gap.Name,gap.Floor,false,gap));
        route.Add(new(Biome.Jungle,"MultiLevel",LevelTile.GetDefaultFloorSegments("MultiLevel"),false));
        route.Add(new(Biome.Ruins,"FlatRun",LevelTile.GetDefaultFloorSegments("FlatRun"),true));
        return true;
    }

    // Compare the same take, pitch and gain in every gallery biome.
    public void SnapRail(World world)
    {
        if (GameState.Smoke) world.Sounds.Play(GameAudio.Cue.Snap);
    }

    public bool PrepareGallery(GameState state)
    {
        if (!OS.GetCmdlineUserArgs().Contains("--mission-smoke")) return false;
        var d = state.GenerateDiscovery(ProbeTier.Basic);
        d.Seed = 57;
        d.EnvironmentTheme = EnvironmentTheme.Rocky;
        if (!state.PrepareMission(d.Id)) return false;
        var mission = state.ActiveMission;
        mission.RunSeed = 42;
        mission.Route = new MissionRoute(d,42);
        mission.Route.Segments.Clear();
        foreach (var zone in Enum.GetValues<Biome>())
            foreach (var kind in new[] { "FlatRun", "RampSectionDesc", "SteepRampDesc45", "SteepRampAsc45" })
                mission.Route.Segments.Add(new(zone,kind,LevelTile.GetDefaultFloorSegments(kind),false));
        return true;
    }

    public bool PrepareCrossings(GameState state)
    {
        if (!OS.GetCmdlineUserArgs().Contains("--mission-smoke")) return false;
        var d = state.GenerateDiscovery(ProbeTier.Basic);
        if (!state.PrepareMission(d.Id)) return false;
        var segments = state.ActiveMission.Route.Segments;
        segments.Clear();
        var flat = new MissionRoute.Segment(Biome.Industrial,"FlatRun",LevelTile.GetDefaultFloorSegments("FlatRun"),false);
        state.ActiveMission.RunSeed = 4; // First optional line is worn.
        segments.Add(flat);
        var ravine = TraversalTile.Ravine;
        segments.Add(new(flat.Zone,ravine.Name,ravine.Floor,false,ravine));
        var terrain = new[] { Biome.Industrial, Biome.Desert, Biome.Mountain, Biome.Jungle, Biome.Underwater };
        foreach (var (zone,crossing) in terrain.Zip(TraversalTile.Crossings))
        {
            segments.Add(flat with { Zone = zone });
            segments.Add(new(zone,crossing.Name,crossing.Floor,false,crossing));
        }
        foreach (var tile in TraversalTile.Lines.Where(line => line.Length == 2).SelectMany(line => line))
            segments.Add(new(flat.Zone,tile.Name,tile.Floor,false,tile));
        var biomes = new[] { Biome.Ruins, Biome.City, Biome.Station, Biome.Desert, Biome.Mountain,
            Biome.Jungle, Biome.Caves, Biome.Industrial, Biome.Underwater, Biome.Hills };
        var gallery = TraversalTile.GrindLines.Concat(new[]{TraversalTile.CanopyRun,TraversalTile.SuspensionBridge});
        foreach (var (zone,tile) in biomes.Zip(gallery))
            segments.Add(new(zone,tile.Name,tile.Floor,false,tile));
        segments.Add(flat);
        return true;
    }

    public double RailDistance { get; private set; }
    public Vector2 RailSeam(World world)
    {
        world.Player.RailTravelled += distance => RailDistance += distance;
        return world.ActiveLevel.TileGenerator.ActiveTiles.SelectMany(t => t.GetChildren().OfType<GrindRail>())
            .First(r => r.NextRail != null && r.NextRail.GetParent() != r.GetParent()).EndPoint;
    }

    // Show the real render path with fixed widths. Keep the sample spans
    // outside the scene tree so they never become playable rails.
    public int RailGallery(Node3D gallery)
    {
        if (!GameState.Smoke) return 0;
        var models = new PlaceholderModels();
        int i = 0;
        foreach (var style in Enum.GetValues<GrindRail.Surface>())
        {
            if (style==GrindRail.Surface.Auto) continue;
            var tile = new LevelTile { Zone = style switch {
                GrindRail.Surface.Wall or GrindRail.Surface.Stone => Biome.Ruins,
                GrindRail.Surface.Cable or GrindRail.Surface.Induction => Biome.Station,
                GrindRail.Surface.Timber or GrindRail.Surface.Vine => Biome.Jungle,
                GrindRail.Surface.Neon or GrindRail.Surface.Ledge => Biome.City,
                GrindRail.Surface.IceShelf => Biome.Mountain, GrindRail.Surface.Geode => Biome.Caves,
                GrindRail.Surface.Spine => Biome.Underwater, GrindRail.Surface.Rope => Biome.Desert,
                _ => Biome.Industrial
            }};
            var line = new GrindRail { Width=182, Finish=style };
            tile.AddChild(line);
            var sample = new Node3D { Name = style.ToString(),
                Position = new(i%2==0 ? -103 : 103,104-58*(i/2),0) };
            gallery.AddChild(sample);
            models.BuildGrindSurface(sample,line);
            if (line.RenderedFinish!=style) throw new InvalidOperationException($"Wrong profile: {style}");
            tile.Free();
            i++;
        }
        return i;
    }

    public bool CheckDeck(World world)
    {
        var tiles = world.ActiveLevel.TileGenerator.ActiveTiles;
        var space = world.GetWorld2D().DirectSpaceState;
        int seams = 0;
        foreach (var t in tiles)
        {
            foreach (var rail in t.GetChildren().OfType<GrindRail>())
            {
                if (rail.NextRail is not { } next) continue;
                if (next.PrevRail != rail || next.StartPoint.DistanceTo(rail.EndPoint) > .02f) return false;
                if (next.GetParent() != t) seams++;
            }
            foreach (float dx in new[] { 2f, MissionRoute.Width-2f })
            {
                var p = t.Position + new Vector2(dx, t.GetGroundYAt(dx));
                using var ray = PhysicsRayQueryParameters2D.Create(p+Vector2.Up*6,p+Vector2.Down*6,1);
                var hit = space.IntersectRay(ray);
                if (hit.Count == 0 || ((Vector2)hit["position"]).DistanceTo(p) > .1f) return false;
            }
        }
        var route = GetNode<GameState>("/root/GameState").ActiveMission.Route;
        int expected = route.Segments.Count(s => s.Traversal is { } t &&
            (t.Chains.Any(c => c.First == 0) || t.Platforms.Any(p => p.Left == 0)));
        return seams == expected && tiles.Zip(tiles.Skip(1)).All(pair => pair.First.GetTileRightX() == pair.Second.GetTileLeftX()
            && Math.Abs(pair.First.Position.Y + pair.First.RightGroundY - (pair.Second.Position.Y + pair.Second.LeftGroundY)) < .01f);
    }
}
