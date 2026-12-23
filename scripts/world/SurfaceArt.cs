using Godot;
using System.Collections.Generic;

public sealed partial class PlaceholderModels
{
    private readonly Dictionary<string,ShaderMaterial> _finishes = new();
    private readonly Dictionary<string,Texture2D> _art = new();
    private ShaderMaterial _railCap;

    private Texture2D Artwork(string path)
    {
        if (!_art.TryGetValue(path,out var texture))
            _art[path] = texture = GD.Load<Texture2D>($"res://assets/{path}.png");
        return texture;
    }

    internal ShaderMaterial Finish(Biome zone,bool deck=false)
    {
        string tile = deck ? "grate" : zone switch
        {
            Biome.Industrial or Biome.Station or Biome.City => "panel",
            Biome.Mountain => "ice", Biome.Desert => "dirt",
            Biome.Jungle or Biome.Hills => "organic", Biome.Ruins => "concrete",
            _ => "rock"
        };
        if (_finishes.TryGetValue(tile,out var mat)) return mat;
        mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://scripts/world/SurfaceArt.gdshader") };
        mat.SetShaderParameter("detail",Artwork($"tiles/{tile}_00"));
        mat.SetShaderParameter("alternate",Artwork($"tiles/{tile}_01"));
        mat.SetShaderParameter("metal",tile is "grate" or "panel");
        mat.SetShaderParameter("deck",deck);
        _finishes.Add(tile,mat);
        return mat;
    }

    internal void RailCap(Node3D root,float width,bool worn=false)
    {
        if (_railCap == null)
        {
            _railCap = new ShaderMaterial { Shader = GD.Load<Shader>("res://scripts/world/RailCap.gdshader") };
            _railCap.SetShaderParameter("rail",Artwork("tiles/rail_00"));
        }
        var cap = Box(root,new(0,-.8f,0),new(width,worn ? 6 : 3.6f,10),Gold);
        cap.MaterialOverride = _railCap;
        if (worn) cap.SetInstanceShaderParameter("worn",true);
    }

}
