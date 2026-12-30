using Godot;

public partial class RaiderEnemy : EnemyBase
{
    [Export] public float MoveSpeed { get; set; } = 42.0f;
    [Export] public float PatrolDistance { get; set; } = 36.0f;
    [Export] public float AttackRange { get; set; } = 24.0f;
    [Export] public float AttackCooldown { get; set; } = 1.5f;
    [Export] public float ChaseSpeed { get; set; } = 52.0f;

    private float _spawnX;
    private float _direction = 1.0f;
    private float _attackCooldownTimer;
    private Area2D? _meleeHitbox;
    private Polygon2D? _bodyVisual;
    private Polygon2D? _headVisual;
    private float _attackAnimTimer;
    internal bool Uppercut { get; private set; }
    internal float Windup => CurrentState==EnemyState.Chase && Player!=null
        ? 1-Mathf.SmoothStep(AttackRange,AttackRange+30,GlobalPosition.DistanceTo(Player.GlobalPosition))
        : CurrentState==EnemyState.Attack && _attackAnimTimer<=0 ? 1-Mathf.SmoothStep(0,.27f,_attackCooldownTimer) : 0;
    internal bool Swinging => CurrentState == EnemyState.Attack && _attackAnimTimer > 0;
    internal float Strike => Swinging
        ? Mathf.Sin(_attackAnimTimer * Mathf.Pi / .25f) : 0;
    internal float LookDirection => FacingNode?.Transform.X.X < 0 ? -1 : 1;

    public override void _Ready()
    {
        base._Ready();
        _spawnX = GlobalPosition.X;
        _meleeHitbox = GetNodeOrNull<Area2D>("MeleeHitbox");
        if (_meleeHitbox != null)
        {
            _meleeHitbox.Monitoring = false;
            _meleeHitbox.BodyEntered += OnMeleeHit;
        }
        _bodyVisual = GetNodeOrNull<Polygon2D>("Sprite/Visual");
        _headVisual = GetNodeOrNull<Polygon2D>("Sprite/Head");
    }

    protected override void UpdatePatrolState(float delta)
    {
        if ((GlobalPosition.X-_spawnX)*_direction>=PatrolDistance || IsOnWall()) _direction *= -1;
        FaceDirection(_direction);
        Step(Plan==Approach.Check ? 0 : _direction*MoveSpeed*Pace,delta);
    }

    protected override void UpdateAlertState(float delta)
    {
        FacePlayer();
        Step(0,delta);
    }

    private void Step(float desired, float dt)
    {
        var velocity = new Vector2(GroundSpeed(desired,420,dt),Velocity.Y+GetGravity().Y*GravityScale*dt);
        ApplyRampAdhesion(ref velocity,dt);
        Velocity = velocity;
        MoveAndSlide();
    }

    protected override void UpdateChaseState(float delta)
    {
        if (Player == null) return;
        FacePlayer();
        float dx = Player.GlobalPosition.X-GlobalPosition.X;
        float side = Mathf.Sign(dx);
        bool incoming = side*Player.Velocity.X < -80;
        float pace = Plan==Approach.Withdraw && incoming && Mathf.Abs(dx)<79 ? -.7f : Pace;
        Step(side*ChaseSpeed*pace*(1+.08f*PatrolRank),delta);
    }

    protected override void ExitState(EnemyState state)
    {
        if (state == EnemyState.Attack) _attackAnimTimer = 0;
    }

    protected override void UpdateAttackState(float delta)
    {
        // The melee area commits at release. Keep the fist and swipe on that
        // side if the rider crosses behind the raider during the swing.
        if (_attackAnimTimer <= 0) FacePlayer();

        var gravity = (float)ProjectSettings.GetSetting("physics/2d/default_gravity") * GravityScale;
        var velocity = Velocity;
        if (!IsOnFloor())
        {
            velocity.Y += gravity * delta;
        }
        velocity.X = 0;
        ApplyRampAdhesion(ref velocity, delta);
        Velocity = velocity;
        MoveAndSlide();

        // Body follow-through animation
        if (_attackAnimTimer > 0)
        {
            _attackAnimTimer -= delta;
            var t = 1.0f - (_attackAnimTimer / 0.25f);
            var sq = 1.0f - Mathf.Sin(t * Mathf.Pi) * 0.25f;
            var v = new Vector2(1.0f / sq, sq);
            if (_bodyVisual != null)
                _bodyVisual.Scale = v;
            if (_headVisual != null)
                _headVisual.Scale = new Vector2(1.0f / sq, sq);
        }

        _attackCooldownTimer -= delta * (_attackCooldownTimer <= .27f ? WarningRate : AttackRate);

        if (_attackCooldownTimer <= 0)
        {
            _attackCooldownTimer = AttackCooldown * CooldownScale;
            _attackAnimTimer = 0.25f;
            Uppercut = !Uppercut;
            PerformMeleeAttack();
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
                else if (distance <= AttackRange)
                    SetState(EnemyState.Attack);
                break;
            case EnemyState.Attack:
                if (distance > AttackRange * 1.3f)
                    SetState(EnemyState.Chase);
                break;
        }
    }

    private void PerformMeleeAttack()
    {
        if (_meleeHitbox == null) return;
        if (Player?.GetParent() is World world) world.Sounds.AttackReleased(this, Player);

        _meleeHitbox.Position = new(15*LookDirection,-16);
        _meleeHitbox.Monitoring = true;

        var slashScene = GD.Load<PackedScene>("res://scenes/effects/SlashEffect.tscn");
        if (slashScene != null)
        {
            var slash = slashScene.Instantiate<SlashEffect>();
            AddChild(slash);
            slash.GlobalPosition = GlobalPosition + new Vector2(12*LookDirection, -12);
        }

        var timer = GetTree().CreateTimer(0.2f);
        timer.Timeout += () =>
        {
            if (_meleeHitbox != null)
                _meleeHitbox.Monitoring = false;
        };
    }

    private void OnMeleeHit(Node2D body)
    {
        if (CurrentState == EnemyState.Attack && _attackAnimTimer > 0 && body is PlayerController player)
        {
            player.ReceiveHit(ContactDamage, this);
        }
    }
}
