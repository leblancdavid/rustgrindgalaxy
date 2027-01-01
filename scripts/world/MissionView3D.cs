using Godot;
using System.Collections.Generic;
using System.Linq;

// Mission coordinates stay in pixels. The camera looks down slightly onto the XY play plane.
public partial class MissionView3D : Node3D
{
    private World _world = null!;
    private const float RideViewSize = 400;
    internal const float RideDistance = 1200;
    internal const float RideHeight = 20;
    internal static readonly Basis RideBasis = new(Vector3.Right,Mathf.DegToRad(-13));
    // At full photo yaw the wide lens sees the horizon at a grazing angle.
    private readonly Camera3D _camera = new() { Projection = Camera3D.ProjectionType.Perspective,
        Size = RideViewSize, Near = 50, Far = 150000 };
    private Node3D? _ghost;
    private RiderModel? _replay;
    private Label3D? _ghostMarker;
    internal RiderModel.RacePose RecordRider() => _rider.Record(_world.Player);
    internal RiderModel Rider => _rider;
    private readonly PlaceholderModels _models = new();
    private RobotPaint? _robotColors;
    private readonly Dictionary<Node2D, Node3D> _moving = new();
    private readonly List<PickupModel> _absorbing = new();
    private readonly Dictionary<EnemyBase, MeshInstance3D> _status = new();
    private readonly Dictionary<EnemyBase, MeshInstance3D> _warnings = new();
    private readonly Dictionary<EnemyBase, int> _armorHealth = new();
    private readonly Dictionary<EnemyBase, (Decal Contact, FacingTurn Turn)> _enemyPoses = new();
    private RiderModel _rider = null!;
    private readonly CombatFeedback _feedback = new() { Name = "CombatFeedback" };
    private CombatLighting _combatLights;
    private EscapeFront? _escape;
    private RouteSignal _gate = null!;
    private Vector3 _focus, _speedLead;
    private GameSettings _preferences;
    private float _takeoffY, _phasePulse;
    private Vector3? _phaseStart;
    private float _time;
    private float _kick, _kickAge;
    internal void Kick(float weight)
    {
        if (_preferences.ReducedMotion || _kickAge<.12f && weight<=_kick) return;
        _kick = weight;
        _kickAge = 0;
    }
    private readonly List<(MeshInstance3D Ring, float Radius, float Age)> _pulses = new();
    private readonly List<(Node3D Burst, float Age, float Radius, MineralType Mineral, Color Tint)> _flares = new();

    private void Flare(Vector2 position, MineralType mineral, SubmoduleRole role, bool sustained)
    {
        Color color = mineral switch
        {
            MineralType.Cinder => new("ff561e"), MineralType.Verdant => new("adff30"),
            MineralType.Azure => new("4fcaff"), MineralType.Solar => new("ffca21"),
            MineralType.Lumen => new("fffce8"), _ => new("b75cff")
        };
        var burst = new Node3D { Position = Point(position, 13) };
        AddChild(burst);
        var rim = Ring(color);
        burst.AddChild(rim);
        var core = Ring(color.Lerp(Colors.White, .7f));
        core.Scale = Vector3.One * .78f;
        burst.AddChild(core);
        // Keep the mineral color but omit the radial ornaments on reduced settings.
        _flares.Add((burst, 0, sustained ? 65 : 134, mineral, color));
        if (_preferences.ReducedMotion || _preferences.ReducedFlash) return;
        int count = sustained ? 8 : 15;
        var shard = new CylinderMesh { TopRadius = .001f, BottomRadius = .048f, Height = .45f, RadialSegments = 5 };
        var mote = new SphereMesh { Radius = .045f, Height = .09f, RadialSegments = 8, Rings = 4 };
        var spark = new BoxMesh { Size = new Vector3(.029f, .26f, .02f) };
        var glow = new StandardMaterial3D
        {
            AlbedoColor = color, Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            BlendMode = BaseMaterial3D.BlendModeEnum.Add, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
        };
        for (int i = 0; i < count; i++)
        {
            float angle = i * Mathf.Tau / count;
            var axis = new Node3D { Rotation = new Vector3(0, 0, angle) };
            burst.AddChild(axis);
            float length = .75f + .29f * Mathf.Sin(i * 4.6f);
            void Piece(Mesh mesh, float x, float y, float tilt, float width, float height, Material mat)
            {
                axis.AddChild(new MeshInstance3D
                {
                    Mesh = mesh, MaterialOverride = mat, Position = new Vector3(x, y, .01f),
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                    Rotation = new Vector3(0, 0, tilt), Scale = new Vector3(width, height, 1)
                });
            }
            var light = core.MaterialOverride;
            var tint = rim.MaterialOverride;
            float slant = role == SubmoduleRole.Defense ? 1.4f : .18f;
            switch (mineral)
            {
                case MineralType.Cinder:
                    Piece(shard, 0, 1, slant, 2, length * 1.5f, tint);
                    Piece(shard, .01f, .95f, slant, .9f, length, glow);
                    Piece(mote, -.1f, 1 + .5f * length, 0, .45f, .65f, light);
                    break;
                case MineralType.Azure:
                    Piece(shard, 0, 1, slant, 1.6f, length * 2, tint);
                    Piece(shard, -.035f, 1, slant, .55f, length * 1.8f, light);
                    break;
                case MineralType.Solar:
                    for (int j = 0; j < 3; j++)
                        Piece(spark, 0, .72f + j * .2f, j == 1 ? -.6f : .6f, 1, 1, j == 1 ? light : tint);
                    break;
                case MineralType.Lumen:
                    Piece(shard, 0, 1, 1.12f, 1.3f, 1.15f, light);
                    Piece(shard, .07f, .94f, 1.3f, 1.6f, .85f, glow);
                    break;
                default:
                    for (int j = 0; j < 3; j++)
                    {
                        float size = length * (1.3f - .35f * j);
                        Piece(mote, j * .1f, .7f + .45f * length - .04f * j, 0, size, size, j == 0 ? tint : glow);
                    }
                    break;
            }
        }
    }

