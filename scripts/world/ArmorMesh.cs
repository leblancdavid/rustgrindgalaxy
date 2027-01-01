using Godot;
using System.Collections.Generic;

public sealed partial class PlaceholderModels
{
    private ArrayMesh _armor;
    private static ArrayMesh _quartz, _leaf, _kelpBlade;
    private static ArrayMesh _cowl, _helmet, _glass, _vest, _shoulder, _bracer, _pad;
    private ArrayMesh _dome, _pod, _horn, _muzzle, _barrel, _crest;
    private ArrayMesh _mothWing, _rayFin, _petal, _bell, _fungusCap, _stalk, _jacket;
    private SphereMesh _orb;
    private readonly Dictionary<(Mesh,float),ArrayMesh> _pairs = new();

    private Mesh ChassisMesh(MobShape shape) => shape switch
    {
        MobShape.Orb => _orb ??= new SphereMesh { Radius=.5f,Height=1,Rings=14,RadialSegments=32 },
        MobShape.Cylinder => _barrel ??= ShellProfile(false,(-.5f,0,0),(-.5f,.43f,0),(-.48f,.48f,0),
            (-.43f,.5f,0),(.43f,.5f,0),(.48f,.48f,0),(.5f,.43f,0),(.5f,0,0)),
        MobShape.Shard => Quartz,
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
        MobShape.Horn => _horn ??= ShellProfile(false,(-.5f,0,-.1f),(-.48f,.31f,-.1f),
            (-.43f,.38f,-.1f),(-.32f,.4f,-.105f),(-.23f,.4f,-.1f),(-.07f,.376f,-.08f),
            (.09f,.32f,-.03f),(.23f,.252f,.049f),(.34f,.18f,.16f),(.42f,.104f,.295f),
            (.48f,.033f,.441f),(.5f,0,.5f)),
        // The Beast's blade sits between two parallel guards.
        MobShape.Crest => _crest ??= Sweep(16,1.58f,false,(-.5f,0,0),(-.47f,.31f,0),
            (-.31f,.46f,0),(-.14f,.5f,0),(.07f,.42f,.02f),(.24f,.28f,.015f),
            (.4f,.124f,-.02f),(.5f,0,-.073f)),
        // Broad forewing with a cupped leading edge; the ray's long point
        // sweeps the other way. Both are solid down to the hinge.
        MobShape.MothWing => _mothWing ??= Sweep(20,1.74f,false,(-.5f,0,0),(-.4f,.12f,.01f),
            (-.23f,.27f,.04f),(-.06f,.415f,.055f),(.1f,.5f,.032f),(.24f,.46f,.015f),
            (.37f,.338f,-.042f),(.46f,.19f,-.095f),(.5f,0,-.16f)),
        MobShape.RayFin => _rayFin ??= Sweep(20,1.6f,false,(-.5f,0,.04f),(-.43f,.29f,.04f),
            (-.32f,.46f,.01f),(-.19f,.5f,0),(-.06f,.446f,.02f),(.08f,.31f,.041f),
            (.21f,.19f,.01f),(.34f,.116f,-.096f),(.46f,.051f,-.24f),(.5f,0,-.34f)),
        MobShape.Petal => _petal ??= Sweep(16,1.48f,false,(-.5f,0,0),(-.28f,.18f,0),
            (.02f,.44f,0),(.17f,.5f,0),(.32f,.39f,0),(.43f,.17f,0),(.5f,0,0)),
        MobShape.Bell => _bell ??= ShellProfile(false,(-.5f,0,0),(-.48f,.45f,0),(-.44f,.5f,0),
            (-.38f,.49f,0),(-.33f,.456f,0),(-.26f,.47f,0),(-.1f,.46f,0),(.12f,.419f,0),
            (.29f,.342f,0),(.42f,.23f,0),(.48f,.125f,0),(.5f,0,0)),
        MobShape.Cap => _fungusCap ??= ShellProfile(false,(-.5f,0,0),(-.47f,.35f,0),(-.42f,.48f,0),
            (-.37f,.5f,0),(-.3f,.496f,0),(-.23f,.464f,0),(-.11f,.45f,0),(.09f,.393f,0),
            (.33f,.27f,0),(.46f,.14f,0),(.5f,0,0)),
        MobShape.Stalk => _stalk ??= ShellProfile(false,(-.5f,0,0),(-.5f,.37f,0),(-.44f,.47f,0),
            (-.32f,.5f,0),(-.15f,.43f,0),(.1f,.33f,0),(.27f,.47f,0),(.34f,.38f,0),(.5f,0,0)),
        MobShape.Jacket => _jacket ??= ShellProfile(false,(-.5f,0,0),(-.5f,.36f,0),(-.45f,.48f,0),
            (-.29f,.48f,0),(-.25f,.39f,0),(-.2f,.5f,0),(.23f,.5f,0),(.27f,.4f,0),
            (.33f,.4f,0),(.35f,.46f,0),(.42f,.46f,0),(.44f,.36f,0),(.5f,.32f,0),(.5f,0,0)),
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
        var gradient = new Vector2[sides];
        for (int i=0;i<sides;i++)
        {
            var d = Vector2.FromAngle(i*Mathf.Tau/sides);
            float norm = Mathf.Pow(Mathf.Abs(d.X),power)+Mathf.Pow(Mathf.Abs(d.Y),power);
            var p = section[i] = d/Mathf.Pow(norm,1/power);
            gradient[i] = p.Sign()*new Vector2(Mathf.Pow(Mathf.Abs(p.X),power-1),Mathf.Pow(Mathf.Abs(p.Y),power-1));
        }
        // Use the section gradient and profile tangent instead of averaging
        // triangles. Uneven spacing and the diagonal of a quad otherwise pull
        // a gloss highlight sideways as it crosses the brow or the cuff.
        var slopes = new Vector3[rings.Length];
        for (int i=1;i<rings.Length;i++)
        {
            var (y,r,x) = rings[i];
            var prev = rings[i-1];
            if (y == prev.Height) continue;
            var slope = new Vector3(y-prev.Height,r-prev.Radius,x-prev.Offset).Normalized();
            slopes[i-1] += slope;
            slopes[i] += slope;
        }
        // A collar can be stretched to an entire pipe. Keep the tangent
        // axial along its straight barrel, even when the return is shortened.
        if (shortEnds)
            for (int i=0;i<rings.Length;i++)
                if (rings[i].Radius==.5f) slopes[i]=Vector3.Right;
        Vector3 Orient(Vector3 v) => horizontal ? new(v.Y,-v.X,v.Z) : v;
        void Point(int ring,int index,float cap)
        {
            var (y,r,x) = rings[ring];
            index %= sides;
            var arc = section[index]*r;
            var g = gradient[index];
            var t = slopes[ring];
            var normal = cap != 0 ? Vector3.Up*cap : r==0 ? (ring==0 ? Vector3.Down : Vector3.Up)
                : new Vector3(g.X*t.X,-t.Y-g.X*t.Z,g.Y*t.X).Normalized();
            mesh.SetNormal(Orient(normal));
            mesh.AddVertex(Orient(new(x+arc.X,y,arc.Y)));
        }
        for (int i=1;i<rings.Length;i++)
        {
            // Flat caps include the lip and the recessed floor of a muzzle.
            float cap = rings[i].Height == rings[i-1].Height ? Mathf.Sign(rings[i-1].Radius-rings[i].Radius) : 0;
            for (int j=0;j<sides;j++)
            {
                if (i>1) { Point(i-1,j,cap); Point(i-1,j+1,cap); Point(i,j+1,cap); }
                if (i<rings.Length-1) { Point(i-1,j,cap); Point(i,j+1,cap); Point(i,j,cap); }
            }
        }
        mesh.Index();
        return mesh.Commit();
    }

