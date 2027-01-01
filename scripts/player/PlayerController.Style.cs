using Godot;

public partial class PlayerController
{
    [Export] public float ManualMinimumSpeed = 60;
    [Export] public float WallGravityScale = .36f;
    [Export] public float WallFallSpeed = 125;
    [Export] public float WallKickSpeed = 470;
    [Export] public float MomentumSeconds = 3;
    [Export] public float MomentumSpeed = .24f;
    [Export] public float RailMomentumPer100 = 4;
    [Export] public float WallMomentumPer100 = 5;
    [Export] public float ManualMomentumPer100 = 1;
    [Export] public float AirFlipMomentum = 12;
    [Export] public float LandingMomentum = 12;
    [Export] public float NeutralLandingDegrees = 20;
    [Export] public float DodgeWindowSeconds = .4f;
    [Export] public float DodgeBonus = 55;
    private const string StyleAction = "ride_style";
    private GameSettings _controls;
    public bool StyleEnabled { get; private set; }
    public bool IsManual { get; private set; }
    public bool IsWallRiding => _wall != null;
    public float Momentum { get; private set; }
    public float MaxMomentum => 100 * (1 + Stats["max_momentum"]);
    public float MomentumBonus => Momentum * .01f * MomentumSpeed * (1 + Stats["momentum_speed"]);
    public int PerfectDodges { get; private set; }
    public int AirFlips => _sequence.AirFlips;
    internal event System.Action<string> AirFlipped;
    internal float MomentumFraction => Momentum / MaxMomentum;
    internal float DriveHeat => Mathf.Max(_dodgeHeat,MomentumFraction);
    internal GrindRail? ActiveRail => _activeRail;
    internal RideWall? WallLaunch { get; private set; }
    internal event System.Action ManualBroken, WallCaught, WallKicked, Dodged;
    private RideWall? _wall, _lastWall;
    private bool _waitForStyleRelease;
    // A rail slip or a wall ride can run straight into the deck. Keep the
    // earned line intact until contact, unless the rider starts a new move.
    private bool _coastToDeck;
    private float _wallGrace, _momentumTime, _dodgeTime, _dodgeHeat;

    // Apply only the change in multiplier. A coasting board accelerates as
    // the meter fills, without reapplying the whole bonus at every rail joint.
    private void ChangeMomentum(float points, ref float speed)
    {
        float before = MomentumBonus;
        if (points > 0) points *= 1 + Stats["momentum_gain"];
        Momentum = Mathf.Clamp(Momentum+points,0,MaxMomentum);
        speed *= (1+MomentumBonus)/(1+before);
        _momentumTime = MomentumSeconds;
    }

    private float TrickMomentum(float dt)
    {
        // Integrate the actual fraction played, so faster gear gives the same
        // total and a multi-axis flip is worth more than a single rotation.
        if (IsFlipping)
        {
            var flip = GetTrickDefinition(_activeTrick);
            int turns = Mathf.Abs(flip.HalfTurnsX)+Mathf.Abs(flip.HalfTurnsY)+Mathf.Abs(flip.HalfTurnsZ);
            float played = Mathf.Min(dt,flip.DurationSeconds-_trickElapsed)/flip.DurationSeconds;
            return (7+3*turns)*VisualForm(ModuleType.Flip).Difficulty*played;
        }
        var grab = VisualForm(ModuleType.Grab);
        if (HoldingGrab) return 18*dt*grab.Difficulty;
        float phase = _activeTrickPhase == TrickPhase.Recovery ? GrabTimes.Release : GrabTimes.Reach;
        float grip = grab.Grip.OtherX.HasValue ? 8 : 5;
        return grip*grab.Difficulty*Mathf.Min(dt,phase-_trickElapsed)/phase;
    }

