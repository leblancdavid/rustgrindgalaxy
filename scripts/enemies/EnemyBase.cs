using Godot;
using System;

public enum EnemyState
{
    Idle,
    Patrol,
    Alert,
    Chase,
    Attack,
    Stagger,
    Dead,
}

public abstract partial class EnemyBase : CharacterBody2D
{
    internal RobotPaint? RobotColors { get; set; }
    internal event Action<EnemyBase,Vector2,float> AreaReleased;
    protected void ReleaseArea(Vector2 center, float radius) => AreaReleased?.Invoke(this,center,radius);
    private const float ScreenReference = 640f;

    [Export] public int MaxHealth = 2;
    [Export] public int ContactDamage = 1;
    [Export] public float DetectionRange = 1.5f;
    [Export] public float KnockbackResistance = 0.0f;
    [Export] public float GravityScale = 1.0f;

    [Export] public float SeparationRadius = 22.0f;
    [Export] public float SeparationStrength = 80.0f;
    [Export] public float StuckToleranceSeconds = 0.35f;
    [Export] public float StepUpImpulse = -260.0f;
    [Export] public float StepUpProbeDistance = 14.0f;
    [Export] public float StuckActionCooldown = 0.5f;
    [Export] public float StuckRetryDelay = 0.25f;

    protected float AggroDistance => ScreenReference * DetectionRange * (Player?.ThreatReduced == true ? 0.5f : 1f)
        * (1 + (Player?.Stats["detection_range"] ?? 0));
    protected int PatrolRank { get; private set; }
    internal float PatrolDamage => 1 + .03f * PatrolRank;
    protected float CooldownScale => PatrolRank == 0 ? 1 : .90f - .06f * PatrolRank;
    protected float RangeBonus => PatrolRank == 0 ? 0 : 18 + 11 * PatrolRank;
    protected float ChaseDistance => AggroDistance * (PatrolRank == 0 ? .7f : 1);
    // Keep quick lunges readable. Player windup debuffs still stretch the full tell.
    protected float WarningDuration(float seconds) => PatrolRank == 0 ? seconds :
        Mathf.Clamp(seconds * (.93f - .028f * PatrolRank),Mathf.Min(.28f,seconds),seconds);

    // Called once, after species and contract HP are known, before _Ready.
    // Keep small packs vulnerable to chaining and heavy chassis slow to kill.
    internal void ConfigurePatrol(int rank)
    {
        if (rank == 0) return;
        PatrolRank = rank;
        DetectionRange += RangeBonus / ScreenReference;
        float armor = this switch
        {
            BiomeMob { Species.Role: MobRole.Swarm or MobRole.PackRunner } => 0,
            BiomeMob { Species.Role: MobRole.Heavy } => .035f,
            BiomeMob { Species.Role: MobRole.Runner } => .11f,
            CombatDroneEnemy { IsBounty:true } or CombatDroneEnemy { IsTurret:true } => .07f,
            BiomeMob { IsFlyer:true } or DroneEnemy or CombatDroneEnemy => .18f,
            _ => .09f
        };
        MaxHealth = Mathf.RoundToInt(MaxHealth * (1 + armor * rank));
    }
    internal float DamageRemainder;
    internal float Tagged, LockRemaining, Curse, Dread, Infected, SporePower;
    internal ModuleType SporeFamily, JudgmentFamily;
    private ModuleType _acidFamily;
    private float _staggerSeconds = .4f;
    internal float Marked => Mathf.Max(LockRemaining, _judgmentRemaining);
    private float _judgmentRemaining;
    internal float Judgment { get; private set; }
    private float _acidPower;
    private string? _acidSource;
    internal float CurseStrength, DreadStrength;
    internal float WindupSlow;
    protected float AttackRate => 1 - WindupSlow;
    protected float WarningRate => AttackRate / (1 + (Player?.Stats["enemy_windup"] ?? 0));
    internal float BulletSpeedScale => this is CombatDroneEnemy { IsGuardian:true } ? 1 : 1 + (Player?.Stats["bullet_speed"] ?? 0);
    internal void Thaw() => SlowRemaining = 0;
    public bool AirTarget => this is not BiomeMob { Grinding:true } && (IsHoverMover() || !IsOnFloor());
    public float SlowRemaining { get; private set; }
    protected float ChillSpeed => SlowRemaining>0 ? .6f : 1;
    public float WeaknessRemaining { get; private set; }
    public float DistractionRemaining { get; private set; }
    public int AcidTicks { get; private set; }
    private float _acidTimer;
    public void Chill(float seconds) => SlowRemaining = Mathf.Max(SlowRemaining, seconds);
    public void Weaken(float seconds) => WeaknessRemaining = Mathf.Max(WeaknessRemaining, seconds);
    public void Distract(float seconds) => DistractionRemaining = Mathf.Max(DistractionRemaining, seconds);
    internal virtual bool Telegraphing => CurrentState == EnemyState.Attack;
    internal virtual void Interrupt(float seconds)
    {
        Distract(seconds);
        if (CurrentState == EnemyState.Attack) SetState(EnemyState.Chase);
    }
    // Target Lock also counts as a mark, but can't keep a detonation alive.
    internal void ApplyJudgment(float power, float duration, ModuleType family = default)
    {
        if (power < Judgment) return;
        Judgment = power;
        JudgmentFamily = family;
        _judgmentRemaining = duration;
    }

