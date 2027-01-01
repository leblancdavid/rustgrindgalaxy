using Godot;
using System.Collections.Generic;
using Beam = GrindRail.Surface;

public sealed partial class PlaceholderModels
{
    internal const float RailDepth = -5, CapWidth = 9;
    private static (Color Tint,FinishMap Map) GrindMaterial(Beam style,Color tint,bool sticky=false) => style switch
    {
        Beam.Timber => (new Color("aa6937").Lerp(tint,.16f),FinishMap.Timber),
        Beam.Vine => (new Color("548748").Lerp(tint,.29f),FinishMap.Bark),
        Beam.Spine => (new("d4b58f"),FinishMap.Reef),
        Beam.Geode => (sticky ? new("253443") : new("9074cb"),FinishMap.Crystal),
        Beam.IceShelf => (new("88bede"),FinishMap.Ice),
        Beam.Stone or Beam.Wall => (tint.Lerp(new Color("b8a393"),.42f),FinishMap.Masonry),
        Beam.Rope => (new("c6965f"),FinishMap.Braid),
        Beam.Pipe => (new("b36644"),FinishMap.Copper),
        _ => (new Color("708499").Lerp(tint,.29f),FinishMap.Rail)
    };

    private static ArrayMesh _links, _rope, _runningStrip;

