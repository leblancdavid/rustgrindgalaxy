using Godot;
using System;

// A single draw per rigid assembly. Profiles run clockwise as seen by the ride camera.
internal sealed class ArmorDetails : IDisposable
{
    // Front-face patterns in Hardware.gdshader. The sides and bevel stay bare.
    internal enum Mark
    {
        None, Courier, Intake, Runner, Glass, Lens, Bolt=(int)PanelPrint.Bolt, Bezel=(int)PanelPrint.Bezel,
        Dial=(int)PanelPrint.Gauge, Sunstone=(int)PanelPrint.Sunstone,
        Cheek=(int)PanelPrint.Cheek, Stitch=(int)PanelPrint.Stitch, Unit=(int)PanelPrint.Unit
    }

    private readonly SurfaceTool _mesh = new();
    private readonly bool _paired;
    private readonly FinishMap _paint;
    internal static readonly Color Carbon = new("161e29"), Iron = new("465365"),
        Alloy = new("a2b0b8"), Brass = new("d59847"), Seal = new("0a101a");

    // Paired fittings share one joint and draw. Profiles that reach the
    // centerline form a single solid with a beveled face on each end.
    public ArmorDetails(bool paired = false, FinishMap paint = FinishMap.Enamel)
    {
        _paired = paired;
        _paint = paint;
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

    // A section runs from the aft end to the nose, with returns for hollow
    // bells. A nonzero lead sweeps the same section along a tapered screw.
    // These are complete rings; paired assemblies supply both shaft centers.
    public void Turned(Color tint, Vector3 center, params (float X,float Radius)[] section) =>
        Turned(tint,center,0,0,section);

    public void Turned(Color tint, Vector3 center, float lead, float taper,
        params (float X,float Radius)[] section)
    {
        const int sides = 24;
        _mesh.SetColor(SurfaceMaps.WithFinish(tint,Finish(tint)));
        int steps = lead==0 ? sides : sides*3;
        Vector3 Point(int k,int i)
        {
            var (x,r) = section[k];
            var d = Vector2.FromAngle((i%sides)*Mathf.Tau/sides);
            float travel = lead*i/sides;
            r *= 1-travel*taper;
            return center+new Vector3(x+travel,d.X*r,d.Y*r);
        }
        for (int k=1;k<section.Length;k++)
        {
            // Smooth around a barrel but preserve every shoulder in its profile.
            _mesh.SetSmoothGroup((uint)(10+k));
            var a = Point(k-1,0);
            var b = Point(k,0);
            for (int i=1;i<=steps;i++)
            {
                var c = Point(k,i);
                var d = Point(k-1,i);
                if (b!=c) { _mesh.AddVertex(a); _mesh.AddVertex(b); _mesh.AddVertex(c); }
                if (a!=d) { _mesh.AddVertex(a); _mesh.AddVertex(c); _mesh.AddVertex(d); }
                a = d;
                b = c;
            }
        }
        _mesh.SetSmoothGroup(uint.MaxValue);
        if (lead==0) return;
        // The two cut ends of a helical blade face opposite directions.
        // Cap the convex section so the shaft cannot show through the root.
        for (int k=2;k<section.Length;k++)
        {
            _mesh.AddVertex(Point(0,0));
            _mesh.AddVertex(Point(k,0));
            _mesh.AddVertex(Point(k-1,0));
            _mesh.AddVertex(Point(0,steps));
            _mesh.AddVertex(Point(k-1,steps));
            _mesh.AddVertex(Point(k,steps));
        }
    }

    public void Plate(Color tint, float z, float depth, params Vector2[] profile) =>
        Panel(tint,z,depth,Mark.None,default,default,profile);

    // A dark gasket and a narrow metal band follow every bend of a deep
    // housing. Taper the inner lip toward the mount on the underlying armor.
    public void TrimmedPlate(Color tint, Color trim, float z, float depth, params Vector2[] profile) =>
        Extrude(tint,z,depth,Mark.None,default,default,profile,false,trim);

    public void Panel(Color tint, float z, float depth, Mark mark, Vector2 origin, Vector2 halfSize,
        params Vector2[] profile) => Extrude(tint,z,depth,mark,origin,halfSize,profile,false);

    private void Extrude(Color tint, float z, float depth, Mark mark, Vector2 origin, Vector2 halfSize,
        Vector2[] profile, bool round, Color? trim = null)
    {
        var finish = Finish(tint);
        // Keep the plate seams off stencils, glass, pinstripes and the bezels.
        tint = SurfaceMaps.WithFinish(tint,finish==FinishMap.Enamel && mark==Mark.None && profile.Length>4 ? _paint : finish);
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
            if (marked)
            {
                var uv = (new Vector2(v.X,v.Y)-origin)/halfSize;
                if (_paired && mark==Mark.Unit && v.Z<0) uv.X = -uv.X;
                _mesh.SetUV(uv);
            }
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
            var endL = l+back;
            var endR = r+back;
            if (trim is { } band)
            {
                var hub = front+Vector3.Forward*depth;
                endL = endL.Lerp(hub,.18f);
                endR = endR.Lerp(hub,.18f);
                void Strip(float t,Color paint)
                {
                    var a1 = l.Lerp(endL,t);
                    var b1 = r.Lerp(endR,t);
                    _mesh.SetColor(paint);
                    Triangle(l,a1,b1);
                    Triangle(l,b1,r);
                    l = a1;
                    r = b1;
                }
                Strip(.29f,tint);
                Strip(.24f,SurfaceMaps.WithFinish(band,Finish(band)));
                Strip(.4f,SurfaceMaps.WithFinish(Seal,FinishMap.Carbon));
                _mesh.SetColor(tint.Darkened(.24f));
            }
            Triangle(l,endL,endR,wall:true);
            Triangle(l,endR,r,wall:true);
            if (round) _mesh.SetSmoothGroup(uint.MaxValue);
            if (!through) Triangle(front+Vector3.Forward*depth,endR,endL);
            u = v;
        }
    }

