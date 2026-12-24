#nullable enable
using Godot;
using System.Collections.Generic;
using System.Linq;

// Shared primitive meshes keep the blockout cheap and individually replaceable.
public sealed partial class PlaceholderModels
{
    private readonly BoxMesh _box = new();
    private readonly CylinderMesh _crystal = new()
    {
        TopRadius = 1, BottomRadius = 6, Height = 7, RadialSegments = 6, Rings = 0
    };
    private readonly Dictionary<(Color,bool), ShaderMaterial> _materials = new();
    private readonly Shader _enamel = GD.Load<Shader>("res://scripts/world/Enamel.gdshader");
    private readonly ShaderMaterial _optic = new() { Shader = GD.Load<Shader>("res://scripts/world/Optic.gdshader") };

    private readonly Dictionary<(ShaderMaterial,int),ShaderMaterial> _worn = new();
    private readonly Dictionary<ShaderMaterial,ShaderMaterial> _undamaged = new();

    internal ShaderMaterial Worn(ShaderMaterial finish, float damage)
    {
        var original = _undamaged.GetValueOrDefault(finish,finish);
        int level = Mathf.RoundToInt(Mathf.Clamp(damage,0,1)*6);
        if (level==0) return original;
        if (_worn.TryGetValue((original,level),out var cached)) return cached;
        var mat = (ShaderMaterial)original.Duplicate();
        mat.SetShaderParameter("damage",level/6f);
        _undamaged[mat] = original;
        return _worn[(original,level)] = mat;
    }

    internal void ApplyWear(Node3D model, float damage)
    {
        foreach (var child in model.GetChildren())
        {
            if (child is not Node3D part || part.TopLevel) continue;
            if (part is MeshInstance3D { MaterialOverride: ShaderMaterial mat } mesh &&
                (mat.Shader==_hardware.Shader || mat.Shader==_enamel))
                mesh.MaterialOverride = Worn(mat,damage);
            if (part.GetChildCount()>0) ApplyWear(part,damage);
        }
    }
    private static readonly Color Steel = new("465876"), Ink = new("172337"), Ice = new("edf8ff"),
        Cyan = new("33eeff"), Gold = new("ffb43c"), Red = new("ff4356"), Green = new("52ff98");
    private LevelColorPalette _palette;
    private MissionLighting _lighting = null!;

    private MissionWeather _weather = null!;

    private readonly QuadMesh _halo = new() { Size = Vector2.One };
    private readonly Dictionary<Color, StandardMaterial3D> _haloMaterials = new();
    private readonly GradientTexture2D _haloTexture = new()
    {
        Width = 64, Height = 64, Fill = GradientTexture2D.FillEnum.Radial,
        FillFrom = new(.5f, .5f), FillTo = new(1, .5f),
        Gradient = new Gradient
        {
            Offsets = new[] { 0f, .4f, .75f, 1f },
            Colors = new[] { Colors.White, new Color(1,1,1,.65f), new Color(1,1,1,.1f), new Color(1,1,1,0) }
        }
    };

    // Keep the halo behind the opaque faces and let the model own its visibility.
    internal MeshInstance3D Halo(Node3D root, Color tint, float width, float height, float y = 0)
    {
        if (!_haloMaterials.TryGetValue(tint, out var material))
        {
            material = new StandardMaterial3D
            {
                AlbedoTexture = _haloTexture, AlbedoColor = new Color(tint, .28f),
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                BlendMode = BaseMaterial3D.BlendModeEnum.Add,
                BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled, BillboardKeepScale = true
            };
            _haloMaterials.Add(tint, material);
        }
        var halo = new MeshInstance3D
        {
            Name = "Halo", Mesh = _halo, MaterialOverride = material,
            Scale = new(width, height, 1), Position = new(0, y, 0),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        };
        root.AddChild(halo);
        return halo;
    }

