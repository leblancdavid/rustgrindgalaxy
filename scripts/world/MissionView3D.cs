using Godot;
using System.Collections.Generic;

// Mission coordinates stay in pixels. The camera looks down slightly onto the XY play plane.
public partial class MissionView3D : Node3D
{
    private World _world = null!;
    private const float RideViewSize = 400;
    private readonly Camera3D _camera = new() { Projection = Camera3D.ProjectionType.Orthogonal, Size = RideViewSize, Near = 1, Far = 2400 };
    private readonly Node3D _skyline = new();
    private Node3D? _ghost;
    private RiderModel? _replay;
    private Label3D? _ghostMarker;
    internal RiderModel.RacePose RecordRider() => _rider.Record(_world.Player);
    private readonly Node3D _fields = new();
    private readonly PlaceholderModels _models = new();
    private readonly Dictionary<Node2D, Node3D> _moving = new();
    private readonly Dictionary<EnemyBase, MeshInstance3D> _status = new();
    private readonly Dictionary<EnemyBase, MeshInstance3D> _warnings = new();
    private readonly Dictionary<EnemyBase, int> _armorHealth = new();
    private RiderModel _rider = null!;
    private readonly CombatFeedback _feedback = new() { Name = "CombatFeedback", ProcessPriority = 110 };
    private CombatLighting _combatLights;
    private RouteSignal _gate = null!;
    private Node3D _balance = null!, _needle = null!;
    private Vector3 _focus;
    private GameSettings _preferences;
    private float _takeoffY;
    private float _time;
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
        _flares.Add((burst, 0, sustained ? 65 : 134, mineral, color));
    }

    private static MeshInstance3D Ring(Color color) => new()
    {
        Mesh = new TorusMesh { InnerRadius = 0.94f, OuterRadius = 1, RingSegments = 6, Rings = 48 },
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

    private static Vector3 Point(Vector2 p, float z = 0) => new(p.X, -p.Y, z);

    public void Initialize(World world, MissionRunData mission)
    {
        _world = world;
        _combatLights = new CombatLighting(this);
        AddChild(_camera);
        _preferences = GetNode<GameState>("/root/GameState").Settings;
        world.HudLayer.AddChild(_feedback);
        world.HudLayer.MoveChild(_feedback, 0);
        _feedback.Initialize(_camera, world.Player);
        world.Player.CombatPulse += Pulse;
        world.Player.UltimateFlare += Flare;
        ProcessPriority = 100;
        _camera.Current = true;
        _camera.RotationDegrees = new Vector3(-13, 0, 0);
        AddChild(_skyline);
        _models.BuildSky(this, _skyline, mission);
        if (mission.Power > 0 && !mission.Practice) BuildSectorRig(mission);
        AddChild(_fields);
        foreach (float x in new[] { RideEvents.Left, RideEvents.Right })
        {
            _models.Box(_fields,new(x,86,0),new(9,500,56),new Color("ff4356")).Transparency = .58f;
            for (int i = 0; i < 24; i++)
                _models.Box(_fields,new(x,i*16-158,25),new(13,4,4),new Color("ff4356"),.35f);
        }

        _rider = new RiderModel(this,world.Player,_models);
        if (mission.Race is { Turn:2 })
        {
            _ghost = new Node3D { Name = "Ghost", Visible = false };
            AddChild(_ghost);
            _replay = RiderModel.Hologram(_ghost,_models);
            _ghostMarker = new Label3D { Name = "Marker", Text = "P1", PixelSize = .31f, Position = new(0,35,0),
                OutlineSize = 9, OutlineModulate = new Color("07172c"), Modulate = new Color("86faff"),
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled };
            _ghost.AddChild(_ghostMarker);
        }
        _gate = _models.Gate();
        _balance = _models.BalanceMeter(out _needle);
        AddChild(_balance);
        AddChild(_gate);
        _gate.Position = Point(world.ExtractionZone.Position);
        _focus = Point(world.Player.Position);

        var tiles = world.ActiveLevel.TileGenerator.ActiveTiles;
        var actorXs = new List<float>();
        foreach (var child in world.ActiveLevel.GetNode("SpawnedActors").GetChildren())
            if (child is Node2D actor) actorXs.Add(actor.GlobalPosition.X);
        for (int i = 0; i < tiles.Count; i++)
        {
            _models.BuildDeck(this, tiles[i], tiles[Mathf.Max(0,i-1)].Zone);
            if (i < tiles.Count-1 && tiles[i] is not PassageTile) _models.BuildDeckProps(this, tiles[i], actorXs);
        }
        RegisterTree(world.ActiveLevel);
        GetTree().NodeAdded += Register;
        GetTree().NodeRemoved += Unregister;
        _Process(0);
    }

    public override void _ExitTree()
    {
        _world.Player.CombatPulse -= Pulse;
        _world.Player.UltimateFlare -= Flare;
        GetTree().NodeAdded -= Register;
        GetTree().NodeRemoved -= Unregister;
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
        var model = _models.For(source);
        if (model == null) return;
        AddChild(model);
        if (source is EnemyBase)
        {
            float size = source is BiomeMob mob ? mob.Species.Size : 1;
            _models.Contact(model,52*size,"EnemyContact");
        }
        if (model is BreakupModel burst && source is ExplosionEffect fx)
        {
            var hull = fx.SourceHull is {} enemy ? _moving.GetValueOrDefault(enemy) : null;
            burst.Assemble(_models,hull,_preferences);
        }
        if (source is CombatDroneEnemy { IsCrown: true })
        {
            for (int i = -2; i <= 2; i++)
                _models.Box(model,new(i * 5,16 - Mathf.Abs(i),0),new(3,10 - Mathf.Abs(i),6),new Color("ffb43c"),i * -.2f);
        }
        if (source is BombBot or CombatDroneEnemy or BiomeMob)
        {
            var warning = Ring(new Color("ff473d"));
            _warnings.Add((EnemyBase)source, warning);
            model.AddChild(warning);
            warning.Scale = Vector3.One * (source is BombBot bomb ? bomb.ExplosionRadius : 24);
            if (source is BiomeMob { Species.Attack: MobAttack.Snipe or MobAttack.Dive or MobAttack.Ram or MobAttack.RushShot })
                _models.Box(warning, default, Vector3.One, new Color("ff4356")).TopLevel = true;
            if (source is BiomeMob { Species.Attack: MobAttack.Mark }) warning.TopLevel = true;
        }
        model.Position = Point(source.GlobalPosition, model.Position.Z);
        model.Rotation = new Vector3(0, 0, -source.GlobalRotation);
        if (source is RailFragment piece) piece.GravityScale = _world.Player.GravityScale;
        if (source is EnemyBase or LootPickup or LootProp or MineralPickup or BulletProjectile or ShockHazard or RailFragment
            or RespawnBeacon or ExplosionEffect or HitSpark or MuzzleFlash or GrindRail { IsWorn: true })
            _moving.Add(source, model);
    }

    private void Unregister(Node node)
    {
        if (node is EnemyBase enemy)
        {
            _status.Remove(enemy);
            _warnings.Remove(enemy);
            _armorHealth.Remove(enemy);
        }
        if (node is Node2D source && _moving.Remove(source, out var model) && IsInstanceValid(model))
            model.QueueFree();
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        var player = _world.Player;
        _combatLights.Rider = Point(player.RiderCenter);
        UpdateSectorRig(player.CanProcess());
        _fields.Visible = _world.Events.Locked;
        if (_fields.Visible) _fields.Position = Point(_world.Events.Origin);
        for (int i = _flares.Count - 1; i >= 0 && player.CanProcess(); i--)
        {
            var (burst, age, radius, mineral, tint) = _flares[i];
            age += (float)delta;
            float t = age / .42f;
            if (t >= 1) { burst.QueueFree(); _flares.RemoveAt(i); continue; }
            float size = mineral == MineralType.Umbra ? 1 - t * t : 1 - (1 - t) * (1 - t);
            burst.Scale = Vector3.One * Mathf.Lerp(12, radius, size);
            burst.RotateZ((float)delta * (mineral == MineralType.Umbra ? -5 : mineral == MineralType.Lumen ? 5 : 1));
            foreach (Node3D part in burst.GetChildren())
            {
                if (part is MeshInstance3D ring) ring.Transparency = t * t;
                else part.Scale = new Vector3(1 - t * t, 1, 1);
            }
            _combatLights.Offer(burst.Position,tint,radius+70,radius*.066f*(1-Mathf.SmoothStep(.08f,1,t)));
            _flares[i] = (burst, age, radius, mineral, tint);
        }
        for (int i = _pulses.Count - 1; i >= 0 && player.CanProcess(); i--)
        {
            var (ring, radius, age) = _pulses[i];
            age += (float)delta;
            if (age >= 0.2f)
            {
                _pulses.RemoveAt(i);
                ring.QueueFree();
                continue;
            }
            ring.Scale = Vector3.One * Mathf.Lerp(10, radius, age / 0.2f);
            _pulses[i] = (ring, radius, age);
        }
        // Leave the floor in frame on jumps. The lower 76 pixels belong to the HUD.
        if (delta == 0 || player.IsOnFloor() || player.IsGrinding) _takeoffY = player.Position.Y;
        float rise = Mathf.Clamp(_takeoffY - player.Position.Y, 0, 120);
        // Offset follow lag at speed and reveal the runout on downhill terrain.
        float lead = 55 + Mathf.Clamp(player.Velocity.X * .32f, -160, 94);
        float downhill = player.IsOnFloor() || player.IsGrinding
            ? Mathf.Clamp(player.GetRealVelocity().Y * .18f, 0, 32) : 0;
        if (_preferences.ReducedMotion) { lead = 55; downhill = 0; }
        var target = Point(player.Position) + new Vector3(lead, 20 - .58f * rise - downhill, 0);
        var boss = _world.ActiveLevel.Boss;
        bool arena = IsInstanceValid(boss) && boss.Engaged;
        if (arena && !_preferences.ReducedMotion)
            target.X = player.Position.X + Mathf.Clamp((boss.Position.X-player.Position.X)*.4f,-115,115);
        if (_fields.Visible)
        {
            target.X = _fields.Position.X + 640;
            target.Y = _fields.Position.Y - 110 + rise*.32f;
        }
        float zoom = arena && !_preferences.ReducedMotion ? 48 : _fields.Visible ? 14 : 0;
        _camera.Size = Mathf.Lerp(_camera.Size,RideViewSize + zoom,1-Mathf.Exp(-7*(float)delta));
        _focus = _focus.DistanceTo(target) > 320 || delta == 0 ? target
            : _focus.Lerp(target, 1 - Mathf.Exp(-10 * (float)delta));
        _camera.Position = _focus + _camera.Basis.Z * 700;
        _skyline.Position = new Vector3(_focus.X * 0.78f, _focus.Y, 0);
        var tiles = _world.ActiveLevel.TileGenerator.ActiveTiles;
        int segment = _world.SegmentIndex;
        _rider.Update(player,_time);
        if (_ghost != null)
        {
            var pose = _world.GhostPose;
            _ghost.Visible = pose.HasValue;
            if (pose is {} sample)
            {
                _ghost.Position = new(sample.Center.X,-sample.Center.Y,-9);
                _ghostMarker!.Text = sample.Center.DistanceSquaredTo(player.RiderCenter)<16*16 ? "P1 + P2" : "P1";
                _replay!.Playback(sample,player.RiderCenter);
            }
        }
        _models.UpdatePassages(_time);
        _feedback.RideWeather = _models.UpdateLandscape(_focus, _rider, _time, tiles[segment], tiles[Mathf.Max(0,segment-1)].Zone,
            (player.Position.X - tiles[segment].Position.X) / MissionRoute.Width);
        _feedback.BoardPose = _rider.BoardPose;

        _balance.Visible = player.IsGrinding && !player.IsDead;
        _balance.Position = Point(player.Position, 18) + Vector3.Up * 56;
        _needle.Position = new Vector3(player.GrindBalance * 20, 0, 2);
        _gate.ShowState(_world.CanExtract());
        foreach (var (source, model) in _moving)
        {
            var last = model.Position;
            model.Position = Point(source.GlobalPosition, last.Z);
            switch (source)
            {
                case RailFragment:
                    model.Rotation = new(0,0,-source.GlobalRotation);
                    break;
                case GrindRail rail:
                    model.Visible = !rail.IsCollapsed;
                    float shake = rail.Strain * rail.Strain * Mathf.Sin(_time*75) * 2.5f;
                    model.Position += Vector3.Down * shake;
                    model.Rotation = new(0,0,-rail.GlobalRotation);
                    break;
                case BulletProjectile shot:
                    ((ProjectileModel)model).Follow(_models,shot,(float)delta,_preferences.ReducedMotion);
                    break;
                case MineralPickup or LootPickup:
                    float phase = _preferences.ReducedMotion ? 0 : _time * 3 + source.GlobalPosition.X * .07f;
                    model.Position += Vector3.Up * (2 + 1.8f*Mathf.Sin(phase));
                    float turn = source is LootPickup { PickupType: LootPickupType.Scrap }
                        ? .55f*Mathf.Sin(phase) : 2*_time;
                    model.Rotation = _preferences.ReducedMotion ? Vector3.Zero : new(0,turn,.13f*Mathf.Sin(phase));
                    break;
                case LootProp loot:
                    if (loot.IsShattered)
                        ((SalvageModel)model).Shatter(_models,loot,_preferences.ReducedMotion);
                    break;
                case RespawnBeacon beacon:
                    ((RouteSignal)model).ShowState(beacon.Activated);
                    break;
                case ShockHazard hazard:
                    ((RouteSignal)model).ShowState(hazard.Suppressed <= 0);
                    break;
                case EnemyBase enemy:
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
                        mark.Position = new Vector3(0, 36, 8);
                        mark.Scale = Vector3.One * 7;
                        model.AddChild(mark);
                    }
                    if (mark != null)
                    {
                        mark.Visible = status.A > 0;
                        if (mark.Visible) ((StandardMaterial3D)mark.MaterialOverride).AlbedoColor = status;
                    }
                    if (enemy is BombBot bomb)
                    {
                        _warnings[bomb].Visible = bomb.FuseRemaining >= 0;
                        ((OrdnanceRig)model).Roll(bomb,(float)delta,_preferences);
                    }
                    if (enemy is CombatDroneEnemy drone)
                    {
                        _warnings[drone].Visible = drone.BurstWarning;
                        ((OrdnanceRig)model).Aim(drone,player.RiderCenter,(float)delta,_preferences);
                        if (model is WardenRig rig)
                            rig.Animate(drone,_time,(float)delta,_preferences.ReducedMotion);
                    }
                    float facing = enemy is not BombBot && enemy.Velocity.X < 0 ? -1 : 1;
                    if (model is PatrolRig patrol)
                    {
                        if (enemy is RaiderEnemy raider) facing = raider.LookDirection;
                        patrol.Pose(enemy,(float)delta,_preferences.ReducedMotion);
                    }
                    if (enemy is BiomeMob mob)
                    {
                        facing = mob.Facing;
                        model.GetChild<MobShell>(0).Animate(mob,player.RiderCenter,_time,(float)delta,
                            _preferences.ReducedMotion,_preferences.ReducedFlash);
                        var warning = _warnings[mob];
                        warning.Visible = mob.Telegraphing;
                        if (warning.TopLevel && warning.Visible) warning.Position = Point(mob.WarningCenter, 10);
                        warning.Scale = Vector3.One * mob.WarningRadius;
                        warning.Transparency = .5f * (1 - mob.Charge);
                        if (warning.GetChildCount() > 0)
                        {
                            var path = mob.AttackPath;
                            var beam = warning.GetChild<MeshInstance3D>(0);
                            beam.Visible = warning.Visible && path != Vector2.Zero;
                            if (beam.Visible)
                            {
                                beam.Position = Point(mob.GlobalPosition + path * .5f, 12);
                                beam.Rotation = new(0, 0, -path.Angle());
                                beam.Scale = new(path.Length(), 1 + mob.Charge, 1);
                                beam.Transparency = .7f - .45f * mob.Charge;
                            }
                        }
                    }
                    float recoil = enemy.Recoil * .12f;
                    model.Basis = new Basis(Vector3.Up, -0.25f + recoil)
                        * Basis.FromScale(new Vector3(facing * (1 + recoil), 1 - recoil, 1) *
                            (enemy is CombatDroneEnemy { IsGuardian: true } ? enemy.Scale.Y : 1));
                    break;
                case ExplosionEffect:
                    ((BreakupModel)model).Advance((float)delta,_combatLights);
                    break;
                case MuzzleFlash or HitSpark:
                    float progress = source is HitSpark spark ? spark.Progress : ((MuzzleFlash)source).Progress;
                    _combatLights.Offer(model.Position,new Color("ff994d"),74,3.4f*(1-progress));
                    model.Rotation = new(0,0,-source.GlobalRotation);
                    for (int j=0;j<5;j++)
                    {
                        var ray = model.GetChild<MeshInstance3D>(j);
                        float length = (j==2 ? 13 : 5+j%2*3)*(1-progress)+.1f;
                        float travel = source is HitSpark ? 15+j%2*6 : 7;
                        ray.Position = ray.Basis.X.Normalized()*(length*.5f+progress*travel*(_preferences.ReducedMotion ? .3f : 1));
                        ray.Scale = new(length,j==2 ? 2 : 1,1);
                        ray.Transparency = Mathf.Lerp(_preferences.ReducedFlash ? .72f : .06f,1,progress);
                    }
                    break;
            }
        }
        _combatLights.Present(_preferences.ReducedFlash);
    }
}
