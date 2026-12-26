using Godot;

public enum WatchdogState
{
    Fresh,
    Recovering,
    Stuck,
}

public struct ProgressWatchdog
{
    public float Tolerance { get; }
    public float ResetTime { get; }
    public WatchdogState State { get; private set; } = WatchdogState.Fresh;
    public float StuckDuration => _stuckTime;

    private float _stuckTime;
    private float _freshTime;

    public ProgressWatchdog(float tolerance, float resetTime)
    {
        Tolerance = tolerance;
        ResetTime = resetTime;
    }

    public WatchdogState Sample(float desiredSpeed, float actualSpeed, float deltaSeconds)
    {
        var isStuck = Mathf.Abs(desiredSpeed) > 0.5f
                      && Mathf.Abs(actualSpeed) < Mathf.Abs(desiredSpeed) * 0.3f;

        if (isStuck)
        {
            _stuckTime += deltaSeconds;
            _freshTime = 0f;
        }
        else
        {
            _stuckTime = 0f;
            _freshTime += deltaSeconds;
        }

        if (_stuckTime >= Tolerance)
            State = WatchdogState.Stuck;
        else if (_freshTime >= ResetTime)
            State = WatchdogState.Fresh;
        else
            State = WatchdogState.Recovering;

        return State;
    }

    public void Reset()
    {
        _stuckTime = 0f;
        _freshTime = ResetTime;
        State = WatchdogState.Fresh;
    }
}

public static class EnemySteering
{
    private const uint TerrainMask = 1u;
    private const float StepUpCheckStepHeight = 24f;

    public static Vector2 ComputeSeparationPush(Node2D self, float radius, float strength)
    {
        if (radius <= 0f || strength <= 0f)
            return Vector2.Zero;

        var push = Vector2.Zero;
        var selfPosition = self.GlobalPosition;
        var radiusSq = radius * radius;
        // Read the group once in tree order. Only nearby peers need a
        // deletion check, and the result never outlives this steering step.
        foreach (var node in self.GetTree().GetNodesInGroup("mobs"))
        {
            if (node is not Node2D peer || peer == self)
                continue;
            var diff = selfPosition - peer.GlobalPosition;
            var distSq = diff.LengthSquared();
            if (distSq <= 0.0001f || distSq > radiusSq || peer.IsQueuedForDeletion())
                continue;
            var dist = Mathf.Sqrt(distSq);
            var falloff = 1f - (dist / radius);
            push += (diff / dist) * (falloff * strength);
        }
        return push;
    }

    public static bool IsBlockedAhead(Node2D self, Vector2 forwardDir, float distance)
    {
        if (distance <= 0f)
            return false;
        var space = self.GetWorld2D().DirectSpaceState;
        var dir = forwardDir.Normalized();
        using var rect = new RectangleShape2D { Size = new Vector2(distance, 16f) };
        using var query = new PhysicsShapeQueryParameters2D
        {
            Shape = rect,
            Transform = new Transform2D(dir.Angle(), self.GlobalPosition + dir * (distance * 0.5f)),
            CollisionMask = TerrainMask,
            CollideWithBodies = true,
            CollideWithAreas = false,
        };
        var hits = space.IntersectShape(query, 1);
        return hits.Count > 0;
    }

    public static bool HasFloorAhead(Node2D self, Vector2 forwardDir, float forwardDistance, float downDistance)
    {
        if (forwardDistance <= 0f || downDistance <= 0f)
            return false;
        var space = self.GetWorld2D().DirectSpaceState;
        // Start above the feet so an uphill slope cannot put the ray inside the floor.
        var point = self.GlobalPosition + forwardDir.Normalized() * forwardDistance;
        var origin = point + Vector2.Up * Mathf.Min(48,forwardDistance+6);
        using var query = PhysicsRayQueryParameters2D.Create(
            origin,
            point + new Vector2(0, downDistance),
            TerrainMask);
        using var hit = space.IntersectRay(query);
        return hit.Count > 0;
    }

    public static bool CanStepUp(Node2D self, Vector2 forwardDir, float probeDistance)
    {
        if (probeDistance <= 0f)
            return false;
        var stepHeight = StepUpCheckStepHeight;
        var space = self.GetWorld2D().DirectSpaceState;
        var dir = forwardDir.Normalized();
        var pos = self.GlobalPosition;

        var wallOrigin = pos;
        var wallTarget = pos + dir * probeDistance;
        using var wallQuery = PhysicsRayQueryParameters2D.Create(wallOrigin, wallTarget, TerrainMask);
        using var wall = space.IntersectRay(wallQuery);
        if (wall.Count == 0)
            return false;

        var upOrigin = pos + new Vector2(0, -stepHeight);
        var upTarget = upOrigin + dir * probeDistance;
        using var upQuery = PhysicsRayQueryParameters2D.Create(upOrigin, upTarget, TerrainMask);
        using var above = space.IntersectRay(upQuery);
        if (above.Count > 0)
            return false;

        var landOrigin = pos + dir * probeDistance + new Vector2(0, -stepHeight);
        var landTarget = landOrigin + new Vector2(0, 200f);
        using var landQuery = PhysicsRayQueryParameters2D.Create(landOrigin, landTarget, TerrainMask);
        using var landing = space.IntersectRay(landQuery);
        return landing.Count > 0;
    }
}