    private ShaderMaterial Paint(Color color, bool unitPart = false)
    {
        if (_materials.TryGetValue((color,unitPart), out var material)) return material;
        material = new ShaderMaterial { Shader = _enamel };
        material.SetShaderParameter("pigment",color);
        material.SetShaderParameter("unit_part",unitPart);
        if (color == Cyan || color == Green || color == Gold || color == Red)
            material.SetShaderParameter("lamp",.65f);
        _materials.Add((color,unitPart), material);
        return material;
    }

    internal MeshInstance3D Box(Node3D root, Vector3 center, Vector3 size, Color color, float tilt = 0)
    {
        var mesh = new MeshInstance3D
        {
            Mesh = _box, MaterialOverride = Paint(color,true), Position = center,
            Rotation = new Vector3(0, 0, tilt), Scale = size
        };
        root.AddChild(mesh);
        return mesh;
    }

    private Node3D Robot()
    {
        var root = new Node3D();
        var shell = new Color("c14b36");
        var light = Red;
        Box(root, new(0, 7, 0), new(19, 14, 14), shell);
        Box(root, new(3, 7, 1), new(16, 8, 14), Ink);
        Box(root, new(6, 8, 8), new(8, 3, 2), light);
        Box(root, new(-6, 16, 0), new(2, 7, 2), Steel);
        Box(root, new(-6, 20, 0), new(4, 3, 4), light);
        Box(root, new(-1, -6, 0), new(14, 10, 12), Ink);
        Box(root, new(-1, -5, 0), new(12, 6, 13), shell);
        Box(root, new(-1, -12, 0), new(8, 3, 8), light);
        Box(root, new(-10, -5, 4), new(6, 12, 7), shell, -0.32f);
        Box(root, new(9, -6, -4), new(6, 10, 7), shell, 0.38f);
        return root;
    }

