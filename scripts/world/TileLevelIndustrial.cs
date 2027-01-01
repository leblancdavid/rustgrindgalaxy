using Godot;
using System.Collections.Generic;
using System.Linq;

public partial class TileLevelIndustrial : MissionLevel
{
    public TileLevelGenerator TileGenerator => GetNode<TileLevelGenerator>("TileGenerator");
    private string _template = "";
    // Retain shared scene wrappers across rapid mission changes and GC cycles.
    private static readonly Dictionary<string,PackedScene> ActorScenes = new();
    private static PackedScene ActorScene(string path)
    {
        if (!ActorScenes.TryGetValue(path,out var scene))
            ActorScenes[path] = scene = GD.Load<PackedScene>(path);
        return scene;
    }

    public override ExtractionZone GetExtractionZone() => GetNode<ExtractionZone>("ExtractionZone");

    public override List<PropTemplate> GetPropPalette() => _template switch
    {
        "surface_01" => PropPalettes.Surface,
        "derelict_01" => PropPalettes.Derelict,
        _ => PropPalettes.Industrial
    };

    // One draw per connected line, before hidden rails. Solo trials use the
    // campaign's mineral sequence and omit random wear.
    private static MineralType? RailMineral(MissionRunData mission,IReadOnlyList<LevelTile> tiles,int index,int roll)
    {
        if (roll>=8) return null;
        MineralType? Local(int i) => mission.LocalMineral(tiles[i].Zone) ?? MissionRoute.Regions[(int)tiles[i].Zone].Mineral;
        var home = Local(index);
        // Six local draws and two that can borrow from a different region at
        // the seam. Never introduce a mineral from elsewhere on the planet.
        if (roll>=6)
        {
            int other = index>0 && tiles[index-1].Zone!=tiles[index].Zone ? index-1 : index+1;
            if (other<tiles.Count && tiles[other].Zone!=tiles[index].Zone) return Local(other) ?? home;
        }
        return home;
    }

    private static void RollRailVariants(MissionRunData mission, IReadOnlyList<LevelTile> tiles)
    {
        if (mission.Opening || mission.Practice && mission.Race?.Solo != true) return;
        var variants = new System.Random((int)mission.RunSeed ^ 0x50494e4b);
        using var wear = new RandomNumberGenerator { Seed = (ulong)mission.RunSeed ^ 0x57454152UL };
        for (int index=1;index<tiles.Count;index++)
        {
            var tile = tiles[index];
            if (tile.CrossingHint.Length > 0 || tile.Event != RideEvent.None) continue;
            foreach (var rail in tile.GetChildren().OfType<GrindRail>())
            {
                if (rail.PrevRail != null || rail.IsWorn) continue;
                bool worn = !mission.Practice && wear.Randf() < .18f;
                var mineral = mission.Route.MineralRails ? RailMineral(mission,tiles,index,variants.Next(24)) :
                    mission.Route.Expanded && variants.Next(5)==0 ? MineralType.Umbra : (MineralType?)null;
                if (mineral.HasValue) rail.MakeMineral(mineral.Value);
                else if (worn) rail.MarkWorn();
            }
        }
    }