    private static MeshInstance3D Ring(Color color) => new()
    {
        Mesh = new TorusMesh { InnerRadius = 0.94f, OuterRadius = 1, RingSegments = 6, Rings = 48 },
        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        RotationDegrees = new Vector3(90, 0, 0),
        MaterialOverride = new StandardMaterial3D { AlbedoColor = color, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded }
    };

    private void Pulse(Vector2 position, float radius, Color color)
    {
        var ring = Ring(color);
        AddChild(ring);
        ring.Position = Point(position, 10);
        ring.Scale = Vector3.One * 10;
        _pulses.Add((ring, radius, 0));
    }

    internal static Vector3 Point(Vector2 p, float z = 0) => new(p.X, -p.Y, z);

    // Move scaled scenery along the view axis once, at construction.
    internal static Vector3 DepthOffset(float scale) => RideBasis.Z*(RideDistance*(1-scale));

    // Keep Size as the visible height in mission units for framing, culling
    // and light budgets. Zoom with the lens so world depth stays consistent.
    internal static void FrameHeight(Camera3D camera,float height)
    {
        camera.Size = height;
        camera.Fov = Mathf.RadToDeg(2*Mathf.Atan(height/(2*RideDistance)));
    }

    // Intersect the ray through a model point with a shared effects plane.
    // The close-up lenses used for art inspections are still orthographic.
    internal static Vector3 AtDepth(Camera3D camera,Vector3 point,float z)
    {
        var ray = camera.Projection == Camera3D.ProjectionType.Orthogonal
            ? camera.GlobalBasis.Z : camera.GlobalPosition-point;
        return point + ray*((z-point.Z)/ray.Z);
    }

    public void Initialize(World world, MissionRunData mission)
    {
        _world = world;
        _robotColors = mission.RobotColors;
        _combatLights = new CombatLighting(this);
        AddChild(_camera);
        _preferences = GetNode<GameState>("/root/GameState").Settings;
        world.HudLayer.AddChild(_feedback);
        world.HudLayer.MoveChild(_feedback, 0);
        world.Player.CombatPulse += Pulse;
        world.Player.UltimateFlare += Flare;
        ProcessPriority = 100;
        _camera.Current = true;
        _camera.Basis = RideBasis;
        _camera.Position = Point(world.Player.Position) + RideBasis.Z*RideDistance;
        world.Sounds.Listen(this, _models.SoundSites, mission.RunSeed);
        var tiles = world.ActiveLevel.TileGenerator.ActiveTiles;
        _models.BuildSky(this,mission,tiles);
        if (mission.Goal == MissionGoal.Escape) _escape = new EscapeFront(this,mission.RunSeed);
        if (!mission.Practice && mission.Race == null)
        {
            _transfer = new MissionTransfer(this,tiles[0],world.Player.GlobalPosition.X,
                mission.FirstVisit ? EquipmentArt.Mineral(mission.PrimaryMineral) : null);
            if (mission.FirstVisit && !_preferences.ReducedMotion) FrameHeight(_camera,RideViewSize+98);
        }
        if (mission.Power > 0 && !mission.Practice) BuildSectorRig(mission);
        _rider = new RiderModel(this,world.Player,_models);
        if (mission.Goal == MissionGoal.Courier) _rider.LoadCase(mission.CourierTip);
        _feedback.Initialize(_camera,world.Player,_rider);
        _feedback.ArmorStruck += MarkImpact;
        world.Events.RingPassed += RingPassed;
        world.Player.WallKicked += WallKick;
        if (mission.Race is { Turn:2 } or { Previous.Count:>0 })
        {
            _ghost = new Node3D { Name = "Ghost", Visible = false };
            AddChild(_ghost);
            _replay = RiderModel.Hologram(_ghost,_models,world.Player.Loadout);
            _ghostMarker = new Label3D { Name = "Marker", Text = "P1", PixelSize = .31f, Position = new(0,35,0),
                OutlineSize = 9, OutlineModulate = new Color("07172c"), Modulate = new Color("86faff"),
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled };
            _ghost.AddChild(_ghostMarker);
        }
        _gate = _models.Gate(mission.Race!=null,orbital:_transfer!=null);
        AddChild(_gate);
        _gate.Position = Point(world.ExtractionZone.Position);
        _models.ReserveSignal(_gate.Position.X,45);
        if (mission.Prologue) _models.BuildMineYard(this,tiles);
        if (world.ActiveLevel is { Fork: { } fork, UpperCache: { } upper, LowerCache: { } lower })
            _models.ForkSign(this,fork,upper,lower);
        _focus = Point(world.Player.Position);

        var actorXs = new List<float>();
        foreach (var child in world.ActiveLevel.GetNode("SpawnedActors").GetChildren())
            if (child is Node2D actor) actorXs.Add(actor.GlobalPosition.X);
        for (int i = 0; i < tiles.Count; i++)
        {
            _models.BuildDeck(this, tiles[i], tiles[Mathf.Max(0,i-1)].Zone, i < tiles.Count-1 ? actorXs : null,mission);
        }
        _models.BuildRockEdges(this,tiles);
        RegisterTree(world.ActiveLevel);
        GetTree().NodeAdded += Register;
        GetTree().NodeRemoved += Unregister;
        _Process(0);
    }

