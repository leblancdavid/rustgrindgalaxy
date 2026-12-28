using Godot;
using System.Collections.Generic;

public sealed partial class PlaceholderModels
{
    private StandardMaterial3D _ravineShade;

    // Where a cliff ends under a viaduct, let the foot of the cliff spread
    // beneath the first pier. Gaps within the ride profile have separate lips.
    public void BuildRockEdges(Node3D view,IReadOnlyList<LevelTile> tiles)
    {
        for (int i=0;i<tiles.Count;i++)
        {
            var tile = tiles[i];
            if (!RockBed(tile)) continue;
            if (tile.NaturalGround)
            {
                if (i>0 && !tiles[i-1].NaturalGround) Shoulder(tile,0,tile.LeftGroundY,-1);
                if (i+1<tiles.Count && !tiles[i+1].NaturalGround) Shoulder(tile,MissionRoute.Width,tile.RightGroundY,1);
            }
            if (i==0 || !RockBed(tiles[i-1])) Edge(tile,0,tile.LeftGroundY,-1);
            else if (tiles[i-1].Zone!=tile.Zone)
                Join(tiles[i-1].Zone,tile);
            if (i==tiles.Count-1 || !RockBed(tiles[i+1])) Edge(tile,MissionRoute.Width,tile.RightGroundY,1);
        }

        // Scatter rock across the two shoulders where a flat trail end
        // meets the grate. Keep the board's path clear down the center.
        void Shoulder(LevelTile tile,float x,float y,int side)
        {
            var stones = new Scenery();
            var origin = new Vector3(tile.Position.X+x,-tile.Position.Y-y,0);
            var map = RockFinish(tile.Zone);
            var color = new Color(MissionRoute.Regions[(int)tile.Zone].Ground);
            var rng = new System.Random(TileSeed(tile)^side*937);
            for (int j=-3;j<=3;j++)
            {
                float size = 1-.17f*Mathf.Abs(j);
                float offset = side*(j*8+rng.Next(-3,4));
                var rock = color.Lightened(.24f*rng.NextSingle());
                stones.Part(origin+new Vector3(offset,-1,-19),new Vector3(23,19,16)*size,rock,
                    rng.NextSingle()-.5f,finish:map,yaw:j);
                stones.Part(origin+new Vector3(offset,-10,25),new Vector3(29,24,22)*size,rock.Darkened(.16f),
                    rng.NextSingle()*.47f-.24f,finish:map,yaw:j+size);
            }
            stones.Attach(view,Boulder,"TrailShoulder",castShadow:true);
        }

        // Interleave the two rock types across a change of geology. Otherwise
        // the color boundary can reveal a vertical seam even on a solid bed.
        void Join(Biome previous,LevelTile tile)
        {
            var batch = new Scenery();
            var from = new Color(MissionRoute.Regions[(int)previous].Ground);
            var to = new Color(MissionRoute.Regions[(int)tile.Zone].Ground);
            var origin = new Vector3(tile.Position.X,-tile.Position.Y-tile.LeftGroundY,15);
            var rng = new System.Random(TileSeed(tile)^0x5345414d);
            for (float depth=41;depth<470;)
            {
                float height = Mathf.Min(103,35+depth*.31f);
                float offset = height*(rng.NextSingle()-.5f)*.62f;
                for (int j=-1;j<=1;j++)
                {
                    float x = offset+j*height*.74f;
                    var p = origin+new Vector3(x,-depth+j*height*.16f,rng.Next(-6,6));
                    float t = Mathf.Clamp(.5f+x/(height*2),0,1);
                    var tint = from.Lerp(to,t).Darkened(.12f+depth*.00083f);
                    var map = RockFinish(t>rng.NextSingle() ? tile.Zone : previous);
                    batch.Rocks.Part(p,new(height*1.51f,height,55),tint,rng.NextSingle()*.48f-.24f,
                        finish:map,yaw:rng.NextSingle()*1.1f-.55f);
                }
                depth += height*.65f;
            }
            batch.Attach(view,Casting,"RockJoin",castShadow:true);
        }

        void Edge(LevelTile tile,float x,float y,int side)
        {
            var batch = new Scenery();
            var origin = new Vector3(tile.Position.X+x,-tile.Position.Y-y,8);
            var stone = new Color(MissionRoute.Regions[(int)tile.Zone].Ground);
            var map = RockFinish(tile.Zone);
            var rng = new System.Random(TileSeed(tile)^side*271);
            for (float depth=41;depth<DeckRelief.FoundationDepth;)
            {
                float size = Mathf.Min(160,depth*.43f+22);
                float width = size*(1.4f+rng.NextSingle()*.42f);
                float reach = width*(.12f+rng.NextSingle()*.16f);
                var p = origin+new Vector3(side*reach,-depth,0);
                var tint = stone.Darkened(.18f+Mathf.Min(depth/1200,.55f));
                batch.Rocks.Part(p,new(width,size*1.21f,67),tint,.39f*side,
                    finish:map,yaw:rng.NextSingle()-.5f);
                if (depth<370)
                {
                    var lip = p+new Vector3(side*width*.19f,size*.17f,23);
                    batch.Rocks.Part(lip,new(width*.63f,size*.46f,47),stone,-.18f*side,
                        finish:map,yaw:depth);
                }
                depth += size*.57f;
            }
            batch.Attach(view,Casting,"CliffFoot");
        }
    }

