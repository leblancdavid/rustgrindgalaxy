using Godot;
using System;
using System.Collections.Generic;

public sealed partial class PlaceholderModels
{
    private Node3D _ridge, _overhead, _foreground, _traffic, _skyline, _orbit;
    private readonly Node3D[] _groups = new Node3D[3];
    private readonly Biome?[] _trafficZones = new Biome?[3];
    private readonly float[] _trafficTravel = new float[3];
    private readonly Dictionary<Biome,ArrayMesh[]> _wildlife = new();
    private float _lastTrafficX;

    private static Form Signature(Biome zone) => zone switch
    {
        Biome.Industrial => Form.Derrick, Biome.Station => Form.Dock,
        Biome.Jungle => Form.Palm, Biome.Hills => Form.Windmill,
        Biome.Desert => Form.Hoodoo, Biome.Mountain => Form.Fir,
        Biome.Underwater => Form.Tubes, Biome.Caves => Form.Geode,
        Biome.Ruins => Form.Obelisk, Biome.City => Form.Hotel,
        _ => throw new ArgumentOutOfRangeException(nameof(zone))
    };

    private const float FringeSpeed = 1.16f, RidgeSpeed = .79f, MiddleSpeed = .56f;
    private const float OverheadSpeed = .38f, SkylineSpeed = .22f, OrbitSpeed = .047f;

    // Space moons in their own coordinates. Reusing the mountain spacing
    // would stack several planets on top of one another at this speed.
    private void BuildOrbit(MissionRoute route)
    {
        var rng = new Random(_landscapeSeed ^ 0x19f2);
        bool ringed = rng.Next(3)!=0;
        float width = MissionRoute.Width*OrbitSpeed;
        for (float x=rng.Next(125,230);x<width*route.Segments.Count+190;x+=rng.Next(635,835))
        {
            var zone = route.Segments[Math.Min(route.Segments.Count-1,(int)(x/width))].Zone;
            var region = MissionRoute.Regions[(int)zone];
            var night = new Color(region.Sky);
            var day = new Color(region.Accent).Lerp(_wash,.19f);
            float radius = ringed ? rng.Next(65,94) : rng.Next(42,69);
            float? tilt = ringed ? rng.NextSingle()*.98f-.49f : null;
            Planet(_orbit,new(x,rng.Next(75,132),0),radius,day,night,_lighting.SunDirection,
                tilt,night.Lerp(day,.81f),_landscapeSeed);
            ringed = !ringed;
        }
    }

    private void Freighter(Vector3 center,Color hull,Color paint,Biome zone)
    {
        var ship = new Scenery(finish:FinishMap.Panel);
        var lamps = new Scenery();
        var dark = hull.Darkened(.42f);
        var trim = hull.Lerp(Ice,.28f);
        int dir = Mathf.Sin(center.X) < 0 ? -1 : 1;
        float scale = .79f+.16f*Mathf.Sin(center.X*.23f);
        var pivot = center-MissionView3D.RideBasis.Z*56;
        Vector3 P(float x,float y,float z=0) => pivot+new Vector3(dir*x,y,z)*scale;
        void Bar(float x,float y,float z,float w,float h,float d,Color color,float tilt=0) =>
            ship.Part(P(x,y,z),new Vector3(w,h,d)*scale,color,dir*tilt);
        Bar(0,0,0,215,26,38,hull);
        Bar(11,13,0,151,14,30,trim,.06f);
        Bar(95,-5,0,31,14,33,paint,.22f);
        Bar(52,22,0,37,25,25,dark);
        Bar(58,33,0,48,11,30,hull);
        Bar(37,42,0,2,15,3,trim);
        lamps.Lamp(P(37,50),2,2,new("ff893e"));
        for (int j=0;j<6;j++) lamps.Lamp(P(46+j*6,33,16),3,2,new("bdeaff"));
        for (int j=-2;j<=2;j++)
        {
            int x = j*35;
            Bar(x,1,19,31,16,5,dark);
            Bar(x,6,22,28,3,3,trim);
            lamps.Lamp(P(x-7,1,23),9,1.8f,paint);
            if (zone==Biome.Industrial)
            {
                Bar(x,-18,0,31,25,26,j%2==0 ? paint : hull);
                for (int n=-1;n<=1;n++) Bar(x+n*8,-19,14,2,18,3,dark,.24f);
                Bar(x,-28,14,29,3,3,trim);
            }
            else
            {
                Bar(x,-14,0,28,14,25,trim);
                Bar(x,-17,12,23,5,2,dark);
                lamps.Lamp(P(x,-17,14),18,2,Ice);
                Bar(x,-22,0,14,4,16,hull);
            }
        }
        for (int j=-1;j<=1;j++)
        {
            Bar(-98,j*12,3,37,10,34,hull);
            Bar(-108,j*12,3,6,11,36,trim);
            lamps.Lamp(P(-119,j*12),9,6,new("74d4ff"));
            lamps.Lamp(P(-132,j*12),26-10*Mathf.Abs(j),2,new("559bfa"));
        }
        ship.Attach(_skyline,_armor,"Freighter");
        AttachLights(lamps,_skyline);
    }

