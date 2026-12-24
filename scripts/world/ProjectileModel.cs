using Godot;

// A projectile enters the tree before its owner sets gravity or guidance.
// Read the completed shot on its first render tick, then follow actual motion.
internal partial class ProjectileModel : Node3D
{
    private Node3D _fins;
    private MeshInstance3D _wake;
    private bool _returning;
    private float _age;

    internal void Follow(PlaceholderModels models, BulletProjectile shot, float dt, bool reduced)
    {
        if (_wake == null)
        {
            _returning = shot.ReverseAfter>0;
            _fins = new Node3D();
            AddChild(_fins);
            _wake = models.BuildShot(this,_fins,shot);
        }
        _age += dt;
        Rotation = new(0,0,-shot.TravelDirection.Angle());
        if (_returning) _fins.Rotation = new(0,0,_age*(reduced ? 4 : 16));
        float length = Mathf.Clamp(shot.Speed*.068f,10,29)*(reduced ? .55f : 1);
        _wake.Scale = new(length,9,1);
        _wake.Position = new(-length*.5f,0,-2);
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
