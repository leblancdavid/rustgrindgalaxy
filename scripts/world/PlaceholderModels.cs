#nullable enable
using Godot;
using System.Collections.Generic;
using System.Linq;

// Shared primitive meshes keep the blockout cheap and individually replaceable.
public sealed class PlaceholderModels
{
    private readonly BoxMesh _box = new();
    private readonly Dictionary<Color, StandardMaterial3D> _materials = new();
    private static readonly Color Steel = new("465876"), Ink = new("172337"), Ice = new("edf8ff"),
        Cyan = new("33eeff"), Gold = new("ffb43c"), Red = new("ff4356"), Green = new("52ff98");
    private LevelColorPalette _palette;
    private Godot.Environment _environment = null!;
    private static readonly Color[] Skies = MissionRoute.Regions.Select(r => new Color(r.Sky)).ToArray();

    public void UpdateSky(LevelTile tile, Biome previous, float fraction)
    {
        var current = Skies[(int)tile.Zone];
        _environment.BackgroundColor = tile.Transition
            ? Skies[(int)previous].Lerp(current, Mathf.SmoothStep(0,1,fraction)) : current;
    }

    private StandardMaterial3D Paint(Color color)
    {
        if (_materials.TryGetValue(color, out var material)) return material;
        material = new StandardMaterial3D
        {
            AlbedoColor = color, Roughness = 0.75f,
            EmissionEnabled = color == Cyan || color == Green || color == Gold || color == Red,
            Emission = color, EmissionEnergyMultiplier = 0.65f
        };
        _materials.Add(color, material);
        return material;
    }

    internal MeshInstance3D Box(Node3D root, Vector3 center, Vector3 size, Color color, float tilt = 0)
    {
        var mesh = new MeshInstance3D
        {
            Mesh = _box, MaterialOverride = Paint(color), Position = center,
            Rotation = new Vector3(0, 0, tilt), Scale = size
        };
        root.AddChild(mesh);
        return mesh;
    }

    public Node3D Robot(bool player)
    {
        var root = new Node3D();
        var shell = player ? Ice : new Color("c14b36");
        var light = player ? Cyan : Red;
        Box(root, new(0, 7, 0), new(19, 14, 14), shell);
        Box(root, new(3, 7, 1), new(16, 8, 14), Ink);
        Box(root, new(6, 8, 8), new(8, 3, 2), light);
        Box(root, new(-6, 16, 0), new(2, 7, 2), Steel);
        Box(root, new(-6, 20, 0), new(4, 3, 4), light);
        Box(root, new(-1, -6, 0), new(14, 10, 12), Ink);
        Box(root, new(-1, -5, 0), new(12, 6, 13), player ? Gold : shell);
        Box(root, new(-1, -12, 0), new(8, 3, 8), light);
        Box(root, new(-10, -5, 4), new(6, 12, 7), shell, -0.32f);
        Box(root, new(9, -6, -4), new(6, 10, 7), shell, 0.38f);
        return root;
    }

    public Node3D Board()
    {
        var root = new Node3D();
        Box(root, new(0, 2, 0), new(32, 4, 12), Ink);
        Box(root, new(0, 1, 0), new(30, 2, 13), Cyan);
        foreach (var side in new[] { -1, 1 })
            Box(root, new(side * 17, 4, 0), new(8, 4, 12), Gold, side * 0.45f);
        return root;
    }

    public Node3D Gate()
    {
        var root = new Node3D();
        Box(root, new(0, 27, 0), new(36, 5, 20), Green);
        foreach (var side in new[] { -1, 1 })
        {
            Box(root, new(side * 16, 4, -7), new(5, 42, 10), Steel);
            Box(root, new(side * 16, 8, -1), new(3, 22, 2), Ice);
        }
        Box(root, new(0, 23, -6), new(36, 4, 12), Ink);
        return root;
    }

    public Node3D BalanceMeter(out Node3D needle)
    {
        var root = new Node3D();
        Box(root, default, new(42, 5, 1), Ink);
        Box(root, default, new(9, 4, 2), Green);
        foreach (var sign in new[] { -1, 1 })
            Box(root, new(sign * 19, 0, 0), new(4, 5, 2), Red);
        needle = Box(root, default, new(2, 9, 1), Ice);
        return root;
    }