    private void BuildDepthLayers(Node3D view, MissionRoute route)
    {
        view.AddChild(_ridge = new Node3D { Name = "NearRidge" });
        view.AddChild(_overhead = new Node3D { Name = "HighCrossings" });
        view.AddChild(_skyline = new Node3D { Name = "FarSkyline" });
        view.AddChild(_orbit = new Node3D { Name = "Orbit" });
        view.AddChild(_foreground = new Node3D { Name = "ForegroundFringe" });
        view.AddChild(_traffic = new Node3D { Name = "LocalTraffic" });
        for (int i=0;i<_groups.Length;i++)
        {
            _groups[i] = new Node3D();
            _traffic.AddChild(_groups[i]);
        }

        var terraces = new SceneryRow();
        var fringe = new SceneryRow();
        var plants = new List<(Form Kind,Vector3 Foot,float Size,Color Body,Color Accent)>();
        for (int index=-1; index<=route.Segments.Count; index++)
        {
            var zone = route.Segments[Math.Clamp(index,0,route.Segments.Count-1)].Zone;
            var pack = Packs[zone];
            var region = MissionRoute.Regions[(int)zone];
            var sky = new Color(region.Sky);
            var stone = new Color(region.Ground).Lerp(_wash,.13f);
            var baseColor = sky.Lerp(stone,.46f).Darkened(.27f);
            var accent = baseColor.Lerp(new Color(region.Accent),.36f);
            var rng = new Random(unchecked(_landscapeSeed ^ index*104729));
            float start = index*MissionRoute.Width;
            var ridge = new Scenery(_foliage,LandscapeFinish(zone));
            terraces.Advance(start*RidgeSpeed);
            plants.Clear();
            // Keep the bases of the groves behind a continuous ridge during jumps.
            const float width = MissionRoute.Width*RidgeSpeed/9;
            for (int i=0;i<9;i++)
            {
                float x = start*RidgeSpeed + (i+.5f)*width;
                float y = -145 + rng.Next(-25,32);
                var p = new Vector3(x,y,-112);
                bool outcrop = GroundFinish(zone)!=FinishMap.Panel && zone!=Biome.Ruins;
                var scatter = SiteRandom(p,(int)zone);
                if (GroundFinish(zone)==FinishMap.Panel)
                {
                    var steel = stone.Darkened(.45f);
                    ridge.Part(p+Vector3.Down*159,new(width-3,318,21),baseColor);
                    ridge.Part(p+Vector3.Down*4,new(width-1,9,34),steel,finish:FinishMap.Grate);
                    ridge.Part(p+new Vector3(0,-9,14),new(width-7,3,4),accent);
                    // Braces and inspection doors occupy the recessed face of
                    // the terrace. Keep the deck clear for the working hoist.
                    for (int side=-1;side<=1;side+=2)
                    {
                        ridge.Part(p+new Vector3(side*38,-27,11),new(7,54,9),steel,-side*.52f);
                        ridge.Part(p+new Vector3(side*24,-66,11),new(8,64,9),steel);
                        ridge.Part(p+new Vector3(side*24,-43,16),new(12,7,3),accent);
                    }
                    ridge.Part(p+new Vector3(0,-27,11),new(36,30,6),steel);
                    int slats = scatter.Next(2,5);
                    for (int j=0;j<slats;j++)
                        ridge.Part(p+new Vector3(0,-19-j*5,15),new(28,3,3),baseColor);
                }
                else
                {
                    var map = GroundFinish(zone);
                    // A deep, freely rotating backing rock can pass behind
                    // faster or slower layers, exposing an isolated face of
                    // a distant spire through the middle of this ridge.
                    ridge.Rocks.Part(p+new Vector3(0,-137,-23),new(width*2.1f,343,62),
                        baseColor,Mathf.Sin(x)*.23f,finish:map,yaw:.14f*Mathf.Cos(x));
                    if (zone==Biome.Ruins)
                    {
                        // The standing stones still sit on dressed plinths. The
                        // rest of each terrace has weathered back into scree.
                        ridge.Part(p+Vector3.Down*20,new(width+4,43,42),baseColor);
                        ridge.Part(p+Vector3.Down*4,new(width+7,9,49),stone.Darkened(.34f));
                    }
                    for (int k=-1;k<=1;k++)
                    {
                        float phase = x*.061f+k*3;
                        // Carry the exposed shelves down into the ridge. The
                        // front rim overlaps the roots even on a steep descent.
                        var ledge = p+new Vector3(k*39+scatter.Next(-6,7),-15+scatter.Next(-8,9),9);
                        if (zone==Biome.Ruins) ledge.Y -= 27;
                        ridge.Rocks.Part(ledge+new Vector3(-5*k,-67,-4),new(92,160,69),baseColor,
                            k*.1f,finish:map,yaw:-phase);
                        ridge.Rocks.Part(ledge,new(scatter.Next(72,96),scatter.Next(42,78),58),stone.Darkened(.29f),
                            k*.21f,finish:map,yaw:phase);
                        if (map==FinishMap.Moss && scatter.Next(3)!=0)
                            ridge.Rocks.Part(ledge+new Vector3(scatter.Next(-13,13),11,13),
                                new(scatter.Next(32,61),18,39),stone.Lerp(new Color("859747"),.24f).Darkened(.14f),
                                k*.17f,finish:FinishMap.Lichen,yaw:phase);
                    }
                }
                int count = rng.Next(1,4);
                // Keep the continuous backing. Allow the visible plants to
                // bunch at either shoulder and leave a patch of bare stone.
                float drift = outcrop ? scatter.Next(-19,20) : 0;
                float spacing = outcrop ? scatter.Next(19,46) : 38;
                for (int j=0;j<count;j++)
                {
                    bool feature = j == 0 && (i%3 == 1 || rng.Next(5) == 0);
                    var form = feature ? Signature(zone) : rng.Next(3) switch
                    {
                        0 => pack.Near, 1 => pack.Scatter, _ => pack.Edge
                    };
                    float height = feature ? rng.Next(88,159) : rng.Next(36,95);
                    var origin = p+new Vector3(drift+(j-(count-1)*.5f)*spacing+rng.Next(-8,9),-3,-j*11);
                    if (!outcrop && feature) origin.X = p.X+(origin.X-p.X)*.26f;
                    Color paint = baseColor.Lerp(sky,.14f*j), trim = accent.Lerp(sky,.33f);
                    // Tall ribbons break up the tube colonies. The smaller
                    // shoots still share the shelf with low coral and scree.
                    if (form==Form.Kelp) height *= 1.54f;
                    if (form==Form.Tubes && scatter.Next(4)==0) form = Form.Coral;
                    if (zone is Biome.Jungle or Biome.Hills && form is Form.Broadleaf or Form.Palm)
                    {
                        float growth = Mathf.Sin(x*.21f+j*4);
                        height *= 1.26f+.19f*growth;
                        var leaf = stone.Lerp(new Color(zone==Biome.Jungle ? "267542" : "709944"),.48f);
                        paint = leaf.Darkened(.17f);
                        trim = leaf.Lerp(new Color("b1c65e"),.32f+.15f*growth);
                    }
                    // Reserve the big silhouettes before filling gaps. Always
                    // consume the same scatter rolls, even if a site is full.
                    if (!feature) plants.Add((form,origin,height*.01f,paint,trim));
                    else if (terraces.Place(form,origin.X,height*.01f))
                        Landmark(_ridge,ridge,form,origin,height*.01f,paint,trim);
                }
                if (!outcrop) plants.Add((pack.Edge,p+new Vector3(28,-6,10),.35f,baseColor,stone));
                else if (scatter.Next(4)!=0)
                    plants.Add((pack.Edge,p+new Vector3(scatter.Next(-43,44),-6,10),scatter.Next(21,49)*.01f,baseColor,stone));
            }
            foreach (var (kind,foot,size,paint,trim) in plants)
                if (terraces.Place(kind,foot.X,size))
                    ridge.Draw(kind,foot,size,paint,trim);
            ridge.Attach(_ridge,_armor ??= ArmorMesh(),"Grove");

            var high = new Scenery(finish:LandscapeFinish(zone));
            if (rng.Next(5) != 0)
                HighSpan(high,zone,new(start*OverheadSpeed+rng.Next(33,77),rng.Next(69,119),-198),
                    rng,sky.Lerp(stone,.41f),sky.Lerp(accent,.65f));
            high.Attach(_overhead,_armor,"Span");

            // The nearest silhouettes skim the lower screen edge, below the playable lane.
            var front = new Scenery(_foliage,LandscapeFinish(zone));
            var dark = sky.Darkened(.62f);
            fringe.Advance(start*FringeSpeed);
            for (float x=86;x<MissionRoute.Width*FringeSpeed-86;x+=rng.Next(168,367))
            {
                var p = new Vector3(start*FringeSpeed+x,-191,119);
                ForegroundBase(front,p,zone,dark,baseColor);
                // The highest coral forks reach past the nominal 100 px plant height.
                float height = rng.Next(72,pack.Edge==Form.Coral ? 100 : 128)*.01f;
                var landmark = Signature(zone);
                if (rng.Next(3)==0 && fringe.Place(landmark,p.X,.95f))
                    Landmark(_foreground,front,landmark,p,.95f,dark,baseColor);
                if (!Footprint(pack.Edge).Wild) height = Mathf.Min(height,.52f);
                if (fringe.Place(pack.Edge,p.X+37,height))
                    front.Draw(pack.Edge,p+Vector3.Right*37,height,dark,baseColor);
                float size = Footprint(pack.Scatter).Wild ? .81f : .45f;
                if (fringe.Place(pack.Scatter,p.X-43,size))
                    front.Draw(pack.Scatter,p+Vector3.Left*43,size,dark,baseColor);
            }
            front.Attach(_foreground,_armor,"Fringe");
        }
    }

