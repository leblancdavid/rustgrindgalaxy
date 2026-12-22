using Godot;
using System.Collections.Generic;

// Mission coordinates stay in pixels. The camera looks down slightly onto the XY play plane.
public partial class MissionView3D : Node3D
{
    private World _world = null!;
    private readonly Camera3D _camera = new() { Projection = Camera3D.ProjectionType.Orthogonal, Size = 320, Near = 1, Far = 2400 };
    private readonly Node3D _skyline = new();
    private readonly PlaceholderModels _models = new();
    private readonly Dictionary<Node2D, Node3D> _moving = new();
    private Sprite2D _body = null!, _deck = null!;
    private Node3D _rider = null!, _board = null!, _gate = null!;
    private Node3D _balance = null!, _needle = null!;
    private Vector3 _focus;
    private float _time;

    private static Vector3 Point(Vector2 p, float z = 0) => new(p.X, -p.Y, z);

    public void Initialize(World world, MissionRunData mission)
    {
        _world = world;
        ProcessPriority = 100;
        AddChild(_camera);
        _camera.Current = true;
        _camera.RotationDegrees = new Vector3(-13, 0, 0);
        AddChild(_skyline);
        _models.BuildSky(this, _skyline, mission);

        _body = world.Player.GetNode<Sprite2D>("VisualContainer/PlayerSprite");
        _deck = world.Player.GetNode<Sprite2D>("VisualContainer/BoardSprite");
        _rider = _models.Robot(true);
        _board = _models.Board();
        _gate = _models.Gate();
        _balance = _models.BalanceMeter(out _needle);
        AddChild(_balance);
        AddChild(_rider);
        AddChild(_board);
        AddChild(_gate);
        _gate.Position = Point(world.ExtractionZone.Position);
        _focus = Point(world.Player.Position);

        foreach (var tile in world.ActiveLevel.TileGenerator.ActiveTiles)
            _models.BuildDeck(this, tile);
        RegisterTree(world.ActiveLevel);
        GetTree().NodeAdded += Register;
        GetTree().NodeRemoved += Unregister;
        _Process(0);
    }

    public override void _ExitTree()
    {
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
        model.Position = Point(source.GlobalPosition, model.Position.Z);
        model.Rotation = new Vector3(0, 0, -source.GlobalRotation);
        if (source is EnemyBase or LootPickup or LootProp or MineralPickup or BulletProjectile
            or RespawnBeacon or ExplosionEffect or HitSpark or MuzzleFlash)
            _moving.Add(source, model);
    }

    private void Unregister(Node node)
    {
        if (node is Node2D source && _moving.Remove(source, out var model) && IsInstanceValid(model))
            model.QueueFree();
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        var player = _world.Player;
        var target = Point(player.Position) + new Vector3(55, 48, 0);
        _focus = _focus.DistanceTo(target) > 320 || delta == 0 ? target
            : _focus.Lerp(target, 1 - Mathf.Exp(-10 * (float)delta));
        _camera.Position = _focus + _camera.Basis.Z * 700;
        _skyline.Position = new Vector3(_focus.X * 0.78f, _focus.Y, 0);

        _rider.Position = Point(_body.GlobalPosition, 5);
        _rider.Basis = new Basis(Vector3.Back, -_body.GlobalTransform.X.Angle())
            * Basis.FromScale(new Vector3(1, _body.GlobalTransform.Determinant() < 0 ? -1 : 1, 1));
        _rider.Visible = player.IsDead || player.InvulnerabilityTimeRemaining <= 0 || (int)(_time * 15) % 2 == 0;
        _balance.Visible = player.IsGrinding && !player.IsDead;
        _balance.Position = Point(player.Position, 18) + Vector3.Up * 56;
        _needle.Position = new Vector3(player.GrindBalance * 20, 0, 2);
        _board.Position = Point(_deck.GlobalPosition, 5);
        _board.Basis = new Basis(Vector3.Back, -(_deck.GetParent<Node2D>().GlobalRotation + _deck.Rotation))
            * new Basis(Vector3.Up, player.BoardFlipAngles.Y) * new Basis(Vector3.Right, player.BoardFlipAngles.X);
        _gate.GetChild<Node3D>(0).Visible = _world.CanExtract();
        foreach (var (source, model) in _moving)
        {
            model.Position = Point(source.GlobalPosition, model.Position.Z);
            switch (source)
            {
                case MineralPickup or LootPickup:
                    model.Rotation = new Vector3(0, 2 * _time, Mathf.Pi / 4);
                    break;
                case LootProp loot:
                    model.Visible = !loot.IsShattered;
                    break;
                case RespawnBeacon beacon:
                    model.GetChild<Node3D>(0).Visible = beacon.GetNode<Polygon2D>("Beam").Visible;
                    break;
                case EnemyBase enemy:
                    model.Basis = new Basis(Vector3.Up, -0.25f)
                        * Basis.FromScale(new Vector3(enemy.Velocity.X < 0 ? -1 : 1, 1, 1));
                    break;
                case ExplosionEffect fx:
                    model.Scale = Vector3.One * (1 + fx.Frame * 0.15f);
                    model.Visible = fx.Frame < 9;
                    break;
            }
        }
    }
}