    private void RewardAirFlip(string name, ref float speed)
    {
        _sequence.CompleteAirFlip(name,Stats.ComboSeconds);
        if (Mathf.Abs(speed) >= ManualMinimumSpeed)
        {
            ChangeMomentum(AirFlipMomentum, ref speed);
            float room = Mathf.Max(0, GroundSpeed * 1.6f - Mathf.Abs(speed + _pendingBoostImpulse.X));
            speed += Mathf.Sign(speed) * Mathf.Min(GroundSpeed * Stats["air_flip_speed"], room);
        }
        AirFlipped?.Invoke(name);
    }

    private void UpdateRideStyle(ref Vector2 velocity,float dt)
    {
        _dodgeTime = Mathf.Max(0,_dodgeTime-dt);
        _dodgeHeat = Mathf.MoveToward(_dodgeHeat,0,dt*2);
        bool held = Input.IsActionPressed(StyleAction);
        if (!held) _waitForStyleRelease = false;
        if (!_waitForStyleRelease)
        {
            if (!_controls.ToggleStyle) StyleEnabled = held;
            else if (Input.IsActionJustPressed(StyleAction)) StyleEnabled = !StyleEnabled;
        }
        if (Momentum == 0 || IsManual || _coastToDeck || IsGrinding || HasActiveTrick()) return;
        // Hold for the first half of the grace period, then coast back to normal.
        _momentumTime -= dt;
        if (_momentumTime >= MomentumSeconds*.5f) return;
        float next = Mathf.Max(0,_momentumTime);
        float before = MomentumBonus;
        Momentum *= next / Mathf.Max(.001f,next+dt);
        velocity.X *= (1+MomentumBonus)/(1+before);
    }

    internal void TryPerfectDodge()
    {
        // One close pass per deliberate takeoff. A shield hit, respawn,
        // stationary jump or free fall cannot earn a speed impulse.
        if (_dodgeTime <= 0 || IsOnFloor() || IsGrinding || IsWallRiding || IsDead || IsRecovering ||
            BoostersActive || Evading || OverclockImmune || _invulnerabilityTimeRemaining > 0 ||
            Mathf.Abs(Velocity.X) < ManualMinimumSpeed) return;
        _dodgeTime = 0;
        _dodgeHeat = 1;
        PerfectDodges++;
        float room = Mathf.Max(0, GroundSpeed * 1.6f - Mathf.Abs(Velocity.X + _pendingBoostImpulse.X));
        _pendingBoostImpulse.X += Mathf.Sign(Velocity.X) * Mathf.Min(DodgeBonus,room);
        Dodged?.Invoke();
    }

    private void StopStyle()
    {
        StyleEnabled = false;
        _waitForStyleRelease = Input.IsActionPressed(StyleAction);
    }

    private void BreakLine()
    {
        _sequence.ResetAirFlips();
        Momentum = 0;
        _momentumTime = _dodgeTime = _dodgeHeat = 0;
        _coastToDeck = false;
        StopStyle();
        if (IsWallRiding) ClearQueuedTrick();
        EndManual();
        _wall = _lastWall = WallLaunch = null;
        _wallGrace = 0;
    }

    // A portal or gravity well moves the rider across the tile for free.
    // Don't count that distance towards a manual link or a moving landing.
    internal void InterruptTravel()
    {
        BreakLine();
        TravelReset?.Invoke();
    }

    private void StartManual(float speed)
    {
        if (IsManual || !StyleEnabled || Mathf.Abs(speed) < ManualMinimumSpeed || GetParent() is not World) return;
        IsManual = true;
        _grindElapsedTime = _balanceNoiseTimer = 0;
        _balanceDriftWobbleTimer = .2f;
        _balanceDriftWobble = 1;
        _balanceValue = -.11f * Mathf.Sign(speed) * BalanceMaxOffset;
        _sounds.Play(GameAudio.Cue.JointSoft,-3,1.15f);
    }

    private void EndManual(bool linking = false)
    {
        if (IsManual)
        {
            // An ollie carries the score into the next jump, but each manual
            // needs a fresh press, even if Hold is still down at takeoff.
            StopStyle();
            IsManual = false;
            _grindElapsedTime = _balanceValue = 0;
        }
        if (!linking) ManualBroken?.Invoke();
    }

