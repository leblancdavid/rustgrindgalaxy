using Godot;
using System;

// One mesh per tile and material. Coordinates use the same downward Y as FloorSegment.
internal sealed partial class DeckRelief : IDisposable
{
    // Greater than the 570 px passage drop, 500 px respawn distance and half a view combined.
    internal const float FoundationDepth = 1440;
    private readonly SurfaceTool _mesh = new();
    private readonly Vector2 _origin;
    private bool _hasFaces;

    public DeckRelief(Vector2 origin)
    {
        _origin = origin;
        _mesh.Begin(Mesh.PrimitiveType.Triangles);
    }

    public void Dispose() => _mesh.Dispose();

    private void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
    {
        void Triangle(Vector3 p, Vector3 q, Vector3 r)
        {
            var normal = (r-p).Cross(q-p);
            if (normal.LengthSquared() < .0001f) return;
            _mesh.SetNormal(normal.Normalized());
            _mesh.AddVertex(p);
            _mesh.AddVertex(q);
            _mesh.AddVertex(r);
            _hasFaces = true;
        }
        _mesh.SetColor(color);
        Triangle(a,b,c);
        Triangle(c,d,a);
    }

    public void Attach(Node3D view, string name, Material finish, uint layers = 1, float z = 0)
    {
        if (!_hasFaces) return;
        _mesh.Index();
        var surface = _mesh.Commit();
        surface.ResourceName = name;
        view.AddChild(new MeshInstance3D
        {
            Name = name, Mesh = surface, Position = new(_origin.X,-_origin.Y,z),
            MaterialOverride = finish, Layers = layers
        });
    }

    public void Lip(Vector2 a,Vector2 b,Color body,Color trim,bool step,bool upper=false)
    {
        // Extrude the same section through every joint, even at a slope change.
        float z = -22, depth = -3;
        void Extrude(float outTo,float downTo,Color color)
        {
            Face(new(a.X,-a.Y-depth,z),new(b.X,-b.Y-depth,z),
                new(b.X,-b.Y-downTo,outTo),new(a.X,-a.Y-downTo,outTo),color);
            z = outTo;
            depth = downTo;
        }
        Extrude(-18,-3,body.Lightened(.22f));
        Extrude(-17,-.25f,body.Darkened(.35f));
        if (upper)
        {
            // Tuck the underside back toward its piers. At the 13° camera
            // angle a full-depth deck edge would cover the helmet below.
            Extrude(10,-.25f,body);
            Extrude(13,1,body.Lightened(.28f));
            Extrude(13,3.5f,trim);
            Extrude(11,4,body.Darkened(.6f));
            Extrude(11,6.5f,body);
            Extrude(-6,12,body.Darkened(.46f));
            return;
        }
        Extrude(18,-.25f,body);
        Extrude(21,-.25f,body.Darkened(.46f));
        Extrude(29,-.25f,body.Lightened(.18f));
        Extrude(33,1.5f,body.Lightened(.32f));
        Extrude(33,4,trim);
        Extrude(26,5,body.Darkened(.6f));
        Extrude(26,11,body.Darkened(.57f));
        Extrude(30,11,body);
        Extrude(30,13,body.Lightened(.06f));
        Extrude(26,step ? 16 : 15,body.Darkened(.28f));
        Extrude(21,step ? 16 : 15,body.Darkened(.62f));
    }

    public void Pipe(float start,float end,float y,float z,float radius,Color color)
    {
        Vector3 Point(float x, int k)
        {
            float angle = Mathf.Pi*k/8;
            return new(x,-y+radius*Mathf.Cos(angle),z+radius*Mathf.Sin(angle));
        }
        for (int i=-4;i<12;i++)
            Face(Point(start,i),Point(end,i),Point(end,i+1),Point(start,i+1),color);
    }

