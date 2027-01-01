using Godot;
using System;
using System.Linq;
using System.Collections.Generic;

public partial class RouteFixtures : Node
{
    public bool CheckScenery() => GameState.Smoke && new PlaceholderModels().CheckFootprints();
    public Node3D RegionalSamples() => GameState.Smoke ? PlaceholderModels.RegionalSamples() : null;

    // Inspect the flight models without the orbital map's location pins.
    public void FleetSamples()
    {
        if (!GameState.Smoke) return;
        var models = new PlaceholderModels();
        GameUi.MinerPortrait(this,models);
        GameUi.MinerPortrait(this,models,wreck:true);
        GameUi.WarshipPortrait(this,models,Faction.IronVow);
        GameUi.WarshipPortrait(this,models,Faction.Tidebreak);
        GameUi.StationPortrait(this,models);
    }

    public bool CheckRoutes()
    {
        var kinds = new HashSet<string>();
        var zones = new HashSet<Biome>();
        var grindZones = new HashSet<Biome>();
        var passageZones = new HashSet<Biome>();
        var passages = new HashSet<Passage>();
        var fields = new HashSet<(Passage,int)>();
        var courses = new HashSet<(Biome,int)>();
        var rapids = new HashSet<Biome>();
        var powder = new HashSet<Biome>();
        var eventKinds = new HashSet<RideEvent>();
        var landings = new Random(731);
        var designs = new HashSet<TraversalTile>();
        const int samples = 2500;
        for (int i = 1; i <= samples; i++)
        {
            var d = new DiscoveryRecord { Seed = i, DifficultyTier = 1+i%5,
                DestinationType = i%7 == 0 ? DestinationType.AbandonedStation : DestinationType.Planet,
                EnvironmentTheme = (EnvironmentTheme)(i%4) };
            if (i<=1000 && d.DestinationType==DestinationType.Planet)
            {
                // Terrain follows the deposits. Sample both directions around
                // the wheel independently of the seed bits used by the chart.
                d.PrimaryMineral = MineralWheel.Order[landings.Next(MineralWheel.Order.Count)];
                d.SecondaryMineral = MineralWheel.Neighbor(d.PrimaryMineral,landings.Next(2)==0);
            }
            if (i>1000)
            {
                d.DestinationType = (i%6) switch
                {
                    0 => DestinationType.Asteroid, 1 => DestinationType.BarrenPlanet,
                    2 => DestinationType.RivalShip, _ => DestinationType.MineralWorld
                };
                (d.PrimaryMineral,d.SecondaryMineral) = (i%6) switch
                {
                    3 => (MineralType.Cinder,MineralType.Solar),
                    4 => (MineralType.Lumen,MineralType.Verdant),
                    _ => (MineralType.Azure,MineralType.Umbra)
                };
            }
            var goal = (MissionGoal)((i/5) % MissionRoute.Goals.Length);
            int area = landings.Next(Campaign.AreasPerSite);
            d.Sector = i % Campaign.Sectors.Length;
            int steps = i%7==0 ? 2+(i/7)%2 : 0;
            var route = new MissionRoute(d,i+10,goal:goal,area:area,signalSteps:steps);
            var stageGoal = (i%7) switch
            {
                0 => MissionGoal.Hunt, 1 => MissionGoal.Salvage, 2 => MissionGoal.Recovery, 3 => MissionGoal.RailRush,
                4 => MissionGoal.Freestyle, 5 => MissionGoal.Siege, _ => MissionGoal.Vault
            };
            var stage = new MissionRoute(d,i+10,goal:stageGoal,area:area,approach:true);
            if (stage.Segments.Count!=MissionRoute.StageLength(d.DifficultyTier,true) ||
                stage.Itinerary!=MissionRoute.Preview(d,area,true) || stage.Segments[^1].Kind!="FlatRun" ||
                stage.Segments.Any(s => s.Wall!=s.Transition) ||
                stage.Itinerary.Split(" → ").Length!=1+stage.Segments.Count(s=>s.Transition) ||
                MissionRoute.Materials(d.DifficultyTier,true)!=2*(3+d.DifficultyTier) ||
                MissionRoute.Targets(stageGoal,d.DifficultyTier,true)!=(MissionRoute.Guardian(stageGoal) ? 2 :
                    2*MissionRoute.Targets(stageGoal,d.DifficultyTier)) ||
                stage.Segments.Skip(1).Where((s,j)=>s.Transition!=(s.Zone!=stage.Segments[j].Zone)).Any()) return false;
            int pass = MissionRoute.Length(d.DifficultyTier);
            foreach (int start in new[] { 0,pass })
            {
                var stretch = stage.Segments.GetRange(start,pass);
                foreach (var part in stretch)
                    if (part.Traversal is { Course:not null } course) courses.Add((part.Zone,course.Variant));
                if (stretch[0].Kind!="FlatRun" || stretch[^1].Kind!="FlatRun" ||
                    stretch.Count(s=>s.Traversal?.IsCrossing==true)!=1 ||
                    stretch.Count(s=>TraversalTile.GrindLines.Contains(s.Traversal))!=1 ||
                    stretch.Count(s=>s.Traversal?.Event>RideEvent.None)!=2 ||
                    stretch.Any(s=>s.Traversal?.Event==RideEvent.Signal) ||
                    Enumerable.Range(start,pass).Count(stage.CanPlaceTarget)<MissionRoute.Quota(d.DifficultyTier)) return false;
            }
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
            if (route.Segments.Count(s => s.Traversal?.Passage == Passage.ZeroG) !=
                (d.DestinationType == DestinationType.RivalShip ? 1 : 0)) return false;
            if (TraversalTile.RegionalLines.TryGetValue(route.Zones[^1],out var regional))
            {
                if (route.Segments[^3].Traversal != regional) return false;
                designs.Add(regional);
            }
            else if (route.Segments[^3] != grind &&
                !TraversalTile.Lines.Any(line => line.All(t => route.Segments.Any(s => s.Traversal == t)))) return false;
            var events = route.Segments.Where(s => s.Traversal?.Event > RideEvent.None).ToList();
            foreach (var segment in events) eventKinds.Add(segment.Traversal.Event);
            bool lockdown = events.Any(s => s.Traversal.Event == RideEvent.Lockdown);
            if (route.Zones.Length < 2 || events.Count != 2 || events.Select(s => s.Kind).Distinct().Count() != 2 ||
                events.Count(s => s.Traversal.Event == RideEvent.Signal) != (steps==0 ? 0 : 1) ||
                goal == MissionGoal.Siege && !lockdown || MissionRoute.Timed(goal) && lockdown ||
                goal == MissionGoal.Freestyle && !events.Any(s => s.Traversal == TraversalTile.Freestyle) ||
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
                bool umbra = MissionRoute.Regions[(int)s.Zone].Mineral==MineralType.Umbra;
                if (s.Traversal?.Event==RideEvent.Parkour && (s.Traversal==TraversalTile.UmbraParkour)!=umbra ||
                    umbra && s.Traversal is { IsCrossing:true, Course:null }) return false;
                if (s.Traversal is { Passage: not Passage.None } line)
                {
                    if (line.Passage>=Passage.LowGravity)
                    {
                        fields.Add((line.Passage,line.Variant));
                        if (line.Passage!=PassageTile.LocalField(s.Zone) || route.CanPlaceTarget(j) ||
                            route.Segments[j-1].Traversal?.IsCrossing==true ||
                            route.Segments[j+1].Traversal is { IsCrossing:true } or { Event: not RideEvent.None }) return false;
                    }
                    if (line.Passage == Passage.LowGravity)
                    {
                        var flat = new MissionRoute(d,i+10,goal:goal,area:area,signalSteps:steps,gravityDrop:false);
                        if (s.Floor.Length!=2 || s.Floor[1].StartY-s.Floor[0].EndY!=(line.Variant switch { 1=>556,2=>360,_=>480 }) ||
                            s.Floor[1].StartX!=s.Floor[0].EndX || flat.Segments[j].Floor.Length!=1 ||
                            !route.Segments.Select(t=>t.Kind).SequenceEqual(flat.Segments.Select(t=>t.Kind))) return false;
                    }
                    passageZones.Add(s.Zone);
                    passages.Add(line.Passage);
                    if (line.Passage == Passage.PowderFalls) powder.Add(s.Zone);
                    if (line.Passage == Passage.Rapids)
                    {
                        rapids.Add(s.Zone);
                        if (s.Floor.Any(f => f.EndY < f.StartY ||
                            f.StartX >= PassageTile.LakeStart && f.EndY != f.StartY)) return false;
                    }
                }
                else if (s.Traversal is { Course:not null } course)
                {
                    courses.Add((s.Zone,course.Variant));
                    var recorded = new MissionRoute(d,i+10,goal:goal,area:area,signalSteps:steps,newCrossings:false);
                    var recent = new MissionRoute(d,i+10,goal:goal,area:area,signalSteps:steps,mineralRails:false);
                    if (recent.MineralRails || recorded.MineralRails ||
                        (recent.Segments[j].Traversal?.Course!=null
                            ? recorded.Segments[j].Traversal is not { Course:not null, Variant:<3 } || recent.Segments[j].Kind!=s.Kind
                            : !umbra || !TraversalTile.Crossings.Contains(recorded.Segments[j].Traversal)) ||
                        !route.Segments.Where((_,index)=>index!=j).Select(t=>t.Kind)
                            .SequenceEqual(recorded.Segments.Where((_,index)=>index!=j).Select(t=>t.Kind))) return false;
                    var old = new MissionRoute(d,i+10,goal:goal,area:area,signalSteps:steps,expanded:false);
                    if (old.Segments.Any(t=>t.Traversal?.Course!=null || t.Traversal?.Passage>=Passage.Avalanche ||
                        t.Traversal?.Variant>0) || !TraversalTile.Crossings.Contains(old.Segments[j].Traversal)) return false;
                }
                else kinds.Add(s.Kind);
                zones.Add(s.Zone);
                if (s.Floor[0].StartX != 0 || s.Floor[^1].EndX != MissionRoute.Width) return false;
                if (s.Downhill || s.Trail)
                {
                    if (d.DestinationType is not (DestinationType.Planet or DestinationType.BarrenPlanet or DestinationType.MineralWorld)) return false;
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
                    if (s.Kind != "FlatRun" || !s.Wall) return false;
                    changes++;
                }
                if (s.Traversal is { IsCrossing: true })
                {
                    if (route.Segments[j-1].Transition || !s.Floor.Zip(s.Floor.Skip(1)).Any(p => p.First.EndX < p.Second.StartX)) return false;
                }
            }
            if (changes != route.Zones.Length-1) return false;
        }
        GD.Print($"{samples} regular routes and {samples} approaches: {zones.Count} biomes, {kinds.Count} segment designs, {passages.Count} passages across {passageZones.Count} biomes");
        GD.Print($"Regional layouts: {fields.Count}, rail courses: {courses.Count}, rail biomes: {courses.Select(c=>c.Item1).Distinct().Count()}");
        GD.Print("Grind biomes: ",string.Join(", ",grindZones),"; missing: ",
            string.Join(", ",TraversalTile.GrindLines.Where(t => !kinds.Contains(t.Name)).Select(t => t.Name)));
        return zones.Count == Enum.GetValues<Biome>().Length && grindZones.SetEquals(zones) && kinds.Count == 128 &&
            fields.Count==21 && courses.Select(c=>c.Item1).Distinct().Count()==zones.Count &&
            courses.Select(c=>c.Item2).Distinct().Count()==RailCourse.Count &&
            designs.SetEquals(TraversalTile.RegionalLines.Values) &&
            eventKinds.Count == Enum.GetValues<RideEvent>().Length-1 &&
            rapids.SetEquals([Biome.Jungle,Biome.Hills,Biome.Caves,Biome.Wildwood,Biome.Mountain,Biome.Caldera,Biome.IceFjord]) &&
            powder.SetEquals([Biome.Mountain,Biome.IceFjord]) &&
            passageZones.SetEquals(zones) && passages.Count == Enum.GetValues<Passage>().Length-1 &&
            TraversalTile.GrindLines.All(t => kinds.Contains(t.Name)) &&
            kinds.Contains("SteepRampDesc45") && kinds.Contains("SteepRampAsc45");
    }