    internal float ConsumeJudgment()
    {
        float damage = Judgment;
        Judgment = _judgmentRemaining = 0;
        return damage;
    }

    private float _acidInterval;
    public void Corrode(int ticks, float interval = .35f) => ApplyCorrosion(null, 1, ticks, interval);

    internal void ApplyCorrosion(string? source, float power, int ticks, float interval = 1f / 3, ModuleType family = default)
    {
        // Repeats and secondary infections share one timer. A weaker application
        // cannot replace or extend a stronger dose, or take its damage credit.
        if (AcidTicks > 0 && (power < _acidPower || power == _acidPower && ticks <= AcidTicks)) return;
        if (AcidTicks == 0) _acidTimer = interval;
        _acidPower = power;
        _acidSource = source;
        _acidFamily = family;
        _acidInterval = interval;
        AcidTicks = ticks;
    }

    protected Vector2 AimDirection(Vector2 offset)
    {
        var aim = offset.Normalized();
        return Player?.ThreatReduced == true ? aim.Rotated(GD.Randf() < 0.5f ? -0.35f : 0.35f) : aim;
    }

    // Lead along the track only. Sample once at commitment: a jump, brake or
    // reversal after the warning can still dodge the original line.
    protected Vector2 PatrolAim(Vector2 offset, float speed, float warning = 0)
    {
        if (PatrolRank > 0 && Player is { ThreatReduced:false } rider)
        {
            float vx = rider.Velocity.X;
            var atRelease = offset + Vector2.Right * (vx * warning);
            float closing = Mathf.Max(0,-vx * atRelease.Normalized().X);
            float seconds = warning + atRelease.Length() / (speed + closing);
            offset.X += Mathf.Clamp(vx * seconds * (.66f + .05f * PatrolRank),-176,176);
        }
        return AimDirection(offset);
    }

    public int CurrentHealth { get; private set; }
    public EnemyState CurrentState { get; private set; } = EnemyState.Patrol;

    protected PlayerController? Player { get; private set; }
    protected Node2D? VisualContainer { get; private set; }
    protected Node2D? FacingNode { get; private set; }
    protected float HurtFlashTimer;
    internal float Recoil => HurtFlashTimer / .15f;
    protected bool IsHurtFlashing => HurtFlashTimer > 0.0f;
    private Vector2 _collisionCenter, _collisionHalfSize;
    private float _collisionRadius;

    private Area2D? _hurtArea;
    private float _stateTimer;
    private bool _pendingDie;
    protected Vector2 _desiredHorizontalVelocity;
    private ProgressWatchdog _progress;
    private float _lastPositionX;
    private float _stuckCooldownRemaining;
    protected float _hoverPhase;
    protected float _hoverAmplitudeScale = 1.0f;
    protected float _hoverYOffset;

