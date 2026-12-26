using Godot;

public partial class BiomeMob : EnemyBase
{
    public MobSpecies Species { get; private set; } = MobRoster.CommonGround;
    public int Facing { get; private set; } = -1;
    public float WarningRadius => Species.Attack is MobAttack.Pulse or MobAttack.Mark ? Species.Speed : 22 * Species.Size;
    public Vector2 WarningCenter => Species.Attack == MobAttack.Mark ? _lock : GlobalPosition;
    public Vector2 AttackPath => Species.Attack switch
    {
        MobAttack.Snipe => _aim * Species.Range,
        MobAttack.Dive => _aim * Species.Speed * .68f,
        MobAttack.Ram => Vector2.Right * Facing * Species.Speed * .6f,
        MobAttack.RushShot => Vector2.Right * Facing * Species.Speed * .38f,
        _ => Vector2.Zero
    };
    public float Charge => Telegraphing ? Mathf.Clamp(1 - _windup / Species.Windup, 0, 1) : 0;
    internal override bool Telegraphing => CurrentState == EnemyState.Attack && _windup > 0;
    private bool _air;
    internal bool IsFlyer => _air;
    internal bool Lunging => CurrentState == EnemyState.Attack && _motion > 0;
    private bool Rooted => !_air && Species.Body is MobBody.Bloom or MobBody.Idol or MobBody.Sentry
        or MobBody.Fungus or MobBody.Crystal or MobBody.Cannon or MobBody.Mask;
    private Vector2 _home, _aim, _lock;
    private float _windup, _recovery, _motion, _clock, _nextShot;
    private int _shots;
    private PackedScene _bullet = null!;

    public void Configure(MobSpecies species, bool air, int power = 0)
    {
        Species = species;
        Name = species.Name;
        _air = air;
        KnockbackResistance = Rooted ? 1 : species.Role == MobRole.Heavy ? .8f : .15f;
        int baseHp = species.Role switch
        {
            MobRole.Heavy => 90, MobRole.Runner => 18, MobRole.Swarm or MobRole.PackRunner => 6, _ => air ? 20 : 40
        };
        MaxHealth = power > 0 ? Mathf.Max(1, Mathf.RoundToInt(baseHp * power / 100f))
            : species.Role switch { MobRole.Heavy => 5, MobRole.Runner or MobRole.Swarm or MobRole.PackRunner => 1, _ => 2 };
        if (species.Size != 1)
        {
            var shape = new RectangleShape2D { Size = new Vector2(24, 22) * species.Size };
            GetNode<CollisionShape2D>("CollisionShape2D").Shape = shape;
            GetNode<CollisionShape2D>("HurtArea/CollisionShape2D").Shape = shape;
        }
    }

    public override void _Ready()
    {
        base._Ready();
        FacingNode!.Scale = Vector2.One * Species.Size;
        _home = GlobalPosition;
        _bullet = GD.Load<PackedScene>("res://scenes/projectiles/BulletProjectile.tscn");
        var colors = RobotColors ?? RobotPaint.Native(Species);
        MobShapes.Build(Species, (center, size, coat, tilt, _) =>
        {
            float x = size.X / 2, y = size.Y / 2;
            FacingNode!.AddChild(new Polygon2D
            {
                Position = new(center.X, -center.Y), Rotation = -tilt, Color = colors.Resolve(coat),
                Polygon = new Vector2[] { new(-x,-y), new(x,-y), new(x,y), new(-x,y) }
            });
        });
    }

    protected override bool IsHoverMover() => _air;
    protected override void UpdateSteering(float delta)
    {
        if (!Rooted && _motion <= 0) base.UpdateSteering(delta);
    }

    protected override void ExitState(EnemyState state)
    {
        // Interrupts and stagger cancel both the windup and any remaining burst.
        if (state != EnemyState.Attack) return;
        _shots = 0;
        _motion = _windup = 0;
        _recovery = Species.Recovery;
    }

