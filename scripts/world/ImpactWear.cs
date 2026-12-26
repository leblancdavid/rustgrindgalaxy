using Godot;
using System.Collections.Generic;

public sealed partial class PlaceholderModels
{
    private readonly record struct Mark(float Born,int Kind);
    private readonly Dictionary<MeshInstance3D,Mark> _marks = new();
    private static readonly StringName ImpactU = "impact_u", ImpactV = "impact_v";
    private static readonly StringName ImpactState = "impact_state";

    // Project one stamp across the posed armor. Store its two local texture
    // axes on each affected mesh, independent of the cached paint/HP variant.
    internal void StampArmor(Node3D root,Vector3 center,Vector2 incoming,float radius,MineralType? element,float time)
    {
        var axis = new Vector3(incoming.X,-incoming.Y,0);
        var at = center-axis*(radius*.42f);
        // Vary the rake of the gouge without consuming combat randomness.
        float rake = .41f*Mathf.Sin(time*7.9f+center.X*.59f);
        var u = axis.Rotated(Vector3.Back,rake)/(2*radius);
        var v = new Vector3(-u.Y,u.X,0);
        var hit = new Mark(time,element.HasValue ? (int)element+1 : 0);
        Vector4 Row(Vector3 direction,Transform3D pose)
        {
            var local = direction*pose.Basis;
            return new(local.X,local.Y,local.Z,.5f+direction.Dot(pose.Origin-at));
        }
        void Stamp(Node3D parent)
        {
            foreach (var child in parent.GetChildren())
            {
                if (child is not Node3D part || part.TopLevel || !part.Visible) continue;
                if (part is MeshInstance3D { MaterialOverride: ShaderMaterial mat } mesh &&
                    (mat.Shader==_hardware.Shader || mat.Shader==_enamel))
                {
                    var pose = mesh.GlobalTransform;
                    var bounds = pose*mesh.GetAabb();
                    var d = (bounds.GetCenter()-at).Abs()-bounds.Size*.5f;
                    if (d.X<radius && d.Y<radius)
                    {
                        mesh.SetInstanceShaderParameter(ImpactU,Row(u,pose));
                        mesh.SetInstanceShaderParameter(ImpactV,Row(v,pose));
                        _marks[mesh] = hit;
                    }
                }
                if (part.GetChildCount()>0) Stamp(part);
            }
        }
        Stamp(root);
    }

    internal void CoolArmor(float time,bool dim,Node3D destroyed)
    {
        foreach (var (mesh,mark) in _marks)
        {
            if (!GodotObject.IsInstanceValid(mesh))
            {
                _marks.Remove(mesh);
                continue;
            }
            float age = time-mark.Born;
            // Keep the paint visible through the soot, even on the hottest frame.
            bool charred = mark.Kind is 0 or 1;
            float opacity = destroyed!=null && destroyed.IsAncestorOf(mesh) ? 0
                : (charred ? .62f : .82f)*(1-Mathf.SmoothStep(1.6f,5.8f,age));
            float heat = dim ? 0 : (charred ? .6f : .84f)*(1-Mathf.SmoothStep(.1f,1.8f,age));
            mesh.SetInstanceShaderParameter(ImpactState,opacity>0 ? new Vector3(opacity,heat,mark.Kind) : Vector3.Zero);
            if (opacity<=0) _marks.Remove(mesh);
        }
    }
}