    private static void ForegroundBase(Scenery batch,Vector3 p,Biome zone,Color dark,Color trim)
    {
        if (zone is Biome.Industrial or Biome.Station or Biome.City)
        {
            batch.Part(p+Vector3.Down*8,new(154,18,32),dark);
            batch.Part(p+new Vector3(0,-4,17),new(156,3,4),trim);
            batch.Part(p+Vector3.Down*73,new(36,121,25),dark);
            for (int s=-1;s<=1;s+=2)
            {
                batch.Part(p+new Vector3(s*40,-38,0),new(10,68,18),dark,s*-.7f);
                batch.Part(p+new Vector3(s*65,-12,17),new(8,9,5),trim,.78f);
                batch.Part(p+new Vector3(s*13,-73,13),new(3,115,3),trim.Darkened(.4f));
            }
            return;
        }
        var rim = dark.Lerp(trim,.46f);
        for (int j=-2;j<=2;j++)
        {
            float top = j==0 ? 2 : -Mathf.Abs(j)*4;
            var map = GroundFinish(zone);
            float twist = p.X*.27f+j*2;
            batch.Rocks.Part(p+new Vector3(j*31,top-62,j*4),new(78,150,61),dark,j*.13f,finish:map,yaw:twist);
            batch.Rocks.Part(p+new Vector3(j*31,top-7,j*4+2),new(62,24,54),rim,j*-.13f,finish:map,yaw:-twist);
        }
    }

