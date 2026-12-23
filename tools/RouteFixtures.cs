using Godot;
using System;
using System.Linq;
using System.Collections.Generic;

public partial class RouteFixtures : Node
{
    public bool CheckRoutes()
    {
        var kinds = new HashSet<string>();
        var zones = new HashSet<Biome>();
        for (int i = 1; i <= 1000; i++)
        {
            var d = new DiscoveryRecord { Seed = i, DifficultyTier = 1+i%5,
                DestinationType = i%7 == 0 ? DestinationType.AbandonedStation : DestinationType.Planet,
                EnvironmentTheme = (EnvironmentTheme)(i%4) };
            var route = new MissionRoute(d,i+10);
            if (route.Segments.Count != MissionRoute.Length(d.DifficultyTier) ||
                route.Segments.Count is < 18 or > 22 || route.Segments[^1].Kind != "FlatRun" ||
                route.Segments.Count(s => s.Traversal?.IsCrossing == true) != 1 ||
                !TraversalTile.Lines.Any(line => line.All(t => route.Segments.Any(s => s.Traversal == t)))) return false;
            var events = route.Segments.Where(s => s.Traversal?.Event > RideEvent.None).ToList();
            if (route.Zones.Length < 2 || events.Count != 2 || events.Select(s => s.Kind).Distinct().Count() != 2 ||
                !events.Any(s => s.Traversal.Event == RideEvent.Lockdown)) return false;
            var intro = new MissionRoute(d,i+10,true);
            if (intro.Segments[1].Floor.Min(f => f.EndY) > 44 ||
                intro.Segments[9].Traversal != TraversalTile.Lockdown ||
                intro.Segments[5].Traversal != TraversalTile.Crossings[0]) return false;
            if (d.DestinationType == DestinationType.Planet &&
                (!route.Segments[2].Downhill || route.Segments.Count(s => s.Downhill) != DownhillRun.Tiles))
                return false;
            if (route.Itinerary != new MissionRoute(d,i+20).Itinerary ||
                route.Zones.Distinct().Count() != route.Zones.Length ||
                route.Segments.GroupBy(s => s.Zone).Any(g => g.Count() < 6 ||
                    !g.Any(s => s.Kind.Contains(' ')))) return false;
            int changes = 0;
            for (int j = 0; j < route.Segments.Count; j++)
            {
                var s = route.Segments[j];
                kinds.Add(s.Kind);
                zones.Add(s.Zone);
                if (s.Floor[0].StartX != 0 || s.Floor[^1].EndX != MissionRoute.Width) return false;
                if (s.Downhill)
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
                if (s.Traversal is { IsCrossing: false } && s.Floor.Zip(s.Floor.Skip(1)).Any(pair =>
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
        GD.Print($"1000 routes: {zones.Count} biomes, {kinds.Count} segment designs");
        return zones.Count == 10 && kinds.Count == 64 && kinds.Contains("SteepRampDesc45") && kinds.Contains("SteepRampAsc45");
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
        d.EnvironmentTheme = zone == Biome.Mountain ? EnvironmentTheme.Frozen : EnvironmentTheme.Rocky;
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
        foreach (var crossing in TraversalTile.Crossings)
        {
            segments.Add(flat);
            segments.Add(new(flat.Zone,crossing.Name,crossing.Floor,false,crossing));
        }
        foreach (var tile in TraversalTile.Lines.Where(line => line.Length == 2).SelectMany(line => line))
            segments.Add(new(flat.Zone,tile.Name,tile.Floor,false,tile));
        segments.Add(flat);
        return true;
    }

    public Vector2 RailSeam(World world) => world.ActiveLevel.TileGenerator.ActiveTiles
        .SelectMany(t => t.GetChildren().OfType<GrindRail>())
        .First(r => r.NextRail != null && r.NextRail.GetParent() != r.GetParent()).EndPoint;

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
