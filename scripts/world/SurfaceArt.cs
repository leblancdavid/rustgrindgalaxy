using Godot;
using System.Collections.Generic;

public sealed partial class PlaceholderModels
{
    private readonly Dictionary<FinishMap,ShaderMaterial> _finishes = new();
    private readonly Dictionary<string,Texture2D> _art = new();
    private ShaderMaterial _railCap;

    internal static void Planet(Node3D parent,Vector3 center,float radius,Color day,Color night,
        Vector3 sun,float? tilt,Color dust,int seed = 0)
    {
        ShaderMaterial Finish(string name)
        {
            var mat = new ShaderMaterial { Shader = GD.Load<Shader>($"res://scripts/world/{name}.gdshader") };
            mat.SetShaderParameter("sun_dir",sun);
            return mat;
        }
        var bands = Finish("Planet");
        bands.SetShaderParameter("sunlit",day);
        bands.SetShaderParameter("night",night);
        var globe = new MeshInstance3D { Name = "Planet", Position = center,
            Mesh = new SphereMesh { Radius = radius, Height = 2*radius, RadialSegments = 64, Rings = 32 },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, MaterialOverride = bands };
        parent.AddChild(globe);
        var air = Finish("Atmosphere");
        air.SetShaderParameter("tint",day.Lerp(new Color("9ad8ff"),.48f));
        globe.AddChild(new MeshInstance3D { Name = "Limb", Mesh = new QuadMesh { Size = Vector2.One },
            Scale = Vector3.One*(2.54f*radius), MaterialOverride = air,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        if (tilt is not float angle)
        {
            // Use a separate seed so adding surface features never moves other landmarks.
            var rng = new System.Random(seed ^ (int)center.X);
            var craters = new Vector4[16];
            for (int i=0;i<craters.Length;i++)
            {
                float a = rng.NextSingle()*Mathf.Tau;
                float z = .08f+.91f*rng.NextSingle();
                float d = Mathf.Sqrt(1-z*z);
                craters[i] = new(d*Mathf.Cos(a),d*Mathf.Sin(a),z,
                    i<3 ? .14f+.1f*rng.NextSingle() : .035f+.079f*rng.NextSingle());
            }
            bands.SetShaderParameter("craters",craters);
            bands.SetShaderParameter("terrain_offset",new Vector2(rng.NextSingle(),rng.NextSingle())*35);
            return;
        }
        bands.SetShaderParameter("terrain_offset",new Vector2((seed & 255)*.1f+angle,center.X*.013f));
        var orbit = new Basis(Vector3.Back,angle)*new Basis(Vector3.Right,.12f);
        bands.SetShaderParameter("ring_normal",orbit.Y);
        var rings = Finish("Rings");
        rings.SetShaderParameter("dust",dust);
        globe.AddChild(new MeshInstance3D { Name = "Rings", Basis = orbit.Scaled(Vector3.One*radius),
            Mesh = new PlaneMesh { Size = Vector2.One*3.6f }, MaterialOverride = rings,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }

    private Texture2D Artwork(string path)
    {
        if (!_art.TryGetValue(path,out var texture))
            _art[path] = texture = GD.Load<Texture2D>($"res://assets/{path}.png");
        return texture;
    }

    private static FinishMap GroundFinish(Biome zone) => zone switch
    {
        Biome.Industrial or Biome.Station or Biome.City => FinishMap.Panel,
        Biome.Mountain => FinishMap.Ice, Biome.Desert => FinishMap.Sandstone,
        Biome.Jungle or Biome.Hills => FinishMap.Moss, Biome.Ruins => FinishMap.Masonry,
        Biome.Underwater => FinishMap.Reef, _ => FinishMap.Basalt
    };

    // The rolling descent can also start among factories or city towers.
    // Keep the metal skin on the road and expose stone beneath it.
    private static FinishMap RockFinish(Biome zone) => zone switch
    {
        Biome.Industrial => FinishMap.Basalt,
        Biome.City or Biome.Station => FinishMap.Masonry,
        _ => GroundFinish(zone)
    };

    private ShaderMaterial Finish(FinishMap layer)
    {
        if (_finishes.TryGetValue(layer,out var mat)) return mat;
        string tile = layer switch
        {
            FinishMap.Grate => "grate", FinishMap.Panel => "panel", FinishMap.Ice => "ice",
            FinishMap.Sandstone => "dirt", FinishMap.Moss => "organic", FinishMap.Masonry => "concrete",
            _ => "rock"
        };
        mat = SurfaceMaps.Bind(new ShaderMaterial { Shader = GD.Load<Shader>("res://scripts/world/SurfaceArt.gdshader") },layer);
        mat.SetShaderParameter("detail",Artwork($"tiles/{tile}_00"));
        mat.SetShaderParameter("alternate",Artwork($"tiles/{tile}_01"));
        mat.SetShaderParameter("metal",tile is "grate" or "panel");
        mat.SetShaderParameter("frozen",tile == "ice");
        mat.SetShaderParameter("organic",tile == "organic");
        mat.SetShaderParameter("sandstone",tile == "dirt");
        mat.SetShaderParameter("deck",layer == FinishMap.Grate);
        _finishes.Add(layer,mat);
        return mat;
    }

    internal void RailCap(Node3D root,float width,bool worn=false)
    {
        if (_railCap == null)
        {
            _railCap = SurfaceMaps.Bind(new ShaderMaterial { Shader = GD.Load<Shader>("res://scripts/world/RailCap.gdshader") },FinishMap.Rail);
            _railCap.SetShaderParameter("rail",Artwork("tiles/rail_00"));
        }
        var cap = Box(root,new(0,-.8f,0),new(width,worn ? 6 : 3.6f,10),Gold);
        cap.MaterialOverride = _railCap;
        if (worn) cap.SetInstanceShaderParameter("worn",true);
    }

}