    // Keep each end of a hanging vine fixed to a fork. Vary the trunk below
    // it in the span's local coordinates so the two move together in parallax.
    private static void CanopyAnchor(Scenery batch,Biome zone,Vector3 end,Color body,Color light)
    {
        var growth = SiteRandom(end,(int)zone);
        float lean = growth.NextSingle()*2-1;
        if (zone==Biome.Caves)
        {
            var foot = end+new Vector3(lean*53,-420,0);
            var axis = end+Vector3.Up*37-foot;
            batch.Shards.Part(foot+axis*.5f,new(52,axis.Length(),41),body,
                -Mathf.Atan2(axis.X,axis.Y),finish:FinishMap.Basalt,yaw:lean);
            int spikes = growth.Next(4,9);
            for (int j=0;j<spikes;j++)
            {
                float s = j%2==0 ? 1 : -1;
                var joint = end.Lerp(foot,.41f*(j+growth.NextSingle())/spikes);
                float a = s*(.2f+growth.NextSingle()*.54f);
                float h = growth.Next(35,81);
                var tip = joint+new Vector3(Mathf.Sin(a),Mathf.Cos(a),.14f)*h;
                batch.Shards.Part(joint.Lerp(tip,.46f),new(growth.Next(11,26),h,17),
                    j%3==0 ? light : body,-a,yaw:j);
            }
            return;
        }

        bool reef = zone==Biome.Underwater;
        var wood = reef ? body : body.Lerp(new Color("6b4937"),.47f);
        var map = reef ? FinishMap.Reef : FinishMap.Bark;
        var top = end;
        int joints = growth.Next(5,8);
        for (int j=0;j<joints;j++)
        {
            float sway = 2*growth.NextSingle()-1;
            float drop = j==joints-1 ? 420 : (j+1)*230f/joints+growth.Next(-11,12);
            var foot = end+new Vector3((j+1)*lean*8+12*sway,-drop,0);
            batch.Branch(top,foot,8+j*3,wood,map);
            for (int s=-1;s<=1;s+=2)
            {
                if (j>0 && sway*s<-.16f) continue;
                var basePoint = top.Lerp(foot,j==0 ? .16f : .44f+.25f*sway);
                var tip = basePoint+new Vector3(s*growth.Next(14,32),growth.Next(9,28)+7*s*lean,5);
                batch.Branch(basePoint,tip,5,wood,map);
                int sprays = growth.Next(2,5);
                for (int k=0;k<sprays;k++)
                {
                    float a = s*(.17f+1.48f*k/(sprays-1)+.33f*sway+growth.NextSingle()*.27f);
                    float length = (reef ? 47 : 35)+growth.Next(-13,11);
                    var mid = tip+new Vector3(Mathf.Sin(a),Mathf.Cos(a),.05f*(k-1))*(length*.36f);
                    batch.Leaves.Part(mid,new(13+4*sway,length,10),k==1 ? light : body,-a,yaw:lean+k*.79f);
                }
            }
            top = foot;
        }
    }

