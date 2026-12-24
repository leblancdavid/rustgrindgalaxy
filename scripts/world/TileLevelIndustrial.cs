using Godot;
using System.Collections.Generic;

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

    public override void ApplyMission(MissionRunData mission)
    {
        _template = mission.LevelTemplateId;
        var generator = TileGenerator;
        var player = GetNode<PlayerController>("../../Player");
        var palette = LevelColorPalette.FromMinerals(mission.PrimaryMineral, mission.SecondaryMineral);
        generator.Initialize(player, this, mission.RunSeed ^ 0x51F15EED, palette);
        generator.SetExtractionZone(GetExtractionZone());
        generator.BuildRoute(mission.Route);
        using var wear = new RandomNumberGenerator { Seed = (ulong)mission.RunSeed ^ 0x57454152UL };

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
        if (mission.Race != null) return;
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
        int role = extras.RandiRange(0, 4);
        bool carrier = extras.Randf() < .5f;
        int nextExtra = 2;
        for (int index = 0; index < generator.ActiveTiles.Count; index++)
        {
            var tile = generator.ActiveTiles[index];
            foreach (var child in tile.GetChildren())
                if (child is LootProp loot)
                    loot.SetMinerals(mission.PrimaryMineral, mission.SecondaryMineral);
                else if (index > 0 && child is GrindRail { PrevRail: null, IsWorn: false } rail && tile.CrossingHint.Length == 0
                    && tile.Event == RideEvent.None && wear.Randf() < .18f)
                    rail.MarkWorn();

            bool final = index == generator.ActiveTiles.Count - 1;
            if (mission.Route.Segments[index].Traversal is { } line)
            {
                if (line.Event != RideEvent.None) continue;
                var prize = pickup.Instantiate<MineralPickup>();
                prize.Position = tile.Position + line.Prize;
                actors.AddChild(prize);
                prize.SetMineral(mission.SecondaryMineral);
                continue;
            }
            int drops = index == 0 ? 4 : rng.Randf() < .7f * mission.PickupDensity ? 1 : 0;
            if (MissionRoute.NeedsCargo(mission.Goal) && index >= 6 && count < mission.MaterialTarget)
                drops = Mathf.Max(1, drops);
            if (mission.Modifiers.Contains(MissionModifierType.RichVeins) && index % 4 == 2) drops++;
            for (int j = 0; j < drops; j++)
            {
                float x = index == 0 ? 240 + j * 240 : 220 + j * 740 + rng.RandiRange(-80,80);
                var y = tile.GetGroundYAt(x);
                if (y == -1) continue;
                var item = pickup.Instantiate<MineralPickup>();
                item.Position = tile.Position + new Vector2(x, y - 14);
                actors.AddChild(item);
                item.SetMineral(count++ % 2 == 0 ? mission.PrimaryMineral : mission.SecondaryMineral);
            }

            if (tile.Transition || tile.Downhill) continue;
            if (final && mission.HasBoss)
            {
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
                if (SpawnReinforcement(actors, species, tile, x, mission.Power))
                {
                    if (role == 4) carrier = !carrier;
                    role = (role + 1) % 5;
                    nextExtra = index + (mission.EnemyDensity >= 1.4f ? 1 : 2);
                }
            }

            var trapY = tile.GetGroundYAt(340);
            if (trapY != -1 && index > 1 && !final && rng.Randf() < mission.HazardDensity * .55f)
            {
                var trap = hazard.Instantiate<ShockHazard>();
                trap.Position = tile.Position + new Vector2(340, trapY - 8);
                actors.AddChild(trap);
                trap.SetTheme(mission.PaletteKey);
            }
        }
        foreach (var child in actors.GetChildren())
            if (child is EnemyBase enemy) _encounters.Add(enemy);
        UpdateEncounters(player.Position.X);
    }

    internal static bool SpawnReinforcement(Node2D actors, MobSpecies species, LevelTile tile, int x, int power)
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
                return tile.Position.Y + Mathf.Max(tile.LeftGroundY, tile.RightGroundY) + distance;

        return position.X < 0 ? distance : GetExtractionZone().Position.Y + distance;
    }
}