    public Node3D Gate()
    {
        var root = new Node3D();
        var ready = new Node3D { Name = "ReadySignal" };
        root.AddChild(ready);
        Box(ready, new(0, 27, 0), new(36, 5, 20), Green);
        Halo(ready, Green, 84, 48, 27);
        foreach (var side in new[] { -1, 1 })
        {
            Hull(root, new(side * 16, 4, -7), new(8, 42, 10), Steel);
            Box(root, new(side * 16, 8, -1), new(3, 22, 2), Ice);
            Hull(root,new(side*16,-11,-5),new(12,14,15),Ink);
            for (int i=0;i<3;i++) Box(root,new(side*16,-14+i*4,3),new(7,2,1),Gold,-side*.27f);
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
        if (source is not (EnemyBase or Prop or GrindRail or RailFragment or BoostPad or LaunchPad or GrindBoost
            or LootProp or MineralPickup or LootPickup or ShockHazard or BulletProjectile
            or RespawnBeacon or ExplosionEffect or HitSpark or MuzzleFlash)) return null;
        if (source is BulletProjectile) return new ProjectileModel();
        if (source is ExplosionEffect) return new BreakupModel();
        var root = source is CombatDroneEnemy { IsWarden:true } ? new WardenRig() : new Node3D();
        switch (source)
        {
            case BiomeMob mob:
                var shell = new MobShell { Name = "Shell" };
                root.AddChild(shell);
                Node3D mount = shell;
                MobShapes.Build(mob.Species, (center, size, tint, tilt) => {
                    var part = Hull(mount,center,size,tint == Red ? Red : tint.Lerp(new Color("343c46"),.21f),tilt);
                    if (tint != Red) return;
                    if (mount == shell.Joint(MobJoint.Sensor))
                    {
                        shell.Optic = part;
                        part.MaterialOverride = _optic;
                    }
                    else part.MaterialOverride = _lighting.Lens(Red);
                },joint => mount = shell.Joint(joint));
                FitMob(shell,mob.Species);
                if (mob.Species.Role == MobRole.Swarm)
                    Hull(shell.Joint(MobJoint.Sensor),new(-4,1,13),new(2,2,1),Red).MaterialOverride = _lighting.Lens(Red);
                break;
            case CombatDroneEnemy:
                Hull(root, default, new(24, 14, 14), new("b47b35"));
                FitDrone(root,source is CombatDroneEnemy { IsGuardian: true });
                Hull(root, new(0, 0, 8), new(18, 8, 4), Ink);
                Hull(root,new(2,0,10),new(9,3,2),Red).MaterialOverride = _lighting.Lens(Red);
                if (source is CombatDroneEnemy { IsGuardian: true } guardian)
                {
                    if (guardian.IsWarden)
                    {
                        Color accent = new(new[] { "ffaf37","74edff","9cef55","ff6230","bc82ff","ffe7a6" }[guardian.Sector]);
                        var rig = (WardenRig)root;
                        FitWarden(rig,guardian.Sector,accent);
                        int fins = 3 + guardian.Sector;
                        for (int i = 0; i < fins; i++)
                        {
                            float a = Mathf.Pi * (i+1)/(fins+1);
                            Hull(root,new(20*Mathf.Cos(a),19*Mathf.Sin(a),-3),new(4,12,6),accent,a-Mathf.Pi/2);
                        }
                        if (guardian.Sector == 0)
                            foreach (int side in new[]{-1,1})
                            {
                                var ram = rig.Arm(side);
                                Hull(root,new(side*25,1,5),new(7,19,9),Ink);
                                Hull(ram,new(side*26,-8,6),new(10,21,11),Steel,side*.16f);
                                Box(ram,new(side*25,-17,9),new(16,7,11),Gold);
                                for (int i = -1; i <= 1; i++)
                                    Box(ram,new(side*25+i*5,-17,15),new(2,7,1),Ink,-.35f);
                            }
                    }
                    Hull(root, new(0, 0, 12), new(10, 4, 3), Red);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Hull(root, new(side*19, 9, 0), new(6, 20, 12), guardian.IsWarden ? new Color("8e372e") : Cyan, side * -.55f);
                        Box(root, new(side*22, -5, 2), new(13, 5, 9), Ink);
                    }
                }
                foreach (var side in new[] { -1, 1 })
                {
                    Hull(root, new(side * 15, 1, 0), new(8, 19, 12), Steel, side * 0.5f);
                    Hull(root,new(side*15,2,6),new(5,9,3),Ink,side*.5f);
                    Box(root, new(side * 13, -8, 7), new(6, 5, 5), Red);
                }
                break;
            case BombBot:
                Hull(root, default, new(23, 23, 18), Ink, 0.35f);
                Hull(root, default, new(18, 18, 20), new("b7312c"));
                using (var fuse = new ArmorDetails())
                {
                    fuse.Bar(ArmorDetails.Carbon,11,new(-7,5),new(7,5),2);
                    fuse.Bar(ArmorDetails.Brass,11,new(-4,9),new(4,9),2);
                    for (int s=-1;s<=1;s+=2) fuse.Hinge(new(s*8,1),11,2.4f);
                    Fit(root,fuse.Bake());
                }
                Box(root, new(0, 0, 11), new(12, 5, 3), Ink);
                Box(root, new(2, 0, 13), new(6, 2, 1), Gold);
                Box(root, new(0, 13, 0), new(5, 8, 5), Gold);
                for (int j=-1;j<=1;j++)
                    Box(root,new(j*4,-6,10),new(2,4,1),Ink,-.42f);
                Hull(root,new(0,17,0),new(4,4,4),Red).MaterialOverride = _lighting.Lens(Red);
                break;
            case DroneEnemy:
                Hull(root, default, new(21, 15, 14), Steel);
                Hull(root,new(0,0,7),new(15,9,3),Ink);
                Hull(root, new(0, 0, 9), new(10, 4, 3), Red);
                foreach (var side in new[] { -1, 1 })
                {
                    Box(root, new(side * 13, 3, 0), new(6, 12, 12), Ink, side * 0.3f);
                    Box(root, new(side * 13, 10, 0), new(14, 2, 14), Gold);
                }
                break;
            case EnemyBase:
                var bot = Robot();
                bot.Position = new(0, 14, 0);
                root.AddChild(bot);
                break;
            case RailFragment piece:
                root.Position = new(0,0,-5);
                var broken = new Node3D { Position = Vector3.Up * 4 };
                root.AddChild(broken);
                BuildGrindSurface(broken, piece.GetParent<GrindRail>(), piece.Width);
                break;
            case GrindRail rail:
                root.Position = new(0, 0, -5);
                BuildGrindSurface(root, rail);
                if (rail.Suspended && rail.PrevRail != null && rail.NextRail != null) break;
                if (rail.GetParent() is LevelTile tile)
                    for (float x = 24; x < rail.Width; x += 120)
                    {
                        var p = tile.ToLocal(rail.StartPoint.Lerp(rail.EndPoint, x / rail.Width));
                        var floor = tile.GetGroundYAt(p.X);
                        if (floor <= p.Y) continue;
                        var length = floor - p.Y;
                        var center = new Vector2(x - rail.Width / 2, 0) + new Vector2(0, -length / 2).Rotated(rail.Angle);
                        Box(root, new(center.X, center.Y, -3), new(4, length, 4), Steel, rail.Angle);
                        if (length > 17)
                        {
                            var basePoint = center+new Vector2(0,-length*.5f+4).Rotated(rail.Angle);
                            Hull(root,new(basePoint.X,basePoint.Y,-3),new(9,10,7),Ink,rail.Angle);
                            Box(root,new(basePoint.X,basePoint.Y,1),new(6,2,2),Steel,rail.Angle);
                        }
                    }
                break;
            case Prop prop:
                root.Position = new(0, 0, prop.Layer == Prop.PropLayer.Background ? -55 : -18);
                float w = prop.PropWidth, h = prop.PropHeight;
                Hull(root, default, new(w,h,14), Ink.Lerp(_palette.PrimaryMedium, 0.35f));
                Box(root, new(0,h*.32f,7),new(w*.8f,3,3),
                    prop.IsLighting ? _palette.SecondaryLight : Steel);
                if (w >= 20 && h >= 16)
                {
                    var panel = new Scenery();
                    panel.Part(new(0,-h*.08f,7),new(w*.74f,h*.45f,2),Ink);
                    for (int i=-2;i<=2;i++)
                        panel.Part(new(w*i*.12f,-h*.08f,8),new(w*.06f,h*.32f,2),Steel,-.18f);
                    panel.Attach(root,_box,"Louvers");
                }
                break;
            case BoostPad or LaunchPad or GrindBoost:
                Hull(root, default, new(48, 10, 22), Ink);
                var signal = source is LaunchPad ? Gold : Green;
                Halo(root, signal, 100, 46, 4);
                for (int i = -1; i <= 1; i++)
                {
                    Hull(root,new(i*13,4,0),new(9,4,21),Steel);
                    foreach (int side in new[]{-1,1})
                    {
                        bool up = source is LaunchPad;
                        var point = up ? new Vector3(i*13+side*2,0,12) : new Vector3(i*13,side*2,12);
                        Box(root,point,new(6,2,2),signal,side*-.76f).MaterialOverride = _lighting.Lens(signal);
                    }
                }
                break;
            case ShockHazard:
                Hull(root,new(0,-4,0),new(26,9,13),Ink);
                for (int i = -1; i <= 1; i++)
                {
                    Hull(root,new(i*8,0,0),new(6,14,10),Red,.32f);
                    Box(root,new(i*8-1,5,4),new(3,4,3),Ice,.32f);
                }
                break;
            case RespawnBeacon:
                Box(root, new(0, 32, 0), new(3, 64, 3), Cyan);
                Hull(root, new(0, 10, 0), new(10, 20, 10), Steel);
                Hull(root,new(0,5,0),new(17,10,15),Ink);
                for (int side=-1;side<=1;side+=2)
                    Box(root,new(side*3,11,6),new(7,2,1),Cyan,-side*.78f);
                Box(root, new(0, 18, 0), new(13, 4, 13), Cyan);
                Halo(root, Cyan, 54, 60, 18);
                break;
            case LootProp loot:
                BuildBreakable(root, loot);
                Halo(root, loot.Type == LootType.MineralPatch ? Cyan : Gold, 80, 66, 3);
                break;
            case MineralPickup or LootPickup:
                var tint = source switch
                {
                    MineralPickup m => LevelColorPalette.GetMineralLight(m.Mineral),
                    LootPickup l when l.PickupType == LootPickupType.Mineral => LevelColorPalette.GetMineralLight(l.Mineral),
                    _ => Gold
                };
                Halo(root, tint, 46, 46);
                foreach (int sign in new[] { -1, 1 })
                    root.AddChild(new MeshInstance3D {
                        Mesh = _crystal, Position = new(0,sign*3.5f,0),
                        Rotation = new(0,0,sign < 0 ? Mathf.Pi : 0),
                        MaterialOverride = sign > 0 ? _lighting.Lens(tint) : Paint(tint)
                    });
                for (int i = 0; i < 4; i++)
                {
                    float a = i*Mathf.Pi/2;
                    var facet = Hull(root,new(4*Mathf.Cos(a),3,4*Mathf.Sin(a)),new(1.2f,5,1.2f),Ice);
                    facet.Rotation = new(0,-a,.55f);
                }
                break;
            case HitSpark or MuzzleFlash:
                for (int i=-2; i<=2; i++)
                    Hull(root,default,Vector3.One,Gold,i*(source is HitSpark ? .63f : .34f))
                        .MaterialOverride = _lighting.Lens(i==0 ? new Color("ffedac") : new Color("ff7431"));
                break;
        }
        return root;
    }

