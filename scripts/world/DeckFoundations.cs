using Godot;
using System;
using System.Linq;

public sealed partial class PlaceholderModels
{
    private static bool RockBed(LevelTile tile) => tile.NaturalGround ||
        tile.Zone is Biome.Jungle or Biome.Hills or Biome.Mountain or Biome.Desert or Biome.Caves or Biome.Underwater
            or Biome.Asteroid or Biome.Barrens || MissionRoute.Deposit(tile.Zone).HasValue;

    private void DressFoundations(Node3D view, LevelTile tile, Random rng)
    {
        var region = MissionRoute.Regions[(int)tile.Zone];
        var stone = new Color(region.Ground);
        var metal = stone.Lerp(Steel,.42f);
        var light = DeckTrim(tile.Zone);
        var supports = new Scenery();
        var framing = new Scenery();
        using var relief = new DeckRelief(tile.Position);

        bool rock = RockBed(tile);
        if (rock) BuildRockBed(view,tile,relief,stone);
        if (!tile.NaturalGround)
        {
            foreach (var body in tile.GetChildren().OfType<StaticBody2D>())
            foreach (var shape in body.GetChildren().OfType<Node2D>())
            {
                Vector2[] edges;
                if (shape is CollisionShape2D { Shape: RectangleShape2D rect })
                {
                    var h = rect.Size/2;
                    edges = [ -h, new(h.X,-h.Y), h, new(-h.X,h.Y) ];
                }
                else if (shape is CollisionPolygon2D polygon) edges = polygon.Polygon;
                else continue;
                for (int i=0;i<edges.Length;i++) edges[i] = tile.ToLocal(shape.ToGlobal(edges[i]));
                float left = Mathf.Max(0,edges.Min(v=>v.X));
                float right = Mathf.Min(MissionRoute.Width,edges.Max(v=>v.X));

                // Each slab has a single vertical interval. Keep separate decks and gaps separate.
                (float Top,float Bottom) Section(float x)
                {
                    float top = float.PositiveInfinity, bottom = float.NegativeInfinity;
                    for (int i=0;i<edges.Length;i++)
                    {
                        var a = edges[i];
                        var b = edges[(i+1)%edges.Length];
                        if (a.X == b.X || x < Mathf.Min(a.X,b.X) || x > Mathf.Max(a.X,b.X)) continue;
                        float y = Mathf.Lerp(a.Y,b.Y,(x-a.X)/(b.X-a.X));
                        top = Mathf.Min(top,y);
                        bottom = Mathf.Max(bottom,y);
                    }
                    return (top,bottom);
                }

                bool upper = body.Name == "UpperPlatform";
                if (!rock && tile.Zone != Biome.Ruins)
                    MachineBays(framing,relief,tile.Position,left,right,Section,metal,light);
                else if (!rock)
                    relief.Cliff(left,right,Section,tile.Zone,stone);

                int count = Mathf.CeilToInt((right-left)/214);
                for (int i=0;i<count && right-left>=88;i++)
                {
                    // Keep the seeded rail, stair and lamp dressing unchanged.
                    int kind = rng.Next(3);
                    if (rock && !upper) continue;
                    float x = left+(i+.5f)*(right-left)/count;
                    var bed = Section(x);
                    float angle = Mathf.Atan2(Section(x-32).Bottom-Section(x+32).Bottom,64);
                    var mount = new Vector3(tile.Position.X+x,-tile.Position.Y-bed.Bottom,upper ? -21 : -10);
                    float height = upper ? tile.LeftGroundY-bed.Bottom : DeckRelief.FoundationDepth;
                    Column(supports,mount,angle,metal,light,kind,height,tile.Zone);
                }
            }
        }
        supports.Attach(view,Casting,"CatwalkColumns",castShadow:true);
        framing.Attach(view,Casting,"BayFrames",castShadow:true);
        var layer = rock ? RockFinish(tile.Zone) : GroundFinish(tile.Zone);
        relief.Attach(view,rock ? "RockBed" : "FoundationRelief",Finish(layer),bed:tile.Zone);
    }

