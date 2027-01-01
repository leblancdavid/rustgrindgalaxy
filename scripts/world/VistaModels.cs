using Godot;

public sealed partial class PlaceholderModels
{
    private static ArrayMesh _casting, _collar;
    internal static ArrayMesh Casting => _casting ??= RoundedCasting();
    private static ArrayMesh Collar => _collar ??= Sweep(24,2,false,true,(-.5f,0,0),(-.5f,.43f,0),
        (-.476f,.483f,0),(-.435f,.5f,0),(.435f,.5f,0),(.476f,.483f,0),(.5f,.43f,0),(.5f,0,0));
    private readonly SphereMesh _crown = new() { Radius = .5f, Height = 1, Rings = 13, RadialSegments = 28 };
    private readonly ShaderMaterial _vistaLights = new() { Shader = GD.Load<Shader>("res://scripts/world/VistaLights.gdshader") };
    private static ArrayMesh _canopy, _summit, _boulder, _cactus, _sprig, _sponge;
    private static ArrayMesh Canopy => _canopy ??= LandscapeMesh(false);
    private static ArrayMesh Summit => _summit ??= LandscapeMesh(true);
    private static ArrayMesh Boulder => _boulder ??= WeatheredRock();
    private static ArrayMesh CactusStem => _cactus ??= RibbedStem();
    private static ArrayMesh Sprig => _sprig ??= EvergreenSprig();
    private static ArrayMesh Sponge => _sponge ??= TubeSponge();
    private static ArrayMesh _bough, _vessel, _cap;
    private static ArrayMesh Bough => _bough ??= TaperedLimb();
    internal static ArrayMesh Vessel => _vessel ??= Sweep(24,2,false,true,(-.5f,0,0),(-.5f,.24f,0),
        (-.486f,.354f,0),(-.45f,.436f,0),(-.405f,.482f,0),(-.35f,.5f,0),
        (.35f,.5f,0),(.405f,.482f,0),(.45f,.436f,0),(.486f,.354f,0),(.5f,.24f,0),(.5f,0,0));
    private static ArrayMesh Cap => _cap ??= MushroomCap();
    private static ArrayMesh _column, _cone, _radome;

