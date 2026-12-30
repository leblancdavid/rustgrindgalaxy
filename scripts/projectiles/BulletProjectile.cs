#nullable enable
using Godot;

public partial class BulletProjectile : Area2D
{
    [Export] public float Speed { get; set; } = 120.0f;
    [Export] public int Damage { get; set; } = 1;
    [Export] public float MaxLifetime { get; set; } = 3.0f;

    private Vector2 _direction;
    internal Vector2 TravelDirection { get; private set; }
    private Polygon2D? _visual;
    private Polygon2D? _glow;
    private Polygon2D? _trail;
    private float _totalTime;
    private bool _hasHit;
    private ulong _lastPassTick;
    private Vector2 _previousOffset;
    private bool _passed;
    public EnemyBase? Shooter { get; set; }
    internal float ArcGravity, Weave, ReverseAfter;
    internal PlayerController? SeekTarget;

    public void Initialize(Vector2 position, Vector2 direction, float? speed = null, int? damage = null)
    {
        GlobalPosition = position;
        _direction = direction.Normalized();
        TravelDirection = _direction;
        if (speed.HasValue) Speed = speed.Value;
        if (damage.HasValue) Damage = damage.Value;
    }

    public override void _Ready()
    {
        AddToGroup("hostile_bullets");
        BodyEntered += OnHit;
        AreaEntered += OnHit;
        _visual = GetNodeOrNull<Polygon2D>("Visual");
        _glow = GetNodeOrNull<Polygon2D>("Glow");
        _trail = GetNodeOrNull<Polygon2D>("Trail");
    }

    public override void _Process(double delta)
    {
        // Species-specific trajectories are assigned after Initialize. Sample once
        // on launch, even if the shooter is destroyed while the shot is in flight.
        if (_totalTime == 0 && ArcGravity == 0 && Weave == 0 && ReverseAfter == 0 &&
            SeekTarget == null && IsInstanceValid(Shooter))
        {
            float scale = Shooter!.BulletSpeedScale;
            Speed *= scale;
            MaxLifetime /= scale;
        }
        var dt = (float)delta;
        _totalTime += dt;

        if (ReverseAfter > 0 && _totalTime >= ReverseAfter) Reverse();
        if (_totalTime < .85f && IsInstanceValid(SeekTarget) && !SeekTarget!.IsDead)
        {
            var desired = SeekTarget.GlobalPosition + Vector2.Up * 10 - GlobalPosition;
            _direction = _direction.Rotated(Mathf.Clamp(_direction.AngleTo(desired), -dt * 1.8f, dt * 1.8f));
        }
        var step = _direction * Speed * dt;
        if (ArcGravity != 0) step.Y += ArcGravity * (_totalTime - dt * .5f) * dt;
        if (Weave != 0)
            step += _direction.Orthogonal() * Weave * (Mathf.Sin(_totalTime * 12) - Mathf.Sin((_totalTime - dt) * 12));
        if (step.LengthSquared()>.0001f) TravelDirection = step.Normalized();
        Position += step;
        if (!_passed && !_hasHit && !IsQueuedForDeletion()) CheckPass(step,dt);

        if (_visual != null)
            _visual.Rotation += dt * 12.0f;

        if (_glow != null)
        {
            var pulse = 0.7f + Mathf.Sin(_totalTime * 15.0f) * 0.3f;
            _glow.Color = new Color(1, 0.8f, 0.2f, pulse * 0.25f);
            _glow.Scale = new Vector2(1, 1) * (1.0f + Mathf.Sin(_totalTime * 10.0f) * 0.15f);
        }

        if (_trail != null)
            _trail.Rotation = _direction.Angle();

        MaxLifetime -= dt;
        if (MaxLifetime <= 0)
        {
            SpawnHitSpark();
            QueueFree();
        }
    }

    // Sample both actors at the last physics tick, even when the projectile
    // draws faster than the rider moves. Sound and dodges share one closest
    // approach; a returning blade can only pay out on its first pass.
    private void CheckPass(Vector2 step, float dt)
    {
        ulong tick = Engine.GetPhysicsFrames();
        if (tick == _lastPassTick || dt <= 0 || GetTree().CurrentScene is not World world ||
            world.IsMissionComplete() || world.TimedOut || !world.Player.CanProcess() || world.Player.IsDead) return;
        float tickSeconds = 1f / Engine.PhysicsTicksPerSecond;
        float elapsed = (tick - _lastPassTick) * tickSeconds;
        var from = _previousOffset;
        float rewind = Mathf.Clamp((float)(Engine.GetPhysicsInterpolationFraction()*tickSeconds/dt),0,1);
        var offset = GlobalPosition - step*rewind - world.Player.HullCenter;
        _previousOffset = offset;
        bool first = _lastPassTick == 0;
        _lastPassTick = tick;
        var relative = offset - from;
        if (first || from.Dot(relative) >= 0 || offset.Dot(relative) < 0) return;
        float speed = relative.Length()/elapsed;
        if (speed < 75 || speed > 1800) return;
        // Clear the full rotating 16×28 hull and the 6×6 round.
        var closest = offset.Slide(relative.Normalized());
        if (closest.LengthSquared() is < 21*21 or > 52*52) return;
        _passed = true;
        world.Sounds.NearMiss(closest,relative/elapsed);
        if (Damage > 0 && closest.LengthSquared() <= 36*36) world.Player.TryPerfectDodge();
    }

    private void Reverse()
    {
        _direction = -_direction;
        ReverseAfter = 0;
    }

    private void OnHit(Node2D body)
    {
        if (_hasHit || IsQueuedForDeletion()) return;
        if (ReverseAfter > 0 && body is not PlayerController)
        {
            Reverse();
            return;
        }
        _hasHit = true;
        if (body is PlayerController player)
            player.ReceiveImpact(Damage, IsInstanceValid(Shooter) ? Shooter : null, true, false, false, TravelDirection,
                ArcGravity != 0 ? MineralType.Cinder : null, GlobalPosition);
        // Rider hits place their own sparks on the shield or armor.
        else SpawnHitSpark();
        QueueFree();
    }

    private void SpawnHitSpark()
    {
        var spark = new HitSpark();
        GetParent()?.AddChild(spark);
        spark.GlobalPosition = GlobalPosition;
        spark.GlobalRotation = (-TravelDirection).Angle();
    }
}
