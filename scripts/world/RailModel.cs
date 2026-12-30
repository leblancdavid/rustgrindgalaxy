using Godot;
using System.Linq;

// The line's physics clock drives both halves of the transition, including
// through pauses and bends. Never move a joint away from its catch point.
internal partial class RailModel : Node3D
{
    private GeometryInstance3D[] _pieces;
    private MeshInstance3D _edge;
    private float _progress = 1;

    private void Fade(float progress)
    {
        if (_progress == progress) return;
        _progress = progress;
        Visible = progress > 0;
        if (!Visible) return;
        _pieces ??= FindChildren("*","GeometryInstance3D",owned:false).Cast<GeometryInstance3D>().ToArray();
        float transparency = 1-Mathf.SmoothStep(0,1,progress);
        foreach (var piece in _pieces) piece.Transparency = transparency;
    }

    internal void FadeDebris(float progress) => Fade(Mathf.Max(0,1-progress/.56f));

    internal void Reform(GrindRail rail, GameSettings settings)
    {
        float t = rail.RepairProgress;
        if (t == 1 && _progress == 1) return;
        Fade(t);
        if (!Visible) return;
        // Trace the lip first, then let the fittings and supports fill in.
        _edge ??= GetNode<MeshInstance3D>("GrindEdge");
        _edge.Transparency = 1-Mathf.SmoothStep(0,.57f,t);
        _edge.SetInstanceShaderParameter("repair",t == 1 || settings.ReducedMotion || settings.ReducedFlash
            ? Vector2.Zero : new Vector2(t,rail.LineLength));
    }
}
