using Godot;

public partial class DroneEnemy : EnemyBase
{
    [Export] public float HoverAmplitude { get; set; } = 8.0f;
    [Export] public float HoverSpeed { get; set; } = 2.4f;
    [Export] public float PatrolDistance { get; set; } = 30.0f;
    [Export] public float PatrolSpeed { get; set; } = 24.0f;
    [Export] public float ChaseSpeed { get; set; } = 32.0f;
    [Export] public float AttackRange { get; set; } = 320.0f;
    [Export] public float FireCooldown { get; set; } = 1.5f;

    private float _spawnX;
    private float _spawnY;
    private float _time;
    private float _fireTimer;
    private PackedScene? _bulletScene;
    private Polygon2D? _coreVisual;
    private Color _coreBaseColor;
    private float _firePulseTimer;

    public override void _Ready()
    {
        base._Ready();
        _time = MotionPhase;
        _spawnX = GlobalPosition.X;
        _spawnY = GlobalPosition.Y;
        _bulletScene = GD.Load<PackedScene>("res://scenes/projectiles/BulletProjectile.tscn");
        _coreVisual = GetNodeOrNull<Polygon2D>("Core");
        if (_coreVisual != null)
            _coreBaseColor = _coreVisual.Color;
    }

    public override void _Process(double delta)
    {
        if (CurrentState == EnemyState.Dead)
            return;

        base._Process(delta);

        // Fire pulse animation
        if (_firePulseTimer > 0 && _coreVisual != null)
        {
            _firePulseTimer -= (float)delta;
            var t = 1.0f - (_firePulseTimer / 0.15f);
            var pulse = 1.0f - t;
            _coreVisual.Color = _coreBaseColor.Lerp(new Color(1, 1, 1), pulse);
            _coreVisual.Scale = new Vector2(1, 1) * (1.0f + pulse * 0.3f);
        }
    }

    protected override void UpdatePatrolState(float delta)
    {
        _time += delta;
        var loop = new Vector2(_spawnX+PatrolDistance*Mathf.Sin(_time),
            _spawnY+HoverAmplitude*Mathf.Sin(_time*HoverSpeed));
        FlyToward(loop,PatrolSpeed*Pace,6,delta,30);
        FaceDirection(Velocity.X);
    }

    protected override void UpdateChaseState(float delta)
    {
        if (Player == null)
        {
            SetState(EnemyState.Patrol);
            return;
        }

        CirclePlayer(delta);
    }

    protected override void UpdateAttackState(float delta)
    {
        if (Player != null) CirclePlayer(delta);
    }

    private void CirclePlayer(float dt)
    {
        _time += dt;
        var rider = Player!.GlobalPosition;
        float side = Mathf.Sign(rider.X-GlobalPosition.X);
        float radius = Plan switch { Approach.Withdraw => 163, Approach.Rush => 54, _ => 103 };
        float lead = Mathf.Clamp(Player.Velocity.X*.17f,-42,42);
        float y = Mathf.Clamp(rider.Y-67-Lane*32,_spawnY-42,_spawnY+40);
        var goal = new Vector2(rider.X+lead-side*radius,y+HoverAmplitude*Mathf.Sin(_time*HoverSpeed));
        FlyToward(goal,ChaseSpeed*Pace,8,dt,30);
        FaceDirection(side);

        _fireTimer -= dt * AttackRate;
        if (_fireTimer <= 0 && (CurrentState==EnemyState.Attack || GlobalPosition.DistanceTo(rider)<=AttackRange+RangeBonus))
        {
            _fireTimer = FireCooldown * CooldownScale;
            FireBullet();
        }
    }

    protected override void CheckTransitions()
    {
        if (Player == null || Player.IsDead)
            return;

        var distance = GlobalPosition.DistanceTo(Player.GlobalPosition);

        switch (CurrentState)
        {
            case EnemyState.Patrol:
                if (DetectionRange > 0 && distance <= AggroDistance)
                    SetState(EnemyState.Alert);
                break;
            case EnemyState.Alert:
                if (distance > AggroDistance * 1.5f)
                    SetState(EnemyState.Patrol);
                else if (distance <= ChaseDistance)
                    SetState(EnemyState.Chase);
                break;
            case EnemyState.Chase:
                if (distance > AggroDistance * 1.5f)
                    SetState(EnemyState.Patrol);
                else if (distance <= AttackRange + RangeBonus)
                    SetState(EnemyState.Attack);
                break;
            case EnemyState.Attack:
                if (Player.IsDead || distance > AttackRange * 1.5f)
                    SetState(EnemyState.Patrol);
                break;
        }
    }

    private void FireBullet()
    {
        if (_bulletScene == null || Player == null) return;

        var bullet = _bulletScene.Instantiate<BulletProjectile>();
        GetParent().AddChild(bullet);

        var target = PatrolRank > 0 ? Player.HullCenter : Player.GlobalPosition;
        var dir = PatrolAim(target - GlobalPosition,240);
        bullet.Shooter = this;
        bullet.Initialize(GlobalPosition, dir, 240.0f, ContactDamage);

        // Visual feedback
        _firePulseTimer = 0.15f;
        if (Player.GetParent() is World) return;
        var flash = new MuzzleFlash();
        AddChild(flash);
        flash.GlobalPosition = GlobalPosition + dir * 12;
        flash.GlobalRotation = dir.Angle();
    }

    protected override bool IsHoverMover() => true;
    protected override float GetSeparationRadius() => 16.0f;
    protected override float GetSeparationStrength() => 35.0f;
}