    private void BalanceManual(ref Vector2 velocity, ref float direction, float dt)
    {
        StartManual(velocity.X);
        if (!IsManual) return;
        // Releasing both controls on the same physics tick still links.
        bool launching = _isChargingJump && !Input.IsActionPressed("ride_jump");
        if ((!StyleEnabled && !launching) || Mathf.Abs(velocity.X) < ManualMinimumSpeed)
        {
            EndManual();
            return;
        }
        // Keep riding in the same direction while the stick controls balance.
        // Give the rider time to release acceleration on touchdown.
        _grindElapsedTime += dt;
        UpdateGrindBalance(dt,_grindElapsedTime < .15f ? 0 : direction);
        direction = Mathf.Sign(velocity.X);
        if (Mathf.Abs(GrindBalance) < .999f)
        {
            ChangeMomentum(Mathf.Abs(velocity.X)*dt*.01f*ManualMomentumPer100,ref velocity.X);
            return;
        }
        EndManual();
        _sounds.Play(GameAudio.Cue.Leave);
    }

    private bool RideWallStep(RideWall? surface,Vector2 velocity,float direction,float dt,float gravity)
    {
        if (_wall != null && (!StyleEnabled || !_wall.CanCatch(GlobalPosition)))
        {
            // Riding off an edge continues the incoming arc. Give a late jump
            // the same grace as an ollie at a ledge.
            _lastWall = _wall;
            _wallGrace = StyleEnabled ? CoyoteSeconds : 0;
            _wall = null;
            _exitSteering = Mathf.Sign(direction);
        }
        if (IsOnFloor() || IsGrinding || !StyleEnabled || WallLaunch != null ||
            HasActiveTrick() || _isChargingJump)
        {
            _wallGrace = 0;
            return false;
        }
        if (_wall == null)
        {
            if (surface != null && surface.CanCatch(GlobalPosition))
            {
                _wall = surface;
                _sequence.ResetTurn();
                _coastToDeck = true;
                CancelJumpCharge();
                _grindIntentTimeRemaining = _airRotationRamp = _airRotationRampDirection = 0;
                _airRotation = 0;
                _sounds.Play(GameAudio.Cue.Seal,-3,1.28f);
                WallCaught?.Invoke();
            }
            else if (_wallGrace <= 0 || !Input.IsActionJustPressed("ride_jump"))
            {
                _wallGrace = Mathf.Max(0,_wallGrace-dt);
                return false;
            }
        }

        // Jump wins over a shared pad trick. A separately queued flip or grab
        // starts after detaching. Do not start another Ollie socket sequence.
        CaptureQueuedTrickInput(false);
        velocity += _pendingBoostImpulse;
        _pendingBoostImpulse = Vector2.Zero;
        if (Input.IsActionJustPressed("ride_jump"))
        {
            _coastToDeck = false;
            WallLaunch = _wall ?? _lastWall;
            _wallGrace = 0;
            _wall = null;
            _exitSteering = Mathf.Sign(direction);
            velocity.Y = Mathf.Min(velocity.Y,-WallKickSpeed);
            _dodgeTime = DodgeWindowSeconds;
            StartOllieTakeoffTilt(Mathf.Sign(velocity.X));
            _sounds.Play(GameAudio.Cue.Boost,-3,1.16f);
            WallKicked?.Invoke();
        }
        else
        {
            UpdateTravelIntent(direction,velocity.X);
            float target = direction*GroundSpeed*(1+MomentumBonus);
            if (direction*(target-velocity.X)>0)
                velocity.X = Mathf.MoveToward(velocity.X,target,AirAcceleration*dt);
            velocity.Y = velocity.Y > WallFallSpeed
                ? Mathf.MoveToward(velocity.Y,WallFallSpeed,gravity*1.6f*dt)
                : Mathf.Min(WallFallSpeed,velocity.Y+gravity*WallGravityScale*dt);
            ChangeMomentum(velocity.Length()*dt*.01f*WallMomentumPer100,ref velocity.X);
        }
        FinishRideStep(velocity,dt);
        return true;
    }
}