    public void Bar(Color tint, float z, Vector2 a, Vector2 b, float width, float depth = 1)
    {
        var offset = (b-a).Normalized().Orthogonal()*(width*.5f);
        Plate(tint,z,depth,a-offset,b-offset,b+offset,a+offset);
    }

    // Span the two side panels with a single reflection across a raked windscreen.
    public void Windscreen(Color tint, Vector2 top, Vector2 sill, float halfWidth)
    {
        _mesh.SetColor(SurfaceMaps.WithFinish(tint,FinishMap.Enamel));
        SetSurfaceData(new((float)Mark.Glass,0));
        void Corner(Vector2 xy, int side, int height)
        {
            _mesh.SetUV(new(-side,height));
            _mesh.AddVertex(new(xy.X,xy.Y,side*halfWidth));
        }
        Corner(top,1,1); Corner(top,-1,1); Corner(sill,-1,-1);
        Corner(top,1,1); Corner(sill,-1,-1); Corner(sill,1,-1);
        _mesh.SetUV(default);
        SetSurfaceData(default);
    }

    // Keep a narrow strip of light in the hardware draw, including on
    // mirrored parts. The hardware shader shades the bevel separately.
    public void Strip(Color tint,float z,Vector2 a,Vector2 b,float width)
    {
        SetSurfaceData(new(0,1));
        Bar(tint,z,a,b,width);
        SetSurfaceData(default);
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

    // Six planes meet along a short ridge. Seat the perimeter in a solid
    // fitting so the stone and its reflected twin stay on the same hinge.
    public void Jewel(Color tint,float z,Vector2 start,Vector2 end,float width,float rise)
    {
        var across = (end-start).Normalized().Orthogonal()*(width*.5f);
        var center = start.Lerp(end,.44f);
        Vector3 Point(Vector2 p,float h=0) => new(p.X,p.Y,z+h);
        var a = Point(start);
        var b = Point(end);
        var l = Point(center-across);
        var r = Point(center+across);
        var u = Point(start.Lerp(end,.26f),rise);
        var v = Point(start.Lerp(end,.63f),rise);
        _mesh.SetColor(SurfaceMaps.WithFinish(tint,FinishMap.Prism));
        void Facet(Vector3 p,Vector3 q,Vector3 t)
        {
            _mesh.AddVertex(p);
            _mesh.AddVertex(q);
            _mesh.AddVertex(t);
            if (!_paired) return;
            _mesh.AddVertex(new(p.X,p.Y,-p.Z));
            _mesh.AddVertex(new(t.X,t.Y,-t.Z));
            _mesh.AddVertex(new(q.X,q.Y,-q.Z));
        }
        Facet(a,l,u);
        Facet(l,v,u);
        Facet(l,b,v);
        Facet(b,r,v);
        Facet(v,r,u);
        Facet(u,r,a);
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
    internal static ArrayMesh FreightCase(bool worn = false)
    {
        using var crate = new ArmorDetails(paired:worn);
        crate.Solid(Casting,default,new(24,20,18),new("f28b42"),new("a74f31"));
        for (int s=-1;s<=1;s+=2)
        {
            crate.Bar(ArmorDetails.Iron,9.6f,new(s*8.6f,-10),new(s*8.6f,10),3,19.2f);
            crate.Bar(ArmorDetails.Brass,10,new(s*8.6f,-3),new(s*8.6f,3),3.4f,1);
            crate.Disc(ArmorDetails.Alloy,10.2f,new(s*8.6f,0),1.3f,1,ArmorDetails.Mark.Bolt);
        }
        crate.Panel(ArmorDetails.Carbon,9.4f,2,ArmorDetails.Mark.Courier,default,new(6,3.6f),
            new(-6.5f,5),new(6.5f,5),new(6.5f,-5),new(-6.5f,-5));
        crate.Jewel(GameUi.Cyan,9.7f,new(0,-2.5f),new(0,2.5f),3.2f,1.2f);
        if (worn) crate.Bar(ArmorDetails.Seal,10,new(-10,7),new(10,7),4.6f,2);
        return crate.Bake();
    }

    private readonly ShaderMaterial _hardware = SurfaceMaps.Armor(GD.Load<Shader>("res://scripts/world/Hardware.gdshader"));

    internal MeshInstance3D Fit(Node3D parent, ArrayMesh mesh, bool castShadow = true)
    {
        var part = new MeshInstance3D { Mesh = mesh, MaterialOverride = _hardware,
            CastShadow = castShadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off };
        parent.AddChild(part);
        return part;
    }
}