    private void RavineShade(Node3D view,LevelTile tile,FloorSegment from,FloorSegment to)
    {
        // Fade the distant grove into shade as the camera drops below the lip.
        // Only the background is dimmed. The rider, rails and cliff faces stay lit.
        _ravineShade ??= new StandardMaterial3D {
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            VertexColorUseAsAlbedo = true
        };
        using var mesh = new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);
        void Corner(bool left,float depth,float opacity)
        {
            float x = left ? from.EndX-50 : to.StartX+50;
            float y = left ? from.EndY : to.StartY;
            mesh.SetColor(new(.017f,.031f,.078f,opacity));
            mesh.AddVertex(new(x,-y-depth,-32));
        }
        void Band(float top,float bottom,float start,float end)
        {
            Corner(true,top,start);
            Corner(false,top,start);
            Corner(false,bottom,end);
            Corner(false,bottom,end);
            Corner(true,bottom,end);
            Corner(true,top,start);
        }
        Band(7,156,0,.68f);
        Band(156,365,.68f,.86f);
        Band(365,DeckRelief.FoundationDepth,.86f,.95f);
        view.AddChild(new MeshInstance3D { Name = "RavineShade", Position = new(tile.Position.X,-tile.Position.Y,0),
            Mesh = mesh.Commit(), MaterialOverride = _ravineShade, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }

    private static int CliffEnd(FloorSegment[] floor,int first)
    {
        int last = first;
        while (last+1<floor.Length && floor[last].EndX==floor[last+1].StartX &&
            Mathf.IsEqualApprox(floor[last].EndY,floor[last+1].StartY)) last++;
        return last;
    }

    private void BuildRockBed(Node3D view, LevelTile tile, DeckRelief relief, Color stone)
    {
        // The upper bridge has its own slab and posts. The floor beneath it
        // runs straight through, even where GetGroundYAt reports the bridge.
        var floor = tile.FloorSegments;
        if (tile.HasNode("UpperPlatform"))
            floor = [new(0,MissionRoute.Width,tile.LeftGroundY,tile.RightGroundY)];
        var dressing = new Scenery(_foliage);
        if (MissionRoute.Deposit(tile.Zone).HasValue) CrystalPockets(dressing,tile,floor);
        var rng = new System.Random(TileSeed(tile)^0x524f434b);
        for (int first=0;first<floor.Length;)
        {
            int last = CliffEnd(floor,first);
            // A missing span exposes the full edge. At a drop, only erode the
            // portion above the lower floor so the two sides still meet.
            float left = first==0 ? 0 : floor[first-1].EndX<floor[first].StartX
                ? float.PositiveInfinity : floor[first-1].EndY-floor[first].StartY;
            float right = last==floor.Length-1 ? 0 : floor[last+1].StartX>floor[last].EndX
                ? float.PositiveInfinity : floor[last+1].StartY-floor[last].EndY;
            if (float.IsPositiveInfinity(right)) RavineShade(view,tile,floor[last],floor[last+1]);
            relief.Bed(floor,first,last,left,right,tile.Zone,stone,tile.NaturalGround,rng);

            // Embed clusters in the cliff face, clear of the riding surface,
            // open gaps and the trapdoor. Use a separate seed from the route.
            var finish = RockFinish(tile.Zone);
            float start = floor[first].StartX, end = floor[last].EndX;
            int segment = first;
            for (float x=start+rng.Next(54,103);x<end-54;x+=rng.Next(54,181))
            {
                while (x>floor[segment].EndX) segment++;
                var s = floor[segment];
                float grade = (s.StartY-s.EndY)/(s.EndX-s.StartX);
                float y = s.StartY-grade*(x-s.StartX);
                float angle = Mathf.Atan(grade);
                var axis = new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0);
                float size = .56f+rng.NextSingle()*.71f;
                float drop = rng.Next(30,161)+14*Mathf.Abs(grade);
                bool green = tile.Zone is Biome.Jungle or Biome.Hills or Biome.Wildwood;
                var cap = green ? stone.Lerp(new Color("aec854"),.54f)
                    : tile.Zone is Biome.Mountain or Biome.IceFjord ? Ice : stone.Lightened(.21f);
                // The shelf shares the cliff's grain and tapers back into it.
                // Only the loose scree and plants use separate instances.
                float ledge = rng.Next(46,73)*size;
                var bedrock = green ? stone.Lerp(new Color("48473f"),.61f) : stone;
                var grain = green ? FinishMap.Basalt : finish;
                float lean = Mathf.Sin(x*.61f);
                // Keep the uphill corner buried when a steep ramp levels off.
                float reach = ledge*.54f*axis.X;
                drop = Mathf.Max(drop,19+Mathf.Max(tile.GetGroundYAt(x-reach)-y-reach*grade,
                    tile.GetGroundYAt(x+reach)-y+reach*grade));
                var p = new Vector3(tile.Position.X+x,-tile.Position.Y-y-drop,24);
                float front = relief.Shelf(new(x,-y-drop,0),axis,ledge,lean,stone,cap);
                int radius = rng.Next(1,3);
                for (int j=-radius;j<=radius;j++)
                {
                    float w = size*rng.Next(16,33)/(1+.62f*j*j);
                    var q = p+axis*(j*10*size)+Vector3.Up*rng.Next(3,8);
                    q.Z = front-w*.32f;
                    dressing.Rocks.Part(q,new(w,w*(.28f+.24f*rng.NextSingle()),w*.75f),
                        j%2==0 ? bedrock : bedrock.Darkened(.21f),angle+.4f*rng.NextSingle()-.2f,finish:grain,yaw:j*1.7f+x);
                }
                if ((green || tile.Zone is Biome.Mountain or Biome.IceFjord) && rng.Next(4)!=0)
                    dressing.Rocks.Part(p+new Vector3(-axis.Y,axis.X,0)*(7*size)+Vector3.Back*(front-33),
                        new(ledge*(.66f+.18f*lean),10*size,24),cap,angle,
                        finish:green && lean<.37f ? FinishMap.Lichen : finish,yaw:.21f*Mathf.Sin(x*.2f));
                // Damp patches support a run of vines, leaving bare stretches
                // between them. The same patch continues across a tile seam.
                float damp = Mathf.Sin(p.X*.017f)+.53f*Mathf.Cos(p.X*.039f);
                if (green && damp>(tile.Zone==Biome.Hills ? 0 : -.53f))
                {
                    int vines = rng.Next(1,tile.Zone==Biome.Hills ? 4 : 6);
                    for (int j=0;j<vines;j++)
                    {
                        float h = rng.Next(17,72)*size;
                        var foot = p+axis*((j-(vines-1)*.5f)*ledge*.105f)+Vector3.Up*(ledge*.05f);
                        foot.Z = front-1;
                        float sway = .23f*Mathf.Sin(x*3+j*2);
                        var stem = foot;
                        int leaves = Mathf.Max(2,Mathf.RoundToInt(h/7));
                        for (int k=0;k<leaves;k++)
                        {
                            float t = (k+1f)/leaves;
                            float wave = Mathf.Sin(x+j*3+t*5);
                            var tip = foot+new Vector3(t*h*sway+wave*3,-t*h,8+wave*2);
                            dressing.Branch(stem,tip,1.9f-1.1f*t,stone);
                            stem = tip;
                            int side = k%2==0 ? 1 : -1;
                            float length = rng.Next(10,18)*(1.16f-.53f*t);
                            float a = side*(.43f+.54f*rng.NextSingle())+sway;
                            var leaf = tip+new Vector3(Mathf.Sin(a),-Mathf.Cos(a),.24f)*(.33f*length);
                            dressing.Leaves.Part(leaf,new(length*.55f,length,5),stone.Lerp(cap,.46f+.43f*wave),
                                Mathf.Pi+a,yaw:angle+.7f*wave);
                        }
                    }
                }
                else if (tile.Zone is Biome.Caves or Biome.Mountain or Biome.IceFjord or Biome.Abyss && rng.Next(4)!=0)
                {
                    bool ice = tile.Zone is Biome.Mountain or Biome.IceFjord;
                    int count = rng.Next(1,6);
                    float fan = rng.NextSingle()*.28f;
                    for (int j=0;j<count;j++)
                    {
                        float h = rng.Next(12,41)*size;
                        float u = j-(count-1)*.5f;
                        float a = fan*u+angle*.3f;
                        var tip = new Vector3(Mathf.Sin(a),-Mathf.Cos(a),0);
                        dressing.Shards.Part(p+axis*(u*6)+tip*(h*.37f)+Vector3.Back*(front-28),
                            new(ice ? 3+h*.1f : 6+h*.15f,h,8),j%3==1 ? cap : cap.Lerp(stone,.4f),
                            Mathf.Pi+a,finish:ice ? FinishMap.Ice : FinishMap.Prism,yaw:x+j);
                    }
                }
            }
            first = last+1;
        }
        dressing.Attach(view,Casting,"Outcrops",castShadow:true);
    }