    private void BuildRim(Node3D view,LevelTile tile,bool stairs,Biome previous)
    {
        var region = MissionRoute.Regions[(int)tile.Zone];
        var body = new Color(region.Ground).Lerp(Steel,.35f);
        var trim = new Color(region.Accent);
        var hardware = new Scenery();
        using var rim = new DeckRelief(tile.Position);
        bool split = tile.HasNode("UpperPlatform");
        var spans = tile.FloorSegments.AsEnumerable();
        if (split)
        {
            var bridge = tile.FloorSegments[1];
            spans = spans.Append(new FloorSegment(bridge.StartX,bridge.EndX,tile.LeftGroundY,tile.RightGroundY));
        }
        foreach (var s in spans)
        {
            if (tile is PassageTile { DropsToPool:true } drop && s.StartX == drop.PoolX) continue;
            bool upper = split && s.StartY < tile.LeftGroundY;
            bool stepped = stairs && IsStairSlope(s);
            int count = stepped ? 16 : tile.Transition ? 16 : 1;
            for (int i=0;i<count;i++)
            {
                float t = (float)i/count, next = (i+1f)/count;
                float y = Mathf.Lerp(s.StartY,s.EndY,t);
                float y2 = Mathf.Lerp(s.StartY,s.EndY,next);
                if (stepped) y = y2 = (y+y2)/2-8;
                var a = new Vector2(Mathf.Lerp(s.StartX,s.EndX,t),y);
                var b = new Vector2(Mathf.Lerp(s.StartX,s.EndX,next),y2);
                Color stripe = tile.Transition
                    ? new Color(MissionRoute.Regions[(int)previous].Accent).Lerp(trim,Mathf.SmoothStep(0,1,t))
                    : trim;
                rim.Lip(a,b,body,stripe,stepped,upper);
                if (stepped) continue;
                var axis = new Vector3(b.X-a.X,a.Y-b.Y,0).Normalized();
                var down = new Vector3(axis.Y,-axis.X,0);
                float angle = Mathf.Atan2(axis.Y,axis.X);
                var start = new Vector3(tile.Position.X+a.X,-tile.Position.Y-a.Y,0);
                float length = a.DistanceTo(b);
                int panels = Mathf.Max(1,Mathf.RoundToInt(length/96));
                for (int j=0;j<panels;j++)
                {
                    var center = start+axis*(length*(j+.5f)/panels);
                    if (upper)
                    {
                        // Recess the fasteners with the narrow bridge fascia.
                        hardware.Part(center+new Vector3(0,0,-4),new(1.6f,1.2f,29),Ink);
                        var bracket = center+new Vector3(0,-3.5f,13);
                        hardware.Part(bracket,new(12,7,3),body.Darkened(.4f));
                        hardware.Part(bracket+Vector3.Back*2,new(8,5,2),body.Lightened(.16f));
                        hardware.Part(bracket+Vector3.Back*3,new(3,3,2),trim,.785f);
                        continue;
                    }
                    // A shallow joint on the running deck continues down through the edge clamp.
                    hardware.Part(center+new Vector3(0,0,3),new(1.6f,1.2f,51),Ink,angle);
                    var clamp = center+down*8+Vector3.Back*30;
                    hardware.Part(clamp,new(12,13,8),body.Darkened(.3f),angle);
                    hardware.Part(clamp+Vector3.Back*4,new(8,10,2),body.Lightened(.16f),angle);
                    hardware.Part(clamp+Vector3.Back*6,new(4,4,3),Ink,angle+.785f);
                    if (length/panels < 66) continue;
                    hardware.Part(clamp+Vector3.Back*7,new(2,2,2),trim,angle+.785f);
                    foreach (int side in new[]{-1,1})
                        hardware.Part(clamp+axis*(side*11)+Vector3.Back*2,new(7,2,3),trim,angle);
                    for (int k=-1;k<=1;k++)
                        hardware.Part(center+axis*(k*5+22)+Vector3.Back*14,
                            new(2,1,10),body.Darkened(.36f),angle);
                }
            }
        }
        var joints = hardware.Attach(view,Casting,"DeckHardware",castShadow:true);
        if (joints != null) joints.Layers |= TrackLayer;
        rim.Attach(view,"PlatformLip",Finish(FinishMap.Grate),1 | TrackLayer);
    }