    public override void ApplyMission(MissionRunData mission)
    {
        _template = mission.LevelTemplateId;
        var generator = TileGenerator;
        var player = GetNode<PlayerController>("../../Player");
        var palette = LevelColorPalette.FromMinerals(mission.PrimaryMineral, mission.SecondaryMineral);
        generator.Initialize(player, this, mission.RunSeed ^ 0x51F15EED, palette);
        generator.SetExtractionZone(GetExtractionZone());
        generator.BuildRoute(mission.Route);
        RollRailVariants(mission,generator.ActiveTiles);

        using var rng = new RandomNumberGenerator { Seed = (ulong)mission.RunSeed };
        var pickup = ActorScene("res://scenes/world/MineralPickup.tscn");
        var hazard = ActorScene("res://scenes/world/ShockHazard.tscn");
        var raider = ActorScene("res://scenes/enemies/Raider.tscn");
        var drone = ActorScene("res://scenes/enemies/Drone.tscn");
        var combat = ActorScene("res://scenes/enemies/CombatDrone.tscn");
        var bomb = ActorScene("res://scenes/enemies/BombBot.tscn");
        var mobScene = ActorScene("res://scenes/enemies/BiomeMob.tscn");
        // Keep the original route, pickup and hazard rolls stable.
        using var mix = new RandomNumberGenerator { Seed = (ulong)mission.RunSeed ^ 0x4D4F42UL };
        var lastPick = new Dictionary<(Biome? Zone, bool Air), bool>();
        EnemyBase Choose(PackedScene fallback, Biome zone, bool air)
        {
            var roll = mix.Randf();
            if (roll < .25f) return fallback.Instantiate<EnemyBase>();
            // Alternate within each pool so even short biome stretches show both species.
            bool common = roll < .4f;
            (Biome?, bool) key = (common ? null : zone, air);
            bool alternate = lastPick.TryGetValue(key, out var previous) ? !previous : roll < (common ? .325f : .7f);
            lastPick[key] = alternate;
            var local = alternate ? MobRoster.Alternates[zone] : MobRoster.Locals[zone];
            var species = common
                ? (air ? (alternate ? MobRoster.CommonFlyer : MobRoster.CommonAir)
                       : (alternate ? MobRoster.CommonRunner : MobRoster.CommonGround))
                : (air ? local.Air : local.Ground);
            var mob = mobScene.Instantiate<BiomeMob>();
            mob.Configure(species, air, mission.Power);
            return mob;
        }
        var actors = GetNode<Node2D>("SpawnedActors");
        if (mission.Race != null)
        {
            PlaceOverlook(mission,null,pickup);
            return;
        }
        if (mission.Prologue)
        {
            // Lead the rider out of the shaft, then trace the high ore line.
            void Crystal(int stretch, int x, int y)
            {
                var sample = pickup.Instantiate<MineralPickup>();
                sample.Mineral = stretch == 0 ? MineralType.Umbra : MineralType.Cinder;
                sample.Position = generator.ActiveTiles[stretch].Position + new Vector2(x,y);
                actors.AddChild(sample);
            }
            foreach (int x in new[] { 350, 460, 570 }) Crystal(0,x,148);
            foreach (int x in new[] { 420, 570, 720, 870 }) Crystal(2,x,100);
            var sentry = raider.Instantiate<RaiderEnemy>();
            sentry.Name = "DamagedSentry";
            sentry.Position = generator.ActiveTiles[1].Position + new Vector2(930,164);
            sentry.MaxHealth = 1;
            sentry.ContactDamage = 0;
            sentry.MoveSpeed = sentry.ChaseSpeed = sentry.DetectionRange = 0;
            actors.AddChild(sentry);
            return;
        }
        if (mission.Practice)
        {
            foreach (int x in new[] { 240, 660 })
            {
                var target = raider.Instantiate<RaiderEnemy>();
                target.Name = x == 240 ? "FixedTarget" : "MovingTarget";
                target.MaxHealth = 1000000;
                target.ContactDamage = 0;
                target.KnockbackResistance = 1;
                target.MoveSpeed = target.ChaseSpeed = target.DetectionRange = 0;
                target.Position = new(x,145);
                actors.AddChild(target);
            }
            return;
        }
        var count = 0;
        int nextGuard = 0, nextScout = 2;
        using var extras = new RandomNumberGenerator { Seed = (ulong)mission.RunSeed ^ 0x5041434BUL };
        // Special stretches roll independently of loot, traps and the ordinary patrol cadence.
        using var scouts = new RandomNumberGenerator { Seed = (ulong)mission.RunSeed ^ 0x53434F5554UL };
        int role = extras.RandiRange(0, 4);
        bool carrier = extras.Randf() < .5f;
        int nextExtra = 2;
        for (int index = 0; index < generator.ActiveTiles.Count; index++)
        {
            var tile = generator.ActiveTiles[index];
            var deposit = mission.LocalMineral(tile.Zone);
            foreach (var child in tile.GetChildren())
                if (child is LootProp loot)
                {
                    loot.SetMinerals(deposit ?? mission.PrimaryMineral,deposit ?? mission.SecondaryMineral);
                    if (loot.Type == LootType.MineralPatch) loot.SetMineral(deposit ?? mission.PrimaryMineral);
                }

            bool final = index == generator.ActiveTiles.Count - 1;
            if (tile.Transition || tile.Downhill || mission.Route.Segments[index].Traversal != null)
                PlaceScout(mission,tile,actors,mobScene,scouts);
            if (mission.Route.Segments[index].Traversal is { } line)
            {
                if (line.Event != RideEvent.None) continue;
                if (tile.IsRailCourse && mission.EnemyDensity>0)
                {
                    var pair = MobRoster.RailPatrol(tile.Zone);
                    var middle = tile.CourseEntry.Landing;
                    var last = middle;
                    while (last.Landing!=null) last = last.Landing;
                    foreach (var span in new[] { middle,last })
                    {
                        var rival = mobScene.Instantiate<BiomeMob>();
                        bool flyer = span==last;
                        rival.Configure(flyer ? pair.Flyer : pair.Rider,flyer,mission.Power);
                        rival.GuardTransfer(span);
                        rival.ConfigurePatrol(mission.PatrolRank);
                        actors.AddChild(rival);
                    }
                }
                if (mission.Opening && line == TraversalTile.Ravine)
                {
                    // The four middle spans are beyond tractor range from the deck.
                    foreach (var span in tile.GetChildren().OfType<GrindRail>().Where(r =>
                        r.Suspended && Mathf.Abs(r.Position.X-MissionRoute.Width/2f)<200))
                    {
                        var crystal = pickup.Instantiate<MineralPickup>();
                        crystal.Position = tile.Position + span.Position + new Vector2(0,-14);
                        crystal.Mineral = deposit ?? mission.SecondaryMineral;
                        actors.AddChild(crystal);
                    }
                    continue;
                }
                if (Fork == null && TraversalTile.GrindLines.Contains(line))
                {
                    PlaceFork(tile,line,mission,actors,pickup,player.GetParent<World>());
                    continue;
                }
                var prize = pickup.Instantiate<MineralPickup>();
                prize.Position = tile.Position + line.Prize;
                actors.AddChild(prize);
                prize.SetMineral(deposit ?? mission.SecondaryMineral);
                continue;
            }
            bool salvage = MissionRoute.NeedsCargo(mission.Goal);
            int drops = index == 0 ? (salvage ? 1 : 4) : rng.Randf() < .7f * mission.PickupDensity ? 1 : 0;
            if (salvage && index >= 6 && count < mission.MaterialTarget)
                drops = Mathf.Max(1, drops);
            if (mission.Modifiers.Contains(MissionModifierType.RichVeins) && index % 4 == 2) drops++;
            // The local seam adds a reachable sample even on a dry loot roll.
            // Keep the original quota and leave room at the opening spawn.
            if (MissionRoute.Deposit(tile.Zone).HasValue && index>0 && !final) drops++;
            // Every newly entered planetary biome exposes at least one ground
            // crystal, even when the normal roll on the flat border was dry.
            bool sample = tile.Transition && deposit.HasValue && drops == 0;
            if (sample) drops = 1;
            // Leave enough on the final flat stretch for a ground-only run.
            if (salvage && final) drops = Mathf.Max(drops,mission.MaterialTarget-count);
            for (int j = 0; j < drops; j++)
            {
                float x = index == 0 ? 240 + j * 240 : sample ? 220 : drops > 2 ? 180 + j*110 :
                    220 + j * 740 + rng.RandiRange(-80,80);
                var y = tile.GetGroundYAt(x);
                if (y == -1) continue;
                var item = pickup.Instantiate<MineralPickup>();
                item.Position = tile.Position + new Vector2(x, y - 14);
                actors.AddChild(item);
                item.SetMineral(deposit ?? (count%2 == 0 ? mission.PrimaryMineral : mission.SecondaryMineral));
                count++;
            }

            if (salvage && index > 0 && index%3 == 1)
            {
                // A charged jump or upper line is worth two ground pickups.
                float height = tile.GetGroundYAt(630);
                if (height != -1)
                {
                    var high = pickup.Instantiate<MineralPickup>();
                    high.Amount = 2;
                    high.Position = tile.Position+new Vector2(630,height-98);
                    actors.AddChild(high);
                    high.SetMineral(deposit ?? mission.SecondaryMineral);
                }
            }
            if (tile.Transition || tile.Downhill) continue;
            if (final && mission.HasBoss)
            {
                // The regular cadence skips the last tile. Respawn just outside
                // the arena so a death doesn't repeat the approach.
                generator.PlaceBeacon(tile);
                Boss = combat.Instantiate<CombatDroneEnemy>();
                Boss.Name = "Guardian";
                Boss.Position = tile.Position + new Vector2(680, 64);
                Boss.ConfigureBoss(mission.Goal == MissionGoal.Boss, mission.DifficultyTier, mission.Sector);
                if (mission.Power > 0)
                    Boss.MaxHealth = Mathf.RoundToInt((mission.Finale ? 460 : Boss.IsWarden ? 300 : 160) * mission.Power / 100f);
                actors.AddChild(Boss);
                continue;
            }
            int guardX = index < 3 || final ? 950 : rng.RandiRange(740,1080);
            var floor = tile.GetGroundYAt(guardX);
            bool hasGuard = floor != -1 && (final || index >= nextGuard || rng.Randf() < mission.EnemyDensity * .2f);
            if (hasGuard)
            {
                nextGuard = index + rng.RandiRange(2,4);
                var scene = final || index > 3 && rng.Randf() < .2f ? bomb : raider;
                var guard = index == 0 || final ? scene.Instantiate<EnemyBase>() : Choose(scene, tile.Zone, false);
                guard.Position = tile.Position + new Vector2(guardX, floor - (guard is RaiderEnemy ? 0 : 12));
                guard.DetectionRange = 0.5f;
                if (mission.Power > 0 && guard is not BiomeMob) guard.MaxHealth = Mathf.RoundToInt((guard is BombBot ? 20 : 40) * mission.Power / 100f);
                guard.ConfigurePatrol(mission.PatrolRank);
                if (mission.Opening && index == 0 && guard is RaiderEnemy practice)
                {
                    practice.MoveSpeed = practice.ChaseSpeed = 0;
                    practice.DetectionRange = 0;
                    practice.ContactDamage = 0;
                    practice.MaxHealth = 1;
                }
                actors.AddChild(guard);
            }
            bool hasScout = index == 1 || index >= nextScout || index > 2 && rng.Randf() < mission.EnemyDensity * .18f;
            if (hasScout)
            {
                if (index >= nextScout) nextScout = index + rng.RandiRange(2,4);
                var scene = index == 1 || rng.Randf() < (mission.Sector == 5 ? .7f : .32f) ? combat : drone;
                var scout = index == 1 ? scene.Instantiate<EnemyBase>() : Choose(scene, tile.Zone, true);
                int scoutX = index < 3 ? 600 : rng.RandiRange(380,710);
                var ground = tile.GetGroundYAt(scoutX);
                scout.Position = tile.Position + new Vector2(scoutX, (ground == -1 ? tile.LeftGroundY : ground) - 100);
                scout.DetectionRange = 0.5f;
                if (mission.Power > 0 && scout is not BiomeMob) scout.MaxHealth = Mathf.RoundToInt(20 * mission.Power / 100f);
                scout.ConfigurePatrol(mission.PatrolRank);
                actors.AddChild(scout);
            }

            // Fill an unused stretch without consuming any route, hazard or loot rolls.
            if (!final && index >= nextExtra && !(hasGuard && hasScout) && mission.EnemyDensity > 0)
            {
                int x = hasGuard ? 480 : 960;
                var pool = MobRoster.Reinforcements[tile.Zone];
                var species = role switch
                {
                    0 => pool.Heavy, 1 => pool.Swarm, 2 => pool.Runner, 3 => MobRoster.GroundPacks[tile.Zone],
                    _ => carrier ? MobRoster.Carrier : MobRoster.SiegeWalker
                };
                if (SpawnReinforcement(actors, species, tile, x, mission.Power, mission.PatrolRank))
                {
                    if (role == 4) carrier = !carrier;
                    role = (role + 1) % 5;
                    nextExtra = index + (mission.PatrolRank >= 3 || mission.EnemyDensity >= 1.4f ? 1 : 2);
                }
            }

            var trapY = tile.GetGroundYAt(340);
            if (trapY != -1 && index > 1 && !final &&
                (tile.Zone == Biome.Dynamo || rng.Randf() < mission.HazardDensity * .55f))
            {
                var trap = hazard.Instantiate<ShockHazard>();
                trap.Rotation = tile.GetGroundAngleAt(340);
                trap.Position = tile.Position + new Vector2(340,trapY) + Vector2.Up.Rotated(trap.Rotation)*8;
                actors.AddChild(trap);
                trap.SetTheme(mission.PaletteKey);
            }
        }
        // Add the optional line after the regular terrain, wear and quota rolls.
        PlaceOverlook(mission,actors,pickup);
        PlaceObjectives(mission,actors,player.GetParent<World>());
        foreach (var child in actors.GetChildren())
            if (child is EnemyBase enemy) _encounters.Add(enemy);
        if (mission.PatrolRank > 0 && mission.EnemyDensity > 0) PlaceBackup(mission,actors,mobScene,extras);
        UpdateEncounters(player.Position.X);
    }

