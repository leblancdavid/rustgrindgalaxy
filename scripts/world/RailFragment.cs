using Godot;

public partial class RailFragment : RigidBody2D
{
    private const uint DebrisLayer = 1u << 4;
    public float Width { get; private set; }

    public static void BreakSpan(GrindRail span)
    {
        int count = Mathf.Max(1, Mathf.CeilToInt(span.Width / 56f));
        float pitch = span.Width / count;
        float width = Mathf.Max(1, pitch - 2);
        var shape = new RectangleShape2D { Size = new(width,12) };
        var material = new PhysicsMaterial { Friction = .68f, Bounce = .24f };
        int mount = IsInstanceValid(span.Boost)
            ? Mathf.Clamp(Mathf.FloorToInt(span.GetProgressAtPoint(span.Boost.GlobalPosition)*count),0,count-1) : -1;
        for (int i = 0; i < count; i++)
        {
            float x = (i + .5f) * pitch - span.Width / 2;
            float spin = Mathf.Sin((span.GlobalPosition.X + x) * .71f);
            var piece = new RailFragment
            {
                Width = width, Position = new(x,4),
                CollisionLayer = DebrisLayer, CollisionMask = 1u | DebrisLayer,
                PhysicsMaterialOverride = material, Mass = width / 40f,
                ContinuousCd = CcdMode.CastShape,
                LinearVelocity = new(spin * 32, -12 - 20 * Mathf.Abs(spin)),
                AngularVelocity = spin * 3.6f, AngularDamp = .8f
            };
            piece.AddChild(new CollisionShape2D { Shape = shape });
            span.AddChild(piece);
            piece.AddToGroup("rail_fragments");
            if (i == mount) span.Boost.FallWith(piece);
        }
    }
}
