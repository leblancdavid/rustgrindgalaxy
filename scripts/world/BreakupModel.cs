using Godot;
using System.Collections.Generic;

// The 2D effect owns lifetime and damage. These fragments are collision-free.
internal partial class BreakupModel : Node3D
{
    private readonly record struct Fragment(MeshInstance3D Part, Basis Rest, Vector3 Offset, Vector3 Velocity);
    private readonly List<Fragment> _fragments = new();
    private MeshInstance3D _blast;
    private float _age, _travel;
    private bool _dim, _still;

    internal void Assemble(PlaceholderModels models, Node3D hull, GameSettings settings)
    {
        _still = settings.ReducedMotion;
        _travel = _still ? .32f : 1;
        _dim = settings.ReducedFlash;
        _blast = models.Blast(this,settings.ReducedFlash);
        if (hull!=null) Collect(hull,hull.GlobalPosition,models,settings.ReducedMotion ? 2 : 6);
        if (_fragments.Count==0)
        {
            for (int i=0;i<(settings.ReducedMotion ? 2 : 3);i++)
                Launch(models.Hull(this,default,new(6+i,3,4),new Color("586375")),default);
        }
        Advance(0);
    }

    private void Collect(Node3D parent, Vector3 origin, PlaceholderModels models, int limit)
    {
        foreach (var child in parent.GetChildren())
        {
            if (_fragments.Count>=limit) return;
            if (child is not Node3D part || part.TopLevel) continue;
            if (part is MeshInstance3D mesh && models.IsPanel(mesh))
            {
                var copy = new MeshInstance3D { Mesh = mesh.Mesh,
                    MaterialOverride = models.Worn((ShaderMaterial)mesh.MaterialOverride,.73f),
                    Basis = mesh.GlobalBasis.Scaled(Vector3.One*.49f) };
                AddChild(copy);
                var print = mesh.GetInstanceShaderParameter("panel_print");
                if (print.VariantType == Variant.Type.Vector3)
                    copy.SetInstanceShaderParameter("panel_print",print);
                Launch(copy,(mesh.GlobalPosition-origin)*.5f);
            }
            else if (part.GetChildCount()>0) Collect(part,origin,models,limit);
        }
    }

    private void Launch(MeshInstance3D piece, Vector3 offset)
    {
        int i = _fragments.Count;
        piece.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        var velocity = new Vector3((i%2==0 ? 1 : -1)*(48+i*13),74+i*33%92,8+i*3);
        _fragments.Add(new(piece,piece.Basis,offset,velocity));
    }

    internal void Advance(float dt, CombatLighting lights = null, CombatFeedback feedback = null)
    {
        if (!Visible) return;
        // The owner positions the effect after NodeAdded. Wait for its first
        // real render tick before releasing debris smoke in world space.
        if (_age==0 && dt>0 && !_still) feedback?.BlastParticles(Position);
        int tick = Mathf.FloorToInt(_age*18);
        _age += dt;
        if (_age>=.55f) { Visible = false; return; }
        float t = _age/.55f;
        if (!_dim && t < .72f && lights != null)
        {
            float heat = 1-Mathf.SmoothStep(.06f,.72f,t);
            var tint = new Color("ff4914").Lerp(new Color("ffb562"),heat*heat);
            lights.Offer(Position,tint,92+65*heat,12*heat);
        }
        _blast.SetInstanceShaderParameter("age",t);
        for (int i=0;i<_fragments.Count;i++)
        {
            var f = _fragments[i];
            var spin = new Basis(new Vector3(.4f,.6f,i%2==0 ? 1 : -1).Normalized(),_age*(6+i)*_travel);
            var shift = f.Velocity*_age + Vector3.Down*(310*_age*_age);
            f.Part.Transform = new((spin*f.Rest).Scaled(Vector3.One*(1-.68f*t*t)),f.Offset+shift*_travel);
            f.Part.Transparency = Mathf.SmoothStep(.48f,1,t);
            if (!_still && i<3 && _age<.27f && Mathf.FloorToInt(_age*18)>tick)
                feedback?.FragmentSmoke(f.Part.GlobalPosition,f.Velocity+Vector3.Down*(620*_age));
        }
    }
}

public sealed partial class PlaceholderModels
{
    private readonly ShaderMaterial _blastMaterial = SurfaceMaps.Effect("Blast");

    // A raider's ankle plates are already full-size in mesh space.
    internal bool IsPanel(MeshInstance3D part) =>
        part.MaterialOverride is ShaderMaterial mat &&
        (mat.Shader==_enamel && part.Scale.Abs().LengthSquared()>=48 ||
         _raiderBoot!=null && part.Mesh==_raiderBoot);

    internal MeshInstance3D Blast(Node3D root,bool reduced)
    {
        var sprite = new MeshInstance3D { Mesh = _halo, MaterialOverride = _blastMaterial,
            Scale = new(92,92,1), Position = new(0,0,-6),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        root.AddChild(sprite);
        sprite.SetInstanceShaderParameter("dim",reduced);
        return sprite;
    }
}