    private static void PlaceScout(MissionRunData run,LevelTile tile,Node2D actors,PackedScene scene,RandomNumberGenerator rng)
    {
        // These encounters already supply their own enemies and track a specific wave.
        if (run.EnemyDensity <= 0 || tile.IsRailCourse ||
            tile.Event is RideEvent.Lockdown or RideEvent.Intercept or RideEvent.Damage) return;
        var passage = tile as PassageTile;
        float chance = run.Opening ? .15f : tile.CrossingHint.Length > 0 ? .28f :
            passage?.Kind is Passage.Gravity or Passage.LowGravity or Passage.ZeroG ? .65f : .42f;
        if (rng.Randf() >= Mathf.Min(.85f,chance*run.EnemyDensity)) return;

        // A flyer can patrol the route over a gap. Give lifts and forced transfers
        // room to release the rider, and put cliff patrols in the descent itself.
        float x = passage?.Kind switch
        {
            Passage.Gravity or Passage.Lift or Passage.Portal => rng.RandiRange(1000,1100),
            Passage.Hatch => rng.RandiRange(600,780),
            Passage.ZeroG => rng.RandiRange(480,920),
            _ when passage is { BigDrop:true } => Mathf.Lerp(passage.PoolX,passage.PoolEnd,.46f),
            _ when tile.CrossingHint.Length > 0 => 1060,
            _ => rng.RandiRange(440,960)
        };
        float y = tile.GetGroundYAt(x) - 108;
        if (passage is { BigDrop:true }) y = Mathf.Lerp(passage.Lip.EndY,passage.Basin.StartY,.52f);
        var scout = LocalPatrol(run,tile,actors,scene,rng,true,new(x,y));
        scout.AddToGroup("route_scouts");
    }

