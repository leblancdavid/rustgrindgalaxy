using Godot;
using System.Collections.Generic;
using System.Linq;

public enum RideEvent { None, Lockdown, Relay, Crystals, Intercept, Parkour, Grind, Damage, Freestyle, Signal }

// One run owns the event state. World ticks it only while the rider is playing.
public sealed class RideEvents(World world, MissionRunData mission)
{
    private readonly HashSet<int> _visited = new();
    private readonly List<Node2D> _actors = new();
    private LevelTile _tile = null!;
    private float _seconds;
    private float? _grindStart;
    private Vector2 _previousCenter;
    private readonly HashSet<int> _ringsHit = new();

    internal const int GateX = 1160;
    internal const float CenterX = MissionRoute.Width / 2f, Radius = 320, Height = 280;
    internal const float RingRadius = 39;
    internal static readonly Vector2[] Rings = [new(280,36), new(640,20), new(1000,36)];
    internal Vector2[] Hoops { get; private set; } = Rings;
    internal enum Move { Grind, Jump, Ride, Trick }
    private static readonly Move[][] Patterns =
    [
        [Move.Grind,Move.Grind,Move.Grind],
        [Move.Jump,Move.Jump,Move.Jump],
        [Move.Ride,Move.Jump,Move.Ride],
        [Move.Trick,Move.Trick,Move.Trick],
        [Move.Grind,Move.Jump,Move.Grind],
        [Move.Trick,Move.Grind,Move.Trick]
    ];
    internal Move Step(int i) => Patterns[mission.Sector][i];
    internal event System.Action<Vector2> RingPassed;
    internal string SignalName => CampaignStory.Signals[mission.Sector];
    internal string SignalHint => $"{SignalName}   /   Answer Iva: " +
        string.Join(" → ",Patterns[mission.Sector].Take(mission.SignalSteps));
    internal bool RingHit(int index) => _ringsHit.Contains(index);
    internal Vector2 DomeCenter => Origin + new Vector2(CenterX, _tile.LeftGroundY);
    public RideEvent Active { get; private set; }
    public bool Locked => Active == RideEvent.Lockdown;
    public bool Pending(int index) => !_visited.Contains(index);
    public Vector2 Origin => _tile.Position;
    internal int Progress { get; private set; }
    internal int Target { get; private set; }
    internal int Reward => Locked ? (mission.Opening ? 4 : 5) : Active==RideEvent.Signal ? Target*2 : 2;
    internal (string Title, string Goal) Prompt => Active switch
    {
        RideEvent.Lockdown => ("LOCKDOWN", "Defeat the wave"),
        RideEvent.Relay => ("RELAY", "Reach the cyan gate"),
        RideEvent.Crystals => ("CRYSTAL RUN", "Collect crystals"),
        RideEvent.Intercept => ("INTERCEPT", "Defeat drones"),
        RideEvent.Parkour => ("PARKOUR", "Jump through the rings"),
        RideEvent.Grind => ("GRIND LINE", "Grind in one stretch"),
        RideEvent.Damage => ("DAMAGE RUSH", "Damage the heavies"),
        RideEvent.Freestyle => ("FREESTYLE", RideStyle.FreestyleHint),
        RideEvent.Signal => (SignalName.ToUpperInvariant(), Step(Progress) switch
        {
            Move.Trick => "Flip or grab in the ring", Move.Grind => "Grind through the ring",
            Move.Jump => "Jump through the ring", _ => "Ride through on deck"
        }),
        _ => ("", "")
    };
    internal string Clock => _seconds > 0 ? $"{_seconds:0.0}s" : "";
    internal string Count => Active switch
    {
        RideEvent.Relay => "",
        RideEvent.Grind => RideUnits.GrindProgress(Progress,Target),
        _ => $"{Progress}/{Target}"
    };
    public string Status => Active == RideEvent.None ? "" : $"{Prompt.Title}   •   {Prompt.Goal}   {Count}   {Clock}".TrimEnd();

    public void Defeated(EnemyBase enemy)
    {
        if (Active is RideEvent.Lockdown or RideEvent.Intercept && _actors.Contains(enemy)) Progress++;
    }

    internal void Damage(EnemyBase enemy, int amount)
    {
        if (Active == RideEvent.Damage && _actors.Contains(enemy)) Progress += amount;
    }

    internal void Landed(int tricks)
    {
        if (Active == RideEvent.Freestyle) Progress += tricks;
    }