    public Vector2[] Gaps(World world) => world.ActiveLevel.TileGenerator.ActiveTiles
        .Where(t => t.CrossingHint.Length > 0)
        .SelectMany(t => t.FloorSegments.Zip(t.FloorSegments.Skip(1))
            .Where(p => p.First.EndX < p.Second.StartX)
            .Select(p => new Vector2(t.Position.X+p.First.EndX,t.Position.X+p.Second.StartX))).ToArray();

    private static bool CheckPlanet(DiscoveryRecord site)
    {
        var deposits = new HashSet<MineralType> {site.PrimaryMineral,site.SecondaryMineral};
        if (site.ThirdMineral is { } third && !deposits.Add(third)) return false;
        if (MineralWheel.Distance(site.PrimaryMineral,site.SecondaryMineral)!=1 ||
            deposits.Any(m => MineralWheel.Distance(site.PrimaryMineral,m)>1)) return false;
        var sources = new HashSet<MineralType>();
        var factions = new HashSet<Faction>();
        for (int i=0;i<site.Areas.Length;i++)
        {
            var run = new MissionRunData { Route = new MissionRoute(site,731,area:i),
                PrimaryMineral = site.PrimaryMineral, SecondaryMineral = site.SecondaryMineral };
            if (run.Route.Owner is not { } owner || owner != Faction.Owner(site,i) ||
                !deposits.Contains(owner.Mineral) || run.Route.Itinerary != MissionRoute.Preview(site,i)) return false;
            var expected = i is 1 or 3 && Faction.Rival(site) != null ? site.SecondaryMineral : site.PrimaryMineral;
            if (owner.Mineral != expected || site.ThirdMineral is { } extra &&
                run.Route.Zones.Any(z => run.LocalMineral(z)==extra) != (i>=2)) return false;
            factions.Add(owner);
            foreach (var zone in run.Route.Zones)
            {
                if (run.LocalMineral(zone) is not { } mineral) return false;
                sources.Add(mineral);
            }
        }
        return sources.SetEquals(deposits) && factions.Count == (Faction.Rival(site)==null ? 1 : 2);
    }

