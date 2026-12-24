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
    private readonly Dictionary<(Color,bool,FinishMap), ShaderMaterial> _materials = new();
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
    // Keep layer 1 for the camera and lights. Layer 19 receives contact shading.
    internal const uint TrackLayer = 1u << 18;
    internal static readonly Vector3 ContactOffset = new(0,-48,3);

    internal Decal Contact(Node3D parent, float width, string name)
    {
        var shadow = new Decal
        {
            Name = name, TextureAlbedo = _haloTexture, CullMask = TrackLayer,
            Modulate = new Color(.015f,.026f,.064f,.83f),
            Size = new(width,144,46), Position = ContactOffset,
            UpperFade = .01f, LowerFade = 1.35f, NormalFade = .56f
        };
        parent.AddChild(shadow);
        return shadow;
    }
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

    private ShaderMaterial Paint(Color color, bool unitPart = false, FinishMap map = FinishMap.Enamel)
    {
        if (_materials.TryGetValue((color,unitPart,map), out var material)) return material;
        material = SurfaceMaps.Bind(new ShaderMaterial { Shader = _enamel },map);
        material.SetShaderParameter("pigment",color);
        material.SetShaderParameter("unit_part",unitPart);
        if (color == Cyan || color == Green || color == Gold || color == Red)
            material.SetShaderParameter("lamp",.65f);
        _materials.Add((color,unitPart,map), material);
        return material;
    }

    internal MeshInstance3D Box(Node3D root, Vector3 center, Vector3 size, Color color, float tilt = 0,
        FinishMap? finish = null)
    {
        var map = finish ?? (size.X >= 46 && size.Y >= 18 ? FinishMap.Panel :
            color == Ink ? FinishMap.Carbon : color == Steel || color == Ice ? FinishMap.Alloy : ArmorDetails.Finish(color));
        var mesh = new MeshInstance3D
        {
            Mesh = _box, MaterialOverride = Paint(color,true,map), Position = center,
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

    public Node3D? For(Node2D source)
    {
        if (source is not (EnemyBase or Prop or GrindRail or RailFragment or BoostPad or LaunchPad or GrindBoost
            or LootProp or MineralPickup or LootPickup or ShockHazard or BulletProjectile
            or RespawnBeacon or ExplosionEffect or HitSpark or MuzzleFlash)) return null;
        if (source is BulletProjectile) return new ProjectileModel();
        if (source is ExplosionEffect) return new BreakupModel();
        if (source is ShockHazard) return ShockTrap();
        if (source is RespawnBeacon) return Checkpoint();
        if (source is RaiderEnemy) return Raider();
        if (source is DroneEnemy) return Scout();
        if (source is LootProp loot)
        {
            var salvage = new SalvageModel();
            BuildBreakable(salvage.Intact,loot);
            Halo(salvage.Intact,loot.Type == LootType.MineralPatch ? loot.OreColor(0) : Gold,80,66,3);
            return salvage;
        }
        if (source is BombBot) return Bomb();
        Node3D root = source switch {
            CombatDroneEnemy { IsWarden:true } => new WardenRig(),
            CombatDroneEnemy => new OrdnanceRig { Name = "Gunner" },
            _ => new Node3D()
        };
        switch (source)
        {
            case BiomeMob mob:
                root.AddChild(MobModel(mob.Species));
                break;
            case CombatDroneEnemy:
                Hull(root, default, new(24, 14, 14), new("b47b35"));
                FitDrone(root,source is CombatDroneEnemy { IsGuardian: true });
                Hull(root, new(0, 0, 8), new(18, 8, 4), Ink);
                var gunner = (OrdnanceRig)root;
                gunner.Eye = Hull(root,new(2,0,11),new(10,3.6f,2),Red);
                gunner.Eye.MaterialOverride = _optic;
                if (source is CombatDroneEnemy { IsGuardian: true } guardian)
                {
                    if (guardian.IsWarden)
                    {
                        Color accent = new(new[] { "ffaf37","74edff","9cef55","ff6230","bc82ff","ffe7a6" }[guardian.Sector]);
                        var rig = (WardenRig)root;
                        FitWarden(rig,guardian.Sector,accent);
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
                    var pod = new Node3D { Name = side<0 ? "Port" : "Starboard" };
                    root.AddChild(pod);
                    gunner.Pods[side<0 ? 0 : 1] = pod;
                    Hull(pod,new(0,6,-1),new(4,10,5),ArmorDetails.Alloy);
                    Hull(pod,new(0,5,0),new(6,2,6),Steel);
                    Hull(pod,default,new(8,9,8),Ink);
                    Hull(pod,new(0,-2,4),new(7,5,3),ArmorDetails.Iron);
                    Strip(pod,new(0,-2,6),new(4,2,1),Red);
                    Hull(pod,new(0,1,5),new(7,1.4f,2),ArmorDetails.Brass);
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
                {
                    var mounts = new Scenery();
                    for (float x = 24; x < rail.Width; x += 120)
                    {
                        var p = tile.ToLocal(rail.StartPoint.Lerp(rail.EndPoint, x / rail.Width));
                        var floor = tile.GetGroundYAt(p.X);
                        if (floor <= p.Y) continue;
                        var length = floor - p.Y;
                        var center = new Vector2(x - rail.Width / 2, 0) + new Vector2(0, -length / 2).Rotated(rail.Angle);
                        void Part(float dx,float y,float z,float width,float height,float depth,Color color,FinishMap map)
                        {
                            var at = center+new Vector2(dx,y).Rotated(rail.Angle);
                            mounts.Part(new(at.X,at.Y,z),new(width,height,depth),color,rail.Angle,finish:map);
                        }
                        Part(0,0,-3,5,length,5,Steel,FinishMap.Alloy);
                        if (length<=17) continue;
                        float foot = -length*.5f+4;
                        Part(0,foot,-3,10,10,8,Ink,FinishMap.Panel);
                        Part(0,foot,1,6,3,2,ArmorDetails.Alloy,FinishMap.Alloy);
                        Part(0,-foot,-3,10,7,8,Ink,FinishMap.Grate);
                        Part(0,-foot,1,5,2,2,Steel,FinishMap.Alloy);
                        if (length<=35) continue;
                        Part(1,0,-.5f,1.6f,length-12,2,ArmorDetails.Brass,FinishMap.Copper);
                        for (float y=foot+17;y<-foot-9;y+=26)
                        {
                            Part(0,y,-3,8,6,8,Ink,FinishMap.Panel);
                            Part(0,y,1,5,2,2,Steel,FinishMap.Alloy);
                        }
                    }
                    mounts.Attach(root,_armor,"RailMounts");
                }
                break;
            case Prop prop:
                root.Position = new(0, 0, prop.Layer == Prop.PropLayer.Background ? -55 : -18);
                float w = prop.PropWidth, h = prop.PropHeight;
                Hull(root, default, new(w,h,14), Ink.Lerp(_palette.PrimaryMedium, 0.35f),finish:FinishMap.Panel);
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
                BuildPad(root,source);
                break;
            case LootPickup { PickupType: LootPickupType.Scrap }:
                BuildScrap(root);
                break;
            case MineralPickup or LootPickup:
                var tint = LevelColorPalette.GetMineralLight(source is MineralPickup m ? m.Mineral : ((LootPickup)source).Mineral);
                Halo(root, tint, 46, 46);
                foreach (int sign in new[] { -1, 1 })
                    root.AddChild(new MeshInstance3D {
                        Mesh = _crystal, Position = new(0,sign*3.5f,0),
                        Rotation = new(0,0,sign < 0 ? Mathf.Pi : 0),
                        MaterialOverride = sign > 0 ? _lighting.Lens(tint) : Paint(tint,map:FinishMap.Crystal)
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

    // Also used by the opening convoy, which has no mission lighting rig.
    internal MobShell MobModel(MobSpecies species)
    {
        var shell = new MobShell { Name = "Shell" };
        Material lights = _lighting != null ? _lighting.Lens(Red) : Paint(Red,true);
        Node3D mount = shell;
        MobShapes.Build(species, (center, size, tint, tilt) => {
            var part = Hull(mount,center,size,tint == Red ? Red : tint.Lerp(new Color("343c46"),.21f),tilt);
            if (tint != Red) return;
            if (mount == shell.Joint(MobJoint.Sensor))
            {
                shell.Optic = part;
                part.MaterialOverride = _optic;
            }
            else part.MaterialOverride = lights;
        },joint => mount = shell.Joint(joint));
        FitMob(shell,species);
        if (species.Role == MobRole.Swarm)
            Hull(shell.Joint(MobJoint.Sensor),new(-4,1,13),new(2,2,1),Red).MaterialOverride = lights;
        return shell;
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
            var layer = GroundFinish(tile.Zone);
            view.AddChild(DownhillRun.Mesh(tile,surface,Finish(layer==FinishMap.Panel ? FinishMap.Grate : layer)));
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
            // The rim and continuous rock mesh already cover the lower ground.
            if (RockBed(tile) && body.Name != "UpperPlatform") continue;
            var p = shape.GlobalPosition;
            if (shape is CollisionShape2D { Shape: RectangleShape2D rect })
            {
                // The front of the upper deck is the beveled bridge lip.
                bool upper = body.Name == "UpperPlatform";
                Box(view, new(p.X, -p.Y,upper ? -14 : 0), new(rect.Size.X,rect.Size.Y,upper ? 16 : 44),
                    surface,-shape.GlobalRotation,GroundFinish(tile.Zone));
            }
            else if (shape is CollisionPolygon2D polygon)
            {
                view.AddChild(new CsgPolygon3D
                {
                    Position = new(p.X, -p.Y, 22), Depth = 44, Material = Paint(surface,map:GroundFinish(tile.Zone)),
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
        _weather = new MissionWeather(view,mission.Route.LandscapeSeed,_lighting.SunDirection);
        BuildAmbientProps(view);
        using var rng = new RandomNumberGenerator { Seed = (ulong)mission.RunSeed };
        float span = mission.Route.Segments.Count * MissionRoute.Width * .22f;
        var distant = new Scenery();
        // Larger landmarks move with the distant layer, visible for several seconds at a time.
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
                // Anchor the distant crystal and reef fans below the horizon.
                // Keep the existing random draws so the next planet stays put.
                var map = zone == Biome.Caves ? FinishMap.Crystal : FinishMap.Reef;
                for (int i = 0; i < 9; i++)
                {
                    float top = center.Y+rng.RandfRange(-65,30)+rng.RandfRange(60,210)*.5f;
                    var color = dusk.Lerp(tint,rng.RandfRange(.15f,.45f));
                    var foot = new Vector3(x+(i-4)*10,-361,center.Z);
                    var tip = new Vector3(x+(i-4)*29,top,center.Z);
                    var axis = tip-foot;
                    float angle = -Mathf.Atan2(axis.X,axis.Y);
                    distant.Shards.Part((foot+tip)*.5f,new(36,axis.Length(),34),color,angle,finish:map,yaw:x+i);
                    if (zone==Biome.Underwater)
                        distant.Leaves.Part(tip+Vector3.Down*28,new(27,73,22),color,angle*1.6f,finish:map);
                }
                continue;
            }
            float r = rng.RandfRange(45,95);
            center.Y += 22;
            float? tilt = rng.Randf() < .65f ? rng.RandfRange(-.6f,.6f) : null;
            Planet(skyline,center,r,tint,dusk,_lighting.SunDirection,tilt,dusk.Lerp(tint,.8f),_landscapeSeed);
        }
        for (int i = 0; i < span/13; i++)
            Box(skyline, new(rng.RandfRange(-500, span+500), rng.RandfRange(-180, 50), -680),
                Vector3.One * rng.RandfRange(0.7f, 2), Ice);
        var ridges = new Scenery();
        var hills = new Scenery();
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
            float lean = Mathf.Sin(x*.573f);
            switch (zone)
            {
                case Biome.Mountain:
                    ridges.Part(new(x,y+55-(h+55)*.5f,z),new(303,h+55,152),
                        wall.Lerp(Ice,.47f),lean*.13f,finish:FinishMap.Ice,yaw:x);
                    break;
                case Biome.Hills: case Biome.Desert:
                    hills.Part(new(x,y*.6f-197,z),new(zone == Biome.Hills ? 594 : 356,302,140),wall,
                        lean*.19f,finish:GroundFinish(zone),yaw:lean*.7f);
                    if (zone == Biome.Desert)
                        distant.Rocks.Part(new(x,y-117,z+70),new(84,176,66),wall,lean*.23f,finish:FinishMap.Sandstone,yaw:x);
                    break;
                case Biome.Jungle: case Biome.Underwater:
                    distant.Part(new(x,y-h/2,z),new(19,h,18),wall,.13f*lean,finish:LandscapeFinish(zone));
                    for (int k = -1; k <= 1; k++)
                    {
                        var tip = new Vector3(x+k*29-h*.061f*lean,y-Mathf.Abs(k)*16,z+15);
                        if (zone==Biome.Jungle)
                            hills.Part(tip,new(101,63+18*lean,68),k==0 ? wall.Lightened(.06f) : wall,
                                -.31f*k,finish:FinishMap.Leaf,yaw:x+k);
                        else
                        {
                            // The outer fronds can turn edge-on. Join each to
                            // the leaning stalk even in that narrow projection.
                            float a = k*.53f+.22f*lean, length = 91+22*Mathf.Sin(x+k*3);
                            var axis = new Vector3(Mathf.Sin(a),Mathf.Cos(a),0);
                            var fork = new Vector3(x-(h*.5f-65)*Mathf.Tan(.13f*lean),y-65,z);
                            distant.Branch(fork,tip-axis*(length*.21f),8,wall,FinishMap.Reef);
                            distant.Leaves.Part(tip,new(26,length,22),wall,-a,finish:FinishMap.Reef,yaw:x+k);
                        }
                    }
                    break;
                case Biome.Caves:
                    distant.Shards.Part(new(x,y-35-h*.5f,z),new(151,h,117),wall,lean*.16f,finish:FinishMap.Basalt,yaw:x);
                    float inside = CaveDepth(mission.Route,index,x,.22f);
                    var roof = new Vector3(x,278-(111-y*.36f)*inside,z);
                    distant.Rocks.Part(roof,new(158,128+75*inside,115),wall,.36f*lean,yaw:x);
                    for (int j=-1;j<=1;j++)
                    {
                        float length = (49+21*Mathf.Sin(x+j*2))*inside;
                        if (length<9) continue;
                        var tooth = roof+new Vector3(37*j,-65-length*.41f,25);
                        distant.Rocks.Part(tooth,new(63,64+length,59),wall,-j*.25f,yaw:x+j);
                        distant.Shards.Part(tooth+new Vector3(5,-length*.65f,24),new(26,length,29),
                            wall.Lerp(light,.39f),Mathf.Pi+.21f*j,finish:FinishMap.Basalt);
                    }
                    distant.Shards.Part(new(x+15,y-76,z+50),new(14,61,17),light,.3f);
                    break;
                case Biome.Ruins:
                    distant.Part(new(x,y-h/2,z),new(44,h,34),wall,finish:FinishMap.Masonry);
                    distant.Part(new(x,y,z),new(75,18,56),wall,finish:FinishMap.Masonry);
                    distant.Part(new(x,y-24,z+18),new(40,6,4),light,finish:FinishMap.Masonry);
                    for (int j=-2;j<=2;j++)
                    {
                        distant.Part(new(x+j*8,y-82,z+17),new(4,97,6),wall.Darkened(.52f),finish:FinishMap.Masonry);
                        distant.Part(new(x+j*11,y,z+28),new(7,7,3),light,.785f,finish:FinishMap.Copper);
                    }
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
        ridges.Attach(skyline,Summit,"DistantPeaks");
        hills.Attach(skyline,Canopy,"DistantHills");
        distant.Attach(skyline,_armor,"DistantScenery");
    }
}
