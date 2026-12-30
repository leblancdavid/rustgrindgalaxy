using Godot;
using System;
using System.Collections.Generic;

public sealed partial class PlaceholderModels
{
    private Node3D _ridge, _middle, _overhead, _foreground, _traffic, _skyline, _orbit;
    private readonly record struct ScenerySection(float Left, float Right, Node3D Ridge, Node3D Middle, Node3D High, Node3D Fringe);
    private readonly List<ScenerySection> _sections = new();
    private readonly Node3D[] _groups = new Node3D[3];
    private readonly Biome?[] _trafficZones = new Biome?[3];
    private readonly float[] _trafficTravel = new float[3];
    private readonly float[] _scatter = new float[3];
    private Node3D _convoy;
    private readonly Dictionary<(Biome,bool),ArrayMesh[]> _wildlife = new();
    private float _lastTrafficX, _convoyStartX;

    private static Form Signature(Biome zone) => zone switch
    {
        Biome.Industrial => Form.Derrick, Biome.Station => Form.Dock,
        Biome.Jungle => Form.Palm, Biome.Hills => Form.Windmill,
        Biome.Desert => Form.Hoodoo, Biome.Mountain => Form.Fir,
        Biome.Underwater => Form.Tubes, Biome.Caves => Form.Geode,
        Biome.Ruins => Form.Obelisk, Biome.City => Form.Hotel,
        Biome.Asteroid => Form.Geode, Biome.Barrens => Form.Hoodoo, Biome.Outpost => Form.Antenna,
        Biome.Hangar => Form.Dock, Biome.GunDeck => Form.Dish, Biome.Reactor => Form.Stanchion,
        Biome.Caldera => Form.Spire, Biome.Dynamo => Form.Antenna, Biome.SunDunes => Form.Obelisk,
        Biome.Abyss => Form.Geode, Biome.IceFjord => Form.Spire, Biome.Wildwood => Form.Palm,
        _ => throw new ArgumentOutOfRangeException(nameof(zone))
    };

    // The artwork is sized for the riding plane. At twice the distance
    // from the lens, a twice-sized model keeps the same apparent height.
    // Divide its authored X by that scale to keep it on its route tile.
    private const float FringeScale = .91f, RidgeScale = 1.47f, TrafficScale = 1.8f, MiddleScale = 2.22f;
    private const float ConvoyScale = 3.3f, OverheadScale = 3.5f, SkylineScale = 4.6f, OrbitScale = 20;

    private static Node3D Layer(Node3D view,string name,float scale)
    {
        var layer = new Node3D { Name = name, Scale = Vector3.One*scale,
            Position = MissionView3D.DepthOffset(scale) };
        view.AddChild(layer);
        return layer;
    }

    // A continuous elevation profile across the route, including gaps and
    // lifts. Sample at each object's world X, independently of the rider.
    private float LandscapeY(float x)
    {
        float tile = Mathf.Clamp(x/MissionRoute.Width,0,_sections.Count);
        int i = Math.Min((int)tile,_sections.Count-1);
        return Mathf.Lerp(_sections[i].Left,_sections[i].Right,tile-i);
    }