    private static bool CheckSurveys()
    {
        var data = new GameData { CampaignVersion = 1 };
        var generator = new DiscoveryGenerator();
        for (int sector=0;sector<=Campaign.Last;sector++)
        {
            data.Sector = sector;
            // Keep previous sectors on the chart. Survey order is local to each one.
            DiscoveryRecord Survey()
            {
                var (kind,pair) = Campaign.NextDestination(data);
                var site = generator.GenerateDiscovery(ProbeTier.Basic,kind,pair,sector);
                Campaign.Survey(data,site,100);
                data.Discoveries.Add(site);
                return site;
            }
            var first = Enumerable.Range(0,5).Select(_ => Survey()).ToArray();
            if (first[0].DestinationType != DestinationType.Planet || first[0].PrimaryMineral != Campaign.SectorMinerals[sector] ||
                first.Where(s => s.IsPlanet).Any(s => !CheckPlanet(s)) ||
                first.SelectMany(s => s.Areas).Select(a => a.Goal).Distinct().Count()!=MissionRoute.Goals.Length ||
                !first.Skip(1).Select(s => s.DestinationType).ToHashSet().SetEquals(
                    [DestinationType.MineralWorld,DestinationType.Asteroid,DestinationType.BarrenPlanet,DestinationType.RivalShip]))
                return false;
            // A pre-expansion slot can already have five ordinary destinations.
            foreach (var site in first) site.DestinationType = DestinationType.Planet;
            var cycle = Enumerable.Range(0,12).Select(_ => Survey()).ToArray();
            if (cycle.Where(s => s.IsPlanet).Any(s => !CheckPlanet(s)) ||
                !cycle.Any(s => s.DestinationType==DestinationType.Asteroid) ||
                !cycle.Any(s => s.DestinationType==DestinationType.BarrenPlanet) ||
                !cycle.Any(s => s.DestinationType==DestinationType.RivalShip && s.Areas.Any(a => a.Goal==MissionGoal.Siege)) ||
                !cycle.Where(s => s.DestinationType==DestinationType.MineralWorld)
                    .SelectMany(s => new[]{s.PrimaryMineral,s.SecondaryMineral}).ToHashSet().SetEquals(Enum.GetValues<MineralType>()))
                return false;
        }
        return true;
    }

