using Godot;
using System;

public sealed partial class PlaceholderModels
{
    private Node3D _ridge, _overhead, _foreground, _traffic;
    private Biome? _trafficZone;
    private readonly Node3D[] _groups = new Node3D[3];

    private static Form Signature(Biome zone) => zone switch
    {
        Biome.Industrial => Form.Derrick, Biome.Station => Form.Dock,
        Biome.Jungle => Form.Palm, Biome.Hills => Form.Windmill,
        Biome.Desert => Form.Hoodoo, Biome.Mountain => Form.Fir,
        Biome.Underwater => Form.Tubes, Biome.Caves => Form.Geode,
        Biome.Ruins => Form.Obelisk, Biome.City => Form.Hotel,
        _ => throw new ArgumentOutOfRangeException(nameof(zone))
    };

    private const float RidgeSpeed = .79f, OverheadSpeed = .38f, FringeSpeed = 1.32f;

    private void BuildDepthLayers(Node3D view, MissionRoute route)
    {
        view.AddChild(_ridge = new Node3D { Name = "NearRidge" });
        view.AddChild(_overhead = new Node3D { Name = "HighCrossings" });
        view.AddChild(_foreground = new Node3D { Name = "ForegroundFringe" });
        view.AddChild(_traffic = new Node3D { Name = "LocalTraffic" });
        for (int i=0;i<_groups.Length;i++)
        {
            _groups[i] = new Node3D();
            _traffic.AddChild(_groups[i]);
        }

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
            // Keep the bases of the groves behind a continuous ridge during jumps.
            const float width = MissionRoute.Width*RidgeSpeed/9;
            for (int i=0;i<9;i++)
            {
                float x = start*RidgeSpeed + (i+.5f)*width;
                float y = -145 + rng.Next(-25,32);
                var p = new Vector3(x,y,-112);
                if (GroundFinish(zone)==FinishMap.Panel)
                {
                    ridge.Part(p+Vector3.Down*108,new(width+10,216,16),baseColor);
                    ridge.Part(p+Vector3.Down*4,new(width+3,7,18),stone.Darkened(.45f));
                }
                else
                {
                    var map = GroundFinish(zone);
                    // A deep, freely rotating backing rock can pass behind
                    // faster or slower layers, exposing an isolated face of
                    // a distant spire through the middle of this ridge.
                    ridge.Rocks.Part(p+new Vector3(0,-83,-23),new(width*2.1f,235,62),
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
                        var ledge = p+new Vector3(k*39,-15+5*Mathf.Cos(phase),9);
                        if (zone==Biome.Ruins) ledge.Y -= 27;
                        ridge.Rocks.Part(ledge+new Vector3(-5*k,-67,-4),new(92,160,69),baseColor,
                            k*.1f,finish:map,yaw:-phase);
                        ridge.Rocks.Part(ledge,new(85,62+13*Mathf.Sin(phase),58),stone.Darkened(.29f),
                            k*.21f,finish:map,yaw:phase);
                    }
                }
                int count = rng.Next(1,4);
                for (int j=0;j<count;j++)
                {
                    bool feature = j == 0 && (i%3 == 1 || rng.Next(5) == 0);
                    var form = feature ? Signature(zone) : rng.Next(3) switch
                    {
                        0 => pack.Near, 1 => pack.Scatter, _ => pack.Edge
                    };
                    float height = feature ? rng.Next(88,159) : rng.Next(36,95);
                    var origin = p+new Vector3((j-(count-1)*.5f)*38+rng.Next(-8,9),-3,-j*11);
                    if (zone is Biome.Jungle or Biome.Hills && form is Form.Broadleaf or Form.Palm)
                    {
                        float growth = Mathf.Sin(x*.21f+j*4);
                        height *= 1.26f+.19f*growth;
                        var leaf = stone.Lerp(new Color(zone==Biome.Jungle ? "267542" : "709944"),.48f);
                        Landmark(_ridge,ridge,form,origin,height*.01f,leaf.Darkened(.17f),
                            leaf.Lerp(new Color("b1c65e"),.32f+.15f*growth));
                        continue;
                    }
                    Landmark(_ridge,ridge,form,origin,height*.01f,baseColor.Lerp(sky,.14f*j),accent.Lerp(sky,.33f));
                }
                ridge.Draw(pack.Edge,p+new Vector3(28,-6,10),.35f,baseColor,stone);
            }
            ridge.Attach(_ridge,_armor ??= ArmorMesh(),"Grove");

            var high = new Scenery(finish:LandscapeFinish(zone));
            if (rng.Next(5) != 0)
                HighSpan(high,zone,new(start*OverheadSpeed+rng.Next(10,110),rng.Next(69,119),-198),
                    rng,sky.Lerp(stone,.41f),sky.Lerp(accent,.65f));
            high.Attach(_overhead,_armor,"Span");

            // The nearest silhouettes skim the lower screen edge, below the playable lane.
            var front = new Scenery(_foliage,LandscapeFinish(zone));
            var dark = sky.Darkened(.62f);
            for (float x=70;x<MissionRoute.Width*FringeSpeed-65;x+=rng.Next(158,367))
            {
                var p = new Vector3(start*FringeSpeed+x,-191,119);
                ForegroundBase(front,p,zone,dark,baseColor);
                front.Draw(pack.Scatter,p+Vector3.Left*37,.81f,dark,baseColor);
                // The highest coral forks reach past the nominal 100 px plant height.
                float height = rng.Next(72,pack.Edge==Form.Coral ? 100 : 128)*.01f;
                front.Draw(pack.Edge,p+Vector3.Right*43,height,dark,baseColor);
                if (rng.Next(3)==0) Landmark(_foreground,front,Signature(zone),p,.95f,dark,baseColor);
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
        float lean = Mathf.Sin(end.X*.071f);
        if (zone==Biome.Caves)
        {
            var foot = end+new Vector3(lean*53,-420,0);
            var axis = end+Vector3.Up*37-foot;
            batch.Shards.Part(foot+axis*.5f,new(52,axis.Length(),41),body,
                -Mathf.Atan2(axis.X,axis.Y),finish:FinishMap.Basalt,yaw:lean);
            for (int j=0;j<7;j++)
            {
                float s = j%2==0 ? 1 : -1;
                var joint = end.Lerp(foot,j*j*.012f);
                batch.Shards.Part(joint+new Vector3(s*8,9,5),new(16+j,52+lean*s*19,17),
                    j%3==0 ? light : body,-s*(.42f+.21f*lean),yaw:j);
            }
            return;
        }

        bool reef = zone==Biome.Underwater;
        var wood = reef ? body : body.Lerp(new Color("6b4937"),.47f);
        var map = reef ? FinishMap.Reef : FinishMap.Bark;
        var top = end;
        for (int j=0;j<6;j++)
        {
            float sway = Mathf.Sin(end.X*.19f+j*2.5f);
            var foot = end+new Vector3((j+1)*lean*8+9*sway,j==5 ? -420 : -40*(j+1),0);
            batch.Branch(top,foot,8+j*3,wood,map);
            for (int s=-1;s<=1;s+=2)
            {
                if (j>0 && sway*s<-.16f) continue;
                var basePoint = top.Lerp(foot,j==0 ? .16f : .44f+.25f*sway);
                var tip = basePoint+new Vector3(s*(21+8*sway),15+10*s*lean,5);
                batch.Branch(basePoint,tip,5,wood,map);
                for (int k=-1;k<=1;k++)
                {
                    float a = s*(.94f+k*.72f+.33f*sway);
                    float length = (reef ? 47 : 35)+11*Mathf.Cos(k*2+lean+j);
                    var mid = tip+new Vector3(Mathf.Sin(a),Mathf.Cos(a),.06f*k)*(length*.36f);
                    batch.Leaves.Part(mid,new(13+4*sway,length,10),k==0 ? light : body,-a,yaw:lean+k*.79f);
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
        for (int i=0;i<14;i++)
        {
            var a = At(i/14f);
            var b = At((i+1)/14f);
            var mid = (a+b)/2;
            batch.Part(mid,new(a.DistanceTo(b)+1,natural ? 4 : 1.6f,3),body,Mathf.Atan2(b.Y-a.Y,b.X-a.X));
            if (natural)
            {
                float h = rng.Next(8,45);
                if (zone==Biome.Caves)
                {
                    batch.Shards.Part(mid+Vector3.Down*h*.48f,new(14,h,14),light,Mathf.Pi);
                    batch.Shards.Part(mid+new Vector3(-7,-h*.28f,4),new(7,h*.6f,7),body,Mathf.Pi-.29f);
                    continue;
                }
                float curl = Mathf.Sin(mid.X*.072f);
                var tail = mid+new Vector3(curl*h*.35f,-h,2);
                batch.Branch(mid,tail,2,body,LandscapeFinish(zone));
                int leaves = Mathf.CeilToInt(h/11);
                for (int j=0;j<leaves;j++)
                {
                    float s = (i+j)%2==0 ? 1 : -1;
                    float tilt = s*.86f+.3f*curl, length = 18+5*curl;
                    var joint = mid.Lerp(tail,(j+1f)/leaves);
                    var bud = joint+new Vector3(Mathf.Sin(tilt),-Mathf.Cos(tilt),0)*(.32f*length);
                    batch.Leaves.Part(bud,new(9,length,7),j==1 ? light : body,Mathf.Pi+tilt,yaw:curl);
                }
                if (zone==Biome.Jungle && curl>-.48f)
                {
                    float tilt = 1.13f-.63f*curl, length = 31+12*curl;
                    var shoot = mid+new Vector3(Mathf.Sin(tilt),Mathf.Cos(tilt),0)*(.31f*length);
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

    private void MoveDepthLayers(Vector3 focus, float riderY, float time, Biome zone)
    {
        _ridge.Position = MissionView3D.BackgroundPosition(focus,RidgeSpeed,180);
        _middle.Position = MissionView3D.BackgroundPosition(focus,.56f,405);
        _overhead.Position = MissionView3D.BackgroundPosition(focus,OverheadSpeed,760);
        // The camera trails a fast fall. Keep passing silhouettes below the
        // board even while the rider is near the bottom of the frame.
        _foreground.Position = new(focus.X*(1-FringeSpeed),Mathf.Min(focus.Y,riderY+20),0);
        if (_trafficZone != zone) PopulateTraffic(zone);
        _traffic.Position = focus;
        for (int i=0;i<_groups.Length;i++)
        {
            int dir = i == 1 ? -1 : 1;
            float speed = zone == Biome.Underwater ? 14 : zone == Biome.City ? 64 : 31;
            float x = Mathf.PosMod(451*i+time*dir*speed-focus.X*(.29f+.08f*i),1370)-685;
            _groups[i].Position = new(x,25+31*i+8*Mathf.Sin(time*.94f+3*i),-94);
            if (zone != Biome.Underwater && !IsFlock(zone)) continue;
            for (int j=0;j<_groups[i].GetChildCount();j++)
            {
                var actor = _groups[i].GetChild<Node3D>(j);
                float phase = 5*time+j*2;
                if (zone == Biome.Underwater)
                {
                    actor.Basis = new Basis(Vector3.Up,.34f*Mathf.Sin(phase))*Basis.FromScale(new(dir,1,1));
                    var tail = actor.GetChild<Node3D>(0);
                    tail.Position = new(-4,0,0);
                    tail.Rotation = new(0,.83f*Mathf.Sin(phase*1.6f),.13f*Mathf.Cos(phase));
                }
                else
                {
                    // Alternate short flapping bursts with a glide.
                    float flap = .18f+.65f*Mathf.Sin(phase)*Mathf.Max(0,Mathf.Sin(time*1.6f+i));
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

    // Bake once per biome change. The first meshes pivot at the wing roots or tail joint.
    private static ArrayMesh[] Wildlife(Biome zone,Color body,Color edge)
    {
        using var frame = new ArmorDetails();
        if (zone==Biome.Underwater)
        {
            using var tail = new ArmorDetails();
            for (int s=-1;s<=1;s+=2)
            {
                tail.Bar(edge,.4f,new(0,0),new(-3,s*2.4f),1.5f);
                frame.Bar(body,.1f,new(-1,s*1),new(-3.5f,s*3.4f),1.6f);
            }
            frame.Plate(body,1,2,new(-5,0),new(-1,2.5f),new(3,1.8f),new(5,0),new(2,-2),new(-1,-2));
            frame.Bar(edge,1.2f,new(-3,-.5f),new(3,-.5f),.65f);
            frame.Bar(edge,1.4f,new(1,1.6f),new(0,-1.5f),.7f);
            frame.Disc(edge,1.5f,new(3,.55f),.6f);
            return [tail.Bake(),frame.Bake()];
        }
        bool bat = zone==Biome.Caves || zone==Biome.Ruins;
        var wings = new ArrayMesh[3];
        for (int s=-1;s<=1;s+=2)
        {
            using var wing = new ArmorDetails();
            Vector2[] profile = [new(0,0),new(3*s,2),new(6*s,2),new(10*s,bat ? -.7f : 1),
                new(4*s,bat ? -1 : .3f),new(0,-.8f)];
            if (s<0) Array.Reverse(profile);
            wing.Plate(body,.3f,1,profile);
            wing.Bar(edge,.5f,new(3*s,1.8f),new(6*s,1.8f),.44f);
            if (bat)
            {
                for (int j=1;j<=2;j++)
                    wing.Bar(body,.3f,new(s*3,1),new(s*(j*3+1),-2.5f),1);
                frame.Bar(body,.8f,new(s*.6f,0),new(s*1.5f,2),1);
            }
            else frame.Bar(body,0,new(0,0),new(s*1.5f,-2),.9f);
            wings[s<0 ? 0 : 1] = wing.Bake();
        }
        frame.Plate(body,1,2,new(-1.6f,0),new(0,1.4f),new(1.6f,0),new(0,-2));
        wings[2] = frame.Bake();
        return wings;
    }

    private void PopulateTraffic(Biome zone)
    {
        _trafficZone = zone;
        var region = MissionRoute.Regions[(int)zone];
        var hull = new Color(region.Sky).Darkened(.39f);
        var light = hull.Lerp(new Color(region.Accent),.61f);
        bool school = zone==Biome.Underwater;
        var wildlife = school || IsFlock(zone) ? Wildlife(zone,hull,light) : null;
        for (int i=0;i<_groups.Length;i++)
        {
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
                var actor = new Node3D { Position = new(-dir*j*(school ? 15 : 21),Mathf.Sin(8*j+i)*8,j*.5f) };
                group.AddChild(actor);
                if (wildlife != null)
                {
                    actor.Name = school ? $"Fish{j}" : $"Flier{j}";
                    foreach (var mesh in wildlife) Fit(actor,mesh);
                }
                else BuildShuttle(actor,zone,dir,hull,light);
            }
        }
    }

    private void BuildShuttle(Node3D actor,Biome zone,int dir,Color hull,Color trim)
    {
        var body = new Scenery();
        var lamps = new Scenery();
        var steel = hull.Lightened(.17f);
        var glass = new Color("a9dcff");
        Vector3 P(float x,float y,float z=0) => new(x*dir,y,z);
        if (zone == Biome.Industrial)
        {
            actor.Name = "CargoTug";
            body.Part(P(0,0),new(54,6,12),hull);
            body.Part(P(18,5),new(15,9,10),steel);
            body.Part(P(25,3),new(5,9,8),hull,-dir*.4f);
            lamps.Lamp(P(21,6,6),8,2,new("ffc286"));
            for (int k=-1;k<=1;k++)
            {
                body.Part(P(k*14,-7),new(13,11,11),k==0 ? trim.Darkened(.42f) : steel);
                for (int s=-1;s<=1;s+=2)
                    body.Part(P(k*14+s*4,-7,6),new(2,11,1),hull);
                body.Part(P(k*14,-6,6),new(5,3,1),hull);
                body.Part(P(k*14,-6,7),new(3,1,1),trim);
                body.Part(P(k*14,-12,6),new(11,2,2),hull);
            }
            body.Part(P(-20,6),new(5,10,5),steel,.42f*dir);
            body.Part(P(-4,4),new(22,3,8),steel);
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
            body.Part(P(-9,-7),new(27,4,9),steel);
            body.Part(P(-2,-2,6),new(40,1.5f,2),trim);
            for (int j=-1;j<=1;j++) body.Part(P(-10+j*7,-7,5),new(4,2,2),hull);
            for (int i=0;i<7;i++) lamps.Lamp(P(-16+i*6,2,7),3,2,glass);
            lamps.Lamp(P(23,3,6),6,3,new("ffca8c"),-.22f*dir);
        }
        else
        {
            actor.Name = "CitySkimmer";
            body.Part(default,new(45,5,9),hull);
            body.Part(P(7,3),new(16,6,8),steel,-dir*.14f);
            body.Part(P(19,0),new(14,4,8),steel,-dir*.17f);
            body.Part(P(-17,5),new(5,11,5),hull,.63f*dir);
            body.Part(P(-20,9,3),new(4,1.5f,2),trim);
            body.Part(P(-4,-4),new(18,3,6),steel,.12f*dir);
            lamps.Lamp(P(8,4,5),10,2,glass,-dir*.14f);
            lamps.Lamp(P(-5,-1,6),21,1.5f,new("ef8fd2"));
        }
        int rear = zone == Biome.City ? -21 : -25;
        body.Part(P(rear,0),new(8,8,13),steel);
        body.Part(P(rear+1,0,7),new(5,5,2),hull,.785f);
        body.Part(P(rear+1,0,8),new(3,3,2),trim,.785f);
        body.Part(P(rear-4,0),new(2,10,11),hull);
        lamps.Lamp(P(rear-5,0,2),2.5f,6,glass);
        lamps.Lamp(P(rear-11,0,1),10,1.4f,new("619fcd"));
        body.Attach(actor,_armor,"Fuselage");
        AttachLights(lamps,actor);
    }
}