    // Space moons in orbit's local coordinates to avoid overlapping rings.
    private void BuildOrbit(MissionRoute route)
    {
        var rng = new Random(_landscapeSeed ^ 0x19f2);
        bool ringed = rng.Next(3)!=0;
        float width = MissionRoute.Width/OrbitScale;
        for (float x=rng.Next(125,230);x<width*route.Segments.Count+190;x+=rng.Next(635,835))
        {
            var zone = route.Segments[Math.Min(route.Segments.Count-1,(int)(x/width))].Zone;
            var region = MissionRoute.Regions[(int)zone];
            var night = new Color(region.Sky);
            var day = new Color(region.Accent).Lerp(_wash,.19f);
            float radius = ringed ? rng.Next(65,94) : rng.Next(42,69);
            float? tilt = ringed ? rng.NextSingle()*.98f-.49f : null;
            Planet(_orbit,new(x,rng.Next(75,132)+LandscapeY(x*OrbitScale)/OrbitScale,0),radius,day,night,_lighting.SunDirection,
                tilt,night.Lerp(day,.81f),_landscapeSeed,_lighting.OrbitMaterials);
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
        void Bar(float x,float y,float z,float w,float h,float d,Color color,float tilt=0,FinishMap? finish=null) =>
            ship.Part(P(x,y,z),new Vector3(w,h,d)*scale,color,dir*tilt,finish:finish);
        Bar(0,0,0,215,26,38,hull);
        Bar(11,13,0,151,14,30,trim,.06f);
        Bar(95,-5,0,31,14,33,paint,.22f);
        Bar(52,22,0,37,25,25,dark);
        Bar(58,33,0,48,11,30,hull);
        Bar(37,42,0,2,15,3,trim);
        lamps.Lamp(P(37,50),2,2,new("ff893e"));
        for (int j=0;j<6;j++) lamps.SideLights(P(43+j*6,33),15.3f*scale,3*scale,2*scale,new("bdeaff"));
        for (int j=-2;j<=2;j++)
        {
            int x = j*35;
            // The cargo bays span the hull. Each end has its own running light.
            Bar(x,1,0,31,16,43,dark,finish:FinishMap.Bulkhead);
            Bar(x,6,0,28,3,45,trim);
            lamps.SideLights(P(x-6,1),21.8f*scale,9*scale,1.8f*scale,paint);
            if (zone==Biome.Industrial)
            {
                Bar(x,-18,0,31,25,26,j%2==0 ? paint : hull,finish:FinishMap.Bulkhead);
                Bar(x,-27,0,29,5,29,trim);
            }
            else
            {
                Bar(x,-14,0,28,14,25,trim);
                Bar(x,-17,0,23,5,27,dark);
                lamps.SideLights(P(x,-17),13.8f*scale,16*scale,2*scale,Ice);
                Bar(x,-22,0,14,4,16,hull);
            }
        }
        for (int j=-1;j<=1;j++)
        {
            Bar(-98,j*12,0,37,10,34,hull,finish:FinishMap.Radiator);
            Bar(-108,j*12,0,6,11,36,trim);
            lamps.Lamp(P(-119,j*12),9,6,new("74d4ff"));
            lamps.Lamp(P(-132,j*12),26-10*Mathf.Abs(j),2,new("559bfa"));
        }
        ship.Attach(_skyline,Casting,"Freighter");
        AttachLights(lamps,_skyline);
    }

    private void BuildDepthLayers(Node3D view, MissionRoute route, IReadOnlyList<LevelTile> tiles)
    {
        _middle = Layer(view,"MiddleDistance",MiddleScale);
        _ridge = Layer(view,"NearRidge",RidgeScale);
        _overhead = Layer(view,"HighCrossings",OverheadScale);
        _skyline = Layer(view,"FarSkyline",SkylineScale);
        _orbit = Layer(view,"Orbit",OrbitScale);
        _foreground = Layer(view,"ForegroundFringe",FringeScale);
        _traffic = Layer(view,"LocalTraffic",TrafficScale);
        _convoy = Layer(view,"ReliefConvoy",ConvoyScale);
        _convoy.Visible = false;
        for (int i=0;i<_groups.Length;i++)
        {
            _groups[i] = new Node3D();
            _traffic.AddChild(_groups[i]);
        }

        Node3D Section(Node3D layer,float height)
        {
            var section = new Node3D { Name = $"Section{_sections.Count}", Position = Vector3.Up*(height/layer.Scale.Y) };
            layer.AddChild(section);
            return section;
        }
        foreach (var tile in tiles)
        {
            float origin = MissionView3D.RideHeight-tile.Position.Y;
            float level = origin-(tile.LeftGroundY+tile.RightGroundY)*.5f;
            _sections.Add(new(origin-tile.LeftGroundY,origin-tile.RightGroundY,
                Section(_ridge,level),Section(_middle,level),Section(_overhead,level),Section(_foreground,level)));
        }
        var terraces = new SceneryRow();
        var fringe = new SceneryRow();
        var plants = new List<(Form Kind,Vector3 Foot,float Size,Color Body,Color Accent)>();
        for (int index=-1; index<=route.Segments.Count; index++)
        {
            int tileIndex = Math.Clamp(index,0,route.Segments.Count-1);
            var section = _sections[tileIndex];
            var zone = route.Segments[tileIndex].Zone;
            var pack = Packs[zone];
            var region = MissionRoute.Regions[(int)zone];
            var sky = new Color(region.Sky);
            var stone = new Color(region.Ground).Lerp(_wash,.13f);
            var baseColor = sky.Lerp(stone,.46f).Darkened(.27f);
            var accent = baseColor.Lerp(DeckTrim(zone),.48f);
            var rng = new Random(unchecked(_landscapeSeed ^ index*104729));
            float start = index*MissionRoute.Width;
            var ridge = new Scenery(_foliage,LandscapeFinish(zone));
            if (zone == Biome.Asteroid)
            {
                for (int i=0;i<14;i++)
                    FloatRock(ridge,new(start/RidgeScale+rng.Next((int)(MissionRoute.Width/RidgeScale)),rng.Next(-234,201),-120),
                        rng.Next(7,39),baseColor,rng.NextSingle()*Mathf.Tau);
                ridge.Attach(section.Ridge,Casting,"OrbitingRocks");
                continue;
            }
            bool ship = MissionRoute.ShipDeck(zone);
            if (ship) Bulkheads(ridge,start/RidgeScale,zone,baseColor,stone);
            terraces.Advance(start/RidgeScale);
            plants.Clear();
            // Keep the bases of the groves behind a continuous ridge during jumps.
            const float width = MissionRoute.Width/RidgeScale/9;
            for (int i=0;i<9;i++)
            {
                float x = start/RidgeScale + (i+.5f)*width;
                float y = -145 + rng.Next(-25,32) + LandscapeY(x*RidgeScale)/RidgeScale-section.Ridge.Position.Y;
                var p = new Vector3(x,y,-112);
                if (ship) p.Y -= 25;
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
                    ridge.Part(p+new Vector3(0,-27,11),new(36,30,6),steel,finish:FinishMap.Bulkhead);
                    int slats = scatter.Next(2,5);
                    for (int j=0;j<slats;j++)
                        ridge.Part(p+new Vector3(0,-19-j*5,15),new(28,3,3),baseColor);
                }
                else
                {
                    var map = GroundFinish(zone);
                    // Keep the backing rocks shallow enough to clear the flight lanes.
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
                    bool local = feature && i==4;
                    var form = feature ? (local ? RegionalProp(zone) : Signature(zone)) : rng.Next(3) switch
                    {
                        0 => pack.Near, 1 => pack.Scatter, _ => pack.Edge
                    };
                    float height = feature ? rng.Next(88,159) : rng.Next(36,95);
                    // Keep the windows clear across the width of the launch
                    // cradle and engine room. Short fittings sit below the sill.
                    if (ship && i is >=2 and <=6 && !local) continue;
                    if (ship) height *= .67f;
                    var origin = p+new Vector3(drift+(j-(count-1)*.5f)*spacing+rng.Next(-8,9),-3,-j*11);
                    if (!outcrop && feature) origin.X = p.X+(origin.X-p.X)*.26f;
                    Color paint = baseColor.Lerp(sky,.14f*j), trim = accent.Lerp(sky,.33f);
                    if (local)
                    {
                        height = ship ? 98 : 128+height*.22f;
                        paint = baseColor.Lerp(stone,.47f);
                        trim = accent.Lerp(DeckTrim(zone),.33f);
                    }
                    // Tall ribbons break up the tube colonies. The smaller
                    // shoots still share the shelf with low coral and scree.
                    if (form==Form.Kelp) height *= 1.54f;
                    if (form==Form.Tubes && scatter.Next(4)==0) form = Form.Coral;
                    if (zone is Biome.Jungle or Biome.Hills or Biome.Wildwood && form is Form.Broadleaf or Form.Palm)
                    {
                        float growth = Mathf.Sin(x*.21f+j*4);
                        height *= 1.26f+.19f*growth;
                        var leaf = stone.Lerp(new Color(zone==Biome.Hills ? "709944" : "267542"),.48f);
                        paint = leaf.Darkened(.17f);
                        trim = leaf.Lerp(new Color("b1c65e"),.32f+.15f*growth);
                    }
                    // Reserve the big silhouettes before filling gaps. Always
                    // consume the same scatter rolls, even if a site is full.
                    if (!feature) plants.Add((form,origin,height*.01f,paint,trim));
                    else if (terraces.Place(form,origin.X,height*.01f))
                        Landmark(section.Ridge,ridge,form,origin,height*.01f,paint,trim);
                }
                if (!outcrop) plants.Add((pack.Edge,p+new Vector3(28,-6,10),.35f,baseColor,stone));
                else if (scatter.Next(4)!=0)
                    plants.Add((pack.Edge,p+new Vector3(scatter.Next(-43,44),-6,10),scatter.Next(21,49)*.01f,baseColor,stone));
            }
            foreach (var (kind,foot,size,paint,trim) in plants)
                if (terraces.Place(kind,foot.X,size))
                    ridge.Draw(kind,foot,size,paint,trim);
            ridge.Attach(section.Ridge,Casting,"Grove");

            var high = new Scenery(finish:LandscapeFinish(zone));
            if (zone is not (Biome.Barrens or Biome.Caldera or Biome.Dynamo or Biome.SunDunes or Biome.IceFjord) &&
                !MissionRoute.ShipDeck(zone) && rng.Next(5) != 0)
                HighSpan(high,MissionRoute.Habitat(zone),new(start/OverheadScale+rng.Next(33,77),rng.Next(69,119),-198),
                    rng,sky.Lerp(stone,.41f),sky.Lerp(accent,.65f));
            high.Attach(section.High,Casting,"Span");

            // Plant silhouettes below the lower edge of the actual track.
            // Leave the fall channels clear all the way to the landing.
            var tile = tiles[tileIndex];
            if (tile is PassageTile) continue;
            var front = new Scenery(_foliage,LandscapeFinish(zone));
            var dark = sky.Darkened(.62f);
            fringe.Advance(start/FringeScale);
            for (float x=86;x<MissionRoute.Width/FringeScale-86;x+=rng.Next(168,367))
            {
                float site = x*FringeScale;
                float left = tile.GetGroundYAt(site-76), right = tile.GetGroundYAt(site+76);
                if (left==-1 || right==-1 || tile.GetGroundYAt(site)==-1) continue;
                float ground = MissionView3D.RideHeight-tile.Position.Y-Mathf.Max(left,right);
                var p = new Vector3(start/FringeScale+x,ground/FringeScale-section.Fringe.Position.Y-191,119);
                ForegroundBase(front,p,zone,dark,baseColor);
                // The highest coral forks reach past the nominal 100 px plant height.
                float height = rng.Next(72,pack.Edge==Form.Coral ? 100 : 128)*.01f;
                var landmark = Signature(zone);
                if (rng.Next(3)==0 && fringe.Place(landmark,p.X,.95f))
                    Landmark(section.Fringe,front,landmark,p,.95f,dark,baseColor);
                if (!Footprint(pack.Edge).Wild) height = Mathf.Min(height,.52f);
                if (fringe.Place(pack.Edge,p.X+37,height))
                    front.Draw(pack.Edge,p+Vector3.Right*37,height,dark,baseColor);
                float size = Footprint(pack.Scatter).Wild ? .81f : .45f;
                if (fringe.Place(pack.Scatter,p.X-43,size))
                    front.Draw(pack.Scatter,p+Vector3.Left*43,size,dark,baseColor);
            }
            front.Attach(section.Fringe,Casting,"Fringe");
        }
    }