    // Fund probes on the isolated slot. Use the normal survey, save, reload
    // and Bridge launch paths so a fixture cannot conceal a missing destination.
    public bool SurveyFrontier(GameState state)
    {
        if (!GameState.Smoke || state.FullKit || state.Data.Discoveries.Count != 0 || !CheckSurveys()) return false;
        var first = state.GenerateDiscovery(ProbeTier.Basic);
        if (!state.PrepareMission(first.Id) || !state.ConfirmLanding()) return false;
        state.CompleteActiveMission(new Dictionary<MineralType,int>(),50);
        for (int i=1;i<=9;i++) if (state.GenerateDiscovery(ProbeTier.Basic)==null) return false;
        static IEnumerable<(string,MissionGoal,string,Faction)> Chart(GameData data) =>
            data.Discoveries.SelectMany(d => d.Areas.Select((a,i) => (d.Id,a.Goal,MissionRoute.Preview(d,i),Faction.Owner(d,i))));
        var chart = Chart(state.Data).ToArray();
        state.Call("LoadData");
        var sites = state.Data.Discoveries;
        return chart.SequenceEqual(Chart(state.Data)) &&
            sites[2].DestinationType == DestinationType.Asteroid && sites[3].DestinationType == DestinationType.BarrenPlanet &&
            sites.Count(d => d.DestinationType==DestinationType.RivalShip && d.Areas.Any(a=>a.Goal==MissionGoal.Siege)) == 2 &&
            sites.Where(d => d.DestinationType==DestinationType.MineralWorld)
                .SelectMany(d => new[]{d.PrimaryMineral,d.SecondaryMineral}).ToHashSet().SetEquals(Enum.GetValues<MineralType>());
    }

    public Vector2I Landing(GameState state,int ordinal,bool reverse)
    {
        var site = state.Data.Discoveries[ordinal];
        int area = 0;
        if (ordinal==4) area = Array.FindIndex(site.Areas,a=>a.Goal==MissionGoal.Siege);
        if (ordinal==9) area = 1-Array.FindIndex(state.Data.Discoveries[4].Areas,a=>a.Goal==MissionGoal.Siege)%2;
        if (reverse) area = site.DestinationType==DestinationType.RivalShip ? (area+2)%4 : 1;
        return new(state.GetDiscoveries().ToList().IndexOf(site),area);
    }