    private static void HighSpan(Scenery batch, Biome zone, Vector3 p, Random rng, Color body, Color light)
    {
        // A cable, vine or chain. Draw each link between consecutive points on the sag curve.
        bool natural = zone is Biome.Jungle or Biome.Underwater or Biome.Caves;
        int sag = rng.Next(18,48);
        int span = rng.Next(226,371);
        float rise = natural ? 22*Mathf.Sin(p.X*.049f) : 0;
        Vector3 At(float t) => p + new Vector3(t*span,t*rise-4*sag*t*(1-t),0);
        foreach (int side in new[]{0,1})
        {
            var end = At(side);
            if (natural)
            {
                CanopyAnchor(batch,zone,end,body,light);
                continue;
            }
            batch.Part(end+Vector3.Down*210,new(7,440,12),body);
            batch.Part(end,new(32,7,16),body);
            batch.Part(end+Vector3.Up*9,new(5,6,5),light);
            for (int s=-1;s<=1;s+=2)
            {
                batch.Part(end+new Vector3(s*7,-12,2),new(3,25,5),body,-s*.58f);
                batch.Part(end+new Vector3(s*10,5,0),new(4,8,4),body);
            }
            batch.Part(end+new Vector3(0,-93,7),new(2,182,3),light,finish:FinishMap.Copper);
            for (int j=0;j<4;j++)
            {
                var band = end+Vector3.Down*(28+38*j);
                batch.Part(band,new(13,7,16),body.Darkened(.26f),finish:FinishMap.Panel);
                batch.Part(band+Vector3.Back*8,new(11,3,3),light,finish:FinishMap.Alloy);
                batch.Part(band+Vector3.Back*10,new(4,4,2),body,.785f);
            }
        }
        var growth = SiteRandom(p,(int)zone);
        for (int i=0;i<14;i++)
        {
            var a = At(i/14f);
            var b = At((i+1)/14f);
            var mid = (a+b)/2;
            batch.Part(mid,new(a.DistanceTo(b)+1,natural ? 3+growth.NextSingle()*2 : 1.6f,3),body,Mathf.Atan2(b.Y-a.Y,b.X-a.X));
            if (natural)
            {
                float h = rng.Next(8,45);
                if (growth.Next(5)==0) continue;
                var root = a.Lerp(b,.08f+.84f*growth.NextSingle());
                float curl = growth.NextSingle()*2-1;
                if (zone==Biome.Caves)
                {
                    float tilt = curl*.37f;
                    var tip = root+new Vector3(Mathf.Sin(tilt),-Mathf.Cos(tilt),0)*h;
                    batch.Shards.Part(root.Lerp(tip,.47f),new(growth.Next(8,17),h,14),light,Mathf.Pi+tilt,yaw:curl);
                    if (growth.Next(3)!=0)
                        batch.Shards.Part(root.Lerp(tip,.3f)+new Vector3(5*curl,0,4),
                            new(7,h*.67f,7),body,Mathf.Pi+tilt*2);
                    continue;
                }
                var tail = root+new Vector3(curl*h*.35f,-h,2);
                var knee = root.Lerp(tail,.52f)+Vector3.Right*(growth.NextSingle()-.5f)*h*.29f;
                batch.Branch(root,knee,2.6f,body,LandscapeFinish(zone));
                batch.Branch(knee,tail,1.8f,body,LandscapeFinish(zone));
                int leaves = Mathf.CeilToInt(h/11);
                for (int j=0;j<leaves;j++)
                {
                    float s = (i+j)%2==0 ? 1 : -1;
                    float tilt = s*(.47f+growth.NextSingle()*.71f)+.3f*curl, length = growth.Next(12,24);
                    float t = (j+1f)/leaves;
                    var joint = t<.5f ? root.Lerp(knee,t*2) : knee.Lerp(tail,t*2-1);
                    var bud = joint+new Vector3(Mathf.Sin(tilt),-Mathf.Cos(tilt),0)*(.32f*length);
                    batch.Leaves.Part(bud,new(9,length,7),j==1 ? light : body,Mathf.Pi+tilt,yaw:curl);
                }
                if (zone==Biome.Jungle && curl>-.48f)
                {
                    float tilt = 1.13f-.63f*curl, length = 31+12*curl;
                    var shoot = root+new Vector3(Mathf.Sin(tilt),Mathf.Cos(tilt),0)*(.31f*length);
                    batch.Leaves.Part(shoot,new(16,length,14),i%3==0 ? light : body,-tilt,yaw:curl);
                }
            }
            else if (i%3 == 1)
            {
                batch.Part(mid+Vector3.Down*6,new(2,12,3),body);
                if (zone is Biome.Mountain or Biome.Industrial or Biome.City)
                {
                    batch.Part(mid+Vector3.Down*16,new(24,13,11),body);
                    batch.Part(mid+Vector3.Down*10,new(27,3,13),light);
                    batch.Part(mid+Vector3.Down*23,new(22,3,10),body);
                    for (int j=-1;j<=1;j++)
                        batch.Part(mid+new Vector3(j*7,-15,6),new(5,5,2),light);
                    batch.Part(mid,new(9,4,5),body);
                    batch.Part(mid+Vector3.Back*3,new(4,4,2),light,.785f);
                    for (int s=-1;s<=1;s+=2)
                        batch.Part(mid+new Vector3(s*8,-21,6),new(4,1.5f,2),light);
                }
                else batch.Part(mid+Vector3.Down*13,new(7,10,5),light,.18f);
            }
        }
    }

    // The mountain descent alone can lose 1,220 px. Follow the broad grade
    // while retaining parallax over the rollers, jumps, rails and drops.
    // A cubic with shared tangents keeps the result continuous in either
    // direction. Level decks stay level right up to the next connector.
    private float CameraElevation(Vector3 focus)
    {
        int i = Math.Clamp(Mathf.FloorToInt(focus.X/MissionRoute.Width),0,_land.Count-1);
        var tile = _land[i];
        float t = Mathf.Clamp((focus.X-tile.Position.X)/tile.TileWidth,0,1);
        float Drop(int index) => index<0 || index>=_land.Count ? 0 :
            _land[index].RightGroundY-_land[index].LeftGroundY;
        static float Slope(float a,float b) => a*b>0 ? 2*a*b/(a+b) : 0;
        float d = Drop(i);
        float grade = tile.Position.Y + tile.LeftGroundY + d*t*t*(3-2*t)
            + t*(1-t)*((1-t)*Slope(Drop(i-1),d)-t*Slope(d,Drop(i+1)));
        // The riding camera sits about 32 px above a flat deck. Limit the
        // reveal smoothly, including at a missed jump or a phase gate.
        float height = focus.Y+grade-32;
        return 104*Mathf.Tanh(height/104)*(_weather.ReducedMotion ? .34f : 1);
    }