    public override void _Ready()
    {
        CurrentHealth = MaxHealth;
        Player = GetTree().GetFirstNodeInGroup("player") as PlayerController;
        AddToGroup("mobs");
        VisualContainer = GetNodeOrNull<Node2D>("VisualContainer");
        FacingNode = VisualContainer?.GetNodeOrNull<Node2D>("Sprite");
        _hurtArea = GetNodeOrNull<Area2D>("HurtArea");
        FloorSnapLength = 20.0f;
        FloorMaxAngle = Mathf.DegToRad(65f);
        if (GetNodeOrNull<CollisionShape2D>("CollisionShape2D") is { } body)
        {
            _collisionCenter = body.Position;
            if (body.Shape is RectangleShape2D box) _collisionHalfSize = box.Size*.5f;
            if (body.Shape is CircleShape2D circle) _collisionRadius = circle.Radius;
        }
        InitializeMovement();
        if (_hurtArea != null)
        {
            _hurtArea.BodyEntered += OnHurtAreaBodyEntered;
        }
        _progress = new ProgressWatchdog(StuckToleranceSeconds, 0.3f);
        _lastPositionX = GlobalPosition.X;
        DetectionRange = Mathf.Max(DetectionRange, 0.5f);
        SetupState(EnemyState.Patrol);
    }

    public override void _Process(double delta)
    {
        var dt = (float)delta;
        HurtFlashTimer = Mathf.Max(0.0f, HurtFlashTimer - dt);

        if (CurrentState == EnemyState.Dead)
            return;

        WeaknessRemaining = Mathf.Max(0, WeaknessRemaining - dt);
        Tagged -= dt;
        LockRemaining -= dt;
        if (Judgment > 0 && (_judgmentRemaining -= dt) <= 0) ConsumeJudgment();
        Curse -= dt;
        Dread -= dt;
        Infected -= dt;
        SlowRemaining = Mathf.Max(0, SlowRemaining - dt);
        DistractionRemaining = Mathf.Max(0, DistractionRemaining - dt);
        if (AcidTicks > 0 && (_acidTimer -= dt) <= 0)
        {
            AcidTicks--;
            _acidTimer += _acidInterval;
            Player?.HitMob(this, _acidPower > 0 ? _acidPower : 1, MineralType.Verdant, true, ability: _acidSource, family:_acidFamily);
            if (AcidTicks == 0) { _acidPower = 0; _acidSource = null; }
            if (CurrentHealth <= 0) return;
        }
        UpdateHurtFlash(dt);
        if (DistractionRemaining > 0 && CurrentState != EnemyState.Stagger) return;
        if ((_planTime -= dt) <= 0) ChooseApproach();
        var before = GlobalPosition;
        UpdateState(dt);
        WindupSlow = 0;
        // Rail riders advance along a fixed path. Interpolating their position
        // here would pull them off a bend without slowing their actual progress.
        if (SlowRemaining>0 && this is not BiomeMob { Grinding:true })
            GlobalPosition = before.Lerp(GlobalPosition,ChillSpeed);
    }

    public void TakeDamage(int amount, Node2D? damageSource = null) =>
        ReceiveBlow(amount,damageSource?.GlobalPosition.DirectionTo(GlobalPosition) ?? Vector2.Zero,false);

    internal virtual void ReceiveBlow(int amount, Vector2 incoming, bool periodic)
    {
        if (amount <= 0 || CurrentHealth <= 0)
            return;

        int loss = amount + (WeaknessRemaining > 0 ? 1 : 0);
        CurrentHealth = Mathf.Max(0, CurrentHealth - loss);
        HurtFlashTimer = 0.15f;

        if (CurrentHealth <= 0)
        {
            Die();
            return;
        }

        // A burning or corroding heavy can still finish a warned attack.
        if (periodic && PatrolRank > 0 && this is BiomeMob { Species.Role: MobRole.Heavy }) return;
        if (CurrentState != EnemyState.Stagger)
        {
            FallDirection = 0;
            _staggerSeconds = .4f * (1 + (periodic ? 0 : Player?.Stats["stagger_duration"] ?? 0));
        }
        ApplyKnockback(incoming.Normalized(), (float)loss/MaxHealth, periodic);
        SetState(EnemyState.Stagger);
    }

    protected virtual void Die()
    {
        if (_pendingDie)
            return;
        _pendingDie = true;
        if (CurrentHealth <= 0) Player?.GetParentOrNull<World>()?.EnemyDefeated(this);
        SetState(EnemyState.Dead);

        var explosion = GD.Load<PackedScene>("res://scenes/effects/ExplosionEffect.tscn");
        if (explosion != null)
        {
            explosion.Instantiate<ExplosionEffect>().SpawnFrom(this);
        }

        QueueFree();
    }

    protected virtual void SetState(EnemyState newState)
    {
        if (CurrentState == newState)
            return;
        ExitState(CurrentState);
        CurrentState = newState;
        SetupState(newState);
    }