    public bool CheckFrontier(GameState state,World world,int ordinal,bool reverse)
    {
        var site = state.Data.Discoveries[ordinal];
        var run = state.ActiveMission;
        var route = run.Route;
        if (run.DiscoveryId != site.Id || run.AreaIndex!=Landing(state,ordinal,reverse).Y ||
            route.Owner != Faction.Owner(site,run.AreaIndex) || run.RobotColors != route.Owner?.Paint ||
            !CheckDeck(world) || route.Itinerary != MissionRoute.Preview(site,run.AreaIndex) ||
            route.Segments[^3].Traversal!=TraversalTile.RegionalLines[route.Zones[^1]]) return false;
        var actors = world.ActiveLevel.GetNode<Node2D>("SpawnedActors").GetChildren();
        if (route.Owner is not { } faction || !CheckPatrolAndSeams(state,world)) return false;
        if (ordinal==4 && !reverse && (run.Goal!=MissionGoal.Siege || world.ActiveLevel.Marks.Count!=2 || world.CanExtract())) return false;
        foreach (var zone in route.Zones)
        {
            if (MissionRoute.Deposit(zone) is not { } mineral) continue;
            int matching = actors.OfType<MineralPickup>().Count(item => item.Mineral==mineral &&
                route.Segments[(int)(item.Position.X/MissionRoute.Width)].Zone==zone);
            if (matching < 4) return false;
            if (zone==Biome.Dynamo && !actors.OfType<ShockHazard>().Any()) return false;
        }
        GD.Print($"{site.DisplayName} / {faction.Name} / {route.Itinerary} / {run.Goal}");
        return true;
    }

    public bool CheckPatrolAndSeams(GameState state, World world)
    {
        if (!GameState.Smoke || state.ActiveMission is not { } run || run.Route.Owner is not { } faction) return false;
        var actors = world.ActiveLevel.GetNode("SpawnedActors").GetChildren();
        if (!actors.OfType<EnemyBase>().Any() || actors.OfType<EnemyBase>().Any(m => m.RobotColors != faction.Paint)) return false;
        if (!run.Route.Planet) return true;
        var sampled = new HashSet<Biome>();
        // Choice caches and mission keys have their own rewards. Check the loose ore.
        foreach (var item in actors.OfType<MineralPickup>().Where(p => p.IsInGroup("salvage")))
        {
            var zone = run.Route.Segments[(int)(item.Position.X/MissionRoute.Width)].Zone;
            if (run.LocalMineral(zone) != item.Mineral) return false;
            sampled.Add(zone);
        }
        return sampled.SetEquals(run.Route.Zones);
    }

    public string PatrolSalvage(GameState state, World world)
    {
        if (!GameState.Smoke || state.ActiveMission?.Route.Owner is not { } faction) return "";
        var level = world.ActiveLevel;
        var guard = level.GetNode("SpawnedActors").GetChildren().OfType<RaiderEnemy>().First();
        guard.GlobalPosition = world.Player.GlobalPosition + new Vector2(64,-20);
        guard.TakeDamage(9999,world.Player);
        var drops = level.GetChildren().OfType<LootPickup>().ToArray();
        if (!drops.Any(p => p.PickupType==LootPickupType.Scrap) ||
            drops.Where(p => p.PickupType==LootPickupType.Mineral).Single() is not { MineralAmount:1 } ore ||
            ore.Mineral!=faction.Mineral) return "";
        return faction.Mineral.ToString();
    }

