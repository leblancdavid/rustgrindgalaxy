using Godot;
using System;

// A single draw per rigid assembly. Profiles run clockwise as seen by the ride camera.
internal sealed class ArmorDetails : IDisposable
{
    // Front-face patterns in Hardware.gdshader. The sides and bevel stay bare.
    internal enum Mark { None, Courier, Intake, Runner, Dial, Bolt=(int)PanelPrint.Bolt, Bezel=(int)PanelPrint.Bezel }

    private readonly SurfaceTool _mesh = new();
    private readonly bool _paired;
    internal static readonly Color Carbon = new("161e29"), Iron = new("465365"),
        Alloy = new("a2b0b8"), Brass = new("d59847"), Seal = new("0a101a");

    // Paired fittings share one joint and draw. Profiles that reach the
    // centerline form a single solid with a beveled face on each end.
    public ArmorDetails(bool paired = false)
    {
        _paired = paired;
        _mesh.Begin(Mesh.PrimitiveType.Triangles);
        _mesh.SetSmoothGroup(uint.MaxValue);
        _mesh.SetUV(default);
        _mesh.SetUV2(default);
    }

    public void Dispose() => _mesh.Dispose();

    // Unmarked parts can carry shader-specific detail in the same draw.
    public void SetSurfaceData(Vector2 data) => _mesh.SetUV2(data);

    internal static FinishMap Finish(Color tint) =>
        tint == Carbon || tint == Seal ? FinishMap.Carbon : tint == Brass ? FinishMap.Copper :
        tint == Iron || tint == Alloy ? FinishMap.Alloy : FinishMap.Enamel;

    // A closed unit mesh already has both sides. Tint its underside in the
    // same batch so the color follows the curve without a second shell.
    public void Solid(Mesh shape, Vector3 center, Vector3 size, Color top, Color bottom)
    {
        _mesh.SetSmoothGroup(0);
        foreach (var point in shape.GetFaces())
        {
            var paint = bottom.Lerp(top,Mathf.SmoothStep(-.24f,.11f,point.Y));
            _mesh.SetColor(SurfaceMaps.WithFinish(paint,FinishMap.Enamel));
            _mesh.AddVertex(center+point*size);
        }
        _mesh.SetSmoothGroup(uint.MaxValue);
    }

    public void Plate(Color tint, float z, float depth, params Vector2[] profile) =>
        Panel(tint,z,depth,Mark.None,default,default,profile);

    public void Panel(Color tint, float z, float depth, Mark mark, Vector2 origin, Vector2 halfSize,
        params Vector2[] profile) => Extrude(tint,z,depth,mark,origin,halfSize,profile,false);