    // Start beneath a planted trunk. The roots emerge through the shoulder,
    // follow the grade and disappear back into the rock at different depths.
    private static void ExposedRoots(Scenery batch,Vector3 ground,float slope,float scale)
    {
        var rng = new System.Random((int)ground.X ^ 0x524f4f54);
        var wood = new Color("50372a").Lerp(new("514738"),rng.NextSingle());
        var across = new Vector3(Mathf.Cos(slope),Mathf.Sin(slope),0);
        var start = ground+new Vector3(0,-9,19);
        float side = rng.Next(2)==0 ? -1 : 1;
        int count = rng.Next(2,5);
        for (int i=0;i<count;i++)
        {
            var dir = across*side;
            var p = start+dir*rng.Next(1,8);
            float thickness = (i==0 ? 4.8f : rng.Next(23,40)*.1f)*scale;
            int joints = rng.Next(3,7);
            for (int j=0;j<joints;j++)
            {
                float reach = j==0 ? rng.Next(3,16) : rng.Next(-6,13);
                var q = p+(dir*reach+Vector3.Down*rng.Next(6,17))*scale;
                q.Z = j==joints-1 ? 24 : rng.Next(35,43);
                batch.Branch(p,q,thickness,wood);
                if (j>0 && j<joints-1 && rng.Next(3)==0)
                {
                    var twig = q-dir*rng.Next(4,12)+Vector3.Down*rng.Next(5,18);
                    batch.Branch(q,twig,thickness*.53f,wood);
                    batch.Branch(twig,twig+new Vector3(2,-12,-9),thickness*.32f,wood);
                }
                p = q;
                thickness *= .69f;
            }
            side = -side;
        }
    }
}

