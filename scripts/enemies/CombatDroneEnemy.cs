using Godot;

public partial class CombatDroneEnemy : EnemyBase
{
    [Export] public float HoverSpeed { get; set; } = 20.0f;
    [Export] public float BulletSpeed { get; set; } = 240.0f;
    [Export] public float BurstCooldown { get; set; } = 1.5f;
    [Export] public int BurstCount { get; set; } = 3;
    [Export] public float BurstSpacing { get; set; } = 0.15f;
    [Export] public float CombatRange { get; set; } = 320.0f;
    [Export] public float ChaseSpeed { get; set; } = 60.0f;
    [Export] public float RetreatRange { get; set; } = 40.0f;
    [Export] public float HoverAmplitude { get; set; } = 6.0f;

    private float _time;
    private float _burstTimer = 0.65f;
    public bool IsGuardian { get; private set; }
    internal LevelTile? ObjectiveDeck { get; set; }
    public bool IsTurret { get; internal set; }
    public bool IsBounty { get; internal set; }
    public bool IsWarden { get; private set; }
    private Vector2 _anchor;
    private float BurstLead => WarningDuration(.55f);
    public bool BurstWarning => (IsGuardian || CurrentState == EnemyState.Attack) && (_isFiring || _burstTimer <= BurstLead);
    // The same timer counts the gaps between shots. Stay charged through the volley.
    internal float BurstCharge => _isFiring ? 1 : Mathf.Clamp(1-_burstTimer/BurstLead,0,1);
    public int Sector { get; private set; }
    public bool IsCrown => IsWarden && Sector == Campaign.Last;
    internal bool FinalPhase => IsCrown && CurrentHealth * 3 < MaxHealth;
    private int _volley;
    public bool Enraged => IsWarden && CurrentHealth * 2 <= MaxHealth;
    private const float ArenaRadius = 600;
    private bool InRange(float radius) => IsGuardian && Player != null && Mathf.Abs(Player.Position.X - _anchor.X) <= radius;
    public bool Engaged => InRange(ArenaRadius);
    // A hit can push the rider across the attack boundary several times per
    // fight. Keep the camera, score and health bar steady through the beacon.
    internal bool ShowArena => CurrentHealth > 0 && InRange(ArenaRadius + (_introduced ? 180 : 0));
    public bool PressWarning => _pressTime > 0;
    public string PressAdvice { get; private set; } = "";
    internal Rect2[] StrikeZones { get; private set; } = [];
    public float PressProgress => 1 - _pressTime / .95f;
    internal int StrikePattern { get; private set; }
    private float _pressTime;
    private bool _introduced, _phaseTwo, _phaseThree;
    public void ConfigureBoss(bool warden, int tier, int sector = 0)
    {
        IsGuardian = true;
        IsWarden = warden;
        Sector = sector;
        _anchor = Position;
        MaxHealth = (warden ? 54 : 24) + tier * 4;
        KnockbackResistance = 1;
        Scale = Vector2.One * (warden ? 2 : 1.5f);
        BurstCooldown = warden ? 1.9f : 2.4f;
        _burstTimer = 1.6f;
        BulletSpeed = 170;
    }