    private static void ForegroundBase(Scenery batch,Vector3 p,Biome zone,Color dark,Color trim)
    {
        if (GroundFinish(zone)==FinishMap.Panel)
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
            if (zone==Biome.Industrial)
            {
                var hub = end+new Vector3(0,-8,10);
                batch.Wheel(hub,24,9,body.Darkened(.42f));
                batch.Wheel(hub+Vector3.Back*5,18,4,light.Lerp(Gold,.29f));
                batch.Wheel(hub+Vector3.Back*8,12,4,body);
                batch.Wheel(hub+Vector3.Back*10,5,3,light);
            }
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
                if (zone==Biome.Industrial)
                {
                    var stripe = light.Lerp(Gold,.32f);
                    batch.Part(mid,new(9,5,5),body);
                    batch.Part(mid+Vector3.Back*3,new(4,4,2),stripe,.785f);
                    if (i is 1 or 10)
                    {
                        batch.Part(mid+Vector3.Down*14,new(5,6,6),body);
                        batch.Part(mid+new Vector3(3,-18,0),new(9,3,5),body);
                        batch.Part(mid+new Vector3(8,-16,0),new(3,6,4),body,-.46f);
                        continue;
                    }
                    batch.Part(mid+Vector3.Down*19,new(25,11,12),body,finish:FinishMap.Bulkhead);
                    batch.Part(mid+Vector3.Down*13,new(30,4,14),stripe);
                    batch.Part(mid+Vector3.Down*25,new(21,4,10),body);
                    for (int s=-1;s<=1;s+=2)
                    {
                        batch.Part(mid+new Vector3(s*6,-8,1),new(2,16,3),body,s*.8f);
                        batch.Part(mid+new Vector3(s*8,-20,6),new(3,12,3),light,-s*.17f);
                    }
                }
                else if (zone is Biome.Mountain or Biome.City)
                {
                    batch.Part(mid+Vector3.Down*16,new(24,13,11),body);
                    batch.Part(mid+Vector3.Down*10,new(27,3,13),light);
                    batch.Part(mid+Vector3.Down*23,new(22,3,10),body);
                    for (int j=-1;j<=1;j++)
                        batch.Part(mid+new Vector3(j*7,-15,0),new(5,5,12),light);
                    batch.Part(mid,new(9,4,5),body);
                    batch.Part(mid,new(4,4,6),light,.785f);
                }
                else batch.Part(mid+Vector3.Down*13,new(7,10,5),light,.18f);
            }
        }
    }

    private void UpdateTraffic(Vector3 focus,Vector3 rider,float dt,Biome zone)
    {
        _foreground.Visible = !_weather.ReducedMotion;
        // Start each flight beside the current stretch, then let it fly on
        // its own. A boost may keep the escorts in view beyond eight seconds.
        float pass = Mathf.PosMod(_motionTime+(_landscapeSeed&63),91);
        if (!_convoy.Visible) _convoyStartX = focus.X;
        float tugX = _convoyStartX+(-790+pass*174)*ConvoyScale;
        bool passing = pass<8 || _convoy.Visible && Mathf.Abs(tugX-focus.X)<760*ConvoyScale;
        _convoy.Visible = !_weather.ReducedMotion && passing && !MissionRoute.ShipDeck(zone) &&
            zone is not (Biome.Underwater or Biome.Caves or Biome.Abyss or Biome.Station);
        if (_convoy.Visible)
        {
            if (_convoy.GetChildCount()==0)
                for (int k=-1;k<=1;k++)
                {
                    var craft = new Node3D { Position = new(-Mathf.Abs(k)*108,k*22,0), Scale = Vector3.One*(k==0 ? 1.55f : .78f) };
                    _convoy.AddChild(craft);
                    BuildShuttle(craft,k==0 ? Biome.Industrial : Biome.City,1,new("213856"),new("fda34c"));
                }
            _convoy.Position = MissionView3D.DepthOffset(ConvoyScale)
                +new Vector3(tugX,LandscapeY(tugX)+(131+pass*3)*ConvoyScale,0);
        }
        bool cut = Mathf.Abs(focus.X-_lastTrafficX)>320;
        _lastTrafficX = focus.X;
        var lens = _traffic.ToLocal(focus+MissionView3D.RideBasis.Z*MissionView3D.RideDistance);
        var board = _traffic.ToLocal(rider);
        for (int i=0;i<_groups.Length;i++)
        {
            // Keep the original local traffic in the near lane. Two smaller
            // groups of the region's native species pass in opposite directions.
            bool regional = i!=0;
            int dir = i == 1 ? -1 : 1;
            var kind = _trafficZones[i] ?? zone;
            float speed = regional ? FlightSpeed(Fauna[kind].Flight) :
                kind == Biome.Underwater ? 14 : kind == Biome.City ? 64 : 31;
            _trafficTravel[i] += dt*dir*speed*(.84f+i*.16f+1.8f*_scatter[i]);
            // Recycle a flight only when it leaves the visible part of the
            // route. Camera motion between wraps never changes its position.
            float x = 451*i+_trafficTravel[i]-685;
            x += 1370*Mathf.Round((lens.X-x)/1370);
            if (_trafficZones[i] != zone && (!_trafficZones[i].HasValue || cut || Mathf.Abs(x-lens.X)>545))
            {
                PopulateTraffic(i,zone);
                kind = zone;
            }
            // Give passing groups separate depths even at the extremes of their bob.
            var lane = new Vector3(x,38+31*i+8*Mathf.Sin(_motionTime*.94f+3*i),-94)
                +MissionView3D.RideBasis.Z*((1-i)*23);
            lane.Y += LandscapeY(x*TrafficScale)/TrafficScale;
            // Compare the flock with the sightline through the rider before
            // adding its escape motion. A jump can bring them into alignment.
            var behindRider = lens.Lerp(board,(lane.Z-lens.Z)/(board.Z-lens.Z));
            bool wildlife = regional || kind==Biome.Underwater || IsFlock(kind);
            bool close = wildlife && Mathf.Abs(x-behindRider.X)<105 && Mathf.Abs(lane.Y-behindRider.Y)<39;
            _scatter[i] = cut || _weather.ReducedMotion ? 0 :
                Mathf.MoveToward(_scatter[i],close ? 1 : 0,dt*(close ? 4 : .76f));
            lane.Y += _scatter[i]*31;
            _groups[i].Position = lane;
            if (!wildlife) continue;
            if (regional)
            {
                FlyGroup(_groups[i],Fauna[kind].Flight,dir,_scatter[i]);
                continue;
            }
            for (int j=0;j<_groups[i].GetChildCount();j++)
            {
                var actor = _groups[i].GetChild<Node3D>(j);
                float phase = _motionTime*(4.7f+.17f*((i+3*j)%5))+j*2.31f+i*1.7f;
                float shift = Mathf.Sin(phase*.37f);
                float size = .77f+.045f*((3*i+7*j)%6);
                actor.Position = new(-dir*j*(kind==Biome.Underwater ? 15 : 21)+.68f*shift,
                    Mathf.Sin(8*j+i)*(8+_scatter[i]*17)+Mathf.Sin(phase*.26f)*2.7f,j*.5f);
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
                    bool bat = MissionRoute.Habitat(kind) is Biome.Caves or Biome.Ruins;
                    actor.Basis = new Basis(Vector3.Back,.16f*shift)*new Basis(Vector3.Up,dir*(.52f+.13f*shift))
                        *Basis.FromScale(Vector3.One*size);
                    // A flap travels down the flock; bats keep beating between glides.
                    float glide = Mathf.SmoothStep(-.62f,.72f,Mathf.Sin(_motionTime*1.6f+i-.41f*j));
                    float flap = bat ? .07f+.61f*Mathf.Sin(phase*1.67f) : .16f+.72f*Mathf.Sin(phase)*glide;
                    for (int side=-1;side<=1;side+=2)
                    {
                        var wing = actor.GetChild<Node3D>(side<0 ? 0 : 1);
                        wing.Rotation = new(0,side*.22f,side*flap);
                    }
                }
            }
        }
    }

    private static bool IsFlock(Biome zone) => MissionRoute.Habitat(zone) is Biome.Jungle or Biome.Hills or Biome.Mountain
        or Biome.Desert or Biome.Caves or Biome.Ruins;

    // Bake once per biome. The first meshes pivot at the wing roots or tail joint.
    private ArrayMesh[] Wildlife(Biome zone,Color body,Color edge)
    {
        using var frame = new ArmorDetails(paired:zone==Biome.Underwater);
        var orb = ChassisMesh(MobShape.Orb);
        var pale = edge.Lerp(Ice,.46f);
        var shade = body.Darkened(.37f);
        if (zone==Biome.Underwater)
        {
            using var tail = new ArmorDetails(paired:true);
            for (int s=-1;s<=1;s+=2)
                tail.Plate(edge,.48f,.9f,new(.65f,0),new(-4,s*3.4f),new(-3,s*.61f),new(-1.15f,0));
            frame.Solid(orb,default,new(10.3f,4.9f,3.3f),body,edge);
            // A lateral line and two gill bars on each flank.
            frame.SetSurfaceData(Bare);
            frame.Bar(edge,1.66f,new(-3.7f,.34f),new(1.7f,.86f),.29f,.67f);
            for (int j=0;j<2;j++)
                frame.Bar(pale,1.69f,new(.7f+j*.69f,.54f),new(.31f+j*.69f,-.61f),.21f,.44f);
            frame.Plate(edge,.42f,1,new(-3.6f,3.5f),new(.46f,3.1f),new(2,1),new(-2,1));
            frame.Plate(shade,.31f,1,new(-3.4f,-3.4f),new(-3,-1.3f),new(.2f,-1.4f));
            frame.Plate(shade,1.75f,.9f,new(-.4f,.1f),new(.8f,-.32f),new(-2,-2.55f));
            frame.Disc(shade,1.5f,new(3,.52f),.8f,1.2f);
            frame.Disc(pale,1.62f,new(3.12f,.66f),.4f,.36f);
            return [tail.Bake(),frame.Bake()];
        }
        bool bat = zone==Biome.Caves || zone==Biome.Ruins;
        bool swift = zone==Biome.Jungle || zone==Biome.Hills;
        var wings = new ArrayMesh[3];
        for (int s=-1;s<=1;s+=2)
        {
            Vector2 P(float x,float y) => new(s*x,y);
            if (bat)
                frame.Plate(body,1.1f,1,P(.3f,.6f),P(1.53f,2.5f),P(1.19f,.1f));
            else
                frame.Plate(body,-.5f,.72f,P(0,-.56f),P(.72f,-.45f),
                    P(swift ? 1.75f : 1,swift ? -3.56f : -2.86f),P(0,-2.1f));
            wings[s<0 ? 0 : 1] = FlightWing(s,bat,swift,body,edge);
            frame.Solid(_crown,new(s*.69f,.85f,2),new(.49f,.48f,.44f),pale,shade);
        }
        frame.Solid(orb,new(0,-.5f,0),new(3,3.3f,4.3f),body,bat ? edge : pale);
        frame.Solid(orb,new(0,.6f,1.16f),new(2.24f,2.26f,2.4f),body,shade);
        frame.SetSurfaceData(Bare);
        frame.Plate(bat ? shade : ArmorDetails.Brass,2.8f,1.1f,new(-.54f,.5f),new(.54f,.5f),new(0,-.31f));
        wings[2] = frame.Bake();
        return wings;
    }

    // Each station gives the span and the leading and trailing edges. The
    // scallops and feather tips share the wing's skin, including the underside.
    private static ArrayMesh FlightWing(int side,bool bat,bool swift,Color body,Color edge,bool banded=false)
    {
        float tip = swift ? 1.5f : .53f;
        Vector3[] span = bat
            ? [new(0,0,0),new(1,.56f,-1.4f),new(2.4f,1.73f,-1.62f),new(3.8f,2.9f,-3.1f),
               new(4.6f,3.2f,-1.34f),new(5.4f,3,-1.35f),new(6.9f,2.2f,-2.34f),
               new(7.6f,1.6f,-1),new(8.6f,.5f,-.86f),new(10,-1.55f,-1.55f)]
            : [new(0,0,0),new(1,.76f,-1),new(3.1f,2.1f,-1.42f),new(4.3f,2.34f,tip-3.18f),
               new(4.54f,2.38f,tip-2.49f),new(5.72f,2.43f,tip-3.07f),new(5.89f,2.39f,tip-1.96f),
               new(7.14f,2.22f,tip-2.62f),new(7.28f,2.2f,tip-1.43f),new(8.48f,1.97f,tip-1.85f),
               new(8.61f,1.91f,tip-.72f),new(9.36f,1.74f,tip-.93f),new(9.46f,1.68f,tip-.39f),new(10,tip,tip)];
        using var wing = new SurfaceTool();
        wing.Begin(Mesh.PrimitiveType.Triangles);
        var finish = bat ? FinishMap.Membrane : FinishMap.Enamel;
        var top = SurfaceMaps.WithFinish(body.Lerp(edge,.21f),finish);
        var underside = SurfaceMaps.WithFinish(body.Darkened(.35f),finish);
        var stripe = SurfaceMaps.WithFinish(edge,finish);
        var tipColor = SurfaceMaps.WithFinish(body.Darkened(.57f),finish);
        void Point(int i,int corner)
        {
            var p = span[i];
            float chord = p.Y-p.Z;
            float depth = Mathf.Min(.54f,chord*.16f);
            wing.SetColor(banded && p.X>=7 ? tipColor : banded && i is 4 or 5 ? stripe : corner==2 ? underside : top);
            wing.AddVertex(new(side*p.X,corner==0 ? p.Y : corner==2 ? p.Z : p.Y-chord*.43f,
                corner==1 ? depth : corner==3 ? -depth : 0));
        }
        for (int i=1;i<span.Length;i++)
        for (int j=0;j<4;j++)
        {
            int k = (j+side+4)%4;
            if (i<span.Length-1) { Point(i-1,j); Point(i,j); Point(i,k); }
            if (i>1) { Point(i-1,j); Point(i,k); Point(i-1,k); }
        }
        wing.GenerateNormals();
        wing.Index();
        return wing.Commit();
    }

    private void PopulateTraffic(int i,Biome zone)
    {
        _trafficZones[i] = zone;
        var region = MissionRoute.Regions[(int)zone];
        var hull = new Color(region.Sky).Darkened(.39f);
        var light = hull.Lerp(new Color(region.Accent),.61f);
        bool regional = i!=0, school = zone==Biome.Underwater;
        if (!regional && !school && !IsFlock(zone) && _faction!=null)
            light = hull.Lerp(_faction.Paint.Primary,.72f);
        var animals = Fauna[zone];
        if ((regional || school || IsFlock(zone)) && !_wildlife.ContainsKey((zone,regional)))
            _wildlife[(zone,regional)] = regional ? RegionalFlight(zone,animals) : Wildlife(MissionRoute.Habitat(zone),hull,light);
        var group = _groups[i];
        foreach (var old in group.GetChildren())
        {
            group.RemoveChild(old);
            old.QueueFree();
        }
        int dir = i == 1 ? -1 : 1;
        int count = regional ? FlightCount(animals.Flight,i) : school ? 9 : IsFlock(zone) ? 5 : 1;
        _wildlife.TryGetValue((zone,regional),out var wildlife);
        for (int j=0;j<count;j++)
        {
            var actor = new Node3D();
            group.AddChild(actor);
            if (wildlife!=null)
            {
                actor.Name = regional ? $"{animals.Flier}{j}" : school ? $"Fish{j}" : $"Flier{j}";
                if (!regional && school)
                {
                    AnimalPart(actor,wildlife[0],AnimalSurface.Skin,airborne:true);
                    AnimalPart(actor,wildlife[1],AnimalSurface.Scales,airborne:true);
                }
                else
                {
                    var flight = regional ? animals.Flight :
                        MissionRoute.Habitat(zone) is Biome.Caves or Biome.Ruins ? Flight.Bat : Flight.Bird;
                    FlightParts(actor,wildlife,flight);
                }
            }
            else BuildShuttle(actor,zone,dir,hull,light);
        }
    }

    // The broad end sockets into the frame. Turn the shell with the lane
    // direction so the taper always points toward the nose of the craft.
    private static ArrayMesh _fairing;
    internal static ArrayMesh Fairing => _fairing ??= Sweep(20,2.7f,true,(-.5f,0,0),(-.5f,.34f,0),
        (-.44f,.466f,0),(-.28f,.5f,0),(.09f,.465f,0),(.28f,.397f,0),(.43f,.265f,0),(.49f,.123f,0),(.5f,0,0));

    private void BuildShuttle(Node3D actor,Biome zone,int dir,Color hull,Color trim)
    {
        var body = new Scenery();
        var shells = new Scenery(finish:FinishMap.Enamel);
        var lamps = new Scenery();
        var steel = hull.Lightened(.26f);
        var edge = trim.Lerp(Ice,.38f);
        var seal = hull.Darkened(.56f);
        var glass = new Color("a9dcff");
        Vector3 P(float x,float y,float z=0) => new(x*dir,y,z);
        void Pod(float x,float y,float z,Vector3 size,Color tint,float tilt=0) =>
            shells.Part(P(x,y,z),size,tint,tilt*dir,yaw:dir<0 ? Mathf.Pi : 0);
        if (zone == Biome.Industrial)
        {
            actor.Name = "CargoTug";
            body.Part(P(-4,0),new(44,6,12),hull,finish:FinishMap.Panel);
            Pod(21,1,0,new(19,8,12),steel);
            Pod(18,5,0,new(20,10,11),steel);
            body.Part(P(25,3),new(2,7,11),trim,-dir*.44f);
            body.Part(P(19,9),new(18,2,12),trim);
            body.Part(P(19,6),new(15,4,12),seal);
            lamps.SideLights(P(21.8f,6),6.2f,7,2.1f,new("ffc286"));
            lamps.SideLights(P(14.8f,6),6.2f,3,2.1f,new("ffb067"));
            // A lifting yoke and three separate sling loads.
            body.Part(P(-1,1),new(21,2,13),edge);
            for (int k=-1;k<=1;k++)
            {
                float x = k*14;
                var enamel = k==0 ? trim.Lerp(new Color("df7833"),.67f) : steel;
                body.Part(P(x,-7),new(13,11,11),enamel,finish:FinishMap.Bulkhead);
                for (int s=-1;s<=1;s+=2)
                {
                    body.Part(P(x+s*4,-6),new(2,12,13),seal);
                    body.Part(P(x+s*4,-2),new(3,2,14),edge);
                }
                body.Part(P(x,-6),new(3,3,12),edge,.785f);
                body.Part(P(x,-6),new(1.7f,1.7f,13),seal,.785f);
                body.Part(P(x,-10),new(8,1,12),trim);
                body.Part(P(x,-12),new(11,2,13),hull);
            }
            body.Part(P(-20,6),new(5,10,5),steel,.42f*dir);
            body.Part(P(-21,9),new(6,2,6),trim,.42f*dir);
            Pod(-4,4,0,new(23,4,8),steel);
            body.Part(P(3,7),new(7,4,6),steel,finish:FinishMap.Radiator);
            body.Part(P(6,9),new(1.4f,6,2),steel);
            body.Part(P(17,1),new(14,2,14),trim);
            lamps.SideLights(P(-13,0),6.2f,5,1,new("ffd098"));
            lamps.SideLights(P(-21,9),3.2f,2,1.5f,new("ff965b"));
        }
        else if (zone == Biome.Station)
        {
            actor.Name = "StationFerry";
            body.Part(P(-2,0),new(44,12,12),hull,finish:FinishMap.Panel);
            Pod(20,0,0,new(17,12,12),steel);
            body.Part(P(0,6),new(37,3,10),steel);
            body.Part(P(23,0),new(1.7f,10,12),trim,.42f*dir);
            body.Part(P(22,5),new(9,3,11),edge,-.22f*dir);
            body.Part(P(0,-2),new(43,1.5f,14),trim);
            body.Part(P(-1,2),new(40,5.4f,13),seal);
            // Raised observation deck and a recessed boarding hatch.
            Pod(-7,8,0,new(21,7,9),hull);
            body.Part(P(-7,11),new(18,2,10),edge);
            for (int j=-1;j<=1;j++) lamps.SideLights(P(-7+j*4.6f,8.4f),4.7f,3,1.5f,trim.Lerp(glass,.5f));
            for (int i=-3;i<=3;i++)
                if (i!=0) lamps.SideLights(P(-1+i*5.4f,2),6.7f,3,2,glass);
            body.Part(P(-1,0),new(5,10,16),steel);
            body.Part(P(-1,0),new(3.3f,8,17),seal);
            lamps.SideLights(P(-1,2),8.7f,1.6f,1.6f,new("ffc775"));
            for (int s=-1;s<=1;s+=2)
            {
                Pod(s*13,-7,0,new(17,6,10),steel);
                body.Part(P(s*13,-7),new(11,4,10.3f),steel,finish:FinishMap.Radiator);
                body.Part(P(s*13,-9.3f),new(10,1,8),trim);
                body.Part(P(s*10,-4),new(15,.8f,13),edge);
                for (int k=0;k<3;k++) body.Part(P(-1+s*(2.7f+5.4f*k),2),new(.6f,5,13.3f),steel);
                // A pair of landing skids under each drive housing.
                for (int side=-1;side<=1;side+=2)
                    body.Part(P(s*13,-10,side*4),new(15,2.5f,3),hull);
            }
            lamps.SideLights(P(23,2),6.2f,4,2.6f,new("ffca8c"),-.22f*dir);
        }
        else
        {
            actor.Name = "CitySkimmer";
            Pod(0,0,0,new(48,6,9),hull);
            Pod(7,3,0,new(19,7,9),steel,-.14f);
            Pod(19,0,0,new(16,5,9),steel,-.17f);
            body.Part(P(-17,5),new(5,11,5),hull,.63f*dir);
            body.Part(P(-20,9),new(4,1.5f,7),trim);
            body.Part(P(-14,5),new(11,3,4),steel,-dir*.65f);
            body.Part(P(-5,2),new(13,4,11),trim,-dir*.16f,finish:FinishMap.Radiator);
            body.Part(P(7,4),new(15,4,10),seal,-dir*.14f);
            body.Part(P(5,6.5f),new(13,1,9),edge,-dir*.14f);
            body.Part(P(-4,-4),new(18,3,6),steel,.12f*dir);
            // Swept stabilizers connect the outboard pods to the keel.
            for (int side=-1;side<=1;side+=2)
            {
                body.Part(P(-10,-1,side*5),new(13,3,7),hull,.18f*dir);
                Pod(-12,-2,side*8,new(14,4.5f,4),steel,.18f);
                body.Part(P(-17,-3,side*8),new(3,4.5f,4.5f),trim,.18f*dir);
                body.Part(P(-13,-2.2f,side*9.8f),new(5,.8f,1),edge,.18f*dir);
                body.Part(P(12,0,side*4.3f),new(14,.8f,1),trim,-.16f*dir);
            }
            lamps.SideLights(P(8,4),5.2f,10,1.8f,glass,-dir*.14f);
            lamps.SideLights(P(2,-1),4.7f,9,1.3f,new("ef8fd2"));
            lamps.SideLights(P(22,0),4.7f,4,1,glass,-dir*.17f);
            lamps.SideLights(P(-4,-4),3.2f,10,1,trim,.12f*dir);
        }
        int rear = zone == Biome.City ? -21 : -25;
        Pod(rear,0,0,new(12,10,13),steel);
        body.Part(P(rear+4,0),new(3,7,12),trim,finish:FinishMap.Radiator);
        body.Part(P(rear+1,0),new(5,5,15),seal,.785f);
        body.Part(P(rear+1,0),new(3,3,16),edge,.785f);
        body.Part(P(rear-4,0),new(2,10,11),hull);
        for (int s=-1;s<=1;s+=2)
            body.Part(P(rear-5,s*3.8f),new(4,1.6f,11),steel,-s*.31f*dir);
        lamps.Lamp(P(rear-5,0),2.5f,6,glass);
        lamps.Lamp(P(rear-11,0),10,1.4f,new("619fcd"));
        var frame = body.Attach(actor,Casting,"Fuselage");
        shells.Attach(frame,Fairing,"Fairings");
        AttachLights(lamps,actor);
    }
}
