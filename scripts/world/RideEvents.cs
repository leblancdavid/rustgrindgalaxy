using Godot;
using System.Collections.Generic;

public enum RideEvent { None, Lockdown, Relay, Crystals, Intercept }

// One run owns the event state. World ticks it only while the rider is playing.
public sealed class RideEvents(World world, MissionRunData mission)
{
    private readonly HashSet<int> _visited = new();
    private readonly List<Node2D> _actors = new();
    private readonly List<EnemyBase> _wave = new();
    private LevelTile _tile = null!;
    private float _seconds;
    private int _waves, _crystals, _drones;
    private bool _huntAir, _huntComplete;
    public RideEvent Active { get; private set; }
    public bool Locked => Active == RideEvent.Lockdown;
    public bool Pending(int index) => !_visited.Contains(index);
    public const float Left = 370, Right = 910;
    public Vector2 Origin => _tile.Position;
    public string Status => Active switch
    {
        RideEvent.Lockdown when !mission.Opening && !_huntComplete =>
            $"LOCKDOWN   •   Survive {Mathf.CeilToInt(_seconds)}s   •   +1 scrap: defeat a {(_huntAir ? "flyer" : "ground unit")}",
        RideEvent.Lockdown => $"LOCKDOWN   •   Survive {Mathf.CeilToInt(_seconds)}s or clear the waves",
        RideEvent.Relay => $"RELAY   •   Reach the cyan gate   {_seconds:0.0}s",
        RideEvent.Crystals => $"CRYSTAL RUN   •   Collect 4 before the gate   {_crystals}/4",
        RideEvent.Intercept => $"INTERCEPT   •   Defeat two drones   {_drones}/2   {_seconds:0.0}s",
        _ => ""
    };

    public void Defeated(EnemyBase enemy)
    {
        if (Active == RideEvent.Intercept && _actors.Contains(enemy)) _drones++;
        if (Locked && !mission.Opening && !_huntComplete && _wave.Contains(enemy) &&
            enemy is BiomeMob mob && mob.IsFlyer == _huntAir)
            _huntComplete = true;
    }

    public void Update(float dt)
    {
        int index = world.SegmentIndex;
        var tile = world.ActiveLevel.TileGenerator.ActiveTiles[index];
        float x = world.Player.Position.X - tile.Position.X;
        if (Active == RideEvent.None)
        {
            if (tile.Event == RideEvent.None || _visited.Contains(index)) return;
            if (tile.Event == RideEvent.Lockdown && x < 510) return;
            if (x > (tile.Event == RideEvent.Lockdown ? 780 : 280)) return;
            _visited.Add(index);
            Active = tile.Event;
            _tile = tile;
            if (Locked)
            {
                world.HudLayer.Notify("Lockdown   •   Jump and use tricks to fight",1.5f);
                _seconds = mission.Opening ? 8 : 14;
                _waves = 0;
                _huntComplete = false;
                _huntAir = tile.Zone is Biome.Station or Biome.Mountain or Biome.City or Biome.Jungle or Biome.Underwater;
                foreach (float side in new[] { Left, Right })
                {
                    var barrier = new StaticBody2D { Position = Origin+new Vector2(side,-320), CollisionMask = 6 };
                    barrier.AddChild(new CollisionShape2D { Shape = new RectangleShape2D { Size = new(10,1000) } });
                    Add(barrier);
                }
                SpawnWave();
            }
            else if (Active == RideEvent.Intercept)
            {
                _seconds = 10;
                _drones = 0;
                var scene = GD.Load<PackedScene>("res://scenes/enemies/Drone.tscn");
                foreach (int px in new[] { 360,670,960 })
                {
                    var drone = scene.Instantiate<EnemyBase>();
                    drone.MaxHealth = mission.Power == 0 ? 2 : Mathf.Max(1,mission.Power/10);
                    drone.Position = Origin + new Vector2(px,60);
                    drone.DetectionRange = .55f;
                    Add(drone);
                }
            }
            else if (Active == RideEvent.Relay) _seconds = 4.6f;
            else
            {
                _crystals = 0;
                var scene = GD.Load<PackedScene>("res://scenes/world/MineralPickup.tscn");
                foreach (int px in new[] { 170, 345, 515, 685, 850, 1070 })
                {
                    var gem = scene.Instantiate<MineralPickup>();
                    gem.Position = Origin + new Vector2(px, tile.GetGroundYAt(px)-16);
                    gem.Collected = () => _crystals++;
                    Add(gem);
                    gem.SetMineral(mission.SecondaryMineral);
                }
            }
        }
        if (_tile != tile || world.Player.Position.Y > Origin.Y+460)
        {
            End(false);
            return;
        }
        _seconds -= dt;
        if (Locked)
        {
            _wave.RemoveAll(e => !GodotObject.IsInstanceValid(e) || e.CurrentHealth <= 0);
            int total = mission.Opening ? 2 : 3;
            if (_seconds <= 0 || _wave.Count == 0 && _waves == total) End(true);
            else if (_waves < total && (_wave.Count == 0 || _seconds <= (total-_waves)*4)) SpawnWave();
        }
        else if (Active == RideEvent.Intercept)
        {
            bool cleared = _drones >= 2;
            if (cleared || _seconds <= 0 || x >= 1160) End(cleared);
        }
        else if (Active == RideEvent.Relay)
        {
            if (x >= 1160 || _seconds <= 0) End(x >= 1160 && _seconds >= 0);
        }
        else if (x >= 1160 || _crystals >= 4) End(_crystals >= 4);
    }

    private void Add(Node2D actor)
    {
        world.ActiveLevel.GetNode("SpawnedActors").AddChild(actor);
        _actors.Add(actor);
    }

    private void SpawnWave()
    {
        var local = MobRoster.Locals[_tile.Zone];
        var scene = GD.Load<PackedScene>("res://scenes/enemies/BiomeMob.tscn");
        bool riderLeft = world.Player.Position.X < Origin.X+640;
        int count = mission.Opening && _waves == 0 ? 1 : 2;
        for (int i = 0; i < count; i++)
        {
            bool air = i == 1;
            var enemy = scene.Instantiate<BiomeMob>();
            enemy.Configure(air ? local.Air : _waves == 0 ? MobRoster.CommonGround : local.Ground,air);
            enemy.MaxHealth = mission.Power == 0 ? 2 : Mathf.Max(1,Mathf.RoundToInt(mission.Power * (air ? .12f : .2f)));
            // Ground enemies enter opposite the rider. Flyers enter above the other side.
            enemy.Position = Origin + new Vector2(riderLeft != air ? 865 : 415,air ? 48 : 150);
            _wave.Add(enemy);
            Add(enemy);
        }
        _waves++;
    }

    private void End(bool success)
    {
        int bonus = Locked ? (_huntComplete ? 5 : 4) : 2;
        foreach (var node in world.GetTree().GetNodesInGroup("hostile_bullets"))
            if (node is BulletProjectile bullet && _actors.Contains(bullet.Shooter)) bullet.QueueFree();
        foreach (var actor in _actors)
            if (GodotObject.IsInstanceValid(actor) && !actor.IsQueuedForDeletion()) actor.QueueFree();
        _actors.Clear();
        _wave.Clear();
        Active = RideEvent.None;
        if (success) world.CollectScrap(bonus);
        world.HudLayer.Notify(success ? $"Event cleared   •   +{bonus} scrap" : "Event missed   •   Keep riding");
    }
}