    // Hold the arena and keep the telegraph running through chip damage.
    protected override void UpdateState(float delta)
    {
        if (IsTurret || IsBounty)
        {
            UpdateMarkedUnit(delta);
            return;
        }
        if (!IsGuardian) { base.UpdateState(delta); return; }
        if (CurrentState == EnemyState.Stagger) SetState(EnemyState.Patrol);
        if (DistractionRemaining > 0) return;
        if (!Engaged || Player.IsDead) { _pressTime = 0; return; }
        bool alarm = !_introduced || Enraged && !_phaseTwo;
        if (alarm)
        {
            _introduced = true;
            _phaseTwo = Enraged;
            _burstTimer = 1.6f;
            GetNode<GameState>("/root/GameState").Sounds.GuardianAlarm(this);
        }
        // Opening the Crown changes its silhouette and the next volley.
        // Keep any burst or press already in progress on its original timer.
        if (alarm || FinalPhase && !_phaseThree)
        {
            _phaseThree = FinalPhase;
            if (Player.GetParent() is World world)
                world.HudLayer.Notify((IsWarden ? Campaign.Guardians[Sector] : "Sentinel") +
                    (FinalPhase ? "   /   Phase 3" : Enraged ? "   /   Phase 2" : "   /   Incoming"), 1.35f);
        }
        if (_pressTime > 0)
        {
            _pressTime -= delta * AttackRate;
            if (_pressTime <= 0)
            {
                foreach (var zone in StrikeZones)
                {
                    ReleaseArea(new(zone.GetCenter().X,zone.End.Y),zone.Size.X/2);
                    if (zone.HasPoint(Player.GlobalPosition))
                        Player.ReceiveImpact(1,this,false,true,false,Vector2.Down);
                }
                GetNode<GameState>("/root/GameState").Sounds.Play(GameAudio.Cue.Press);
                _burstTimer = Enraged ? .95f : 1.35f;
            }
            return;
        }
        _time += delta;
        bool enraged = Enraged;
        float sweep = IsWarden && Sector == 2 ? 155 : 105;
        float lift = IsWarden && Sector == 1 ? 65 : 35;
        // Change the side and altitude of the next pass between volleys.
        // The Keeper remains stationary throughout a marked press.
        float lead = Mathf.Clamp(Player.Velocity.X*.18f,-45,45);
        float arc = Mathf.Sin(_time*1.3f+Sector*.8f);
        float lane = (_volley%2==0 ? 1 : -1)*.34f;
        var point = _anchor + new Vector2(Mathf.Clamp(Player.Position.X-_anchor.X+lead,-420,420) +
            sweep*(.74f*arc+lane),lift*(.74f*Mathf.Cos(_time*2)+.25f*Mathf.Sin(_time*.83f+Sector)));
        float speed = enraged ? 165 : 115;
        var desired = ((point-Position)*4).LimitLength(speed*(BurstWarning ? .76f : 1));
        Velocity = Velocity.Lerp(desired,1-Mathf.Exp(-7*delta));
        Position += Velocity*delta;
        _burstTimer -= delta * AttackRate;
        if (_burstTimer > 0 || Position.DistanceTo(Player.Position) > 330) return;
        int spread = IsWarden ? (enraged ? 2 : 1) : 0;
        _volley++;
        if (IsWarden && (Sector == 3 ? _volley%4 == 3 : _volley%2 == 0) && Player.GetParent() is World arena)
        {
            var tile = arena.ActiveLevel.TileGenerator.ActiveTiles[arena.SegmentIndex];
            float x = Player.Position.X;
            float y = tile.GetGroundYAt(x - tile.Position.X);
            if (y != -1)
            {
                MarkStrike(new(x,tile.Position.Y+y));
                _pressTime = .95f;
                Velocity = Vector2.Zero;
                return;
            }
        }
        if (IsWarden && (FinalPhase || Sector == 3 && _volley % 2 == 0))
        {
            float offset = (_volley % 2 == 0 ? .5f : 0) * Mathf.Tau / 12;
            for (int i = 0; i < 12; i++) FireBullet(i * Mathf.Tau / 12 + offset);
        }
        else if (IsWarden && Sector == 4)
        {
            for (int i = -2; i <= 2; i++) FireBullet((i + (_volley % 2 == 0 ? .5f : 0)) * .28f);
        }
        else if (IsWarden && Sector == 1)
        {
            FireBullet(-.18f);
            FireBullet(.18f);
            if (enraged) FireBullet();
        }
        else for (int i = -spread; i <= spread; i++) FireBullet(i * .33f);
        _burstTimer = enraged ? 1.4f : BurstCooldown;
    }

    private void MarkStrike(Vector2 floor)
    {
        // Freeze the pattern when the warning starts. Even if the phase changes
        // during the windup, the HUD and hit test use the same world rectangles.
        StrikePattern = IsCrown ? (_volley/2-1)%Campaign.Last : Sector;
        Rect2 Band(float offset, float halfWidth, float height, float bottom = 0) =>
            new(floor.X+offset-halfWidth,floor.Y-bottom-height,halfWidth*2,height+2);
        switch (StrikePattern)
        {
            case 1:
                PressAdvice = "STAY LOW";
                StrikeZones = [Band(0,190,175,Enraged ? 46 : 62)];
                break;
            case 2:
                PressAdvice = "HOLD CENTER";
                float reach = Enraged ? 96 : 78;
                StrikeZones = [Band(-133,reach,98),Band(133,reach,98)];
                break;
            case 3:
                PressAdvice = "LEAVE THE BEAM";
                StrikeZones = [Band(0,Enraged ? 78 : 60,256)];
                break;
            case 4:
                // The safe channel is toward the middle of the arena.
                float side = floor.X < _anchor.X ? 1 : -1;
                PressAdvice = side > 0 ? "MOVE RIGHT" : "MOVE LEFT";
                StrikeZones = [Band(-36*side,92,216),Band(199*side,55,216)];
                break;
            default:
                PressAdvice = "JUMP OR MOVE";
                StrikeZones = [Band(0,Enraged ? 74 : 57,42)];
                break;
        }
    }