    private static BiomeMob LocalPatrol(MissionRunData run,LevelTile tile,Node2D actors,PackedScene scene,
        RandomNumberGenerator rng,bool air,Vector2 position)
    {
        var pair = rng.Randf() < .5f ? MobRoster.Locals[tile.Zone] : MobRoster.Alternates[tile.Zone];
        var mob = scene.Instantiate<BiomeMob>();
        mob.Configure(air ? pair.Air : pair.Ground,air,run.Power);
        mob.DetectionRange = .5f;
        mob.ConfigurePatrol(run.PatrolRank);
        mob.Position = tile.Position+position;
        actors.AddChild(mob);
        return mob;
    }

    // Fill the widest opening on a combat deck. Leave the checkpoint approach,
    // marked targets and the run-up to a gap clear of the extra patrol.
    private void PlaceBackup(MissionRunData run,Node2D actors,PackedScene scene,RandomNumberGenerator rng)
    {
        var tiles = TileGenerator.ActiveTiles;
        for (int i=1;i<tiles.Count-1;i++)
        {
            if (!run.Route.CanPlaceTarget(i) || tiles[i+1].CrossingHint.Length>0) continue;
            var tile = tiles[i];
            float left = tile.Position.X;
            bool Here(Node2D n) => n.Position.X-left is >= 0 and < MissionRoute.Width;
            if (Marks.Any(Here)) continue;
            var patrol = _encounters.Where(Here).ToArray();
            if (patrol.Length >= 3 || patrol.Length > 0 && rng.Randf() > .16f + .25f*run.PatrolRank) continue;
            int x = 0;
            float room = 230;
            for (int candidate=420;candidate<=1060;candidate+=80)
            {
                if (tile.GetGroundYAt(candidate)==-1) continue;
                float space = patrol.Length==0 ? 640-Mathf.Abs(740-candidate)
                    : patrol.Min(m => Mathf.Abs(m.Position.X-left-candidate));
                if (space > room) (x,room) = (candidate,space);
            }
            if (x==0) continue;
            bool air = !patrol.Any(e => e is DroneEnemy or CombatDroneEnemy or BiomeMob { IsFlyer:true });
            _encounters.Add(LocalPatrol(run,tile,actors,scene,rng,air,new(x,tile.GetGroundYAt(x)-(air ? 118 : 12))));
        }
    }