    private void MoveDepthLayers(Vector3 focus,float elevation,float riderY,float dt,Biome zone)
    {
        _ridge.Position = MissionView3D.BackgroundPosition(focus,elevation,RidgeSpeed,180);
        _middle.Position = MissionView3D.BackgroundPosition(focus,elevation,MiddleSpeed,425);
        _overhead.Position = MissionView3D.BackgroundPosition(focus,elevation,OverheadSpeed,785);
        _skyline.Position = MissionView3D.BackgroundPosition(focus,elevation,SkylineSpeed,1090);
        _orbit.Position = MissionView3D.BackgroundPosition(focus,elevation,OrbitSpeed,1900);
        _foreground.Visible = !_weather.ReducedMotion;
        // A passing ledge can leave the frame on a jump, but must never
        // rise into the board during a fast fall.
        var fringe = MissionView3D.BackgroundPosition(focus,elevation,FringeSpeed,0);
        fringe.Y = Mathf.Min(fringe.Y,Mathf.Min(focus.Y+12,riderY+20));
        // The moving boulders reach back to Z 60 and the fixed ledges reach
        // forward to Z 109. Separate them without shifting the projected edge.
        _foreground.Position = fringe + MissionView3D.RideBasis.Z*104;

        // The flocks fly between the trees and the landmarks. Integrate
        // their own travel and change vehicles out of view at a biome seam.
        const float travel = .67f;
        _traffic.Position = focus-Vector3.Up*(elevation*travel)-MissionView3D.RideBasis.Z*318;
        bool cut = Mathf.Abs(focus.X-_lastTrafficX)>320;
        _lastTrafficX = focus.X;
        for (int i=0;i<_groups.Length;i++)
        {
            int dir = i == 1 ? -1 : 1;
            var kind = _trafficZones[i] ?? zone;
            float speed = kind == Biome.Underwater ? 14 : kind == Biome.City ? 64 : 31;
            _trafficTravel[i] += dt*dir*speed*(.84f+i*.16f);
            float x = Mathf.PosMod(451*i+_trafficTravel[i]-focus.X*travel,1370)-685;
            if (_trafficZones[i] != zone && (!_trafficZones[i].HasValue || cut || Mathf.Abs(x)>545))
            {
                PopulateTraffic(i,zone);
                kind = zone;
            }
            // Two passing tugs can be just 15 px apart at the extremes of
            // their bob. Give each lane its own depth without moving it on screen.
            var lane = new Vector3(x,38+31*i+8*Mathf.Sin(_motionTime*.94f+3*i),-94);
            _groups[i].Position = lane + MissionView3D.RideBasis.Z*((1-i)*23);
            if (kind != Biome.Underwater && !IsFlock(kind)) continue;
            for (int j=0;j<_groups[i].GetChildCount();j++)
            {
                var actor = _groups[i].GetChild<Node3D>(j);
                float phase = _motionTime*(4.7f+.17f*((i+3*j)%5))+j*2.31f+i*1.7f;
                float shift = Mathf.Sin(phase*.37f);
                float size = .77f+.045f*((3*i+7*j)%6);
                actor.Position = new(-dir*j*(kind==Biome.Underwater ? 15 : 21)+.68f*shift,
                    Mathf.Sin(8*j+i)*8+Mathf.Sin(phase*.26f)*2.7f,j*.5f);
                if (kind == Biome.Underwater)
                {
                    actor.Basis = new Basis(Vector3.Back,.12f*shift)*new Basis(Vector3.Up,.34f*Mathf.Sin(phase))
                        *Basis.FromScale(new Vector3(dir,1,1)*size);
                    var tail = actor.GetChild<Node3D>(0);
                    tail.Position = new(-4,0,0);
                    tail.Rotation = new(0,.83f*Mathf.Sin(phase*1.6f),.13f*Mathf.Cos(phase));
                }
                else
                {
                    bool bat = kind is Biome.Caves or Biome.Ruins;
                    actor.Basis = new Basis(Vector3.Back,.16f*shift)*Basis.FromScale(Vector3.One*size);
                    // A flap travels down the flock; bats keep beating between glides.
                    float glide = Mathf.SmoothStep(-.62f,.72f,Mathf.Sin(_motionTime*1.6f+i-.41f*j));
                    float flap = bat ? .07f+.61f*Mathf.Sin(phase*1.67f) : .16f+.72f*Mathf.Sin(phase)*glide;
                    for (int side=-1;side<=1;side+=2)
                    {
                        var wing = actor.GetChild<Node3D>(side<0 ? 0 : 1);
                        wing.Rotation = new(0,0,side*flap);
                    }
                }
            }
        }
    }

    private static bool IsFlock(Biome zone) => zone is Biome.Jungle or Biome.Hills or Biome.Mountain
        or Biome.Desert or Biome.Caves or Biome.Ruins;

