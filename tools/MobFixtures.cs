using Godot;
using System;
using System.Collections.Generic;

public partial class MobFixtures : Node
{
    private readonly List<(MobSpecies Species, bool Air)> _roster = new();
    private BiomeMob _mob = null!;
    private int _shots;
    private Vector2 _start;

    public int Prepare()
    {
        foreach (var zone in Enum.GetValues<Biome>())
        {
            var pair = MobRoster.Locals[zone];
            _roster.Add((pair.Ground, false));
            _roster.Add((pair.Air, true));
            var alternate = MobRoster.Alternates[zone];
            _roster.Add((alternate.Ground, false));
            _roster.Add((alternate.Air, true));
        }
        _roster.Add((MobRoster.CommonGround, false));
        _roster.Add((MobRoster.CommonAir, true));
        _roster.Add((MobRoster.CommonRunner, false));
        _roster.Add((MobRoster.CommonFlyer, true));
        GetTree().NodeAdded += CountShot;
        return _roster.Count;
    }

    public override void _ExitTree() => GetTree().NodeAdded -= CountShot;

    private void CountShot(Node node)
    {
        if (node is BulletProjectile shot && shot.Shooter == _mob) _shots++;
    }

    public BiomeMob Spawn(int index, PlayerController player, Node2D actors)
    {
        var (species, air) = _roster[index];
        _shots = 0;
        _mob = GD.Load<PackedScene>("res://scenes/enemies/BiomeMob.tscn").Instantiate<BiomeMob>();
        _mob.Configure(species, air);
        _mob.Position = player.Position + new Vector2(62, air ? -90 : -14);
        _start = _mob.Position;
        actors.AddChild(_mob);
        return _mob;
    }

    public bool Warning() => _mob.Telegraphing;

    public BulletProjectile ThrowAtFloor(PlayerController player, Node2D actors)
    {
        var shot = GD.Load<PackedScene>("res://scenes/projectiles/BulletProjectile.tscn").Instantiate<BulletProjectile>();
        shot.CollisionMask = 1;
        shot.ReverseAfter = .85f;
        actors.AddChild(shot);
        shot.Initialize(player.GlobalPosition + new Vector2(62, -42), Vector2.Down, 300);
        return shot;
    }

    public bool Resolved() => _mob.CurrentState == EnemyState.Chase && _mob.Species.Attack switch
    {
        MobAttack.Pounce or MobAttack.Ram or MobAttack.Dive => _mob.Position.DistanceTo(_start) > 40,
        MobAttack.Pulse => _shots == 0,
        MobAttack.Volley or MobAttack.Fan => _shots == 3,
        MobAttack.Rain => _shots == 5,
        MobAttack.Nova => _shots is 6 or 10,
        MobAttack.Fork => _shots == 2,
        MobAttack.Snipe => _shots == 1,
        MobAttack.Mark => _shots == 0 && _mob.WarningCenter.DistanceTo(_start) > 30,
        MobAttack.Mortar or MobAttack.Recall or MobAttack.Seeker => _shots == 1,
        MobAttack.Sweep => _shots == 5,
        MobAttack.Spiral => _shots == 8,
        MobAttack.Helix => _shots == 2,
        MobAttack.Backflip => _shots == 1 && _mob.Position.X > _start.X + 35,
        MobAttack.RushShot => _shots == 1 && _mob.Position.X < _start.X - 35,
        MobAttack.Stomp => _shots == 2 && _mob.IsOnFloor(),
        MobAttack.Strafe => _shots == 3 && _mob.Position.DistanceTo(_start) > 45,
        _ => false
    };
}
