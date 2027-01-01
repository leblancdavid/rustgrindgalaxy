using Godot;

public partial class MissionView3D
{
    private Node3D _hoist;
    private Vector3 _hookOrigin;
    private float _swing;
    private Label3D _arenaCaption;
    private MeshInstance3D _arenaLens;
    private void BuildSectorRig(MissionRunData run)
    {
        // A salvage gantry identifies the operator even when the planet changes biome.
        var tiles = _world.ActiveLevel.TileGenerator.ActiveTiles;
        var ink = new Color("172639");
        var steel = new Color("4a5f6c");
        const float width = 425, postOffset = 184;
        Color paint = new(new[] { "db773d","67cdeb","81bb61","ed4f28","a277e2","e5c369" }[run.Sector]);
        foreach (int index in new[]{ 0,tiles.Count-1 })
        {
            var tile = tiles[index];
            // Mark the approach to a guardian arena, leaving the first volley clear.
            float x = index == 0 ? 440 : run.HasBoss ? 324 : 680;
            var rig = new Node3D { Name = $"SectorRig{index}",
                Position = Point(tile.Position + new Vector2(x,tile.LeftGroundY),-64) };
            AddChild(rig);
            _models.ReserveGantry(rig.Position.X,width,postOffset);
            using var fittings = new ArmorDetails();
            foreach (int side in new[]{ -1,1 })
            {
                float post = side*postOffset;
                _models.Cowl(rig,new(post,91,0),new(17,230,15),ink,0,FinishMap.Bulkhead,PlaceholderModels.Casting);
                _models.Cowl(rig,new(side*150,171,0),new(9,91,8),paint,-side*.8f,FinishMap.Enamel,PlaceholderModels.Casting);
                fittings.Bar(steel,9,new(post,8),new(post,195),7,4);
                fittings.Bar(ArmorDetails.Brass,10,new(post+side*5,4),new(post+side*5,190),2,2);
                fittings.Bar(ArmorDetails.Iron,10,new(post,-17),new(post,29),31,19);
                fittings.Bar(ink,11,new(post,2),new(post,25),19,2);
                for (int j=0;j<4;j++)
                {
                    fittings.Bar(steel,12,new(post-8,6+j*5),new(post+8,6+j*5),2);
                    fittings.Bar(paint,11,new(post-8,58+j*10),new(post+8,53+j*10),4,2);
                }
                foreach (int y in new[]{32,96,141,202})
                {
                    fittings.Bar(ArmorDetails.Iron,11,new(post-13,y),new(post+13,y),10,15);
                    fittings.Bar(paint,12,new(post-10,y),new(post+10,y),3);
                    fittings.Hinge(new(post,y),13,5);
                }
                for (int j=0;j<7;j++)
                {
                    float u = side*(6+j*24);
                    fittings.Bar(steel,10,new(u,196),new(u+side*10,206),3,4);
                    fittings.Bar(steel,10,new(u+side*10,206),new(u+side*20,196),3,4);
                }
            }
            float sign = index == 0 ? -69 : 0; // Leave room for the hoist on the starting rig.
            var board = _models.GantryBoard(rig,fittings,sign,postOffset,index==0,run.Goal);
            if (index!=0 && run.HasBoss) (_arenaCaption,_arenaLens) = board;
            _models.Fit(rig,fittings.Bake());
            _models.Cowl(rig,new(0,201,0),new(width,14,18),ink,0,FinishMap.Grate,PlaceholderModels.Casting);
            _models.Cowl(rig,new(0,211,0),new(width,5,18),paint,profile:PlaceholderModels.Casting);
            _models.Cowl(rig,new(sign,155,3),new(170,30,5),ink,0,FinishMap.Carbon,PlaceholderModels.Casting);
            foreach (int hanger in new[]{-63,63})
                _models.Cowl(rig,new(sign+hanger,182,0),new(4,27,4),steel,0,FinishMap.Braid,PlaceholderModels.Vessel);
            rig.AddChild(new Label3D { Text = $"0{run.Sector+1}  /  {Campaign.Sectors[run.Sector].ToUpperInvariant()}",
                Position = new(sign,155,7),PixelSize = .32f,FontSize = 46,Modulate = paint,OutlineSize = 4 });
            if (index != 0) continue;
            _hookOrigin = rig.Position + new Vector3(75,198,11);
            _hoist = new Node3D { Name = "SalvageHoist", Position = _hookOrigin };
            AddChild(_hoist);
            _models.Cowl(_hoist,default,new(42,18,12),paint,0,FinishMap.Bulkhead,PlaceholderModels.Casting);
            using var winch = new ArmorDetails();
            winch.Grille(steel,6.4f,3,default,10,9);
            foreach (int side in new[]{ -1,1 })
            {
                _models.Cowl(_hoist,new(side*10,-31,0),new(2,56,3),steel,0,FinishMap.Braid,PlaceholderModels.Vessel);
                // The casting, knuckle and replaceable shoe share the same end pin.
                var pivot = new Vector2(side*10,-58);
                var pin = new Vector2(side*16,-78);
                var arm = pin-pivot;
                var mid = pivot.Lerp(pin,.5f);
                _models.Cowl(_hoist,new(mid.X,mid.Y,0),new(7,arm.Length()+3,7),paint,
                    Mathf.Atan2(arm.X,-arm.Y),FinishMap.Enamel,PlaceholderModels.Casting);
                winch.Hinge(new(side*12,0),7,7);
                winch.Hinge(pivot,5,4);
                winch.Bar(ArmorDetails.Brass,3,new(side*10,-49),new(side*10,-54),4,4);
                winch.Bar(ink,3.6f,pivot+arm*.28f,pivot+arm*.73f,2.8f);
                winch.Bar(ArmorDetails.Brass,3.8f,pivot+arm*.31f,mid,1.3f);
                var toe = new Vector2(side*6,-83);
                winch.Bar(ArmorDetails.Carbon,4,pin,toe,5.5f,8);
                winch.Hinge(pin,4.4f,3.7f);
                winch.Bar(ArmorDetails.Alloy,4.2f,toe,toe+new Vector2(side*4,2),2,8);
            }
            _models.Fit(_hoist,winch.Bake());
            _models.Cowl(_hoist,new(0,-58,0),new(28,12,9),ink,0,FinishMap.Radiator,PlaceholderModels.Casting);
        }
    }

    private void UpdateSectorRig(bool active)
    {
        if (_arenaCaption != null)
        {
            if (_world.CanExtract())
            {
                PlaceholderModels.OpenGantry(_arenaCaption,_arenaLens);
                _arenaCaption = null;
            }
            else
            {
                var boss = _world.ActiveLevel.Boss;
                _arenaCaption.Modulate = IsInstanceValid(boss) && boss.Engaged ? new("627686") : GameUi.Paper;
            }
        }
        if (_hoist == null || !active || _preferences.ReducedMotion) return;
        _swing += (float)GetProcessDeltaTime();
        _hoist.Position = _hookOrigin + Vector3.Right * (53*Mathf.Sin(_swing*.75f));
    }
}
