using Godot;

// Advance along one arc through the camera-facing pose. Reversing partway
// retraces the arc from the current angle, even on consecutive input frames.
internal sealed class FacingTurn
{
    private float _phase;
    internal float Target { get; private set; }
    internal float Side { get; private set; }
    internal float Weight => 1-Side*Side;
    internal float Lead { get; private set; }

    internal void Advance(float direction, float dt, float duration, bool instant)
    {
        if (direction==0) direction = Target==0 ? 1 : Target;
        float end = direction<0 ? 1 : 0;
        _phase = Target==0 || instant ? end : Mathf.MoveToward(_phase,end,dt/duration);
        Target = direction;
        Side = 1-2*Mathf.SmoothStep(0,1,_phase);
        // Let the gaze lead the shoulders, then settle as they come around.
        Lead = instant ? 0 : Mathf.Lerp(Lead,direction*Weight,1-Mathf.Exp(-34*dt));
    }

    internal Basis Yaw(float stance=0) => new(Vector3.Up,(Mathf.Pi*.5f-stance)*Side-Mathf.Pi*.5f);
}