internal sealed partial class DeckRelief
{
    // Round the exposed shoulder of each stone. Its outer four edges still
    // meet the adjacent stones exactly, with a hard break at each joint.
    private void WornFace(Vector3 a,Vector3 b,Vector3 c,Vector3 d,
        Vector3 tl,Vector3 tr,Vector3 br,Vector3 bl,Color body,Color cap)
    {
        static Vector3 Shoulder(Vector3 foot,Vector3 face)
        {
            var p = foot.Lerp(face,.68f);
            p.Z = Mathf.Lerp(foot.Z,face.Z,.91f);
            return p;
        }
        var u = Shoulder(a,tl);
        var v = Shoulder(b,tr);
        var w = Shoulder(c,br);
        var x = Shoulder(d,bl);
        void Edge(Vector3 p,Vector3 q,Vector3 r,Vector3 s,Vector3 left,Vector3 right,Color tint)
        {
            Face(p,q,r,s,tint.Darkened(.16f),tint);
            Face(s,r,right,left,tint,body);
        }
        _mesh.SetSmoothGroup(_nextGroup++);
        Edge(a,b,v,u,tl,tr,cap);
        Edge(b,c,w,v,tr,br,body.Darkened(.15f));
        Edge(c,d,x,w,br,bl,body.Darkened(.41f));
        Edge(d,a,u,x,bl,tl,body.Darkened(.12f));
        Face(tl,tr,br,bl,body);
        _mesh.SetSmoothGroup(uint.MaxValue);
    }