    private void Extrude(Color tint, float z, float depth, Mark mark, Vector2 origin, Vector2 halfSize,
        Vector2[] profile, bool round)
    {
        tint = SurfaceMaps.WithFinish(tint,Finish(tint));
        Vector2 center = default;
        float area = 0;
        float chamfer = Mathf.Min(.26f,(_paired ? Mathf.Min(z,depth) : depth)*.3f);
        for (int i=0;i<profile.Length;i++)
        {
            center += profile[i];
            var next = profile[(i+1)%profile.Length];
            area += profile[i].Cross(next);
            chamfer = Mathf.Min(chamfer,.2f*profile[i].DistanceTo(next));
        }
        // An X-mirrored claw or fin still needs an outward-facing cap.
        if (area>0) Array.Reverse(profile);
        center /= profile.Length;
        var front = new Vector3(center.X,center.Y,z);
        // A fixed-width return keeps a long, narrow rail from growing bright
        // triangular ends. Limit the miter at the points of fins and crests.
        Vector3 Inset(int i)
        {
            var p = profile[i];
            var incoming = (p-profile[(i+profile.Length-1)%profile.Length]).Normalized();
            var outgoing = (profile[(i+1)%profile.Length]-p).Normalized();
            var inward = (incoming+outgoing).Orthogonal();
            var q = p+inward*(chamfer/Mathf.Max(.5f,1+incoming.Dot(outgoing)));
            return new(q.X,q.Y,z);
        }
        bool through = _paired && depth >= z;
        void Vertex(Vector3 v, bool marked)
        {
            if (marked) _mesh.SetUV((new Vector2(v.X,v.Y)-origin)/halfSize);
            _mesh.AddVertex(v);
        }
        static Vector3 Far(Vector3 p) => new(p.X,p.Y,-p.Z);
        void Triangle(Vector3 a, Vector3 b, Vector3 c, bool marked = false, bool wall = false)
        {
            if (marked) _mesh.SetUV2(new((float)mark,0));
            Vertex(a,marked);
            Vertex(b,marked);
            Vertex(c,marked);
            // Reflection reverses the winding. A through wall already spans both faces.
            if (_paired && !(wall && through))
            {
                Vertex(Far(a),marked);
                Vertex(Far(c),marked);
                Vertex(Far(b),marked);
            }
            if (marked)
            {
                _mesh.SetUV2(default);
                _mesh.SetUV(default);
            }
        }
        var back = Vector3.Forward*(through ? 2*(z-chamfer) : depth-chamfer);
        var u = Inset(0);
        for (int i=0;i<profile.Length;i++)
        {
            Vector2 a = profile[i], b = profile[(i+1)%profile.Length];
            var l = new Vector3(a.X,a.Y,z-chamfer);
            var r = new Vector3(b.X,b.Y,z-chamfer);
            var v = Inset((i+1)%profile.Length);
            _mesh.SetColor(tint);
            Triangle(front,u,v,mark!=Mark.None);
            // The lip and wall of a machined ring catch separate highlights.
            if (round) _mesh.SetSmoothGroup(1);
            _mesh.SetColor(tint.Lightened(.035f));
            Triangle(u,l,r);
            Triangle(u,r,v);
            if (round) _mesh.SetSmoothGroup(2);
            _mesh.SetColor(tint.Darkened(.14f));
            Triangle(l,l+back,r+back,wall:true);
            Triangle(l,r+back,r,wall:true);
            if (round) _mesh.SetSmoothGroup(uint.MaxValue);
            if (!through) Triangle(front+Vector3.Forward*depth,r+back,l+back);
            u = v;
        }
    }

    public void Bar(Color tint, float z, Vector2 a, Vector2 b, float width, float depth = 1)
    {
        var offset = (b-a).Normalized().Orthogonal()*(width*.5f);
        Plate(tint,z,depth,a-offset,b-offset,b+offset,a+offset);
    }

    public void Grille(Color tint, float z, float depth, Vector2 center, float width, float height)
    {
        float x = width*.5f, y = height*.5f, corner = Mathf.Min(x,y)*.48f;
        Panel(tint,z,depth,Mark.Intake,center,new(x*.91f,y*.81f),
            center+new Vector2(-x+corner,y),center+new Vector2(x-corner,y),center+new Vector2(x,y-corner),
            center+new Vector2(x,-y+corner),center+new Vector2(x-corner,-y),center+new Vector2(-x+corner,-y),
            center+new Vector2(-x,-y+corner),center+new Vector2(-x,y-corner));
    }

    public void Disc(Color tint, float z, Vector2 center, float radius, float depth = 1, Mark mark = Mark.None)
    {
        var ring = new Vector2[radius >= 3.5f ? 32 : radius >= 2 ? 24 : radius >= 1.3f ? 16 : 12];
        for (int i=0;i<ring.Length;i++)
            ring[i] = center+Vector2.FromAngle(-Mathf.Tau*i/ring.Length)*radius;
        Extrude(tint,z,depth,mark,center,Vector2.One*radius,ring,true);
    }

    public void Hinge(Vector2 p, float z, float radius, float depth = 2)
    {
        Disc(Seal,z,p,radius,depth);
        Disc(Alloy,z+.22f,p,radius*.82f,.5f,radius>=2.6f ? Mark.Bezel : Mark.None);
        Disc(Iron,z+.34f,p,radius*.59f,.32f,Mark.Bolt);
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

    internal MeshInstance3D Fit(Node3D parent, ArrayMesh mesh, bool castShadow = true)
    {
        var part = new MeshInstance3D { Mesh = mesh, MaterialOverride = _hardware,
            CastShadow = castShadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off };
        parent.AddChild(part);
        return part;
    }
}
