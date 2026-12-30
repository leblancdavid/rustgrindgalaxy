#nullable enable
using Godot;
using System.Collections.Generic;
using System.Linq;

// Shared primitive meshes keep the blockout cheap and individually replaceable.
public sealed partial class PlaceholderModels
{
    private readonly BoxMesh _box = new();
    private ArrayMesh? _crystal;
    private readonly Dictionary<(Color,bool,FinishMap,bool), ShaderMaterial> _materials = new();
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
    internal static readonly Vector3 ContactOffset = new(0,-6,2);

    internal Decal Contact(Node3D parent, float width, string name)
    {
        var shadow = new Decal
        {
            Name = name, TextureAlbedo = _haloTexture, CullMask = TrackLayer, TopLevel = true,
            Modulate = new Color(.012f,.018f,.043f,.94f),
            Size = new(width,186,32), Position = ContactOffset,
            UpperFade = 16, LowerFade = 1.26f, NormalFade = .72f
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
                AlbedoTexture = _haloTexture, AlbedoColor = new Color(tint, .17f),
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

    private ShaderMaterial Paint(Color color, bool unitPart = false, FinishMap map = FinishMap.Enamel,
        bool signal = true)
    {
        bool lamp = signal && (color == Cyan || color == Green || color == Gold || color == Red);
        var key = (color,unitPart,map,lamp);
        if (_materials.TryGetValue(key, out var material)) return material;
        material = SurfaceMaps.Armor(_enamel,map);
        material.SetShaderParameter("pigment",color);
        material.SetShaderParameter("unit_part",unitPart);
        if (lamp) material.SetShaderParameter("lamp",1.78f);
        _materials.Add(key, material);
        return material;
    }

    // A faction may pick the exact hue of a signal lamp. Keep its paint
    // opaque and separate from the lenses and gameplay warnings.
    private MeshInstance3D Plating(Node3D parent,Vector3 p,Vector3 size,Color color,float tilt=0,
        FinishMap finish=FinishMap.Armor,MobShape shape=MobShape.Block)
    {
        var part = new MeshInstance3D {
            Mesh = ChassisMesh(shape), MaterialOverride = Paint(color,true,finish,signal:false),
            Position = p, Rotation = new(0,0,tilt), Scale = size
        };
        parent.AddChild(part);
        return part;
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

    private Node3D Robot(RobotPaint? colors)
    {
        var root = new Node3D();
        var shell = colors?.Primary ?? new Color("c14b36");
        var light = Red;
        Plating(root, new(0, 7, 0), new(19, 14, 14), shell,shape:MobShape.Cowl);
        Cowl(root, new(3, 7, 0), new(16, 8, 16), Ink);
        PairAcrossHull(Hull(root, new(6, 8, 8), new(8, 3, 2), light));
        Box(root, new(-6, 16, 0), new(2, 7, 2), Steel);
        Box(root, new(-6, 20, 0), new(4, 3, 4), light);
        Box(root, new(-1, -6, 0), new(14, 10, 12), Ink);
        Plating(root, new(-1, -5, 0), new(12, 6, 13), colors?.Secondary ?? shell);
        Box(root, new(-1, -12, 0), new(8, 3, 8), light);
        for (int s=-1;s<=1;s+=2)
            Plating(root,new(-1+s*2,-5,-s*8),new(6,12,7),shell,s*.35f,shape:MobShape.Cowl);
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
        var colors = (source as EnemyBase)?.RobotColors;
        if (source is RaiderEnemy) return Raider(colors);
        if (source is DroneEnemy) return Scout(colors);
        if (source is LootProp loot)
        {
            var salvage = new SalvageModel();
            BuildBreakable(salvage.Intact,loot);
            salvage.Seat(loot);
            SalvageGlow(salvage.Intact,SalvageTint(loot),58,49,3);
            return salvage;
        }
        if (source is BombBot) return Bomb(colors);
        Node3D root = source switch {
            MineralPickup or LootPickup => new PickupModel(),
            CombatDroneEnemy { IsWarden:true } => new WardenRig { Name = "Warden" },
            CombatDroneEnemy => new OrdnanceRig { Name = "Gunner" },
            _ => new Node3D()
        };
        switch (source)
        {
            case BiomeMob mob:
                root.AddChild(MobModel(mob.Species,colors));
                if (mob.RailPatrol)
                {
                    var trim = new Color(mob.Species.Shell);
                    var zone = mob.GuardedTile.Zone;
                    var stripe = mob.PatrolAccent;
                    var rig = new Scenery();
                    if (mob.Grinding)
                    {
                        root.Position = new(0,0,RailDepth);
                        rig.Part(new(0,-10,0),new(33,4,13),Ink,finish:FinishMap.Carbon);
                        rig.Part(new(0,-12,0),new(27,2,14),stripe,lit:true);
                        for (int i=-1;i<=1;i+=2)
                        {
                            rig.Part(new(17*i,-8,0),new(9,3,14),trim,i*.52f);
                            rig.Part(new(i*8,-10,0),new(5,3,15),Gold,lit:true);
                            var fin = new Vector3(16*i,-7,5);
                            switch (zone)
                            {
                                case Biome.Mountain or Biome.IceFjord or Biome.Caves or Biome.Abyss:
                                    rig.Shards.Part(fin,new(5,14,5),stripe,-i*.89f,lit:true);
                                    break;
                                case Biome.Jungle or Biome.Hills or Biome.Wildwood or Biome.Underwater:
                                    rig.Leaves.Part(fin,new(7,17,4),stripe,-i*1.18f,lit:true);
                                    break;
                                case Biome.Desert or Biome.Barrens or Biome.SunDunes or Biome.Caldera:
                                    rig.Part(fin,new(14,4,4),stripe,i*.45f,lit:true);
                                    rig.Part(fin+Vector3.Up*3,new(10,2,3),trim,i*.58f);
                                    break;
                                default:
                                    rig.Part(fin,new(12,6,6),Steel,finish:FinishMap.Radiator);
                                    for (int j=-1;j<=1;j++) rig.Part(fin+new Vector3(3*j,0,3),new(1.6f,5,2),stripe,lit:true);
                                    break;
                            }
                        }
                    }
                    else
                    {
                        for (int i=-1;i<=1;i+=2)
                        {
                            rig.Part(new(-6,3,10*i),new(19,6,5),Ink,finish:FinishMap.Radiator);
                            rig.Part(new(-10,7,10*i),new(16,5,4),trim,-.52f);
                            rig.Part(new(-16,3,10*i),new(3,4,5),stripe,lit:true);
                        }
                    }
                    // The board follows the rail normal. Engine pods bank and dive with the hull.
                    rig.Attach(mob.Grinding ? root : root.GetChild<MobShell>(0),Casting,
                        mob.Grinding ? "GrindBoard" : "InterceptorPods",castShadow:true);
                }
                break;
            case CombatDroneEnemy:
                if (source is CombatDroneEnemy { IsWarden:true } warden) colors ??= Wardens[warden.Sector];
                bool boss = source is CombatDroneEnemy { IsGuardian: true };
                Vector3 shellSize = source is CombatDroneEnemy { IsWarden:true } unit ? unit.Sector switch
                {
                    0 => new(39,21,18), 1 => new(27,12,16), 2 => new(30,25,18),
                    3 => new(28,28,17), 4 => new(18,15,14), _ => new(29,23,17)
                } : new(25,15,16);
                Plating(root,default,shellSize,colors?.Primary ?? new Color("b47b35"),
                    shape:source is CombatDroneEnemy { IsWarden:true, Sector:2 or 3 } ? MobShape.Orb : MobShape.Chest)
                    .PrintPanel(top:PanelPrint.Engine);
                Plating(root,new(0,-7,0),new(12,5,12),ArmorDetails.Iron,Mathf.Pi,FinishMap.Alloy,MobShape.Muzzle);
                Plating(root,new(0,-8,0),new(7.5f,1,7.5f),Ink,shape:MobShape.Cylinder);
                FitDrone(root,boss,colors);
                Cowl(root,default,new(18,7.4f,21),Ink);
                if (boss) Cowl(root,default,new(16,5.6f,25),ArmorDetails.Seal);
                var gunner = (OrdnanceRig)root;
                gunner.Eye = Cowl(root,new(2,0,boss ? 13 : 11),new(10,3.6f,2),Red,profile:LensShell);
                PairAcrossHull(gunner.Eye);
                gunner.Eye.MaterialOverride = _optic;
                if (source is CombatDroneEnemy { IsGuardian: true } guardian)
                {
                    if (guardian.IsWarden)
                    {
                        var rig = (WardenRig)root;
                        FitWarden(rig,guardian.Sector,colors ?? Wardens[guardian.Sector]);
                        if (guardian.Sector == 0)
                            foreach (int side in new[]{-1,1})
                            {
                                var ram = rig.Arm(side);
                                Hull(root,new(side*25,1,0),new(7,19,15),Ink);
                                Hull(ram,new(side*26,-8,0),new(10,21,21),Steel,side*.16f);
                                Box(ram,new(side*25,-17,0),new(16,7,29),Gold)
                                    .SetInstanceShaderParameter("hazard_stripes",true);
                            }
                    }
                    else for (int side = -1; side <= 1; side += 2)
                    {
                        Plating(root,new(side*19,9,0),new(6,20,12),colors?.Primary ?? Cyan,side*-.55f,shape:MobShape.Bracer)
                            .PrintPanel(PanelPrint.Pod);
                        Hull(root,new(side*22,-5,0),new(13,5,13),Ink);
                    }
                }
                foreach (var side in new[] { -1, 1 })
                {
                    if (root is not WardenRig)
                        Plating(root,new(side*15,1,0),new(9,20,12),colors?.Secondary ?? Steel,side*.5f,shape:MobShape.Shoulder)
                            .PrintPanel(end:PanelPrint.Pod);
                    Hull(root,new(side*15,2,0),new(5,9,15),Ink,side*.5f);
                    var pod = new Node3D { Name = side<0 ? "Port" : "Starboard" };
                    root.AddChild(pod);
                    gunner.Pods[side<0 ? 0 : 1] = pod;
                    // Each telescoping carriage supports both ends of a single pod.
                    Hull(pod,new(0,6,0),new(4,10,15),ArmorDetails.Alloy);
                    Cowl(pod,new(0,5,0),new(6,2,17),Steel);
                    Cowl(pod,default,new(8,8.4f,20),Ink);
                    var cap = Plating(pod,new(0,-2,0),new(7.4f,5,23),colors?.Primary ?? ArmorDetails.Iron,shape:MobShape.Cowl);
                    cap.SetInstanceShaderParameter("end_intake",true);
                    PairAcrossHull(Cowl(pod,new(0,-2,11.45f),new(4.2f,2.2f,.8f),new("b42a24"),profile:LensShell));
                    gunner.Lenses[side<0 ? 0 : 1] = BurstLens(pod,side);
                    Cowl(pod,new(0,1,0),new(7.7f,1.4f,22),ArmorDetails.Brass);
                }
                break;
            case EnemyBase:
                var bot = Robot(colors);
                bot.Position = new(0, 14, 0);
                root.AddChild(bot);
                break;
            case RailFragment piece:
                root.Position = new(0,0,-5);
                var broken = new Node3D { Name = "BrokenSpan", Position = Vector3.Up * 4 };
                root.AddChild(broken);
                BuildRailDebris(broken,piece.GetParent<GrindRail>().RenderedFinish,piece.Width);
                break;
            case GrindRail rail:
                root.Position = new(0, 0, RailDepth);
                BuildGrindSurface(root, rail);
                if (rail.Suspended && rail.PrevRail != null && rail.NextRail != null) break;
                if (rail.GetParent() is LevelTile tile)
                {
                    var mounts = new Scenery();
                    if (tile.Wall?.Rail == rail)
                    {
                        // Suspended induction coils leave the lower routes visible.
                        for (float x=42-rail.Width/2; x<rail.Width/2; x+=96)
                        {
                            mounts.Part(new(x,-10,0),new(40,9,13),Ink,finish:FinishMap.Radiator);
                            mounts.Part(new(x,-15,0),new(24,3,9),WallLight,lit:true);
                            for (int s=-1;s<=1;s+=2)
                                mounts.Part(new(x+s*18,-11,0),new(4,8,15),Gold,-s*.36f);
                        }
                        mounts.Attach(root,Casting,"SkyCoils");
                        break;
                    }
                    float angle = rail.Angle;
                    foreach (var (_,center,length) in RailPosts(tile,rail))
                    {
                        void Part(float y,float width,float height,float depth,Color color,FinishMap map)
                        {
                            var at = center+new Vector2(0,y).Rotated(angle);
                            mounts.Part(new(at.X,at.Y,-3),new(width,height,depth),color,angle,finish:map);
                        }
                        if (NaturalRailMount(mounts,center,rail,length,angle)) continue;
                        Part(0,5,length,5,Steel,FinishMap.Alloy);
                        if (length<=17) continue;
                        float foot = -length*.5f+4;
                        Part(foot,10,10,8,Ink,FinishMap.Panel);
                        Part(foot,6,3,9,ArmorDetails.Alloy,FinishMap.Alloy);
                        Part(-foot,10,7,8,Ink,FinishMap.Grate);
                        Part(-foot,5,2,9,Steel,FinishMap.Alloy);
                        for (float y=foot+17;y<-foot-9;y+=26)
                            Part(y,8,5,8,ArmorDetails.Brass,FinishMap.Copper);
                    }
                    mounts.Attach(root,Casting,"RailMounts",castShadow:true);
                }
                break;
            case Prop prop:
                root.Position = new(0, 0, prop.Layer == Prop.PropLayer.Background ? -55 : -18);
                float w = prop.PropWidth, h = prop.PropHeight;
                Cowl(root,default,new(w,h,14),Ink.Lerp(_palette.PrimaryMedium,.35f),finish:FinishMap.Bulkhead,profile:Casting);
                if (prop.IsLighting)
                {
                    PairAcrossHull(Strip(root,new(0,h*.32f,7),new(w*.72f,3,3),_palette.SecondaryLight));
                    SignalLight(root,new(0,h*.32f,14),_palette.SecondaryLight,58);
                }
                if (w >= 20 && h >= 16)
                {
                    var panel = Cowl(root,new(0,-h*.06f,7),new(w*.7f,h*.46f,2),Steel,finish:FinishMap.Radiator);
                    panel.Name = "Louvers";
                    PairAcrossHull(panel);
                }
                break;
            case BoostPad or LaunchPad or GrindBoost:
                BuildPad(root,source);
                break;
            case MineralPickup or LootPickup:
                var tint = SalvageTint(source);
                var pickup = (PickupModel)root;
                pickup.Tint = tint;
                pickup.Scrap = source is LootPickup { PickupType: LootPickupType.Scrap };
                pickup.Scale = Vector3.One * (pickup.Scrap ? 1.28f : 1.46f);
                pickup.Glow = SalvageGlow(root,tint,33,35);
                if (pickup.Scrap)
                {
                    BuildScrap(pickup);
                    break;
                }
                var gem = Hull(root,default,new(12,14,12),tint,finish:FinishMap.Crystal);
                gem.Mesh = _crystal ??= CutGem();
                break;
        }
        return root;
    }

    // Also used by the opening raid, which has no mission lighting rig.
    internal MobShell MobModel(MobSpecies species,RobotPaint? colors=null)
    {
        var shell = new MobShell { Name = "Shell" };
        Material lights = _lighting != null ? _lighting.Lens(Red) : Paint(Red,true);
        var casing = species.Body switch
        {
            MobBody.Mask or MobBody.Idol => FinishMap.Inlay,
            MobBody.Crystal => FinishMap.Crystal,
            MobBody.Beetle or MobBody.Crab => FinishMap.Chitin,
            MobBody.Moth or MobBody.Bloom => FinishMap.Membrane,
            MobBody.Bell or MobBody.Ray => FinishMap.Nacre,
            MobBody.Fungus => FinishMap.Spore,
            MobBody.Serpent => FinishMap.Scales,
            _ => FinishMap.Armor
        };
        var palette = colors ?? RobotPaint.Native(species);
        Node3D mount = shell;
        MobShapes.Build(species, (center, size, coat, tilt, shape) => {
            var material = coat == MobCoat.Seal ? FinishMap.Carbon :
                shape==MobShape.Cylinder && casing is FinishMap.Spore or FinishMap.Nacre ? FinishMap.Alloy : casing;
            var part = Plating(mount,center,size,palette.Resolve(coat),tilt,material,shape);
            if (shape == MobShape.Muzzle)
                part.PrintPanel(PanelPrint.Vent,PanelPrint.Vent);
            else if (coat == MobCoat.Primary)
            {
                if (shape == MobShape.Dome && species.Body == MobBody.Beetle)
                    part.PrintPanel(top:PanelPrint.Shell);
                else if (shape == MobShape.Helmet)
                    part.PrintPanel(top:PanelPrint.Crown);
                else if (material == FinishMap.Armor && size.X >= 20)
                    part.PrintPanel(top:PanelPrint.Engine);
            }
            if (shape == MobShape.Cowl && coat == MobCoat.Seal)
                part.SetInstanceShaderParameter("end_intake",true);
            if (coat == MobCoat.Optic)
            {
                PairAcrossHull(part);
                shell.Optic = part;
                part.Name = "Optic";
                part.MaterialOverride = _optic;
                int aperture = species.Attack switch
                {
                    MobAttack.Ram or MobAttack.Pounce or MobAttack.Dive or MobAttack.Stomp => 1,
                    MobAttack.Pulse or MobAttack.Nova or MobAttack.Spiral or MobAttack.Helix => 2,
                    MobAttack.Snipe or MobAttack.Mark or MobAttack.Seeker => 3,
                    MobAttack.Volley or MobAttack.Fan or MobAttack.Fork or MobAttack.Rain => 4,
                    _ => 0
                };
                part.SetInstanceShaderParameter("aperture_kind",aperture);
            }
            else if (coat==MobCoat.Thruster) part.MaterialOverride = lights;
        },joint => mount = shell.Joint(joint));
        FitMob(shell,species,palette);
        if (species.Role == MobRole.Swarm)
        {
            var auxiliary = Hull(shell.Joint(MobJoint.Sensor),new(-4,1,12.5f),new(2,2,1),Red);
            PairAcrossHull(auxiliary);
            auxiliary.MaterialOverride = lights;
        }
        return shell;
    }

    public void BuildDeck(Node3D view, LevelTile tile, Biome previous,List<float>? actorXs)
    {
        if (tile is PassageTile passage)
        {
            _land.Add(tile);
            BuildPassage(view,passage);
            return;
        }
        var region = MissionRoute.Regions[(int)tile.Zone];
        var surface = new Color(region.Ground);
        var trim = new Color(region.Accent);
        if (tile.Wall != null) BuildRideWall(view,tile);
        if (tile.IsRailCourse) BuildCourseScenery(view,tile);
        if (tile.Event == RideEvent.Lockdown)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float x = RideEvents.CenterX + side*RideEvents.Radius;
                var p = new Vector3(tile.Position.X+x,-tile.Position.Y-tile.LeftGroundY,0);
                ReserveSignal(p.X,25);
                var boundary = Cowl(view,p+new Vector3(0,-5,0),new(44,13,52),Ink,finish:FinishMap.Bulkhead,profile:Casting);
                PaintSignal(boundary,Red,SignalMark.Caution);
                Cowl(view,p+new Vector3(0,1,-21),new(27,14,13),Steel,finish:FinishMap.Radiator,profile:Casting);
                Strip(view,p+new Vector3(0,2,0),new(8,3,48),Red);
            }
        }
        else if (tile.Event != RideEvent.None || tile.Transition)
        {
            float x = tile.Transition ? 640 : RideEvents.GateX;
            var p = new Vector3(tile.Position.X+x,-tile.Position.Y-tile.GetGroundYAt(x),-42);
            ReserveSignal(p.X,19);
            var light = tile.Transition ? trim : Cyan;
            Cowl(view,p+new Vector3(0,92,0),new(22,228,18),Ink,finish:FinishMap.Bulkhead,profile:Casting);
            Cowl(view,p+new Vector3(0,92,10),new(4,216,2),light,profile:Casting);
            for (int k = 0; k < 3; k++)
                Cowl(view,p+new Vector3(0,162+k*19,14),new(38,6,6),light,.28f,profile:Casting);
            Cowl(view,p+new Vector3(0,0,42),new(24,7,76),light,profile:Casting);
        }
        bool stairs = DressDeck(view, tile, actorXs);
        if (!tile.NaturalGround) BuildRim(view,tile,stairs,previous);
        if (tile.NaturalGround)
        {
            var layer = GroundFinish(tile.Zone);
            view.AddChild(DownhillRun.Mesh(tile,surface,Finish(layer==FinishMap.Panel ? FinishMap.Grate : layer)));
            return;
        }
        if (tile.Transition)
        {
            var from = MissionRoute.Regions[(int)previous];
            // Frame the border with the two local silhouettes. The chevrons
            // point from the ordinary grind line toward the optional shelf.
            var border = new Scenery();
            for (int s=-1;s<=1;s+=2)
            {
                var zone = s<0 ? previous : tile.Zone;
                var local = MissionRoute.Regions[(int)zone];
                var tint = new Color(local.Accent);
                var foot = new Vector3(tile.Position.X+640+s*320,-tile.Position.Y-tile.LeftGroundY,-125);
                // The climbing prop occupies the old landmark's patch of ground.
                // Move the outgoing silhouette to the approach, clear of its face.
                bool approachSide = s<0 && tile.Wall!=null;
                var basePoint = foot+Vector3.Down*25;
                if (approachSide) basePoint.X = tile.Position.X+55;
                border.Draw(Signature(zone),basePoint,approachSide ? .8f : 1.19f,new Color(local.Ground).Darkened(.32f),tint);
                for (int i=0;i<3;i++)
                {
                    var post = foot+new Vector3(approachSide ? 224+i*30 : -s*(90+i*36),0,65);
                    border.Part(post+Vector3.Up*24,new(9,56,9),Ink);
                    border.Part(post+Vector3.Up*51,new(12,10,12),tint);
                }
            }
            if (tile.GetNodeOrNull<GrindRail>("Overlook") is { } rail)
            {
                var approach = MissionView3D.Point(rail.StartPoint,-21);
                for (int i=0;i<3;i++)
                {
                    var p = approach+new Vector3(-73+i*23,-44+i*14,0);
                    border.Part(p,new(14,3,4),Gold,.22f);
                    border.Part(p+new Vector3(5,-5,0),new(3,12,4),Gold,.22f);
                }
            }
            border.Attach(view,Casting,"Border",castShadow:true);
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

    public void BuildSky(Node3D view, MissionRunData mission, IReadOnlyList<LevelTile> tiles)
    {
        BuildLandscape(view, mission.Route, tiles);
        _palette = LevelColorPalette.FromMinerals(mission.PrimaryMineral, mission.SecondaryMineral);
        _lighting = new MissionLighting(view,mission);
        _weather = new MissionWeather(view,mission.Route,_lighting.SunDirection,tiles);
        BuildAmbientProps(view);
        using var rng = new RandomNumberGenerator { Seed = (ulong)mission.RunSeed };
        BuildOrbit(mission.Route);
        var skyline = _skyline;
        float span = mission.Route.Segments.Count * MissionRoute.Width / SkylineScale;
        var distant = new Scenery();
        // Larger landmarks move with the distant layer, visible for several seconds at a time.
        for (float x = 220; x < span; x += rng.RandfRange(910,1660))
        {
            var zone = mission.Route.Segments[(int)(x*SkylineScale/MissionRoute.Width)].Zone;
            var region = MissionRoute.Regions[(int)zone];
            var tint = new Color(region.Accent);
            var dusk = new Color(region.Sky);
            float elevation = LandscapeY(x*SkylineScale)/SkylineScale;
            var center = new Vector3(x,elevation+rng.RandfRange(-58,0),-490);
            if (zone is Biome.Station or Biome.Industrial or Biome.City && rng.Randf() < .65f)
            {
                var hull = dusk.Lerp(new Color(region.Ground),.52f);
                Freighter(center,hull,dusk.Lerp(tint,.55f),zone);
                continue;
            }
            if (zone is Biome.Caves or Biome.Underwater)
            {
                // Anchor the distant crystal and reef fans below the horizon.
                var map = zone == Biome.Caves ? FinishMap.Prism : FinishMap.Polyp;
                for (int i = 0; i < 9; i++)
                {
                    float top = center.Y+rng.RandfRange(-65,30)+rng.RandfRange(60,210)*.5f;
                    var color = dusk.Lerp(tint,rng.RandfRange(.15f,.45f));
                    var foot = new Vector3(x+(i-4)*10,elevation-361,center.Z);
                    var tip = new Vector3(x+(i-4)*29,top,center.Z);
                    var axis = tip-foot;
                    float angle = -Mathf.Atan2(axis.X,axis.Y);
                    distant.Shards.Part((foot+tip)*.5f,new(36,axis.Length(),34),color,angle,finish:map,yaw:x+i);
                    if (zone==Biome.Underwater)
                        distant.Leaves.Part(tip+Vector3.Down*28,new(27,73,22),color,angle*1.6f,finish:map);
                }
            }
        }
        var ridges = new Scenery();
        var hills = new Scenery();
        var buildings = new SceneryRow();
        for (float x = -550; x < span+550; x += rng.RandfRange(92,114))
        {
            int index = Mathf.Clamp((int)(x*SkylineScale/MissionRoute.Width),0,mission.Route.Segments.Count-1);
            var zone = mission.Route.Segments[index].Zone;
            var region = MissionRoute.Regions[(int)zone];
            var h = rng.RandfRange(145, 320);
            var z = rng.RandfRange(-380, -220);
            var wall = new Color(region.Ground).Darkened(rng.RandfRange(.37f,.63f));
            var light = wall.Lerp(new Color(region.Accent),.48f);
            float elevation = LandscapeY(x*SkylineScale)/SkylineScale;
            float y = elevation+h-320;
            float lean = Mathf.Sin(x*.573f);
            // Station roofs project beyond the body of the tower. Carry
            // their footprints across skyline changes as well.
            if (zone is Biome.Station or Biome.City or Biome.Industrial or Biome.Ruins)
            {
                buildings.Advance(x);
                float reach = zone==Biome.Station ? 70 : zone==Biome.Ruins ? 38 : 44;
                if (!buildings.Reserve(x,reach,reach)) continue;
            }
            switch (zone)
            {
                case Biome.Asteroid:
                    var center = new Vector3(x,elevation+rng.RandfRange(-164,214),z);
                    FloatRock(distant,center,rng.RandfRange(17,80),wall,lean);
                    break;
                case Biome.Barrens: case Biome.Outpost: case Biome.Caldera: case Biome.Abyss:
                    distant.Rocks.Part(new(x,y-117,z),new(261,304,108),wall,lean*.24f,finish:FinishMap.Fault,yaw:x);
                    distant.Rocks.Part(new(x,y+6,z),new(193,45,115),wall.Lightened(.06f),lean*.22f,finish:FinishMap.Basalt,yaw:x);
                    break;
                case Biome.Hangar: case Biome.GunDeck: case Biome.Reactor:
                    // Leave space beyond the observation ports.
                    break;
                case Biome.Mountain: case Biome.IceFjord:
                    ridges.Part(new(x,y+55-(h+55)*.5f,z),new(303,h+55,152),
                        wall.Lerp(Ice,.47f),lean*.13f,finish:FinishMap.Ice,yaw:x);
                    break;
                case Biome.Hills: case Biome.Desert: case Biome.SunDunes: case Biome.Wildwood:
                    hills.Part(new(x,elevation+(h-320)*.6f-197,z),new(zone == Biome.Hills ? 594 : 356,302,140),wall,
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
                                -.31f*k,finish:FinishMap.Canopy,yaw:x+k);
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
                    float inside = CaveDepth(mission.Route,index,x,SkylineScale);
                    var roof = new Vector3(x,elevation+278-(111-(h-320)*.36f)*inside,z);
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
                    distant.Part(new(x,y,z),new(75,18,56),wall,finish:FinishMap.Frieze);
                    distant.Part(new(x,y-24,z+18),new(40,6,4),light,finish:FinishMap.Masonry);
                    for (int j=-2;j<=2;j++)
                    {
                        distant.Part(new(x+j*8,y-82,z+17),new(4,97,6),wall.Darkened(.52f),finish:FinishMap.Masonry);
                        distant.Part(new(x+j*11,y,z+28),new(7,7,3),light,.785f,finish:FinishMap.Copper);
                    }
                    break;
                default:
                    var facade = new Scenery(finish:FinishMap.Panel);
                    var sill = wall.Lightened(.08f);
                    facade.Part(new(x,y-h/2,z),new(82,h,70),wall,finish:FinishMap.Bulkhead);
                    facade.Part(new(x-20,y-44,z+36),new(24,65,2),wall,finish:FinishMap.Radiator);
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
                    if (zone == Biome.Station)
                    {
                        // The apron hinges on the upper deck. Its landing
                        // lights, edge and braces follow the same tilt.
                        float angle = lean*.19f;
                        var origin = new Vector3(x,y+1,z);
                        Vector3 Apron(float u,float v,float depth) =>
                            origin+new Vector3(u,v,depth).Rotated(Vector3.Back,angle);
                        facade.Part(origin,new(136,12,74),sill,angle);
                        facade.Part(Apron(0,-5,37),new(136,3,3),wall,angle);
                        for (int k=-4;k<=4;k++)
                            facade.Part(Apron(k*14,1,38),new(10,2,3),light,angle);
                        for (int s=-1;s<=1;s+=2)
                            facade.Branch(Apron(60*s,-4,0),new(x+37*s,y-34,z),6,wall,FinishMap.Alloy);
                    }
                    else if (zone == Biome.City)
                    {
                        facade.Part(new(x-4,y-74,z+37),new(3,145,4),light);
                        if (lean>.12f)
                        {
                            facade.Part(new(x-7,y+8,z),new(52,21,49),wall);
                            facade.Part(new(x-7,y+19,z),new(54,3,52),sill);
                            for (int j=-1;j<=1;j++)
                                facade.Part(new(x-7+j*12,y+10,z+25),new(9,5,2),light);
                        }
                    }
                    else
                    {
                        for (int j=0;j<(lean>0 ? 2 : 1);j++)
                        {
                            float top = y+37+lean*16-j*9;
                            distant.Vessels.Part(new(x+12-j*27,(top+y)/2,z),new(16,top-y+4,28),wall);
                            distant.Vessels.Part(new(x+12-j*27,top,z),new(21,5,32),sill);
                            distant.Vessels.Part(new(x+12-j*27,top-7,z),new(17,3,29),light,finish:FinishMap.Copper);
                            if (zone==Biome.Industrial && j==0 && lean>-.42f)
                                VentPlume(skyline,new(x+12,top,z),.63f+lean*.17f,true);
                        }
                    }
                    for (int j=0;j<4;j++) facade.Part(new(x-20,y-16-j*13,z+37),new(24,3,2),light);
                    facade.Attach(skyline,Casting,"ServiceFloors");
                    break;
            }
        }
        ridges.Attach(skyline,Summit,"DistantPeaks");
        hills.Attach(skyline,Canopy,"DistantHills");
        distant.Attach(skyline,Casting,"DistantScenery");
    }
}