    protected override void UpdateState(float dt)
    {
        _clock += dt;
        _recovery -= dt;
        if (Player == null || Player.IsDead)
        {
            if (CurrentState == EnemyState.Attack) SetState(EnemyState.Patrol);
        }
        base.UpdateState(dt);
        FaceDirection(Facing);
        FacingNode!.Modulate = IsHurtFlashing ? Colors.Red : Colors.White.Lerp(Colors.OrangeRed, Charge);
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (!Telegraphing) return;
        DrawArc(ToLocal(WarningCenter), WarningRadius, 0, Mathf.Tau, 40, Colors.OrangeRed, 1 + Charge * 2);
        if (AttackPath != Vector2.Zero) DrawLine(Vector2.Zero, AttackPath, Colors.OrangeRed, 1 + Charge);
    }

    private Vector2 Target => Player!.GlobalPosition + Vector2.Up * 10 - GlobalPosition;

    protected override void UpdatePatrolState(float dt) => Move(dt, false);
    protected override void UpdateAlertState(float dt)
    {
        // The default alert threshold is shorter than the sniper's firing range.
        if (Player != null && !Player.IsDead && Target.Length() <= AggroDistance)
            SetState(EnemyState.Chase);
        else SetState(EnemyState.Patrol);
    }
    protected override void UpdateChaseState(float dt)
    {
        if (Player == null || Player.IsDead) { SetState(EnemyState.Patrol); return; }
        var offset = Target;
        Facing = offset.X < 0 ? -1 : 1;
        if (_recovery <= 0 && offset.Length() <= Species.Range && (_air || IsOnFloor()))
        {
            _aim = AimDirection(offset);
            _lock = GlobalPosition + offset;
            _windup = Species.Windup;
            Velocity = Vector2.Zero;
            SetState(EnemyState.Attack);
            return;
        }
        Move(dt, true);
    }

    private void Move(float dt, bool chasing)
    {
        float dx = _home.X - GlobalPosition.X;
        if (chasing)
        {
            float spacing = Species.Attack == MobAttack.Rain ? 0 : _air ? 118 : 48;
            dx = Target.X - Facing * spacing;
        }
        float vx = Rooted ? 0 : Mathf.Clamp(dx * 2, -Species.MoveSpeed, Species.MoveSpeed);
        _desiredHorizontalVelocity = new(vx, 0);
        if (_air)
        {
            float height = _home.Y + 9 * Mathf.Sin(_clock * 3);
            Velocity = new(vx, Mathf.Clamp((height - GlobalPosition.Y) * 4, -155, 155));
        }
        else Velocity = new(vx, Velocity.Y + 900 * dt);
        MoveAndSlide();
        if (_air) ClampAboveFloor(38);
        if (GlobalPosition.Y > _home.Y + 480) QueueFree();
    }

    protected override void UpdateAttackState(float dt)
    {
        if (_windup > 0)
        {
            _windup -= dt * AttackRate;
            if (_windup > 0) return;
            Release();
        }
        if (_motion > 0)
        {
            _motion -= dt;
            bool jumping = Species.Attack is MobAttack.Pounce or MobAttack.Backflip or MobAttack.Stomp;
            if (jumping) Velocity += Vector2.Down * 900 * dt;
            MoveAndSlide();
            if (Species.Attack == MobAttack.Strafe) FireSequence(dt);
            if (_motion > 0 && !IsOnWall() && !(jumping && IsOnFloor())) return;
            Velocity = Vector2.Zero;
            if (Species.Attack == MobAttack.Stomp && IsOnFloor())
            {
                ReleaseArea(GlobalPosition,WarningRadius);
                Fire(new(1, -.09f));
                Fire(new(-1, -.09f));
            }
            if (Species.Attack == MobAttack.RushShot) Fire(AimDirection(Target));
        }
        if (_shots > 0)
        {
            FireSequence(dt);
            if (_shots > 0) return;
        }
        SetState(EnemyState.Chase);
    }

    private void FireSequence(float dt)
    {
        if (_shots <= 0 || (_nextShot -= dt) > 0) return;
        switch (Species.Attack)
        {
            case MobAttack.Sweep:
                Fire(_aim.Rotated((_shots - 3) * .24f * Facing));
                _nextShot = .1f;
                break;
            case MobAttack.Spiral:
                var axis = _aim.Rotated((4 - _shots) * Mathf.Pi / 4);
                Fire(axis);
                Fire(-axis);
                _nextShot = .14f;
                break;
            default:
                Fire(AimDirection(Target));
                _nextShot = Species.Attack == MobAttack.Strafe ? .22f : .15f;
                break;
        }
        _shots--;
    }

