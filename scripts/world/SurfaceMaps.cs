using Godot;
using Godot.Collections;

// Row-major order in the two sheets baked by tools/SurfaceTextures.py.
internal enum FinishMap
{
    Alloy, Enamel, Panel, Grate, Rail, Carbon, Copper, Basalt,
    Sandstone, Masonry, Ice, Moss, Reef, Leaf, Bark, Crystal
}

internal static class SurfaceMaps
{
    private static readonly Texture2DArray Pigments = Layers("Surfaces");
    private static readonly Texture2DArray Relief = Layers("Relief");
    internal static readonly ShaderMaterial Scenery = Bind(GD.Load<ShaderMaterial>("res://scripts/world/Scenery.tres"));

    // Split once before generating mipmaps. Each material wraps and filters independently.
    private static Texture2DArray Layers(string name)
    {
        using var sheet = GD.Load<Texture2D>($"res://assets/materials/{name}.png").GetImage();
        if (sheet.IsCompressed()) sheet.Decompress();
        // Convert once, before the renderer has to expand each RGB layer and all its mipmaps.
        sheet.Convert(Image.Format.Rgba8);
        int size = sheet.GetWidth()/4;
        var slices = new Array<Image>();
        for (int i=0;i<16;i++)
        {
            var tile = sheet.GetRegion(new Rect2I(i%4*size,i/4*size,size,size));
            tile.GenerateMipmaps();
            slices.Add(tile);
        }
        var result = new Texture2DArray();
        var error = result.CreateFromImages(slices);
        foreach (var tile in slices) tile.Dispose();
        if (error != Error.Ok) throw new System.InvalidOperationException($"Cannot load {name}: {error}");
        return result;
    }

    // Opaque batches can carry the layer in the unused vertex/instance alpha byte.
    internal static Color WithFinish(Color color, FinishMap map) => new(color,(int)map/255f);

    internal static ShaderMaterial Bind(ShaderMaterial material, FinishMap map = FinishMap.Alloy)
    {
        material.SetShaderParameter("pigments",Pigments);
        material.SetShaderParameter("relief_map",Relief);
        material.SetShaderParameter("finish_layer",(float)map);
        return material;
    }

    internal static ShaderMaterial Sky()
    {
        var sky = new ShaderMaterial { Shader = GD.Load<Shader>("res://scripts/world/Horizon.gdshader") };
        sky.SetShaderParameter("nebula_map", GD.Load<Texture2D>("res://assets/materials/Nebula.png"));
        return sky;
    }
}