    // Subdivide an octahedron on the sphere. Recess the common edges so the
    // triangles remain visible around the sides of the weather enclosure.
    private static ArrayMesh Radome()
    {
        using var mesh = new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);
        void Panel(Vector3 a,Vector3 b,Vector3 c,int depth)
        {
            if (depth>0)
            {
                var ab = (a+b).Normalized();
                var bc = (b+c).Normalized();
                var ca = (c+a).Normalized();
                Panel(a,ab,ca,depth-1);
                Panel(ab,b,bc,depth-1);
                Panel(ca,bc,c,depth-1);
                Panel(ab,bc,ca,depth-1);
                return;
            }
            var center = (a+b+c).Normalized();
            void Vertex(Vector3 corner,bool rim)
            {
                var pos = rim ? corner : corner.Lerp(center,.106f).Normalized();
                mesh.SetNormal(center.Lerp(pos,.38f).Normalized());
                mesh.SetColor(rim ? new(.45f,.59f,.71f) : Colors.White);
                mesh.AddVertex(pos*(rim ? .488f : .5f));
            }
            void Edge(Vector3 p,Vector3 q)
            {
                Vertex(p,true); Vertex(q,true); Vertex(q,false);
                Vertex(p,true); Vertex(q,false); Vertex(p,false);
            }
            Vertex(a,false); Vertex(b,false); Vertex(c,false);
            Edge(a,b); Edge(b,c); Edge(c,a);
        }
        Vector3[] ring = [Vector3.Right,Vector3.Back,Vector3.Left,Vector3.Forward];
        for (int i=0;i<4;i++)
        {
            var a = ring[i];
            var b = ring[(i+1)%4];
            Panel(a,b,Vector3.Up,2);
            Panel(b,a,Vector3.Down,2);
        }
        mesh.Index();
        return mesh.Commit();
    }

    // Broad lava slopes and steep-sided ice or basalt share a continuous
    // crown. The unwrap goes around the rim and down to the base so a vein
    // can cross several faces without changing direction at their edges.
    private static ArrayMesh Escarpment(bool cone)
    {
        using var mesh = new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);
        mesh.SetUV2(new(1,0));
        int sides = cone ? 48 : 8;
        (float Y,float R)[] profile = cone
            ? [(-.5f,.52f),(-.21f,.361f),(.04f,.231f),(.235f,.147f),(.39f,.09f),(.48f,.065f),(.5f,.055f)]
            : [(-.5f,.58f),(-.2f,.52f),(.13f,.51f),(.346f,.468f),(.413f,.49f),(.469f,.466f),(.5f,.367f)];
        void Vertex(int j,int k)
        {
            var (y,r) = profile[k];
            float a = j%sides*Mathf.Tau/sides;
            float flute = Mathf.Sin(a*3+1.7f*y)+.58f*Mathf.Cos(11*a-2*y);
            float chip = Mathf.Cos(5*a+k*.67f);
            r *= 1+(cone ? .111f : .056f)*flute+.041f*chip;
            float v = .5f-y;
            float light = .77f+.08f*flute+.05f*chip+.2f*(1-v)+(k==6 ? .15f : 0);
            mesh.SetColor(new(light,light,light));
            mesh.SetUV(new((float)j/sides,v));
            float slope = cone ? .046f*Mathf.Sin(v*Mathf.Pi) : .024f;
            mesh.AddVertex(new(r*Mathf.Cos(a),y+slope*chip+.009f*flute,r*Mathf.Sin(a)));
        }
        for (int j=0;j<sides;j++)
        {
            for (int k=0;k<profile.Length-1;k++)
            {
                mesh.SetSmoothGroup(cone ? 0 : (uint)j);
                Vertex(j,k); Vertex(j+1,k); Vertex(j+1,k+1);
                Vertex(j,k); Vertex(j+1,k+1); Vertex(j,k+1);
            }
            mesh.SetSmoothGroup(uint.MaxValue);
            Vertex(j,6); Vertex(j+1,6);
            mesh.SetUV(new((j+.5f)/sides,0));
            mesh.AddVertex(Vector3.Up*.5f);
            Vertex(j+1,0); Vertex(j,0);
            mesh.SetUV(new((j+.5f)/sides,1));
            mesh.AddVertex(Vector3.Down*.5f);
        }
        mesh.GenerateNormals();
        mesh.Index();
        return mesh.Commit();
    }

    // Four quarter circles joined by flat lands. Analytic normals keep both
    // faces flat and turn the highlights smoothly over the rolled perimeter.
    private static ArrayMesh RoundedCasting()
    {
        using var mesh = new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);
        // Enamel limits the corner radius on long beams after instancing.
        mesh.SetUV2(new(2,0));
        const int steps = 4, count = steps*4;
        void Rim(int i,int side,bool cap)
        {
            i %= count;
            var corner = new Vector2(i/steps is 0 or 3 ? 1 : -1,i/steps<2 ? 1 : -1);
            var normal = Vector2.FromAngle((i/steps+(float)(i%steps)/(steps-1))*Mathf.Pi/2);
            var p = corner*.31f+normal*(cap ? .115f : .19f);
            mesh.SetNormal(cap ? Vector3.Back*side : new Vector3(normal.X,normal.Y,0));
            mesh.AddVertex(new(p.X,p.Y,side*(cap ? .5f : .412f)));
        }
        for (int i=0;i<count;i++)
        {
            for (int side=-1;side<=1;side+=2)
            {
                int a = side>0 ? i : i+1, b = side>0 ? i+1 : i;
                mesh.SetNormal(Vector3.Back*side);
                mesh.AddVertex(Vector3.Back*(side*.5f));
                Rim(b,side,true); Rim(a,side,true);
                Rim(a,side,true); Rim(b,side,true); Rim(b,side,false);
                Rim(a,side,true); Rim(b,side,false); Rim(a,side,false);
            }
            Rim(i,1,false); Rim(i+1,1,false); Rim(i+1,-1,false);
            Rim(i,1,false); Rim(i+1,-1,false); Rim(i,-1,false);
        }
        mesh.Index();
        return mesh.Commit();
    }

    // The furrows twist from the flared heel to the thinner branch tip.
    private static ArrayMesh TaperedLimb()
    {
        using var mesh = new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);
        const int sides = 14;
        Vector2[] profile = [new(.49f,-.5f),new(.434f,-.39f),new(.405f,-.2f),new(.385f,.14f),new(.29f,.5f)];
        void Point(int row,int side)
        {
            float a = side%sides*Mathf.Tau/sides;
            var ring = profile[row];
            float flute = Mathf.Sin(a*4+row*.56f);
            float r = ring.X*(1+.085f*flute);
            a += row*.093f;
            float value = .86f+.13f*flute;
            mesh.SetColor(new(value,value,value));
            mesh.AddVertex(new(r*Mathf.Cos(a),ring.Y,r*Mathf.Sin(a)));
        }
        for (int j=0;j<sides;j++)
        {
            mesh.SetSmoothGroup(0);
            int last = profile.Length-1;
            for (int i=0;i<last;i++)
            {
                Point(i,j); Point(i,j+1); Point(i+1,j+1);
                Point(i,j); Point(i+1,j+1); Point(i+1,j);
            }
            mesh.SetSmoothGroup(uint.MaxValue);
            Point(0,j+1); Point(0,j); mesh.AddVertex(Vector3.Down*.5f);
            Point(last,j); Point(last,j+1); mesh.AddVertex(Vector3.Up*.5f);
        }
        mesh.GenerateNormals();
        mesh.Index();
        return mesh.Commit();
    }

    private static readonly Vector2[] CapRings = [
        new(0,-.49f),new(.17f,-.36f),new(.46f,-.33f),new(.5f,-.18f),
        new(.44f,.09f),new(.29f,.35f),new(.13f,.46f),new(0,.5f)
    ];

    private static Vector2 FoldCap(Vector2 ring,float angle)
    {
        float fold = .04f*Mathf.Cos(3*angle)+.034f*Mathf.Sin(5*angle);
        return new(ring.X*(1+fold*.58f),ring.Y+fold*ring.X*2);
    }

    // Pleated gills run from the stem to a wavy rolled edge. Above the
    // edge the same rings form a smooth dome with a sunlit crown.
    private static ArrayMesh MushroomCap()
    {
        using var mesh = new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);
        const int sides = 32;
        void Point(int row,int j)
        {
            float a = j%sides*Mathf.Tau/sides;
            var ring = FoldCap(CapRings[row],a);
            float pleat = row is 1 or 2 && j%2==1 ? 1 : 0;
            float y = ring.Y+.09f*pleat;
            float r = ring.X;
            float light = row<3 ? .84f-.38f*pleat : row==3 ? 1 : .84f+.16f*ring.Y;
            mesh.SetColor(new(light,light*(row<4 ? .87f : 1),light*(row<4 ? .72f : 1)));
            mesh.AddVertex(new(r*Mathf.Cos(a),y,r*Mathf.Sin(a)));
        }
        for (int i=0;i<CapRings.Length-1;i++)
        for (int j=0;j<sides;j++)
        {
            mesh.SetSmoothGroup(i<2 ? uint.MaxValue : 0);
            if (i>0) { Point(i,j); Point(i,j+1); Point(i+1,j+1); }
            if (i<CapRings.Length-2) { Point(i,j); Point(i+1,j+1); Point(i+1,j); }
        }
        mesh.GenerateNormals();
        mesh.Index();
        return mesh.Commit();
    }

    // Follow the skin up to a rolled, uneven lip and back down the inside.
    // The opening stays recessed even when a colony leans toward the camera.
    private static ArrayMesh TubeSponge()
    {
        using var mesh = new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);
        const int sides = 20;
        (float Y,float Radius,float Light)[] rings = [
            (-.5f,.41f,.46f),(-.27f,.32f,.71f),(-.10f,.37f,.79f),
            (-.06f,.33f,.64f),(.09f,.37f,.81f),(.14f,.34f,.69f),
            (.31f,.36f,.82f),(.39f,.45f,.92f),(.45f,.49f,1),
            (.49f,.43f,1),(.485f,.31f,.93f),(.44f,.28f,.42f),(.26f,.18f,.12f)
        ];
        void Point(int ring,int side)
        {
            var (y,r,light) = rings[ring];
            float a = side%sides*Mathf.Tau/sides;
            float fluting = Mathf.Sin(4*a+.7f);
            r *= 1+.054f*fluting+.07f*Mathf.Cos(3*a+y*6);
            float z = r*Mathf.Sin(a);
            float bend = .085f*Mathf.Sin((y+.5f)*Mathf.Pi);
            float warp = ring==0 ? 0 : .013f*fluting-.064f*z;
            var color = new Color(.89f,.64f,.94f).Lerp(Colors.White,Mathf.SmoothStep(.26f,.46f,y));
            mesh.SetColor(new Color(color.R*light,color.G*light,color.B*light));
            mesh.AddVertex(new(r*Mathf.Cos(a)+bend,y+warp,z));
        }
        for (int j=0;j<sides;j++)
        {
            for (int i=0;i<rings.Length-1;i++)
            {
                Point(i,j); Point(i,j+1); Point(i+1,j+1);
                Point(i,j); Point(i+1,j+1); Point(i+1,j);
            }
            int inner = rings.Length-1;
            Point(inner,j); Point(inner,j+1); mesh.AddVertex(Vector3.Up*.21f);
            Point(0,j+1); Point(0,j); mesh.AddVertex(Vector3.Down*.5f);
        }
        mesh.GenerateNormals();
        mesh.Index();
        return mesh.Commit();
    }

    // Four staggered pairs of needle clusters grow away from a shared shoot.
    // One instance bends the entire spray, including its lighter growing tips.
    private static ArrayMesh EvergreenSprig()
    {
        using var mesh = new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);
        void Vertex(Vector3 p,float v)
        {
            mesh.SetColor(new(v*(.67f+.33f*v),v,.87f*v+.08f));
            mesh.AddVertex(p);
        }
        void Shoot(Vector3 root,Vector3 tip,float width,float depth)
        {
            var axis = tip-root;
            var across = new Vector3(axis.Y,-axis.X,0).Normalized()*width;
            var mid = root.Lerp(tip,.36f)+Vector3.Back*.072f;
            var end = root.Lerp(tip,.72f)+Vector3.Back*.054f;
            // Slim, slightly bowed sprays with a bright ridge down the front.
            var rise = Vector3.Back*depth;
            Vector3[] rim = [across,.53f*across+.82f*rise,rise,-.53f*across+.82f*rise,
                -across,-rise*.73f];
            for (int i=0;i<rim.Length;i++)
            {
                int j = (i+1)%rim.Length;
                var a = mid+rim[i];
                var b = mid+rim[j];
                var c = end+rim[j]*.63f;
                var d = end+rim[i]*.63f;
                float v = i==2 ? .97f : i==5 ? .62f : .8f;
                float w = j==2 ? .97f : j==5 ? .62f : .8f;
                Vertex(root,.59f); Vertex(b,w); Vertex(a,v);
                Vertex(a,v); Vertex(b,w); Vertex(c,w+.1f);
                Vertex(a,v); Vertex(c,w+.1f); Vertex(d,v+.1f);
                Vertex(d,v+.1f); Vertex(c,w+.1f); Vertex(tip,1);
            }
        }
        Shoot(Vector3.Down*.5f,new(.03f,.5f,-.11f),.19f,.25f);
        for (int i=0;i<4;i++)
        for (int side=-1;side<=1;side+=2)
        {
            float y = -.47f+i*.157f+side*.026f;
            float curl = Mathf.Sin(i*4+side*2);
            var root = new Vector3(0,y,0);
            var tip = new Vector3(side*(.5f-i*.072f),y+.34f+.055f*curl,.18f*curl);
            Shoot(root,tip,.136f-.011f*i,.16f);
        }
        mesh.GenerateNormals();
        mesh.Index();
        return mesh.Commit();
    }

    // The ribs and furrows share the skin all the way around the arm and
    // meet at its rounded tip. A rock can cover any part without exposing
    // separate vertical strips in front of it.
    private static ArrayMesh RibbedStem()
    {
        using var mesh = new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);
        const int sides = 40;
        float[] heights = [-.5f,-.38f,-.18f,.12f,.27f,.34f,.395f,.442f,.477f,.495f,.5f];
        float[] radii = [.35f,.44f,.477f,.5f,.493f,.48f,.453f,.401f,.295f,.153f,0];
        void Point(int ring,int side)
        {
            float angle = side%sides*Mathf.Tau/sides+.054f*Mathf.Sin(heights[ring]*6);
            float rib = (side%4) switch { 0 => 1, 2 => 0, _ => .77f };
            float furrow = (1-rib)*(1-Mathf.SmoothStep(.34f,.5f,heights[ring]));
            float r = radii[ring]*(1-.2f*furrow);
            float value = 1-.37f*furrow;
            mesh.SetColor(new(value,value,.93f*value));
            mesh.AddVertex(new(r*Mathf.Cos(angle),heights[ring],r*Mathf.Sin(angle)));
        }
        for (int j=0;j<sides;j++)
        {
            for (int i=0;i<heights.Length-1;i++)
            {
                Point(i,j); Point(i,j+1); Point(i+1,j+1);
                if (i==heights.Length-2) continue;
                Point(i,j); Point(i+1,j+1); Point(i+1,j);
            }
            Point(0,j+1); Point(0,j); mesh.AddVertex(Vector3.Down*.5f);
        }
        mesh.GenerateNormals();
        mesh.Index();
        return mesh.Commit();
    }

    // A dark bedding plane cuts between a flared heel and the worn upper
    // ledge. Keep the ledge crisp while rounding off the weathered shoulders.
    private static ArrayMesh WeatheredRock()
    {
        using var mesh = new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);
        const int sides = 16;
        (float Y,float Radius,float Value)[] beds = [
            (-.46f,.32f,.62f),(-.33f,.462f,.8f),(-.135f,.478f,.85f),(-.054f,.444f,.65f),
            (.012f,.491f,.9f),(.224f,.428f,.96f),(.36f,.298f,1)
        ];
        void Point(int row,int side)
        {
            float a = side%sides*Mathf.Tau/sides;
            var (y,r,value) = beds[row];
            float chip = Mathf.Sin(a*4+.47f);
            r *= 1+.083f*chip+.084f*Mathf.Cos(3*a+2.4f*y)+.045f*Mathf.Sin(7*a+row);
            float x = r*Mathf.Cos(a+.18f*y);
            float z = r*Mathf.Sin(a+.18f*y);
            float warp = .089f*chip+.04f*Mathf.Cos(3*a-row*.32f);
            value *= .96f+.04f*Mathf.Cos(a*5+row*.34f);
            mesh.SetColor(new(value,value,value));
            mesh.AddVertex(new(x+.17f*y,y-.25f*x+(row==0 ? 0 : row==6 ? .46f : 1)*warp,z));
        }
        int last = beds.Length-1;
        for (int j=0;j<sides;j++)
        {
            for (int i=0;i<last;i++)
            {
                mesh.SetSmoothGroup(i<3 ? 0u : i==3 ? 1u : 2u);
                Point(i,j); Point(i,j+1); Point(i+1,j+1);
                Point(i,j); Point(i+1,j+1); Point(i+1,j);
            }
            Point(last,j); Point(last,j+1);
            mesh.SetColor(Colors.White);
            mesh.AddVertex(new(-.11f,.49f,.07f));
            mesh.SetSmoothGroup(3);
            Point(0,j+1); Point(0,j); mesh.AddVertex(Vector3.Down*.48f);
        }
        mesh.GenerateNormals();
        mesh.Index();
        return mesh.Commit();
    }

    // Uneven rings make a lobed canopy or an asymmetric ridge. The snow line
    // follows the folds of the rock; vertex tint keeps it in the same draw.
    private static ArrayMesh LandscapeMesh(bool peak)
    {
        using var mesh = new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);
        int sides = peak ? 28 : 24;
        Vector2[] profile = peak
            ? [new(.47f,-.5f),new(.365f,-.26f),new(.25f,-.084f),new(.218f,.08f),
               new(.16f,.15f),new(.106f,.32f),new(.047f,.412f),new(0,.5f)]
            : [new(0,-.5f),new(.284f,-.39f),new(.429f,-.224f),new(.47f,.01f),
               new(.422f,.23f),new(.282f,.39f),new(0,.5f)];
        Vector3 Point(int row,int side)
        {
            float a = side%sides*Mathf.Tau/sides;
            float fold = .56f*Mathf.Cos(5*a)+.44f*Mathf.Sin(3*a);
            float ripple = Mathf.Sin(4*a+.47f);
            float r = profile[row].X, y = profile[row].Y, shift;
            if (peak)
            {
                float fluting = Mathf.Sin(9*a+.39f*row);
                y += row switch { 0 or 7 => 0, 3 or 4 => .103f*fold+.04f*fluting,
                    _ => .046f*ripple+.016f*fluting };
                r *= 1+.24f*fold+.114f*fluting;
                shift = .13f*(y+.5f)+.037f*Mathf.Sin(10*y);
            }
            else
            {
                float lobe = Mathf.Sin(7*a+.87f*row);
                y += r*(.12f*ripple+.122f*fold+.064f*lobe);
                r *= 1+.104f*ripple+.086f*lobe;
                shift = -.09f*y+.027f*Mathf.Sin(y*9);
            }
            return new(shift+r*Mathf.Cos(a),y,r*Mathf.Sin(a));
        }
        // On a steep descent the bottom of a distant peak can clear the near
        // ridge. Continue that exact ring into a broader, darker foothill.
        if (peak)
        {
            mesh.SetColor(new(.34f,.42f,.56f));
            for (int j=0;j<sides;j++)
            {
                var a = Point(0,j);
                var b = Point(0,j+1);
                var c = b*1.37f+Vector3.Down*.75f;
                var d = a*1.37f+Vector3.Down*.75f;
                mesh.AddVertex(d); mesh.AddVertex(c); mesh.AddVertex(b);
                mesh.AddVertex(d); mesh.AddVertex(b); mesh.AddVertex(a);
            }
        }
        void Vertex(int row,int j)
        {
            var p = Point(row,j);
            float light = Mathf.SmoothStep(-.4f,.38f,p.Y);
            // A ragged snow line between two closely spaced rings. Blue
            // shadow falls into the channels below the lighter ridges.
            var tint = peak ? new Color(.42f,.51f,.65f).Lerp(Colors.White,Mathf.SmoothStep(2,4,row))
                            : new Color(.59f,.69f,.81f).Lerp(Colors.White,light);
            mesh.SetColor(tint);
            mesh.AddVertex(p);
        }
        for (int i=0;i<profile.Length-1;i++)
        for (int j=0;j<sides;j++)
        {
            if (i>0 || peak) { Vertex(i,j); Vertex(i,j+1); Vertex(i+1,j+1); }
            if (i<profile.Length-2) { Vertex(i,j); Vertex(i+1,j+1); Vertex(i+1,j); }
        }
        mesh.GenerateNormals();
        mesh.Index();
        return mesh.Commit();
    }

    private void AttachLights(Scenery lamps, Node3D layer)
    {
        var batch = lamps.Attach(layer,_halo,"VistaLights");
        if (batch != null) batch.MaterialOverride = _vistaLights;
    }

    // Keep the extra skyline variation independent of the route and weather seeds.
    private void BuildVista(Node3D layer,Vector3 foot,float landmarkX,Biome zone,Color haze,Color rock,Color accent,float roof)
    {
        var random = new System.Random(_landscapeSeed ^ (int)foot.X);
        var shade = haze.Lerp(rock,.32f);
        var lit = shade.Lerp(accent,.23f);
        var shadow = shade.Darkened(.34f);
        var solid = new Scenery(finish:LandscapeFinish(zone));
        var round = new Scenery(finish:zone is Biome.Jungle or Biome.Hills ? FinishMap.Canopy : LandscapeFinish(zone));
        var peaks = new Scenery(finish:zone switch {
            Biome.Caves => FinishMap.Prism, Biome.Underwater => FinishMap.Polyp, _ => LandscapeFinish(zone)
        });
        var lamps = new Scenery();
        float height = random.Next(128,224);
        switch (zone)
        {
            case Biome.Industrial:
            case Biome.Station:
            case Biome.City:
                for (int j=-1;j<=1;j++)
                {
                    float h = height+random.Next(-54,36);
                    // A station ring sweeps 56 px either side of its spindle.
                    // Adjacent 83 px landing platforms must clear that disc.
                    float spacing = zone==Biome.Station ? 103 : zone==Biome.Industrial ? 62 : 57;
                    var top = foot+new Vector3(j*spacing,h,j*5);
                    float support = h+142;
                    float variation = Mathf.Sin(top.X*.71f);
                    if (zone == Biome.City)
                    {
                        var neon = j==0 ? new Color("ff87c3") : new Color("69dfff");
                        solid.Part(top+Vector3.Down*support/2,new(50,support,22),shade,finish:FinishMap.Bulkhead);
                        solid.Part(top+Vector3.Up*8,new(29,17,18),shade,finish:FinishMap.Radiator);
                        solid.Part(top+new Vector3(-7,24,0),new(2,21,2),lit);
                        lamps.Lamp(top+new Vector3(0,1,13),51,1.8f,neon);
                        lamps.Lamp(top+new Vector3(22,-28,13),1.6f,56,neon);
                        lamps.Lamp(top+new Vector3(-7,35,2),2,2,new("ffb378"));
                        // Break the roof line with water towers, rooftop gardens and relay masts.
                        if (variation<-.32f)
                        {
                            round.Part(top+new Vector3(6,22,0),new(17,15,16),shadow);
                            round.Part(top+new Vector3(6,31,0),new(20,3,18),lit,finish:FinishMap.Copper);
                            solid.Part(top+new Vector3(6,22,9),new(14,2,2),lit);
                        }
                        else if (variation>.32f)
                        {
                            solid.Part(top+new Vector3(10,33,0),new(3,42,3),shade);
                            for (int k=0;k<3;k++)
                                solid.Part(top+new Vector3(10,23+k*8,0),new(19-k*5,2,4),lit);
                            lamps.Lamp(top+new Vector3(10,54,2),2,3,neon);
                        }
                        else
                        {
                            solid.Part(top+new Vector3(9,16,0),new(32,4,16),rock);
                            for (int k=0;k<4;k++)
                                solid.Part(top+new Vector3(k*7,20,0),new(6,6+k%2*5,9),lit,-.19f);
                        }
                        for (int k=0;k<3;k++)
                        {
                            var ledge = top+new Vector3(-5,-29-k*36,12);
                            solid.Part(ledge,new(43,2,6),shadow);
                            solid.Part(ledge+new Vector3(-11,1,4),new(16,1,2),lit);
                        }
                        for (int row=0;row<9;row++)
                        for (int col=-2;col<=2;col++)
                            if (random.Next(3)!=0)
                            {
                                var window = top+new Vector3(col*8,-10-row*12,12);
                                solid.Part(window,new(5,7,2),shade.Darkened(.48f));
                                bool warm = random.Next(5)==0;
                                if (warm || (col+row+j)%3==0)
                                    lamps.Lamp(window+Vector3.Back*2,3.5f,4,warm ? new("ffcb85") : neon.Darkened(.26f));
                            }
                    }
                    else if (zone == Biome.Station)
                    {
                        var beacon = new Color("beaaff");
                        solid.Part(top+Vector3.Down*support/2,new(20,support,19),shade);
                        solid.Part(top,new(83,16,28),rock,finish:FinishMap.Bulkhead);
                        solid.Part(top+Vector3.Down*8,new(68,5,30),shadow);
                        for (int k=-3;k<=3;k++)
                            lamps.Lamp(top+new Vector3(k*9,2,15),7,2,beacon);
                        for (int s=-1;s<=1;s+=2)
                        {
                            solid.Part(top+new Vector3(17*s,-17,0),new(8,37,12),shade,-s*.84f);
                            solid.Part(top+new Vector3(36*s,4,0),new(8,23,19),shadow);
                            solid.Part(top+new Vector3(36*s,16,0),new(11,4,22),lit);
                            solid.Part(top+new Vector3(7*s,-48,10),new(2,74,3),lit);
                        }
                        if (j!=0) continue;
                        for (int i=0;i<12;i++)
                        {
                            float a = i*Mathf.Tau/12;
                            var hub = top+new Vector3(48*Mathf.Cos(a),53+48*Mathf.Sin(a),0);
                            solid.Part(hub,new(11,28,15),rock,a,finish:FinishMap.Bulkhead);
                            solid.Part(hub+Vector3.Back*8,new(7,22,3),shadow,a);
                            if (i%3==0)
                                solid.Part(hub-new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*10,new(27,6,9),shade,a);
                            lamps.Lamp(hub+Vector3.Back*10,3,16,i%3==0 ? new Color("ffd198") : beacon,a);
                        }
                    }
                    else
                    {
                        float w = j==0 ? 26 : 40;
                        round.Part(top+Vector3.Down*support/2,new(w,support,w),shade);
                        round.Part(top+Vector3.Down*6,new(w+5,9,w+5),rock);
                        round.Part(top+Vector3.Down*15,new(w+2,3,w+2),lit);
                        for (int n=0;n<3;n++)
                            round.Part(top+Vector3.Down*(32+n*30),new(w+3,4,w+3),haze);
                        solid.Part(top+new Vector3(-6,-66,w*.5f),new(3,129,3),rock);
                        solid.Part(top+new Vector3(0,6,0),new(3,16,3),lit);
                        lamps.Lamp(top+new Vector3(0,15,2),3,2,new("ff995d"));
                        if (variation>0)
                        {
                            round.Part(top+Vector3.Up*2,new(w*.68f,8,w*.68f),shadow);
                            round.Part(top+Vector3.Up*7,new(w*.77f,3,w*.77f),lit);
                        }
                        else
                        {
                            // Inspection balcony around the upper tank.
                            solid.Part(top+Vector3.Down*19,new(w+18,4,w+11),shadow);
                            solid.Part(top+new Vector3(0,-10,w*.5f+6),new(w+18,1.5f,2),lit);
                            for (int k=-2;k<=2;k++)
                                solid.Part(top+new Vector3(k*(w+12)*.25f,-14,w*.5f+6),new(1.6f,10,2),shade);
                        }
                        solid.Part(top+new Vector3(w*.45f,-52,w*.34f),new(4,76,5),shadow);
                        for (int k=0;k<4;k++)
                            solid.Part(top+new Vector3(w*.45f,-24-k*18,w*.34f),new(6,3,7),lit);
                        for (int k=-1;k<=1;k++)
                        {
                            float x = k*w*.29f;
                            lamps.Lamp(top+new Vector3(x,-6,w*.5f+3),w*.18f,1.8f,new("ffba70"));
                            if (j!=0)
                                lamps.Lamp(top+new Vector3(x,-48,w*.5f+2),6,3,new("749db9"));
                        }
                    }
                }
                float deck = zone==Biome.Station ? 238 : 173;
                for (int s=-1;s<=1;s+=2)
                    solid.Part(foot+new Vector3(s*(deck/2-16),69,15),new(7,8,32),shade);
                solid.Part(foot+new Vector3(0,69,34),new(deck,8,9),shade);
                solid.Part(foot+new Vector3(0,83,34),new(deck,2,3),shade);
                for (int i=-7;i<=7;i++) solid.Part(foot+new Vector3(i*deck/15,76,34),new(2,14,3),shade);
                for (int i=-2;i<=2;i++) lamps.Lamp(foot+new Vector3(i*deck/5,69,40),7,1.5f,new("ba966a"));
                break;
            case Biome.Jungle:
            case Biome.Hills:
                for (int i=-1;i<=1;i++)
                {
                    var tree = foot+new Vector3(i*78+random.Next(-25,26),0,i*9);
                    float h = height+random.Next(-55,29);
                    float lean = Mathf.Sin(tree.X*.057f);
                    bool jungle = zone==Biome.Jungle;
                    var bark = shade.Lerp(new Color("60403c"),.46f);
                    var foliage = jungle ? new Color("36895e") :
                        lean<-.54f ? new Color("b47935") : new Color("9aab46");
                    var greens = rock.Lerp(foliage,.32f+.22f*Mathf.Abs(lean));
                    float spread = random.Next(64,123)*.01f;
                    int forks = random.Next(3,6);
                    float radius = random.Next(13,20);
                    float pivot = h*.42f, tilt = -.1f*lean;
                    Vector3 Trunk(float y) => tree+new Vector3(6*lean-(y-pivot)*Mathf.Tan(tilt),y,0);
                    peaks.Part(Trunk(pivot),new(radius*1.87f,h*1.24f,23),bark,tilt);
                    // Split limbs at different heights along the tapered trunk.
                    // A short elbow keeps each bough connected to its crown.
                    peaks.Taper(Trunk(-143),Trunk(-h*.12f),radius*1.76f,bark);
                    int scars = random.Next(1,5);
                    for (int j=0;j<scars;j++)
                    {
                        float y = h*(.12f+.57f*(j+random.NextSingle())/scars);
                        float side = j%2==0 ? 1 : -1;
                        var knot = Trunk(y)+new Vector3(side*2,0,9-8*y/h);
                        if (j==0 && lean>-.14f)
                        {
                            // Small shelf fungi cluster in the shade at a scar.
                            for (int k=0;k<3;k++)
                                round.Part(knot+new Vector3(side*(3+k*2),k*3,1),
                                    new(15-k*3,4,8),bark.Lerp(new Color("df9056"),.48f),side*.21f,finish:FinishMap.Reef);
                        }
                        else
                        {
                            solid.Part(knot,new(6,12-j,4),bark.Darkened(.31f),side*.42f,finish:FinishMap.Bark);
                            solid.Part(knot+Vector3.Back*2,new(3,6-j,2),bark.Lightened(.13f),side*.42f,finish:FinishMap.Timber);
                        }
                    }
                    for (int branch=0;branch<forks;branch++)
                    {
                        float b = branch-(forks-1)*.5f;
                        float wave = 2*random.NextSingle()-1;
                        float x = b*(jungle ? 32 : 26)*spread+lean*14+random.Next(-10,11);
                        float drop = b*b*(jungle ? 6 : 11)+14*wave;
                        var p = tree+new Vector3(x,h-drop,b*7);
                        var joint = Trunk(h*(.44f+.12f*wave));
                        var elbow = joint.Lerp(p,.57f)+new Vector3(10*wave,-7*lean,3);
                        peaks.Taper(joint,elbow,9,bark);
                        peaks.Taper(elbow,p,6,bark.Lightened(.06f));
                        if (Mathf.Abs(b)>.5f && wave>-.35f)
                        {
                            var sprig = elbow+new Vector3(Mathf.Sign(b)*(17+9*spread),10+wave*7,4);
                            peaks.Taper(elbow,sprig,4,bark);
                            round.Part(sprig,new(33,16+6*spread,21),greens,wave*.31f,yaw:lean);
                            solid.Leaves.Part(sprig+new Vector3(6*b,6,8),new(11,23,7),lit,-b*.64f);
                        }
                        float width = ((jungle ? 76 : 61)+wave*18)*spread;
                        float depth = (jungle ? 34 : 46)+lean*9;
                        var tips = greens.Lerp(lit,.26f+.17f*wave);
                        round.Part(p,new(width,depth,49),shade.Lerp(greens,.55f+.31f*wave),wave*.31f,yaw:lean*3);
                        round.Part(p+new Vector3(-7+wave*11,depth*(.32f+.1f*lean),8),
                            new(width*(.7f+.12f*lean),depth*(.61f+.19f*wave),41),tips,-.24f*lean,yaw:wave);
                        round.Part(p+new Vector3(13,depth*(.19f-.13f*wave),17),
                            new(width*.45f,depth*(.69f-.12f*lean),26),greens,.31f*lean);
                        // Individual sprays interrupt the outer edge of the crown.
                        int sprays = jungle || lean>0 ? 4 : 2;
                        for (int k=-sprays;k<=sprays;k++)
                        {
                            float angle = (k+random.NextSingle()*.63f)*1.81f/sprays+wave*.31f;
                            float span = Mathf.Lerp(width,49,Mathf.Abs(Mathf.Sin(lean*3)));
                            var shoot = new Vector3(Mathf.Sin(angle)*span*.36f,Mathf.Cos(angle)*depth*.41f+4,13);
                            if (k%2==0 && !jungle)
                                round.Part(p+shoot,new(25,18+7*wave,22),tips,-angle*.4f,yaw:k+wave);
                            solid.Leaves.Part(p+shoot,new(11,17+8*Mathf.Cos(k+wave),11),
                                k%2==0 ? tips : greens,-angle-.34f*lean,yaw:wave+k*.32f);
                        }
                        if (!jungle || random.Next(3)==0) continue;
                        float vine = 47+wave*29;
                        solid.Part(p+new Vector3(15,-vine*.5f,14),new(2,vine,2),shade,.08f*lean);
                        for (int j=-1;j<=1;j++)
                            solid.Leaves.Part(p+new Vector3(15+j*7,-vine*.65f+j*8,15),
                                new(11,25,7),j==0 ? shade : lit,Mathf.Pi+j*.94f);
                    }
                }
                break;
            case Biome.Underwater:
            case Biome.Caves:
                // A narrow crystal or tube can clear the near ridge at the
                // bottom of a slope. Sink the whole fan into a common shelf.
                for (int s=-1;s<=1;s+=2)
                    solid.Rocks.Part(foot+new Vector3(s*43,-52,0),new(174,205,91),shadow,
                        s*.14f,finish:GroundFinish(zone),yaw:.41f*Mathf.Sin(foot.X+s));
                int shoots = random.Next(5,10);
                for (int i=0;i<shoots;i++)
                {
                    float h = random.Next(63,194);
                    float f = 2f*i/(shoots-1)-1;
                    float angle = f*.36f+random.NextSingle()*.38f-.19f;
                    var p = foot+new Vector3(f*69+random.Next(-8,9),h/2,random.Next(-13,14));
                    if (zone==Biome.Caves)
                    {
                        var axis = new Vector3(Mathf.Sin(angle),Mathf.Cos(angle),0);
                        float width = random.Next(28,48);
                        peaks.Part(p,new(width,h,35),i%2==0 ? rock : shade,-angle,yaw:f);
                        peaks.Part(p+new Vector3(14,-24,13),new(15,h*.57f,14),lit,-angle-.23f);
                        var ceiling = new Vector3(p.X,roof+14*Mathf.Sin(p.X*.06f),p.Z);
                        solid.Rocks.Part(ceiling,new(81,107,73),shadow,.37f*angle,yaw:h);
                        float length = h*.56f+17;
                        peaks.Part(ceiling+new Vector3(0,-length*.52f,9),new(37,length,39),shade,Mathf.Pi+angle);
                        peaks.Part(ceiling+new Vector3(11,-length*.43f,23),new(18,length*.81f,16),lit,Mathf.Pi+angle+.27f);
                        lamps.Lamp(p+axis*(h*.08f)+new Vector3(-4,0,18),1.6f,h*.32f,accent.Darkened(.39f),-angle);
                    }
                    else
                    {
                        // Forks grow from the tilted stalk, including on the
                        // outermost tubes where the crown can lean far out.
                        var axis = new Vector3(Mathf.Sin(angle),Mathf.Cos(angle),0);
                        var tip = p+axis*(h*.46f);
                        float wave = Mathf.Sin(p.X*.13f);
                        float width = 34+9*wave;
                        var flesh = (i%2==0 ? rock : shade).Lerp(new Color("c56174"),.19f+.16f*wave);
                        var rim = lit.Lerp(new Color("fc987a"),.21f+.18f*wave);
                        if (wave<-.31f)
                        {
                            // Broad plates grow in stands between the open tubes.
                            solid.Limbs.Taper(p-axis*(h*.55f),tip,13,flesh,FinishMap.Reef);
                            int plates = random.Next(2,5);
                            for (int j=0;j<plates;j++)
                            {
                                float side = j%2==0 ? 1 : -1;
                                var joint = tip-axis*(h*.59f*j/plates);
                                float reach = random.Next(36,79);
                                var shelf = joint+new Vector3(side*reach*.21f,0,6);
                                float lean = random.NextSingle()*.48f-.24f;
                                round.Part(shelf,new(reach,13,38),rim,lean,finish:FinishMap.Nacre);
                                round.Part(shelf+Vector3.Up*4,new(reach*.84f,13,31),flesh,lean);
                            }
                            continue;
                        }
                        peaks.Part(p,new(width,h,width),flesh.Lerp(rim,.52f),-angle,yaw:wave);
                        for (int s=-1;s<=1;s+=2)
                        {
                            float bend = Mathf.Cos(p.X*.47f+s*1.6f);
                            if (bend<-.74f) continue;
                            var root = p+axis*(h*(.11f*s+.08f*wave));
                            var fork = root+new Vector3(s*(19+7*bend),19+11*wave*s,8);
                            solid.Limbs.Taper(root,fork,8,flesh,FinishMap.Reef);
                            round.Part(fork,new(12,13,11),flesh);
                            for (int j=-1;j<=1;j++)
                            {
                                float a = j*.71f+.41f*s+.26f*bend;
                                float length = 17+7*Mathf.Sin(j*3.4f+p.X)+6*bend;
                                var bud = fork+new Vector3(Mathf.Sin(a),Mathf.Cos(a),.1f)*length;
                                solid.Limbs.Taper(fork,bud,5,flesh.Lerp(rim,.34f),FinishMap.Reef);
                                round.Part(bud,new(8,10,8),rim,-a,finish:FinishMap.Polyp);
                                if (j==0)
                                    peaks.Part(bud+new Vector3(Mathf.Sin(a)*3,4,2),new(9,15,9),
                                        rim.Lightened(.17f),-a,yaw:bend);
                            }
                        }
                        lamps.Lamp(tip+Vector3.Back*(width*.51f)-axis*3,10,1.6f,accent.Darkened(.24f),-angle);
                    }
                }
                break;
            case Biome.Mountain:
                for (int i=-1;i<=1;i++)
                {
                    float h = random.Next(133,256);
                    var basePoint = foot+new Vector3(i*103+random.Next(-22,23),0,i*12);
                    h *= .64f+.36f*Mathf.SmoothStep(10,128,Mathf.Abs(basePoint.X-landmarkX));
                    var snow = shade.Lerp(Ice,.39f+random.NextSingle()*.23f);
                    float tilt = random.NextSingle()*.34f-.17f;
                    peaks.Part(basePoint+Vector3.Up*h*.46f,new(random.Next(136,195),h,118),snow,tilt,yaw:basePoint.X);
                    // The exposed shoulder may have a single buttress or a
                    // broken line of smaller summits below the snow line.
                    int shoulders = random.Next(1,4);
                    float side = random.Next(2)*2-1;
                    for (int j=0;j<shoulders;j++)
                    {
                        float rise = h*(.42f+random.NextSingle()*.38f);
                        var shoulder = basePoint+new Vector3(side*random.Next(27,63),rise*.36f,21+j*11);
                        peaks.Part(shoulder,new(random.Next(74,111),rise,73),snow.Darkened(.13f+j*.07f),
                            tilt-side*.15f,yaw:rise);
                        side = -side;
                    }
                }
                break;
            case Biome.Ruins:
            case Biome.Desert:
                for (int i=-1;i<=1;i++)
                {
                    float h = height+random.Next(-75,10);
                    var basePoint = foot+new Vector3(i*85+(zone==Biome.Desert ? random.Next(-17,18) : 0),0,i*9);
                    // Leave a valley visible through the arch and behind its dwellings.
                    if (zone==Biome.Desert)
                        h *= .39f+.61f*Mathf.SmoothStep(37,135,Mathf.Abs(basePoint.X-landmarkX));
                    else
                        h *= .57f+.43f*Mathf.SmoothStep(42,163,Mathf.Abs(basePoint.X-landmarkX));
                    // Seat each cap on a continuous core; leave no exposed
                    // flat underside where the foreground ridge dips away.
                    if (zone==Biome.Desert)
                        solid.Rocks.Part(basePoint+Vector3.Up*(h*.45f-12),new(107,h+39,74),shade,
                            .09f*Mathf.Sin(h),finish:FinishMap.Sandstone,yaw:.48f*Mathf.Cos(h));
                    else
                        solid.Part(basePoint+Vector3.Up*(h*.5f-18),new(64,h+32,37),shade);
                    solid.Rocks.Part(basePoint+Vector3.Down*63,new(176,212,84),shadow,
                        Mathf.Sin(h)*.17f,finish:GroundFinish(zone),yaw:h);
                    int beds = zone==Biome.Desert ? random.Next(3,7) : 5;
                    float drop = 0;
                    for (int j=0;j<beds;j++)
                    {
                        if (zone==Biome.Desert)
                        {
                            float thickness = random.Next(19,41);
                            var bed = basePoint+new Vector3(random.Next(-11,12),h-drop,0);
                            solid.Rocks.Part(bed,new(random.Next(64,92)+j*6,thickness,63),j==0 ? lit : rock,
                                .16f*Mathf.Sin(h+j),finish:FinishMap.Sandstone,yaw:j+h);
                            drop += thickness*.51f;
                        }
                        else solid.Part(basePoint+Vector3.Up*(h-16*j),new(58+j*4,18,40),j==0 ? lit : rock,j*.022f);
                    }
                    if (zone==Biome.Ruins)
                    {
                        // Capped towers carry a suspended copper seal. On
                        // broken towers just one of the two uprights survives.
                        float wear = Mathf.Sin(basePoint.X*.113f);
                        bool intact = wear>-.27f;
                        var cornice = basePoint+Vector3.Up*h;
                        var bronze = rock.Lerp(new Color("c89153"),.53f);
                        for (int s=-1;s<=1;s+=2)
                        {
                            var footstone = cornice+new Vector3(s*14,8,0);
                            solid.Part(footstone,new(17,7,21),shadow);
                            if (!intact && s*Mathf.Cos(basePoint.X*.113f)>0)
                            {
                                solid.Rocks.Part(footstone+Vector3.Up*5,new(18,16,18),rock,
                                    .4f*wear,finish:FinishMap.Masonry,yaw:h);
                                continue;
                            }
                            solid.Part(footstone+Vector3.Up*15,new(10,34,16),rock);
                            solid.Part(footstone+new Vector3(0,14,8),new(3,19,3),shadow);
                            solid.Part(footstone+Vector3.Up*26,new(15,5,19),lit);
                        }
                        if (intact)
                        {
                            solid.Part(cornice+Vector3.Up*42,new(51,9,21),shade,finish:FinishMap.Inlay);
                            solid.Part(cornice+Vector3.Up*46,new(42,6,20),lit);
                            solid.Part(cornice+Vector3.Up*32,new(3,16,4),bronze,finish:FinishMap.Copper);
                            solid.Part(cornice+Vector3.Up*23,new(10,10,7),bronze,.785f,finish:FinishMap.Frieze);
                            solid.Part(cornice+new Vector3(0,23,4),new(5,5,3),shadow,.785f);
                        }
                        solid.Part(cornice+new Vector3(0,-9,1),new(68,4,43),shadow);
                        for (int k=-2;k<=2;k++)
                        {
                            solid.Part(cornice+new Vector3(k*10,0,21),new(5,5,3),k%2==0 ? shadow : bronze,.785f);
                            solid.Part(cornice+new Vector3(k*9,-40,20),new(4,48-k*k*5,4),shadow);
                        }
                    }
                    else
                    {
                        float tilt = .16f*Mathf.Sin(basePoint.X*.32f);
                        solid.Rocks.Part(basePoint+new Vector3(-4,h+9,3),new(94,21,70),lit,tilt,finish:FinishMap.Sandstone,yaw:h);
                        for (int k=0;k<4;k++)
                        {
                            float dir = k%2==0 ? 1 : -1;
                            solid.Rocks.Part(basePoint+new Vector3(dir*24,h-16*k-7,18),new(38+k*3,11,35),shade,
                                -tilt,finish:FinishMap.Sandstone,yaw:k);
                        }
                    }
                }
                break;
        }
        solid.Attach(layer,Casting,"Vista");
        round.Attach(layer,zone is Biome.Jungle or Biome.Hills or Biome.Underwater ? Canopy : Collar,"VistaVolume");
        peaks.Attach(layer,zone switch {
            Biome.Mountain => Summit, Biome.Caves => Quartz, Biome.Underwater => Sponge, _ => Bough
        },"VistaPeaks");
        AttachLights(lamps,layer);
    }
}
