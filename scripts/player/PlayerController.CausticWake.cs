using Godot;
using System.Collections.Generic;

public partial class PlayerController
{
    // The renderer uses these same swept drops and deck samples. Positions in
    // the coating are relative to the point of impact so lifts can carry it.
    internal sealed class AcidDrop
    {
        internal Vector2 Point, Previous;
        internal float Delay, Age, Speed = 310, Reach, Power;
        internal bool Held, Landed;
        internal ModuleType Family;
        internal CollisionObject2D? Floor;
        internal Vector2 Anchor;
        internal readonly List<Vector2> Surface = new(9);
        internal float Lifetime => Held ? 1.5f : 2;

        internal bool TouchesFloor(Vector2 at, bool grounded)
        {
            var offset = at - Point;
            if (offset.X < Surface[0].X || offset.X > Surface[^1].X) return false;
            for (int i = 1; i < Surface.Count; i++)
            {
                var a = Surface[i-1];
                var b = Surface[i];
                if (offset.X > b.X) continue;
                if (grounded)
                    return Geometry2D.GetClosestPointToSegment(offset,a,b).DistanceSquaredTo(offset) <= 5*5;
                // Preserve the splash range for low flyers and jumping targets.
                float y = Mathf.Lerp(a.Y, b.Y, (offset.X-a.X)/(b.X-a.X));
                return y - offset.Y is >= -4 and <= 24;
            }
            return false;
        }
    }

    private readonly List<AcidDrop> _acidDrops = new();
    internal IReadOnlyList<AcidDrop> AcidDrops => _acidDrops;
    private readonly Dictionary<ulong, (float Impact, float Tick)> _acidHits = new();

    private void StartCausticWake(float power, float reach, bool held, ModuleType family)
    {
        // Start and Complete paint a short stretch even when the trick ends
        // above the track. During already gets a fresh cast every 0.15 seconds.
        for (int i = 0; i < (held ? 1 : 3); i++)
            _acidDrops.Add(new() { Point = GlobalPosition + Vector2.Up * 4, Delay = i * .15f,
                Power = power, Reach = reach, Held = held, Family = family });
        ShowAttack("caustic_wake", RiderCenter, GlobalPosition, SubmoduleCatalog.WakeRadius * reach, .15f, held: held);
    }

    private bool AdvanceDrop(AcidDrop drop, float dt)
    {
        if (drop.Delay > 0)
        {
            drop.Delay -= dt;
            if (drop.Delay > 0) return true;
            drop.Point = GlobalPosition + Vector2.Up * 4;
        }
        drop.Age += dt;
        if (drop.Landed)
        {
            if (drop.Age + .00001f >= drop.Lifetime || !IsInstanceValid(drop.Floor) || (drop.Floor.CollisionLayer & 1) == 0)
                return false;
            drop.Point = drop.Floor.ToGlobal(drop.Anchor);
            return true;
        }

        drop.Previous = drop.Point;
        drop.Speed += 1100 * dt;
        drop.Point += Vector2.Down * (drop.Speed * dt);
        var space = GetWorld2D().DirectSpaceState;
        using var ray = PhysicsRayQueryParameters2D.Create(drop.Previous, drop.Point, 1);
        using var hit = space.IntersectRay(ray);
        if (hit.Count == 0) return drop.Age < .9f;

        drop.Point = (Vector2)hit["position"];
        drop.Floor = (CollisionObject2D)hit["collider"];
        drop.Anchor = drop.Floor.ToLocal(drop.Point);
        drop.Landed = true;
        _sounds?.Play(GameAudio.Cue.WakeDrop, dx:drop.Point.X - GlobalPosition.X);
        drop.Age = 0;
        drop.Surface.Add(Vector2.Zero);
        // Follow the slope on either side. Stop at a gap, a ledge or the
        // edge of a moving platform instead of bridging to the deck below.
        float step = SubmoduleCatalog.WakeRadius * drop.Reach / 4;
        // A 60-degree ramp rises more than one sample width per step.
        // Search along its tangent without opening a wider search across ledges.
        static float Grade(Vector2 normal) => normal.X / Mathf.Max(.42f,-normal.Y);
        for (int sign = -1; sign <= 1; sign += 2)
        {
            Vector2 edge = drop.Point;
            float grade = Grade((Vector2)hit["normal"]);
            for (int i = 0; i < 4; i++)
            {
                edge += new Vector2(1,grade)*(sign*step);
                ray.From = edge + Vector2.Up * (step * 1.25f);
                ray.To = edge + Vector2.Down * (step * 1.25f);
                using var sample = space.IntersectRay(ray);
                if (sample.Count == 0 || sample["collider"].AsGodotObject() != drop.Floor) break;
                edge = (Vector2)sample["position"];
                grade = Grade((Vector2)sample["normal"]);
                if (sign < 0) drop.Surface.Insert(0, edge - drop.Point);
                else drop.Surface.Add(edge - drop.Point);
            }
        }
        return true;
    }

    private void TickCausticWake(float dt)
    {
        if (_acidDrops.Count == 0) return;
        for (int i = _acidDrops.Count - 1; i >= 0; i--)
            if (!AdvanceDrop(_acidDrops[i], dt)) _acidDrops.RemoveAt(i);
        if (_acidDrops.Count == 0) { _acidHits.Clear(); return; }

        // Sample every physics step to catch runners crossing a strip. Overlap
        // extends coverage, with just one impact and tick timer per enemy.
        float now = _clock + dt * .01f; // Don't lose a frame to clock rounding at 0.25 s.
        foreach (var node in GetTree().GetNodesInGroup("mobs"))
        {
            if (node is not EnemyBase e || e.CurrentHealth <= 0 || e.IsQueuedForDeletion()) continue;
            ulong id = e.GetInstanceId();
            var next = _acidHits.GetValueOrDefault(id);
            if (next.Impact > now && next.Tick > now) continue;
            Vector2 aim = AimPoint(e);
            bool grounded = !e.AirTarget;
            var foot = grounded ? e.GroundContact().Foot : aim;
            float impact = 0, tick = 0;
            ModuleType impactFamily = default, tickFamily = default;
            foreach (var drop in _acidDrops)
            {
                if (drop.Delay > 0) continue;
                bool coated = drop.Landed && drop.TouchesFloor(foot,grounded);
                if (next.Impact <= now && (!drop.Landed || drop.Age == 0) &&
                    (coated || Geometry2D.GetClosestPointToSegment(aim, drop.Previous, drop.Point)
                        .DistanceTo(aim) <= 18 * drop.Reach))
                {
                    float hit = drop.Power * (drop.Held ? 1 : 1.5f);
                    if (hit > impact) (impact,impactFamily) = (hit,drop.Family);
                }
                if (coated && next.Tick <= now)
                {
                    float dose = drop.Power * (drop.Held ? .32f : .4f);
                    if (dose > tick) (tick,tickFamily) = (dose,drop.Family);
                }
            }
            if (impact == 0 && tick == 0) continue;
            if (impact > 0)
            {
                HitMob(e, impact, MineralType.Verdant, incoming: Vector2.Down, ability: "caustic_wake", family:impactFamily);
                next.Impact = _clock + .5f;
            }
            if (tick > 0)
            {
                HitMob(e, tick, MineralType.Verdant, periodic: true, incoming: Vector2.Down, ability: "caustic_wake", family:tickFamily);
                next.Tick = _clock + .25f;
            }
            _acidHits[id] = next;
        }
    }
}