    private static void MachineBays(Scenery frame,DeckRelief relief,Vector2 offset,float left,float right,
        Func<float,(float Top,float Bottom)> section,Color body,Color trim)
    {
        var dark = body.Darkened(.62f);
        var steel = body.Lightened(.18f);
        int count = Mathf.Max(1,Mathf.RoundToInt((right-left)/144));
        float width = (right-left)/count;
        Vector3 At(float x,float y,float z) => new(offset.X+x,-offset.Y-y,z);
        void Beam(Vector3 a,Vector3 b,float gauge,Color color)
        {
            var span = b-a;
            frame.Part((a+b)/2,new(span.Length(),gauge,8),color,Mathf.Atan2(span.Y,span.X));
        }
        for (int i=0;i<count;i++)
        {
            float a = left+i*width, b = i==count-1 ? right : a+width;
            var l = section(a);
            var r = section(b);
            float bottom = Mathf.Min(l.Bottom,r.Bottom);
            float top = Mathf.Max(l.Top,r.Top)+17;
            if (bottom-top < 25) continue;
            float mid = (a+b)/2;
            float height = bottom-top;
            int bay = Mathf.PosMod(Mathf.FloorToInt((offset.X+left)/144)+i,6);
            bool fan = height >= 94 && width>=112 && bay is 0 or 3;
            float equipmentY = top+41;
            Beam(At(a,l.Top+14,29),At(b,r.Top+14,29),9,dark);
            // Continuous lower service runs sit behind the projecting uprights.
            frame.Part(At(mid,bottom-5,26),new(width,10,12),dark);
            frame.Part(At(mid,bottom-9,32),new(width,3,5),steel);
            // Alternate coolant manifolds, repair doors and marked service
            // cabinets. Keep every fitting inside its own column pair.
            bool cabinet = height>158 && width>98 && bay is 1 or 3 or 5;
            bool manifold = height>133 && width>100 && bay==2;
            float spacing = bay is 0 or 4 ? 74 : 57;
            for (float y=bottom-22;y>top+5;y-=spacing)
            {
                if (fan && Mathf.Abs(y-equipmentY)<41) continue;
                if (cabinet && y>top+73 && y<top+154 || manifold && y<top+133) continue;
                relief.Pipe(a,b,y,30,6,body.Lightened(.09f));
                relief.Pipe(a,a+15,y,30,8,dark);
                relief.Pipe(b-15,b,y,30,8,dark);
                relief.Pipe(a+15,a+19,y,30,7,trim.Lerp(body,.4f));
                if (bay is 0 or 4)
                    relief.Pipe(a+6,b-6,y+10,29,3,ArmorDetails.Brass.Lerp(body,.57f));
            }
            if (cabinet)
            {
                float y = top+116;
                var paint = bay==3 ? new Color("b24a2c") : body.Lightened(.14f);
                frame.Part(At(mid,y,28),new(width-32,65,12),dark);
                frame.Part(At(mid,y,35),new(width-38,60,6),paint,finish:FinishMap.Bulkhead);
                frame.Part(At(mid-9,y,39),new(42,24,3),dark,finish:FinishMap.Carbon);
                frame.Part(At(mid-21,y,41),new(12,19,2),ArmorDetails.Brass,striped:true);
                // Stenciled bay number, with a break in the center of each stroke.
                int number = 1+Mathf.PosMod(Mathf.RoundToInt((mid+offset.X)/width),9);
                int mask = number switch { 1=>6, 2=>91, 3=>79, 4=>102, 5=>109, 6=>125, 7=>7, 8=>127, _=>111 };
                for (int bar=0;bar<7;bar++)
                {
                    if ((mask & (1<<bar))==0) continue;
                    bool horizontal = bar is 0 or 3 or 6;
                    int dx = horizontal ? 0 : bar<3 ? 5 : -5;
                    int dy = bar switch { 0=>-9, 1 or 5=>-4, 2 or 4=>4, 3=>9, _=>0 };
                    frame.Part(At(mid-2+dx,y+dy,41),horizontal ? new(9,2,1) : new(2,7,1),
                        new("dfc99c"),finish:FinishMap.Enamel);
                }
            }
            if (manifold)
                for (int n=-1;n<=1;n++)
                {
                    float x = mid+19*n;
                    frame.Part(At(x,top+77,29),new(15,88,14),n==0 ? new("975232") : steel,finish:FinishMap.Copper);
                    foreach (int dy in new[]{46,92,116})
                        frame.Part(At(x,top+dy,30),new(18,6,19),dark,finish:FinishMap.Alloy);
                }
            foreach (float x in new[]{a+5,b-5})
            {
                float cap = section(x).Top+12;
                float h = bottom-cap;
                frame.Part(At(x,cap+h/2,31),new(10,h,19),dark);
                frame.Part(At(x,cap+h/2,41),new(7,h,4),body);
                frame.Part(At(x,cap+7,40),new(12,12,9),steel,finish:FinishMap.Bulkhead);
            }
            if (height<45) continue;
            float brace = Mathf.Min(width*.26f,height*.55f);
            foreach (int side in new[]{-1,1})
            {
                float x = mid+side*(width/2-7);
                float inner = x-side*brace;
                var socket = At(x,top+brace,38);
                Beam(socket,At(inner,section(inner).Top+14,38),8,body);
                frame.Part(socket+Vector3.Back*5,new(11,13,5),steel);
                frame.Part(socket+Vector3.Back*8,new(5,5,3),dark,.785f);
            }
            if (fan)
            {
                relief.Extractor(mid,equipmentY,body,trim);
                continue;
            }
            if (height<69 || manifold) continue;
            if (bay==4 && width>86)
            {
                frame.Part(At(mid,top+26,30),new(width*.51f,44,12),steel,finish:FinishMap.Bulkhead);
                frame.Part(At(mid,top+48,36),new(width*.5f,7,3),ArmorDetails.Brass,striped:true);
                continue;
            }
            // A deep louvered air intake with an overhanging hood and a lit underside.
            float w = width*.42f;
            frame.Part(At(mid,top+19,26),new(w+8,42,9),dark,finish:FinishMap.Radiator);
            frame.Part(At(mid,top+1,33),new(w+15,6,21),body);
            frame.Part(At(mid,top+5,37),new(w-8,2,4),trim);
            for (int k=0;k<4;k++)
                frame.Part(At(mid,top+12+k*7,34),new(w,3,11),steel);
        }
    }