    public void Update(float dt)
    {
        int index = world.SegmentIndex;
        var tile = world.ActiveLevel.TileGenerator.ActiveTiles[index];
        float x = world.Player.Position.X - tile.Position.X;
        if (Active == RideEvent.None)
        {
            if (tile.Event == RideEvent.None || _visited.Contains(index)) return;
            if (tile.Event == RideEvent.Lockdown ? Mathf.Abs(x-CenterX) > 130 : x > 280) return;
            _visited.Add(index);
            Active = tile.Event;
            _tile = tile;
            Start();
        }
        if (_tile != tile || world.Player.Position.Y > Origin.Y+460)
        {
            End(false);
            return;
        }
        if (_seconds > 0 && (_seconds -= dt) <= 0)
        {
            End(false);
            return;
        }
        switch (Active)
        {
            case RideEvent.Relay:
                Progress = (int)x;
                break;
            case RideEvent.Parkour:
            case RideEvent.Signal:
                CheckRings();
                break;
            case RideEvent.Grind:
                // Net travel on a single rail excludes stationary balance and reversals.
                if (!world.Player.IsGrinding) _grindStart = null;
                else _grindStart ??= x;
                Progress = (int)Mathf.Abs(x - (_grindStart ?? x));
                break;
        }
        if (Progress >= Target) End(true);
        else if (!Locked && x >= GateX) End(false);
    }

    private void Start()
    {
        Progress = 0;
        _seconds = 0;
        switch (Active)
        {
            case RideEvent.Lockdown:
                Target = mission.Opening ? 2 : 3;
                SealDome();
                SpawnWave();
                world.GetNode<GameState>("/root/GameState").Sounds.Play(GameAudio.Cue.Alarm);
                break;
            case RideEvent.Relay:
                Target = GateX;
                _seconds = 4.6f;
                break;
            case RideEvent.Intercept:
                Target = 2;
                _seconds = 10;
                var drones = GD.Load<PackedScene>("res://scenes/enemies/Drone.tscn");
                foreach (int px in new[] { 360,670,960 })
                {
                    var drone = drones.Instantiate<EnemyBase>();
                    drone.MaxHealth = mission.Power == 0 ? 2 : Mathf.Max(1,mission.Power/10);
                    drone.Position = Origin + new Vector2(px,60);
                    drone.DetectionRange = .55f;
                    Add(drone);
                }
                break;
            case RideEvent.Crystals:
                Target = 4;
                var gems = GD.Load<PackedScene>("res://scenes/world/MineralPickup.tscn");
                foreach (int px in new[] { 170, 345, 515, 685, 850, 1070 })
                {
                    var gem = gems.Instantiate<MineralPickup>();
                    gem.Position = Origin + new Vector2(px, _tile.GetGroundYAt(px)-16);
                    gem.Collected = () => Progress++;
                    gem.SetMineral(mission.LocalMineral(_tile.Zone) ?? mission.SecondaryMineral);
                    Add(gem);
                }
                break;
            case RideEvent.Parkour:
            case RideEvent.Signal:
                Hoops = Rings;
                if (Active==RideEvent.Signal)
                {
                    Hoops = new Vector2[mission.SignalSteps];
                    for (int i=0;i<Hoops.Length;i++)
                        Hoops[i] = new(300+i*340,Step(i) switch { Move.Grind=>94, Move.Ride=>142, _=>48 });
                    world.Sounds.Signal(world,Hoops.Length==3);
                }
                Target = Hoops.Length;
                _ringsHit.Clear();
                _previousCenter = world.Player.RiderCenter - Origin;
                break;
            case RideEvent.Grind:
                Target = 480;
                _grindStart = null;
                break;
            case RideEvent.Damage:
                Target = Mathf.Max(3, Mathf.RoundToInt(mission.Power*.3f));
                _seconds = 10;
                var heavies = GD.Load<PackedScene>("res://scenes/enemies/BiomeMob.tscn");
                foreach (int px in new[] { 410, 850 })
                {
                    var heavy = heavies.Instantiate<BiomeMob>();
                    heavy.Configure(MobRoster.Reinforcements[_tile.Zone].Heavy, false, mission.Power);
                    heavy.Position = Origin + new Vector2(px, _tile.GetGroundYAt(px)-19);
                    Add(heavy);
                }
                break;
            case RideEvent.Freestyle:
                Target = 3;
                break;
        }
    }