    public Node3D? For(Node2D source)
    {
        if (source is not (EnemyBase or Prop or GrindRail or BoostPad or LaunchPad or GrindBoost
            or LootProp or MineralPickup or LootPickup or ShockHazard or BulletProjectile
            or RespawnBeacon or ExplosionEffect or HitSpark or MuzzleFlash)) return null;
        var root = new Node3D();
        switch (source)
        {
            case CombatDroneEnemy:
                Box(root, default, new(24, 12, 14), Gold);
                Box(root, new(0, 0, 8), new(16, 6, 4), Ink);
                if (source is CombatDroneEnemy { IsGuardian: true } guardian)
                {
                    Box(root, new(0, 0, 12), new(10, 4, 3), Red);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Box(root, new(side*19, 9, 0), new(6, 20, 12), guardian.IsWarden ? Red : Cyan, side * -.55f);
                        Box(root, new(side*22, -5, 2), new(13, 5, 9), Ink);
                    }
                }
                foreach (var side in new[] { -1, 1 })
                {
                    Box(root, new(side * 15, 1, 0), new(8, 19, 12), Steel, side * 0.5f);
                    Box(root, new(side * 13, -8, 7), new(6, 5, 5), Red);
                }
                break;
            case BombBot:
                Box(root, default, new(21, 21, 18), Ink, 0.35f);
                Box(root, default, new(18, 18, 20), Red);
                Box(root, new(0, 0, 11), new(12, 5, 3), Ink);
                Box(root, new(0, 13, 0), new(5, 8, 5), Gold);
                break;
            case DroneEnemy:
                Box(root, default, new(20, 15, 14), Steel);
                Box(root, new(0, 0, 7), new(10, 6, 3), Red);
                foreach (var side in new[] { -1, 1 })
                {
                    Box(root, new(side * 13, 3, 0), new(6, 12, 12), Ink, side * 0.3f);
                    Box(root, new(side * 13, 10, 0), new(14, 2, 14), Gold);
                }
                break;
            case EnemyBase:
                var bot = Robot(false);
                bot.Position = new(0, 14, 0);
                root.AddChild(bot);
                break;
            case GrindRail rail:
                root.Position = new(0, 0, -5);
                Box(root, new(0, -3, 0), new(rail.Width, 6, 7), Steel);
                Box(root, default, new(rail.Width, 2, 8), Gold);
                if (rail.GetParent() is LevelTile tile)
                    for (float x = 24; x < rail.Width; x += 120)
                    {
                        var p = tile.ToLocal(rail.StartPoint.Lerp(rail.EndPoint, x / rail.Width));
                        var floor = tile.GetGroundYAt(p.X);
                        if (floor <= p.Y) continue;
                        var length = floor - p.Y;
                        var center = new Vector2(x - rail.Width / 2, 0) + new Vector2(0, -length / 2).Rotated(rail.Angle);
                        Box(root, new(center.X, center.Y, -3), new(4, length, 4), Steel, rail.Angle);
                    }
                break;
            case Prop prop:
                root.Position = new(0, 0, prop.Layer == Prop.PropLayer.Background ? -55 : -18);
                Box(root, default, new(prop.PropWidth, prop.PropHeight, 14), Ink.Lerp(_palette.PrimaryMedium, 0.35f));
                Box(root, new(0, prop.PropHeight * 0.32f, 7), new(prop.PropWidth * 0.8f, 3, 3),
                    prop.IsLighting ? _palette.SecondaryLight : Steel);
                break;
            case BoostPad or LaunchPad or GrindBoost:
                Box(root, default, new(48, 8, 22), Ink);
                for (int i = -1; i <= 1; i++)
                    Box(root, new(i * 13, 3, 0), new(7, 4, 23), source is LaunchPad ? Gold : Green);
                break;
            case ShockHazard:
                for (int i = -1; i <= 1; i++)
                    Box(root, new(i * 7, 0, 0), new(5, 14, 12), Red, 0.32f);
                break;
            case RespawnBeacon:
                Box(root, new(0, 32, 0), new(3, 64, 3), Cyan);
                Box(root, new(0, 10, 0), new(10, 20, 10), Steel);
                Box(root, new(0, 18, 0), new(13, 4, 13), Cyan);
                break;
            case LootProp loot:
                var color = loot.Type == LootType.MineralPatch ? Cyan : Gold;
                Box(root, default, new(30, 22, 16), Steel);
                Box(root, default, new(6, 23, 17), color);
                Box(root, default, new(31, 4, 18), color);
                break;
            case MineralPickup or LootPickup:
                var tint = source switch
                {
                    MineralPickup m => LevelColorPalette.GetMineralLight(m.Mineral),
                    LootPickup l when l.PickupType == LootPickupType.Mineral => LevelColorPalette.GetMineralLight(l.Mineral),
                    _ => Gold
                };
                Box(root, default, new(11, 11, 11), tint);
                Box(root, new(2, 3, 0), new(4, 3, 12), Ice);
                break;
            case BulletProjectile or ExplosionEffect or HitSpark or MuzzleFlash:
                var size = source is ExplosionEffect ? 14 : 6;
                Box(root, default, Vector3.One * size, Red);
                Box(root, default, new(size / 2f, size / 2f, size + 1), Gold);
                break;
        }
        return root;
    }

    public void BuildDeck(Node3D view, LevelTile tile, Biome previous)
    {
        var region = MissionRoute.Regions[(int)tile.Zone];
        var surface = new Color(region.Ground);
        var trim = new Color(region.Accent);
        if (tile.Downhill)
        {
            view.AddChild(DownhillRun.Mesh(tile,surface,trim));
            return;
        }
        if (tile.Transition)
        {
            var from = MissionRoute.Regions[(int)previous];
            const int slices = 16;
            const float width = MissionRoute.Width / slices;
            for (int i = 0; i < slices; i++)
            {
                float blend = Mathf.SmoothStep(0, 1, i / (slices-1f));
                float x = tile.Position.X + (i+.5f)*width, y = -tile.Position.Y - tile.LeftGroundY;
                Box(view, new(x,y-8,0), new(width,16,44), new Color(from.Ground).Lerp(surface,blend));
                Box(view, new(x,y-1,23), new(width,2,2), new Color(from.Accent).Lerp(trim,blend));
            }
            return;
        }
        // Render actual collision, including lower paths underneath multi-level platforms.
        if (tile.CrossingHint.Length > 0)
        {
            for (int i = 1; i < tile.FloorSegments.Length; i++)
            {
                var left = tile.FloorSegments[i-1];
                var right = tile.FloorSegments[i];
                if (left.EndX >= right.StartX) continue;
                float lip = tile.Position.X + left.EndX, y = -tile.Position.Y-left.EndY;
                for (int j = 0; j < 5; j++)
                    Box(view,new(lip-10-j*13,y-9,25),new(7,14,2),Gold,-.4f);
                Box(view,new(tile.Position.X+right.StartX+22,-tile.Position.Y-right.StartY-6,25),
                    new(44,8,2),Cyan);
            }
        }
        foreach (var body in tile.GetChildren().OfType<StaticBody2D>())
        foreach (var shape in body.GetChildren().OfType<Node2D>())
        {
            var p = shape.GlobalPosition;
            if (shape is CollisionShape2D { Shape: RectangleShape2D rect })
            {
                Box(view, new(p.X, -p.Y, 0), new(rect.Size.X, rect.Size.Y, 44), surface, -shape.GlobalRotation);
                Box(view, new(p.X, -p.Y, 22), new(rect.Size.X, 4, 1), Ink, -shape.GlobalRotation);
                for (float x = 32; x < rect.Size.X; x += 96)
                    Box(view, new(p.X - rect.Size.X / 2 + x, -p.Y, 23), new(16, 2, 2), trim);
            }
            else if (shape is CollisionPolygon2D polygon)
            {
                view.AddChild(new CsgPolygon3D
                {
                    Position = new(p.X, -p.Y, 22), Depth = 44, Material = Paint(surface),
                    Polygon = polygon.Polygon.Select(v => new Vector2(v.X, -v.Y)).ToArray()
                });
            }
        }
        foreach (var seg in tile.FloorSegments)
        {
            var a = tile.Position + new Vector2(seg.StartX,seg.StartY);
            var b = tile.Position + new Vector2(seg.EndX,seg.EndY);
            var mid = (a+b)/2;
            Box(view, new(mid.X,-mid.Y-1,23), new(a.DistanceTo(b),2,2), trim, -(b-a).Angle());
        }
    }

    public void BuildSky(Node3D view, Node3D skyline, MissionRunData mission)
    {
        _palette = LevelColorPalette.FromMinerals(mission.PrimaryMineral, mission.SecondaryMineral);
        var low = mission.Modifiers.Contains(MissionModifierType.LowVisibility);
        view.AddChild(new WorldEnvironment
        {
            Environment = _environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Color,
                BackgroundColor = Ink.Lerp(_palette.PrimaryDark, 0.5f),
                AmbientLightSource = Godot.Environment.AmbientSource.Color,
                AmbientLightColor = new Color("c4d7ff"), AmbientLightEnergy = low ? 0.44f : 0.75f
            }
        });
        view.AddChild(new DirectionalLight3D
        {
            RotationDegrees = new(-48, -30, 0), LightEnergy = 1.35f, ShadowEnabled = true,
            DirectionalShadowMaxDistance = 950, ShadowBias = 0.02f
        });
        using var rng = new RandomNumberGenerator { Seed = (ulong)mission.RunSeed };
        float span = mission.Route.Segments.Count * MissionRoute.Width * .22f;
        for (int i = 0; i < span/13; i++)
            Box(skyline, new(rng.RandfRange(-500, span+500), rng.RandfRange(-180, 50), -600),
                Vector3.One * rng.RandfRange(0.7f, 2), Ice);
        var peak = new CylinderMesh { TopRadius = 0, BottomRadius = 1, Height = 1, RadialSegments = 7 };
        for (float x = -550; x < span+550; x += rng.RandfRange(72,114))
        {
            int index = Mathf.Clamp((int)(x / (.22f*MissionRoute.Width)),0,mission.Route.Segments.Count-1);
            var zone = mission.Route.Segments[index].Zone;
            var region = MissionRoute.Regions[(int)zone];
            var h = rng.RandfRange(145, 320);
            var z = rng.RandfRange(-380, -220);
            var wall = new Color(region.Ground).Darkened(rng.RandfRange(.37f,.63f));
            var light = wall.Lerp(new Color(region.Accent),.48f);
            float y = h-320;
            void Cone(float top, float width, float height, Color c)
            {
                skyline.AddChild(new MeshInstance3D
                {
                    Position = new(x, top-height/2, z), Mesh = peak, MaterialOverride = Paint(c),
                    Scale = new(width, height, width*.5f)
                });
            }
            switch (zone)
            {
                case Biome.Mountain:
                    Cone(y+55,160,h+55,wall);
                    Cone(y+56,41,(h+55)*.25f,Ice.Darkened(.26f));
                    break;
                case Biome.Hills: case Biome.Desert:
                    Cone(y*.6f-55,zone == Biome.Hills ? 360 : 210,235,wall);
                    if (zone == Biome.Desert) Box(skyline,new(x,y-105,z+70),new(38,110,32),wall);
                    break;
                case Biome.Jungle: case Biome.Underwater:
                    Box(skyline,new(x,y-h/2,z),new(14,h,18),wall,.08f);
                    for (int k = -1; k <= 1; k++)
                        Box(skyline,new(x+k*29,y-Mathf.Abs(k)*16,z+15),zone == Biome.Jungle ? new(74,42,42) : new(11,92,12),
                            k == 0 ? wall.Lightened(.06f) : wall,k*-.46f);
                    break;
                case Biome.Caves:
                    Cone(y-35,102,h,wall);
                    Box(skyline,new(x,112+y*.45f,z),new(98,125,65),wall,.75f);
                    Box(skyline,new(x+15,y-76,z+50),new(9,48,12),light,.3f);
                    break;
                case Biome.Ruins:
                    Box(skyline,new(x,y-h/2,z),new(44,h,34),wall);
                    Box(skyline,new(x,y,z),new(75,18,56),wall);
                    Box(skyline,new(x,y-24,z+18),new(40,6,4),light);
                    break;
                default:
                    Box(skyline,new(x,y-h/2,z),new(82,h,70),wall);
                    if (zone == Biome.Station)
                        Box(skyline,new(x,y,z),new(138,14,74),wall.Lightened(.06f),.19f);
                    else if (zone == Biome.City)
                        Box(skyline,new(x,y-74,z+37),new(5,145,4),light);
                    else Box(skyline,new(x+12,y+19,z),new(17,48,32),wall);
                    for (int j=0;j<4;j++) Box(skyline,new(x-20,y-16-j*13,z+36),new(24,3,2),light);
                    break;
            }
        }
    }
}
