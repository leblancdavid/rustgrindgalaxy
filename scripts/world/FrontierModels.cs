using Godot;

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

    internal static Node3D Warship(Faction fleet)
    {
        var root = new Node3D { RotationDegrees = new(-9,15,4) };
        var hull = new Scenery(finish:FinishMap.Panel);
        var paint = fleet.Paint;
        void Plate(float x,float y,float z,float width,float height,float depth,Color color,float tilt=0)
            => hull.Part(new(x,y,z),new(width,height,depth),color,tilt);
        Plate(0,0,0,139,20,26,paint.Secondary);
        Plate(13,-7,0,113,14,30,paint.Primary,.05f);
        Plate(62,4,0,38,12,23,paint.Trim,.16f);
        Plate(66,-6,0,25,6,22,paint.Primary,.19f);
        Plate(-21,12,0,73,10,20,paint.Primary);
        Plate(-25,19,0,23,9,14,paint.Secondary);
        Plate(-23,24,0,31,5,17,paint.Trim);
        Plate(-31,28,0,2,16,2,paint.Secondary);
        for (int i=0;i<5;i++) Plate(-35+5*i,20,7,3,2,2,paint.Accent);
        for (int s=-1;s<=1;s+=2)
        {
            Plate(-53,-2,s*15,41,17,10,paint.Primary);
            Plate(-71,0,s*15,12,11,13,paint.Secondary);
            Plate(-77,0,s*15,3,8,10,paint.Accent);
            Plate(-7,3,s*15,70,8,6,paint.Secondary);
            for (int i=0;i<9;i++) Plate(-36+i*7,4,s*18,4,2,1,paint.Accent);
            for (int i=0;i<fleet.Stripes;i++) Plate(-53+i*7,-2,s*20,4,16,2,paint.Trim,-.27f);
            for (int i=0;i<3;i++)
            {
                float x = 24+i*14;
                Plate(x,12,s*7,12,7,9,paint.Primary);
                Plate(x+9,16,s*7,16,2,2,paint.Trim,.22f);
            }
        }
        hull.Attach(root,Casting,"WarshipHull");
        return root;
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