    private void CheckRings()
    {
        var center = world.Player.RiderCenter - Origin;
        for (int i = 0; i < Hoops.Length; i++)
        {
            if (_ringsHit.Contains(i)) continue;
            var closest = Geometry2D.GetClosestPointToSegment(Hoops[i], _previousCenter, center);
            if (closest.DistanceSquaredTo(Hoops[i]) > RingRadius*RingRadius) continue;
            if (Active==RideEvent.Signal)
            {
                var rider = world.Player;
                if (i!=Progress || !(Step(i) switch
                {
                    Move.Grind => rider.IsGrinding,
                    Move.Jump => !rider.IsOnFloor() && !rider.IsGrinding,
                    Move.Ride => rider.IsOnFloor() && !rider.IsGrinding,
                    _ => rider.IsFlipping || rider.IsGrabbing
                })) continue;
                world.Sounds.Play(GameAudio.Cue.Knock);
            }
            _ringsHit.Add(i);
            RingPassed?.Invoke(Origin+Hoops[i]);
            Progress++;
            if (Progress < Target) world.GetNode<GameState>("/root/GameState").Sounds.Play(GameAudio.Cue.Perfect);
        }
        _previousCenter = center;
    }

    private void Add(Node2D actor)
    {
        world.ActiveLevel.GetNode("SpawnedActors").AddChild(actor);
        _actors.Add(actor);
    }

    private void SealDome()
    {
        // The XY cross-section of the visible shell. Keep the deck open underneath.
        const int spans = 48;
        var edges = new Vector2[spans*2];
        var start = new Vector2(-Radius, 0);
        for (int i = 0; i < spans; i++)
        {
            float angle = (i+1)*Mathf.Pi/spans;
            edges[2*i] = start;
            edges[2*i+1] = start = new(-Radius*Mathf.Cos(angle), -Height*Mathf.Sin(angle));
        }
        // An upgraded ollie can arrive above the roof. Leave room for the rider's collider.
        var rider = world.Player;
        float side = (Mathf.Abs(rider.Position.X-DomeCenter.X)+8)/Radius;
        float roof = DomeCenter.Y - Height*Mathf.Sqrt(1-side*side) + 30;
        if (rider.Position.Y < roof) rider.Position = new(rider.Position.X,roof);
        var shell = new StaticBody2D { Name = "DomeBarrier", Position = DomeCenter, CollisionMask = 6 };
        shell.AddChild(new CollisionShape2D { Shape = new ConcavePolygonShape2D { Segments = edges } });
        Add(shell);
    }

    private void SpawnWave()
    {
        var local = MobRoster.Locals[_tile.Zone];
        var scene = GD.Load<PackedScene>("res://scenes/enemies/BiomeMob.tscn");
        float side = world.Player.Position.X < DomeCenter.X ? 1 : -1;
        void Spawn(MobSpecies species, bool air, float dx)
        {
            var enemy = scene.Instantiate<BiomeMob>();
            enemy.Configure(species, air);
            float scale = mission.Opening ? .1f : air ? .12f : .2f;
            if (mission.PatrolRank>0) scale = air ? .2f : .29f;
            enemy.MaxHealth = mission.Power == 0 ? 2 : Mathf.Max(1,Mathf.RoundToInt(mission.Power * scale));
            enemy.ConfigurePatrol(mission.PatrolRank);
            enemy.Position = DomeCenter + new Vector2(side*dx,air ? -116 : -12);
            Add(enemy);
        }
        Spawn(MobRoster.CommonGround, false, -218);
        Spawn(mission.Opening ? MobRoster.CommonGround : local.Ground, false, 218);
        if (!mission.Opening) Spawn(local.Air, true, 125);
    }

    internal void Cancel()
    {
        if (Active == RideEvent.None) return;
        foreach (var node in world.GetTree().GetNodesInGroup("hostile_bullets"))
            if (node is BulletProjectile bullet && _actors.Contains(bullet.Shooter)) bullet.QueueFree();
        foreach (var actor in _actors)
            if (GodotObject.IsInstanceValid(actor) && !actor.IsQueuedForDeletion()) actor.QueueFree();
        _actors.Clear();
        Active = RideEvent.None;
    }

    private void End(bool success)
    {
        int bonus = Reward;
        bool relay = Active == RideEvent.Relay;
        string result = Locked ? "Dome down" : "Event cleared";
        if (success && Active==RideEvent.Signal)
        {
            mission.SignalAnswered = true;
            result = $"{SignalName}   /   Iva heard you";
        }
        if (success) world.Sounds.Play(Locked ? GameAudio.Cue.Reform : GameAudio.Cue.Beacon);
        Cancel();
        if (success) world.CollectScrap(bonus);
        if (relay && success) world.HudLayer.RelayPayout(bonus);
        else world.HudLayer.Notify(success ? $"{result}   •   +{bonus} scrap" : "Event missed   •   Keep riding");
    }
}