    // Six unequal crown facets meet at an off-center point. The base and tip
    // still span exactly one unit, so the same cut fits ore, lamps and debris.
    internal static ArrayMesh Quartz => _quartz ??= CutQuartz();
    private static ArrayMesh Leaf => _leaf ??= FoldedLeaf();
    private static ArrayMesh KelpBlade => _kelpBlade ??= FoldedLeaf(true);

    // The six HUD cuts in mission units. Caps, bevels and inclusions share
    // one surface so the transport scan can dissolve the entire stone at once.
    private ArrayMesh CutGem(MineralType mineral)
    {
        using var mesh = new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);
        mesh.SetSmoothGroup(uint.MaxValue);
        void Facet(Color tint,Vector3 a,Vector3 b,Vector3 c)
        {
            mesh.SetColor(tint);
            mesh.AddVertex(a);
            mesh.AddVertex(b);
            mesh.AddVertex(c);
        }

        // Clockwise profiles share a crown point inside every edge, including
        // the two inside corners of the lightning bolt. Mirror the pavilion.
        void Stone(Color tint, Vector2 center, float z, float depth, params Vector2[] rim)
        {
            for (int i=0;i<rim.Length;i++)
            {
                var left = rim[i];
                var right = rim[(i+1)%rim.Length];
                var a = new Vector3(left.X,left.Y,z);
                var b = new Vector3(right.X,right.Y,z);
                for (int side=-1;side<=1;side+=2)
                {
                    var peak = new Vector3(center.X,center.Y,z+depth*side);
                    var u = side>0 ? a : b;
                    var v = side>0 ? b : a;
                    var c = u.Lerp(peak,.18f)+Vector3.Back*(depth*.35f*side);
                    var d = v.Lerp(peak,.18f)+Vector3.Back*(depth*.35f*side);
                    Facet(tint.Lightened(.37f),u,v,d);
                    Facet(tint.Darkened(.16f),u,d,c);
                    Facet(i%2==0 ? tint.Lightened(.13f) : tint,c,d,peak);
                }
            }
        }