    public void Extractor(float x,float y,Color body,Color light)
    {
        Vector3 Point(int i,float radius,float z)
        {
            float angle = i*Mathf.Tau/24;
            return new(x+radius*Mathf.Cos(angle),-y+radius*Mathf.Sin(angle),z);
        }
        void Ring(float from,float z1,float to,float z2,Color color)
        {
            for (int i=0;i<24;i++)
                Face(Point(i,from,z1),Point(i,to,z2),Point(i+1,to,z2),Point(i+1,from,z1),color);
        }
        var dark = body.Darkened(.68f);
        Ring(33,22,33,38,dark);
        Ring(33,38,30,42,body.Lightened(.15f));
        Ring(30,42,26,42,body);
        Ring(26,42,25,26,dark);
        Ring(25,26,0,26,body.Darkened(.8f));
        for (int i=0;i<24;i+=3)
            Face(Point(i,24,30),Point(i-1,6,30),Point(i+1,6,31),Point(i+2,24,33),body);
        Ring(8,29,7,38,body);
        Ring(7,38,4,39,light);
        Ring(4,39,0,39,dark);
    }

    public void Cliff(float left,float right,Func<float,(float Top,float Bottom)> section,Biome zone,Color stone)
    {
        bool cut = zone == Biome.Ruins;
        float course = zone switch
        {
            Biome.Desert => 27, Biome.Mountain => 62, Biome.Ruins => 36,
            Biome.Caves => 52, _ => 42
        };
        int columns = Mathf.Max(1,Mathf.CeilToInt((right-left)/(cut ? 78 : 64)));
        for (int i=0;i<columns;i++)
        {
            float x0 = Mathf.Lerp(left,right,(float)i/columns);
            float x1 = i == columns-1 ? right : Mathf.Lerp(left,right,(i+1f)/columns);
            var l = section(x0);
            var r = section(x1);
            float thickness = Mathf.Max(l.Bottom-l.Top,r.Bottom-r.Top);
            if (thickness <= 19) continue;

            for (int row=0;row*course+9<thickness;row++)
            {
                // Adjacent blocks share a joint. The face projects past the joint on all
                // four sides, exposing the upper ledge and the sides of each fracture.
                Vector3 Joint(float x,(float Top,float Bottom) edge,int band)
                {
                    float worldX = x+_origin.X;
                    float shift = cut || band==0 || x==left || x==right ? 0 :
                        (x1-x0)*.26f*Mathf.Sin(worldX*.064f+band*2.2f);
                    if (shift != 0) edge = section(x+shift);
                    float warp = cut || band==0 ? 0 : course*(.22f*Mathf.Sin(worldX*.033f+band*2.1f)
                        +.13f*Mathf.Cos(worldX*.076f-band*.73f));
                    return new(x+shift,-Mathf.Min(edge.Bottom,edge.Top+14+band*course+warp),22.4f);
                }
                var a = Joint(x0,l,row);
                var b = Joint(x1,r,row);
                var c = Joint(x1,r,row+1);
                var d = Joint(x0,l,row+1);
                if (a.Y-d.Y<1 && b.Y-c.Y<1) continue;
                float phase = (_origin.X+x0)*.057f+row*3.7f;
                float shade = Mathf.Min(.56f,.14f+row*.048f+.08f*Mathf.Sin(phase));
                Color face = stone.Darkened(shade);
                Color cap = row==0 && zone is Biome.Hills or Biome.Jungle
                    ? stone.Lerp(new Color("93bc62"),.4f) : face.Lightened(.11f);
                var center = (a+b+c+d)*.25f;
                Vector3 Bevel(Vector3 point,float angle)
                {
                    float inset = cut ? .095f : .26f+.12f*Mathf.Cos(phase+angle);
                    float depth = cut ? 11 : 14+6*Mathf.Sin(phase+angle);
                    return point.Lerp(center,inset)+Vector3.Back*depth;
                }
                var tl = Bevel(a,0);
                var tr = Bevel(b,1.6f);
                var br = Bevel(c,3.1f);
                var bl = Bevel(d,4.7f);
                Face(a,b,tr,tl,cap);
                Face(b,c,br,tr,face.Darkened(.21f));
                Face(c,d,bl,br,face.Darkened(.45f));
                Face(d,a,tl,bl,face.Darkened(.09f));
                Face(tl,tr,br,bl,face);
            }
        }
    }
}
