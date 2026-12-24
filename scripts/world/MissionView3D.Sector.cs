using Godot;

public partial class MissionView3D
{
    private Node3D _hoist;
    private Vector3 _hookOrigin;
    private float _swing;
    private void BuildSectorRig(MissionRunData run)
    {
        // A salvage gantry identifies the operator even when the planet changes biome.
        var tiles = _world.ActiveLevel.TileGenerator.ActiveTiles;
        var ink = new Color("172639");
        var steel = new Color("4a5f6c");
        Color paint = new(new[] { "db773d","67cdeb","81bb61","ed4f28","a277e2","e5c369" }[run.Sector]);
        foreach (int index in new[]{ 0,tiles.Count-1 })
        {
            var tile = tiles[index];
            var rig = new Node3D { Name = $"SectorRig{index}",
                Position = Point(tile.Position + new Vector2(index == 0 ? 440 : 680,tile.LeftGroundY),-64) };
            AddChild(rig);
            foreach (int side in new[]{ -1,1 })
            {
                _models.Box(rig,new(side*184,91,0),new(15,230,15),ink);
                _models.Box(rig,new(side*184,86,9),new(4,156,3),steel);
                _models.Box(rig,new(side*150,171,0),new(9,91,8),paint,-side*.8f);
                for (int i=0;i<4;i++)
                    _models.Box(rig,new(side*184,56+10*i,9),new(15,4,2),paint,-.32f);
            }
            _models.Box(rig,new(0,201,0),new(425,14,18),ink);
            _models.Box(rig,new(0,211,0),new(425,5,18),paint);
            _models.Box(rig,new(-69,155,3),new(170,30,5),ink);
            foreach (int x in new[]{-132,-6}) _models.Box(rig,new(x,182,0),new(4,27,4),steel);
            rig.AddChild(new Label3D { Text = $"0{run.Sector+1}  /  {Campaign.Sectors[run.Sector].ToUpperInvariant()}",
                Position = new(-69,155,7),PixelSize = .32f,FontSize = 46,Modulate = paint,OutlineSize = 4 });
            if (index != 0) continue;
            _hookOrigin = rig.Position + new Vector3(75,198,11);
            _hoist = new Node3D { Position = _hookOrigin };
            AddChild(_hoist);
            _models.Box(_hoist,default,new(42,18,12),paint);
            foreach (int side in new[]{ -1,1 })
            {
                _models.Box(_hoist,new(side*10,-31,0),new(2,56,3),steel);
                _models.Box(_hoist,new(side*11,-70,0),new(7,24,7),paint,side*-.45f);
            }
            _models.Box(_hoist,new(0,-58,0),new(28,12,9),ink);
        }
    }

    private void UpdateSectorRig(bool active)
    {
        if (_hoist == null || !active || _preferences.ReducedMotion) return;
        _swing += (float)GetProcessDeltaTime();
        _hoist.Position = _hookOrigin + Vector3.Right * (53*Mathf.Sin(_swing*.75f));
    }
}