    // The flat top remains the full nine pixels across. Roll only the lower
    // corners. Every point on the end section receives the same miter cut
    // as its counterpart on the adjoining span, including on a moving line.
    private static ArrayMesh RunningStrip()
    {
        using var mesh = new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);
        Vector2[] section = [
            new(.5f,.5f),new(-.2f,.5f),new(-.36f,.48f),new(-.46f,.425f),new(-.5f,.35f),
            new(-.5f,-.35f),new(-.46f,-.425f),new(-.36f,-.48f),new(-.2f,-.5f),new(.5f,-.5f)
        ];
        Vector3 Point(int i,int side) => new(.5f*side,section[i].X,section[i].Y);
        for (int i=0;i<section.Length;i++)
        {
            int j = (i+1)%section.Length;
            for (int s=-1;s<=1;s+=2)
            {
                mesh.SetNormal(Vector3.Right*s);
                mesh.AddVertex(Vector3.Right*(.5f*s));
                mesh.AddVertex(Point(s==1 ? j : i,s));
                mesh.AddVertex(Point(s==1 ? i : j,s));
            }
            var n = (section[j]-section[i]).Orthogonal().Normalized();
            mesh.SetNormal(new(0,n.X,n.Y));
            mesh.AddVertex(Point(i,-1)); mesh.AddVertex(Point(i,1)); mesh.AddVertex(Point(j,1));
            mesh.AddVertex(Point(i,-1)); mesh.AddVertex(Point(j,1)); mesh.AddVertex(Point(j,-1));
        }
        mesh.Index();
        return mesh.Commit();
    }

    // Two copies of the same tile can put a rail at identical local
    // coordinates. Include its place on the route in the detail seed.
    private static System.Random RailRandom(GrindRail rail,Beam style,float distance)
    {
        var site = rail.Position;
        if (rail.GetParent() is LevelTile tile) site += tile.Position;
        return SiteRandom(new(site.X,site.Y,distance),(int)style);
    }

    // One repeat along local X: two interlocked oval eyes or one full
    // twist of three strands. Round the repeat count, never cut a link.
    private static ArrayMesh Winding(bool chain)
    {
        using var mesh = new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);
        const int sides = 10;
        const int half = 10;
        int steps = chain ? 2*half : 22;
        for (int n=0;n<(chain ? 2 : 3);n++)
        {
            float value = chain ? 1-.27f*n : 1-.13f*n;
            mesh.SetColor(new(value,value,value));
            void Point(int i,int j)
            {
                float angle = j%sides*Mathf.Tau/sides;
                float c = Mathf.Cos(angle), s = Mathf.Sin(angle);
                if (chain)
                {
                    int row = i%steps;
                    float bend = Mathf.Pi*((float)(row%half)/(half-1)+(row<half ? -.5f : .5f));
                    float radius = .357f+.128f*c;
                    var v = new Vector3((row<half ? .326f : -.326f)+radius*Mathf.Cos(bend),
                        radius*Mathf.Sin(bend),.128f*s).Rotated(Vector3.Right,.09f-n*Mathf.Pi/2);
                    v.X = (n-.5f)*.5f+v.X*.48f;
                    mesh.AddVertex(v);
                }
                else
                {
                    float turn = Mathf.Tau*((float)(i%steps)/steps+n/3f);
                    mesh.AddVertex(new((float)i/steps-.5f,.245f*Mathf.Cos(turn)+.248f*c,
                        .245f*Mathf.Sin(turn)-.248f*s));
                }
            }
            for (int i=0;i<steps;i++)
            for (int j=0;j<sides;j++)
            {
                Point(i,j); Point(i,j+1); Point(i+1,j+1);
                Point(i,j); Point(i+1,j+1); Point(i+1,j);
            }
        }
        mesh.GenerateNormals();
        mesh.Index();
        return mesh.Commit();
    }

    private static void WoundRail(Node3D root,Scenery parts,GrindRail rail,Beam style,Color color,FinishMap finish)
    {
        bool chain = style==Beam.Chain, vine = style==Beam.Vine;
        float inset = chain ? Mathf.Min(5,rail.Width*.12f) : 0;
        float start = rail.PrevRail==null ? inset : 0;
        float end = rail.NextRail==null ? inset : 0;
        float length = rail.Width-start-end;
        int repeats = Mathf.Max(1,Mathf.RoundToInt(length/(chain ? 24 : vine ? 43 : 31)));
        float pitch = length/repeats;
        float diameter = chain ? 11.5f : vine ? 8.5f : 8;
        var winding = new Scenery(finish:finish);
        for (int i=0;i<repeats;i++)
        {
            float x = start-rail.Width*.5f+pitch*(i+.5f);
            winding.Part(new(x,chain ? -8 : -6.9f,0),new(pitch,diameter,diameter),color);
        }
        winding.Attach(root,chain ? _links ??= Winding(true) : _rope ??= Winding(false),
            chain ? "ForgedLinks" : "TwistedStrands",castShadow:true);
        if (chain) return;
        // Cover the cut at a bend. The ferrule belongs to the incoming piece.
        if (rail.NextRail!=null)
            parts.Part(new(rail.Width*.5f,-7,0),new(5,8,9),color.Darkened(.17f),finish:finish);
        var rng = RailRandom(rail,style,rail.Width);
        for (float x=22-rail.Width/2;x<rail.Width/2-14;x+=rng.Next(54,94))
        {
            float lean = rng.NextSingle()-.5f;
            var tip = new Vector3(x+lean*14,-rng.Next(19,38),2);
            var stem = new Vector3(x,-8,2);
            parts.Branch(stem,tip,vine ? 2.4f : 1.7f,color,finish);
            if (vine)
            {
                int leaves = rng.Next(2,5);
                for (int i=0;i<leaves;i++)
                {
                    float a = (i%2==0 ? -1 : 1)*(.66f+rng.NextSingle()*.68f);
                    var node = stem.Lerp(tip,(i+1f)/leaves);
                    parts.Leaves.Part(node+new Vector3(Mathf.Sin(a)*5,-Mathf.Cos(a)*5,1),
                        new(7,rng.Next(12,20),5),color.Lightened(rng.NextSingle()*.28f),Mathf.Pi+a);
                }
            }
            else
            {
                for (int j=-1;j<=1;j++)
                    parts.Part(new(x+j*2.4f,-7,0),new(2.2f,9,10),j==0 ? Steel : Ink,.17f);
                parts.Part(tip,new(6,7,6),ArmorDetails.Brass,.3f*lean,finish:FinishMap.Copper);
                parts.Part(tip+Vector3.Down,new(4,2,7),Ink);
            }
        }
    }

    private void RailCap(Node3D root,GrindRail rail,float offset)
    {
        _railCap ??= SurfaceMaps.Bind(new ShaderMaterial {
            Shader = GD.Load<Shader>("res://scripts/world/RailCap.gdshader")
        },FinishMap.Rail);
        float height = rail.IsWorn ? 5.7f : rail.IsSticky ? 7 : rail.Mineral.HasValue ? 5.5f : 3.5f;
        float Slope(GrindRail other) => other == null ? 0 : Mathf.Tan((other.GlobalRotation-rail.GlobalRotation)*.5f);
        var miter = new Vector2(Slope(rail.PrevRail),Slope(rail.NextRail));
        var cap = new MeshInstance3D {
            Name = "GrindEdge", Mesh = _runningStrip ??= RunningStrip(), MaterialOverride = _railCap, Layers = 1 | TrackLayer,
            Position = Vector3.Down*(height*.5f), Scale = new(rail.Width,height,CapWidth),
            ExtraCullMargin = height*Mathf.Max(Mathf.Abs(miter.X),Mathf.Abs(miter.Y))
        };
        root.AddChild(cap);
        cap.SetInstanceShaderParameter("worn",rail.IsWorn);
        cap.SetInstanceShaderParameter("sticky",rail.IsSticky);
        cap.SetInstanceShaderParameter("miter",miter);
        cap.SetInstanceShaderParameter("section",new Vector4(offset,(int)FinishMap.Rail,
            rail.PrevRail == null ? 1 : 0,rail.NextRail == null ? 1 : 0));
        // Keep local wood, rope, stone and crystal supports below a steel running strip.
        var steel = (rail.IsSticky ? new Color("10131b") : new Color("989ca1")).SrgbToLinear();
        cap.SetInstanceShaderParameter("substrate",new Vector3(steel.R,steel.G,steel.B));
        if (rail.Mineral is { } mineral)
        {
            var glow = GrindRail.Inlay(mineral).SrgbToLinear();
            cap.SetInstanceShaderParameter("inlay",new Vector3(glow.R,glow.G,glow.B));
        }
    }

    // Recessed plaques with a distinct silhouette for each effect. Their tops
    // stay below the contact surface, including on slopes and suspended spans.
    private static void MineralMarks(Scenery parts,GrindRail rail,float offset,MineralType mineral)
    {
        var tint = GrindRail.Inlay(mineral);
        float start = Mathf.PosMod(26-offset,52);
        for (float at=start;at<rail.Width-10;at+=52)
        {
            if (at<10) continue;
            float x = at-rail.Width*.5f;
            parts.Part(new(x,-8.5f,6),new(19,11,6),Ink,finish:FinishMap.Carbon);
            void Mark(float dx,float dy,float w,float h,float angle=0) =>
                parts.Part(new(x+dx,-8.5f+dy,9.5f),new(w,h,2),tint,angle,lit:true);
            switch (mineral)
            {
                case MineralType.Cinder:
                    for (int i=-1;i<=1;i++) Mark(i*5,0,2.7f,i==0 ? 9 : 6,-.27f);
                    break;
                case MineralType.Verdant:
                    Mark(0,0,10,3);
                    Mark(0,0,3,9);
                    break;
                case MineralType.Azure:
                    for (int i=0;i<3;i++) Mark(0,0,2,10,Mathf.Pi*i/3);
                    break;
                case MineralType.Solar:
                    for (int i=-1;i<=1;i+=2)
                    {
                        Mark(i*3.5f,1.8f,6.3f,2.2f,-.65f);
                        Mark(i*3.5f,-1.8f,6.3f,2.2f,.65f);
                    }
                    break;
                case MineralType.Lumen:
                    Mark(0,0,6.8f,6.8f,Mathf.Pi/4);
                    parts.Part(new(x,-8.5f,10.6f),new(3,3,1),Ink,Mathf.Pi/4);
                    break;
            }
        }
    }

    // Long sections have square ends. Put bevels on the short pieces only,
    // or the chamfer would grow to several meters on a long straight.
    private void BuildGrindProfile(Node3D root,Scenery parts,GrindRail rail,Beam style,Color tint,float offset)
    {
        var (face,map) = GrindMaterial(style,tint,rail.IsSticky);
        RailCap(root,rail,offset);
        float w = rail.Width, left = -w*.5f, right = w*.5f;
        var core = new Scenery();
        var round = new Scenery();
        var dark = face.Darkened(.49f);
        var bright = face.Lerp(Ice,.44f);
        var brass = ArmorDetails.Brass;
        var rng = RailRandom(rail,style,offset);
        if (rail.IsSticky)
        {
            // Paired white clamps make the magnetic lip legible without color.
            for (float x=left+16;x<right-5;x+=52)
                for (int i=-1;i<=1;i+=2)
                    parts.Part(new(x+i*3,-5,0),new(2,8,14),Ice,.18f,lit:true);
            if (rail.CourseLine>0)
            {
                for (float x=left+20; x<right-14; x+=62)
                {
                    parts.Part(new(x,-14,0),new(30,10,12),Ink,finish:FinishMap.Radiator);
                    for (int j=-2;j<=2;j++)
                        parts.Part(new(x+5*j,-15,0),new(2.8f,9,14),GrindRail.StickyTint,lit:true);
                    parts.Part(new(x,-20,0),new(24,2,10),Cyan,lit:true);
                }
            }
        }
        else if (rail.Mineral is { } mineral) MineralMarks(parts,rail,offset,mineral);
        if (rail.NextRail==null && rail.Landing!=null)
            for (int j=0;j<4;j++)
                parts.Part(new(right-(j+.5f)*RailCourse.JumpDistance/4,-4,0),new(9,6,16),Gold,lit:true);
        void Run(float y,float z,float height,float depth,Color color,FinishMap finish) =>
            core.Part(new(0,y,z),new(w,height,depth),color,finish:finish);
        void Tube(float x,float y,float z,float length,float diameter,Color color,FinishMap finish) =>
            round.Part(new(x,y,z),new(diameter,length,diameter),color,Mathf.Pi*.5f,finish:finish);
        void Pin(float x,float y,float reach,float size) =>
            parts.Part(new(x,y,0),new(size,size,2*reach),ArmorDetails.Alloy,.785f);

        switch (style)
        {
            case Beam.Wall: case Beam.Ledge: case Beam.IceShelf:
                BuildGrindDetails(parts,core,w,style,tint,rng);
                break;
            case Beam.Girder:
                Run(-6,0,7,4,dark,FinishMap.Grate);
                Run(-10,0,2.6f,10,face,FinishMap.Rail);
                Run(-8,0,1.3f,5.5f,brass,FinishMap.Copper);
                int plates = Mathf.Max(1,Mathf.RoundToInt(w/46));
                for (int i=0;i<plates && w>26;i++)
                {
                    float x = left+(i+.5f)*w/plates;
                    float dir = i%2==0 ? 1 : -1;
                    parts.Part(new(x,-6.8f,0),new(11,7,9),Steel,.09f*dir,finish:FinishMap.Armor);
                    for (int s=-1;s<=1;s+=2)
                        Pin(x+3*s,-6.8f,5,2.1f);
                }
                break;
            case Beam.Truss:
                Run(-15,0,3,8,face,FinishMap.Rail);
                Run(-16,0,1.4f,9,brass,FinishMap.Copper);
                int bays = Mathf.Max(1,Mathf.RoundToInt(w/30));
                float bay = w/bays;
                for (int i=0;i<bays;i++)
                {
                    float x = left+(i+.5f)*bay;
                    for (int s=-1;s<=1;s+=2)
                        parts.Branch(new(x+s*(bay*.5f-1.5f),-4,0),new(x,-14,0),3.2f,bright,FinishMap.Alloy);
                    parts.Part(new(x,-13,0),new(8,7,9.5f),dark,.785f);
                    Pin(x,-13,5,2.6f);
                    if (i>0)
                    {
                        parts.Part(new(x-bay*.5f,-5,0),new(9,5,7),face);
                        Pin(x-bay*.5f,-5,4,2.1f);
                    }
                }
                break;
            case Beam.Pipe:
                Tube(0,-7,0,w,9.5f,face,map);
                Tube(0,-11,0,w,3.2f,Steel,FinishMap.Alloy);
                for (float x=left+26; x<right-14; x+=64)
                {
                    Tube(x,-8,0,10,12,Ink,FinishMap.Carbon);
                    for (int s=-1;s<=1;s+=2)
                        Tube(x+4*s,-8,0,2,12.5f,bright,FinishMap.Alloy);
                    parts.Part(new(x,-8,0),new(6,8,13),brass,finish:FinishMap.Copper);
                    Pin(x,-8,7,2.8f);
                    if (x+34>=right || rng.Next(3)==0) continue;
                    // Short drain cock with a through pin in the handle.
                    round.Part(new(x+19,-13,0),new(5,10,5),face,finish:map);
                    parts.Part(new(x+19,-14,0),new(9,3,7),Steel);
                    parts.Part(new(x+19,-17,0),new(11,2.5f,7),brass,.14f,finish:map);
                    Pin(x+19,-17,4,2);
                }
                break;
            case Beam.Cable:
                Tube(0,-4,0,w,4.5f,Ink,FinishMap.Carbon);
                Tube(0,-10,0,w,2.7f,brass,FinishMap.Copper);
                Tube(0,-7,1,w,1.8f,face,FinishMap.Braid);
                for (float x=left+17; x<right-7; x+=31)
                {
                    parts.Part(new(x,-7,0),new(5,10,7),face,.24f);
                    parts.Part(new(x,-7,0),new(3,5,9),Ice,.24f);
                    Pin(x,-7,5,1.7f);
                    parts.Part(new(x+1,-11,0),new(7,3,6),Steel);
                }
                break;
            case Beam.Chain: case Beam.Rope: case Beam.Vine:
                WoundRail(root,parts,rail,style,style==Beam.Chain ? bright : face,map);
                break;
            case Beam.Stone:
                Run(-8,0,10,9,dark,map);
                int stones = Mathf.Max(1,Mathf.RoundToInt(w/37));
                for (int i=0;i<stones;i++)
                {
                    float x = left+(i+.5f)*w/stones;
                    float h = 11+2*Mathf.Sin(x);
                    parts.Part(new(x,-3-h/2,0),new(w/stones-.7f,h,13),face.Lerp(tint,.33f*(i%3)),
                        finish:i%3==0 ? FinishMap.Inlay : map);
                }
                break;
            case Beam.Neon:
                Run(-7,0,9,9,Ink,FinishMap.Carbon);
                Run(-10,0,2,12,face,FinishMap.Rail);
                bool sky = rail.GetParent() is LevelTile tile && tile.Wall?.Rail == rail;
                Box(root,new(0,-6,0),new(w,sky ? 2.7f : 1.55f,10),sky ? WallLight : Cyan);
                for (float x=left+15; x<right-8; x+=37)
                {
                    parts.Part(new(x,-7,0),new(12,8,13),bright,.1f,finish:FinishMap.Enamel,striped:!rail.IsWorn);
                    for (int s=-1;s<=1;s+=2)
                        parts.Part(new(x+s*6,-8,0),new(2,7,12),Steel,.1f);
                }
                break;
            case Beam.Induction:
                Tube(0,-7,0,w,7,Ink,FinishMap.Carbon);
                Box(root,new(0,-7,0),new(w,2.5f,7.8f),Cyan);
                for (float x=left+18; x<right-11; x+=39)
                {
                    Tube(x,-8,0,18,11,dark,FinishMap.Carbon);
                    for (int j=-2;j<=2;j++)
                        Tube(x+j*3.4f,-8,0,2,12-j*j*.68f,brass,FinishMap.Copper);
                    parts.Part(new(x,-14,0),new(22,3,10),Steel,finish:FinishMap.Armor);
                    parts.Part(new(x,-14,0),new(11,1.6f,11),Ice);
                }
                break;
            case Beam.Timber:
                Tube(0,-8,0,w,11.6f,face,map);
                for (float x=left+18; x<right-9; x+=rng.Next(19,42))
                {
                    if (rng.Next(4)!=0) continue;
                    float knot = rng.Next(4,9), slope = rng.NextSingle()*.64f-.32f;
                    parts.Part(new(x,-8,0),new(knot,4.2f,12.3f),dark,slope,finish:FinishMap.Bark);
                    parts.Part(new(x,-8,0),new(knot*.68f,2.4f,13),face,slope,finish:map);
                }
                for (float x=left+30; x<right-22; x+=rng.Next(57,95))
                {
                    Tube(x,-8,0,10,12.6f,dark,FinishMap.Bark);
                    for (int j=-1;j<=1;j++)
                        Tube(x+3*j,-8,0,2.7f,13.8f,new("e6b479"),FinishMap.Braid);
                    float side = rng.Next(2)*2-1;
                    var twig = new Vector3(x+side*rng.Next(10,17),-rng.Next(15,21),2);
                    parts.Branch(new(x+side*6,-9,1),twig,3.5f,face);
                    parts.Leaves.Part(twig+Vector3.Right*side*4,new(6,13,5),new("93b64b"),-side*1.32f);
                    parts.Leaves.Part(twig+Vector3.Down*4,new(5,12,5),new("588949"),Mathf.Pi+side*.44f);
                }
                break;
            case Beam.Geode:
                Run(-6,0,7,9,dark,FinishMap.Basalt);
                for (float x=left+9; x<right-6; x+=rng.Next(8,16))
                {
                    float h = rng.Next(7,25);
                    float tilt = rng.NextSingle()*1.16f-.58f;
                    var axis = new Vector3(Mathf.Sin(tilt),-Mathf.Cos(tilt),0);
                    var site = new Vector3(x,-6,0);
                    parts.Shards.Part(site+axis*h*.46f,new(rng.Next(8,16),h,10),face.Lerp(rail.IsSticky ? Steel : Cyan,rng.NextSingle()*.59f),
                        Mathf.Pi+tilt,yaw:x);
                    if (rng.Next(3)!=0)
                        parts.Shards.Part(new(x+3,-10,4),new(6,h*.59f,6),bright,Mathf.Pi+tilt-.42f);
                    parts.Rocks.Part(new(x,-7,3),new(17,6,9),dark,tilt*.17f,finish:FinishMap.Basalt,yaw:x);
                }
                break;
            case Beam.Spine:
                Tube(0,-7,0,w,7,dark,FinishMap.Reef);
                for (float x=left+10; x<right-8; x+=rng.Next(12,18))
                {
                    float h = rng.Next(7,19);
                    float angle = .16f+.27f*Mathf.Sin((offset+x-left)*.065f);
                    parts.Rocks.Part(new(x,-8,0),new(15,11,14),face,angle,finish:map,yaw:x);
                    parts.Part(new(x,-8,0),new(8,7,14.5f),dark,angle,finish:FinishMap.Scales);
                    parts.Part(new(x,-7,0),new(4,2.6f,15.5f),bright,angle);
                    var joint = new Vector3(x,-10,1);
                    var elbow = joint+new Vector3(-h*.32f,-h*.44f,0);
                    parts.Branch(joint,elbow,5,face,map);
                    parts.Shards.Part(elbow+new Vector3(0,-h*.24f,1),new(5,h*.83f,6),bright,Mathf.Pi+.07f,finish:map);
                }
                break;
        }
        core.Attach(root,_box,"RailWeb",castShadow:true);
        for (int s=-1;s<=1;s+=2)
        {
            if (w<20 || (s<0 ? rail.PrevRail : rail.NextRail) != null) continue;
            float x = s*(right-6);
            if (style is Beam.Vine or Beam.Rope or Beam.Timber)
            {
                var wrap = style==Beam.Vine ? new Color("92b351") : new Color("e1ac6a");
                Tube(x,-8,0,11,12,dark,map);
                for (int i=-1;i<=1;i++)
                    Tube(x+i*3.2f,-8,0,2.6f,12.8f,wrap,FinishMap.Braid);
                continue;
            }
            if (style is Beam.Stone or Beam.Wall or Beam.IceShelf or Beam.Geode or Beam.Spine)
            {
                bool carved = style is Beam.Stone or Beam.Wall;
                parts.Part(new(x,-9,0),new(12,11,18),dark,finish:carved ? FinishMap.Inlay : map);
                parts.Part(new(x,-9,0),new(7.4f,7.4f,20),carved ? brass : bright,.785f,finish:map);
                parts.Part(new(x,-9,0),new(3.9f,3.9f,21),face,.785f,finish:map);
                continue;
            }
            if (style is Beam.Pipe or Beam.Induction or Beam.Cable)
            {
                Tube(x,-8,0,12,12,Ink,FinishMap.Carbon);
                for (int j=-1;j<=1;j+=2) Tube(x+j*4,-8,0,2.5f,13,bright,FinishMap.Alloy);
                parts.Part(new(x,-8,0),new(5,7,14),style==Beam.Pipe ? brass : Cyan,finish:FinishMap.Enamel);
                continue;
            }
            parts.Part(new(x,-8,0),new(12,8,17),Ink,finish:FinishMap.Carbon);
            parts.Part(new(x,-8,0),new(8,5,18),style is Beam.Neon or Beam.Ledge ? Cyan : brass,finish:FinishMap.Copper);
            Pin(x,-8,9.6f,3);
        }
        round.Attach(root,Collar,"Conduit",castShadow:true);
    }

    // Use the same foot positions when laying out wildlife behind the posts.
    // The full 13 px upright sits below the descending edge of a pitched rail.
    private static IEnumerable<(float FootX,Vector2 Center,float Length)> RailPosts(LevelTile tile,GrindRail rail)
    {
        if (rail.Suspended && rail.PrevRail!=null && rail.NextRail!=null) yield break;
        float angle = rail.Angle;
        float inset = 1+6.5f*Mathf.Abs(Mathf.Tan(angle));
        for (float x=24;x<rail.Width;x+=120)
        {
            var p = tile.ToLocal(rail.StartPoint.Lerp(rail.EndPoint,x/rail.Width));
            float floor = tile.GetGroundYAt(p.X);
            if (floor == -1) continue;
            float length = floor-p.Y-inset;
            if (length<=0) continue;
            var center = new Vector2(x-rail.Width/2,0)+new Vector2(0,-length/2-inset).Rotated(angle);
            yield return (p.X,center,length);
        }
    }

    private static void SteelRailMount(Scenery posts,Vector2 center,float length,float angle)
    {
        // Work up from the deck in the same upright frame as RailPosts.
        Vector3 At(float x,float y) => new Vector3(center.X,center.Y,-3)
            + new Vector3(x,y-length*.5f,0).Rotated(Vector3.Back,angle);
        posts.Part(At(0,length*.5f),new(5,length,5),Steel,angle);
        if (length<=17) return;
        posts.Part(At(0,2),new(18,6,10),Ink,angle,finish:FinishMap.Bulkhead);
        posts.Part(At(0,7),new(11,7,8),Steel,angle,finish:FinishMap.Panel);
        posts.Part(At(0,7),new(4,3,10),ArmorDetails.Alloy,angle);
        if (length<26) return;
        posts.Part(At(0,length-10),new(22,6,8),Ink,angle,finish:FinishMap.Grate);
        posts.Part(At(0,length-14),new(11,5,9),Steel,angle);
        if (length<39) return;
        // Drop the fork below the bottom chord so it reads through the truss.
        for (int s=-1;s<=1;s+=2)
            posts.Branch(At(0,length-25),At(s*10,length-12),4,ArmorDetails.Alloy,FinishMap.Alloy);
        posts.Part(At(0,length-24),new(10,6,10),Ink,angle);
        posts.Part(At(0,length-24),new(5,3,11),ArmorDetails.Brass,angle,finish:FinishMap.Copper);
    }

    private static bool NaturalRailMount(Scenery posts,Vector2 center,GrindRail rail,float length,float angle)
    {
        var style = rail.RenderedFinish;
        bool wood = style is Beam.Vine or Beam.Timber;
        if (!wood && style is not (Beam.Spine or Beam.Geode or Beam.Stone or Beam.IceShelf or Beam.Wall)) return false;
        var (color,map) = GrindMaterial(style,new Color("7d6955"),rail.IsSticky);
        Vector3 At(float x,float h) => new Vector3(center.X,center.Y,-6) + new Vector3(x,h-length*.5f,0).Rotated(Vector3.Back,angle);
        posts.Part(At(0,length*.5f),new(wood ? 8 : 13,length,9),color.Darkened(.28f),angle,finish:map);
        if (length<24) return true;
        for (int s=-1;s<=1;s+=2)
        {
            posts.Branch(At(0,length-18),At(s*10,length-8),4,color,map);
            if (wood) posts.Branch(At(0,13),At(s*8,2),4,color);
            else posts.Rocks.Part(At(s*5,4),new(14,16,12),color,.21f*s,finish:map);
        }
        posts.Part(At(0,length-10),new(15,4,13),color.Lightened(.22f),angle,finish:map);
        if (wood)
            posts.Part(At(0,length-14),new(10,4,11),ArmorDetails.Brass,angle,finish:FinishMap.Braid);
        else for (float h=16;h<length-13;h+=23)
            posts.Part(At(0,h),new(15,4,11),color,angle,finish:map);
        return true;
    }

    private void BuildRailDebris(Node3D root,Beam style,float width)
    {
        // A fallen piece keeps its finish but can no longer catch the board.
        var (tint,map) = GrindMaterial(style,Steel);
        if (style is Beam.Pipe or Beam.Timber or Beam.Rope or Beam.Vine)
            Cowl(root,new(0,-4,0),new(9,width,9),tint,Mathf.Pi*.5f,map,Collar);
        else
            Cowl(root,new(0,-4,0),new(width,9,8),tint,finish:map,
                profile:style is Beam.Geode or Beam.IceShelf ? Boulder : Casting);
    }
}
