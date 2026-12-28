using Godot;
using System.Collections.Generic;

public static class DownhillRun
{
    public const int Tiles = 3;
    internal const int Step = 8;
    private const int Width = MissionRoute.Width;

    public static IEnumerable<MissionRoute.Segment> Create(Biome zone, System.Random rng)
    {
        var (name, drop, amplitude, waves) = zone switch
        {
            Biome.Hills => ("MeadowRollers", 440, 64, 4),
            Biome.Desert => ("DuneRun", 720, 92, 3),
            Biome.Mountain => ("AlpineDescent", 1220, 68, 3),
            Biome.Barrens => ("FaultRun", 850, 48, 5),
            Biome.SunDunes => ("SunSlide", 660, 67, 4),
            Biome.IceFjord => ("IceChute", 1110, 95, 3),
            _ => ("RollingRidge", 360, 92, 3)
        };
        float phase = rng.NextSingle() * Mathf.Tau;
        float depth = drop * (.92f + .16f*rng.NextSingle());
        // Sample one curve across all three tiles. Both the grade and the rollers
        // ease to zero at the outer shoulders, never at the internal seams.
        float Height(int x)
        {
            float t = Mathf.Clamp((x-96f)/(Tiles*Width-192),0,1);
            float envelope = Mathf.Sin(Mathf.Pi*t);
            return depth*t*t*(3-2*t) + amplitude*envelope*envelope*Mathf.Sin(Mathf.Tau*waves*t+phase);
        }
        for (int i = 0; i < Tiles; i++)
        {
            int start = i*Width;
            float baseline = Height(start);
            var floor = new FloorSegment[Width/Step];
            float y = 164;
            for (int j = 0; j < floor.Length; j++)
            {
                int x = j*Step;
                float end = 164 + (Height(start+x+Step)-baseline);
                floor[j] = new(x,x+Step,y,end);
                y = end;
            }
            yield return new(zone,name,floor,false,Downhill:true);
        }
    }

    public static FloorSegment[] Trail(Biome zone, string kind, int seed)
    {
        float height = zone switch { Biome.Mountain => 140, Biome.Hills => 120, _ => 94 };
        if (kind.EndsWith("basin")) height *= -.7f;
        float phase = new System.Random(seed).NextSingle()*Mathf.Tau;
        float skew = kind.EndsWith("return") ? -.15f : .15f;
        var floor = new FloorSegment[Width/Step];
        float y = 164;
        for (int i=0; i<floor.Length; i++)
        {
            int x = i*Step;
            float t = Mathf.Clamp((x+Step-64f)/(Width-128),0,1);
            float envelope = Mathf.Sin(Mathf.Pi*t);
            float rise = height*(1+skew*Mathf.Sin(Mathf.Tau*t)) + 7*Mathf.Sin(2*Mathf.Tau*t+phase);
            float end = 164 - envelope*envelope*rise;
            floor[i] = new(x,x+Step,y,end);
            y = end;
        }
        return floor;
    }

    public static LevelTile Build(MissionRoute.Segment segment)
    {
        var floor = segment.Floor;
        var tile = new LevelTile { Name = segment.Kind, Downhill = segment.Downhill, NaturalGround = true, FloorSegments = floor,
            LeftGroundY = floor[0].StartY, RightGroundY = floor[^1].EndY };
        AddSurface(tile);
        return tile;
    }

    internal static void AddSurface(LevelTile tile)
    {
        var floor = tile.FloorSegments;
        var fill = new Vector2[floor.Length+3];
        for (int i = 0; i < floor.Length; i++)
        {
            var f = floor[i];
            fill[i] = new(f.StartX,f.StartY);
        }
        fill[^3] = new(Width,tile.RightGroundY);
        fill[^2] = new(Width,tile.RightGroundY+400);
        fill[^1] = new(0,tile.LeftGroundY+400);
        tile.AddChild(new Polygon2D { Polygon = fill });
        var body = new StaticBody2D();
        tile.AddChild(body);
        // A single surface keeps internal vertical edges out of the board's path.
        var edges = new Vector2[floor.Length*2];
        for (int i = 0; i < floor.Length; i++)
        {
            edges[2*i] = fill[i];
            edges[2*i+1] = fill[i+1];
        }
        body.AddChild(new CollisionShape2D { Shape = new ConcavePolygonShape2D { Segments = edges } });
    }

