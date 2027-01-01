using Godot;
using System.Collections.Generic;

public sealed partial class PlaceholderModels
{
    // Regional silhouettes on the rear shoulder and ridge. Short scatter
    // still comes from the pack.
    private static Form RegionalProp(Biome zone) => zone switch
    {
        Biome.Industrial => Form.Kiln, Biome.Station => Form.Collector,
        Biome.Jungle => Form.Heliconia, Biome.Hills => Form.Sunflower,
        Biome.Desert => Form.Yucca, Biome.Mountain => Form.Windsock,
        Biome.Underwater => Form.SeaFan, Biome.Caves => Form.ShelfFungus,
        Biome.Ruins => Form.SunShrine, Biome.City => Form.Marquee,
        Biome.Asteroid => Form.CoreDrill, Biome.Barrens => Form.BasaltColumns,
        Biome.Outpost => Form.Radome, Biome.Hangar => Form.Loader,
        Biome.GunDeck => Form.Magazine, Biome.Reactor => Form.CoolantPump,
        Biome.Caldera => Form.Fumarole, Biome.Dynamo => Form.TeslaCoil,
        Biome.SunDunes => Form.SunAloe, Biome.Abyss => Form.LanternCaps,
        Biome.IceFjord => Form.Serac, Biome.Wildwood => Form.Pitcher,
        _ => throw new System.ArgumentOutOfRangeException(nameof(zone))
    };

    private void DressBackdrop(LevelTile tile,Scenery batch,bool split,List<float>? actors)
    {
        var zone = tile.Zone;
        var region = MissionRoute.Regions[(int)zone];
        var paint = new Color(region.Ground).Lerp(_wash,.12f).Darkened(.18f);
        var trim = DeckTrim(zone).Lerp(paint,.33f);
        int stretch = Mathf.RoundToInt(tile.Position.X/MissionRoute.Width);
        var rng = new System.Random(TileSeed(tile)^0x434f4153);
        var kind = RegionalProp(zone);
        var (reach,_,_) = Footprint(kind);
        // Keep the downed courier as an occasional find. Vary its position
        // independently of the terrain rolls and leave room for the wing.
        bool wreck = !split && stretch>0 && stretch%7==(uint)_landscapeSeed%7 && zone<=Biome.City;
        int first = rng.Next(2);
        // Machinery and flowering plants also appear among the rim props on
        // mineral worlds. Keep some open space between those silhouettes.
        int groups = MissionRoute.Deposit(zone).HasValue || MissionRoute.ShipDeck(zone) ? 1 : 2;
        for (int i=0;i<groups;i++)
        {
            bool freight = wreck && i==0;
            float scale = rng.Next(82,119)*.01f;
            float radius = freight ? 111 : reach*scale;
            for (int n=0;n<9;n++)
            {
                float x = MissionRoute.Width/2*((first+i)%2)+rng.Next(126,515);
                float site = tile.Position.X+x;
                if (actors!=null && actors.Exists(a=>Mathf.Abs(a-site)<radius+25)) continue;
                float height = split ? tile.LeftGroundY : tile.GetGroundYAt(x);
                float left = split ? height : tile.GetGroundYAt(x-radius);
                float right = split ? height : tile.GetGroundYAt(x+radius);
                if (height==-1 || left==-1 || right==-1 || Mathf.Abs(left-right)>radius ||
                    Mathf.Abs(left+right-2*height)>23) continue;
                // Reserve the whole cluster, even for plants. Adjacent trees
                // can interleave with one another but leave these crowns clear.
                float slope = Mathf.Atan2(left-right,radius*2);
                float lean = 120*(freight ? 1 : scale)*Mathf.Sin(slope);
                if (!_backdrop.Reserve(site,radius+Mathf.Max(0,lean),radius+Mathf.Max(0,-lean))) continue;
                var foot = new Vector3(site,-tile.Position.Y-height-24,-106);
                if (freight) LostFreight(batch,foot,zone,stretch/7%3,slope);
                else batch.Draw(kind,foot,scale,paint,trim,slope);
                break;
            }
        }
    }

