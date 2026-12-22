using Godot;
using System.Collections.Generic;

public partial class TileLevelIndustrial : MissionLevel
{
    public TileLevelGenerator TileGenerator => GetNode<TileLevelGenerator>("TileGenerator");
    private string _template = "";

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
        // Finish the small route before placing encounters, objectives and the gate.
        generator.MinLevelTiles = 3 + mission.DifficultyTier / 2;
        generator.TilesAheadOfPlayer = generator.MinLevelTiles - 1;
        generator.Initialize(player, this, mission.RunSeed ^ 0x51F15EED, palette);
        generator.SetExtractionZone(GetExtractionZone());
        generator.BuildInitial();

        var rng = new RandomNumberGenerator { Seed = (ulong)mission.RunSeed };
        var pickup = GD.Load<PackedScene>("res://scenes/world/MineralPickup.tscn");
        var hazard = GD.Load<PackedScene>("res://scenes/world/ShockHazard.tscn");
        var raider = GD.Load<PackedScene>("res://scenes/enemies/Raider.tscn");
        var drone = GD.Load<PackedScene>("res://scenes/enemies/Drone.tscn");
        var combat = GD.Load<PackedScene>("res://scenes/enemies/CombatDrone.tscn");
        var bomb = GD.Load<PackedScene>("res://scenes/enemies/BombBot.tscn");
        var actors = GetNode<Node2D>("SpawnedActors");
        var count = 0;
        foreach (var tile in generator.ActiveTiles)
        {
            foreach (var child in tile.GetChildren())
                if (child is LootProp loot)
                    loot.SetMinerals(mission.PrimaryMineral, mission.SecondaryMineral);

            // The two flat caps alone supply at least eight reachable minerals.
            foreach (var x in new[] { 240f, 480f, 780f, 1040f })
            {
                var y = tile.GetGroundYAt(x);
                if (y == -1) continue;
                var item = pickup.Instantiate<MineralPickup>();
                item.Position = tile.Position + new Vector2(x, y - 14);
                actors.AddChild(item);
                item.SetMineral(count++ % 2 == 0 ? mission.PrimaryMineral : mission.SecondaryMineral);
            }

            var floor = tile.GetGroundYAt(950);
            var final = tile == generator.ActiveTiles[^1];
            if (floor != -1 && (final || tile == generator.ActiveTiles[0] || rng.Randf() < mission.EnemyDensity * 0.65f))
            {
                var guard = (final ? bomb : raider).Instantiate<EnemyBase>();
                guard.Position = tile.Position + new Vector2(950, floor - (final ? 12 : 0));
                guard.DetectionRange = 0.5f;
                actors.AddChild(guard);
            }
            var scout = (tile == generator.ActiveTiles[1] ? combat : drone).Instantiate<EnemyBase>();
            var ground = tile.GetGroundYAt(600);
            scout.Position = tile.Position + new Vector2(600, (ground == -1 ? tile.LeftGroundY : ground) - 100);
            scout.DetectionRange = 0.5f;
            actors.AddChild(scout);

            var trapY = tile.GetGroundYAt(340);
            if (trapY != -1 && tile != generator.ActiveTiles[0] && rng.Randf() < mission.HazardDensity)
            {
                var trap = hazard.Instantiate<ShockHazard>();
                trap.Position = tile.Position + new Vector2(340, trapY - 8);
                actors.AddChild(trap);
                trap.SetTheme(mission.PaletteKey);
            }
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
