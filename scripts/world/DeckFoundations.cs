using Godot;
using System;
using System.Linq;

public sealed partial class PlaceholderModels
{
    private void DressFoundations(Node3D view, LevelTile tile, Random rng)
    {
        var region = MissionRoute.Regions[(int)tile.Zone];
        var stone = new Color(region.Ground);
        var metal = stone.Lerp(Steel,.42f);
        var light = new Color(region.Accent);
        var supports = new Scenery();
        var framing = new Scenery();
        using var relief = new DeckRelief(tile.Position);

        if (tile.NaturalGround)
        {
            relief.Cliff(0, MissionRoute.Width, x =>
            {
                float y = tile.GetGroundYAt(x);
                return (y, y+400);
            }, tile.Zone, stone);
        }
        else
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

                if (tile.Zone is Biome.Industrial or Biome.Station or Biome.City)
                    MachineBays(framing,relief,tile.Position,left,right,Section,metal,light);
                else
                    relief.Cliff(left,right,Section,tile.Zone,stone);

                int count = Mathf.CeilToInt((right-left)/214);
                for (int i=0;i<count && right-left>=88;i++)
                {
                    float x = left+(i+.5f)*(right-left)/count;
                    var bed = Section(x);
                    float angle = Mathf.Atan2(Section(x-32).Bottom-Section(x+32).Bottom,64);
                    var mount = new Vector3(tile.Position.X+x,-tile.Position.Y-bed.Bottom,-10);
                    float height = body.Name == "UpperPlatform" ? tile.LeftGroundY-bed.Bottom : 420;
                    Column(supports,mount,angle,metal,light,rng.Next(3),height);
                }
            }
        }
        supports.Attach(view,_box,"CatwalkColumns");
        framing.Attach(view,_box,"BayFrames");
        relief.Attach(view,"FoundationRelief",Finish(tile.Zone));
    }

    private void BuildRim(Node3D view,LevelTile tile,bool stairs,Biome previous)
    {
        var region = MissionRoute.Regions[(int)tile.Zone];
        var body = new Color(region.Ground).Lerp(Steel,.35f);
        var trim = new Color(region.Accent);
        var hardware = new Scenery();
        using var rim = new DeckRelief(tile.Position);
        foreach (var s in tile.FloorSegments)
        {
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
                rim.Lip(a,b,body,stripe,stepped);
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
        var joints = hardware.Attach(view,_box,"DeckHardware");
        if (joints != null) joints.Layers |= TrackLayer;
        rim.Attach(view,"PlatformLip",Finish(tile.Zone,true),1 | TrackLayer);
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
            bool fan = height >= 94 && width>=112 && i%2 == 0;
            float equipmentY = top+41;
            Beam(At(a,l.Top+14,29),At(b,r.Top+14,29),9,dark);
            // Continuous lower service runs sit behind the projecting uprights.
            frame.Part(At(mid,bottom-5,26),new(width,10,12),dark);
            frame.Part(At(mid,bottom-9,32),new(width,3,5),steel);
            for (float y=bottom-22;y>top+5;y-=64)
            {
                if (fan && Mathf.Abs(y-equipmentY)<41) continue;
                relief.Pipe(a,b,y,30,6,body.Lightened(.09f));
                relief.Pipe(a,a+15,y,30,8,dark);
                relief.Pipe(b-15,b,y,30,8,dark);
                relief.Pipe(a+15,a+19,y,30,7,trim.Lerp(body,.4f));
            }
            foreach (float x in new[]{a+5,b-5})
            {
                float cap = section(x).Top+12;
                float h = bottom-cap;
                frame.Part(At(x,cap+h/2,31),new(10,h,19),dark);
                frame.Part(At(x,cap+h/2,41),new(7,h,4),body);
                frame.Part(At(x,cap+7,40),new(12,12,9),steel);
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
            if (height<69) continue;
            // A deep louvered air intake with an overhanging hood and a lit underside.
            float w = width*.42f;
            frame.Part(At(mid,top+19,26),new(w+8,42,9),dark);
            frame.Part(At(mid,top+1,33),new(w+15,6,21),body);
            frame.Part(At(mid,top+5,37),new(w-8,2,4),trim);
            for (int k=0;k<4;k++)
                frame.Part(At(mid,top+12+k*7,34),new(w,3,11),steel);
        }
    }

    private static void Column(Scenery batch,Vector3 mount,float angle,Color body,Color trim,int kind,float height)
    {
        var dark = body.Darkened(.56f);
        void B(float x,float y,float z,float w,float h,float depth,Color c,float tilt=0) =>
            batch.Part(mount+new Vector3(x,-y,z),new(w,h,depth),c,tilt);
        B(0,2,0,78,10,27,dark,angle);
        B(0,8,0,51,9,23,body,angle);
        if (height < 100)
        {
            B(0,height/2,0,12,height,10,dark);
            B(0,height-3,0,28,6,15,body);
            return;
        }
        if (kind == 0) B(0,height/2,0,31,height,19,dark);
        for (int side=-1;side<=1;side+=2)
        {
            B(side*14,height/2,0,7,height,22,body);
            B(side*26,23,0,8,48,12,dark,-side*.64f);
            B(side*15,19,13,5,5,4,trim);
        }
        B(0,16,0,43,13,24,body);
        B(0,28,0,40,5,25,dark);
        if (kind == 0)
        {
            B(0,height/2,11,10,height-64,4,body.Darkened(.26f));
            B(0,56,14,3,32,3,trim);
        }
        else if (kind == 1)
        {
            for (int i=0;i<10;i++) B(0,49+i*38,0,5,48,9,dark,i%2==0 ? .64f : -.64f);
        }
        else
        {
            B(0,height/2,0,15,height,15,dark);
            B(0,height/2,8,6,height,3,body.Lightened(.12f));
        }
        for (int y=88;y<height;y+=90) B(0,y,0,42,9,25,dark);
    }
}
