using Godot;

public sealed partial class PlaceholderModels
{
    private static FinishMap LandscapeFinish(Biome zone) =>
        zone is Biome.Jungle or Biome.Hills or Biome.Wildwood ? FinishMap.Bark : GroundFinish(zone);

    private ShaderMaterial _plume;

    // The plume and its vent scroll together. All vents on the route share
    // one material; the shader uses each mount's local coordinates.
    private void VentPlume(Node3D layer,Vector3 mouth,float scale,bool furnace=false)
    {
        _plume ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://scripts/world/AshPlume.gdshader") };
        var smoke = new MeshInstance3D {
            Name = "AshPlume", Mesh = _halo, MaterialOverride = _plume,
            Position = mouth+Vector3.Up*(88*scale), Scale = new(210*scale,180*scale,1),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        };
        smoke.SetInstanceShaderParameter("furnace",furnace);
        layer.AddChild(smoke);
    }

    // One landmark per stretch, between the near ridge and the distant peaks.
    private float[] BuildRegionalSkylines(MissionRoute route)
    {
        var centers = new float[route.Segments.Count];
        for (int i=0;i<route.Segments.Count;i++)
        {
            var middle = _sections[i].Middle;
            var zone = route.Segments[i].Zone;
            var region = MissionRoute.Regions[(int)zone];
            var rng = new System.Random(unchecked(_landscapeSeed ^ (i+1)*153791));
            var origin = new Vector3((i*MissionRoute.Width+rng.Next(390,890))/MiddleScale,
                rng.Next(-7,23),-143);
            if (MissionRoute.ShipDeck(zone))
                origin.X = Mathf.Lerp(origin.X,(i+.5f)*MissionRoute.Width/MiddleScale,.72f);
            if (zone==Biome.Reactor) origin += new Vector3(41,28,0);
            // Recess broad foundations along the view axis. The largest
            // rotated reef boulder can reach the far flight lane.
            if (zone is Biome.Desert or Biome.Mountain or Biome.SunDunes or Biome.IceFjord)
                origin += new Vector3(0,-13.4f,-58);
            if (zone==Biome.Underwater) origin -= MissionView3D.RideBasis.Z*20;
            // Keep the dial, arrays and house lamps in front of nearby
            // lintels, dishes and windblown tree crowns.
            if (zone is Biome.Ruins or Biome.Industrial or Biome.Station or Biome.City or Biome.Jungle or Biome.Hills)
                origin += MissionView3D.RideBasis.Z*83;
            centers[i] = origin.X;
            float scale = rng.Next(85,114)*.01f;
            int direction = rng.Next(2)==0 ? 1 : -1;
            var art = new Scenery(finish:LandscapeFinish(zone));
            var lights = new Scenery();
            var stone = new Color(region.Ground).Lerp(_wash,.16f);
            var shade = stone.Lerp(new Color(region.Sky),.44f).Darkened(.32f);
            var edge = stone.Lerp(new Color(region.Accent),.36f);
            var glow = new Color(region.Accent).Lerp(Ice,.25f);
            float variation = Mathf.Sin(origin.X*.31f);
            Vector3 P(float x,float y,float z) => origin+new Vector3(x*direction,y,z)*scale;
            void Block(float x,float y,float w,float h,Color c,float angle=0,float z=0,float depth=6,FinishMap? finish=null)
                => art.Part(P(x,y,z),new Vector3(w,h,depth)*scale,c,angle*direction,finish:finish);
            void Line(Vector2 a,Vector2 b,float w,Color c,float z=4)
            {
                var mid = (a+b)*.5f;
                Block(mid.X,mid.Y,a.DistanceTo(b)+1,w,c,(b-a).Angle(),z,w);
            }
            void Lamp(float x,float y,float width,float height,float angle=0)
                => lights.Lamp(P(x,y,13),width*scale,height*scale,glow.Darkened(.22f),angle*direction);
            void Trace(Vector2 a,Vector2 b,float width,Color tint,float z)
            {
                var c = (a+b)*.5f;
                lights.Lamp(P(c.X,c.Y,z),(a.DistanceTo(b)+.6f)*scale,width*scale,tint,(b-a).Angle()*direction);
            }
            void Pennant(float x,float y,float length)
            {
                // The cloth wraps the mast and tapers to a turned-up tip.
                Block(x,y-13,3,42,shade,0,4,4);
                Block(x,y+6,4,4,edge,.785f,4,4);
                var cloth = edge.Lerp(new Color(zone==Biome.Desert ? "ce6447" : "e69658"),.7f);
                var seam = new Vector2(x,y);
                for (int j=0;j<4;j++)
                {
                    var end = seam+new Vector2(length*.25f,2*Mathf.Sin(variation+x+j*1.8f));
                    var mid = seam.Lerp(end,.5f);
                    Block(mid.X,mid.Y,length*.25f+2,9-j*2,j%2==0 ? cloth : cloth.Darkened(.26f),
                        (end-seam).Angle(),5,2);
                    seam = end;
                }
            }
            void Arc(float x,float y,float radius,int steps,float sweep,float width)
            {
                for (int j=0;j<steps;j++)
                {
                    float a = ((j+.5f)/steps-.5f)*sweep;
                    float u = x+radius*Mathf.Sin(a), v = y+radius*Mathf.Cos(a);
                    Block(u,v,radius*sweep/steps+.8f,width,j%3==0 ? stone : shade,-a,5);
                    if (j%3==0) Lamp(u,v,radius*sweep/steps*.63f,2,-a);
                }
            }
            var livery = _faction ?? Faction.IronVow;
            var paint = livery.Paint.Primary.Lerp(shade,.44f);
            if (MissionRoute.ShipDeck(zone) || zone == Biome.Outpost)
            {
                glow = livery.Paint.Accent;
                edge = livery.Paint.Trim.Lerp(shade,.43f);
            }
            switch (zone)
            {
                case Biome.Caldera:
                    float rim = 58+variation*19;
                    // One fluted cone carries the molten channels. Lower,
                    // cooled vents break up the two edges of the silhouette.
                    art.Cones.Part(P(0,rim-178,0),new Vector3(586,356,161)*scale,stone);
                    for (int j=-4;j<=4;j++)
                    {
                        if (j==0) continue;
                        float top = rim-30-37*Mathf.Abs(j)+rng.Next(-26,16);
                        art.Columns.Part(P(j*45,top-136,-46),new Vector3(85,272,71)*scale,
                            shade.Lerp(stone,.54f),-.032f*j*direction,yaw:j);
                    }
                    lights.Lamp(P(0,rim,8),52*scale,4*scale,new("ff9d4a"));
                    VentPlume(middle,P(0,rim-4,17),scale);
                    break;
                case Biome.Dynamo:
                    // Opposed magnetic poles with curved field lines and a forked arc.
                    for (int s=-1;s<=1;s+=2)
                    {
                        float x = s*88;
                        Block(x,-119,34,310,shade,finish:FinishMap.Radiator);
                        Line(new(x,-21),new(x+s*65,-132),13,stone);
                        Line(new(x,-69),new(x+s*65,-132),6,edge);
                        Block(x+31*s,-19,7,139,shade);
                        for (int k=0;k<4;k++) Block(x+31*s,24+k*6,19,3,edge);
                        for (int k=0;k<9;k++)
                        {
                            float y = 2-k*14;
                            Block(x,y,48,8,stone.Lerp(new Color("bd7541"),.42f),z:4,finish:FinishMap.Copper);
                            if (k%3==0) Lamp(x,y,32,1.5f);
                        }
                        Block(x,33,46,49,stone,z:7);
                        Block(x,33,29,36,shade,z:11,finish:FinishMap.Radiator);
                        Block(x-s*26,33,12,60,edge,z:10);
                        Trace(new(x-s*31,9),new(x-s*31,57),3,glow,16);
                        for (int k=0;k<15;k++)
                        {
                            float a = Mathf.Pi*(k+.5f)/15;
                            Lamp(58*Mathf.Cos(a),33+s*56*Mathf.Sin(a),10,1.5f,s*(a+Mathf.Pi/2));
                        }
                    }
                    var pole = new Vector2(-57,33);
                    for (int k=1;k<=18;k++)
                    {
                        var tip = new Vector2(-57+k*(114f/18),k==18 ? 33 : 33+10*Mathf.Sin(variation*4+k*.48f)+rng.Next(-7,8));
                        Trace(pole,tip,4,new("967ad6"),19);
                        Trace(pole,tip,1.4f,new("fff3af"),20);
                        if (k%5==3)
                        {
                            float dy = k%2==0 ? 1 : -1;
                            var fork = tip+new Vector2(10,dy*11);
                            Trace(tip,fork,1,new("b7a2f4"),20);
                            Trace(fork,fork+new Vector2(-2,dy*8),.7f,new("9788cc"),20);
                        }
                        pole = tip;
                    }
                    break;
                case Biome.SunDunes:
                    // Wind-carved buttresses. The amber quartz breaks out at
                    // the foot and along the lee side of each weathered fin.
                    for (int j=-2;j<=2;j++)
                    {
                        float x = j*49+rng.Next(-13,13), top = 69-j*j*22+rng.Next(-32,19);
                        var sand = shade.Lerp(stone,.39f+.16f*variation);
                        art.Rocks.Part(P(x-16,top-171,-20),new Vector3(89,389,79)*scale,
                            sand,-.12f*direction,finish:FinishMap.Sandstone,yaw:j);
                        for (int k=0;k<6;k++)
                            art.Rocks.Part(P(x-k*3,top-k*34,3),new Vector3(82-k*3,51,52)*scale,
                                k%3==0 ? sand : sand.Darkened(.22f),-.14f*direction,finish:FinishMap.Sandstone,yaw:j*.6f+k);
                        int shards = rng.Next(2,5);
                        for (int k=0;k<shards;k++)
                        {
                            float h = rng.Next(21,56), tilt = .58f*k-.34f;
                            var core = new Color("b67842").Lerp(new("ffda85"),rng.NextSingle()*.67f);
                            var socket = P(x+7*k-10,top-34-j*j*6,31);
                            var axis = new Vector3(direction*Mathf.Sin(tilt),Mathf.Cos(tilt),0);
                            art.Shards.Part(socket+axis*(h*.28f*scale),new Vector3(9+k*2,h,11)*scale,
                                core,-tilt*direction,finish:FinishMap.Prism,yaw:j+k);
                            art.Rocks.Part(socket,new Vector3(28,21,19)*scale,sand,finish:FinishMap.Sandstone,yaw:k);
                        }
                    }
                    break;
                case Biome.Abyss:
                    for (int j=-5;j<=5;j++)
                    {
                        float x = j*36, y = 135-3*j*j+rng.Next(-29,29);
                        var socket = P(x,y+22,0);
                        art.Rocks.Part(socket+Vector3.Up*105,new Vector3(108*scale,304,86*scale),
                            shade,.07f*j,finish:FinishMap.Fault,yaw:j);
                        for (int k=-1;k<=1;k++)
                        {
                            float length = rng.Next(43,134), lean = .19f*k+.05f*j;
                            var tip = new Vector2(x+11*k+lean*length,y+18-length);
                            art.Shards.Part(P(tip.X-lean*length*.5f,tip.Y+length*.5f,16),
                                new Vector3(k==0 ? 40 : 18,length*1.16f,32)*scale,
                                k==0 ? shade : stone.Lerp(edge,.24f),Mathf.Pi+lean*direction,yaw:j+k);
                            if (k==1) Trace(tip,tip+new Vector2(-lean*21,21),1.4f,glow,35);
                        }
                        float h = rng.Next(118,265);
                        art.Shards.Part(P(j*33,-261+h*.5f,2),new Vector3(55,h,43)*scale,
                            stone.Darkened(.32f),.063f*j*direction,yaw:j);
                    }
                    for (int s=-1;s<=1;s+=2)
                    {
                        Line(new(s*67,-242),new(s*32,-34),19,shade);
                        Line(new(0,-9),new(s*35,-40),5,stone);
                    }
                    Arc(0,-9,45,26,Mathf.Tau,9);
                    Arc(0,-9,34,20,Mathf.Pi*1.48f,3);
                    Block(0,-9,27,27,stone,.785f,6,finish:FinishMap.Inlay);
                    Lamp(0,-9,6,19);
                    break;
                case Biome.IceFjord:
                    for (int j=-4;j<=4;j++)
                    {
                        float x = j*39, top = 23+Mathf.Sin(j*.91f+variation)*55+rng.Next(-14,15);
                        var blue = shade.Lerp(stone,.63f+.22f*Mathf.Cos(j));
                        // Keep the cliff, snow shelf and pendant icicles in
                        // the same coordinate system, including mirrored faces.
                        art.Columns.Part(P(x,top-176,-8),new Vector3(93,352,85)*scale,blue,
                            finish:FinishMap.Ice,yaw:j);
                        for (int k=-1;k<=1;k++)
                        {
                            float u = x+15*k, y = top-rng.Next(4,51);
                            art.Columns.Part(P(u,y-145,26),new Vector3(25,290,42)*scale,
                                blue.Lerp(edge,rng.NextSingle()*.76f),finish:FinishMap.Ice,yaw:k);
                            for (int n=-1;n<=1;n++)
                            {
                                float h = rng.Next(12,47);
                                art.Shards.Part(P(u+5*n,y-6-h*.44f,44),new Vector3(6,h,11)*scale,
                                    blue.Lerp(Ice,.46f),Mathf.Pi+.038f*n,finish:FinishMap.Ice,yaw:n);
                            }
                        }
                    }
                    break;
                case Biome.Wildwood:
                    // Stagger the shade, sunlit crown and long flowering
                    // tendrils. Each bunch hangs from a fork in the canopy.
                    for (int s=-1;s<=1;s+=2)
                    {
                        var wood = shade.Lerp(new Color("583031"),.43f);
                        Line(new(s*122,-253),new(s*56,55),36,wood);
                        Line(new(s*59,47),new(0,89),24,wood);
                        Line(new(s*67,7),new(s*142,87),16,wood);
                        for (int k=0;k<7;k++)
                        {
                            float x = s*(9+k*25), y = 83+25*Mathf.Sin(variation+k*1.24f+s);
                            var green = stone.Lerp(new Color("7eaf43"),rng.NextSingle()*.46f);
                            art.Crowns.Part(P(x,y,-18),new Vector3(99,62,64)*scale,green,
                                .22f*s,finish:FinishMap.Canopy,yaw:k);
                            art.Crowns.Part(P(x+12,y+19,0),new Vector3(64,43,49)*scale,green.Lightened(.09f),
                                -.31f*s,finish:FinishMap.Canopy,yaw:k);
                            var root = new Vector2(x,y);
                            int leaves = rng.Next(4,11);
                            for (int j=0;j<leaves;j++)
                            {
                                int t = (j+k)%2==0 ? 1 : -1;
                                var bud = root+new Vector2(5*Mathf.Sin(k+j),-14);
                                Line(root,bud,3,shade,17);
                                art.Leaves.Part(P(bud.X+t*6,bud.Y-4,19),new Vector3(13,31-j,11)*scale,
                                    j%3==0 ? green : edge.Darkened(.32f),Mathf.Pi+.9f*t*direction,yaw:k);
                                root = bud;
                            }
                            if (k%2!=0) continue;
                            for (int j=-1;j<=1;j++)
                            {
                                float u = root.X+j*6, v = root.Y-9+Mathf.Abs(j)*6;
                                art.Leaves.Part(P(u,v,20),new Vector3(11,29,12)*scale,
                                    j==0 ? new("ef9563") : new("b95165"),Mathf.Pi+j*.41f*direction,lit:true);
                                lights.Lamp(P(u,v-7,27),3,5,new("ffbf75"));
                            }
                        }
                    }
                    break;
                case Biome.Asteroid:
                    // Recess the rock along the view axis so even its widest
                    // rotation clears the flight lanes. Keep the windows on
                    // the near face, above a platform keyed into the rock.
                    var recess = MissionView3D.RideBasis.Z*76;
                    FloatRock(art,P(0,0,0)-recess,rng.Next(155,196)*scale,stone,variation);
                    if (i%3!=0)
                    {
                        Block(-5,26,45,31,shade,z:-36,depth:86,finish:FinishMap.Radiator);
                        Block(-5,46,62,33,shade,z:6,depth:34,finish:FinishMap.Bulkhead);
                        Block(-5,32,66,5,edge,z:9,depth:38);
                        Block(-5,45,23,18,stone,z:24,depth:3,finish:FinishMap.Radiator);
                        for (int s=-1;s<=1;s+=2) Block(-5+s*23,45,6,27,paint,z:24);
                        Block(-7,60,69,7,paint,z:11,depth:44);
                        Block(-13,72,31,18,stone,z:12,depth:23);
                        Block(-13,81,39,4,edge,z:12,depth:27);
                        for (int j=-2;j<=2;j++)
                            lights.Lamp(P(-13+j*5,73,25),3*scale,5*scale,livery.Paint.Accent);
                        Block(16,78,3,35,edge);
                        Lamp(16,97,3,4);
                        for (int j=0;j<3;j++) Block(16,80+j*5,17-j*4,2,stone);
                        Line(new(-31,68),new(-72,86),4,shade);
                        for (int j=0;j<4;j++)
                            Block(-45-j*9,75+j*4,8,27,stone,-.41f,5,4,FinishMap.Solar);
                    }
                    else for (int j=-2;j<=2;j++)
                    {
                        float h = 44+rng.Next(24)-j*j*6;
                        art.Shards.Part(P(j*12,44,12)-recess,new Vector3(17,h,19)*scale,
                            stone.Lerp(glow,.54f),-j*.34f*direction,yaw:j);
                    }
                    for (int j=0;j<15;j++)
                    {
                        float x = (j-7)*34;
                        FloatRock(art,P(x,x*.27f+(j%2==0 ? 1 : -1)*rng.Next(83,135),rng.Next(-56,50)),
                            rng.Next(5,39)*scale,j%2==0 ? shade : stone,variation+j);
                    }
                    break;
                case Biome.Barrens:
                    // Deep flutes in a long ridge of columnar basalt. Leave a
                    // saddle between the two peaks, with scree below the cleft.
                    for (int j=-8;j<=8;j++)
                    {
                        float x = j*23, y = 46-2*j*j+34*Mathf.Sin(j*.72f+variation*2)+rng.Next(-14,16);
                        var basalt = stone.Lerp(shade,.16f+.65f*rng.NextSingle());
                        art.Columns.Part(P(x-12,y-181,-24),new Vector3(90,351,76)*scale,
                            shade,-.06f*direction,yaw:j);
                        for (int k=0;k<3;k++)
                        {
                            float h = y-k*rng.Next(22,64);
                            float u = x+6*k;
                            art.Columns.Part(P(u,h-156,k*20),new Vector3(39,312,46)*scale,
                                basalt.Lerp(edge,k==0 ? .22f : .05f),-.045f*direction,yaw:j);
                        }
                    }
                    break;
                case Biome.Outpost:
                    // Bunkers beneath a microwave dish. The dish faces away from the mast.
                    for (int j=-1;j<=1;j++)
                    {
                        float x = j*103, y = j==0 ? -9 : -50;
                        Block(x,y-135,97,270,shade,depth:46,finish:FinishMap.Bulkhead);
                        Block(x,y,104,16,paint,depth:51);
                        Block(x,y-11,100,5,edge,depth:53);
                        Block(x,y-34,87,28,stone,z:24,finish:FinishMap.Radiator);
                        Block(x,y+10,79,17,shade,z:3,depth:32);
                        Block(x,y+19,85,4,stone,z:3,depth:36);
                        for (int s=-2;s<=2;s++) lights.Lamp(P(x+s*16,y+11,20),11*scale,4*scale,glow);
                        for (int s=-1;s<=1;s+=2)
                            Block(x+s*42,y-71,9,114,shade,z:27);
                    }
                    Block(-76,18,6,140,stone);
                    for (int j=0;j<4;j++) Block(-76,41+j*12,34-j*7,3,edge);
                    Lamp(-76,91,4,5);
                    Line(new(-32,5),new(6,38),10,stone,22);
                    Line(new(28,5),new(6,38),10,stone,22);
                    for (int j=-6;j<=6;j++)
                        Block(7+j*7,38+j*j*.46f-j*3.6f,10,7,edge,j*.11f-.45f,24);
                    Line(new(-21,61),new(23,80),3,shade,23);
                    Line(new(38,32),new(23,80),3,shade,23);
                    Block(23,80,12,8,paint,-.37f,24);
                    lights.Lamp(P(23,80,28),5*scale,5*scale,glow);
                    break;
                case Biome.Hangar:
                    // An interceptor on its launch cradle, viewed across the bay.
                    var jet = Fit(middle,InterceptorHull(livery),castShadow:false);
                    jet.Name = "CradledInterceptor";
                    jet.Position = origin;
                    jet.Scale = Vector3.One*scale;
                    if (direction<0) jet.RotateY(Mathf.Pi);
                    Block(0,-96,283,23,shade,depth:52,finish:FinishMap.HeatShield);
                    Block(0,-81,255,7,paint,depth:55,finish:FinishMap.DeckPlate);
                    for (int s=-1;s<=1;s+=2)
                    {
                        Line(new(s*87,-90),new(s*48,-34),12,edge);
                        Block(s*86,-216,27,234,shade);
                        Block(s*102,-109,8,51,stone);
                        Lamp(s*102,-79,6,4);
                        float x = 4+s*51;
                        Line(new(x,-31),new(x-s*12,-75),5,stone);
                        Line(new(x-s*12,-75),new(x+s*11,-49),3,shade);
                        Block(x-s*12,-73,26,10,shade);
                        Lamp(x-s*12,-71,17,2);
                        for (int k=0;k<4;k++)
                            lights.Lamp(P(s*(28+k*24),-92,27),11*scale,2*scale,glow.Darkened(.22f));
                    }
                    break;
                case Biome.GunDeck:
                    // A pair of elevated broadside cannons sharing a traverse ring.
                    Block(-32,-177,112,279,shade,depth:45,finish:FinishMap.Radiator);
                    Block(-32,-58,153,25,paint,depth:52);
                    Block(-32,-70,161,6,edge,z:28);
                    for (int j=-3;j<=3;j++)
                        lights.Lamp(P(-32+j*19,-57,28),10*scale,3*scale,glow);
                    for (int j=0;j<2;j++)
                    {
                        var rear = new Vector2(-41,-21+j*29);
                        var axis = Vector2.FromAngle(.31f+variation*.12f);
                        Line(rear,rear+axis*185,14,stone);
                        Line(rear+axis*49,rear+axis*97,21,paint);
                        Line(rear+axis*149,rear+axis*179,19,edge);
                        Line(rear+axis*99,rear+axis*138,5,edge,10);
                        Line(rear+axis*179,rear+axis*189,24,shade);
                        Trace(rear+axis*51,rear+axis*91,2,glow,18);
                        for (int k=0;k<4;k++)
                        {
                            var band = rear+axis*(154+k*6);
                            Block(band.X,band.Y,3,13,shade,axis.Angle(),16);
                        }
                    }
                    Arc(-32,-7,39,20,Mathf.Tau,15);
                    Block(-32,-7,42,42,paint,.785f,22);
                    Block(-32,-7,27,27,shade,.785f,26);
                    Trace(new(-41,-7),new(-23,-7),4,glow,31);
                    Block(-80,5,31,48,stone,.14f,3,27,FinishMap.Radiator);
                    for (int k=0;k<5;k++) Block(-80-k,24-k*8,27,4,edge,.14f,20);
                    break;
                case Biome.Reactor:
                    // The coil continues through the ceiling and the lower deck.
                    Block(0,0,116,690,shade,depth:37,finish:FinishMap.Radiator);
                    var coolant = new Color("56e7cf");
                    for (int j=-3;j<=3;j++)
                    {
                        Block(j*13,0,8,650,stone,z:21);
                        lights.Lamp(P(j*13,0,27),4*scale,485*scale,coolant.Darkened(.24f));
                    }
                    for (int j=-3;j<=3;j++)
                    {
                        int y = j*72;
                        Block(0,y,171,24,shade,z:30,depth:18,finish:FinishMap.Copper);
                        Block(0,y+9,158,8,paint,z:42);
                        for (int s=-1;s<=1;s+=2)
                        {
                            Block(s*63,y,15,38,stone,z:45);
                            lights.Lamp(P(s*49,y,48),8,3,glow);
                        }
                    }
                    // A lit inspection port sits in front of the winding.
                    art.Crowns.Part(P(0,8,48),new Vector3(61,61,26)*scale,coolant,
                        finish:FinishMap.Nacre,lit:true);
                    for (int j=0;j<24;j++)
                    {
                        float a = j*Mathf.Tau/24;
                        float x = 36*Mathf.Sin(a), y = 36*Mathf.Cos(a);
                        Block(x,8+y,11,15,j%3==0 ? edge : shade,-a,56,15);
                        if (j%3!=0) lights.Lamp(P(x,y+8,65),8*scale,2*scale,coolant,-a*direction);
                    }
                    for (int s=-1;s<=1;s+=2)
                    {
                        Block(s*104,0,15,601,stone,finish:FinishMap.Copper);
                        for (int k=-2;k<=2;k++)
                        {
                            Block(s*104,k*72,27,18,shade,z:5);
                            Block(s*87,k*72,29,12,edge,z:3);
                        }
                    }
                    break;
                case Biome.Industrial: // Bucket conveyor and winding tower.
                    for (int s=-1;s<=1;s+=2)
                    {
                        Line(new(s*65,-291),new(s*19,85),10,shade);
                        Block(s*24,72,5,40,stone);
                        Lamp(s*24,93,3,3);
                    }
                    for (int k=0;k<9;k++)
                    {
                        float y = 53-k*34, r = 22+k*4;
                        Line(new(-r,y),new(r+4,y-34),4,stone);
                        Line(new(r,y),new(-r-4,y-34),4,stone);
                    }
                    Block(0,64,68,11,shade);
                    Arc(0,58,24,18,Mathf.Tau,6);
                    for (int j=0;j<6;j++)
                        Line(new(0,58),new Vector2(0,58)+Vector2.FromAngle(j*Mathf.Pi/3+variation)*23,2,stone,7);
                    Block(0,58,9,9,edge,.785f,9);
                    Block(40,47,29,26,shade,0,0,13,FinishMap.Bulkhead);
                    Block(40,61,36,4,edge,0,5);
                    for (int j=0;j<3;j++) Lamp(31+j*9,52,6,6);
                    Line(new(51,34),new(27,6),4,stone);
                    Line(new(-188,-19),new(-23,59),2,stone);
                    Line(new(-194,-36),new(0,56),12,shade,8);
                    for (int k=0;k<8;k++)
                    {
                        Block(-12-24*k,54-11.4f*k,15,9,stone,.44f,10);
                        Lamp(-12-24*k,54-11.4f*k,7,1,.44f);
                    }
                    // A wrapped steam return leads back into the boiler.
                    art.Vessels.Part(P(81,-91,-16),new Vector3(43,250,43)*scale,stone,finish:FinishMap.Copper);
                    for (int k=0;k<5;k++) Block(81,14-k*24,48,6,edge,z:4);
                    Line(new(43,31),new(81,31),7,edge);
                    Block(81,48,16,39,shade,depth:18);
                    Block(81,66,22,6,stone,depth:21);
                    VentPlume(middle,P(81,67,8),scale*.53f,true);
                    break;
                case Biome.Station: // Solar arrays flanking a docking spindle.
                    Block(0,-102,18,406,shade);
                    for (int k=0;k<4;k++) Block(0,87-k*9,33,5,stone);
                    for (int s=-1;s<=1;s+=2)
                    {
                        Line(new(0,12),new(s*145,46),6,shade);
                        for (int k=0;k<5;k++)
                        {
                            float x = s*(37+24*k), y = 12+Mathf.Abs(x)*.235f;
                            Block(x,y,22,61,shade,s*.23f);
                            for (int j=-2;j<=2;j++)
                                Block(x-s*j*2.5f,y+j*11,18,8,stone.Lerp(new("6380cb"),.47f),s*.23f,4,1,FinishMap.Solar);
                            Lamp(x-s*7,y+29,17,1,s*.23f);
                            Lamp(x+s*7,y-29,17,1,s*.23f);
                        }
                    }
                    Arc(0,13,26,16,Mathf.Tau,9);
                    for (int s=-1;s<=1;s+=2)
                    {
                        Line(new(0,93),new(s*123,40),2.5f,stone,-4);
                        Line(new(0,-34),new(s*117,39),3,shade,-4);
                        Block(s*14,88,4,33+s*variation*13,shade);
                        Lamp(s*14,105+s*variation*6.5f,2,4);
                        Block(s*17,-21,5,39,stone,0,6);
                    }
                    for (int k=0;k<8;k++)
                    {
                        var pin = new Vector2(0,13)+Vector2.FromAngle(k*Mathf.Pi/4)*25;
                        Line(new(0,13),pin,3,edge,3);
                    }
                    Block(0,13,21,21,stone,.785f,8);
                    Lamp(0,13,7,7,.785f);
                    break;
                case Biome.Hills:
                case Biome.Jungle: // Canopy walk between stilt houses.
                    bool jungle = zone==Biome.Jungle;
                    for (int s=-1;s<=1;s+=2)
                    {
                        float x = s*98, y = 28+s*15;
                        bool lookout = s*variation>.08f;
                        var roof = jungle ? new Color("4f8557") : new Color("b07051");
                        var eave = stone.Lerp(roof,.44f+.26f*s*variation);
                        if (jungle)
                        {
                            Block(x,y-191,14,380,shade);
                            for (int j=-2;j<=2;j++)
                                Block(x+17*j,y+42-j*j*4,46,12,stone,-j*.36f,7);
                        }
                        else
                        {
                            Block(x,y-191,51,380,shade);
                            Block(x-16,y+46,8,29,shade);
                            Block(x-16,y+59,12,5,stone,finish:FinishMap.Masonry);
                            Block(x-16,y+62,10,2,edge);
                            for (int j=0;j<4;j++)
                            {
                                Block(x,y-15-25*j,53,4,stone,0,5);
                                Lamp(x-9,y-25-25*j,5,8);
                                Lamp(x+9,y-25-25*j,5,8);
                            }
                        }
                        Block(x,y,76,7,shade);
                        Block(x,y+15,47,24,stone,finish:FinishMap.Timber);
                        Block(x,y+29,58,4,shade,0,8);
                        Block(x,y+32,39,3,stone,0,7);
                        Block(x,y+36,7,7,edge,.785f,9);
                        Block(x,y+36,4,4,shade,.785f,11,2);
                        if (lookout)
                        {
                            Block(x,y+52,19,19,shade,z:-3,finish:FinishMap.Timber);
                            Block(x,y+62,25,4,eave,z:-2);
                            Lamp(x,y+56,10,4);
                        }
                        for (int j=-2;j<=2;j++)
                            Block(x+j*15,y+4,2,12,shade,0,10);
                        Block(x,y+9,68,2,edge,0,10);
                        for (int j=-1;j<=1;j++)
                        {
                            Block(x+j*13,y+15,9,14,shade,0,5);
                            Lamp(x+j*13,y+17,6,7);
                            Block(x+j*13,y+12,11,2,edge,0,9,3);
                        }
                        for (int t=-1;t<=1;t+=2)
                        {
                            Line(new(x,y+49),new(x+t*36,y+25),9,eave,6);
                            Line(new(x,y+53),new(x+t*38,y+28),2,eave.Lightened(.19f),11);
                            Block(x+t*34,y+26,6,8,shade,-t*.57f,10,4,FinishMap.Timber);
                            Block(x+t*27,y+3,7,9,shade,0,8);
                            lights.Lamp(P(x+t*28,y+3,14),4*scale,7*scale,new("ffbd70"));
                            Line(new(x,y-35),new(x+t*31,y-3),5,shade);
                            if (jungle)
                            {
                                for (int j=0;j<4;j++)
                                    art.Leaves.Part(P(x+t*(8+j*8),y+46-j*5,10),
                                        new Vector3(10,27,6)*scale,stone,-t*direction*2.22f);
                                Lamp(x+t*29,y-6,3,5);
                            }
                            else
                            {
                                Block(x+t*28,y+20,4,16,shade);
                            }
                        }
                        Pennant(x,lookout ? y+77 : y+61,18+3*s*variation);
                    }
                    Vector2 Bridge(float t) => new(-62+124*t,13+30*t-74*t*(1-t));
                    for (int j=0;j<14;j++)
                    {
                        var a = Bridge(j/14f);
                        var b = Bridge((j+1)/14f);
                        Line(a,b,4,shade);
                        Line(a+Vector2.Down*11,b+Vector2.Down*11,1.6f,stone);
                        if (j%2==0) Block(a.X,a.Y+5,2,13,shade);
                        if (jungle)
                        {
                            float h = 11+16*(1+Mathf.Sin(j*2+variation));
                            Block(a.X,a.Y-h*.5f,2,h,shade);
                            for (int k=0;k<h/9;k++)
                            {
                                int s = k%2==0 ? -1 : 1;
                                art.Leaves.Part(P(a.X+s*3,a.Y-h+k*9,6),new Vector3(7,16,4)*scale,
                                    k==0 && j%3==0 ? new("e07755") : stone,direction*s*3.83f);
                            }
                        }
                        else if (j%2==0)
                        {
                            Block(a.X,a.Y+5,8,8,shade,.785f,7,3,FinishMap.Canvas);
                            Lamp(a.X,a.Y+5,3,3,.785f);
                        }
                        if (j%4==2) Lamp(a.X,a.Y+12,2,2);
                    }
                    break;
                case Biome.Desert: // Eroded sandstone arch with exposed strata.
                    for (int s=-1;s<=1;s+=2)
                    {
                        art.Rocks.Part(P(s*94,-201,0),new Vector3(122,198,83)*scale,shade,
                            s*.1f,finish:FinishMap.Sandstone,yaw:variation);
                        art.Rocks.Part(P(s*106,-138,11),new Vector3(101,74,68)*scale,stone,
                            -s*.21f,finish:FinishMap.Sandstone,yaw:s+variation);
                        art.Rocks.Part(P(s*83,-41,-7),new Vector3(51,256,43)*scale,shade,
                            s*.08f*direction,finish:FinishMap.Sandstone,yaw:variation);
                    }
                    for (int s=-1;s<=1;s+=2)
                    for (int j=0;j<10;j++)
                    {
                        float x = s*(91-j*2+rng.Next(-4,5));
                        float y = -123+j*20;
                        art.Rocks.Part(P(x,y,j*.45f),new Vector3(77+rng.Next(18),37,46)*scale,
                            j%3==0 ? shade : stone,s*.12f,finish:FinishMap.Sandstone,yaw:j*.36f+variation);
                        art.Rocks.Part(P(x+s*10,y+7,17),new Vector3(49,8,12)*scale,edge,
                            s*.09f,finish:FinishMap.Sandstone,yaw:.17f*j);
                    }
                    for (int j=-4;j<=4;j++)
                    {
                        float y = 73-j*j*.87f;
                        art.Rocks.Part(P(j*19,y,3),new Vector3(42,33+Mathf.Abs(j)*3,37)*scale,
                            stone,-j*.09f*direction,finish:FinishMap.Sandstone,yaw:j+variation);
                        art.Rocks.Part(P(j*19,y+12,5),new Vector3(38,11,37)*scale,
                            edge,-j*.09f*direction,finish:FinishMap.Sandstone,yaw:j);
                    }
                    // Dwellings cut into the lee face of the arch.
                    for (int k=0;k<3;k++)
                    {
                        float x = 72+k*7, y = 37-k*25;
                        Block(x,y,42,17,shade,0,27,4);
                        Block(x,y-9,55,4,edge,0,30);
                        for (int j=-1;j<=1;j++)
                        {
                            Block(x+j*12,y,7,11,stone,0,30,3);
                            lights.Lamp(P(x+j*12,y,34),4*scale,7*scale,glow.Darkened(.22f));
                            Block(x+j*12,y-13,3,10,shade,.31f,28);
                        }
                    }
                    Pennant(61,99,27+3*variation);
                    break;
                case Biome.Mountain: // Radio observatory with a faceted dome.
                    Block(0,-152,68,330,shade);
                    Block(0,20,96,25,shade);
                    for (int j=-5;j<=5;j++) Lamp(j*7,22,3,3);
                    art.Radomes.Part(P(0,33,-12),new Vector3(80,80,28)*scale,stone.Lerp(Ice,.24f));
                    Arc(0,33,41,16,Mathf.Pi,6);
                    Line(new(-8,36),new(37,86),9,shade,9);
                    Block(39,88,17,6,edge,-.73f,10);
                    for (int s=-1;s<=1;s+=2)
                    {
                        Line(new(s*88,-130),new(s*27,10),14,shade);
                        Line(new(s*88,-130),new(s*27,10),3,edge,10);
                        // The edge of the ridge can drop below the observatory
                        // during a descent. Sink both legs into snowy outcrops.
                        var footing = P(s*88,-126,1);
                        var granite = shade.Lerp(stone,.46f);
                        art.Rocks.Part(footing+Vector3.Down*92*scale,new Vector3(147,264,83)*scale,
                            granite,s*.19f,finish:FinishMap.Ice,yaw:variation+s);
                        art.Rocks.Part(footing+new Vector3(8*s,-42,14)*scale,new Vector3(96,113,68)*scale,
                            granite.Lightened(.13f),-s*.21f,finish:FinishMap.Ice,yaw:variation*.4f);
                        art.Rocks.Part(footing,new Vector3(78,24,56)*scale,stone.Lerp(Ice,.44f),
                            -s*.16f,finish:FinishMap.Ice,yaw:variation*.38f);
                        Line(new(s*76,-90),new(-s*33,-16),4,stone,7);
                        Block(s*51,32,3,45,stone);
                        Block(s*51,39,15,3,edge);
                        Lamp(s*51,55,3,4);
                        for (int j=0;j<5;j++)
                            Block(s*(j*8+3),72-j*j*1.88f,10,4,edge,-s*j*.2f,9);
                    }
                    Block(0,5,104,5,stone);
                    for (int j=-2;j<=2;j++) Block(j*15,12,2,11,stone);
                    Block(0,16,72,2,stone);
                    for (int j=0;j<3;j++) Block(18+j*4,66+j*4,16,3,edge,-.73f,14);
                    lights.Lamp(P(41,91,14),12*scale,3*scale,new("74dfff"),-.73f*direction);
                    break;
                case Biome.Caves: // Crystals growing down from the cavern ceiling.
                    for (int j=-5;j<=5;j++)
                    {
                        // Lift both the rock and its crystals near open sky.
                        // The stone above every socket continues past the camera.
                        float x = j*28+rng.Next(-8,9), wave = Mathf.Sin(variation+j*2.4f);
                        float shift = 265*(1-CaveDepth(route,i,P(x,0,0).X,MiddleScale))/scale;
                        float y = rng.Next(10,96)+shift;
                        var socket = P(x,162+19*wave+shift,0);
                        art.Rocks.Part(socket+Vector3.Up*83,new Vector3(83*scale,228,62*scale),
                            shade,.13f*wave,finish:FinishMap.Basalt,yaw:j*.8f);
                        var tip = P(x+j*6+9*wave,y-14,6);
                        var axis = tip-socket;
                        float angle = -Mathf.Atan2(axis.X,axis.Y);
                        art.Shards.Part(socket.Lerp(tip,.5f),new((36+9*wave)*scale,axis.Length(),32*scale),
                            shade.Lerp(stone,.35f+.25f*wave),angle,yaw:j+variation);
                        var fork = socket.Lerp(tip,.68f)+Vector3.Back*10;
                        art.Shards.Part(fork,new(17*scale,axis.Length()*.52f,14*scale),
                            edge,angle+.21f*wave,yaw:j);
                        art.Shards.Part(fork+Vector3.Left*(10*wave),new(11*scale,axis.Length()*.41f,12*scale),
                            stone,angle-.45f*wave);
                        // A mineral inclusion behind the tip lights the
                        // narrow face of the longest pendant crystals.
                        if (j%2==0)
                            art.Shards.Part(tip.Lerp(socket,.23f)+Vector3.Back*9,
                                new(7*scale,axis.Length()*.31f,6*scale),edge,angle,lit:true);
                        Lamp(x+j*6+9*wave,y+1,3,10);
                    }
                    break;
                case Biome.Underwater: // Branching coral fans.
                    art.Rocks.Part(P(0,-217,1),new Vector3(188,286,86)*scale,shade,
                        variation*.12f,finish:FinishMap.Reef,yaw:variation);
                    int arms = rng.Next(5,10);
                    for (int j=0;j<arms;j++)
                    {
                        float spread = j*2f/(arms-1)-1;
                        var basePoint = new Vector2(spread*36,-126);
                        var tip = new Vector2(spread*135+rng.Next(-16,17),rng.Next(68,122)-spread*spread*81);
                        var root = P(basePoint.X,basePoint.Y,4);
                        var crown = P(tip.X,tip.Y,4);
                        art.Taper(root,crown,12*scale,shade,FinishMap.Reef);
                        art.Crowns.Part(crown,new Vector3(11,17,10)*scale,edge,-spread*.57f*direction,finish:FinishMap.Polyp);
                        int forks = rng.Next(3,7);
                        for (int k=0;k<forks;k++)
                        {
                            float side = (k+j)%2==0 ? 1 : -1;
                            var a = basePoint.Lerp(tip,.34f+(k+rng.NextSingle())*.63f/forks);
                            var b = a+new Vector2(side*rng.Next(10,30),rng.Next(12,32));
                            var coral = stone.Lerp(new("d3717f"),.44f+.31f*spread);
                            art.Taper(P(a.X,a.Y,4),P(b.X,b.Y,8),6*scale,coral,FinishMap.Reef);
                            art.Crowns.Part(P(b.X,b.Y,9),new Vector3(12,15,10)*scale,coral,
                                -side*.37f*direction,finish:FinishMap.Polyp);
                            Lamp(b.X,b.Y+3,3,3,-side*.37f);
                            var fork = a.Lerp(b,.5f);
                            var bud = fork+new Vector2(-side*5,10+4*variation);
                            art.Taper(P(fork.X,fork.Y,6),P(bud.X,bud.Y,9),3*scale,stone,FinishMap.Reef);
                            art.Crowns.Part(P(bud.X,bud.Y,9),new Vector3(5,7,5)*scale,edge,
                                .29f*side*direction,finish:FinishMap.Polyp);
                        }
                    }
                    break;
                case Biome.Ruins: // Broken solar gate.
                    Arc(0,23,60,26,Mathf.Tau,13);
                    Arc(0,23,45,19,Mathf.Pi*1.65f,4);
                    // A recessed cross holds the central stone and braces both
                    // rings. The outer sun rays still break the silhouette.
                    for (int j=0;j<4;j++)
                    {
                        float a = Mathf.Pi*(.25f+j*.5f)+variation*.16f;
                        var hub = new Vector2(0,23);
                        var dir = Vector2.FromAngle(a);
                        Line(hub,hub+dir*60,4,shade,2);
                        var pin = hub+dir*45;
                        Block(pin.X,pin.Y,9,9,shade,a,7);
                        Block(pin.X,pin.Y,5,5,edge,a,10);
                    }
                    Block(0,23,30,30,shade,.785f,4);
                    Block(0,24,25,25,stone,.785f,6,finish:FinishMap.Inlay);
                    Block(0,24,17,17,edge,.785f,9,finish:FinishMap.Frieze);
                    Lamp(0,24,12,12,.785f);
                    for (int j=-5;j<=5;j++)
                    {
                        float a = j*.29f;
                        var axis = new Vector2(Mathf.Sin(a),Mathf.Cos(a));
                        var p = new Vector2(0,23)+axis*69;
                        Block(p.X,p.Y,6,j%2==0 ? 27 : 14,edge,-a,3);
                        if (j%2==0) Block(p.X,p.Y,3,10,shade,-a,7);
                    }
                    for (int s=-1;s<=1;s+=2)
                    {
                        Block(s*62,-146,31,345,shade);
                        for (int j=0;j<6;j++)
                        {
                            float y = 20-j*24;
                            Block(s*62,y,36,5,stone,0,6,finish:FinishMap.Inlay);
                            for (int k=-1;k<=1;k++)
                                Block(s*62+k*7,y-12,3,18,k==0 ? edge : stone,0,5,3);
                        }
                        for (int j=0;j<3;j++) Block(s*62,25+j*7,44-j*8,6,edge);
                        // Creepers wind down one of the gateposts.
                        if (s==1)
                        {
                            for (int j=0;j<3;j++)
                            {
                                float x = 47+j*14, length = rng.Next(2,9);
                                Block(x,38-length*4,2,length*8,shade,z:11);
                                for (int k=0;k<length;k++)
                                    art.Leaves.Part(P(x+(k%2==0 ? 3 : -3),36-k*8,13),new Vector3(9,16,6)*scale,
                                        new("759150"),direction*(k%2==0 ? 3.8f : 2.48f));
                            }
                        }
                    }
                    break;
                case Biome.City: // Sky restaurant and antenna array.
                    Block(0,-121,38,370,shade);
                    for (int j=-2;j<=2;j++) Block(j*7,-37,3,160,stone,0,5);
                    for (int j=0;j<6;j++) Block(0,18+j*6,43+j*19,7,stone);
                    Block(0,58,153,18,shade,finish:FinishMap.Bulkhead);
                    for (int j=-9;j<=9;j++)
                    {
                        var neon = j%4==0 ? new Color("f789c1") : glow.Darkened(.19f);
                        lights.Lamp(P(j*7,58,13),5*scale,9*scale,neon);
                    }
                    Block(0,69,166,5,stone);
                    Block(0,75,69,8,shade);
                    Block(0,80,58,2,edge);
                    Lamp(0,70,149,2);
                    Trace(new(-76,47),new(76,47),2,new("ed72af"),13);
                    for (int j=0;j<5;j++) Lamp(0,6-j*21,2,14);
                    for (int s=-1;s<=1;s+=2)
                    {
                        Block(s*66,41,27,3,shade);
                        Line(new(s*23,13),new(s*75,49),4,edge,7);
                        Block(s*72,31,6,19,shade);
                        Lamp(s*72,31,3,13);
                        Line(new(0,114),new(s*66,69),1.5f,stone);
                    }
                    for (int j=-2;j<=2;j++)
                    {
                        float h = 51-j*j*10;
                        Block(j*13,71+h*.5f,3,h,shade);
                        Lamp(j*13,71+h,3,3);
                    }
                    break;
            }
            var landmark = art.Attach(middle,zone==Biome.Underwater ? Bough : Casting,"RegionalLandmark");
            landmark.SetMeta("biome",(int)zone);
            AttachLights(lights,middle);
        }
        return centers;
    }
}