    public override void _ExitTree()
    {
        _feedback.ArmorStruck -= MarkImpact;
        _world.Events.RingPassed -= RingPassed;
        _world.Player.WallKicked -= WallKick;
        _world.Player.CombatPulse -= Pulse;
        _world.Player.UltimateFlare -= Flare;
        GetTree().NodeAdded -= Register;
        GetTree().NodeRemoved -= Unregister;
    }

    private float _wearTime;
    private void MarkImpact(Node2D actor,Vector2 incoming,MineralType? element,float strength)
    {
        var frame = actor == _world.Player ? _rider.Frame : _moving.GetValueOrDefault(actor);
        if (frame == null) return;
        var center = frame.GlobalPosition;
        if (actor is RaiderEnemy) center = frame.ToGlobal(new(0,16,0));
        float size = actor switch
        {
            BiomeMob mob => mob.Species.Size,
            CombatDroneEnemy { IsGuardian:true } => actor.Scale.Y*1.45f,
            _ => 1
        };
        float radius = element is null or MineralType.Cinder ? 10 : 12;
        _models.StampArmor(frame,center,incoming,radius*size*Mathf.Sqrt(strength),element,_wearTime);
    }

    private void RegisterTree(Node node)
    {
        Register(node);
        foreach (var child in node.GetChildren()) RegisterTree(child);
    }

    private void Register(Node node)
    {
        if (node is not Node2D source || source.IsQueuedForDeletion() || !_world.IsAncestorOf(source)) return;
        if (source is Shadow)
        {
            source.ProcessMode = ProcessModeEnum.Disabled;
            return;
        }
        if (source is EnemyBase patrol) patrol.RobotColors ??= _robotColors;
        var model = _models.For(source);
        if (model == null) return;
        AddChild(model);
        if (source == _world.ActiveLevel.Boss && model is OrdnanceRig boss)
        {
            _riderEdge = new() { Shader = GD.Load<Shader>("res://scripts/world/RiderEdge.gdshader") };
            _riderEdge.SetShaderParameter("distance_to_plane",RideDistance);
            _bossArmor = [.. boss.FindChildren("*","MeshInstance3D",true,false)
                .OfType<MeshInstance3D>().Where(part => part != boss.Lenses[0] && part != boss.Lenses[1])];
        }
        if (source is EnemyBase attacker)
        {
            attacker.AreaReleased += OnAreaReleased;
            float size = source is BiomeMob mob ? mob.Species.Size : 1;
            if (attacker is CombatDroneEnemy { IsGuardian: true }) size = attacker.Scale.Y;
            var contact = _models.Contact(model,52*size,"EnemyContact");
            contact.Position = Point(source.GlobalPosition)+PlaceholderModels.ContactOffset;
            _enemyPoses[attacker] = (contact,new FacingTurn());
        }
        if (model is BreakupModel burst && source is ExplosionEffect fx)
        {
            // NodeAdded runs before the effect's _Ready. Only the 3D blast needs artwork.
            fx.Hide();
            var hull = fx.SourceHull is {} enemy ? _moving.GetValueOrDefault(enemy) : null;
            burst.Assemble(_models,hull,_preferences,fx.SourceHull);
            if (fx.SourceHull is CombatDroneEnemy { IsWarden:true } guardian)
            {
                _defeatCenter = Point(guardian.GlobalPosition);
                _defeatTime = 0;
            }
        }
        if (source is BiomeMob { FiresBurst:true } shooter)
        {
            var eye = model.GetChild<MobShell>(0).Optic;
            _warnings.Add(shooter,_models.BurstLens(eye.GetParent<Node3D>(),1,eye.Position));
        }
        else if (source is BombBot or BiomeMob)
        {
            var warning = _models.AttackWarning(model);
            _warnings.Add((EnemyBase)source, warning);
            if (source is BiomeMob { Species.Attack: MobAttack.Snipe or MobAttack.Dive or MobAttack.Ram or MobAttack.RushShot })
                _models.AttackWarning(warning,path:true);
        }
        model.Position = Point(source.GlobalPosition, model.Position.Z);
        model.Rotation = new Vector3(0, 0, -source.GlobalRotation);
        if (source is RailFragment piece) piece.GravityScale = _world.Player.GravityScale;
        if (source is EnemyBase or LootPickup or LootProp or MineralPickup or BulletProjectile or ShockHazard or RailFragment
            or RespawnBeacon or ExplosionEffect or HitSpark or MuzzleFlash or GrindRail { IsWorn: true }
            or GrindBoost { Rail.IsWorn:true })
            _moving.Add(source, model);
    }