    private void UpdateMarkedUnit(float dt)
    {
        if (Player == null || Player.IsDead) return;
        var offset = Player.Position-Position;
        if (offset.Length() > 440) { SetState(EnemyState.Patrol); return; }
        SetState(EnemyState.Attack);
        if (IsBounty)
        {
            // Keep the pursuit on the marked deck. Beyond its end a one-way
            // passage can leave the elite stranded inside a cliff or over a pit.
            float x = Mathf.Clamp(Player.Position.X+185,_anchor.X,_anchor.X+600);
            var tile = ObjectiveDeck!;
            float y = tile.GetGroundYAt(x-tile.Position.X);
            if (y == -1) y = tile.LeftGroundY;
            Position = Position.MoveToward(new(x,tile.Position.Y+y-86),dt*175);
        }
        else Position = _anchor;
        FaceDirection(offset.X);
        if ((_burstTimer -= dt*(_burstTimer <= BurstLead ? WarningRate : AttackRate)) <= 0)
        {
            FireBullet();
            _burstTimer = (IsBounty ? 1.7f : 1.15f) * CooldownScale;
        }
    }
    internal override bool Telegraphing => BurstWarning;
    internal override void Interrupt(float seconds)
    {
        _pressTime = 0;
        _burstTimer = BurstCooldown;
        base.Interrupt(seconds);
    }

    protected override void ExitState(EnemyState state)
    {
        if (state != EnemyState.Attack) return;
        // After a stagger or retreat, show a full warning before firing again.
        // If any rounds already left the pod, spend the usual cooldown.
        _burstTimer = _shotsFired>0 ? BurstCooldown * CooldownScale : Mathf.Max(_burstTimer,BurstLead);
        _isFiring = false;
        _shotsFired = 0;
    }
    private int _shotsFired;
    private bool _isFiring;
    private PackedScene? _bulletScene;
    private Polygon2D? _barrel;
    private Polygon2D? _visual;
    private Color _barrelBaseColor;
    private float _firePulseTimer;

    public override void _Ready()
    {
        base._Ready();
        if (!IsGuardian)
        {
            _anchor = Position;
            _time = MotionPhase;
            if (PatrolRank > 0) _burstTimer = BurstLead;
        }
        _bulletScene = GD.Load<PackedScene>("res://scenes/projectiles/BulletProjectile.tscn");
        _barrel = GetNodeOrNull<Polygon2D>("Barrel");
        _visual = GetNodeOrNull<Polygon2D>("Visual");
        if (_barrel != null)
            _barrelBaseColor = _barrel.Color;
    }

    public override void _Process(double delta)
    {
        if (CurrentState == EnemyState.Dead) return;
        base._Process(delta);

        if (_firePulseTimer > 0)
        {
            _firePulseTimer -= (float)delta;
            if (_barrel != null)
            {
                var t = 1.0f - (_firePulseTimer / 0.12f);
                var p = 1.0f - t;
                _barrel.Color = _barrelBaseColor.Lerp(new Color(1, 1, 0.6f), p);
                _barrel.Scale = new Vector2(1, 1) * (1.0f + p * 0.2f);
            }
        }
    }

    protected override void UpdatePatrolState(float delta)
    {
        _time += delta;
        var loop = new Vector2(17*Mathf.Cos(_time*1.5f),HoverAmplitude*Mathf.Sin(_time*HoverSpeed*.16f));
        FlyToward(_anchor+loop,ChaseSpeed*.44f,5,delta,30);
    }

