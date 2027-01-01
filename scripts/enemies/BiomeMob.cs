using Godot;

public partial class BiomeMob : EnemyBase
{
    public MobSpecies Species { get; private set; } = MobRoster.CommonGround;
    public int Facing { get; private set; } = -1;
    public float WarningRadius => Species.Attack is MobAttack.Pulse or MobAttack.Mark ? Species.Speed : 22 * Species.Size;
    public Vector2 WarningCenter => Species.Attack == MobAttack.Mark ? _lock : GlobalPosition;
    public Vector2 AttackPath => Species.Attack switch
    {
        MobAttack.Snipe => _aim * (Species.Range + RangeBonus),
        MobAttack.Dive => _aim * Species.Speed * .68f,
        MobAttack.Ram => Vector2.Right * Facing * Species.Speed * .6f,
        MobAttack.RushShot => Vector2.Right * Facing * Species.Speed * .38f,
        _ => Vector2.Zero
    };
    public float Charge => Telegraphing ? Mathf.Clamp(1 - _windup / WarningDuration(Species.Windup), 0, 1) : 0;
    internal override bool Telegraphing => CurrentState == EnemyState.Attack && _windup > 0;
    internal bool FiresBurst => Species.Attack is MobAttack.Volley or MobAttack.Strafe;
    internal bool ShotsPending => _shots>0;
    private bool _air;
    private GrindRail _line;
    private float _along, _length;
    private int _direction = -1;
    public bool RailPatrol => _line!=null;
    public bool Grinding => RailPatrol && !_air;
    public LevelTile GuardedTile { get; private set; }
    internal Color PatrolAccent { get; private set; }
    public bool Transferring => _hopTo!=null;
    private GrindRail _hopTo;
    private Vector2 _hopStart, _hopNormal;
    private float _hop;
    internal Vector2 RailNormal { get; private set; } = Vector2.Up;
    internal const float RideHeight = 13;
    internal void GuardTransfer(GrindRail first)
    {
        GuardedTile = first.GetParent<LevelTile>();
        PatrolAccent = new(MissionRoute.Regions[(int)GuardedTile.Zone].Accent);
        SetLine(first);
        DetectionRange = .58f;
        _along = _length*.64f;
        if (_air) Position = first.StartPoint+new Vector2(118,-125);
        else
        {
            KnockbackResistance = 1;
            SlideLine(0);
        }
    }

    private void SetLine(GrindRail first)
    {
        _line = first;
        _length = 0;
        for (var part=first;part!=null;part=part.NextRail) _length += part.Length;
    }

    // Commit to a real landing after the attack. Never drag the center of
    // a live pulse or a locked shot along with the jump.
    private bool ChaseAcrossGap(float dt)
    {
        if (_hopTo==null)
        {
            if (Player==null || Player.IsDead || CurrentState is not (EnemyState.Chase or EnemyState.Patrol)) return false;
            var home = GuardedTile.CourseEntry.Landing;
            if (_line!=home && Player.Position.X<home.StartPoint.X-285)
                _hopTo = home;
            else if (_line.Landing!=null && (Player.ActiveRail?.Landing==_line.Landing && Player.RailRemaining<145 ||
                Player.GetParent() is World ride && ride.TransferTarget==_line.Landing))
                _hopTo = _line.Landing;
            else return false;
            _hop = 0;
            _hopStart = Position;
            _hopNormal = RailNormal;
            Facing = _hopTo==home ? -1 : 1;
        }
        _hop = Mathf.Min(1,_hop+dt*ChillSpeed/.68f);
        float arc = 4*_hop*(1-_hop);
        var previous = Position;
        var end = _hopTo.StartPoint+new Vector2(37,-RideHeight);
        Position = _hopStart.Lerp(end,_hop)+Vector2.Up*(arc*74);
        RailNormal = _hopNormal.Slerp(Vector2.Up,_hop).Rotated((.5f-_hop)*arc*Facing);
        Velocity = (Position-previous)/Mathf.Max(dt,.001f);
        if (_hop>=1)
        {
            SetLine(_hopTo);
            _hopTo = null;
            _along = 37;
            _direction = 1;
            SlideLine(0);
        }
        return true;
    }

