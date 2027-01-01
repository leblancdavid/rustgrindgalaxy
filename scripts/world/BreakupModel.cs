using Godot;
using System.Collections.Generic;

// The 2D effect owns lifetime and damage. These fragments are collision-free.
internal partial class BreakupModel : Node3D
{
    private readonly record struct Fragment(MeshInstance3D Part, Basis Rest, Vector3 Offset, Vector3 Velocity);
    private readonly List<Fragment> _fragments = new();
    private MeshInstance3D _blast;
    private readonly List<(MeshInstance3D Sprite,float Delay,Color Tint)> _secondary = new();
    private float _age, _travel;
    private bool _dim, _still;
    private enum Pattern { Ground, Air, Shatter, Bomb, Guardian }
    private Pattern _pattern;
    private Color _heat;

    internal void Assemble(PlaceholderModels models, Node3D hull, GameSettings settings, EnemyBase source)
    {
        _still = settings.ReducedMotion;
        _travel = _still ? .32f : 1;
        _dim = settings.ReducedFlash;
        _pattern = source switch
        {
            CombatDroneEnemy { IsGuardian:true } => Pattern.Guardian,
            BombBot => Pattern.Bomb,
            BiomeMob { Species.Body: MobBody.Beetle or MobBody.Crystal or MobBody.Mask } => Pattern.Shatter,
            DroneEnemy or CombatDroneEnemy or BiomeMob { IsFlyer:true } => Pattern.Air,
            _ => Pattern.Ground
        };
        _heat = _pattern switch
        {
            Pattern.Air => new("69daff"), Pattern.Shatter => new("df9bff"),
            Pattern.Bomb => new("ff4c24"), Pattern.Guardian => new("ffda65"), _ => new("ff9944")
        };
        _blast = models.Blast(this,settings.ReducedFlash);
        _blast.SetInstanceShaderParameter("plasma",_heat);
        if (!_still)
        {
            _blast.Scale *= _pattern switch
            {
                Pattern.Guardian => 1.62f, Pattern.Bomb => 1.34f, Pattern.Shatter => .75f, _ => 1
            };
            if (_pattern==Pattern.Guardian)
            {
                Name = "GuardianBreakup";
                for (int i=0;i<3;i++)
                {
                    var spark = models.Blast(this,_dim);
                    spark.Name = $"Detonation{i}";
                    spark.Position = new(i==2 ? 0 : i==0 ? -36 : 33,i==1 ? -9 : 18,4+i);
                    spark.Scale *= i==2 ? 1.47f : .82f;
                    var tint = i==2 ? _heat : new Color("6dfaff");
                    spark.SetInstanceShaderParameter("plasma",tint);
                    _secondary.Add((spark,.12f+i*.12f,tint));
                }
            }
        }
        if (hull!=null) Collect(hull,hull.GlobalPosition,models,_still ? 2 : _pattern==Pattern.Guardian ? 12 : 6);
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
        if (!_still)
        {
            var ray = Vector2.FromAngle(i*2.4f);
            velocity = _pattern switch
            {
                Pattern.Air => new(velocity.X*1.32f,velocity.Y*.42f-37,velocity.Z),
                Pattern.Shatter => new(ray.X*145,ray.Y*145+64,velocity.Z),
                Pattern.Bomb => velocity*1.54f,
                Pattern.Guardian => new(ray.X*165,ray.Y*117+144,velocity.Z),
                _ => velocity
            };
        }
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
        float lifetime = _secondary.Count==0 ? .55f : .93f;
        if (_age>=lifetime) { Visible = false; return; }
        float t = _age/lifetime;
        void Detonate(MeshInstance3D blast,float age,Color tint)
        {
            blast.Visible = age is >=0 and <.55f;
            if (!blast.Visible) return;
            blast.SetInstanceShaderParameter("age",age/.55f);
            if (_dim || lights==null || age>.4f) return;
            float heat = 1-Mathf.SmoothStep(.024f,.4f,age);
            // The first flash takes the charge color of this detonation.
            // Cool to the ember color as the panels emerge from the smoke.
            var glow = tint.Lerp(new Color("ff6026"),Mathf.SmoothStep(.09f,.32f,age));
            lights.Offer(blast.GlobalPosition,glow,92+65*heat,8.2f*heat);
        }
        Detonate(_blast,_age,_heat);
        foreach (var (blast,delay,tint) in _secondary)
        {
            Detonate(blast,_age-delay,tint);
            if (_age>=delay && _age-dt<delay) feedback?.BlastParticles(blast.GlobalPosition);
        }
        for (int i=0;i<_fragments.Count;i++)
        {
            var f = _fragments[i];
            var spin = new Basis(new Vector3(.4f,.6f,i%2==0 ? 1 : -1).Normalized(),_age*(6+i)*_travel);
            var shift = f.Velocity*_age + Vector3.Down*((_secondary.Count==0 ? 310 : 192)*_age*_age);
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
