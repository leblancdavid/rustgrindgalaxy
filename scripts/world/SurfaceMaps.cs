using Godot;
using Godot.Collections;

// Row-major order in the two sheets baked by tools/SurfaceTextures.py.
internal enum FinishMap
{
    Alloy, Enamel, Panel, Grate, Rail, Carbon, Copper, Basalt,
    Sandstone, Masonry, Ice, Moss, Reef, Leaf, Bark, Crystal,
    Scales, Canvas, Armor, Inlay, Canopy, Lichen, Timber, Braid,
    Chitin, Membrane, Spore, Nacre,
    Bulkhead, Radiator, Solar, Frieze, Fault, Frond, Prism, Polyp,
    Cladding, HeatShield, DeckPlate, Insulation
}

// Row-major order in tools/ArmorPrints.py. Zero leaves the finish untouched.
internal enum PanelPrint
{
    None, Crown, Chest, Shoulder, Vent, Raider, Fist, Engine, Pod, Bolt, Bezel, Pack, Shell,
    Cheek, Fairing, Drive, Stitch, Unit, Parcel, Circuit, Socket,
    Keeper, Fang, Spore, Sun, Hollow, CrownOfRust, Gills, Gauge,
    Eyespot, RayFin, Petal, Bell, Carapace, Sleeve, Turbine, Sunstone
}

internal static class SurfaceMaps
{
    private static readonly int FinishCount = System.Enum.GetValues<FinishMap>().Length;
    private static readonly Texture2DArray Pigments = Layers("Surfaces",FinishCount);
    private static readonly Texture2DArray Relief = Layers("Relief",FinishCount);
    private static readonly Texture2DArray Prints = Layers("ArmorPrints",System.Enum.GetValues<PanelPrint>().Length-1);
    private static readonly ImageTexture Flow = DataTexture("EffectFlow");
    private static readonly ImageTexture Impact = DataTexture("ImpactWear");
    internal static readonly ShaderMaterial Scenery = Bind(GD.Load<ShaderMaterial>("res://scripts/world/Scenery.tres"));

    // Split once before generating mipmaps. Each material wraps and filters independently.
    internal static Texture2DArray Layers(string name,int count)
    {
        using var sheet = GD.Load<Texture2D>($"res://assets/materials/{name}.png").GetImage();
        if (sheet.IsCompressed()) sheet.Decompress();
        // Convert once, before the renderer has to expand each RGB layer and all its mipmaps.
        sheet.Convert(Image.Format.Rgba8);
        int size = sheet.GetWidth()/4;
        var slices = new Array<Image>();
        if (sheet.GetHeight()*4 != size*count)
            throw new System.InvalidOperationException($"Unexpected {name} sheet size. Reimport assets/materials.");
        for (int i=0;i<count;i++)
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

    // Campaign order, shared by the pressure covers and earned Bridge medals.
    internal static PanelPrint GuardianSeal(int sector) => PanelPrint.Keeper + sector;

    internal static MeshInstance3D PrintPanel(this MeshInstance3D part,PanelPrint side=PanelPrint.None,
        PanelPrint end=PanelPrint.None,PanelPrint top=PanelPrint.None)
    {
        part.SetInstanceShaderParameter("panel_print",new Vector3((int)side,(int)end,(int)top));
        return part;
    }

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

    // Channel-packed data, shared by the effects on the ship and in missions.
    private static ImageTexture DataTexture(string name)
    {
        using var image = GD.Load<Texture2D>($"res://assets/materials/{name}.png").GetImage();
        if (image.IsCompressed()) image.Decompress();
        image.GenerateMipmaps();
        return ImageTexture.CreateFromImage(image);
    }

    internal static ShaderMaterial Armor(Shader shader, FinishMap map = FinishMap.Alloy)
    {
        var material = Bind(new ShaderMaterial { Shader = shader },map);
        material.SetShaderParameter("impact_map",Impact);
        material.SetShaderParameter("armor_prints",Prints);
        return material;
    }

    internal static ShaderMaterial Effect(string name)
    {
        var material = new ShaderMaterial { Shader = GD.Load<Shader>($"res://scripts/world/{name}.gdshader") };
        material.SetShaderParameter("flow_map", Flow);
        return material;
    }
}