    internal readonly HashSet<Node2D> Marks = new();
    internal string MarkName { get; private set; } = "";

    private void PlaceOverlook(MissionRunData run,Node2D actors,PackedScene pickup)
    {
        if (run.Opening || run.Route.Segments.Count<=12) return;
        var borders = TileGenerator.ActiveTiles.Where(t => t.Transition && t.HasNode("Rail")).ToArray();
        if (borders.Length==0) return;
        var tile = borders[(int)((uint)run.Route.LandscapeSeed%borders.Length)];
        var rail = GrindRail.Create();
        rail.Name = "Overlook";
        rail.Position = new(814,tile.LeftGroundY-122);
        rail.Width = 534;
        rail.BaseSpeed = 228;
        rail.Finish = MissionRoute.Habitat(tile.Zone) switch
        {
            Biome.Jungle or Biome.Hills => GrindRail.Surface.Vine,
            Biome.Mountain => GrindRail.Surface.IceShelf,
            Biome.Caves or Biome.Ruins or Biome.Underwater => GrindRail.Surface.Geode,
            _ => GrindRail.Surface.Induction
        };
        tile.AddChild(rail);
        if (actors==null) return;
        var cache = pickup.Instantiate<MineralPickup>();
        cache.Name = "HiddenCache";
        cache.Concealed = true;
        cache.Amount = 3;
        cache.Mineral = run.SecondaryMineral;
        cache.Position = tile.Position + rail.Position + new Vector2(176,-14);
        cache.Collected = () => GetNode<World>("../..").HudLayer.Notify($"Overlook cache   /   +3 {cache.Mineral}");
        actors.AddChild(cache);
        cache.RemoveFromGroup("salvage");
    }