    // Bake once per biome. The first meshes pivot at the wing roots or tail joint.
    private static ArrayMesh[] Wildlife(Biome zone,Color body,Color edge)
    {
        using var frame = new ArmorDetails();
        var pale = edge.Lerp(Ice,.46f);
        var shade = body.Darkened(.37f);
        if (zone==Biome.Underwater)
        {
            using var tail = new ArmorDetails();
            for (int s=-1;s<=1;s+=2)
            {
                Vector2[] fin = [new(.65f,0),new(-4,s*3.4f),new(-3,s*.61f),new(-1.15f,0)];
                if (s>0) Array.Reverse(fin);
                tail.Plate(edge,.48f,.9f,fin);
                tail.Bar(pale,.59f,new(-1,s*.64f),new(-3.76f,s*3.17f),.48f);
                frame.Bar(shade,.1f,new(-1,s*1),new(-3.5f,s*3.4f),1.6f);
            }
            frame.Plate(edge,0,1,new(-3.8f,3.6f),new(.46f,3.1f),new(2,1),new(-2,1));
            frame.Plate(body,1,2,new(-5,0),new(-1.6f,2.6f),new(2,2.4f),new(5.2f,.1f),new(2,-2),new(-1,-2));
            frame.Plate(edge,1.18f,.6f,new(-4,-.1f),new(4.75f,-.1f),new(2,-1.92f),new(-1,-1.96f));
            frame.Bar(pale,1.39f,new(-3.8f,.34f),new(3.1f,-.21f),.61f);
            for (int i=-1;i<=1;i++) frame.Bar(edge,1.24f,new(i*1.65f,.7f),new(i*1.8f+.4f,2.2f),.75f);
            frame.Plate(shade,1.55f,.7f,new(-.4f,.1f),new(.8f,-.32f),new(-2,-2.55f));
            frame.Disc(shade,1.48f,new(3,.61f),.9f);
            frame.Disc(pale,1.65f,new(3.16f,.76f),.46f);
            return [tail.Bake(),frame.Bake()];
        }
        bool bat = zone==Biome.Caves || zone==Biome.Ruins;
        bool swift = zone==Biome.Jungle || zone==Biome.Hills;
        var wings = new ArrayMesh[3];
        for (int s=-1;s<=1;s+=2)
        {
            using var wing = new ArmorDetails();
            Vector2 P(float x,float y) => new(s*x,y);
            void Panel(Color color,float z,params Vector2[] corners)
            {
                if (s<0) Array.Reverse(corners);
                wing.Plate(color,z,.83f,corners);
            }
            if (bat)
            {
                Panel(body,.3f,P(.3f,.16f),P(4.4f,3.2f),P(6,2.55f),P(4,.05f),P(1,-1.3f));
                for (int j=0;j<3;j++)
                {
                    var knuckle = P(4.3f+j*.64f,2.9f-j*.2f);
                    var point = P(j*3.1f+3.8f,-3.1f+j*.77f);
                    Panel(body,.16f,knuckle,point,P(j*2.9f+1,-.5f));
                    wing.Bar(shade,.47f,knuckle,point,.51f);
                }
                wing.Bar(edge,.61f,P(.5f,0),P(4.4f,3.08f),.45f);
                wing.Bar(edge,.61f,P(4.4f,3.08f),P(10,-1.6f),.47f);
                frame.Bar(body,.8f,P(.64f,.1f),P(1.53f,2.5f),1);
            }
            else
            {
                Panel(body,.3f,P(.1f,0),P(3.1f,2.1f),P(5.6f,2.41f),P(10,swift ? 1.5f : .53f),
                    P(4,-.83f),P(.1f,-.91f));
                for (int k=0;k<4;k++)
                {
                    float x = 2.1f+k*1.43f;
                    var tip = P(x+3.47f,-1.74f+k*.74f+(swift ? .08f*k : -.62f));
                    Panel(k%2==0 ? body : shade,.37f+.017f*k,P(x,1.3f),P(x+2,1.21f),tip,P(x+.71f,-.48f));
                }
                wing.Bar(pale,.61f,P(2.1f,1.1f),P(5.4f,2.14f),.65f);
                wing.Bar(edge,.61f,P(5.4f,2.14f),P(9.9f,swift ? 1.45f : .6f),.51f);
                frame.Bar(body,.23f,P(.26f,-.53f),P(swift ? 1.75f : 1,swift ? -3.56f : -2.86f),1.11f);
            }
            wings[s<0 ? 0 : 1] = wing.Bake();
        }
        frame.Plate(body,1,2,new(-1.6f,0),new(-.7f,1.65f),new(.7f,1.65f),new(1.6f,0),new(0,-2.27f));
        frame.Plate(bat ? edge : pale,1.24f,.72f,new(-1,-.4f),new(1,-.4f),new(0,-1.92f));
        frame.Bar(bat ? shade : ArmorDetails.Brass,1.41f,new(-.58f,.21f),new(.58f,.21f),.53f);
        wings[2] = frame.Bake();
        return wings;
    }

    private void PopulateTraffic(int i,Biome zone)
    {
        _trafficZones[i] = zone;
        var region = MissionRoute.Regions[(int)zone];
        var hull = new Color(region.Sky).Darkened(.39f);
        var light = hull.Lerp(new Color(region.Accent),.61f);
        bool school = zone==Biome.Underwater;
        if ((school || IsFlock(zone)) && !_wildlife.ContainsKey(zone)) _wildlife[zone] = Wildlife(zone,hull,light);
        var group = _groups[i];
        foreach (var old in group.GetChildren())
        {
            group.RemoveChild(old);
            old.QueueFree();
        }
        int dir = i == 1 ? -1 : 1;
        int count = school ? 9 : IsFlock(zone) ? 5 : 1;
        for (int j=0;j<count;j++)
        {
            var actor = new Node3D();
            group.AddChild(actor);
            if (_wildlife.TryGetValue(zone,out var wildlife))
            {
                actor.Name = school ? $"Fish{j}" : $"Flier{j}";
                foreach (var mesh in wildlife) Fit(actor,mesh,castShadow:false);
            }
            else BuildShuttle(actor,zone,dir,hull,light);
        }
    }

