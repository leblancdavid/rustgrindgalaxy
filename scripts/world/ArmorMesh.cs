using Godot;

public sealed partial class PlaceholderModels
{
    private ArrayMesh _armor;
    private static ArrayMesh _quartz, _leaf, _kelpBlade;
    private ArrayMesh _dome, _pod, _horn;
    private SphereMesh _orb;

    private Mesh ChassisMesh(MobShape shape) => shape switch
    {
        MobShape.Orb => _orb ??= new SphereMesh { Radius=.5f,Height=1,Rings=7,RadialSegments=16 },
        MobShape.Cylinder => _drum, MobShape.Shard => Quartz, MobShape.Fin => Leaf,
        MobShape.Dome => _dome ??= ShellProfile(false,(-.5f,0,0),(-.46f,.41f,0),(-.31f,.5f,0),
            (-.16f,.49f,0),(.12f,.42f,0),(.34f,.31f,0),(.46f,.16f,0),(.5f,0,0)),
        MobShape.Pod => _pod ??= ShellProfile(true,(-.5f,0,0),(-.45f,.31f,0),(-.31f,.46f,0),
            (-.12f,.5f,0),(.13f,.44f,0),(.35f,.24f,0),(.5f,0,0)),
        MobShape.Horn => _horn ??= ShellProfile(false,(-.5f,0,-.1f),(-.46f,.37f,-.1f),
            (-.23f,.4f,-.1f),(.09f,.32f,-.03f),(.34f,.18f,.16f),(.5f,0,.5f)),
        _ => _armor ??= ArmorMesh()
    };

    // Sweep elliptical rings from base to tip. The offset bends a horn
    // without shearing its socket. Horizontal pods taper toward the nose.
    private static ArrayMesh ShellProfile(bool horizontal, params (float Height,float Radius,float Offset)[] rings)
    {
        using var mesh = new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);
        const int sides = 16;
        Vector3 Point(int ring,int index)
        {
            var (y,r,x) = rings[ring];
            var arc = Vector2.FromAngle(index%sides*Mathf.Tau/sides)*r;
            return horizontal ? new(y,-arc.X,arc.Y) : new(x+arc.X,y,arc.Y);
        }
        for (int i=1;i<rings.Length;i++)
        for (int j=0;j<sides;j++)
        {
            var a = Point(i-1,j);
            var c = Point(i,j+1);
            if (i>1) { mesh.AddVertex(a); mesh.AddVertex(Point(i-1,j+1)); mesh.AddVertex(c); }
            if (i<rings.Length-1) { mesh.AddVertex(a); mesh.AddVertex(c); mesh.AddVertex(Point(i,j)); }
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

    // A raised midrib, two folded faces and a recurved tip. The sections
    // along the length also let a single blade bend in the wake shader.
    private static ArrayMesh FoldedLeaf(bool ribbon = false)
    {
        using var mesh = new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);
        mesh.SetSmoothGroup(uint.MaxValue);
        float[] widths = ribbon ? [0,.21f,.31f,.48f,.36f,.43f,.38f,.49f,.37f,.19f,0] : [0,.36f,.5f,.41f,.23f,0];
        int last = widths.Length-1;
        Vector3 Point(int row,int corner)
        {
            float t = (float)row/last, w = widths[row];
            Vector2 section = (corner%4) switch
            {
                0 => new(w,0), 1 => new(0,.49f*w), 2 => new(-w,0), _ => new(0,-.24f*w)
            };
            if (!ribbon) return new(section.X,t-.5f,section.Y+.24f-1.74f*(t-.36f)*(t-.36f));
            // The rippled edge turns over twice along the blade. Keep the
            // base on the stipe as the current moves the upper sections.
            section = section.Rotated(.74f*Mathf.Sin(9*t));
            return new(section.X+.17f*Mathf.Sin(7*t),t-.5f,section.Y+.25f*Mathf.Sin(10*t));
        }
        for (int i=0;i<last;i++)
        for (int j=0;j<4;j++)
        {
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
        Vector3 Rim(int i, bool top)
        {
            float a = i%6*Mathf.Tau/6+.19f;
            float radius = top ? .46f : .5f;
            return new(radius*Mathf.Cos(a),top ? .24f+.07f*Mathf.Sin(2*a) : -.5f,radius*Mathf.Sin(a));
        }
        void Face(Vector3 a,Vector3 b,Vector3 c)
        {
            mesh.AddVertex(a);
            mesh.AddVertex(b);
            mesh.AddVertex(c);
        }
        for (int i=0;i<6;i++)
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

}
