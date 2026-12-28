using Godot;

// A projectile enters the tree before its owner sets gravity or guidance.
// Read the completed shot on its first render tick, then follow actual motion.
internal partial class ProjectileModel : Node3D
{
    private Node3D _fins;
    private MeshInstance3D _wake;
    private bool _returning;
    private bool _passed;
    private Vector2 _previousOffset;
    private float _age, _sample;
    internal readonly Vector2[] History = new Vector2[10];
    internal int Samples { get; private set; }
    internal bool Fresh => _wake == null;
    internal Color Tail { get; private set; }
    internal bool Coils { get; private set; }

    // Work in the moving rider's frame. A returning blade, guided round or
    // weaving shot can cross the screen several times, but gets one pass.
    internal void ListenForPass(Vector2 offset, float dt, GameAudio audio)
    {
        if (_passed) return;
        var from = _previousOffset;
        _previousOffset = offset;
        if (Fresh || dt <= 0) return;
        var step = offset - from;
        if (from.Dot(step) >= 0 || offset.Dot(step) < 0) return;
        float speed = step.Length()/dt;
        if (speed < 75 || speed > 1800) return;
        // Wait for closest approach. Leave the entire rotating 16x28 hull
        // plus the 6x6 round clear for the separate impact and shield cues.
        var closest = offset.Slide(step.Normalized());
        if (closest.LengthSquared() is < 21*21 or > 52*52) return;
        _passed = true;
        audio.NearMiss(closest, step/dt);
    }

    internal void Follow(PlaceholderModels models, BulletProjectile shot, float dt, GameSettings settings, Vector2 projected)
    {
        bool reduced = settings.ReducedMotion;
        if (_wake == null)
        {
            _returning = shot.ReverseAfter>0;
            Coils = shot.Weave!=0 || _returning;
            Tail = new Color(shot.ArcGravity!=0 ? "ff832e" : shot.SeekTarget!=null ? "ff3271"
                : _returning ? "ff5444" : shot.Weave!=0 ? "fc4461" : "ff4933");
            _fins = new Node3D();
            AddChild(_fins);
            _wake = models.BuildShot(this,_fins,shot);
        }
        _age += dt;
        Rotation = new(0,0,-shot.TravelDirection.Angle());
        if (_returning) _fins.Rotation = new(0,0,_age*(reduced ? 0 : 16));
        else if (shot.ArcGravity!=0) _fins.Rotation = new(0,0,reduced ? 0 : _age*8);
        else if (shot.SeekTarget!=null) _fins.Scale = new(1,1+(reduced ? 0 : .15f*Mathf.Sin(_age*21)),1);
        float length = Mathf.Clamp(shot.Speed*.038f,8,16)*(reduced ? .55f : 1);
        _wake.Scale = new(length,9,1);
        _wake.Position = new(-length*.5f,0,-2);
        _wake.Transparency = settings.ReducedFlash ? .65f : 0;
        if (reduced) { Samples = 0; return; }
        // Fixed travel samples follow the actual integrated parabola, steering,
        // helix or reversal. Never rotate the entire wake with the new tangent.
        if (Samples==0 || _age-_sample>=.013f)
        {
            _sample = _age;
            Samples = Mathf.Min(Samples+1,History.Length);
            for (int i=Samples-1;i>0;i--) History[i] = History[i-1];
        }
        // Between samples the head still has to meet the round at high frame rates.
        History[0] = projected;
    }
}

public sealed partial class PlaceholderModels
{
    private readonly ShaderMaterial _tracer = new() { Shader = GD.Load<Shader>("res://scripts/world/Tracer.gdshader") };

    internal MeshInstance3D BuildShot(Node3D root, Node3D fins, BulletProjectile shot)
    {
        var wake = new MeshInstance3D { Mesh = _halo, MaterialOverride = _tracer,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        root.AddChild(wake);
        var red = _lighting.Lens(Red);
        var hot = _lighting.Lens(new("fff3bf"));
        bool mortar = shot.ArcGravity!=0, recall = shot.ReverseAfter>0;
        bool guided = shot.SeekTarget!=null, helix = shot.Weave!=0;
        // All attacks keep the same hot center on the six-unit collision box.
        Hull(root,default,new(mortar ? 8 : 9,7.5f,7),Ink).MaterialOverride = _optic;
        Hull(root,new(1.5f,0,3.6f),new(3.4f,2.6f,2),Ice).MaterialOverride = hot;
        for (int s=-1;s<=1;s+=2)
        {
            if (recall)
            {
                Hull(fins,new(s*4,0,1),new(7,3.6f,3),Steel,.16f);
                Hull(fins,new(s*6,s*2,2),new(2,7,3),Red,-.35f).MaterialOverride = red;
            }
            else if (guided)
            {
                Hull(fins,new(-4,s*3,1),new(8,2.5f,4),Steel,-s*.58f);
                Hull(fins,new(-6,s*4.5f,3),new(4,1.5f,2),Red,-s*.58f).MaterialOverride = red;
            }
            else if (mortar)
                Hull(fins,new(0,s*3.5f,2),new(7,2.6f,6),Steel);
            else if (helix)
                Hull(fins,new(-5,s*2.5f,3),new(7,1.5f,2),Ice,-s*.36f).MaterialOverride = red;
        }
        return wake;
    }
}