    private static void Column(Scenery batch,Vector3 mount,float angle,Color body,Color trim,int kind,float height,Biome zone)
    {
        bool ruins = zone==Biome.Ruins;
        var surface = ruins ? FinishMap.Masonry : FinishMap.Panel;
        if (ruins) body = body.Lerp(new Color("b4804e"),.5f);
        var dark = body.Darkened(.54f);
        var bright = body.Lightened(.27f);
        var edge = trim.Lerp(body,.28f);
        void B(float x,float y,float z,float w,float h,float depth,Color c,float tilt=0,FinishMap? finish=null) =>
            batch.Part(mount+new Vector3(x,-y,z),new(w,h,depth),c,tilt,finish:finish ?? surface);
        void Bolt(float x,float y,float z)
        {
            B(x,y,z,6,6,3,dark,.785f);
            B(x,y,z+2,3.4f,3.4f,2,bright,.785f,FinishMap.Alloy);
        }
        B(0,2,0,81,10,29,dark,angle);
        B(0,6,1,69,6,29,body,angle);
        B(0,10,1,48,6,27,bright,angle);
        if (height < 100)
        {
            B(0,height/2,0,16,height,14,dark);
            B(0,height/2,7,9,height-6,4,bright,finish:FinishMap.Alloy);
            B(0,height/2,10,4,height-6,3,body,finish:FinishMap.Grate);
            B(0,height-4,0,30,8,19,body);
            B(0,height-8,10,19,4,4,edge);
            B(0,13,8,23,6,10,body);
            for (int side=-1;side<=1;side+=2)
            {
                B(side*14,13,0,5,23,9,dark,-side*.83f);
                B(side*7,height/2,8,2,height-10,3,edge,finish:FinishMap.Copper);
                Bolt(side*22,6,16);
            }
            Bolt(0,14,12);
            return;
        }

        if (ruins)
        {
            B(0,height/2,0,37+kind*3,height,25,dark);
            B(0,18,0,57,17,33,body);
            B(0,27,0,51,6,32,edge);
            B(0,32,0,43,6,30,dark);
            for (int j=-3;j<=3;j++)
                B(j*7,18,17,5,5,3,j%2==0 ? edge : dark,.785f);
            float weathering = Mathf.Sin(mount.X*.0193f);
            if (weathering<.14f)
            {
                float side = weathering<-.62f ? -1 : 1;
                var ivy = new Color("6e853a").Lerp(body,.23f);
                var tip = mount+new Vector3(side*26,-9,19);
                for (int k=0;k<7+kind*3;k++)
                {
                    float turn = Mathf.Sin(k*1.7f+mount.X);
                    var next = tip+new Vector3(turn*2.4f,-6,0);
                    batch.Branch(tip,next,1.8f,ivy.Darkened(.36f));
                    float a = (k%2==1 ? 1 : -1)*(.78f+turn*.34f);
                    var p = next+new Vector3(4*Mathf.Sin(a),-4*Mathf.Cos(a),2);
                    batch.Leaves.Part(p,new(7,13+turn*4,5),k%3==0 ? ivy.Lightened(.17f) : ivy,Mathf.Pi+a,yaw:turn*.65f);
                    tip = next;
                }
            }
            for (int i=0;i<9;i++)
            {
                float y = 33+i*78;
                float w = 37+kind*3+2*Mathf.Cos(i*5+mount.X);
                B(0,y+39,2,w,77,26,i%3==0 ? body : body.Darkened(.12f),
                    finish:i%2==0 ? FinishMap.Masonry : FinishMap.Frieze);
                B(0,y+2,1,w+4,5,30,bright);
                if (i>3) continue;
                for (int j=-2;j<=2;j++)
                    B(j*6,y+40,15,3,62-j*j*3,3,j%2==0 ? dark : bright);
                if (i%2==1) continue;
                if (kind==2)
                {
                    // Eight rays echo the broken sun gate in the distance.
                    B(0,y+28,18,17,17,5,dark);
                    for (int ray=0;ray<8;ray++)
                    {
                        float a = ray*Mathf.Pi/4;
                        B(Mathf.Cos(a)*12,y+28-Mathf.Sin(a)*12,19,7,3,3,edge,a,FinishMap.Copper);
                    }
                }
                else B(0,y+28,18,19,19,5,dark,.785f);
                B(0,y+28,21,13,13,3,edge,kind==2 ? 0 : .785f,FinishMap.Frieze);
                B(0,y+28,23,7,7,2,dark,kind==1 ? 0 : .785f);
                B(0,y+28,24,3,3,2,bright,.785f);
                for (int j=0;j<kind;j++)
                    B(0,y+46+j*9,17,6-j*2,6-j*2,4,edge,.785f,FinishMap.Copper);
            }
            return;
        }
        // Three load paths: a plated pier, open truss or hydraulic ram.
        // Keep small fittings in the main batch. Round cylinders share
        // the same instanced mesh as the tanks above the deck.
        float rail = kind==0 ? 18 : kind==1 ? 16 : 21;
        if (kind!=1) B(0,height/2,0,kind==0 ? 35 : 20,height,19,dark);
        for (int side=-1;side<=1;side+=2)
        {
            float x = side*rail;
            B(x,height/2,0,8,height,21,body);
            B(x,122,11,4,226,4,bright,finish:FinishMap.Alloy);
            B(side*27,25,0,10,47,16,dark,-side*.54f);
            B(side*27,25,9,5,44,3,body,-side*.54f,FinishMap.Alloy);
            B(side*33,12,10,13,15,9,body,finish:FinishMap.Bulkhead);
            Bolt(side*33,12,15);
            B(x,40,9,14,18,12,dark);
            B(x,41,15,11,11,3,body);
            Bolt(x,41,18);
            float pipe = side*(rail-6);
            B(pipe,137,10,3,224,4,side==1 ? edge : bright,finish:FinishMap.Copper);
            for (int k=0;k<3;k++)
            {
                float y = 59+k*78;
                B(pipe,y,13,6,5,4,dark);
                B(pipe,y,15,5,2,2,bright,finish:FinishMap.Alloy);
            }
        }
        // At riding height the head of a pier stays in view longer than its
        // shaft. Carry the construction of each type up to the deck joint.
        if (kind==0)
        {
            B(0,20,0,51,17,32,body);
            B(0,29,1,47,5,32,dark);
            B(0,19,16,36,12,4,dark);
            B(0,19,19,30,8,3,body,finish:FinishMap.Grate);
            for (int j=-2;j<=2;j++)
                B(j*5,19,21,2.5f,7,2,j%2==0 ? edge : bright,-.41f,FinishMap.Enamel);
            for (int s=-1;s<=1;s+=2)
            {
                B(s*22,22,17,7,20,4,bright,-s*.21f,FinishMap.Alloy);
                Bolt(s*22,20,20);
            }
            for (int k=0;k<3;k++)
            {
                float y = 65+k*78;
                B(0,y,10,19,61,5,body);
                B(0,y,13,13,49,3,dark,finish:FinishMap.Radiator);
                if (k==1)
                {
                    B(0,y,15,11,38,3,body,finish:FinishMap.Enamel);
                    for (int j=-1;j<=1;j++) B(0,y+j*6,17,10,3,2,edge,.32f,FinishMap.Enamel);
                    Bolt(0,y-14,17);
                    Bolt(0,y+14,17);
                }
                else for (int j=-2;j<=2;j++) B(0,y+7*j,15,12,3,4,bright,-.13f);
                B(0,y-26,15,10,2,3,edge);
            }
        }
        else if (kind==1)
        {
            B(0,14,4,59,5,22,bright,finish:FinishMap.Alloy);
            B(0,31,4,41,6,21,dark);
            for (int s=-1;s<=1;s+=2)
            {
                B(s*10,22,12,6,26,6,body,-s*.93f);
                B(s*10,22,16,2,23,3,edge,-s*.93f,FinishMap.Copper);
                B(s*19,16,14,11,10,6,dark);
                Bolt(s*19,16,18);
            }
            B(0,30,14,13,11,8,body);
            Bolt(0,30,19);
            for (int i=0;i<18;i++)
            {
                float tilt = i%2==0 ? .68f : -.68f;
                B(0,50+i*39,0,8,54,12,dark,tilt);
                if (i>=6) continue;
                B(0,50+i*39,7,4,50,3,bright,tilt,FinishMap.Alloy);
                // Pin the diagonals where they meet the side rails.
                float x = i%2==0 ? rail : -rail;
                float y = 70+i*39;
                B(x,y,11,13,17,9,body);
                B(x,y,16,10,11,3,dark);
                Bolt(x,y,18);
                B(x,y+7,16,9,2,2,edge,finish:FinishMap.Enamel);
            }
        }
        else
        {
            B(0,21,1,31,22,29,dark);
            B(0,20,15,22,15,5,body,finish:FinishMap.Grate);
            for (int s=-1;s<=1;s+=2)
            {
                B(s*16,25,14,8,28,10,bright,finish:FinishMap.Alloy);
                B(s*16,19,15,11,7,12,dark);
                B(s*16,20,21,9,3,3,edge,finish:FinishMap.Copper);
                B(s*16,34,15,11,6,12,body);
            }
            B(0,29,5,28,6,26,body);
            B(0,30,19,24,3,3,edge,finish:FinishMap.Copper);
            Bolt(0,19,19);
            void Barrel(float y,float z,float diameter,float h,Color tint,FinishMap finish) =>
                batch.Vessels.Part(mount+new Vector3(0,-y,z),new(diameter,h,diameter),tint,finish:finish);
            Barrel(144,6,13,233,bright,FinishMap.Alloy);
            B(0,144,13,4,233,3,edge,finish:FinishMap.Copper);
            B(0,51,10,20,38,14,body);
            B(0,51,17,14,26,3,dark,finish:FinishMap.Grate);
            for (int j=-1;j<=1;j++) B(0,51+j*6,19,9,3,3,edge);
            B(0,71,10,21,6,15,dark);
            B(0,74,10,19,3,13,bright);
            // The bright piston enters a wider pressure cylinder through
            // two seals. Run a return line into the side of the barrel.
            Barrel(190,6,23,128,body,FinishMap.Panel);
            B(0,192,18,15,114,4,dark,finish:FinishMap.Radiator);
            B(0,187,20,8,96,3,bright,finish:FinishMap.Alloy);
            for (int j=0;j<2;j++)
            {
                Barrel(122+j*8,7,26,7,dark,FinishMap.Carbon);
                Barrel(124+j*8,7,27,3,edge,FinishMap.Copper);
            }
            B(10,150,19,14,6,6,edge,finish:FinishMap.Copper);
            Bolt(10,150,23);
        }
        for (int y=99;y<780;y+=78)
        {
            B(0,y,0,rail*2+14,12,33,dark);
            B(0,y,15,rail*2+12,7,5,body);
            if (y>260) continue;
            B(0,y,18,19,3,3,edge,finish:FinishMap.Copper);
            Bolt(-rail,y,18);
            Bolt(rail,y,18);
        }
    }
}
