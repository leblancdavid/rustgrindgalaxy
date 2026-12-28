using Godot;

public sealed partial class PlaceholderModels
{
    private static FinishMap LandscapeFinish(Biome zone) =>
        zone is Biome.Jungle or Biome.Hills ? FinishMap.Bark : GroundFinish(zone);

    // A single landmark per stretch, in front of the distant peaks and behind
    // the ridge. Keep these on the same parallax transform as the skyline.
    private float[] BuildRegionalSkylines(MissionRoute route)
    {
        var centers = new float[route.Segments.Count];
        for (int i=0;i<route.Segments.Count;i++)
        {
            var zone = route.Segments[i].Zone;
            var region = MissionRoute.Regions[(int)zone];
            var rng = new System.Random(unchecked(_landscapeSeed ^ (i+1)*153791));
            var origin = new Vector3((i*MissionRoute.Width+rng.Next(390,890))*MiddleSpeed,
                rng.Next(-7,23),-143);
            // The broad arch and observatory bases would otherwise poke
            // through the trees on the faster ridge. Preserve screen height.
            if (zone is Biome.Desert or Biome.Mountain) origin += new Vector3(0,-13.4f,-58);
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
            switch (zone)
            {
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
                                Block(x-s*j*2.5f,y+j*11,18,8,stone,s*.23f,4,1,FinishMap.Solar);
                            Lamp(x-s*7,y+29,17,1,s*.23f);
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
                    Block(0,13,21,21,stone,.785f,8);
                    Lamp(0,13,7,7,.785f);
                    break;
                case Biome.Hills:
                case Biome.Jungle: // Canopy walk between stilt houses.
                    bool jungle = zone==Biome.Jungle;
                    for (int s=-1;s<=1;s+=2)
                    {
                        float x = s*98, y = 28+s*15;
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
                        for (int j=-2;j<=2;j++)
                            Block(x+j*15,y+4,2,12,shade,0,10);
                        Block(x,y+9,68,2,edge,0,10);
                        for (int j=-1;j<=1;j++)
                        {
                            Block(x+j*13,y+15,9,14,shade,0,5);
                            Lamp(x+j*13,y+17,6,7);
                        }
                        for (int t=-1;t<=1;t+=2)
                        {
                            Line(new(x,y+49),new(x+t*36,y+25),9,jungle ? shade : edge,6);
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
                                Line(new(x,y+53),new(x+t*39,y+27),2,stone,10);
                                Block(x+t*28,y+20,4,16,shade);
                            }
                        }
                        Pennant(x,y+61,18+3*s*variation);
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
                            art.Leaves.Part(P(a.X+3,a.Y-h,6),new Vector3(6,16,4)*scale,stone,direction*3.65f);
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
                    for (int j=0;j<8;j++)
                        Block(0,33+j*5,Mathf.Sqrt(1600-j*j*25)*2,6,shade);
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
                    break;
                case Biome.Caves: // Crystals growing down from the cavern ceiling.
                    for (int j=-5;j<=5;j++)
                    {
                        // Lift both the rock and its crystals near open sky.
                        // The stone above every socket continues past the camera.
                        float x = j*28+rng.Next(-8,9), wave = Mathf.Sin(variation+j*2.4f);
                        float shift = 265*(1-CaveDepth(route,i,P(x,0,0).X,MiddleSpeed))/scale;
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
                        Line(basePoint,tip,12,shade);
                        int forks = rng.Next(3,7);
                        for (int k=0;k<forks;k++)
                        {
                            float side = (k+j)%2==0 ? 1 : -1;
                            var a = basePoint.Lerp(tip,.34f+(k+rng.NextSingle())*.63f/forks);
                            var b = a+new Vector2(side*rng.Next(10,30),rng.Next(12,32));
                            Line(a,b,6,stone,6);
                            Block(b.X,b.Y,7,8,edge,-side*.37f,9,finish:FinishMap.Polyp);
                            Lamp(b.X,b.Y+3,3,3,-side*.37f);
                            var fork = a.Lerp(b,.5f);
                            var bud = fork+new Vector2(-side*5,10+4*variation);
                            Line(fork,bud,3,stone,7);
                            Block(bud.X,bud.Y,4,6,edge,.29f*side,9);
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
                    }
                    break;
                case Biome.City: // Sky restaurant and antenna array.
                    Block(0,-121,38,370,shade);
                    for (int j=-2;j<=2;j++) Block(j*7,-37,3,160,stone,0,5);
                    for (int j=0;j<6;j++) Block(0,18+j*6,43+j*19,7,stone);
                    Block(0,58,153,18,shade,finish:FinishMap.Bulkhead);
                    for (int j=-9;j<=9;j++) Lamp(j*7,58,5,9);
                    Block(0,69,166,5,stone);
                    Block(0,75,69,8,shade);
                    Block(0,80,58,2,edge);
                    Lamp(0,70,149,2);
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
            var landmark = art.Attach(_middle,Casting,"RegionalLandmark");
            landmark.SetMeta("biome",(int)zone);
            AttachLights(lights,_middle);
        }
        return centers;
    }
}