    public bool PrepareSlope(GameState state, string name)
    {
        if (!OS.GetCmdlineUserArgs().Contains("--mission-smoke")) return false;
        var zone = Enum.Parse<Biome>(name);
        var d = state.GenerateDiscovery(ProbeTier.Basic);
        d.DifficultyTier = 2;
        d.DestinationType = zone switch
        {
            Biome.Barrens => DestinationType.BarrenPlanet,
            Biome.SunDunes or Biome.IceFjord => DestinationType.MineralWorld,
            _ => DestinationType.Planet
        };
        if (MissionRoute.Regions[(int)zone].Mineral is { } mineral)
        {
            d.PrimaryMineral = mineral;
            d.SecondaryMineral = MineralWheel.Neighbor(mineral,true);
        }
        d.EnvironmentTheme = zone switch
        {
            Biome.Mountain or Biome.IceFjord => EnvironmentTheme.Frozen,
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

    // Compare first-use stalls with the same inputs after the .NET runtime
    // has compiled the code on the game thread.
    public double CompilationMs() => System.Runtime.JitInfo.GetCompilationTime(currentThread:true).TotalMilliseconds;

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
        foreach (var line in TraversalTile.BonusEvents)
        {
            Add(line);
            if (line == TraversalTile.Relay) Add(TraversalTile.LedgeTransfer);
        }
        Add(TraversalTile.Parkour);
        Add(TraversalTile.Damage);
        segments.Add(flat);
        return true;
    }

    public bool PreparePassages(GameState state)
    {
        if (!PrepareGallery(state)) return false;
        // Isolate landings and fall damage from optional scouts. PatrolSmoke covers combat.
        state.ActiveMission.EnemyDensity = 0;
        var route = state.ActiveMission.Route.Segments;
        route.Clear();
        route.Add(new(Biome.Hills,"FlatRun",LevelTile.GetDefaultFloorSegments("FlatRun"),false));
        void Add(Biome zone,Passage kind)
        {
            var line = PassageTile.Design(kind,zone);
            route.Add(new(zone,line.Name,line.Floor,false,line));
        }
        Add(Biome.Jungle,Passage.Falls);
        Add(Biome.Industrial,Passage.Lift);
        Add(Biome.Station,Passage.Gravity);
        Add(Biome.City,Passage.Portal);
        Add(Biome.Caves,Passage.Hatch);
        var gap = TraversalTile.Crossings[0];
        route.Add(new(Biome.Hills,gap.Name,gap.Floor,false,gap));
        route.Add(new(Biome.Jungle,"MultiLevel",LevelTile.GetDefaultFloorSegments("MultiLevel"),false));
        route.Add(new(Biome.Ruins,"FlatRun",LevelTile.GetDefaultFloorSegments("FlatRun"),true));
        Add(Biome.Jungle,Passage.Rapids);
        Add(Biome.Caldera,Passage.Rapids);
        Add(Biome.IceFjord,Passage.Rapids);
        Add(Biome.Wildwood,Passage.LiftFalls);
        Add(Biome.Caves,Passage.GateFalls);
        Add(Biome.Caldera,Passage.GateFalls);
        Add(Biome.IceFjord,Passage.LiftFalls);
        Add(Biome.Mountain,Passage.PowderFalls);
        route.Add(new(Biome.Caves,"FlatRun",LevelTile.GetDefaultFloorSegments("FlatRun"),false));
        return true;
    }

    private static int FieldVariant => OS.GetCmdlineUserArgs().Contains("--layout=1") ? 1 :
        OS.GetCmdlineUserArgs().Contains("--layout=2") ? 2 : 0;

    public bool PrepareFields(GameState state)
    {
        if (!PrepareGallery(state)) return false;
        var run = state.ActiveMission;
        run.GravityScale = 1;
        var segments = run.Route.Segments;
        segments.Clear();
        // Leave a full tile either side for the neighboring skyline and wildlife.
        foreach (var zone in new[] { Biome.Asteroid, Biome.Underwater, Biome.Caldera, Biome.SunDunes })
        {
            var flat = new MissionRoute.Segment(zone,"FlatRun",LevelTile.GetDefaultFloorSegments("FlatRun"),false);
            var line = PassageTile.Design(PassageTile.LocalField(zone),zone,variant:FieldVariant);
            segments.Add(flat);
            segments.Add(new(zone,line.Name,line.Floor,false,line));
            segments.Add(flat);
        }
        return true;
    }

    public bool PrepareMineralRails(GameState state)
    {
        // These eight real placement rolls give six local lines, plain steel
        // and a borrowed Lumen line at the desert / snow boundary.
        if (!GameState.Smoke || !state.PrepareReplay(false,"817089")) return false;
        var run = state.ActiveMission;
        run.GravityScale = 1;
        run.Modifiers.Clear();
        run.EnemyDensity = 0;
        var segments = run.Route.Segments;
        segments.Clear();
        var flat = new MissionRoute.Segment(Biome.Industrial,"FlatRun",LevelTile.GetDefaultFloorSegments("FlatRun"),false);
        segments.Add(flat);
        var line = new TraversalTile("Mineral test",
            [new(0,160,164,164),new(160,240,164,164),new(240,600,164,164),
                new(600,1120,164,164),new(1120,1280,164,164)],new(1100,86),[(1,3)],[]);
        foreach (var zone in new[] { Biome.Caldera,Biome.Wildwood,Biome.IceFjord,Biome.Dynamo,
            Biome.SunDunes,Biome.Abyss,Biome.Desert,Biome.Mountain })
            segments.Add(new(zone,line.Name,line.Floor,false,line));
        var rings = TraversalTile.UmbraParkour;
        segments.Add(new(Biome.Caves,rings.Name,rings.Floor,false,rings));
        segments.Add(new(Biome.Abyss,rings.Name,rings.Floor,false,rings));
        segments.Add(flat);
        return true;
    }

    public bool PrepareTransfers(GameState state,int sweep)
    {
        if (OS.GetCmdlineUserArgs().Contains("--campaign"))
        {
            if (!state.PrepareReplay(false,"731")) return false;
        }
        else if (!PrepareGallery(state)) return false;
        var run = state.ActiveMission;
        run.GravityScale = 1;
        run.EnemyDensity = 1;
        var segments = run.Route.Segments;
        segments.Clear();
        void Flat(Biome zone) => segments.Add(new(zone,"FlatRun",LevelTile.GetDefaultFloorSegments("FlatRun"),false));
        void Add(Biome zone,TraversalTile line) => segments.Add(new(zone,line.Name,line.Floor,false,line));
        Flat(Biome.Mountain);
        if (sweep==-2)
        {
            foreach (var (zone,variant) in new[] { (Biome.City,RailCourse.Helix),(Biome.Barrens,RailCourse.Breakaway),
                (Biome.Jungle,RailCourse.Split),(Biome.Caldera,RailCourse.Vents),(Biome.IceFjord,RailCourse.Cascade) })
                Add(zone,RailCourse.Design(zone,variant));
        }
        else if (sweep<0)
        {
            foreach (var zone in new[] { Biome.Mountain,Biome.Barrens,Biome.Wildwood })
                Add(zone,PassageTile.Design(PassageTile.LocalField(zone),zone,variant:FieldVariant));
            foreach (var (zone,variant) in new[] { (Biome.Mountain,0),(Biome.Jungle,1),(Biome.IceFjord,2) })
                Add(zone,RailCourse.Design(zone,variant));
        }
        else foreach (var zone in Enum.GetValues<Biome>())
            Add(zone,RailCourse.Design(zone,sweep));
        if (sweep==-1)
        {
            // The first optional line rolls sticky with seed 5. Include
            // both banks and a standard deck under the whole chain.
            run.RunSeed = 5;
            Add(Biome.Abyss,new TraversalTile("Long grind",
                [new(0,100,164,164),new(100,352,164,164),new(352,656,164,80),new(656,922,80,164),
                    new(922,1180,164,164),new(1180,1280,164,164)],new(1120,108),[(1,4)],[]));
        }
        Flat(Biome.IceFjord);
        return true;
    }

    public int HighRoadCargo(World world) =>
        world.CollectedMinerals.GetValueOrDefault(MineralWheel.Opposite(GetNode<GameState>("/root/GameState").ActiveMission.PrimaryMineral));

    public void HighlightTransfers()
    {
        if (!GameState.Smoke) return;
        var settings = GetNode<GameState>("/root/GameState").Settings;
        settings.Contrast = settings.ReducedMotion = settings.ReducedFlash = true;
    }

    // Step a spare guard while the player is still on the starting deck.
    // Leave the actual patrol and its rewards intact for the riding checks.
    public bool CheckRivalMotion(LevelTile tile)
    {
        if (!GameState.Smoke) return false;
        var home = tile.CourseEntry.Landing;
        var guard = GD.Load<PackedScene>("res://scenes/enemies/BiomeMob.tscn").Instantiate<BiomeMob>();
        guard.Configure(MobRoster.RailPatrol(tile.Zone).Rider,false,100);
        guard.GuardTransfer(home);
        AddChild(guard);
        try
        {
            float Step()
            {
                var from = guard.Position;
                guard._Process(1.0/60);
                return from.DistanceTo(guard.Position);
            }
            float normal = Step();
            guard.Chill(2);
            for (int i=0;i<5;i++)
                if (normal<=0 || Mathf.Abs(Step()/normal-.6f)>.01f) return false;

            // Return home from the far line. A hit during the jump must not
            // throw the board off its arc or restart the flight at the apex.
            guard.GuardTransfer(home.Landing);
            Step();
            if (!guard.Transferring) return false;
            guard.TakeDamage(1);
            int ticks = 1;
            while (guard.Transferring && ticks<70)
            {
                if (Step()>14) return false;
                ticks++;
            }
            // A .68 s arc at 60% speed takes 68 physics ticks.
            return ticks is 68 or 69 && guard.GroundContact().Foot.DistanceTo(home.StartPoint+Vector2.Right*37)<.02f;
        }
        finally { guard.Free(); }
    }

    public bool CheckPatrol(World world,LevelTile tile)
    {
        var guards = world.ActiveLevel.GetNode("SpawnedActors").GetChildren().OfType<BiomeMob>()
            .Where(m=>m.GuardedTile==tile).ToArray();
        var (rider,flyer) = MobRoster.RailPatrol(tile.Zone);
        if (guards.Length!=2 || !guards.Any(g=>g.Species==flyer && g.IsFlyer && g.AirTarget) ||
            guards.SingleOrDefault(g=>g.Grinding) is not { } mob || mob.Species!=rider || mob.AirTarget) return false;
        var foot = mob.GroundContact().Foot;
        var rails = tile.GetChildren().OfType<GrindRail>().ToArray();
        return rails.Length==(tile.CourseVariant is RailCourse.Split or RailCourse.Cascade ? 12 : 9) &&
            rails.All(r=>r.IsWorn==(tile.CourseVariant==RailCourse.Breakaway && r.CourseLine==1) && r.IsSticky!=r.IsWorn) &&
            rails.Any(r=>r.CourseLine==2 && foot.DistanceTo(r.GetPointAtProgress(r.GetProgressAtPoint(foot)))<.02f);
    }

    // Compare the same take, pitch and gain in every gallery biome.
    public void SnapRail(World world)
    {
        if (GameState.Smoke) world.Sounds.Play(GameAudio.Cue.Snap);
    }

    public bool PrepareGallery(GameState state) => PrepareLandscape(state,57);

    public bool PrepareRideWalls(GameState state)
    {
        if (!PrepareGallery(state)) return false;
        var mission = state.ActiveMission;
        mission.Practice = true;
        mission.Modifiers.Clear();
        var route = mission.Route.Segments;
        route.Clear();
        var flat = new MissionRoute.Segment(Biome.Hills,"FlatRun",LevelTile.GetDefaultFloorSegments("FlatRun"),false);
        // An odd stride flips the tile seed parity on the second circuit.
        for (int pass=0;pass<2;pass++)
        {
            route.Add(flat);
            foreach (var zone in Enum.GetValues<Biome>())
                route.Add(flat with { Zone = zone, Transition = true, Wall = true });
        }
        route.Add(flat);
        return true;
    }

    public bool PrepareWildlife(GameState state)
    {
        if (!PrepareGallery(state)) return false;
        // Keep the tile loot, pads and rails, but remove the survey-dependent
        // patrol and mineral rolls that can fill a gallery animal's entire run.
        var mission = state.ActiveMission;
        mission.Practice = true;
        mission.Modifiers.Clear();
        var route = mission.Route.Segments;
        route.Clear();
        var flat = new MissionRoute.Segment(Biome.Hills,"FlatRun",LevelTile.GetDefaultFloorSegments("FlatRun"),false);
        foreach (var zone in Enum.GetValues<Biome>()) route.Add(flat with { Zone = zone });
        route.AddRange(DownhillRun.Create(Biome.Hills,new System.Random(57)));
        route.Add(new(Biome.Hills,"GapJump",LevelTile.GetDefaultFloorSegments("GapJump"),false));
        route.Add(flat);
        return true;
    }

    public bool PrepareEscape(GameState state)
    {
        // One uninterrupted chase through every biome and onto a descent.
        if (!PrepareWildlife(state)) return false;
        var mission = state.ActiveMission;
        mission.Practice = false;
        mission.Goal = MissionGoal.Escape;
        mission.EnemyDensity = 0;
        return true;
    }

    public bool PrepareLandscape(GameState state,int seed)
    {
        if (!OS.GetCmdlineUserArgs().Contains("--mission-smoke")) return false;
        var d = state.GenerateDiscovery(ProbeTier.Basic);
        d.Seed = seed;
        d.EnvironmentTheme = EnvironmentTheme.Rocky;
        if (!state.PrepareMission(d.Id)) return false;
        var mission = state.ActiveMission;
        mission.RunSeed = 42;
        mission.Route = new MissionRoute(d,42);
        mission.Route.Segments.Clear();
        // Fixed reference shots, camera offsets and weather samples for the
        // original ten. FrontierSmoke visits the other twelve on real routes.
        foreach (var zone in Enum.GetValues<Biome>().Where(z => z<=Biome.City))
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
        var ravine = TraversalTile.Ravine with { GrindX = 885 };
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
        var run = GetNode<GameState>("/root/GameState").ActiveMission;
        var route = run.Route;
        MineralType? Deposit(int i) => i<0 || i>=tiles.Count ? null :
            run.LocalMineral(tiles[i].Zone) ?? MissionRoute.Regions[(int)tiles[i].Zone].Mineral;
        var space = world.GetWorld2D().DirectSpaceState;
        int seams = 0;
        for (int i=0;i<tiles.Count;i++)
        {
            var t = tiles[i];
            foreach (var rail in t.GetChildren().OfType<GrindRail>())
            {
                if (rail.Mineral.HasValue && rail.IsWorn) return false;
                if (route.MineralRails && rail.PrevRail==null && rail.CourseLine==0 && rail.Mineral is { } mineral &&
                    mineral!=Deposit(i) && mineral!=Deposit(i-1) && mineral!=Deposit(i+1)) return false;
                if (rail.NextRail is not { } next) continue;
                if (rail.Mineral!=next.Mineral) return false;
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
        for (int i=1;i<tiles.Count;i++)
        {
            if (tiles[i].CrossingHint.Length==0) continue;
            float lip = tiles[i].GetTileLeftX()+tiles[i].FloorSegments[0].EndX;
            if (tiles[i-1].GetChildren().OfType<LaunchPad>().Any(p =>
                lip-p.GlobalPosition.X-p.PadWidth/2 < MissionRoute.Width)) return false;
        }
        int expected = route.Segments.Count(s => s.Traversal is { } t &&
            (t.Chains.Any(c => c.First == 0) || t.Platforms.Any(p => p.Left == 0)));
        return seams == expected && tiles.Zip(tiles.Skip(1)).All(pair => pair.First.GetTileRightX() == pair.Second.GetTileLeftX()
            && Math.Abs(pair.First.Position.Y + pair.First.RightGroundY - (pair.Second.Position.Y + pair.Second.LeftGroundY)) < .01f);
    }
}
