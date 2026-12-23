using Godot;
using System.Collections.Generic;

public static class DownhillRun
{
    public const int Tiles = 3;
    private const int Step = 8;
    private const int Width = MissionRoute.Width;

    public static IEnumerable<MissionRoute.Segment> Create(Biome zone, System.Random rng)
    {
        var (name, drop, amplitude, waves) = zone switch
        {
            Biome.Hills => ("MeadowRollers", 440, 64, 4),
            Biome.Desert => ("DuneRun", 720, 92, 3),
            Biome.Mountain => ("AlpineDescent", 1220, 68, 3),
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

    public static LevelTile Build(MissionRoute.Segment segment)
    {
        var floor = segment.Floor;
        var tile = new LevelTile { Name = segment.Kind, Downhill = true, FloorSegments = floor,
            LeftGroundY = floor[0].StartY, RightGroundY = floor[^1].EndY };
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
        return tile;
    }

    public static MeshInstance3D Mesh(LevelTile tile, Color surface, Color trim)
    {
        var floor = tile.FloorSegments;
        using var tool = new SurfaceTool();
        tool.Begin(Godot.Mesh.PrimitiveType.Triangles);
        void Vertex(int i, float depth, float z, Color color, bool top)
        {
            var a = floor[Mathf.Max(0,i-1)];
            var b = floor[Mathf.Min(i,floor.Length-1)];
            float y = i == 0 ? b.StartY : a.EndY;
            tool.SetNormal(top ? new Vector3(b.EndY-a.StartY,b.EndX-a.StartX,0).Normalized() : Vector3.Back);
            tool.SetColor(color);
            tool.AddVertex(new Vector3(i*Step,-y-depth,z));
        }
        void Strip(float d0, float z0, Color c0, float d1, float z1, Color c1)
        {
            for (int i = 0; i < floor.Length; i++)
            {
                Vertex(i,d0,z0,c0,z0!=z1);
                Vertex(i+1,d0,z0,c0,z0!=z1);
                Vertex(i,d1,z1,c1,z0!=z1);
                Vertex(i,d1,z1,c1,z0!=z1);
                Vertex(i+1,d0,z0,c0,z0!=z1);
                Vertex(i+1,d1,z1,c1,z0!=z1);
            }
        }
        Strip(0,-22,surface,0,22,trim);
        Strip(0,22,trim,6,22,trim);
        Strip(6,22,surface,38,22,surface.Darkened(.22f));
        Strip(38,22,surface.Darkened(.32f),400,22,surface.Darkened(.82f));
        tool.Index();
        return new MeshInstance3D { Mesh = tool.Commit(), Position = new(tile.Position.X,-tile.Position.Y,0),
            MaterialOverride = new StandardMaterial3D { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Roughness = .9f } };
    }
}
