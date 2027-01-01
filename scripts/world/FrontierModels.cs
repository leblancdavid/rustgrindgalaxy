using Godot;
using System.Collections.Generic;
using static ArmorDetails;

public sealed partial class PlaceholderModels
{
    // Crystal pockets break through the seams shaded on the cliff itself.
    // Follow bedrock below bridges and across the short downhill samples.
    private void CrystalPockets(Scenery ore,LevelTile tile,FloorSegment[] floor)
    {
        var rng = new System.Random(TileSeed(tile)^0x4367);
        var tint = new Color(MissionRoute.Regions[(int)tile.Zone].Accent);
        var rock = new Color(MissionRoute.Regions[(int)tile.Zone].Ground);
        for (int first=0;first<floor.Length;)
        {
            int last = CliffEnd(floor,first);
            float left = tile.Position.X+floor[first].StartX+44, right = tile.Position.X+floor[last].EndX-44;
            int segment = first;
            for (float x=left+rng.Next(8,104);x<right;x+=rng.Next(146,274))
            {
                while (x-tile.Position.X>floor[segment].EndX) segment++;
                var s = floor[segment];
                float y = Mathf.Lerp(s.StartY,s.EndY,(x-tile.Position.X-s.StartX)/(s.EndX-s.StartX));
                var p = new Vector3(x,-tile.Position.Y-y-rng.Next(53,129),24);
                float roll = rng.NextSingle()-.5f;
                ore.Rocks.Part(p,new(48,29,21),rock.Darkened(.25f),roll,finish:RockFinish(tile.Zone));
                int count = rng.Next(3,7);
                for (int j=0;j<count;j++)
                {
                    float f = j*2f/(count-1)-1;
                    float a = roll-f*.87f, h = rng.Next(16,33)*(1-.36f*f*f);
                    var root = p+new Vector3(f*11,0,rng.Next(2,8)).Rotated(Vector3.Back,roll);
                    var axis = new Vector3(-Mathf.Sin(a),Mathf.Cos(a),0);
                    ore.Shards.Part(root+axis*(h*.29f),new(5+h*.16f,h,9),
                        rock.Lerp(tint,.34f+rng.NextSingle()*.46f),a,yaw:x+j,lit:j==1);
                }
            }
            first = last+1;
        }
    }

    private static ArrayMesh _asteroid;