    // Each full ride has a grind line over a continuous lower route. Commit to
    // the first cache reached. Neither cache is part of the guaranteed quota.
    internal const int HighLineScrap = 3;
    internal MineralPickup? UpperCache, LowerCache;
    internal LevelTile? Fork { get; private set; }

    private void PlaceFork(LevelTile tile, TraversalTile line, MissionRunData run, Node2D actors, PackedScene pickup, World world)
    {
        Fork = tile;
        var (left,right,y) = line.Platforms[line.Platforms.Length/2];
        float x = (left+right)*.5f;
        MineralPickup Cache(string name, MineralType mineral, float height)
        {
            var item = pickup.Instantiate<MineralPickup>();
            item.Name = name;
            item.Position = tile.Position+new Vector2(x,height-14);
            item.Mineral = mineral;
            item.Amount = 2;
            actors.AddChild(item);
            // Keep the choice on its own lane even with a magnet equipped.
            item.RemoveFromGroup("salvage");
            return item;
        }
        UpperCache = Cache("UpperCache",run.SecondaryMineral,y+line.RopeSag);
        LowerCache = Cache("LowerCache",run.PrimaryMineral,tile.GetGroundYAt(x));
        void Claim(bool upper)
        {
            var cache = upper ? UpperCache : LowerCache;
            (upper ? LowerCache : UpperCache).QueueFree();
            UpperCache = LowerCache = null;
            if (upper) world.CollectScrap(HighLineScrap);
            string reward = $"+{cache.Amount} {cache.Mineral}";
            world.HudLayer.Notify(upper ? $"High line   /   {reward}   ·   +{HighLineScrap} scrap"
                : $"Lower deck   /   {reward}");
        }
        UpperCache.Collected = () => Claim(true);
        LowerCache.Collected = () => Claim(false);
    }

