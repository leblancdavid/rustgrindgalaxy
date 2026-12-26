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
    public bool IsWarden { get; private set; }
    private Vector2 _anchor;
    public bool BurstWarning => (IsGuardian || CurrentState == EnemyState.Attack) && (_isFiring || _burstTimer <= 0.55f);
    public int Sector { get; private set; }
    public bool IsCrown => IsWarden && Sector == Campaign.Last;
    private int _volley;
    public bool Enraged => IsWarden && CurrentHealth * 2 <= MaxHealth;
    public bool Engaged => IsGuardian && Player != null && Mathf.Abs(Player.Position.X - _anchor.X) <= 600;
    public bool PressWarning => _pressTime > 0;
    public Vector2 PressPoint { get; private set; }
    public float PressRadius => Enraged ? 74 : 57;
    public float PressProgress => 1 - _pressTime / .95f;
    private float _pressTime;
    private bool _introduced, _phaseTwo;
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
        if (!IsGuardian) { base.UpdateState(delta); return; }
        if (CurrentState == EnemyState.Stagger) SetState(EnemyState.Patrol);
        if (DistractionRemaining > 0) return;
        if (!Engaged || Player.IsDead) { _pressTime = 0; return; }
        if (!_introduced || Enraged && !_phaseTwo)
        {
            _introduced = true;
            _phaseTwo = Enraged;
            _burstTimer = 1.6f;
            GetNode<GameState>("/root/GameState").Sounds.Play(GameAudio.Cue.Alarm);
            if (Player.GetParent() is World world)
                world.HudLayer.Notify((IsWarden ? Campaign.Guardians[Sector] : "Sentinel") +
                    (Enraged ? "   /   Phase 2" : "   /   Incoming"), 1.35f);
        }
        if (_pressTime > 0)
        {
            _pressTime -= delta * AttackRate;
            if (_pressTime <= 0)
            {
                ReleaseArea(PressPoint,PressRadius);
                if (Mathf.Abs(Player.GlobalPosition.X - PressPoint.X) <= PressRadius &&
                    Mathf.Abs(Player.GlobalPosition.Y - PressPoint.Y) < 42)
                    Player.ReceiveImpact(1,this,false,true,false,Vector2.Down);
                GetNode<GameState>("/root/GameState").Sounds.Play(GameAudio.Cue.Break);
                _burstTimer = Enraged ? .95f : 1.35f;
            }
            return;
        }
        _time += delta;
        bool enraged = Enraged;
        float sweep = IsWarden && Sector == 2 ? 155 : 105;
        float lift = IsWarden && Sector == 1 ? 65 : 35;
        var point = _anchor + new Vector2(Mathf.Clamp(Player.Position.X-_anchor.X,-420,420) +
            sweep * Mathf.Sin(_time * 1.3f), lift * Mathf.Cos(_time * 2));
        Position = Position.MoveToward(point, delta * (enraged ? 165 : 115));
        _burstTimer -= delta * AttackRate;
        if (_burstTimer > 0 || Position.DistanceTo(Player.Position) > 330) return;
        int spread = IsWarden ? (enraged ? 2 : 1) : 0;
        _volley++;
        if (IsWarden && Sector == 0 && _volley % 2 == 0 && Player.GetParent() is World arena)
        {
            var tile = arena.ActiveLevel.TileGenerator.ActiveTiles[arena.SegmentIndex];
            float x = Player.Position.X;
            float y = tile.GetGroundYAt(x - tile.Position.X);
            if (y != -1)
            {
                PressPoint = new(x,tile.Position.Y+y);
                _pressTime = .95f;
                GetNode<GameState>("/root/GameState").Sounds.Play(GameAudio.Cue.Alarm);
                return;
            }
        }
        if (IsWarden && (IsCrown && CurrentHealth * 3 < MaxHealth || Sector == 3 && _volley % 2 == 0))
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
    internal override bool Telegraphing => BurstWarning;
    internal override void Interrupt(float seconds)
    {
        _pressTime = 0;
        _isFiring = false;
        _shotsFired = 0;
        _burstTimer = BurstCooldown;
        base.Interrupt(seconds);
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
        var rng = new RandomNumberGenerator();
        rng.Randomize();
        InitializeHoverVariance(rng, HoverAmplitude * 0.5f);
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
        var hoverOmega = HoverSpeed * 0.5f;
        Velocity = new Vector2(0f, hoverOmega * Mathf.Cos(_time * hoverOmega + _hoverPhase) * (HoverAmplitude * 0.5f * _hoverAmplitudeScale));
        MoveAndSlide();
        ClampAboveFloor(30f);
    }

    protected override void UpdateChaseState(float delta)
    {
        _time += delta;

        if (Player == null) return;

        var offsetX = Scale.X * CombatRange * -0.5f;
        var targetX = Player.GlobalPosition.X + offsetX;
        var targetY = Player.GlobalPosition.Y - 20.0f + _hoverYOffset
                      + Mathf.Sin(_time * HoverSpeed * 0.7f + _hoverPhase) * (HoverAmplitude * _hoverAmplitudeScale);

        var velX = (targetX - GlobalPosition.X) * 2.0f;
        var velY = (targetY - GlobalPosition.Y) * 1.5f;
        _desiredHorizontalVelocity = new Vector2(velX, velY);
        Velocity = new Vector2(velX, velY);
        MoveAndSlide();
        ClampAboveFloor(30f);

        FaceDirection(Player.GlobalPosition.X - GlobalPosition.X);

        var distance = GlobalPosition.DistanceTo(Player.GlobalPosition);
        if (distance <= CombatRange)
        {
            SetState(EnemyState.Attack);
        }
    }

    protected override void UpdateAttackState(float delta)
    {
        _time += delta;

        if (Player == null)
        {
            SetState(EnemyState.Patrol);
            return;
        }

        var strafeDir = Mathf.Sign(Player.GlobalPosition.X - GlobalPosition.X);
        Velocity = new Vector2(
            strafeDir * ChaseSpeed * 0.4f,
            HoverSpeed * Mathf.Cos(_time * HoverSpeed + _hoverPhase) * (HoverAmplitude * 0.3f * _hoverAmplitudeScale));
        MoveAndSlide();
        ClampAboveFloor(30f);

        FacePlayer();

        if (!_isFiring)
        {
            _burstTimer -= delta * AttackRate;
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

            if (_shotsFired >= BurstCount)
            {
                _isFiring = false;
                _burstTimer = BurstCooldown;
                _shotsFired = 0;

                SetState(EnemyState.Chase);
            }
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
        var dir = AimDirection(Player.GlobalPosition - GlobalPosition + randomOffset);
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