    private void OnAreaReleased(EnemyBase source, Vector2 center, float radius)
    {
        _feedback.ReleaseArea(source, center, radius);
        _world.Sounds.AreaAttack(source, center.X - _world.Player.GlobalPosition.X);
    }

    private void Unregister(Node node)
    {
        bool tumble = node is BiomeMob { Grinding:true, CurrentHealth:<=0 } && !_preferences.ReducedMotion;
        if (node is EnemyBase enemy)
        {
            enemy.AreaReleased -= OnAreaReleased;
            if (tumble)
            {
                if (_warnings.TryGetValue(enemy,out var warning)) warning.Hide();
                if (_status.TryGetValue(enemy,out var ring)) ring.Hide();
                if (_enemyPoses.TryGetValue(enemy,out var pose)) pose.Contact.Hide();
            }
            _status.Remove(enemy);
            _warnings.Remove(enemy);
            _armorHealth.Remove(enemy);
            _enemyPoses.Remove(enemy);
        }
        if (node is not Node2D source || !_moving.Remove(source,out var model) || !IsInstanceValid(model)) return;
        if (source is CombatDroneEnemy { IsGuardian:true }) _bossArmor = null;
        if (tumble && model.IsInsideTree())
        {
            var hull = model.GetChild<MobShell>(0);
            _ejected.Add((model,hull,model.Transform,hull.GlobalTransform,_wearTime,((BiomeMob)source).Facing));
            return;
        }
        // The unchosen cache, expired loot and event cleanup also remove areas.
        // Keep only a confirmed pickup's mesh for the last part of the pull.
        if (!_preferences.ReducedMotion && model is PickupModel pickup &&
            source is MineralPickup { IsCollected:true } or LootPickup { IsCollected:true })
        {
            pickup.Capture(_rider.Pack);
            _absorbing.Add(pickup);
            return;
        }
        if (source is ShockHazard { Broken:true }) _feedback.BreakSalvage(model.Position,source);
        model.QueueFree();
    }

    // The mission already holds this cargo. Its model has no area or pickup callback.
    internal void RevealGear(GearItem item, Vector2 at)
    {
        var module = item.Build();
        _feedback.ShowDrop(module);
        if (item.Gear == null && item.Rarity<ModuleRarity.Legendary) return;
        RevealModel(item.Gear!=null ? _models.GearDrop(item) : _models.ModuleCase(module,null),at);
    }
    private void RevealModel(PickupModel piece,Vector2 at)
    {
        AddChild(piece);
        piece.Reveal(Point(at,18),_rider.Pack);
        _absorbing.Add(piece);
    }