    private void PlaceObjectives(MissionRunData mission, Node2D actors, World world)
    {
        MarkName = mission.Goal switch
        {
            MissionGoal.Hunt => "TARGET", MissionGoal.Bounty => "ELITE",
            MissionGoal.Vault => "KEY", MissionGoal.Siege => "TURRET", _ => ""
        };
        if (MarkName.Length == 0) return;
        // On split decks, put the key before the raised platform and the first
        // possible crystal at x=140. The return from a locked gate starts at x=40.
        bool vault = mission.Goal == MissionGoal.Vault;
        float MarkerX(int index) => vault && mission.Route.Segments[index].Kind == "MultiLevel" ? 112 : 560;
        var tiles = TileGenerator.ActiveTiles;
        var decks = Enumerable.Range(0,tiles.Count).Where(i =>
            mission.Route.CanPlaceTarget(i) && tiles[i].GetGroundYAt(MarkerX(i)) != -1).ToArray();
        int count = mission.Target;
        for (int i=0;i<count;i++)
        {
            int index = decks[(2*i+1)*decks.Length/(2*count)];
            var tile = tiles[index];
            float x = MarkerX(index);
            var surface = tile.Position+new Vector2(x,tile.GetGroundYAt(x));
            Node2D mark;
            if (vault)
            {
                // A forced launch on the approach can carry the rider over the key.
                foreach (var pad in tile.GetChildren().OfType<LaunchPad>())
                    if (pad.Position.X - pad.PadWidth/2 <= x) pad.QueueFree();
                var key = ActorScene("res://scenes/world/MineralPickup.tscn").Instantiate<MineralPickup>();
                key.Mineral = mission.SecondaryMineral;
                key.Position = surface+Vector2.Up*15;
                key.Collected = () => { if (Marks.Remove(key)) world.Credit(1); };
                mark = key;
            }
            else
            {
                var unit = ActorScene("res://scenes/enemies/CombatDrone.tscn").Instantiate<CombatDroneEnemy>();
                unit.ObjectiveDeck = tile;
                unit.IsTurret = mission.Goal == MissionGoal.Siege;
                unit.IsBounty = mission.Goal == MissionGoal.Bounty;
                unit.MaxHealth = Mathf.Max(2,Mathf.RoundToInt(mission.Power*(unit.IsBounty ? .8f : unit.IsTurret ? .5f : .25f)));
                unit.Position = surface+Vector2.Up*(unit.IsTurret ? 30 : 95);
                unit.DetectionRange = .55f;
                unit.ConfigurePatrol(mission.PatrolRank);
                mark = unit;
            }
            mark.Name = $"Objective{i+1}";
            mark.AddToGroup("mission_targets");
            actors.AddChild(mark);
            if (mark is MineralPickup) mark.RemoveFromGroup("salvage");
            Marks.Add(mark);
        }
    }

