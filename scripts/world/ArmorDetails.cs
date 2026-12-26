using Godot;
using System;

// A single draw per rigid assembly. Profiles run clockwise as seen by the ride camera.
internal sealed class ArmorDetails : IDisposable
{
    private readonly SurfaceTool _mesh = new();
    internal static readonly Color Carbon = new("161e29"), Iron = new("465365"),
        Alloy = new("a2b0b8"), Brass = new("d59847"), Seal = new("0a101a");

    public ArmorDetails()
    {
        _mesh.Begin(Mesh.PrimitiveType.Triangles);
        _mesh.SetSmoothGroup(uint.MaxValue);
    }

    public void Dispose() => _mesh.Dispose();

    internal static FinishMap Finish(Color tint) =>
        tint == Carbon || tint == Seal ? FinishMap.Carbon : tint == Brass ? FinishMap.Copper :
        tint == Iron || tint == Alloy ? FinishMap.Alloy : FinishMap.Enamel;

    public void Plate(Color tint, float z, float depth, params Vector2[] profile)
    {
        tint = SurfaceMaps.WithFinish(tint,Finish(tint));
        Vector2 center = default;
        foreach (var p in profile) center += p;
        center /= profile.Length;
        var front = new Vector3(center.X,center.Y,z);
        float chamfer = Mathf.Min(.36f,depth*.38f);
        void Triangle(Vector3 a, Vector3 b, Vector3 c)
        {
            _mesh.AddVertex(a);
            _mesh.AddVertex(b);
            _mesh.AddVertex(c);
        }
        for (int i=0;i<profile.Length;i++)
        {
            Vector2 a = profile[i], b = profile[(i+1)%profile.Length];
            var l = new Vector3(a.X,a.Y,z-chamfer);
            var r = new Vector3(b.X,b.Y,z-chamfer);
            var u = new Vector3(a.X,a.Y,z).Lerp(front,.12f);
            var v = new Vector3(b.X,b.Y,z).Lerp(front,.12f);
            var back = Vector3.Forward*(depth-chamfer);
            _mesh.SetColor(tint);
            Triangle(front,u,v);
            _mesh.SetColor(tint.Lightened(.13f));
            Triangle(u,l,r);
            Triangle(u,r,v);
            _mesh.SetColor(tint.Darkened(.2f));
            Triangle(l,l+back,r+back);
            Triangle(l,r+back,r);
            Triangle(front+Vector3.Forward*depth,r+back,l+back);
        }
    }

    public void Bar(Color tint, float z, Vector2 a, Vector2 b, float width, float depth = 1)
    {
        var offset = (b-a).Normalized().Orthogonal()*(width*.5f);
        Plate(tint,z,depth,a-offset,b-offset,b+offset,a+offset);
    }

    public void Disc(Color tint, float z, Vector2 center, float radius, float depth = 1)
    {
        var ring = new Vector2[10];
        for (int i=0;i<ring.Length;i++)
            ring[i] = center+Vector2.FromAngle(-Mathf.Tau*i/ring.Length)*radius;
        Plate(tint,z,depth,ring);
    }

    public void Hinge(Vector2 p, float z, float radius)
    {
        Disc(Seal,z,p,radius,2);
        Disc(Alloy,z+.3f,p,radius*.79f,.55f);
        Disc(Iron,z+.56f,p,radius*.59f,.45f);
        Disc(Carbon,z+.77f,p,radius*.3f,.35f);
    }

    public ArrayMesh Bake()
    {
        _mesh.GenerateNormals();
        _mesh.Index();
        return _mesh.Commit();
    }
}

public sealed partial class PlaceholderModels
{
    private readonly ShaderMaterial _hardware = SurfaceMaps.Armor(GD.Load<Shader>("res://scripts/world/Hardware.gdshader"));

    internal void Fit(Node3D parent, ArrayMesh mesh, bool castShadow = true) =>
        parent.AddChild(new MeshInstance3D { Mesh = mesh, MaterialOverride = _hardware,
            CastShadow = castShadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off });
}