    // One closed, cratered mesh for the larger bodies. The raised rims and
    // shadowed basins follow the surface when an instance turns edge-on.
    private static ArrayMesh ImpactRock()
    {
        using var mesh = new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);
        const int sides = 40, rows = 24;
        (Vector3 Axis,float Radius)[] pits = [
            (new(-.36f,.39f,.85f),.39f), (new(.51f,-.16f,.85f),.28f),
            (new(.17f,.6f,.78f),.16f), (new(-.49f,-.55f,.68f),.23f),
            (new(-.77f,.23f,-.6f),.32f), (new(.12f,-.36f,-.92f),.45f),
            (new(.97f,.21f,-.14f),.34f)
        ];
        void Vertex(int j,int k)
        {
            float a = j%sides*Mathf.Tau/sides;
            float b = (k/(float)rows-.5f)*Mathf.Pi;
            float r = k==0 || k==rows ? 0 : Mathf.Cos(b);
            var n = new Vector3(r*Mathf.Cos(a),Mathf.Sin(b),r*Mathf.Sin(a));
            float fold = .069f*Mathf.Sin(4*n.X+3*n.Y)+.048f*Mathf.Cos(6*n.Z-4*n.Y)
                +.024f*Mathf.Sin(11*n.X+7*n.Z)*Mathf.Cos(12*n.Y);
            float radius = .448f+fold, value = .83f+fold;
            foreach (var (axis,size) in pits)
            {
                float d = n.DistanceTo(axis)/size;
                if (d>1.34f) continue;
                float bowl = 1-Mathf.SmoothStep(.31f,.96f,d);
                float lip = 1-Mathf.SmoothStep(0,.34f,Mathf.Abs(d-1));
                radius += size*(.091f*lip-.26f*bowl);
                value *= 1+.42f*lip-.55f*bowl;
            }
            mesh.SetColor(new(value,value,value));
            mesh.AddVertex(n*radius);
        }
        for (int j=0;j<sides;j++)
        for (int k=0;k<rows;k++)
        {
            if (k>0) { Vertex(j,k); Vertex(j+1,k); Vertex(j+1,k+1); }
            if (k<rows-1) { Vertex(j,k); Vertex(j+1,k+1); Vertex(j,k+1); }
        }
        mesh.GenerateNormals();
        mesh.Index();
        return mesh.Commit();
    }

    // Keep the pebble fields inexpensive on the chart and the faster ridge.
    private static void FloatRock(Scenery field,Vector3 p,float size,Color stone,float phase)
    {
        var rng = SiteRandom(p,761);
        float h = .67f+.21f*rng.NextSingle();
        if (size>=40)
            field.Asteroids.Part(p,new Vector3(1.16f,h,.91f)*size,stone.Lightened(.17f),phase*.53f,yaw:phase*.47f);
        else
            field.Rocks.Part(p,new Vector3(1,h,.87f)*size,stone,phase,finish:FinishMap.Basalt,yaw:phase);
        int count = size>95 ? 13 : rng.Next(1,5);
        for (int i=0;i<count;i++)
        {
            float a = phase+i*2.4f+.53f*rng.NextSingle();
            bool chip = i%3==0;
            float radius = chip ? .64f+.25f*rng.NextSingle() : .395f;
            var radial = new Vector3(Mathf.Cos(a)*radius,Mathf.Sin(a)*h*radius,rng.Next(-16,17)*.01f);
            float w = (chip ? .043f : .17f)+rng.NextSingle()*(chip ? .069f : .16f);
            field.Rocks.Part(p+radial*size,new Vector3(1.2f,.76f,.95f)*(size*w),
                stone.Lerp(new Color("b99787"),rng.NextSingle()*.32f),a,finish:FinishMap.Basalt,yaw:a);
        }
    }

    internal static Node3D BeltPreview()
    {
        var root = new Node3D();
        var field = new Scenery();
        var rng = new System.Random(711);
        for (int i=-10;i<=10;i++)
            FloatRock(field,new(i*7,i*1.5f+rng.Next(-15,16),rng.Next(-16,16)),
                i==0 ? 42 : i%4==0 ? 23 : rng.Next(4,14),new("98899e"),i*.72f);
        field.Attach(root,Casting,"Belt");
        return root;
    }

    private static readonly Dictionary<Faction,ArrayMesh> WarshipHulls = new();

    internal Node3D Warship(Faction fleet)
    {
        if (!WarshipHulls.TryGetValue(fleet,out var hull))
            WarshipHulls[fleet] = hull = WarshipHull(fleet);
        var root = new Node3D { Position = new(0,-4,0), RotationDegrees = new(12,22,5) };
        Fit(root,hull).Name = "WarshipHull";
        return root;
    }

    private static ArrayMesh WarshipHull(Faction fleet)
    {
        // The two fleets share the drive frame and the hangar rails. Iron Vow
        // carries stepped batteries; Tidebreak has a long fork and swept fins.
        bool lancer = fleet==Faction.Tidebreak;
        using var hull = new ArmorDetails(paired:true,paint:FinishMap.Cladding);
        var paint = fleet.Paint;
        var dark = paint.Secondary.Lerp(Carbon,.45f);
        var coat = paint.Primary.Lerp(Iron,.28f);
        var edge = paint.Trim.Lerp(Alloy,.39f);
        hull.Plate(dark,11,14,new(-67,6),new(-47,14),new(-15,14),new(63,7),new(70,-6),
            new(31,-14),new(-24,-19),new(-61,-10));
        hull.Plate(Iron,13,4,new(-47,8),new(-13,13),new(60,6),new(46,-4),new(-33,-6));
        hull.Plate(coat,14,6,new(-38,-6),new(58,-3),new(41,-12),new(-11,-18),new(-29,-15));
        hull.Bar(edge,14.4f,new(-20,-15.75f),new(28,-12.65f),1.18f,2);
        hull.Plate(Carbon,8,9,new(-22,-15),new(20,-13),new(4,-22),new(-14,-22));
        hull.Bar(Iron,8.3f,new(-13,-21),new(4,-21),1.7f,3);
        // Two outboard drives, a smaller centerline booster and armored cowls.
        for (int s=-1;s<=1;s++)
        {
            var shaft = new Vector3(s==0 ? 3 : 0,s==0 ? 6 : -3,s*15);
            hull.Turned(Iron,shaft,(-82,0),(-85,5),(-85,7),(-73,6),(-69,9),(-52,9),(-52,0));
            hull.Turned(Carbon,shaft,(-82,0),(-85.2f,5.8f),(-85.2f,6.4f),(-84,6.4f));
            hull.SetSurfaceData(new(0,1));
            hull.Turned(paint.Accent,shaft,(-84.2f,0),(-84.2f,5.25f),(-83,5.1f));
            hull.Turned(paint.Accent,shaft,(-81.5f,6.83f),(-80,6.73f));
            hull.SetSurfaceData(default);
            hull.Turned(Carbon,shaft,(-85,0),(-84.92f,1.33f),(-83.86f,2.26f));
            hull.Turned(Iron,shaft,(-84.73f,3.28f),(-84.73f,4.22f),(-83.92f,4.22f));
            for (int j=0;j<3;j++)
            {
                int x = -78+j*2;
                hull.Turned(Carbon,shaft,(x,6),(x,7.3f),(x+1,7.3f),(x+1,6));
            }
        }
        hull.Plate(dark,20,13,new(-70,4),new(-59,12),new(-34,12),new(-19,4),new(-30,-12),new(-68,-12));
        hull.Plate(coat,24,6,new(-70,4),new(-62,8),new(-39,8),new(-26,1),new(-36,-9),new(-66,-9));
        for (int i=0;i<fleet.Stripes;i++)
            hull.Bar(edge,24.3f,new(-47-i*6,7.8f),new(-54-i*6,-8.9f),3.23f,1.38f);
        hull.Grille(Iron,24.56f,1.7f,new(-62,-.46f),8.2f,9.1f);
        hull.Bar(Carbon,24.48f,new(-44,-6.1f),new(-35,-6.1f),1.32f);
        hull.Bar(edge,20,new(-63,9.2f),new(-39,9.2f),1.16f,6);
        // Recessed launch slots along the waist. Armor overlaps both ends.
        hull.Bar(Seal,14.5f,new(-36,1),new(45,1),8.6f,4);
        hull.Bar(Alloy,15,new(-34,5.52f),new(39,5.52f),1.21f,2);
        for (int j=0;j<8;j++)
        {
            int x = -30+j*8;
            hull.Bar(Iron,15.41f,new(x-2,-3),new(x,5),1.26f,2);
            hull.Strip(paint.Accent,14.71f,new(x+1,2.8f),new(x+5.6f,2.8f),1.33f);
            hull.Bar(Carbon,15,new(x+1,-1),new(x+5,-1),2);
            hull.Bar(dark,14.4f,new(x,-12.7f),new(x+2,-5),1.4f,2);
        }
        hull.Plate(coat,11,12,new(-53,11),new(-40,16),new(-12,16),new(6,9),new(-29,8));
        hull.Plate(dark,8,10,new(-40,14),new(-33,25),new(-18,25),new(-9,14));
        hull.Bar(edge,9,new(-38,25),new(-14,25),2.24f,10);
        for (int j=0;j<5;j++)
            hull.Strip(paint.Accent,8.32f,new(-33+j*3.51f,22),new(-30.4f+j*3.51f,22),1.63f);
        hull.Bar(Iron,2,new(-31,25),new(-34,37),1.9f,3);
        hull.Bar(Alloy,2.2f,new(-39,34),new(-28,34),1.54f,4);
        hull.Bar(Iron,5.33f,new(-38,27),new(-28,27),1.7f,5);
        hull.Bar(dark,8.42f,new(-32,17.75f),new(-17,17.75f),2);
        hull.Bar(Alloy,8.65f,new(-28,17.75f),new(-18,17.75f),.64f);
        hull.Bar(Iron,1,new(-24,25),new(-24,31),1.3f,3);
        hull.Strip(paint.Accent,2.4f,new(-34.9f,37),new(-33,37),1.34f);
        if (lancer)
        {
            hull.Plate(coat,16,8,new(-72,24),new(-60,24),new(-33,8),new(-57,6));
            hull.Bar(edge,16.5f,new(-68,23),new(-45,10.2f),2);
            hull.Plate(dark,15,9,new(5,7),new(16,13),new(88,7),new(70,-1),new(30,-5));
            hull.Plate(coat,16.5f,3,new(12,9),new(24,13),new(87,7),new(30,3));
            hull.Bar(edge,16.8f,new(26,12),new(85,6.8f),1.46f);
            hull.Plate(coat,14,12,new(25,-5),new(83,-4),new(61,-11),new(38,-12));
            for (int j=0;j<5;j++)
            {
                float x = 17+j*7;
                hull.Bar(Iron,6,new(x,10),new(x-3,15-j*.56f),3.26f,7);
                hull.Bar(edge,6.4f,new(x-5,15-j*.56f),new(x-1,15-j*.56f),.92f,7);
                hull.Bar(dark,16.92f,new(x+8,5),new(x+11,11-j*.49f),1.38f,2);
            }
            hull.Strip(paint.Accent,16,new(38,1.5f),new(68,1.5f),1.12f);
        }
        else
        {
            hull.Plate(coat,16,9,new(29,5),new(70,12),new(81,8),new(74,-10),new(36,-12));
            hull.Plate(dark,17,3,new(54,5),new(80,7),new(75,-8),new(57,-7));
            hull.Bar(edge,17.43f,new(68,11),new(60,-8),3.5f,3);
            hull.Bar(Iron,12,new(73,-3),new(86,-3),4.44f,14);
            hull.Grille(dark,16.47f,1,new(46,-2.2f),14,8);
            hull.Bar(edge,16.4f,new(40,-9.2f),new(54,-9.2f),1.14f);
            hull.Strip(paint.Accent,17.4f,new(70,2.22f),new(76,2.22f),1.18f);
            for (int j=0;j<3;j++)
            {
                int x = 7+j*17, y = 12-j;
                hull.Bar(Carbon,9,new(x-6,y-3),new(x+7,y-3),5.4f,10);
                hull.Plate(coat,10,9,new(x-7,y-2),new(x-4,y+5),new(x+3,y+5),new(x+7,y-2));
                hull.Bar(Alloy,8,new(x+3,y+3),new(x+19,y+7),1.84f,2);
                hull.Bar(Iron,8.4f,new(x+16,y+6.25f),new(x+20,y+7.25f),2.65f,3);
                hull.Disc(Iron,10.45f,new(x,y+1),2.14f,1,ArmorDetails.Mark.Bolt);
            }
        }
        return hull.Bake();
    }

    // Parked fighters face either way along the middle-distance launch rail.
    // Keep the folded wings inside the cradle and the glass dimmer than a target.
    private static readonly Dictionary<Faction,ArrayMesh> Interceptors = new();

    private static ArrayMesh InterceptorHull(Faction fleet)
    {
        if (Interceptors.TryGetValue(fleet,out var mesh)) return mesh;
        using var p = new ArmorDetails(paired:true,paint:FinishMap.Cladding);
        var coat = fleet.Paint.Primary.Lerp(Iron,.46f);
        var trim = fleet.Paint.Trim.Lerp(Iron,.67f);
        var dark = fleet.Paint.Secondary.Lerp(Carbon,.54f);
        var glass = fleet.Paint.Accent.Lerp(new("172234"),.65f);
        p.Plate(dark,11,12,new(-86,-3),new(-12,3),new(55,-6),new(123,-24),
            new(65,-35),new(-53,-38),new(-88,-29));
        p.Plate(coat,12,5,new(-12,-10),new(52,-6),new(123,-24),new(77,-23),new(10,-20));
        p.Bar(trim,12.5f,new(42,-10),new(113,-24),1.8f,3);
        p.Bar(Iron,6,new(109,-24),new(134,-24),2.4f,7);
        p.Plate(Iron,13,5,new(8,-21),new(73,-25),new(65,-33),new(15,-37));
        p.Grille(Carbon,14,3,new(28,-28),20,8);
        p.Bar(trim,14,new(46,-29),new(63,-29),1.7f,3);
        // Canopy, sloping front pane and two seat frames.
        p.Plate(Carbon,9,10,new(-22,-3),new(-7,14),new(21,14),new(61,-7),new(-12,-9));
        p.Panel(glass,9.5f,2,ArmorDetails.Mark.Glass,new(17,3),new(33,10),
            new(-9,-4),new(-3,11),new(21,11),new(49,-4));
        p.Bar(trim,10,new(-7,13),new(21,13),2.7f,11);
        p.Bar(Iron,10,new(20,12),new(51,-5),2.7f,11);
        p.Bar(Iron,10,new(8,12),new(3,-5),3,2);
        p.Bar(Carbon,10,new(-11,-5),new(55,-5),3,3);
        p.Strip(glass,10,new(12,8),new(22,8),1.7f);
        p.Plate(coat,14,7,new(-91,39),new(-71,39),new(-22,-5),new(-70,-9));
        p.Bar(trim,14.5f,new(-87,36),new(-70,36),3,3);
        p.Bar(dark,14.5f,new(-78,29),new(-55,-1),4,4);
        foreach (int z in new[] { -13,13 })
        {
            var axle = new Vector3(0,-21,z);
            p.Turned(Carbon,axle,(-103,0),(-112,7),(-112,10),(-96,8),(-86,12),(-47,11),(-43,0));
            p.Turned(Iron,axle,(-112,9),(-112,10.5f),(-108,10.1f),(-96,8.3f));
            p.Turned(trim,axle,(-99,8.5f),(-98,10),(-94,10),(-92,8));
        }
        p.Plate(coat,24,9,new(-90,-12),new(-74,-3),new(-37,-3),new(4,-17),new(-12,-31),new(-89,-30));
        p.Grille(dark,24.5f,3,new(-70,-18),30,15);
        for (int j=0;j<fleet.Stripes;j++)
            p.Bar(trim,25,new(-43-j*9,-7),new(-34-j*9,-27),4,2);
        p.Plate(dark,26,6,new(-36,1),new(-20,1),new(15,-17),new(12,-27),new(-15,-27));
        p.Bar(Iron,26.5f,new(-28,-1),new(9,-19),3,3);
        p.Strip(glass,26.5f,new(-9,-21),new(6,-21),2);
        return Interceptors[fleet] = p.Bake();
    }

    // A continuous interior behind the play plane with open observation ports.
    private void Bulkheads(Scenery batch,float start,Biome zone,Color shade,Color steel)
    {
        var fleet = _faction ?? Faction.IronVow;
        var paint = fleet.Paint;
        var stripe = paint.Primary.Lerp(shade,.4f);
        var dark = shade.Darkened(.49f);
        var alloy = steel.Lerp(paint.Trim,.22f);
        var lamps = new Color(MissionRoute.Regions[(int)zone].Accent).Lerp(steel,.24f);
        const float span = MissionRoute.Width/RidgeScale;
        var rng = SiteRandom(new(start,0,0),(int)zone);
        float roof = zone==Biome.Hangar ? 124 : zone==Biome.GunDeck ? 98 : 110;
        // Continuous sill and roof. The wide central opening frames the
        // neighboring layer's launch cradle, guns or generator as we pass.
        void Plate(float x,float y,float z,float w,float h,Color color,FinishMap surface=FinishMap.Panel)
            => batch.Part(new(start+x,y,-87+z),new(w,h,11),color,finish:surface);
        Plate(span*.5f,roof+105,0,span,212,shade,FinishMap.Bulkhead);
        Plate(span*.5f,roof+6,9,span,15,steel);
        Plate(span*.5f,-217,0,span,224,shade);
        Plate(span*.5f,-108,8,span,10,alloy);
        Plate(span*.5f,-117,11,span,6,stripe);
        if (zone==Biome.Reactor)
        {
            // Paired return lines run behind the couplings on the risers.
            for (int j=0;j<2;j++)
            {
                float y = roof-9-j*16;
                Plate(span*.5f,y,2,span,12,steel,FinishMap.Copper);
                for (int k=0;k<9;k++) Plate((k+.5f)*span/9,y,7,10,16,dark);
            }
        }
        else if (zone==Biome.GunDeck)
        {
            for (int j=0;j<12;j++)
            {
                float u = (j+.5f)*span/12;
                Plate(u,roof+10,16,80,36,dark,FinishMap.Radiator);
                Plate(u,roof-6,20,76,7,stripe);
                for (int k=-1;k<=1;k++)
                    batch.Part(new(start+u+k*19,roof-6,-60),new(13,2,3),lamps,lit:j%3!=1);
            }
        }
        else
        {
            // Traveling clamps parked at different points on the overhead track.
            Plate(span*.5f,roof-4,2,span,10,dark);
            for (int j=0;j<3;j++)
            {
                float x = (j+.5f)*span/3+rng.Next(-57,58), y = roof-rng.Next(32,68);
                Plate(x,roof-7,14,60,16,steel,FinishMap.Radiator);
                for (int s=-1;s<=1;s+=2)
                {
                    Plate(x+s*9,(roof+y)*.5f,8,2,roof-y,dark);
                    batch.Part(new(start+x+s*16,y-10,-71),new(6,23,6),alloy,s*.4f);
                }
                Plate(x,y,10,41,14,dark);
                batch.Part(new(start+x,y,-69),new(36,10,6),new("ad8053"),striped:true);
            }
        }
        for (int i=0;i<2;i++)
        {
            float x = start+(i==0 ? .18f : .82f)*span+rng.Next(-32,33);
            void Part(float u,float y,float z,float w,float h,Color tint,float angle=0,FinishMap finish=FinishMap.Panel,bool lit=false)
                => batch.Part(new(x+u,y,-69+z),new(w,h,9),tint,angle,finish:finish,lit:lit);
            Part(0,0,0,41,315,dark,finish:FinishMap.Radiator);
            for (int s=-1;s<=1;s+=2)
            {
                Part(s*21,0,3,8,305,steel);
                if (zone==Biome.GunDeck)
                {
                    Part(s*43,0,3,37,225,shade,finish:FinishMap.Bulkhead);
                    Part(s*75,64,5,26,81,steel,-s*.71f);
                    Part(s*75,-79,5,26,92,steel,s*.71f);
                    Part(s*59,-7,10,6,112,stripe);
                    for (int j=0;j<6;j++) Part(s*39,16-j*10,11,20,5,alloy,-s*.29f);
                }
                else if (zone==Biome.Hangar)
                {
                    Part(s*65,96,3,104,10,steel,s*.57f);
                    Part(s*61,111,2,85,4,alloy,s*.34f);
                    Part(s*42,-87,6,12,68,steel,s*.73f);
                    Part(s*70,roof+4,8,76,3,lamps,lit:true);
                }
                else
                {
                    float u = s*39;
                    batch.Vessels.Part(new(x+u,0,-67),new(26,331,26),steel,finish:FinishMap.Copper);
                    Part(u,0,15,5,189,lamps,lit:true);
                    for (int j=-2;j<=2;j++)
                    {
                        Part(u,j*46,21,34,14,dark);
                        Part(u,j*46+4,26,30,4,alloy);
                    }
                    Part(s*80,roof-16,7,30,49,steel,finish:FinishMap.Radiator);
                }
            }
            // Vary the height of the unit badge without changing the fleet code.
            float badge = (i==0 ? 53 : 21)+rng.Next(-12,13);
            Part(0,badge,23,45,65,dark);
            Part(0,badge,30,40,57,stripe,finish:FinishMap.Enamel);
            for (int j=0;j<fleet.Stripes;j++)
                Part(6*(2*j+1-fleet.Stripes),badge,37,7,36,paint.Trim.Lerp(shade,.27f),-.32f);
            Part(0,badge-23,37,25,2,paint.Accent.Lerp(steel,.35f),lit:true);
        }
    }

    private void GravityField(Node3D root,PassageTile tile,Scenery batch)
    {
        float floor = -tile.LeftGroundY;
        var glow = new Scenery();
        // Both boundaries work in either direction. Inward chevrons and the
        // suspended cargo mark the exact limits of free flight.
        for (int side=-1;side<=1;side+=2)
        {
            float x = side<0 ? PassageTile.FieldStart : PassageTile.FieldEnd;
            batch.Part(new(x,floor+94,-49),new(29,226,21),Ink,finish:FinishMap.Bulkhead);
            batch.Part(new(x,floor+94,-36),new(17,222,6),Steel,finish:FinishMap.Radiator);
            glow.Part(new(x,floor+94,-31),new(4,218,4),Cyan);
            for (int j=0;j<4;j++)
            {
                float y = floor+26+j*51;
                batch.Part(new(x,y,-32),new(35,14,13),Gold,finish:FinishMap.Enamel,striped:true);
                for (int k=-1;k<=1;k+=2)
                    glow.Part(new(x-side*29,y+k*5,-31),new(14,3,4),Cyan,side*k*.72f);
            }
            glow.Part(new(x,floor,0),new(7,3,48),Cyan);
            _lighting.Register(root.Position+new Vector3(x,floor+63,12),Cyan,162,4.7f);
        }
        for (int j=0;j<16;j++)
        {
            float x = PassageTile.FieldStart+32+j*64;
            glow.Part(new(x,floor-5,23),new(34,2,2),Cyan);
            glow.Part(new(x,floor+PassageTile.FlightHeight+21,-56),new(14,2,3),Cyan);
        }
        glow.Attach(root,Casting,"FieldMarkers").MaterialOverride = Paint(Cyan,true);
        for (int j=0;j<7;j++)
        {
            var cargo = new Node3D { Name = "LooseCargo" };
            root.AddChild(cargo);
            float phase = 2.4f*j;
            var p = new Vector3(230+j*136,floor+84+51*Mathf.Sin(phase),-85);
            float size = 17+j%3*7;
            Box(cargo,Vector3.Zero,Vector3.One*size,Ink,finish:FinishMap.Bulkhead);
            for (int k=-1;k<=1;k+=2)
                Box(cargo,new(k*size*.34f,0,0),new(3,size+1,size+1),DeckTrim(tile.Zone));
            _passageMotion.Add(time =>
            {
                cargo.Position = p+Vector3.Up*(9*Mathf.Sin(phase+time*.87f));
                cargo.Rotation = new(.25f,phase+time*.23f,phase+time*.37f);
            });
        }
    }
}