    // Extrude a fractured ledge from the face. Both ends and the toe pass
    // behind the shallowest facet (z=18), even on an inclined shoulder.
    public float Shelf(Vector3 center,Vector3 axis,float width,float lean,Color rock,Color cap)
    {
        float front = 42+4*lean;
        Vector3 P(float x,float y,float z) => center+axis*(x*width)+new Vector3(0,y*width,z);
        var a = P(-.54f,.15f-.04f*lean,11);
        var b = P(.54f,.14f+.04f*lean,11);
        var c = P(.32f+.06f*lean,.06f,front-2);
        var d = P(-.33f+.06f*lean,.04f,front+1);
        var lip = P(.14f*lean,.034f+.023f*lean,front+4);
        var e = P(.19f*lean,-.24f+.08f*lean,front-3);
        var toe = P(-.26f*lean,-.81f,10);
        var left = d.Lerp(e,.18f)+Vector3.Back*2;
        var right = c.Lerp(e,.21f)+Vector3.Back*2;
        var brow = lip.Lerp(e,.23f)+Vector3.Back*1.7f;
        var top = rock.Lerp(cap,.55f);
        _mesh.SetSmoothGroup(_nextGroup++);
        Face(a,b,c,lip,top);
        Face(a,lip,d,d,top);
        Face(d,lip,brow,left,top,rock);
        Face(lip,c,right,brow,top,rock);
        Face(left,brow,e,e,rock,rock.Darkened(.28f));
        Face(brow,right,e,e,rock,rock.Darkened(.28f));
        Face(c,b,toe,right,rock.Darkened(.23f));
        Face(a,d,left,toe,rock.Darkened(.19f));
        Face(left,e,toe,toe,rock.Darkened(.28f));
        Face(e,right,toe,toe,rock.Darkened(.28f));
        _mesh.SetSmoothGroup(uint.MaxValue);
        return front;
    }