    private static (float Bank,float Grit) Relief(float x)
    {
        float grit = Mathf.Sin(x*.313f+.8f)*Mathf.Cos(x*.143f);
        return (2.1f*Mathf.Sin(x*.059f)+1.3f*Mathf.Cos(x*.107f)+grit,grit);
    }

    // Ground animals stand on the raised rear edge. Interpolate between
    // the same eight-pixel samples as row zero of the rendered trail.
    internal static float RearShoulder(float x)
    {
        float start = Mathf.Floor(x/Step)*Step;
        return 4+Mathf.Lerp(Relief(start).Bank,Relief(start+Step).Bank,(x-start)/Step);
    }

    public static MeshInstance3D Mesh(LevelTile tile, Color surface, Material finish)
    {
        var floor = tile.FloorSegments;
        var (track, shoulder, bed) = tile.Zone switch
        {
            Biome.Mountain => (new Color("c1d9ec"),new Color("f1faff"),new Color("829dc2")),
            Biome.Desert => (new Color("d99658"),new Color("f3bd75"),new Color("a75d39")),
            Biome.Hills => (new Color("ae8050"),new Color("87ac51"),new Color("715036")),
            Biome.Jungle => (new Color("906443"),new Color("579445"),new Color("593c31")),
            Biome.Industrial => (new Color("778494"),new Color("d9984d"),new Color("3a4554")),
            Biome.City => (new Color("707baa"),new Color("6dc3da"),new Color("343458")),
            _ => (surface.Lightened(.18f),surface.Lightened(.32f),surface.Darkened(.25f))
        };
        // Art-only relief. Sample in world space so adjoining tiles share their edge.
        // The packed center follows the smooth collision curve under the board.
        var rows = new (float Depth,float Z,Color Tint)[floor.Length+1,8];
        for (int i=0; i<=floor.Length; i++)
        {
            float x = tile.Position.X+i*Step;
            var (bank,grit) = Relief(x);
            float lip = 1.6f*Mathf.Cos(x*.079f)+grit;
            float edge = 8+bank+lip;
            var path = track.Darkened(.065f*(1+grit));
            rows[i,0] = (-4-bank,-22,shoulder);
            rows[i,1] = (-1-grit,-12+bank,shoulder.Darkened(.12f));
            rows[i,2] = (grit*.55f,-8+bank,path);
            rows[i,3] = (-grit*.6f,10+lip,path.Lightened(.06f));
            rows[i,4] = (-1-lip,14+lip,shoulder);
            rows[i,5] = (-2-lip,22,shoulder.Darkened(.04f*(1+grit)));
            rows[i,6] = (edge,22,shoulder.Darkened(.22f));
            // The overhanging shoulder overlaps the first fractured course of RockBed.
            rows[i,7] = (22+bank,22,bed.Darkened(.34f));
        }
        using var tool = new SurfaceTool();
        tool.Begin(Godot.Mesh.PrimitiveType.Triangles);
        void Vertex(int i, int row, int band)
        {
            var (depth,z,color) = rows[i,row];
            var a = floor[Mathf.Max(0,i-1)];
            var b = floor[Mathf.Min(i,floor.Length-1)];
            float y = i == 0 ? b.StartY : a.EndY;
            tool.SetNormal(band < 5 ? new Vector3(b.EndY-a.StartY,b.EndX-a.StartX,0).Normalized() : Vector3.Back);
            tool.SetColor(band == 6 && row == 6 ? bed : color);
            tool.AddVertex(new Vector3(i*Step,-y-depth,z));
        }
        for (int band=0; band<7; band++)
        for (int i=0; i<floor.Length; i++)
        {
            Vertex(i,band,band);
            Vertex(i+1,band,band);
            Vertex(i,band+1,band);
            Vertex(i,band+1,band);
            Vertex(i+1,band,band);
            Vertex(i+1,band+1,band);
        }
        tool.Index();
        return new MeshInstance3D { Name = "NaturalTrail", Mesh = tool.Commit(), Position = new(tile.Position.X,-tile.Position.Y,0),
            MaterialOverride = finish, Layers = 1 | PlaceholderModels.TrackLayer };
    }
}