    protected virtual void SetupState(EnemyState state)
    {
        _stateTimer = 0.0f;
        switch (state)
        {
            case EnemyState.Dead:
                Velocity = Vector2.Zero;
                break;
        }
    }

    protected virtual void ExitState(EnemyState state) { }

    private void UpdateGroundRotation(float delta)
    {
        if (VisualContainer == null) return;

        var lerpFactor = Mathf.Clamp(20f * delta, 0f, 1f);

        if (IsOnFloor())
        {
            var floorNormal = GetFloorNormal();
            var tangent = new Vector2(floorNormal.Y, -floorNormal.X).Normalized();
            if (tangent.X < 0f) tangent = -tangent;
            var targetAngle = tangent.Angle();

            // Match mid prop formula: baseSink + slope * halfWidth
            var slope = Mathf.Abs(floorNormal.X) / Mathf.Max(Mathf.Abs(floorNormal.Y), 0.01f);
            var targetOffset = 5f + slope * _collisionHalfSize.X;
            VisualContainer.Position = new Vector2(0f, Mathf.Lerp(VisualContainer.Position.Y, targetOffset, lerpFactor));
            VisualContainer.Rotation = Mathf.LerpAngle(VisualContainer.Rotation, targetAngle, lerpFactor);
        }
        else
        {
            VisualContainer.Position = new Vector2(0f, Mathf.Lerp(VisualContainer.Position.Y, 0f, lerpFactor));
            VisualContainer.Rotation = Mathf.LerpAngle(VisualContainer.Rotation, 0f, lerpFactor);
        }
    }

    // The upright box rests on its uphill corner. Project its center onto
    // that plane so the tilted model and ground attacks use the same foot.
    internal (Vector2 Foot, Vector2 Normal, float Height) GroundContact()
    {
        if (this is BiomeMob { Grinding:true } rival)
            return (GlobalPosition-rival.RailNormal*BiomeMob.RideHeight,rival.RailNormal,BiomeMob.RideHeight);
        var normal = AirTarget ? Vector2.Up : GetFloorNormal();
        float distance = normal.Abs().Dot(_collisionHalfSize) + _collisionRadius;
        return (GlobalPosition + _collisionCenter - normal*distance, normal,
            _collisionCenter.Y + _collisionHalfSize.Y + _collisionRadius);
    }

    protected void ApplyRampAdhesion(ref Vector2 velocity, float delta)
    {
        if (!IsOnFloor()) return;
        var floorNormal = GetFloorNormal();
        var floorTangent = new Vector2(floorNormal.Y, -floorNormal.X).Normalized();
        if (floorTangent.X < 0f) floorTangent = -floorTangent;
        var tangentSpeed = Mathf.Abs(velocity.Dot(floorTangent));
        var steepness = Mathf.Abs(floorTangent.Dot(Vector2.Down));
        velocity.Y += -floorNormal.Y * tangentSpeed * steepness * 3.0f * delta;
    }

    protected virtual void UpdateState(float delta)
    {
        _stateTimer += delta;
        UpdateGroundRotation(delta);

        _desiredHorizontalVelocity = Vector2.Zero;

        switch (CurrentState)
        {
            case EnemyState.Stagger:
                UpdateStaggerState(delta);
                break;
            case EnemyState.Patrol:
                UpdatePatrolState(delta);
                break;
            case EnemyState.Alert:
                UpdateAlertState(delta);
                break;
            case EnemyState.Chase:
                UpdateChaseState(delta);
                break;
            case EnemyState.Attack:
                UpdateAttackState(delta);
                break;
        }

        CheckTransitions();
        UpdateSteering(delta);
    }

    protected virtual void UpdateSteering(float delta)
    {
        if (CurrentState == EnemyState.Stagger
            || CurrentState == EnemyState.Dead
            || CurrentState == EnemyState.Attack)
        {
            _lastPositionX = GlobalPosition.X;
            return;
        }

        if (!IsOnFloor() && !IsHoverMover())
        {
            _progress.Reset();
            _lastPositionX = GlobalPosition.X;
            return;
        }

        var actualDeltaX = GlobalPosition.X - _lastPositionX;
        _lastPositionX = GlobalPosition.X;
        var actualSpeed = actualDeltaX / Mathf.Max(delta, 0.0001f);
        _progress.Sample(_desiredHorizontalVelocity.X, actualSpeed, delta);

        var push = ComputeSeparationPush();
        if (push != Vector2.Zero)
        {
            GlobalPosition += push * delta;
        }

        _stuckCooldownRemaining = Mathf.Max(0f, _stuckCooldownRemaining - delta);
        if (_progress.State == WatchdogState.Stuck && _stuckCooldownRemaining <= 0f)
        {
            if (OnStuckAction())
            {
                _stuckCooldownRemaining = StuckActionCooldown;
                MoveAndSlide();
            }
            else
            {
                _stuckCooldownRemaining = StuckRetryDelay;
            }
        }
    }