    internal void RevealPart(SubmoduleItem part)
    {
        _feedback.ShowDrop(part);
        if (part.Quality>=ModuleRarity.Legendary) RevealModel(_models.ModuleCase(null,part),_world.Player.Position);
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        var player = _world.Player;
        bool playing = player.CanProcess();
        var tiles = _world.ActiveLevel.TileGenerator.ActiveTiles;
        int segment = _world.SegmentIndex;
        var tile = tiles[segment];
        var gate = tile is PassageTile { Kind:Passage.Portal or Passage.GateFalls } portal ? portal : null;
        bool inTransit = _beamingUp || gate is { PhaseFlight:<1 } && !_preferences.ReducedMotion && !player.IsDead;
        if (_transfer != null)
        {
            if (!_transfer.Leaving && _world.IsMissionComplete())
            {
                _transfer.Extract(tile,player.GlobalPosition.X);
                _feedback.Extract();
                foreach (var warning in _warnings.Values) warning.Hide();
            }
            inTransit |= _transfer.Advance(playing,(float)delta,_preferences);
        }
        bool extracting = _transfer is { Leaving:true };
        // Let short-lived visuals finish even when the gate stops the simulation.
        bool animateEffects = playing || extracting;
        if (playing) _wearTime += (float)delta;
        DropRivals();
        _models.CoolArmor(_wearTime,_preferences.ReducedFlash,player.IsDead ? _rider.Frame : null);
        _rider.Update(player,_time,_feedback,inTransit);
        if (_transfer is { Lift:>0 }) _rider.LiftOff(_transfer.Lift);
        _models.SetSalvageLight(_wearTime,_preferences);
        var visibleCenter = new Vector2(_rider.Position.X,-_rider.Position.Y);
        _combatLights.Rider = Point(visibleCenter);
        UpdateSectorRig(playing);
        UpdateEventModels();
        for (int i = _flares.Count - 1; i >= 0 && animateEffects; i--)
        {
            var (burst, age, radius, mineral, tint) = _flares[i];
            age += (float)delta;
            float t = age / .42f;
            if (t >= 1) { burst.QueueFree(); _flares.RemoveAt(i); continue; }
            float size = mineral == MineralType.Umbra ? 1 - t * t : 1 - (1 - t) * (1 - t);
            burst.Scale = Vector3.One * (_preferences.ReducedMotion ? radius : Mathf.Lerp(32, radius, size));
            if (!_preferences.ReducedMotion)
                burst.RotateZ((float)delta * (mineral == MineralType.Umbra ? -5 : mineral == MineralType.Lumen ? 5 : 1));
            foreach (Node3D part in burst.GetChildren())
            {
                if (part is MeshInstance3D ring) ring.Transparency = Mathf.Lerp(_preferences.ReducedFlash ? .62f : 0,1,t*t);
                else
                {
                    part.Visible = !_preferences.ReducedMotion && !_preferences.ReducedFlash;
                    part.Scale = new Vector3(1 - t * t, 1, 1);
                }
            }
            _combatLights.Offer(burst.Position,tint,radius+70,radius*.066f*(1-Mathf.SmoothStep(.08f,1,t)));
            _flares[i] = (burst, age, radius, mineral, tint);
        }
        for (int i = _pulses.Count - 1; i >= 0 && animateEffects; i--)
        {
            var (ring, radius, age) = _pulses[i];
            age += (float)delta;
            if (age >= 0.2f)
            {
                _pulses.RemoveAt(i);
                ring.QueueFree();
                continue;
            }
            ring.Scale = Vector3.One * (_preferences.ReducedMotion ? radius : Mathf.Lerp(10, radius, age / .2f));
            ring.Transparency = Mathf.Lerp(_preferences.ReducedFlash ? .48f : 0,1,Mathf.SmoothStep(.1f,.2f,age));
            _pulses[i] = (ring, radius, age);
        }
        float pulse = gate?.Travel ?? 0;
        bool transferred = pulse > _phasePulse;
        _phasePulse = pulse;
        if (transferred)
        {
            _takeoffY = tile.Position.Y+tile.RightGroundY;
            _phaseStart = _focus;
        }
        // Leave the floor in frame on jumps. The lower 76 pixels belong to the HUD.
        if (delta == 0 || player.IsOnFloor() || player.IsGrinding) _takeoffY = player.Position.Y;
        float rise = Mathf.Clamp(_takeoffY - player.Position.Y, 0, 120);
        // A pad changes velocity in one tick. Ease the extra look-ahead
        // separately so that the camera doesn't race ahead of the board.
        float lead = Mathf.Clamp(player.Velocity.X * .32f, -160, 94);
        float downhill = player.IsOnFloor() || player.IsGrinding
            ? Mathf.Clamp(player.GetRealVelocity().Y * .18f, 0, 32) : 0;
        var follow = Point(player.Position) + new Vector3(55, RideHeight - .58f * rise, 0);
        var aim = new Vector3(lead,-downhill,0);
        bool cut = transferred || delta == 0 || _focus.DistanceTo(follow+_speedLead) > 320;
        _speedLead = _preferences.ReducedMotion ? Vector3.Zero : cut ? aim
            : _speedLead.Lerp(aim,1-Mathf.Exp(-4*(float)delta));
        var target = follow + _speedLead;
        // Look down a long drop as the rider clears its lip. Keep the landing
        // above the trick bar even at the highest fall speed.
        bool plunge = tile is PassageTile { BigDrop:true } drop && !player.IsOnFloor() && player.Velocity.Y > 0
            && player.Position.X-drop.Position.X >= drop.Basin.StartX && player.Position.X-drop.Position.X < drop.Basin.EndX
            && player.Position.Y > drop.Position.Y+drop.Lip.EndY;
        if (plunge && !_preferences.ReducedMotion) target.Y = follow.Y - Mathf.Min(132,player.Velocity.Y*.14f);
        var boss = _world.ActiveLevel.Boss;
        bool arena = IsInstanceValid(boss) && boss.ShowArena;
        if (arena && !_preferences.ReducedMotion)
            target.X = player.Position.X + Mathf.Clamp((boss.Position.X-player.Position.X)*.4f,-115,115);
        float zoom = arena && !_preferences.ReducedMotion ? 48 : 0;
        if (_world.Events.Locked)
        {
            // Keep the roof below the event panel and the deck above the trick bar.
            target = Point(_world.Events.DomeCenter) + Vector3.Up*(RideEvents.Height*.5f-35);
            zoom = RideEvents.Height+225-RideViewSize;
        }
        if (plunge && !_preferences.ReducedMotion) zoom = 90*Mathf.SmoothStep(0,480,player.Velocity.Y);
        FrameMission((float)delta,arena ? boss : null,playing,ref target,ref zoom);
        FrameHeight(_camera,Mathf.Lerp(_camera.Size,RideViewSize + zoom,1-Mathf.Exp(-7*(float)delta)));
        // Pan from the last frame downstairs to the moving target upstairs.
        // Bypass the ordinary long-distance cut throughout the climb.
        if (gate == null || _preferences.ReducedMotion || player.IsDead || delta == 0) _phaseStart = null;
        if (_phaseStart is { } start)
        {
            float progress = gate.PhaseProgress;
            _focus = start.Lerp(target,progress);
            if (progress >= 1) _phaseStart = null;
        }
        else _focus = transferred || _focus.DistanceTo(target) > 320 || delta == 0 ? target
            : _focus.Lerp(target, 1 - Mathf.Exp(-10 * (float)delta));
        if (plunge) _focus.Y = Mathf.Min(_focus.Y, -player.Position.Y+88);
        var cameraCenter = _focus;
        _kickAge += (float)delta;
        if (!_preferences.ReducedMotion && _kickAge<.18f)
            cameraCenter += Vector3.Down*(_kick*Mathf.Sin(43*_kickAge)*Mathf.Exp(-15*_kickAge));
        _camera.Position = cameraCenter + _camera.Basis.Z * RideDistance;
        _escape?.Update(_world,tiles,cameraCenter,_camera.Size,_preferences,_combatLights);
        // Use this frame's sightline when bringing the pickup in front of the pack.
        for (int i = _absorbing.Count-1; animateEffects && i >= 0; i--)
        {
            var pickup = _absorbing[i];
            if (!player.IsDead && pickup.Absorb(_rider.Pack,(float)delta,_models.Transport,_feedback,_preferences)) continue;
            pickup.QueueFree();
            _absorbing.RemoveAt(i);
        }
        if (_ghost != null)
        {
            var pose = _world.GhostPose;
            _ghost.Visible = pose.HasValue;
            if (pose is {} sample)
            {
                _ghost.Position = new(sample.Center.X,-sample.Center.Y,-9);
                _ghostMarker!.Text = _world.SoloTrial ? "PB" :
                    sample.Center.DistanceSquaredTo(visibleCenter)<16*16 ? "P1 + P2" : "P1";
                _replay!.Playback(sample,visibleCenter);
            }
        }
        _models.UpdatePassages(_wearTime,player);
        var previous = tiles[Mathf.Max(0,segment-1)].Zone;
        float blend = tile.Transition ? Mathf.SmoothStep(0, MissionRoute.Width, player.Position.X - tile.Position.X) : 1;
        _feedback.RideBiomes = (previous,tile.Zone,blend);
        _feedback.RideWeather = _models.UpdateLandscape(cameraCenter, _rider, player.Velocity.X, _time, _wearTime, previous, tile, blend);

        _gate.ShowGate(_world.CanExtract(),_world.IsMissionComplete(),(float)delta,_preferences);
        Vector2? threat = null;
        float bestDistance = 300*300;
        bool lookAhead = !_preferences.ReducedMotion && !player.IsDead && !player.IsRecovering &&
            !player.IsFlipping && !player.IsGrabbing;
        float forward = _rider.Facing;
        float nearestWake = 440;
        Vector4 mobWake = default;
        // Leave room for offscreen shadows. A gallery camera can inspect any
        // actor, including the dormant patrols far down the track.
        float poseRange = _camera.Current ? _camera.Size*GetViewport().GetVisibleRect().Size.Aspect()*.5f+240
            : float.PositiveInfinity;
        foreach (var (source, model) in _moving)
        {
            if (extracting && source is BulletProjectile or MuzzleFlash or HitSpark)
            {
                model.Hide();
                continue;
            }
            var last = model.Position;
            model.Position = Point(source.GlobalPosition, last.Z);
            switch (source)
            {
                case RailFragment fragment:
                    model.Rotation = new(0,0,-source.GlobalRotation);
                    ((RailModel)model).FadeDebris(fragment.GetParent<GrindRail>().RepairProgress);
                    break;
                case GrindBoost pad:
                    model.Rotation = new(0,0,-pad.GlobalRotation);
                    ((RailModel)model).FadeDebris(pad.Rail.IsCollapsed ? pad.Rail.RepairProgress : 0);
                    if (!_preferences.ReducedMotion) model.Position += Vector3.Down*player.RailShake(_time,pad.Rail);
                    break;
                case GrindRail rail:
                    ((RailModel)model).Reform(rail,_preferences);
                    if (!_preferences.ReducedMotion) model.Position += Vector3.Down*player.RailShake(_time,rail);
                    model.Rotation = new(0,0,-rail.GlobalRotation);
                    break;
                case BulletProjectile shot:
                    // A collision can resolve before this frame's draw. The
                    // impact has taken over, so don't draw one last step past it.
                    if (shot.IsQueuedForDeletion())
                    {
                        model.Hide();
                        break;
                    }
                    var round = (ProjectileModel)model;
                    if (round.Fresh && IsInstanceValid(shot.Shooter) && _moving.TryGetValue(shot.Shooter,out var shooter))
                    {
                        _feedback.Fire(shot,shooter);
                        float dx = shot.Shooter.GlobalPosition.X - player.GlobalPosition.X;
                        if (player.CanProcess() && Mathf.Abs(dx) < 495)
                            _world.Sounds.Play(GameAudio.Cue.Shot, 0, shot.ArcGravity != 0 ? .61f : 1, dx);
                    }
                    _feedback.MeetShield(round,shot);
                    round.Follow(_models,shot,(float)delta,_preferences,_feedback.Plane(round.Position));
                    if (round.Visible) _feedback.Trace(round,shot,_combatLights);
                    break;
                case MineralPickup or LootPickup:
                    if (source is MineralPickup { Concealed:true } hidden)
                    {
                        var distance = player.GlobalPosition-hidden.GlobalPosition;
                        if (Mathf.Abs(distance.X)>465 || distance.Y>69) { model.Hide(); break; }
                        hidden.Concealed = false;
                        model.Name = "OverlookReward";
                        model.Show();
                    }
                    bool pulling = source is MineralPickup { IsMagnetizing:true } or LootPickup { IsMagnetizing:true };
                    if (!playing) model.Position = last;
                    else ((PickupModel)model).Follow(last,_wearTime,(float)delta,_preferences.ReducedMotion,
                        pulling && !player.IsDead,_feedback);
                    _models.LightSalvage(source,model.Position,_focus);
                    break;
                case LootProp loot:
                    var salvage = (SalvageModel)model;
                    if (loot.IsShattered)
                        salvage.Shatter(_models,loot,_feedback,_preferences.ReducedMotion);
                    else _models.LightSalvage(source,salvage.Intact.GlobalPosition,_focus);
                    break;
                case RespawnBeacon beacon:
                    var post = (RouteSignal)model;
                    post.Rotation = new(0,0,-beacon.GlobalRotation);
                    // Rotate in place. Repeated global transform conversions
                    // can slowly walk the beam off its socket on a slope.
                    post.Beam.Basis = post.Basis.Transposed()*RideBasis;
                    post.ShowBeacon(beacon.Activated,(float)delta,_preferences);
                    break;
                case ShockHazard hazard:
                    ((RouteSignal)model).ShowState(hazard.Suppressed <= 0,(float)delta,_preferences.ReducedMotion);
                    break;
                case EnemyBase enemy:
                    var (contact,turn) = _enemyPoses[enemy];
                    if (enemy.ProcessMode==ProcessModeEnum.Disabled && Mathf.Abs(model.Position.X-_focus.X)>poseRange)
                        break;
                    if (enemy.CurrentHealth > 0 && !_preferences.ReducedMotion)
                    {
                        var offset = enemy.GlobalPosition-player.RiderCenter;
                        float distance = offset.LengthSquared();
                        // Prefer an incoming attack over an idle enemy in the same group.
                        float score = enemy.Telegraphing ? distance*.45f : distance;
                        if (lookAhead && forward*offset.X > 12 && distance < 300*300 && score < bestDistance)
                        {
                            bestDistance = score;
                            threat = enemy.GlobalPosition;
                        }
                        float dx = Mathf.Abs(model.Position.X-_focus.X);
                        if (dx < nearestWake && Mathf.Abs(enemy.Velocity.X) > 45)
                        {
                            nearestWake = dx;
                            float size = enemy is BiomeMob unit ? unit.Species.Size : 1;
                            mobWake = new(model.Position.X,model.Position.Y,
                                Mathf.Clamp(enemy.Velocity.X/180,-1,1)*size,65*size);
                        }
                    }
                    if (enemy.CurrentHealth > 0 && _armorHealth.GetValueOrDefault(enemy,enemy.MaxHealth)!=enemy.CurrentHealth)
                    {
                        _armorHealth[enemy] = enemy.CurrentHealth;
                        _models.ApplyWear(model,1-(float)enemy.CurrentHealth/enemy.MaxHealth);
                    }
                    var status = enemy.Marked > 0 ? Colors.LightYellow : enemy.Tagged > 0 ? Colors.Orange
                        : enemy.Curse > 0 || enemy.Dread > 0 ? Colors.Violet : enemy.AcidTicks > 0 ? Colors.YellowGreen
                        : enemy.SlowRemaining > 0 ? Colors.SkyBlue
                        : enemy.WeaknessRemaining > 0 ? Colors.Violet
                        : enemy.DistractionRemaining > 0 ? Colors.Gold : Colors.Transparent;
                    _status.TryGetValue(enemy, out var mark);
                    if (status.A > 0 && mark == null)
                    {
                        mark = Ring(status);
                        _status.Add(enemy, mark);
                        mark.TopLevel = true;
                        mark.Scale = Vector3.One * 7;
                        model.AddChild(mark);
                    }
                    if (mark != null)
                    {
                        mark.Visible = status.A > 0;
                        if (mark.Visible)
                        {
                            mark.Position = model.Position+new Vector3(0,36,8);
                            ((StandardMaterial3D)mark.MaterialOverride).AlbedoColor = status;
                        }
                    }
                    TurnEnemy(enemy,turn,player.GlobalPosition.X,(float)delta);
                    if (enemy is BombBot bomb)
                    {
                        float fuse = ((OrdnanceRig)model).Roll(bomb,(float)delta,_preferences);
                        var warning = _warnings[bomb];
                        warning.Visible = !extracting && bomb.FuseRemaining >= 0;
                        if (warning.Visible) ShowWarning(warning,bomb.GlobalPosition,bomb.ExplosionRadius,fuse);
                    }
                    if (enemy is CombatDroneEnemy drone)
                    {
                        ((OrdnanceRig)model).Aim(drone,player.RiderCenter,(float)delta,_preferences,turn.Side);
                        if (model is WardenRig rig)
                            rig.Animate(drone,_time,(float)delta,_preferences.ReducedMotion);
                    }
                    var push = _feedback.Reaction(enemy);
                    float fall = _preferences.ReducedMotion ? 0 : FallPose(enemy);
                    bool footfall = false;
                    if (model is PatrolRig patrol)
                    {
                        patrol.Pose(enemy,player.RiderCenter,_time,(float)delta,_preferences.ReducedMotion,push,fall,turn);
                        footfall = patrol.Footfall;
                    }
                    if (enemy is BiomeMob mob)
                    {
                        var shell = model.GetChild<MobShell>(0);
                        shell.Animate(mob,player.RiderCenter,_time,(float)delta,_preferences.ReducedMotion,
                            _preferences.ReducedFlash,push,fall);
                        footfall = shell.Footfall;
                        if (!extracting) UpdateMobWarning(mob);
                    }
                    _world.Sounds.Consider(enemy, enemy.GlobalPosition - player.RiderCenter, footfall);
                    PoseEnemy(enemy,model,contact,turn,push,fall);
                    if (!extracting) _feedback.TrackAttack(enemy,model,_combatLights);
                    break;
                case ExplosionEffect:
                    ((BreakupModel)model).Advance((float)delta,_combatLights,_feedback);
                    break;
                case MuzzleFlash or HitSpark:
                    float progress = source is HitSpark spark ? spark.Progress : ((MuzzleFlash)source).Progress;
                    _combatLights.Offer(model.Position,new Color("ff994d"),74,5.2f*(1-progress));
                    _feedback.Spark(_feedback.Plane(model.Position),Vector2.FromAngle(source.GlobalRotation),progress);
                    break;
            }
        }
        _rider.LookAhead(threat,(float)delta);
        TraceRider(arena && _camera.Current && !inTransit && !player.IsDead && _world.HudLayer.Visible &&
            visibleCenter.DistanceSquaredTo(boss.GlobalPosition)<140*140);
        _models.StirPlants(player,mobWake,playing ? (float)delta : 0);
        // Use this frame's rider and board transforms for the shield, wake and cast lights.
        if (!_world.IsMissionComplete())
            _world.Sounds.Landscape(player, _feedback.RideWeather, previous, tile, blend, (float)delta);
        _feedback.UpdateEffects(_combatLights,tile as PassageTile);
        _combatLights.Present(_preferences.ReducedFlash);
        _models.ReflectLights(_combatLights);
    }
}