    // Build the visible geology from connected sections of the ride profile.
    // Samples are shared by adjacent faces. The upper courses are fine, with
    // progressively larger fractures below the usual camera window.
    public void Bed(FloorSegment[] floor,int first,int last,float left,float right,
        Biome zone,Color rock,bool trail,System.Random rng)
    {
        var points = new List<Vector2> { new(floor[first].StartX,floor[first].StartY) };
        var shadow = rock.Darkened(.51f);
        int nextFracture = first+6;
        for (int i=first;i<=last;i++)
        {
            var s = floor[i];
            var a = new Vector3(s.StartX,-s.StartY-1,19);
            var b = new Vector3(s.EndX,-s.EndY-1,19);
            // Seal the underside of the lip, including the tiny spans on a
            // rolling trail. Its shoulder covers the coarser rim of the rock.
            Face(a,b,b+Vector3.Down*20,a+Vector3.Down*20,shadow);
            if (!trail) Face(a+Vector3.Forward*41,b+Vector3.Forward*41,b,a,rock);
            if (trail && i<nextFracture && i!=last) continue;
            if (trail) nextFracture = i+rng.Next(5,11);
            int count = Mathf.Max(1,Mathf.RoundToInt((s.EndX-s.StartX)/rng.Next(48,86)));
            for (int j=1;j<=count;j++)
            {
                float t = j==count ? 1 : (j+.52f*(rng.NextSingle()-.5f))/count;
                points.Add(new(Mathf.Lerp(s.StartX,s.EndX,t),Mathf.Lerp(s.StartY,s.EndY,t)));
            }
        }

        float course = zone switch { Biome.Desert => 28, Biome.Mountain => 55, Biome.Caves => 49, _ => 39 };
        var above = new Vector3[points.Count];
        var below = new Vector3[points.Count];
        for (int i=0;i<points.Count;i++) above[i] = new(points[i].X,-points[i].Y-9,20);
        // The camera sees a flat end cap almost edge-on. Split the exposed
        // corner into a broken bevel, staying inside the lip at every depth.
        void EndFace(Vector3 a,Vector3 b,float lip,float exposure,Color color)
        {
            if (exposure>0 && (a.X!=lip || b.X!=lip))
            {
                // Use the same rim point for adjacent courses. A varying bevel
                // leaves the deep undercuts visible from straight ahead.
                Vector3 Rim(Vector3 p,float t) => new(Mathf.Lerp(p.X,lip,t),p.Y,7+4*Mathf.Sin(p.Y*.11f));
                float Bevel(Vector3 p) => .24f+.14f*Mathf.Sin(p.Y*.09f+lip);
                var outerA = Rim(a,Bevel(a));
                var outerB = Rim(b,Bevel(b));
                var chip = Rim(a.Lerp(b,.48f+.19f*Mathf.Sin(a.Y)),.55f+.31f*Mathf.Cos(b.Y*.079f+lip));
                Face(a,b,chip,outerA,color.Darkened(.18f));
                Face(b,outerB,chip,chip,color.Darkened(.36f));
                Face(outerA,chip,new(chip.X,chip.Y,-22),new(outerA.X,outerA.Y,-22),shadow);
                a = chip;
                b = outerB;
            }
            Face(a,b,new(b.X,b.Y,-22),new(a.X,a.Y,-22),shadow);
        }
        float depth = 9;
        for (int row=0;depth<FoundationDepth;row++)
        {
            float step = row==0 ? 23 : course*(1+.32f*row)*(.85f+.3f*rng.NextSingle());
            depth = Mathf.Min(FoundationDepth,depth+step);
            // The unused alpha channel limits moss on deep, shaded faces.
            var stratum = new Color(rock,Mathf.Clamp(1.18f-depth/480,.18f,1));
            for (int i=0;i<points.Count;i++)
            {
                var point = points[i];
                bool edge = i==0 || i==points.Count-1;
                float phase = (_origin.X+point.X)*.047f+row*2.37f;
                float warp = Mathf.Min(step,(FoundationDepth-depth)*2);
                float fall = depth+warp*(.19f*Mathf.Sin(phase)+.13f*Mathf.Cos(phase*2.3f));
                float dx;
                if (edge)
                {
                    float exposure = i==0 ? left : right;
                    // Irregular, undercut lips never cross a real gap.
                    // Reach the full width one course before a lower landing.
                    // A slanted edge can otherwise leave a slit at the step.
                    float span = Mathf.Abs(point.X-points[i==0 ? 1 : i-1].X);
                    float erosion = 23+17*Mathf.Sin(phase*1.8f)+5*Mathf.Cos(phase*.77f);
                    dx = exposure > 0 ? (i==0 ? 1 : -1)*Mathf.Clamp((exposure-fall-step*1.7f)/32,0,1)*
                        Mathf.Min(span*.59f,erosion) : 0;
                    // Beds overlap below the shoulder, including when the next
                    // biome uses a different course height or ends at a viaduct.
                    if (point.X is 0 or MissionRoute.Width)
                        dx = (i==0 ? -1 : 1)*(11+10*Mathf.Sin(phase));
                }
                else
                {
                    float span = Mathf.Min(point.X-points[i-1].X,points[i+1].X-point.X);
                    // A fault leans through several adjacent stones, then
                    // changes direction. Keep extra clearance at eroded ends.
                    float shear = .27f*Mathf.Sin((_origin.X+point.X)*.016f+depth*.044f);
                    float offset = shear+.36f*(rng.NextSingle()-.5f);
                    if (i==1 || i==points.Count-2) offset = Mathf.Clamp(offset,-.3f,.3f);
                    dx = offset*span;
                    var next = points[dx<0 ? i-1 : i+1];
                    fall += dx*(next.Y-point.Y)/(next.X-point.X);
                }
                // Some faults stand proud of the adjoining facets. Vary the
                // relief at shared corners so the seams don't form a grid.
                float ridge = Mathf.Max(0,Mathf.Cos(phase*.31f+row));
                below[i] = new(point.X+dx,-point.Y-fall,22+4*Mathf.Cos(phase*.87f)+8*ridge);
            }
            for (int i=0;i<points.Count-1;i++)
            {
                var a = above[i];
                var b = above[i+1];
                var c = below[i+1];
                var d = below[i];
                if (i==0) EndFace(a,d,points[0].X,left,stratum);
                if (i==points.Count-2) EndFace(c,b,points[^1].X,right,stratum);
                // Some joints shear clean across the bed; others leave a
                // projecting shelf. Mix the two to break up rows of blocks.
                if (rng.Next(row==0 ? 7 : 4)==0)
                {
                    var tint = stratum.Darkened(.16f+Mathf.Min(.58f,.046f*row));
                    if (rng.Next(2)==0) Face(a,b,c,d,tint);
                    else Face(b,c,d,a,tint);
                    continue;
                }
                var center = a.Lerp(c,.3f+.4f*rng.NextSingle()).Lerp(b.Lerp(d,.5f),.47f);
                float projection = 4+17*rng.NextSingle();
                float shade = Mathf.Min(.62f,.045f*row)+.21f*rng.NextSingle();
                var body = stratum.Darkened(shade);
                var cap = row==0 && zone is Biome.Hills or Biome.Jungle
                    ? body.Lerp(new Color("91ad58"),.41f) : body.Lightened(.09f);
                Vector3 Chip(Vector3 p) => p.Lerp(center,.09f+.5f*rng.NextSingle())+
                    Vector3.Back*(projection*(.59f+.52f*rng.NextSingle()));
                var tl = Chip(a);
                var tr = Chip(b);
                var br = Chip(c);
                var bl = Chip(d);
                if (rng.Next(3)==0)
                {
                    // A diagonal split leaves a triangular spur on one side.
                    // Keep all four shared outer edges intact.
                    if (rng.Next(2)==0) bl = tl.Lerp(br,.33f)-Vector3.Back*3;
                    else tr = tl.Lerp(br,.67f)-Vector3.Back*3;
                }
                bool diagonal = rng.Next(2)==0;
                if (depth<465)
                {
                    WornFace(a,b,c,d,tl,tr,br,bl,body,cap);
                    continue;
                }
                Face(a,b,tr,tl,cap);
                Face(b,c,br,tr,body.Darkened(.18f));
                Face(c,d,bl,br,body.Darkened(.46f));
                Face(d,a,tl,bl,body.Darkened(.13f));
                if (diagonal) Face(tl,tr,br,bl,body);
                else Face(tr,br,bl,tl,body);
            }
            (above,below) = (below,above);
        }
    }
}