    // Follow actual rail length through both joints. Do not let separation
    // steering, gravity or stagger drift a rival into the void.
    private void SlideLine(float dt)
    {
        var previous = Position;
        _along = Mathf.Clamp(_along+dt*ChillSpeed*_direction*Species.MoveSpeed*.81f*Pace,18,_length-18);
        if (_along<=18) _direction = 1;
        else if (_along>=_length-18) _direction = -1;
        float distance = _along;
        var rail = _line;
        while (distance>rail.Length && rail.NextRail!=null)
        {
            distance -= rail.Length;
            rail = rail.NextRail;
        }
        RailNormal = new(rail.Tangent.Y,-rail.Tangent.X);
        Position = rail.GetPointAtProgress(distance/rail.Length)+RailNormal*RideHeight;
        Velocity = dt>0 ? (Position-previous)/dt : Vector2.Zero;
    }
    internal bool IsFlyer => _air;
    internal bool Lunging => CurrentState == EnemyState.Attack && _motion > 0;
    internal float Recovery => Mathf.Clamp(_recovery/(Species.Recovery*CooldownScale),0,1);
    internal float BackflipTurn => !Lunging || Species.Attack!=MobAttack.Backflip ? 0
        : Mathf.SmoothStep(.02f,FlightTime*.87f,.62f-_motion);
    internal float Stance { get; private set; }
    internal bool Rooted => !_air && Species.Body is MobBody.Bloom or MobBody.Idol or MobBody.Sentry
        or MobBody.Fungus or MobBody.Crystal or MobBody.Cannon or MobBody.Mask;
    private Vector2 _home, _aim, _lock;
    private const float Gravity = 900;
    private float _windup, _recovery, _motion, _clock, _nextShot, _jumpSpeed, _launch;
    private float FlightTime => 2*_launch/Gravity;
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
        if (!Grinding && !Rooted && _motion <= 0) base.UpdateSteering(delta);
    }

    protected override void MoveStaggered(float dt)
    {
        // A hit stops the rival on a rail. In flight the board still has to
        // complete its jump while the stagger timer runs.
        if (!Grinding) base.MoveStaggered(dt);
        else if (Transferring) ChaseAcrossGap(dt);
        else Velocity = Vector2.Zero;
    }

    protected override void ExitState(EnemyState state)
    {
        // Interrupts and stagger cancel both the windup and any remaining burst.
        if (state != EnemyState.Attack) return;
        // An interrupted windup spends the stagger but no full post-attack
        // recovery. Reacquiring the rider always starts a fresh warning.
        _recovery = PatrolRank > 0 && _windup > 0 ? .36f : Species.Recovery * CooldownScale;
        _shots = 0;
        _motion = _windup = 0;
    }

    protected override void UpdateState(float dt)
    {
        _clock += dt;
        _recovery -= dt;
        if (Player == null || Player.IsDead)
        {
            if (CurrentState == EnemyState.Attack) SetState(EnemyState.Patrol);
        }
        if (!Grinding || CurrentState==EnemyState.Stagger || !ChaseAcrossGap(dt)) base.UpdateState(dt);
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
        if (Mathf.Abs(offset.X)>5) Facing = offset.X < 0 ? -1 : 1;
        // Commit projectiles at longer range. A short-range attack should
        // only start early if the rider is actually closing the distance.
        float bonus = RangeBonus;
        if (Species.Attack is MobAttack.Pulse or MobAttack.Rain or MobAttack.Ram or MobAttack.Pounce
            or MobAttack.Stomp or MobAttack.Backflip or MobAttack.Dive or MobAttack.RushShot)
            bonus = Mathf.Clamp(-Player.Velocity.X * Facing * .18f,0,bonus);
        if (_recovery <= 0 && offset.Length() <= Species.Range + bonus && (_air || Grinding || IsOnFloor()))
        {
            _windup = WarningDuration(Species.Windup);
            _aim = Species.Attack is MobAttack.Snipe or MobAttack.Dive or MobAttack.Fork or MobAttack.Fan
                or MobAttack.Recall or MobAttack.Sweep or MobAttack.Helix
                ? PatrolAim(offset,Species.Speed,_windup) : AimDirection(offset);
            _lock = GlobalPosition + offset;
            // Hold the same stance through the warning, release and follow-through,
            // even if the next movement decision arrives during the attack.
            Stance = Lane;
            if (Species.Attack is MobAttack.Pounce or MobAttack.Stomp or MobAttack.Backflip)
                _jumpSpeed = PlanJump(offset.X);
            Velocity = Vector2.Zero;
            SetState(EnemyState.Attack);
            return;
        }
        Move(dt, true);
    }

    // Choose the landing on commitment. The rider can still escape the arc
    // during the warning. Shorten a jump if its landing would be over a gap.
    private float PlanJump(float dx)
    {
        bool away = Species.Attack==MobAttack.Backflip;
        _launch = Species.Attack switch { MobAttack.Stomp => 220, MobAttack.Backflip => 226, _ => 265 };
        _launch *= 1+Stance*.075f;
        float side = away ? -Facing : Facing;
        float reach = (away ? 185 : Species.Speed)*FlightTime;
        float lead = Mathf.Clamp(Player!.Velocity.X*Facing*.19f,-32,36);
        float through = Species.Attack==MobAttack.Stomp ? 0 : Plan==Approach.Rush ? 42 : 18;
        float distance = away ? reach*(.88f+.12f*Stance) : Mathf.Clamp(Mathf.Abs(dx)+lead+through,36,reach);
        while (distance>0 && !EnemySteering.HasFloorAhead(this,Vector2.Right*side,distance,76))
            distance = Mathf.Max(0,distance-16);
        return side*distance/FlightTime;
    }

    private void Move(float dt, bool chasing)
    {
        if (Grinding)
        {
            SlideLine(dt);
            if (!chasing) Facing = _direction;
            return;
        }
        // Choose a destination and steer into it. A windup locks the position
        // and aim above; only patrol, pursuit and recovery can change course.
        float wave = Mathf.Sin(MotionPhase+_clock*(Species.Role==MobRole.Heavy ? 1.6f : 2.9f));
        float speed = Species.MoveSpeed*Pace;
        float dx = _home.X-GlobalPosition.X;
        float height = _home.Y+9*wave;
        if (chasing)
        {
            float spacing = Species.Attack switch
            {
                MobAttack.Rain => 0,
                MobAttack.Dive => 64,
                MobAttack.Pounce or MobAttack.Ram or MobAttack.Stomp => 38,
                MobAttack.RushShot or MobAttack.Backflip => 74,
                _ => Species.Range*.56f
            };
            float lead = Mathf.Clamp(Player!.Velocity.X*.16f,-39,39);
            if (_recovery>0)
            {
                // Recover outside the rider's path, close for a second pass,
                // or hold a firing distance. Runners change lanes more quickly.
                float closing = Mathf.Max(0,-lead*Facing);
                spacing += Plan switch
                {
                    Approach.Withdraw => 50+closing,
                    Approach.Check => 26+Lane*14,
                    Approach.Rush => -25,
                    _ => 9*wave
                };
                if (Plan==Approach.Check && Mathf.Abs(Target.X)<Species.Range) speed *= .36f;
            }
            else spacing = Mathf.Min(spacing,Species.Range*.42f);
            dx = Target.X+lead-Facing*spacing;
            if (_air)
            {
                float above = Species.Attack switch
                {
                    MobAttack.Rain => 108, MobAttack.Dive => 62, MobAttack.Strafe => 48, _ => 81
                };
                height = Mathf.Clamp(Player.GlobalPosition.Y-above+Lane*27+wave*12,_home.Y-58,_home.Y+52);
            }
        }
        else
        {
            if (Plan!=Approach.Check) dx += Lane*32;
            speed *= .45f;
            if (!Rooted && Mathf.Abs(dx)>8) Facing = Mathf.Sign(dx);
        }
        if (_air)
        {
            if (RailPatrol)
            {
                // Sweep across the landing, then climb back above its lip.
                // A dive or strafe can break formation until recovery.
                float x = _line.StartPoint.X;
                float patrol = chasing ? Player.Position.X+Player.Velocity.X*.26f : x+75+135*wave;
                dx = Mathf.Clamp(patrol,x-146,Mathf.Min(x+270,GuardedTile.GetTileRightX()-32))-GlobalPosition.X;
                height = _home.Y + (chasing ? 34 : 20)*wave;
            }
            float response = Species.Body switch { MobBody.Carrier or MobBody.Ray => 4, MobBody.Rotor => 12, _ => 7 };
            FlyToward(new(GlobalPosition.X+dx,height),speed,response,dt,38);
        }
        else
        {
            float acceleration = Species.Role switch
            {
                MobRole.Heavy => 180, MobRole.Runner or MobRole.PackRunner => 830, _ => 440
            };
            float vx = Rooted ? 0 : GroundSpeed(Mathf.Clamp(dx*3,-speed,speed),acceleration,dt);
            Velocity = new(vx,Velocity.Y+Gravity*dt);
            MoveAndSlide();
        }
        if (GlobalPosition.Y > _home.Y + 480) QueueFree();
    }

    protected override void UpdateAttackState(float dt)
    {
        if (_windup > 0)
        {
            _windup -= dt * WarningRate;
            if (_windup > 0) return;
            Release();
        }
        if (_motion > 0)
        {
            _motion -= dt;
            bool jumping = Species.Attack is MobAttack.Pounce or MobAttack.Backflip or MobAttack.Stomp;
            if (!_air) Velocity += Vector2.Down * Gravity * dt;
            MoveAndSlide();
            if (Species.Attack == MobAttack.Strafe) FireSequence(dt);
            bool diving = Species.Attack==MobAttack.Dive;
            if (_motion > 0 && !IsOnWall() && !((jumping || diving) && IsOnFloor())) return;
            if (diving) Velocity = new(Velocity.X*.36f,-63);
            else Velocity = _air || IsOnFloor() ? Vector2.Zero : new(0,Velocity.Y);
            if (Species.Attack == MobAttack.Stomp && IsOnFloor())
            {
                ReleaseArea(GlobalPosition,WarningRadius);
                Fire(new(1, -.09f));
                Fire(new(-1, -.09f));
            }
            if (Species.Attack == MobAttack.RushShot) Fire(PatrolAim(Target,Species.Speed));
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
                Fire(PatrolAim(Target,Species.Speed));
                _nextShot = Species.Attack == MobAttack.Strafe ? .22f : .15f;
                break;
        }
        _shots--;
    }

    private void Release()
    {
        if (Player?.GetParent() is World world) world.Sounds.AttackReleased(this, Player);
        switch (Species.Attack)
        {
            case MobAttack.Ram:
                Velocity = new(Facing * Species.Speed, 0);
                _motion = .6f;
                break;
            case MobAttack.Pounce or MobAttack.Backflip or MobAttack.Stomp:
                if (Species.Attack==MobAttack.Backflip) Fire(_aim);
                Velocity = new(_jumpSpeed,-_launch);
                _motion = Species.Attack switch { MobAttack.Stomp => .8f, MobAttack.Backflip => .62f, _ => .72f };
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