    protected virtual bool IsHoverMover() => false;

    protected void InitializeHoverVariance(Godot.RandomNumberGenerator rng, float offsetRange)
    {
        _hoverPhase = rng.Randf() * Mathf.Tau;
        _hoverAmplitudeScale = rng.RandfRange(0.6f, 1.4f);
        _hoverYOffset = rng.RandfRange(-offsetRange, offsetRange);
    }

    protected virtual Vector2 ComputeSeparationPush() =>
        EnemySteering.ComputeSeparationPush(this,GetSeparationRadius(),GetSeparationStrength());

    protected virtual float GetSeparationRadius() => SeparationRadius;
    protected virtual float GetSeparationStrength() => SeparationStrength;

    protected virtual bool OnStuckAction()
    {
        if (!IsOnFloor())
            return false;
        if (Mathf.Abs(_desiredHorizontalVelocity.X) < 0.5f)
            return false;
        return TryStepUp(Mathf.Sign(_desiredHorizontalVelocity.X));
    }

    protected bool TryStepUp(int direction)
    {
        if (direction == 0)
            return false;
        var forward = new Vector2(direction, 0);
        if (!EnemySteering.CanStepUp(this, forward, StepUpProbeDistance))
            return false;
        var v = Velocity;
        v.Y = StepUpImpulse;
        v.X = direction * Mathf.Max(40f, Mathf.Abs(v.X));
        Velocity = v;
        return true;
    }

    protected virtual void UpdatePatrolState(float delta) { }
    protected virtual void UpdateAlertState(float delta) { }
    protected virtual void UpdateChaseState(float delta) { }
    protected virtual void UpdateAttackState(float delta) { }

    protected virtual void CheckTransitions()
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
                else if (distance <= AggroDistance * 0.7f)
                    SetState(EnemyState.Chase);
                break;
            case EnemyState.Chase:
                if (distance > AggroDistance * 1.5f)
                    SetState(EnemyState.Patrol);
                break;
        }
    }

    protected void FaceDirection(float directionX)
    {
        if (FacingNode == null) return;
        var scale = FacingNode.Scale;
        scale.X = directionX >= 0 ? Mathf.Abs(scale.X) : -Mathf.Abs(scale.X);
        FacingNode.Scale = scale;
    }

    protected void FacePlayer()
    {
        if (Player == null) return;
        FaceDirection(Player.GlobalPosition.X - GlobalPosition.X);
    }

    private float FloorBelow(float distance)
    {
        var here = GlobalPosition;
        using var query = PhysicsRayQueryParameters2D.Create(here,here+Vector2.Down*distance,1);
        using var result = GetWorld2D().DirectSpaceState.IntersectRay(query);
        return result.Count>0 ? ((Vector2)result["position"]).Y : float.PositiveInfinity;
    }

    protected void ClampAboveFloor(float minDistance, float maxRaycastDistance = 500f)
    {
        if (minDistance <= 0f) return;
        float minY = FloorBelow(maxRaycastDistance)-minDistance;
        if (GlobalPosition.Y>minY) GlobalPosition = new(GlobalPosition.X,minY);
    }

    private void UpdateHurtFlash(float delta)
    {
        if (_hurtArea == null) return;
        var children = _hurtArea.GetChildren();
        foreach (var child in children)
        {
            if (child is Polygon2D poly)
            {
                poly.Color = IsHurtFlashing
                    ? new Color(1.0f, 0.3f, 0.3f, 1.0f)
                    : poly.Color = Colors.White;
            }
        }
    }

    private void OnHurtAreaBodyEntered(Node2D body)
    {
        if (CurrentHealth <= 0)
            return;
        if (body is PlayerController player)
        {
            if (player.CanStrike)
            {
                player.TryStrike(this);
                return;
            }
            player.ReceiveHit(ContactDamage, this);
        }
    }
}
