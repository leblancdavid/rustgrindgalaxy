using Godot;
using System.Collections.Generic;

public sealed partial class PlaceholderModels
{
    private ArrayMesh _armor;
    private static ArrayMesh _quartz, _leaf, _kelpBlade;
    private static ArrayMesh _cowl, _helmet, _glass, _vest, _shoulder, _bracer, _pad;
    private ArrayMesh _dome, _pod, _horn, _muzzle, _barrel;
    private SphereMesh _orb;
    private readonly Dictionary<(Mesh,float),ArrayMesh> _pairs = new();

    private Mesh ChassisMesh(MobShape shape) => shape switch
    {
        MobShape.Orb => _orb ??= new SphereMesh { Radius=.5f,Height=1,Rings=10,RadialSegments=24 },
        MobShape.Cylinder => _barrel ??= ShellProfile(false,(-.5f,0,0),(-.5f,.43f,0),(-.48f,.48f,0),
            (-.43f,.5f,0),(.43f,.5f,0),(.48f,.48f,0),(.5f,.43f,0),(.5f,0,0)),
        MobShape.Shard => Quartz, MobShape.Fin => Leaf,
        MobShape.Cowl => Casing,
        MobShape.Helmet => Helmet, MobShape.Chest => Breastplate, MobShape.Bracer => Bracer,
        MobShape.Shoulder => ShoulderCap, MobShape.Lens => LensShell,
        MobShape.Muzzle => _muzzle ??= ShellProfile(false,(-.5f,0,0),(-.5f,.41f,0),(-.42f,.48f,0),
            (-.32f,.49f,0),(.19f,.49f,0),(.23f,.46f,0),(.28f,.5f,0),(.39f,.5f,0),(.48f,.46f,0),
            (.5f,.42f,0),(.5f,.35f,0),(.42f,.31f,0),(.1f,.3f,0),(.1f,0,0)),
        MobShape.Dome => _dome ??= ShellProfile(false,(-.5f,0,0),(-.48f,.39f,0),(-.42f,.47f,0),
            (-.31f,.5f,0),(-.16f,.49f,0),(.04f,.453f,0),(.21f,.39f,0),(.36f,.29f,0),(.46f,.16f,0),(.5f,0,0)),
        MobShape.Pod => _pod ??= ShellProfile(true,(-.5f,0,0),(-.45f,.31f,0),(-.31f,.46f,0),
            (-.12f,.5f,0),(.13f,.44f,0),(.35f,.24f,0),(.5f,0,0)),
        MobShape.Horn => _horn ??= ShellProfile(false,(-.5f,0,-.1f),(-.46f,.37f,-.1f),
            (-.23f,.4f,-.1f),(.09f,.32f,-.03f),(.34f,.18f,.16f),(.5f,0,.5f)),
        _ => _armor ??= ArmorMesh()
    };

    // Two identical, Z-symmetric parts in one draw. A warning quad may have
    // mirrored UVs via negative X scale; measure unsigned depth for the pair.
    private void PairAcrossHull(MeshInstance3D part)
    {
        var source = part.Mesh;
        float spacing = 2*part.Position.Z/part.Basis.Z.Length();
        if (!_pairs.TryGetValue((source,spacing),out var pair))
        {
            using var mesh = new SurfaceTool();
            mesh.AppendFrom(source,0,Transform3D.Identity);
            mesh.AppendFrom(source,0,new Transform3D(Basis.Identity,Vector3.Forward*spacing));
            _pairs[(source,spacing)] = pair = mesh.Commit();
        }
        part.Mesh = pair;
    }

    // The cross-section is a superellipse: 2 gives a circle, higher powers
    // leave flatter panels between the rounded corners. Offset sweeps the
    // centerline forward or back without moving the part's mounting point.
    private static ArrayMesh ShellProfile(bool horizontal, params (float Height,float Radius,float Offset)[] rings) =>
        Sweep(24,2,horizontal,rings);