        switch (mineral)
        {
            case MineralType.Cinder:
                // Broken shoulders flank a taller crystal with an exposed hot core.
                Stone(new("ff5529"),new(-2,-1),0,3,new(-6,-1),new(-5,1.7f),new(-4.15f,2),
                    new(-4.2f,3),new(-3,5),new(1,0),new(0,-6),new(-4,-5));
                Stone(new("ed3927"),new(2,-2),0,3,new(-1,0),new(4.2f,2.8f),new(5,2.5f),
                    new(5.5f,.3f),new(5,-.4f),new(5.8f,-.8f),new(6,-3),new(1,-7),new(-2,-4));
                Stone(new("ff8124"),new(.3f,0),1,3,new(-3,-1),new(1.6f,7),new(3,-2),new(.4f,-6));
                Stone(new("ffcf54"),new(.4f,-2),3.3f,1.7f,new(-2,-2),new(.4f,2.7f),new(3,-2),new(.4f,-6));
                break;
            case MineralType.Verdant:
                // Two intergrown cubes. The upper faces stay visible even at rest.
                var block = (_armor ??= ArmorMesh()).GetFaces();
                void Cube(Vector3 center,float size,float angle,Color color)
                {
                    var basis = new Basis(Vector3.Right,.31f)*new Basis(Vector3.Up,angle);
                    mesh.SetColor(color);
                    for (int i=0;i<block.Length;i+=3)
                    {
                        // Align the growth bands with each crystal's own cleavage
                        // planes. Identical corners share the same irregular edge.
                        var face = (block[i+1]-block[i]).Cross(block[i+2]-block[i]).Abs();
                        for (int j=0;j<3;j++)
                        {
                            var p = block[i+j];
                            mesh.SetUV(face.Z>=Mathf.Max(face.X,face.Y) ? new(p.X,p.Y) :
                                face.Y>face.X ? new(p.X,p.Z) : new(p.Z,p.Y));
                            float wear = .072f*Mathf.Sin(p.Dot(new Vector3(13,17,7))+angle*4);
                            mesh.AddVertex(center+basis*p*(size*(1+wear)));
                        }
                    }
                }
                Cube(new(-1.6f,1,0),7.4f,-.64f,new("77e944"));
                Cube(new(2.5f,-2.6f,2.7f),5.5f,.75f,new("4edb64"));
                break;
            case MineralType.Azure:
                Stone(new("2186ed"),new(-3,-1),0,2.6f,new(-6,-3),new(-6,4),new(0,0),new(0,-6));
                Stone(new("2186ed"),new(3,-1),0,2.6f,new(0,0),new(6,4),new(6,-3),new(0,-6));
                Stone(new("42cbff"),new(0,0),1.8f,3.5f,new(-3.6f,1),new(0,7),new(3.6f,1),new(0,-7));
                break;
            case MineralType.Solar:
                Stone(new("ffb417"),default,0,3.7f,new(-6,-1.2f),new(-1,6.5f),new(5.5f,6.5f),
                    new(2,1.3f),new(6,1.3f),new(-4.2f,-7),new(-2,-1.2f));
                break;
            case MineralType.Lumen:
                Stone(new("ffda92"),default,0,3.6f,new(-6.7f,0),new(-2.3f,2.3f),new(0,7),new(2.3f,2.3f),
                    new(6.7f,0),new(2.3f,-2.3f),new(0,-7),new(-2.3f,-2.3f));
                Stone(new("fffbe3"),default,2.1f,2.3f,new(-5,0),new(-1.2f,1.2f),new(0,5.4f),new(1.2f,1.2f),
                    new(5,0),new(1.2f,-1.2f),new(0,-5.4f),new(-1.2f,-1.2f));
                break;
            case MineralType.Umbra:
                Stone(new("9d49f6"),default,0,3.9f,new(-6,3.5f),new(0,7),new(6,3.5f),new(6,-3.5f),new(0,-7),new(-6,-3.5f));
                Stone(new("361364"),default,3,1.1f,new(-3.4f,2),new(0,4),new(3.4f,2),new(3.4f,-2),new(0,-4),new(-3.4f,-2));
                Stone(new("f4aaff"),default,4,1.6f,new(-1.7f,0),new(0,2.9f),new(1.7f,0),new(0,-2.9f));
                break;
        }
        mesh.GenerateNormals();
        mesh.Index();
        return mesh.Commit();
    }

    // A raised midrib, two folded faces and a recurved tip. The sections
    // along the length also let a single blade bend in the wake shader.
    private static ArrayMesh FoldedLeaf(bool ribbon = false)
    {
        using var mesh = new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);
        float[] widths = ribbon ? [0,.21f,.31f,.48f,.36f,.43f,.38f,.49f,.37f,.19f,0] :
            [0,.163f,.31f,.413f,.474f,.5f,.483f,.426f,.356f,.268f,.175f,.081f,0];
        int last = widths.Length-1;
        Vector2[] outline = [new(1,0),new(.55f,.29f),new(0,.49f),new(-.55f,.29f),
            new(-1,0),new(-.55f,-.16f),new(0,-.24f),new(.55f,-.16f)];
        Vector3 Point(int row,int corner)
        {
            float t = (float)row/last, w = widths[row];
            var section = outline[corner%outline.Length]*w;
            if (!ribbon)
            {
                // Curl opposing margins at different heights, keeping the
                // center of the blade on the painted midrib and its root fixed.
                float margin = 4*section.X*section.X;
                float wave = Mathf.Sin(14*t+section.X*4);
                return new(section.X*(1+.061f*wave*margin),t-.5f,section.Y+.24f-1.74f*(t-.36f)*(t-.36f)
                    +section.X*.22f*Mathf.Sin(5*t)+margin*.092f*wave);
            }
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
    internal static ArrayMesh Helmet => _helmet ??= Sweep(48,3.1f,false,(-.5f,0,0),(-.5f,.39f,0),
        (-.39f,.465f,0),(-.08f,.5f,0),(.06f,.498f,0),(.18f,.477f,-.014f),(.29f,.43f,-.032f),
        (.38f,.36f,-.052f),(.45f,.258f,-.067f),(.49f,.14f,-.072f),(.5f,0,-.072f));
    internal static ArrayMesh LensShell => _glass ??= Sweep(48,3.3f,false,(-.5f,0,0),(-.5f,.4f,0),
        (-.45f,.46f,0),(-.33f,.485f,0),(0,.5f,0),(.3f,.487f,0),(.45f,.46f,0),(.5f,.41f,0),(.5f,0,0));

    // The breastplate narrows into the waist. A flatter center on the arm
    // guards leaves a seat for the hinge and clearance for a bent elbow.
    internal static ArrayMesh Breastplate => _vest ??= Sweep(40,3.25f,false,(-.5f,0,0),(-.5f,.3f,-.04f),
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
