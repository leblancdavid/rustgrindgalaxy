using Godot;

public partial class PlayerController
{
    [Export] public float ManualMinimumSpeed = 60;
    [Export] public float WallGravityScale = .36f;
    [Export] public float WallFallSpeed = 125;
    [Export] public float WallKickSpeed = 470;
    [Export] public float MomentumSeconds = 3;
    [Export] public float MomentumSpeed = .24f;
    [Export] public float AirFlipMomentum = 12;
    private const string StyleAction = "ride_style";
    private GameSettings _controls;
    public bool StyleEnabled { get; private set; }
    public bool IsManual { get; private set; }
    public bool IsWallRiding => _wall != null;
    public float Momentum { get; private set; }
    public float MaxMomentum => 100;
    public float MomentumBonus => MomentumFraction * MomentumSpeed;
    public int AirFlips => _sequence.AirFlips;
    internal event System.Action<string> AirFlipped;
    internal float MomentumFraction => Momentum / MaxMomentum;
    internal float DriveHeat => MomentumFraction;
    internal GrindRail? ActiveRail => _activeRail;
    internal RideWall? WallLaunch { get; private set; }
    internal event System.Action WallCaught, WallKicked;
    private RideWall? _wall, _lastWall;
    private bool _waitForStyleRelease;
    // A wall ride can run straight into the deck. Keep the
    // earned line intact until contact, unless the rider starts a new move.
    private bool _coastToDeck;

    private float _wallGrace, _momentumTime;

    // Apply only the change in multiplier. A coasting board accelerates as
    // the meter fills, without reapplying the whole bonus at every rail joint.
    private void ChangeMomentum(float points, ref float speed)
    {
        float before = MomentumBonus;
        Momentum = Mathf.Clamp(Momentum+points,0,MaxMomentum);
        speed *= (1+MomentumBonus)/(1+before);
        _momentumTime = MomentumSeconds;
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

    private void StopStyle()
    {
        StyleEnabled = false;
        _waitForStyleRelease = Input.IsActionPressed(StyleAction);
    }

    private void BreakLine()
    {
        _sequence.ResetAirFlips();
        Momentum = 0;
        _momentumTime = 0;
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

    private void EndManual()
    {
        if (IsManual)
        {
            IsManual = false;
            _grindElapsedTime = _balanceValue = 0;
        }
    }

    private void BalanceManual(ref Vector2 velocity, ref float direction, float dt)
    {
        StartManual(velocity.X);
        if (!IsManual) return;
        // Allow a jump when both controls are released together.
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
        if (Mathf.Abs(GrindBalance) < .999f) return;
        StopStyle();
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
            StartOllieTakeoffTilt(Mathf.Sign(velocity.X));
            _sounds.Play(GameAudio.Cue.Boost,-3,1.16f);
            WallKicked?.Invoke();
        }
        else
        {
            UpdateTravelIntent(direction,velocity.X);
            float target = direction*GroundSpeed;
            if (direction*(target-velocity.X)>0)
                velocity.X = Mathf.MoveToward(velocity.X,target,AirAcceleration*dt);
            velocity.Y = velocity.Y > WallFallSpeed
                ? Mathf.MoveToward(velocity.Y,WallFallSpeed,gravity*1.6f*dt)
                : Mathf.Min(WallFallSpeed,velocity.Y+gravity*WallGravityScale*dt);
        }
        FinishRideStep(velocity,dt);
        return true;
    }
}
