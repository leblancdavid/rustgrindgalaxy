using Godot;

// A projectile enters the tree before its owner sets gravity or guidance.
// Read the completed shot on its first render tick, then follow actual motion.
internal partial class ProjectileModel : Node3D
{
    private Node3D _fins;
    private MeshInstance3D _wake;
    private bool _returning;
    private float _age, _fraction;
    private Vector2 _anchor;
    internal readonly Vector2[] History = new Vector2[10];
    internal int Samples { get; private set; }
    internal bool Fresh => _wake == null;
    internal Color Tail { get; private set; }
    internal bool Coils { get; private set; }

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
            _wake.SetInstanceShaderParameter("tint",Tail);
        }
        _age += dt;
        Rotation = new(0,0,-shot.TravelDirection.Angle());
        if (_returning) _fins.Rotation = new(0,0,_age*(reduced ? 0 : 16));
        else if (shot.ArcGravity!=0) _fins.Rotation = new(0,0,reduced ? 0 : _age*8);
        else if (shot.SeekTarget!=null) _fins.Scale = new(1,1+(reduced ? 0 : .15f*Mathf.Sin(_age*21)),1);
        // Align the leading light with the same projected center as the long
        // trail. A fixed Z offset would shift it off the round on a tilted lens.
        var head = new Vector3(projected.X,-projected.Y,CombatFeedback.FrontDepth);
        _wake.Position = Basis.Transposed()*(head-Position);
        _wake.Transparency = settings.ReducedFlash ? .65f : 0;
        if (reduced) { Samples = 0; return; }
        SamplePath(projected,dt);
    }

    // Store the nine preceding ticks at 60 Hz. Sample across a slow frame
    // and keep the live nose separate from the last completed time interval.
    internal void SamplePath(Vector2 projected,float dt)
    {
        float ticks = dt*60;
        if (Samples==0 || ticks>=History.Length)
        {
            Samples = 1;
            _anchor = projected;
            _fraction = 0;
        }
        else
        {
            _fraction += ticks;
            while (_fraction>=1)
            {
                _fraction -= 1;
                Samples = Mathf.Min(Samples+1,History.Length);
                for (int i=Samples-1;i>1;i--) History[i] = History[i-1];
                History[1] = _anchor;
                _anchor = History[0].Lerp(projected,1-_fraction/ticks);
            }
        }
        History[0] = projected;
    }

    internal Vector2 TrailPoint(int i) => i==0 ? History[0] :
        History[i].Lerp(i==1 ? _anchor : History[i-1],_fraction);
}

public sealed partial class PlaceholderModels
{
    private readonly ShaderMaterial _tracer = new() {
        Shader = GD.Load<Shader>("res://scripts/world/Tracer.gdshader"), RenderPriority = 2 };

    internal MeshInstance3D BuildShot(Node3D root, Node3D fins, BulletProjectile shot)
    {
        var wake = new MeshInstance3D { Mesh = _halo, MaterialOverride = _tracer, Scale = new(17,17,1),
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
