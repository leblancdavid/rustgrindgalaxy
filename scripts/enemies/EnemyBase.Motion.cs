using Godot;

public abstract partial class EnemyBase
{
    // Give each spawn its own decisions. A different number of patrols must
    // not change critical hits, drops or the next generated encounter.
    protected enum Approach { Advance, Check, Withdraw, Rush }
    protected Approach Plan { get; private set; }
    protected float Lane { get; private set; }
    protected float Pace => Plan switch
    {
        Approach.Check => .56f, Approach.Rush => 1.23f, Approach.Withdraw => .88f, _ => 1
    };
    internal float MotionPhase { get; private set; }
    internal float FallDirection { get; private set; }
    internal float StaggerAge => CurrentState == EnemyState.Stagger ? _stateTimer : -1;
    private System.Random _movement = null!;
    private float _planTime;

    private void InitializeMovement()
    {
        long seed = GetNodeOrNull<GameState>("/root/GameState")?.ActiveMission?.RunSeed ?? 0;
        _movement = new System.Random(seed.GetHashCode() ^ Mathf.RoundToInt(GlobalPosition.X)*73856093
            ^ Mathf.RoundToInt(GlobalPosition.Y)*19349663);
        MotionPhase = _movement.NextSingle()*Mathf.Tau;
        Plan = (Approach)_movement.Next(4);
        ChooseApproach();
    }

    private void ChooseApproach()
    {
        Plan = (Approach)(((int)Plan+_movement.Next(1,4))%4);
        Lane = 2*_movement.NextSingle()-1;
        _planTime = (.52f+.71f*_movement.NextSingle())*(Plan==Approach.Rush ? .68f : 1);
    }

    // Check the runout for voluntary steps. A shove can still send an enemy
    // over the edge, and airborne feet keep moving above an opening.
    protected float GroundSpeed(float desired, float acceleration, float dt)
    {
        float vx = Mathf.MoveToward(Velocity.X,desired,acceleration*dt);
        if (IsOnFloor() && Mathf.Abs(vx)>.5f &&
            !EnemySteering.HasFloorAhead(this,Vector2.Right*Mathf.Sign(vx),
                _collisionHalfSize.X+5+Mathf.Abs(vx)*.08f,52)) vx = 0;
        _desiredHorizontalVelocity = Vector2.Right*vx;
        return vx;
    }

    protected void FlyToward(Vector2 goal, float speed, float response, float dt, float clearance)
    {
        // Steer toward an altitude above the track. A low dive or an impact
        // can finish below cruising height, so climb out under thrust.
        goal.Y = Mathf.Min(goal.Y,FloorBelow(clearance+60)-clearance);
        var drift = (goal-GlobalPosition)*3.6f;
        var desired = new Vector2(Mathf.Clamp(drift.X,-speed,speed),Mathf.Clamp(drift.Y,-132,132));
        _desiredHorizontalVelocity = desired;
        Velocity = Velocity.Lerp(desired,1-Mathf.Exp(-response*dt));
        MoveAndSlide();
    }

    private void ApplyKnockback(Vector2 direction, float loss, bool periodic)
    {
        float response = 1-Mathf.Clamp(KnockbackResistance,0,1);
        // A fully resistant guardian keeps its current flight momentum.
        if (response<=0) return;
        float closing = Mathf.Clamp(-Velocity.Dot(direction)/160,0,1);
        float power = periodic ? .32f : 1+Mathf.Min(loss,.6f)*.86f;
        // A hard side blow, especially against a charging walker, can tip it
        // over. Commit once at stagger entry; repeated ticks cannot extend it.
        if (!periodic && CurrentState!=EnemyState.Stagger && IsOnFloor() && response>.5f &&
            (this is RaiderEnemy or BiomeMob { IsFlyer:false, Species.Body:MobBody.Crab or MobBody.Beast or MobBody.Beetle }) &&
            Mathf.Abs(direction.X)*(loss+.25f*closing) >= .54f)
            FallDirection = Mathf.Sign(direction.X);

        var impulse = direction*(85*response*power);
        // Damage over time shouldn't erase a heavier impact still in progress.
        if (periodic && CurrentState==EnemyState.Stagger) return;
        if (!IsHoverMover())
        {
            if (!IsOnFloor()) impulse.Y += Velocity.Y;
            else if (FallDirection!=0) impulse.Y = 0;
        }
        Velocity = impulse;
    }

    protected virtual void MoveStaggered(float delta)
    {
        if (IsHoverMover())
            Velocity *= Mathf.Exp(-4.6f*delta);
        else
        {
            float brake = IsOnFloor() ? 320 : 52;
            Velocity = new(Mathf.MoveToward(Velocity.X,0,brake*delta),
                Velocity.Y+GetGravity().Y*GravityScale*delta);
        }
        MoveAndSlide();
    }

    private void UpdateStaggerState(float delta)
    {
        MoveStaggered(delta);
        if (_stateTimer >= _staggerSeconds)
        {
            FallDirection = 0;
            SetState(EnemyState.Patrol);
        }
    }
}