    public void BuildDeck(Node3D view, LevelTile tile, Biome previous)
    {
        if (tile is PassageTile passage)
        {
            _land.Add(tile);
            BuildPassage(view,passage);
            return;
        }
        bool stairs = DressDeck(view, tile);
        if (!tile.NaturalGround) BuildRim(view,tile,stairs,previous);
        var region = MissionRoute.Regions[(int)tile.Zone];
        var surface = new Color(region.Ground);
        var trim = new Color(region.Accent);
        if (tile.Event != RideEvent.None || tile.Transition)
        {
            var stations = tile.Event == RideEvent.Lockdown
                ? new[] { RideEvents.Left, RideEvents.Right } : tile.Transition ? new[] { 640f } : new[] { 1160f };
            foreach (float x in stations)
            {
                var p = new Vector3(tile.Position.X+x,-tile.Position.Y-tile.GetGroundYAt(x),-42);
                var light = tile.Event == RideEvent.Lockdown ? Red : tile.Transition ? trim : Cyan;
                Box(view,p+new Vector3(0,92,0),new(22,228,18),Ink);
                Box(view,p+new Vector3(0,92,10),new(4,216,2),light);
                for (int k = 0; k < 3; k++)
                    Box(view,p+new Vector3(0,162+k*19,14),new(38,6,6),light,.28f);
                Box(view,p+new Vector3(0,0,42),new(24,7,76),light);
            }
        }
        if (tile.NaturalGround)
        {
            view.AddChild(DownhillRun.Mesh(tile,surface,Finish(tile.Zone)));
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
                    Box(view,new(lip-10-j*13,y-9,38),new(7,14,2),Gold,-.4f);
                Box(view,new(tile.Position.X+right.StartX+22,-tile.Position.Y-right.StartY-6,38),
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
    }

    public void BuildSky(Node3D view, Node3D skyline, MissionRunData mission)
    {
        BuildLandscape(view, mission.Route);
        _palette = LevelColorPalette.FromMinerals(mission.PrimaryMineral, mission.SecondaryMineral);
        _lighting = new MissionLighting(view,mission);
        _weather = new MissionWeather(view,mission.Route.LandscapeSeed);
        BuildAmbientProps(view);
        using var rng = new RandomNumberGenerator { Seed = (ulong)mission.RunSeed };
        float span = mission.Route.Segments.Count * MissionRoute.Width * .22f;
        // Larger landmarks move with the distant layer, visible for several seconds at a time.
        var planetShader = GD.Load<Shader>("res://scripts/world/Planet.gdshader");
        for (float x = 220; x < span; x += rng.RandfRange(910,1660))
        {
            var zone = mission.Route.Segments[(int)(x / (.22f*MissionRoute.Width))].Zone;
            var region = MissionRoute.Regions[(int)zone];
            var tint = new Color(region.Accent);
            var dusk = new Color(region.Sky);
            var center = new Vector3(x,rng.RandfRange(-58,0),-490);
            if (zone is Biome.Station or Biome.Industrial or Biome.City && rng.Randf() < .65f)
            {
                var hull = dusk.Lerp(new Color(region.Ground),.52f);
                Box(skyline,center,new(212,26,38),hull);
                Box(skyline,center+new Vector3(18,20,0),new(126,19,28),hull,.08f);
                Box(skyline,center+new Vector3(55,35,0),new(36,24,25),hull);
                for (int k = -2; k <= 2; k++)
                {
                    Box(skyline,center+new Vector3(36*k,-18,0),new(31,21,26),hull);
                    Box(skyline,center+new Vector3(36*k,1,20),new(22,3,2),dusk.Lerp(tint,.55f));
                }
                for (int k = -1; k <= 1; k++)
                    Box(skyline,center+new Vector3(-123,k*9,0),new(47-12*Mathf.Abs(k),4,8),dusk.Lerp(tint,.46f));
                continue;
            }
            if (zone is Biome.Caves or Biome.Underwater)
            {
                for (int i = 0; i < 9; i++)
                    Box(skyline,center+new Vector3((i-4)*24,rng.RandfRange(-65,30),0),
                        new(14,rng.RandfRange(60,210),12),dusk.Lerp(tint,rng.RandfRange(.15f,.45f)),(4-i)*.13f);
                continue;
            }
            float r = rng.RandfRange(45,95);
            center.Y += 22;
            var bands = new ShaderMaterial { Shader = planetShader };
            bands.SetShaderParameter("sunlit",tint);
            bands.SetShaderParameter("night",dusk);
            skyline.AddChild(new MeshInstance3D {
                Mesh = new SphereMesh { Radius = r, Height = 2*r, RadialSegments = 24, Rings = 12 },
                Position = center, MaterialOverride = bands });
            if (rng.Randf() < .65f)
                PlanetRings(skyline,center,r,rng.RandfRange(-.6f,.6f),dusk.Lerp(tint,.8f));
        }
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
                    var facade = new Scenery();
                    var sill = wall.Lightened(.08f);
                    facade.Part(new(x,y-4,z),new(87,6,75),sill);
                    facade.Part(new(x+27,y+10,z),new(2,29,3),sill);
                    facade.Part(new(x+27,y+25,z),new(3,3,4),light);
                    for (int row=0; row<6; row++)
                    {
                        float floorY = y-14-row*17;
                        facade.Part(new(x+13,floorY,z+36),new(42,7,2),wall.Darkened(.36f));
                        for (int col=0;col<5;col++)
                        {
                            int pattern = (int)x+row*31+col*17;
                            if ((pattern & 7) < 3) continue;
                            facade.Part(new(x-3+col*8,floorY,z+38),new(5,3,1),
                                pattern%5 == 0 ? light : sill);
                        }
                    }
                    facade.Attach(skyline,_box,"ServiceFloors");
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