    private void Release()
    {
        switch (Species.Attack)
        {
            case MobAttack.Ram:
                Velocity = new(Facing * Species.Speed, 0);
                _motion = .6f;
                break;
            case MobAttack.Pounce:
                Velocity = new(Facing * Species.Speed, -265);
                _motion = .72f;
                break;
            case MobAttack.Dive:
                Velocity = _aim * Species.Speed;
                _motion = .68f;
                break;
            case MobAttack.Pulse:
                ReleaseArea(GlobalPosition,WarningRadius);
                if (Target.Length() <= WarningRadius) Player!.ReceiveHit(ContactDamage, this, hazard: true);
                break;
            case MobAttack.Volley:
            case MobAttack.Sweep:
            case MobAttack.Spiral:
            case MobAttack.Strafe:
                if (Species.Attack == MobAttack.Strafe)
                {
                    Velocity = new(Facing * Species.Speed, 0);
                    _motion = .65f;
                }
                _shots = Species.Attack switch { MobAttack.Sweep => 5, MobAttack.Spiral => 4, _ => 3 };
                _nextShot = 0;
                break;
            case MobAttack.Mortar:
                // Pick the launch velocity that lands at the original lock after one arc.
                const float gravity = 780;
                float flight = Mathf.Clamp((_lock - GlobalPosition).Length() / Species.Speed, .65f, 1.15f);
                var launch = (_lock - GlobalPosition) / flight + Vector2.Up * (gravity * flight / 2);
                Fire(launch, launch.Length()).ArcGravity = gravity;
                break;
            case MobAttack.Mark:
                ReleaseArea(_lock,WarningRadius);
                if ((GlobalPosition + Target).DistanceTo(_lock) <= WarningRadius)
                    Player!.ReceiveImpact(ContactDamage,this,false,false,true,_lock.DirectionTo(Player.RiderCenter));
                break;
            case MobAttack.Recall:
                var blade = Fire(_aim);
                blade.ReverseAfter = .85f;
                blade.MaxLifetime = 1.75f;
                break;
            case MobAttack.Seeker:
                Fire(_aim).SeekTarget = Player;
                break;
            case MobAttack.Helix:
                Fire(_aim).Weave = 17;
                Fire(_aim).Weave = -17;
                break;
            case MobAttack.Backflip:
                Fire(_aim);
                Velocity = new(-Facing * 185, -226);
                _motion = .62f;
                break;
            case MobAttack.Stomp:
                Velocity = new(Facing * Species.Speed, -220);
                _motion = .8f;
                break;
            case MobAttack.RushShot:
                Velocity = new(Facing * Species.Speed, 0);
                _motion = .38f;
                break;
            case MobAttack.Snipe:
                Fire(_aim);
                break;
            case MobAttack.Fork:
                Fire(_aim.Rotated(-.18f));
                Fire(_aim.Rotated(.18f));
                break;
            case MobAttack.Fan:
                for (int i = -1; i <= 1; i++) Fire(_aim.Rotated(i * .37f));
                break;
            case MobAttack.Rain:
                for (int i = -2; i <= 2; i++) Fire(Vector2.Down.Rotated(i * .39f));
                break;
            case MobAttack.Nova:
                int count = _air ? 10 : 6;
                for (int i = 0; i < count; i++)
                    Fire(Vector2.Right.Rotated(-i * (_air ? Mathf.Tau / count : Mathf.Pi / (count - 1))));
                break;
        }
    }

    private BulletProjectile Fire(Vector2 direction, float? speed = null)
    {
        var shot = _bullet.Instantiate<BulletProjectile>();
        shot.Shooter = this;
        shot.CollisionMask |= 1;
        GetParent().AddChild(shot);
        shot.Initialize(GlobalPosition, direction, speed ?? Species.Speed, ContactDamage);
        return shot;
    }
}