    private static ArrayMesh Sweep(int sides, float power, bool horizontal,
        params (float Height,float Radius,float Offset)[] rings) =>
        Sweep(sides,power,horizontal,false,rings);

    private static ArrayMesh Sweep(int sides, float power, bool horizontal, bool shortEnds,
        params (float Height,float Radius,float Offset)[] rings)
    {
        using var mesh = new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);
        if (shortEnds) mesh.SetUV2(new(2,1)); // Enamel limits the return along local Y.
        var section = new Vector2[sides];
        for (int i=0;i<sides;i++)
        {
            var d = Vector2.FromAngle(i*Mathf.Tau/sides);
            float norm = Mathf.Pow(Mathf.Abs(d.X),power)+Mathf.Pow(Mathf.Abs(d.Y),power);
            section[i] = d/Mathf.Pow(norm,1/power);
        }
        Vector3 Point(int ring,int index)
        {
            var (y,r,x) = rings[ring];
            var arc = section[index%sides]*r;
            return horizontal ? new(y,-arc.X,arc.Y) : new(x+arc.X,y,arc.Y);
        }
        for (int i=1;i<rings.Length;i++)
        {
            // Keep the caps flat and let the highlight roll over the walls.
            mesh.SetSmoothGroup(rings[i].Height == rings[i-1].Height ? uint.MaxValue : 0);
            for (int j=0;j<sides;j++)
            {
                var a = Point(i-1,j);
                var c = Point(i,j+1);
                if (i>1) { mesh.AddVertex(a); mesh.AddVertex(Point(i-1,j+1)); mesh.AddVertex(c); }
                if (i<rings.Length-1) { mesh.AddVertex(a); mesh.AddVertex(c); mesh.AddVertex(Point(i,j)); }
            }
        }
        mesh.GenerateNormals();
        mesh.Index();
        return mesh.Commit();
    }

    // Six unequal crown facets meet at an off-center point. The base and tip
    // still span exactly one unit, so the same cut fits ore, lamps and debris.
    internal static ArrayMesh Quartz => _quartz ??= CutQuartz();
    private static ArrayMesh Leaf => _leaf ??= FoldedLeaf();
    private static ArrayMesh KelpBlade => _kelpBlade ??= FoldedLeaf(true);

    // The pickup spins through a full turn. Stagger the crown facets by half
    // a step so the highlights travel around one closed, double-ended stone.
    private static ArrayMesh CutGem()
    {
        using var mesh = new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);
        mesh.SetSmoothGroup(uint.MaxValue);
        const int count = 8;
        Vector3 Ring(int i,bool crown)
        {
            var p = Vector2.FromAngle((i%count+(crown ? .5f : 0))*Mathf.Tau/count)*(crown ? .29f : .5f);
            return new(p.X,crown ? .32f : -.035f,p.Y);
        }
        void Facet(Vector3 a,Vector3 b,Vector3 c)
        {
            mesh.AddVertex(a);
            mesh.AddVertex(b);
            mesh.AddVertex(c);
        }
        for (int i=0;i<count;i++)
        {
            var a = Ring(i,false);
            var b = Ring(i+1,false);
            var c = Ring(i,true);
            var d = Ring(i+1,true);
            Facet(b,a,Vector3.Down*.5f);
            Facet(a,b,c);
            Facet(c,b,d);
            Facet(c,d,Vector3.Up*.5f);
        }
        mesh.GenerateNormals();
        return mesh.Commit();
    }

    // A raised midrib, two folded faces and a recurved tip. The sections
    // along the length also let a single blade bend in the wake shader.
    private static ArrayMesh FoldedLeaf(bool ribbon = false)
    {
        using var mesh = new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);
        float[] widths = ribbon ? [0,.21f,.31f,.48f,.36f,.43f,.38f,.49f,.37f,.19f,0] :
            [0,.27f,.428f,.5f,.476f,.383f,.26f,.13f,0];
        int last = widths.Length-1;
        Vector2[] outline = [new(1,0),new(.55f,.29f),new(0,.49f),new(-.55f,.29f),
            new(-1,0),new(-.55f,-.16f),new(0,-.24f),new(.55f,-.16f)];
        Vector3 Point(int row,int corner)
        {
            float t = (float)row/last, w = widths[row];
            var section = outline[corner%outline.Length]*w;
            if (!ribbon) return new(section.X,t-.5f,section.Y+.24f-1.74f*(t-.36f)*(t-.36f)
                +section.X*.18f*Mathf.Sin(5*t));
            // The rippled edge turns over twice along the blade. Keep the
            // base on the stipe as the current moves the upper sections.
            section = section.Rotated(.74f*Mathf.Sin(9*t));
            return new(section.X+.17f*Mathf.Sin(7*t),t-.5f,section.Y+.25f*Mathf.Sin(10*t));
        }
        for (int i=0;i<last;i++)
        for (int j=0;j<outline.Length;j++)
        {
            // Each half curls smoothly along its length, with crisp edges
            // along the central rib and the two margins.
            mesh.SetSmoothGroup((uint)(j/2));
            var a = Point(i,j);
            var b = Point(i,j+1);
            var c = Point(i+1,j+1);
            var d = Point(i+1,j);
            if (i>0) { mesh.AddVertex(a); mesh.AddVertex(b); mesh.AddVertex(c); }
            if (i<last-1) { mesh.AddVertex(a); mesh.AddVertex(c); mesh.AddVertex(d); }
        }
        mesh.GenerateNormals();
        mesh.Index();
        return mesh.Commit();
    }

    private static ArrayMesh CutQuartz()
    {
        using var mesh = new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);
        mesh.SetSmoothGroup(uint.MaxValue);
        Vector3 Corner(int i, bool top)
        {
            float a = i%6*Mathf.Tau/6+.19f;
            float radius = top ? .46f : .5f;
            return new(radius*Mathf.Cos(a),top ? .24f+.07f*Mathf.Sin(2*a) : -.5f,radius*Mathf.Sin(a));
        }
        Vector3 Rim(int i,bool top)
        {
            // A narrow secondary facet between the six long faces catches
            // light along the edge without rounding off the point.
            int k = i/2;
            return Corner(k,top).Lerp(Corner(k+(i%2==0 ? 5 : 1),top),.075f);
        }
        void Face(Vector3 a,Vector3 b,Vector3 c)
        {
            mesh.AddVertex(a);
            mesh.AddVertex(b);
            mesh.AddVertex(c);
        }
        for (int i=0;i<12;i++)
        {
            var a = Rim(i,false);
            var b = Rim(i+1,false);
            var c = Rim(i+1,true);
            var d = Rim(i,true);
            Face(a,b,c);
            Face(a,c,d);
            Face(d,c,new(.1f,.5f,-.04f));
            Face(b,a,Vector3.Down*.5f);
        }
        mesh.GenerateNormals();
        mesh.Index();
        return mesh.Commit();
    }

    // Bevel the two end caps so a moving light catches the edges.
    private static ArrayMesh ArmorMesh()
    {
        using var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        tool.SetSmoothGroup(uint.MaxValue);
        Vector3[] rim = {
            new(-.32f,.5f,.5f), new(.32f,.5f,.5f), new(.5f,.27f,.5f), new(.5f,-.27f,.5f),
            new(.32f,-.5f,.5f), new(-.32f,-.5f,.5f), new(-.5f,-.27f,.5f), new(-.5f,.27f,.5f)
        };
        void Face(Vector3 a, Vector3 b, Vector3 c)
        {
            tool.AddVertex(a);
            tool.AddVertex(b);
            tool.AddVertex(c);
        }
        var depth = Vector3.Forward;
        for (int i = 0; i < rim.Length; i++)
        {
            var a = rim[i];
            var b = rim[(i+1)%rim.Length];
            var inset = new Vector3(.85f,.81f,1);
            var side = new Vector3(1,1,.77f);
            var frontA = a*side;
            var frontB = b*side;
            var backA = (a+depth)*side;
            var backB = (b+depth)*side;
            Face(Vector3.Back*.5f,a*inset,b*inset);
            Face(depth*.5f,(b+depth)*inset,(a+depth)*inset);
            Face(b*inset,a*inset,frontA);
            Face(b*inset,frontA,frontB);
            Face(frontB,frontA,backA);
            Face(frontB,backA,backB);
            Face(backB,backA,(a+depth)*inset);
            Face(backB,(a+depth)*inset,(b+depth)*inset);
        }
        tool.GenerateNormals();
        return tool.Commit();
    }

    internal MeshInstance3D Hull(Node3D parent, Vector3 p, Vector3 size, Color color, float tilt = 0,
        FinishMap? finish = null)
    {
        var part = Box(parent,p,size,color,tilt,finish);
        part.Mesh = _armor ??= ArmorMesh();
        return part;
    }

    private static ArrayMesh Casing => _cowl ??= Sweep(32,4,false,(-.5f,0,0),(-.5f,.37f,0),(-.47f,.437f,0),
        (-.4f,.48f,0),(-.27f,.5f,0),(.24f,.5f,0),(.38f,.48f,0),(.465f,.43f,0),(.5f,.35f,0),(.5f,0,0));

    // A low brow with the peak swept back, and a convex lens underneath.
    internal static ArrayMesh Helmet => _helmet ??= Sweep(32,3.1f,false,(-.5f,0,0),(-.5f,.39f,0),
        (-.39f,.465f,0),(-.08f,.5f,0),(.06f,.498f,0),(.18f,.477f,-.014f),(.29f,.43f,-.032f),
        (.38f,.36f,-.052f),(.45f,.258f,-.067f),(.49f,.14f,-.072f),(.5f,0,-.072f));
    internal static ArrayMesh LensShell => _glass ??= Sweep(32,3.3f,false,(-.5f,0,0),(-.5f,.4f,0),
        (-.45f,.46f,0),(-.33f,.485f,0),(0,.5f,0),(.3f,.487f,0),(.45f,.46f,0),(.5f,.41f,0),(.5f,0,0));

    // The breastplate narrows into the waist. A flatter center on the arm
    // guards leaves a seat for the hinge and clearance for a bent elbow.
    internal static ArrayMesh Breastplate => _vest ??= Sweep(32,3.25f,false,(-.5f,0,0),(-.5f,.3f,-.04f),
        (-.463f,.37f,-.02f),(-.36f,.433f,-.008f),(-.13f,.482f,0),(.12f,.5f,0),(.28f,.493f,0),
        (.39f,.466f,-.01f),(.46f,.411f,-.026f),(.5f,.31f,-.047f),(.5f,0,-.047f));
    internal static ArrayMesh ShoulderCap => _shoulder ??= Sweep(32,2.65f,false,(-.5f,0,0),(-.5f,.35f,0),
        (-.457f,.428f,0),(-.36f,.468f,0),(-.16f,.5f,0),(.065f,.498f,0),(.23f,.457f,0),
        (.37f,.36f,0),(.46f,.219f,0),(.5f,0,0));
    internal static ArrayMesh Bracer => _bracer ??= Sweep(24,3,false,(-.5f,0,0),(-.5f,.365f,0),
        (-.42f,.44f,0),(-.19f,.468f,0),(.2f,.5f,0),(.383f,.474f,0),(.47f,.4f,0),(.5f,.28f,0),(.5f,0,0));

    // Small rubber pads are baked directly into the moving glove assembly.
    internal static ArrayMesh Knuckle => _pad ??= Sweep(16,3.6f,false,(-.5f,0,0),(-.48f,.31f,0),
        (-.34f,.46f,0),(0,.5f,0),(.34f,.46f,0),(.48f,.31f,0),(.5f,0,0));

    internal MeshInstance3D Cowl(Node3D parent,Vector3 p,Vector3 size,Color tint,float tilt = 0,
        FinishMap? finish = null, Mesh profile = null)
    {
        var part = Box(parent,p,size,tint,tilt,finish);
        part.Mesh = profile ?? Casing;
        return part;
    }
}