    protected override void UpdateChaseState(float delta)
    {
        if (Player == null) return;
        Strafe(delta);

        var distance = GlobalPosition.DistanceTo(Player.GlobalPosition);
        if (distance > RetreatRange && distance <= CombatRange + RangeBonus)
        {
            SetState(EnemyState.Attack);
        }
    }

    private void Strafe(float dt)
    {
        _time += dt;
        var rider = Player!.GlobalPosition;
        float side = rider.X<GlobalPosition.X ? -1 : 1;
        float radius = CombatRange*(Plan switch { Approach.Withdraw => .7f, Approach.Rush => .33f, _ => .51f });
        float lift = 72+Lane*33+HoverAmplitude*Mathf.Sin(_time*HoverSpeed*.19f);
        float speed = CurrentState==EnemyState.Chase ? 2.3f*ChaseSpeed : ChaseSpeed*Pace;
        if (BurstWarning) speed *= .4f;
        var goal = new Vector2(rider.X-side*radius,Mathf.Clamp(rider.Y-lift,_anchor.Y-80,_anchor.Y+80));
        // A slow rider can kite a hunt target to a one-way drop. Keep the
        // strafing run on its home tile so the return trip stays reachable.
        if (ObjectiveDeck is { } deck)
        {
            goal.X = Mathf.Clamp(goal.X,_anchor.X-400,_anchor.X+400);
            goal.Y = deck.Position.Y + deck.GetGroundYAt(goal.X-deck.Position.X) - lift;
        }
        FlyToward(goal,speed,6,dt,30);
        FaceDirection(side);
    }

    protected override void UpdateAttackState(float delta)
    {
        if (Player == null)
        {
            SetState(EnemyState.Patrol);
            return;
        }

        Strafe(delta);

        if (!_isFiring)
        {
            _burstTimer -= delta * (_burstTimer <= BurstLead ? WarningRate : AttackRate);
            if (_burstTimer <= 0)
            {
                _isFiring = true;
                _shotsFired = 0;
            }
        }
        else
        {
            _burstTimer -= delta * AttackRate;
            if (_burstTimer <= 0 && _shotsFired < BurstCount)
            {
                FireBullet();
                _shotsFired++;
                _burstTimer = BurstSpacing;
            }

            if (_shotsFired >= BurstCount) SetState(EnemyState.Chase);
        }

        var distance = GlobalPosition.DistanceTo(Player.GlobalPosition);
        if (distance <= RetreatRange)
        {
            SetState(EnemyState.Chase);
        }
    }

    protected override void CheckTransitions()
    {
        if (Player == null || Player.IsDead) return;

        var distance = GlobalPosition.DistanceTo(Player.GlobalPosition);

        switch (CurrentState)
        {
            case EnemyState.Patrol:
                if (DetectionRange > 0 && distance <= AggroDistance)
                    SetState(EnemyState.Chase);
                break;
            case EnemyState.Chase:
                if (distance > AggroDistance * 1.5f)
                    SetState(EnemyState.Patrol);
                break;
            case EnemyState.Attack:
                if (distance > CombatRange * 1.5f)
                    SetState(EnemyState.Chase);
                break;
        }
    }

    private void FireBullet(float angle = 0)
    {
        if (_bulletScene == null || Player == null) return;

        var randomOffset = new Vector2(
            (float)GD.RandRange(-0.1f, 0.1f),
            (float)GD.RandRange(-0.1f, 0.1f)
        );

        var bullet = _bulletScene.Instantiate<BulletProjectile>();
        GetParent().AddChild(bullet);
        var target = PatrolRank > 0 ? Player.HullCenter : Player.GlobalPosition;
        var dir = PatrolAim(target - GlobalPosition + randomOffset,BulletSpeed);
        bullet.Shooter = this;
        bullet.Initialize(GlobalPosition, dir.Rotated(angle), BulletSpeed, ContactDamage);

        _firePulseTimer = 0.12f;
        if (Player.GetParent() is World) return;
        var flash = new MuzzleFlash();
        AddChild(flash);
        var aim = dir.Rotated(angle);
        flash.GlobalPosition = GlobalPosition + aim * 12;
        flash.GlobalRotation = aim.Angle();
    }

    protected override bool IsHoverMover() => true;
    protected override float GetSeparationRadius() => 16.0f;
    protected override float GetSeparationStrength() => 35.0f;
}