    internal static bool SpawnReinforcement(Node2D actors, MobSpecies species, LevelTile tile, int x, int power, int rank = 0)
    {
        bool air = species.Role == MobRole.Swarm || species.Body == MobBody.Carrier;
        int count = species.Role switch { MobRole.Swarm => 3, MobRole.PackRunner => 4, _ => 1 };
        var positions = new Vector2[count];
        float floor = tile.GetGroundYAt(x);
        if (floor == -1) return false;
        for (int i = 0; i < count; i++)
        {
            int memberX = x + (2 * i - count + 1) * 13;
            float y = tile.GetGroundYAt(memberX);
            if (y == -1 || Mathf.Abs(y - floor) > 28) return false;
            float height = species.Body == MobBody.Carrier ? 112 : air ? (i == 1 ? 72 : 48) : 11 * species.Size + 1;
            positions[i] = tile.Position + new Vector2(memberX, (air ? floor : y) - height);
        }
        var scene = ActorScene("res://scenes/enemies/BiomeMob.tscn");
        foreach (var position in positions)
        {
            var mob = scene.Instantiate<BiomeMob>();
            mob.Configure(species, air, power);
            mob.DetectionRange = .5f;
            mob.ConfigurePatrol(rank);
            mob.Position = position;
            actors.AddChild(mob);
        }
        return true;
    }

    public CombatDroneEnemy? Boss { get; private set; }
    private readonly List<EnemyBase> _encounters = new();
    private readonly HashSet<EnemyBase> _sleeping = new();
    public void UpdateEncounters(float x)
    {
        for (int i = _encounters.Count-1; i >= 0; i--)
        {
            var enemy = _encounters[i];
            if (!IsInstanceValid(enemy)) { _encounters.RemoveAt(i); _sleeping.Remove(enemy); continue; }
            if (Mathf.Abs(enemy.Position.X-x) > 1200)
            {
                if (enemy.ProcessMode == ProcessModeEnum.Inherit && _sleeping.Add(enemy))
                    enemy.ProcessMode = ProcessModeEnum.Disabled;
            }
            else if (_sleeping.Remove(enemy)) enemy.ProcessMode = ProcessModeEnum.Inherit;
        }
    }

    public float FallLimit(Vector2 position, float distance)
    {
        foreach (var tile in TileGenerator.ActiveTiles)
            if (position.X >= tile.GetTileLeftX() && position.X < tile.GetTileRightX())
                return tile.Position.Y + (tile is PassageTile { BigDrop:true } drop
                    ? drop.Basin.StartY : Mathf.Max(tile.LeftGroundY, tile.RightGroundY)) + distance;

        return position.X < 0 ? distance : GetExtractionZone().Position.Y + distance;
    }
}
