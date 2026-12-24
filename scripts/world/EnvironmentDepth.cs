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
            var ridge = new Scenery(_foliage);
            // Stepped silhouettes hide the roots of each grove, including during jumps.
            const float width = MissionRoute.Width*RidgeSpeed/9;
            for (int i=0;i<9;i++)
            {
                float x = start*RidgeSpeed + (i+.5f)*width;
                float y = -145 + rng.Next(-25,32);
                var p = new Vector3(x,y,-112);
                ridge.Part(p+Vector3.Down*60,new(width+5,120,16),baseColor);
                ridge.Part(p+Vector3.Down*4,new(width+3,7,18),stone.Darkened(.45f));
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
                    Landmark(_ridge,ridge,form,origin,height*.01f,baseColor.Lerp(sky,.14f*j),accent.Lerp(sky,.33f));
                }
                ridge.Draw(pack.Edge,p+new Vector3(28,-6,10),.35f,baseColor,stone);
            }
            ridge.Attach(_ridge,_armor ??= ArmorMesh(),"Grove");

            var high = new Scenery();
            if (rng.Next(5) != 0)
                HighSpan(high,zone,new(start*OverheadSpeed+rng.Next(10,110),rng.Next(69,119),-198),
                    rng,sky.Lerp(stone,.41f),sky.Lerp(accent,.65f));
            high.Attach(_overhead,_box,"Span");

            // The nearest silhouettes skim the lower screen edge, below the playable lane.
            var front = new Scenery(_foliage);
            var dark = sky.Darkened(.62f);
            for (float x=70;x<MissionRoute.Width*FringeSpeed-65;x+=rng.Next(158,367))
            {
                var p = new Vector3(start*FringeSpeed+x,-191,119);
                front.Part(p+Vector3.Down*19,new(149,46,32),dark);
                front.Draw(pack.Scatter,p+Vector3.Left*37,.81f,dark,baseColor);
                front.Draw(pack.Edge,p+Vector3.Right*43,rng.Next(72,128)*.01f,dark,baseColor);
                if (rng.Next(3)==0) Landmark(_foreground,front,Signature(zone),p,.95f,dark,baseColor);
            }
            front.Attach(_foreground,_box,"Fringe");
        }
    }

    private static void HighSpan(Scenery batch, Biome zone, Vector3 p, Random rng, Color body, Color light)
    {
        // A cable, vine or chain. Draw each link between consecutive points on the sag curve.
        bool natural = zone is Biome.Jungle or Biome.Underwater or Biome.Caves;
        int sag = rng.Next(18,48);
        int span = rng.Next(226,371);
        Vector3 At(float t) => p + new Vector3(t*span,-4*sag*t*(1-t),0);
        foreach (int side in new[]{0,1})
        {
            var end = At(side);
            batch.Part(end+Vector3.Down*155,new(natural ? 18 : 7,330,12),body);
            batch.Part(end,new(32,7,16),body);
            batch.Part(end+Vector3.Up*9,new(5,6,5),light);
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
                batch.Part(mid+Vector3.Down*h/2,new(3,h,4),body);
                batch.Part(mid+Vector3.Down*h,new(6,10,5),light,.55f);
                if (zone == Biome.Jungle) batch.Part(mid+Vector3.Up*5,new(26,13,17),body,.22f);
            }
            else if (i%3 == 1)
            {
                batch.Part(mid+Vector3.Down*6,new(2,12,3),body);
                if (zone is Biome.Mountain or Biome.Industrial or Biome.City)
                {
                    batch.Part(mid+Vector3.Down*16,new(24,13,11),body);
                    batch.Part(mid+new Vector3(0,-14,6),new(19,4,2),light);
                }
                else batch.Part(mid+Vector3.Down*13,new(7,10,5),light,.18f);
            }
        }
    }

    private void MoveDepthLayers(Vector3 focus, float time, Biome zone)
    {
        _ridge.Position = new(focus.X*(1-RidgeSpeed),focus.Y,0);
        _overhead.Position = new(focus.X*(1-OverheadSpeed),focus.Y,0);
        _foreground.Position = new(focus.X*(1-FringeSpeed),focus.Y,0);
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
                if (zone == Biome.Underwater) actor.Rotation = new(0,.44f*Mathf.Sin(phase),0);
                else
                {
                    // Alternate short flapping bursts with a glide.
                    float flap = .18f+.65f*Mathf.Sin(phase)*Mathf.Max(0,Mathf.Sin(time*1.6f+i));
                    for (int side=-1;side<=1;side+=2)
                    {
                        var wing = actor.GetChild<Node3D>(side<0 ? 0 : 1);
                        wing.Rotation = new(0,0,side*flap);
                        wing.Position = new(side*3.5f*Mathf.Cos(flap),3.5f*Mathf.Sin(flap),0);
                    }
                }
            }
        }
    }

    private static bool IsFlock(Biome zone) => zone is Biome.Jungle or Biome.Hills or Biome.Mountain
        or Biome.Desert or Biome.Caves or Biome.Ruins;

    private void PopulateTraffic(Biome zone)
    {
        _trafficZone = zone;
        var region = MissionRoute.Regions[(int)zone];
        var hull = new Color(region.Sky).Darkened(.39f);
        var light = hull.Lerp(new Color(region.Accent),.61f);
        for (int i=0;i<_groups.Length;i++)
        {
            var group = _groups[i];
            foreach (var old in group.GetChildren())
            {
                group.RemoveChild(old);
                old.QueueFree();
            }
            int dir = i == 1 ? -1 : 1;
            bool school = zone == Biome.Underwater;
            int count = school ? 9 : IsFlock(zone) ? 5 : 1;
            for (int j=0;j<count;j++)
            {
                var actor = new Node3D { Position = new(-dir*j*12,Mathf.Sin(8*j+i)*6,0) };
                group.AddChild(actor);
                if (school)
                {
                    Box(actor,default,new(10,4,3),hull);
                    Box(actor,new(-dir*6,0,0),new(4,5,2),hull,.78f);
                    Box(actor,new(dir*3,0,2),new(1.4f,1.4f,1),light);
                }
                else if (IsFlock(zone))
                {
                    Box(actor,new(-3,0,0),new(7,1.6f,2),hull,-.46f);
                    Box(actor,new(3,0,0),new(7,1.6f,2),hull,.46f);
                    Box(actor,default,new(3,2,3),hull);
                }
                else
                {
                    BuildShuttle(actor,zone,dir,hull,light);
                    continue;
                }
                foreach (MeshInstance3D piece in actor.GetChildren())
                    piece.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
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
            }
            body.Part(P(-20,6),new(5,10,5),steel,.42f*dir);
            lamps.Lamp(P(-22,11,3),2,2,new("ff965b"));
        }
        else if (zone == Biome.Station)
        {
            actor.Name = "StationFerry";
            body.Part(default,new(50,12,12),hull);
            body.Part(P(0,6),new(37,3,10),steel);
            body.Part(P(24,0),new(8,11,9),steel,.42f*dir);
            body.Part(P(-9,-7),new(27,4,9),steel);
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
            lamps.Lamp(P(8,4,5),10,2,glass,-dir*.14f);
            lamps.Lamp(P(-5,-1,6),21,1.5f,new("ef8fd2"));
        }
        int rear = zone == Biome.City ? -21 : -25;
        body.Part(P(rear,0),new(8,8,13),steel);
        lamps.Lamp(P(rear-5,0,2),2.5f,6,glass);
        lamps.Lamp(P(rear-11,0,1),10,1.4f,new("619fcd"));
        body.Attach(actor,_armor,"Fuselage");
        AttachLights(lamps,actor);
    }
}