    private sealed partial class Scenery
    {
        // Mirror in local space before tilting the assembly around its foot.
        private void DrawRegional(Form kind,Vector3 foot,float scale,Color body,Color trim,float slope)
        {
            var rng = SiteRandom(foot,(int)kind);
            float side = kind==Form.Windsock || rng.Next(2)==0 ? 1 : -1;
            float variation = rng.NextSingle()*2-1;
            var dark = body.Darkened(.48f);
            var steel = body.Lerp(new Color("92a6b6"),.35f);
            var ivory = steel.Lerp(Ice,.5f);
            var brass = new Color("c88745").Lerp(trim,.29f);
            float flex = _foliage==null ? 0 : kind switch
            {
                Form.SeaFan => -.055f,
                Form.Heliconia or Form.Sunflower or Form.Pitcher => .065f,
                Form.Yucca or Form.SunAloe => .032f,
                _ => 0
            };
            float phase = Mathf.PosMod(foot.X*.014f,Mathf.Tau);
            var mount = new Basis(Vector3.Back,slope);
            Vector3 P(float x,float y,float z=0) => foot+mount*new Vector3(x*side,y,z)*scale;
            void Part(float x,float y,float z,float w,float h,float d,Color color,float tilt=0,
                FinishMap map=FinishMap.Enamel,Scenery shape=null,bool lit=false,float yaw=0)
                => (shape ?? this).Part(P(x,y,z),new Vector3(w,h,d)*scale,color,slope+tilt*side,
                    flex==0 ? default : new(y*scale,100*scale,phase,flex),map,yaw*side,lit:lit);
            void Rod(Vector2 a,Vector2 b,float z,float width,Color color,FinishMap map=FinishMap.Alloy)
            {
                // Stems, petals and fruit share a root and a wind phase.
                var mid = (a+b)*.5f;
                float length = a.DistanceTo(b)+width*.8f;
                if (map is FinishMap.Bark or FinishMap.Polyp)
                    Part(mid.X,mid.Y,z,width*1.24f,length,width*1.24f,color,(b-a).Angle()-Mathf.Pi/2,map,Limbs);
                else Part(mid.X,mid.Y,z,length,width,width*1.2f,color,(b-a).Angle(),map);
            }
            void Tube(float x,float y,float w,float h,Color color,FinishMap map=FinishMap.Panel,float z=0)
                => Part(x,y,z,w,h,w,color,map:map,shape:Vessels);
            void Slot(float x,float y,float z,float width,float height,Color color,float angle=0)
                => Part(x,y,z,width,height,1.6f,color,angle,lit:true);
            void Base(float width)
            {
                Part(0,5,0,width,23,21,dark,map:FinishMap.Bulkhead);
                Part(0,17,0,width+3,5,24,steel);
                Part(0,12,11,width-9,2.4f,2,trim);
                // Cast feet, a recessed intake and two captive fasteners.
                Part(0,4,11,width*.51f,9,3,body,map:FinishMap.Radiator);
                for (int s=-1;s<=1;s+=2)
                {
                    float x = s*(width*.5f-4);
                    Part(x,5,10,7,21,6,steel);
                    Part(x,9,13,4.6f,4.6f,2,dark,.785f);
                    Part(x,9,14,2.3f,2.3f,1.4f,brass,.785f);
                }
            }
            void Stone(float x,float y,float z,float w,float h,Color color,float tilt=0,FinishMap map=FinishMap.Basalt)
                => Part(x,y,z,w,h,w*.76f,color,tilt,map,Rocks,yaw:variation+x*.29f);
            void Blade(Vector2 root,float angle,float z,float w,float length,Color color,bool luminous=false,float? yaw=null)
            {
                var mid = root+new Vector2(Mathf.Sin(angle),Mathf.Cos(angle))*length*.39f;
                Part(mid.X,mid.Y,z,w,length,w*.69f,color,-angle,FinishMap.Frond,Leaves,luminous,yaw ?? angle+.4f);
            }
            switch (kind)
            {
                case Form.Kiln:
                    Base(55);
                    Tube(0,46,43,62,body,FinishMap.Radiator);
                    Tube(0,65,36,44,dark,FinishMap.Copper);
                    Tube(0,85,44,8,steel);
                    for (int i=0;i<3;i++) Tube(0,26+i*15,47,5,i==2 ? brass : steel);
                    for (int i=-2;i<=2;i++)
                    {
                        Part(i*7,41,21,6,19,4,dark);
                        Slot(i*7,41,23,3,15,new("ff9d44"));
                    }
                    for (int s=-1;s<=1;s+=2)
                    {
                        Tube(26*s,40,7,44,brass,FinishMap.Copper);
                        Rod(new(26*s,60),new(12*s,73),0,7,brass,FinishMap.Copper);
                        Tube(s*26,51,10,4,steel);
                        Tube(s*26,29,10,4,steel);
                        Tube(s*12,96,13,21,dark,FinishMap.Grate);
                        Tube(s*12,92,15,4,brass,FinishMap.Copper);
                        Tube(s*12,105,16,5,steel);
                        Tube(s*12,107,11,2,Ink,FinishMap.Carbon);
                    }
                    break;
                case Form.Collector:
                    Base(34);
                    Tube(0,53,9,78,steel);
                    for (int j=0;j<4;j++) Tube(0,28+j*6,16,3,dark);
                    float angle = .34f*variation;
                    var axis = Vector2.FromAngle(angle);
                    var center = new Vector2(0,65);
                    Rod(center-axis*43,center+axis*43,0,6,dark);
                    for (int s=-1;s<=1;s+=2)
                    {
                        var end = center+axis*s*44;
                        Part(end.X,end.Y,2,3,41,7,dark,angle);
                        for (int k=-1;k<=1;k+=2)
                        {
                            var cap = end+axis.Orthogonal()*k*18;
                            Part(cap.X,cap.Y,3,5,6,9,brass,angle);
                        }
                        for (int j=0;j<3;j++)
                        {
                            var c = center+axis*s*(14+j*12);
                            Part(c.X,c.Y,3,12,39,5,steel,angle);
                            for (int k=-1;k<=1;k++)
                            {
                                var cell = c+axis.Orthogonal()*k*12;
                                Part(cell.X,cell.Y,6,10,10,2,new("4962ae"),angle,FinishMap.Solar);
                            }
                        }
                    }
                    Part(0,65,7,15,18,9,body,angle,FinishMap.Radiator);
                    Slot(0,65,12,3,9,new("ffad78"),angle);
                    Tube(0,94,6,7,trim);
                    break;
                case Form.Windsock:
                    Stone(0,3,0,45,21,body,map:FinishMap.Ice);
                    Tube(0,45,4,94,steel);
                    Tube(0,15,11,13,dark,FinishMap.Copper);
                    Tube(0,21,13,4,steel);
                    for (int j=0;j<3;j++) Tube(0,36+j*13,6,5,brass);
                    Tube(0,93,7,6,ivory);
                    for (int s=-1;s<=1;s+=2) Rod(new(0,86),new(12,86+s*9),0,1.5f,dark);
                    var lip = new Vector2(12,86);
                    for (int j=0;j<5;j++)
                    {
                        float a = -.06f-j*.079f+.15f*variation;
                        var end = lip+Vector2.FromAngle(a)*7;
                        var c = (end+lip)*.5f;
                        Part(c.X,c.Y,0,19-j*2.5f,9,17-j*2,j%2==0 ? new("dc5532") : ivory,
                            a-Mathf.Pi/2,FinishMap.Canvas,Vessels);
                        if (j==0 || j==4)
                        {
                            var seam = c+Vector2.FromAngle(a)*(j==0 ? -3.3f : 3.3f);
                            Part(seam.X,seam.Y,0,20-j*2.5f,2,18-j*2,brass,a-Mathf.Pi/2,FinishMap.Canvas,Vessels);
                        }
                        lip = end;
                    }
                    break;
                case Form.SunShrine:
                    Part(0,30,0,36,68,31,body,map:FinishMap.Masonry);
                    Part(0,6,0,49,14,41,dark,map:FinishMap.Masonry);
                    Part(0,13,0,44,5,37,brass,map:FinishMap.Frieze);
                    for (int i=0;i<3;i++) Part(0,55+i*6,0,41+i*6,6,36,steel,map:FinishMap.Frieze);
                    Part(0,37,16,17,32,4,dark,map:FinishMap.Inlay);
                    for (int s=-1;s<=1;s+=2)
                    {
                        Part(s*15,35,17,6,37,5,brass,map:FinishMap.Copper);
                        Part(s*22,79,0,8,24,9,body,-s*.29f,FinishMap.Masonry);
                        for (int k=0;k<3;k++)
                            Part(s*(13+k*5),87+k*4,-2,3,18-2*k,5,brass,-s*(.45f+.35f*k),FinishMap.Copper);
                        for (int i=0;i<5;i++)
                            Blade(new(s*20,69-i*6),s*(2.4f+i%2),20,8,15,new("65854a"));
                    }
                    Part(0,86,0,25,25,19,brass,.785f,FinishMap.Frieze);
                    Part(0,86,10,18,18,4,dark,.785f);
                    Slot(0,86,13,10,10,new("ffbc65"),.785f);
                    break;
                case Form.Marquee:
                    Base(41);
                    for (int s=-1;s<=1;s+=2)
                    {
                        Part(s*10,36,0,4,41,6,steel);
                        Part(s*27,65,1,5,34,9,body);
                        Slot(s*27,67,6,2,23,trim);
                        Part(s*10,29,0,9,6,9,brass);
                        Part(0,66+s*25,4,43,4,5,steel,map:FinishMap.Radiator);
                        Part(s*20,66+s*24,6,6,5,3,brass);
                    }
                    Part(0,66,0,51,54,9,dark,map:FinishMap.Carbon);
                    var neon = variation<0 ? new Color("f378b7") : new Color("68dceb");
                    // A ringed planet painted in two colors of neon.
                    for (int j=0;j<18;j++)
                    {
                        float a = j*Mathf.Tau/18;
                        Slot(14*Mathf.Sin(a),67+14*Mathf.Cos(a),5,5.3f,2,neon,-a);
                    }
                    Slot(0,67,7,43,3,ivory,.34f);
                    Slot(-15,81,6,2,6,ivory);
                    Slot(-15,81,6,5,2,ivory);
                    Slot(17,57,6,2,2,neon);
                    for (int j=-2;j<=2;j++) Slot(j*7,46,5,4,2,neon);
                    break;
                case Form.CoreDrill:
                    Stone(0,6,0,72,43,dark);
                    for (int s=-1;s<=1;s+=2)
                    {
                        Rod(new(s*32,8),new(s*10,79),0,6,steel);
                        Rod(new(s*24,36),new(-s*11,69),-5,3,dark);
                        Part(s*27,23,1,9,21,10,brass,-s*.29f);
                        Part(s*17,55,3,9,14,8,dark,-s*.29f,FinishMap.Radiator);
                        Stone(s*29,6,6,29,23,body);
                    }
                    Tube(0,42,10,62,brass,FinishMap.Copper);
                    for (int j=0;j<5;j++) Part(0,22+8*j,0,17,4,17,steel,.27f,FinishMap.Alloy,Vessels);
                    Tube(0,61,21,10,dark,FinishMap.Radiator);
                    Tube(0,58,22,3,brass);
                    Part(0,76,0,38,22,21,body,map:FinishMap.Bulkhead);
                    Part(0,88,0,42,5,23,brass);
                    Part(-11,97,0,4,17,4,ivory);
                    for (int j=-1;j<=1;j++) Slot(8*j,78,11,5,4,trim);
                    break;
                case Form.Radome:
                    Base(43);
                    for (int s=-1;s<=1;s+=2)
                    {
                        Rod(new(s*16,16),new(s*9,53),0,6,steel);
                        Rod(new(s*16,19),new(-s*10,50),0,3,dark);
                    }
                    Tube(0,53,45,13,trim);
                    Part(0,76,0,56,54,56,ivory,map:FinishMap.Alloy,shape:Radomes);
                    Tube(0,61,51,6,body);
                    Tube(0,65,54,2,brass);
                    Tube(0,102,11,4,steel);
                    Tube(0,106,4,7,trim);
                    for (int j=-2;j<=2;j++) Slot(j*7,53,22,4,2,ivory);
                    Part(-26,70,0,2,38,3,steel);
                    Slot(-26,90,1,3,4,trim);
                    break;
                case Form.Loader:
                    Base(51);
                    Part(-10,30,0,21,21,23,body,map:FinishMap.Radiator);
                    var elbow = new Vector2(-28,74+variation*8);
                    var wrist = new Vector2(27,62-variation*9);
                    Rod(new(-10,30),elbow,0,15,body);
                    Rod(new(-3,32),elbow+new Vector2(10,0),2,4,ivory);
                    Rod(elbow,wrist,0,11,trim);
                    Rod(elbow+Vector2.Down*8,wrist+Vector2.Down*8,0,4,steel);
                    Rod(elbow.Lerp(wrist,.24f),elbow.Lerp(wrist,.74f),6,6,dark);
                    Rod(elbow.Lerp(wrist,.29f),elbow.Lerp(wrist,.61f),8,2,brass);
                    Rod(new(-10,30),elbow.Lerp(new(-10,30),.47f),8,7,steel,FinishMap.Radiator);
                    foreach (var hinge in new[]{elbow,wrist})
                    {
                        Part(hinge.X,hinge.Y,0,18,18,18,dark,.785f);
                        Part(hinge.X,hinge.Y,9,11,11,4,steel,.785f);
                        Slot(hinge.X,hinge.Y,12,4,4,trim,.785f);
                    }
                    for (int s=-1;s<=1;s+=2)
                    {
                        var claw = wrist+new Vector2(s*13,-18);
                        Rod(wrist,claw,0,5,ivory);
                        Rod(claw,claw+new Vector2(-s*4,-9),0,5,brass);
                        Part(claw.X,claw.Y,3,6,6,2,dark,.785f);
                        Part(claw.X,claw.Y,4,3,3,2,steel,.785f);
                    }
                    break;
                case Form.Magazine:
                    // Side-loading rack. The rim, driving band and pointed nose
                    // stay visible between the retaining strap and the end stops.
                    Base(82);
                    Part(0,46,-7,84,56,11,Ink,map:FinishMap.Radiator);
                    var casing = new Color("577698");
                    for (int j=0;j<3;j++)
                    {
                        float y = 28+j*18;
                        Part(0,y-8,2,80,3,21,steel,map:FinishMap.Alloy);
                        if (j==2 && variation<-.5f) continue;
                        Part(-8,y,5,13,54,13,casing,Mathf.Pi/2,FinishMap.Alloy,Vessels);
                        Part(-34,y,5,14,5,14,ivory,Mathf.Pi/2,FinishMap.Alloy,Vessels);
                        Part(-28,y,5,14,2,14,dark,Mathf.Pi/2,FinishMap.Carbon,Vessels);
                        Part(7,y,5,14,2,14,brass,Mathf.Pi/2,FinishMap.Copper,Vessels);
                        Part(23,y,5,14,26,14,ivory,-Mathf.Pi/2,FinishMap.Alloy,Shards);
                        Part(12,y,5,15,6,15,Gold,Mathf.Pi/2,FinishMap.Copper,Vessels);
                    }
                    for (int s=-1;s<=1;s+=2)
                    {
                        Part(s*41,45,0,7,61,27,steel,map:FinishMap.Bulkhead);
                        Part(s*13,81,0,5,12,6,steel);
                    }
                    Part(0,86,0,31,5,6,steel);
                    Part(0,75,0,93,9,32,Ink,map:FinishMap.Bulkhead);
                    Part(-21,46,14,8,66,5,Ink);
                    Part(-21,19,17,12,7,4,trim);
                    Part(-21,75,17,12,7,4,trim);
                    Part(-21,45,17,14,12,4,steel);
                    Part(-21,45,19,9,7,2,Ink);
                    Part(-21,45,20,3,11,2,brass);
                    for (int j=-1;j<=1;j++) Part(8+j*9,75,17,5,7,3,Gold,-.4f);
                    break;
                case Form.CoolantPump:
                case Form.TeslaCoil:
                    Base(46);
                    if (kind==Form.TeslaCoil)
                    {
                        Tube(0,56,15,81,dark,FinishMap.Copper);
                        for (int j=0;j<9;j++) Tube(0,28+j*6,29-j,4,brass,FinishMap.Copper);
                        Tube(0,87,51,14,steel,FinishMap.Alloy);
                        Tube(0,89,53,3,trim);
                        Tube(0,81,43,4,dark,FinishMap.Radiator);
                        Tube(0,94,27,5,brass,FinishMap.Copper);
                        for (int s=-1;s<=1;s+=2)
                        {
                            Rod(new(s*17,18),new(s*8,37),-3,4,steel);
                            Tube(s*17,21,9,7,brass);
                        }
                        Tube(0,99,7,11,ivory);
                        Slot(0,105,2,5,4,new("fff4ac"));
                    }
                    else
                    {
                        Tube(0,52,37,74,dark,FinishMap.Radiator);
                        for (int s=-1;s<=1;s+=2)
                        {
                            Tube(s*22,43,8,48,steel,FinishMap.Copper);
                            Rod(new(s*22,65),new(s*12,79),0,7,steel);
                            for (int j=0;j<3;j++) Tube(s*22,29+j*16,11,4,brass);
                        }
                        for (int j=-2;j<=2;j++) Slot(j*6,51,19,3,44,new("58bbb6"));
                        for (int j=0;j<3;j++) Tube(0,27+j*25,44,9,j==1 ? trim : body);
                        Tube(0,88,26,9,steel);
                        // The dial sits on the collar, clear of the lit tubes.
                        Part(0,52,23,22,22,7,steel,.785f,FinishMap.Alloy);
                        Part(0,52,27,17,17,4,dark,.785f);
                        Slot(0,52,30,3,3,ivory);
                        Slot(3,54,30,8,1.8f,new("ffb65b"),.6f);
                        for (int k=-2;k<=2;k++)
                            Part(7*Mathf.Sin(k*.64f),52+7*Mathf.Cos(k*.64f),29.5f,1.1f,2,1.4f,ivory,-k*.64f);
                    }
                    break;
                case Form.BasaltColumns: case Form.Fumarole: case Form.Serac:
                    bool hot = kind==Form.Fumarole, ice = kind==Form.Serac;
                    for (int j=-2;j<=2;j++)
                    {
                        float x = j*16, h = 86+21*Mathf.Sin(variation*4+j*1.8f)-j*j*9;
                        var rock = body.Lerp(steel,rng.NextSingle()*.38f);
                        if (ice)
                        {
                            float a = -.13f*j+.12f*variation;
                            Part(x,h*.42f,0,24,h*1.17f,19,rock.Lerp(trim,.27f),a,FinishMap.Ice,Shards,yaw:j);
                            Part(x,h*.21f,10,14,h*.62f,15,trim,a*1.75f,FinishMap.Prism,Shards,yaw:j);
                            Stone(x,8,13,29,27,ivory,a,FinishMap.Ice);
                            Part(x+5,16,22,7,15+j*j,6,rock.Lerp(ivory,.42f),a+.51f,FinishMap.Ice,Shards,yaw:j+.5f);
                            continue;
                        }
                        float lean = variation*.13f;
                        bool active = hot && j is 0 or 1;
                        if (hot) h *= active ? .91f : .64f;
                        Part(x+lean*h*.5f,h*.44f,j*2,22,h*1.12f,19,rock,-lean,
                            active ? FinishMap.Fault : FinishMap.Basalt,Columns,yaw:j*1.37f);
                        Stone(x,5,10,29,22,dark);
                        // Shorter, broken columns in front interrupt the regular
                        // row. Reflected heat picks out the inner edges.
                        float stump = 13+h*(.14f+.08f*Mathf.Sin(j*4+variation));
                        Part(x-6,stump*.43f,14,13,stump,14,rock.Lerp(dark,.4f),-.07f*j,
                            FinishMap.Basalt,Columns,yaw:j+.27f);
                        Stone(x+3,5,20,13+2*j,10,steel.Lerp(rock,.6f),-.17f*j);
                        if (active)
                            Part(x-2,12,16,4,14+j*5,6,new("db4c17"),-.31f,FinishMap.Fault,Shards,lit:true);
                    }
                    break;
                case Form.Heliconia: case Form.Sunflower: case Form.Yucca: case Form.SunAloe: case Form.Pitcher:
                    var foliage = new Color(kind switch {
                        Form.Heliconia => "20875e", Form.Sunflower => "89a743", Form.Yucca => "65917a",
                        Form.SunAloe => "498e95", _ => "398457"
                    }).Lerp(body,.23f);
                    var flower = new Color(kind switch {
                        Form.Heliconia => "ef5436", Form.Sunflower => "ffb948",
                        Form.Pitcher => "e66378", Form.Yucca => "ffdeb2", _ => "e46a28"
                    });
                    // Yucca has a tall spike above narrow swords. Aloe spreads
                    // low, with fleshy blue leaves and curved orange flowers.
                    var (width,height,spread) = kind switch
                    {
                        Form.Yucca => (10,65,.20f), Form.SunAloe => (21,53,.28f),
                        Form.Heliconia => (24,51,.23f), _ => (18,46,.25f)
                    };
                    for (int i=-5;i<=5;i++)
                    {
                        float a = i*spread+variation*.1f;
                        float length = height-i*i*.95f+rng.Next(-6,6);
                        float twist = Mathf.Sin(3.4f*i+variation);
                        Blade(new(i*2,1),a+.11f*twist,i%3*3,width*(1+.19f*twist),length,
                            i%3==0 ? foliage.Lightened(.14f) : foliage.Darkened(.04f*(i+5)),yaw:.53f*a+.77f*twist);
                        if (i%2==0)
                            Blade(new(i*1.4f,2),a*1.24f+.21f,9,width*.56f,length*.54f,foliage.Lerp(flower,.15f),yaw:twist);
                    }
                    int stems = kind==Form.Yucca ? 1 : rng.Next(1,4);
                    for (int i=0;i<stems;i++)
                    {
                        float offset = i==0 ? 0 : i==1 ? 1 : -1;
                        var tip = new Vector2(offset*24+variation*7,82-19*offset*offset+rng.Next(-6,9));
                        var joint = tip*.58f+new Vector2(-offset*7,4);
                        Rod(new(offset*4,3),joint,0,5,foliage,FinishMap.Bark);
                        Rod(joint,tip,0,3,foliage,FinishMap.Bark);
                        if (kind is not (Form.SunAloe or Form.Yucca))
                            for (int s=-1;s<=1;s+=2)
                                Blade(joint,s*1.08f+.19f*variation,2,12,28,foliage);
                        if (kind==Form.Sunflower)
                        {
                            for (int j=0;j<18;j++)
                                Blade(tip,j*Mathf.Tau/18+variation,3+j%2*2,9,(i==0 ? 22 : 16)-j%2*4,
                                    j%2==0 ? flower : new("ef8a2d"),yaw:j%2==0 ? -.48f : .21f);
                            float disk = i==0 ? 17 : 13;
                            Part(tip.X,tip.Y,7,disk,disk,7,new("71321f"),map:FinishMap.Reef,shape:Crowns);
                            for (int j=0;j<17;j++)
                            {
                                var grain = Vector2.FromAngle(2.4f*j)*Mathf.Sqrt(j)*disk*.088f;
                                Part(tip.X+grain.X,tip.Y+grain.Y,10.5f-.093f*j,2,2,2,
                                    j<6 ? new("af6128") : new("eb9936"),shape:Crowns);
                            }
                        }
                        else if (kind==Form.Pitcher)
                        {
                            var bell = tip+new Vector2(9,-5);
                            Rod(tip,bell,0,3,foliage);
                            for (int s=-1;s<=1;s+=2)
                                Blade(bell,s*1.21f,3,6,11,foliage.Lightened(.18f));
                            Part(bell.X,bell.Y-9,0,16,25,15,flower,.15f,FinishMap.Spore,Crowns);
                            Part(bell.X+2,bell.Y-18,0,20,8,19,flower.Lerp(brass,.58f),.15f,FinishMap.Nacre,Crowns);
                            Part(bell.X+2,bell.Y-20,0,16,6,16,new("69234c"),.15f,FinishMap.Reef,Crowns);
                            for (int j=-1;j<=1;j++) Blade(bell+new Vector2(2,-16),3.14f+j*.44f,2,4,12,trim,true);
                        }
                        else if (kind==Form.Yucca)
                        {
                            for (int j=0;j<7;j++)
                            {
                                int s = j%2==0 ? -1 : 1;
                                var root = tip.Lerp(joint,j*.117f);
                                var bud = root+new Vector2(s*(4+j*1.38f),5);
                                Rod(root,bud,1,2,foliage);
                                Part(bud.X,bud.Y-3,2,7,12,8,flower,-s*.2f,FinishMap.Nacre,Crowns);
                                Blade(bud,2.73f*s,5,5,10,flower.Lerp(foliage,.22f));
                                Part(bud.X,bud.Y-9,2,2.8f,4,3,brass,shape:Crowns);
                            }
                        }
                        else if (kind==Form.SunAloe)
                        {
                            for (int j=0;j<8;j++)
                            {
                                float a = (j%2==0 ? 1 : -1)*(.29f+.24f*j);
                                var at = tip.Lerp(joint,j*.086f);
                                Blade(at,a,4,7,13,flower.Lerp(new("ffce55"),1-j/7f),j==0,yaw:.32f);
                                var pollen = at+new Vector2(Mathf.Sin(a),Mathf.Cos(a))*10;
                                Part(pollen.X,pollen.Y,4,3,5,3,new("ffe677"),-a,FinishMap.Nacre,Crowns);
                            }
                        }
                        else
                        {
                            for (int j=0;j<7;j++)
                            {
                                var at = tip.Lerp(joint,j*.12f);
                                float a = j==0 ? 0 : j%2==0 ? .98f : -.98f;
                                Blade(at,a,4,11,17,j<2 ? new("ffaf4f") : flower,yaw:.32f);
                                Blade(at,a*.72f,6,5,17,new("ffc04d"),yaw:-.28f);
                            }
                        }
                    }
                    break;
                case Form.SeaFan:
                    var polyp = new Color(variation<0 ? "d58196" : "e68755");
                    Stone(0,1,-2,37,19,body,map:FinishMap.Reef);
                    for (int j=-3;j<=3;j++)
                    {
                        var joint = new Vector2(j*9+rng.Next(-3,4),39-j*j*1.8f+rng.Next(-5,6));
                        var top = new Vector2(j*13+variation*7,85-4*j*j+rng.Next(-9,9));
                        Rod(new(0,0),joint,j,6,body.Lerp(polyp,.43f),FinishMap.Polyp);
                        Rod(joint,top,j,5,polyp.Darkened(.34f),FinishMap.Polyp);
                        for (int i=0;i<4;i++)
                        {
                            var root = joint.Lerp(top,.28f*i);
                            var bud = root+new Vector2((i%2==0 ? 1 : -1)*rng.Next(5,13),rng.Next(7,18));
                            Rod(root,bud,j,3,polyp,FinishMap.Polyp);
                            Part(bud.X,bud.Y,j,6,10,7,polyp.Lerp(Ice,.37f),
                                -.42f*(bud.X-root.X)/10,FinishMap.Nacre,Sponges,lit:true);
                        }
                    }
                    break;
                case Form.ShelfFungus:
                    // Overlapping shelves grow alternately out of a broken
                    // stalagmite. Underlighting picks out the edge of each cap.
                    Stone(0,19,0,64,61,body);
                    Stone(0,38,-3,44,108,body,.11f);
                    for (int j=0;j<6;j++)
                    {
                        float x = (j%2==0 ? -1 : 1)*(21-j*2)+variation*4;
                        float y = 25+j*12+rng.Next(-3,4), w = rng.Next(30,45);
                        Part(x,y,12,w*.94f,8,26,new("5edacb"),map:FinishMap.Nacre,shape:Crowns,lit:true);
                        Part(x,y+4,11,w,13,30,new("5989af"),map:FinishMap.Spore,shape:Caps);
                        if (j%2==0)
                        {
                            float offset = x*.63f;
                            Part(offset,y+2,23,w*.52f,7,14,new("8361aa"),.14f,FinishMap.Spore,Caps);
                            Part(offset,y,23,w*.49f,4,14,new("82c6f2"),.14f,FinishMap.Nacre,Crowns,lit:true);
                        }
                    }
                    break;
                case Form.LanternCaps:
                    Stone(0,16,0,48,49,body);
                    var gills = new Color("da8bfa");
                    for (int i=-2;i<=2;i++)
                    {
                        var top = new Vector2(i*17,88-i*i*10+rng.Next(-7,6));
                        var bend = new Vector2(i*6+variation*6,top.Y*.63f);
                        Rod(new(i*5,7),bend,i,7,body,FinishMap.Bark);
                        Rod(bend,top,i,5,body.Lerp(gills,.37f),FinishMap.Bark);
                        float w = i==0 ? 39 : 24;
                        Part(top.X,top.Y-3,i,w*.86f,7,w*.7f,gills,map:FinishMap.Nacre,shape:Crowns,lit:true);
                        Part(top.X,top.Y+5,i,w,24,w*.8f,new("9955c7"),.1f*i,FinishMap.Spore,Caps);
                        for (int j=-1;j<=1;j++)
                        {
                            float length = rng.Next(7,21);
                            Blade(top+new Vector2(j*6,-3),Mathf.Pi+j*.11f,4,2.6f,length,gills,true);
                            Part(top.X+j*(6-.09f*length),top.Y-3-.85f*length,4,3,5,3,
                                new("f0b8ee"),map:FinishMap.Nacre,shape:Crowns,lit:true);
                        }
                    }
                    break;
                default: throw new System.ArgumentOutOfRangeException(nameof(kind));
            }
        }
    }
}