    private void BuildShuttle(Node3D actor,Biome zone,int dir,Color hull,Color trim)
    {
        var body = new Scenery();
        var lamps = new Scenery();
        var steel = hull.Lightened(.26f);
        var edge = trim.Lerp(Ice,.38f);
        var seal = hull.Darkened(.56f);
        var glass = new Color("a9dcff");
        Vector3 P(float x,float y,float z=0) => new(x*dir,y,z);
        if (zone == Biome.Industrial)
        {
            actor.Name = "CargoTug";
            body.Part(P(0,0),new(54,6,12),hull);
            body.Part(P(18,5),new(15,9,10),steel);
            body.Part(P(25,3),new(5,9,8),hull,-dir*.4f);
            body.Part(P(19,9),new(18,2,12),trim);
            body.Part(P(19,6,5),new(15,4,2),seal);
            lamps.Lamp(P(21.8f,6,6.5f),7,2.1f,new("ffc286"));
            lamps.Lamp(P(14.8f,6,6.5f),3,2.1f,new("ffb067"));
            // A lifting yoke and three separate sling loads.
            body.Part(P(-1,1,6),new(21,1,1),edge);
            for (int k=-1;k<=1;k++)
            {
                float x = k*14;
                var enamel = k==0 ? trim.Lerp(new Color("df7833"),.67f) : steel;
                body.Part(P(x,-7),new(13,11,11),enamel,finish:FinishMap.Panel);
                for (int s=-1;s<=1;s+=2)
                {
                    body.Part(P(x+s*4,-6,6),new(2,12,1),seal);
                    body.Part(P(x+s*4,-2,6.7f),new(3,2,1),edge);
                    body.Part(P(x+s*4,-10,6.7f),new(2.5f,1.5f,1),trim);
                }
                body.Part(P(x,-6,6),new(4,4,1),hull,.785f);
                body.Part(P(x,-6,7),new(2,2,1),edge,.785f);
                body.Part(P(x,-12,5.5f),new(11,2,2),hull);
            }
            body.Part(P(-20,6),new(5,10,5),steel,.42f*dir);
            body.Part(P(-21,9),new(6,2,6),trim,.42f*dir);
            body.Part(P(-4,4),new(22,3,8),steel);
            body.Part(P(3,7),new(7,4,6),hull);
            body.Part(P(6,9),new(1.4f,6,2),steel);
            for (int j=0;j<4;j++) body.Part(P(-11+j*4,4,5),new(2,4,2),hull,-.32f*dir);
            body.Part(P(17,1,6),new(14,2,2),trim);
            lamps.Lamp(P(-13,0,7),5,1,new("ffd098"));
            lamps.Lamp(P(-22,11,3),2,2,new("ff965b"));
        }
        else if (zone == Biome.Station)
        {
            actor.Name = "StationFerry";
            body.Part(default,new(50,12,12),hull);
            body.Part(P(0,6),new(37,3,10),steel);
            body.Part(P(24,0),new(8,11,9),steel,.42f*dir);
            body.Part(P(22,5),new(9,3,11),edge,-.22f*dir);
            body.Part(P(0,-2,6),new(43,1.5f,2),trim);
            body.Part(P(-1,2,6),new(40,5.4f,1),seal);
            // Raised observation deck and a recessed boarding hatch.
            body.Part(P(-7,8),new(17,6,9),hull);
            body.Part(P(-7,11),new(18,2,10),edge);
            for (int j=-1;j<=1;j++) lamps.Lamp(P(-7+j*4.6f,8.4f,5.4f),3,1.5f,trim.Lerp(glass,.5f));
            for (int i=-3;i<=3;i++)
                if (i!=0) lamps.Lamp(P(-1+i*5.4f,2,7),3,2,glass);
            body.Part(P(-1,0,7),new(5,10,2),steel);
            body.Part(P(-1,0,8),new(3.3f,8,1),seal);
            body.Part(P(-1,0,8.5f),new(2,7,1),trim);
            lamps.Lamp(P(-1,2,9.3f),1.6f,1.6f,new("ffc775"));
            for (int s=-1;s<=1;s+=2)
            {
                body.Part(P(s*13,-7),new(14,5,10),steel);
                body.Part(P(s*13,-9.3f),new(10,1,8),trim);
                for (int j=-1;j<=1;j++) body.Part(P(s*13+j*2.9f,-7,5.3f),new(1.5f,3,1),seal,-.35f*dir);
            }
            lamps.Lamp(P(24,2,6.5f),6,2.6f,new("ffca8c"),-.22f*dir);
        }
        else
        {
            actor.Name = "CitySkimmer";
            body.Part(default,new(45,5,9),hull);
            body.Part(P(7,3),new(16,6,8),steel,-dir*.14f);
            body.Part(P(19,0),new(14,4,8),steel,-dir*.17f);
            body.Part(P(18,-1.4f,4),new(16,1,1.5f),edge,-dir*.15f);
            body.Part(P(-17,5),new(5,11,5),hull,.63f*dir);
            body.Part(P(-20,9,3),new(4,1.5f,2),trim);
            body.Part(P(-14,5),new(11,3,4),steel,-dir*.65f);
            body.Part(P(-5,2,4),new(13,3,3),trim,-dir*.16f);
            body.Part(P(7,4,4),new(15,4,2),seal,-dir*.14f);
            body.Part(P(5,6.5f,2),new(13,1,6),edge,-dir*.14f);
            body.Part(P(-4,-4),new(18,3,6),steel,.12f*dir);
            for (int j=0;j<3;j++) body.Part(P(-6+j*2.4f,2-j*.31f,5.8f),new(1.4f,3.4f,1),seal,.46f*dir);
            lamps.Lamp(P(8,4,5.5f),10,1.8f,glass,-dir*.14f);
            lamps.Lamp(P(-5,-1,6),21,1.3f,new("ef8fd2"));
            lamps.Lamp(P(22,0,5),4,1,glass,-dir*.17f);
            lamps.Lamp(P(-4,-5.1f,3.6f),10,1,trim,.12f*dir);
        }
        int rear = zone == Biome.City ? -21 : -25;
        body.Part(P(rear,0),new(8,8,13),steel);
        body.Part(P(rear+1,0,7),new(5,5,2),seal,.785f);
        body.Part(P(rear+1,0,8),new(3,3,2),edge,.785f);
        body.Part(P(rear+1,0,9),new(1.5f,1.5f,1),hull,.785f);
        body.Part(P(rear-4,0),new(2,10,11),hull);
        for (int s=-1;s<=1;s+=2)
            body.Part(P(rear-5,s*3.8f),new(4,1.6f,11),steel,-s*.31f*dir);
        lamps.Lamp(P(rear-5,0,2),2.5f,6,glass);
        lamps.Lamp(P(rear-11,0,1),10,1.4f,new("619fcd"));
        body.Attach(actor,_armor,"Fuselage");
        AttachLights(lamps,actor);
    }
}
