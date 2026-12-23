using Godot;
using System.Collections.Generic;

public sealed partial class PlaceholderModels
{
    private readonly List<LevelTile> _land = new();
    private readonly List<Vector3> _vents = new();
    private readonly MeshInstance3D[] _steam = new MeshInstance3D[24];
    private readonly Node3D[] _weeds = new Node3D[3];
    private readonly Node3D[] _bugs = new Node3D[15];
    private readonly Node3D[] _debris = new Node3D[14];

    private void BuildAmbientProps(Node3D view)
    {
        var root = new Node3D { Name = "AmbientProps" };
        view.AddChild(root);
        var cloud = new SphereMesh { Radius = .5f, Height = 1, RadialSegments = 7, Rings = 4 };
        var vapor = new StandardMaterial3D { AlbedoColor = new("c5e2ea"),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        for (int i=0;i<_steam.Length;i++)
        {
            _steam[i] = new MeshInstance3D { Name = $"Steam{i}", Mesh = cloud, MaterialOverride = vapor,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            root.AddChild(_steam[i]);
        }
        Node3D Actor(string name)
        {
            var actor = new Node3D { Name = name };
            root.AddChild(actor);
            return actor;
        }
        void Piece(Node3D actor,Vector3 p,Vector3 size,Color color,float angle = 0)
            => Box(actor,p,size,color,angle).CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        for (int i=0;i<_weeds.Length;i++)
        {
            var weed = _weeds[i] = Actor($"Tumbleweed{i}");
            for (int j=0;j<9;j++)
            {
                float a = j*Mathf.Tau/9;
                var center = new Vector3(8*Mathf.Cos(a),8*Mathf.Sin(a),0);
                Piece(weed,center,new(1.6f,7,2),new("d49a53"),a);
                Piece(weed,center*.4f,new(1.4f,12,2),new("855333"),a+.52f);
            }
        }
        for (int i=0;i<_bugs.Length;i++)
        {
            var insect = _bugs[i] = Actor($"Firefly{i}");
            Piece(insect,default,new(2.7f,2.7f,2),new("baff73"));
            insect.GetChild<MeshInstance3D>(0).MaterialOverride = _lighting.Lens(new("baff73"));
            for (int side=-1;side<=1;side+=2)
                Piece(insect,new(side*1.7f,1,0),new(2.5f,1,1),Ice,side*.62f);
        }
        for (int i=0;i<_debris.Length;i++)
        {
            var fleck = _debris[i] = Actor($"WindDebris{i}");
            Piece(fleck,default,new(6+i%4,2,1),i%2==0 ? new("b99565") : new("788658"));
            Piece(fleck,new(3,1,0),new(3,1,1),new("af976e"),.54f);
        }
    }

    private void PlaceAmbientProps(LevelTile tile,Scenery batch)
    {
        _land.Add(tile);
        if (tile.NaturalGround || tile.Zone is not (Biome.Industrial or Biome.City or Biome.Station)) return;
        for (int i=0;i<2;i++)
        {
            float x = 320+640*i;
            float y = tile.GetGroundYAt(x);
            if (y == -1 || tile.GetGroundYAt(x-16) == -1 || tile.GetGroundYAt(x+16) == -1) continue;
            var basePoint = new Vector3(tile.Position.X+x,-tile.Position.Y-y,-40);
            batch.Part(basePoint,new(22,30,16),Ink);
            batch.Part(basePoint+Vector3.Up*14,new(32,6,22),Steel);
            batch.Part(basePoint+Vector3.Up*17,new(24,2,16),Ink);
            _vents.Add(basePoint+Vector3.Up*18);
        }
    }

    public void BuildDeckProps(Node3D view, LevelTile tile, List<float> actorXs)
    {
        if (tile.Transition || tile.CrossingHint.Length > 0 || tile.Event != RideEvent.None) return;

        var clear = new List<float>();
        foreach (float x in actorXs)
            if (x >= tile.GlobalPosition.X && x <= tile.GlobalPosition.X + MissionRoute.Width)
                clear.Add(x - tile.GlobalPosition.X);
        foreach (var child in tile.GetChildren())
        {
            if (child is LootProp loot) clear.Add(loot.Position.X);
            if (child is GrindRail rail)
            {
                if (rail.PrevRail == null) clear.Add(rail.StartPoint.X - tile.GlobalPosition.X);
                if (rail.NextRail == null) clear.Add(rail.EndPoint.X - tile.GlobalPosition.X);
            }
        }

        var rng = new System.Random(TileSeed(tile) ^ 0x52494D);
        var region = MissionRoute.Regions[(int)tile.Zone];
        var body = new Color(region.Ground).Lerp(Ink,.38f);
        var trim = body.Lerp(new Color(region.Accent),.43f);
        var batch = new Scenery();
        // Keep tall silhouettes narrow. Wider clusters only brush the board.
        var (tall, low) = tile.Zone switch
        {
            Biome.Industrial => (Form.Stack, Form.Drum),
            Biome.Station => (Form.Stanchion, Form.Scrap),
            Biome.City => (Form.Stanchion, Form.Pipes),
            Biome.Jungle => (Form.Palm, Form.Fern),
            Biome.Hills => (Form.Broadleaf, Form.Grass),
            Biome.Mountain => (Form.Fir, Form.Snowbank),
            Biome.Desert => (Form.Cactus, Form.Rubble),
            Biome.Underwater => (Form.Kelp, Form.Coral),
            Biome.Caves => (Form.Spire, Form.Shards),
            Biome.Ruins => (Form.Pillar, Form.Rubble),
            _ => (Form.Cairn, Form.Rubble)
        };
        var placed = new List<float>();
        bool tallInFront = rng.Next(3) != 0;
        int clusters = tile.NaturalGround ? 5 : 3;
        for (int i=0; i<clusters; i++)
        for (int attempt=0; attempt<24; attempt++)
        {
            bool front = i is 0 or 3;
            float x = rng.Next(100, MissionRoute.Width-100);
            if (placed.Exists(other => Mathf.Abs(other-x)<(tile.NaturalGround ? 155 : 210)) ||
                clear.Exists(obstacle => Mathf.Abs(obstacle-x)<78)) continue;
            float y = tile.GetGroundYAt(x);
            float left = tile.GetGroundYAt(x-40), right = tile.GetGroundYAt(x+40);
            // Accept a steady grade, but avoid sharp corners and stair risers.
            if (y == -1 || left == -1 || right == -1 || Mathf.Abs(left+right-2*y)>9 ||
                Mathf.Abs(left-right)>74) continue;
            float slope = Mathf.Atan2(left-right,80);

            // Both rows share the floor height; camera pitch supplies the depth offset.
            Vector3 Foot(float localX) => new(tile.Position.X+localX,
                -tile.Position.Y-tile.GetGroundYAt(localX)-3,front ? 23 : -22);
            var paint = front ? body : body.Lerp(new Color(region.Ground),.65f);
            if (i == (tallInFront ? 0 : 1) || (tile.NaturalGround && i == 4))
                batch.Draw(tall,Foot(x)+Vector3.Down*Mathf.Abs(left-right)*.06f,
                    rng.Next(62,87)*.01f,paint,trim);
            float side = rng.Next(2)==0 ? -1 : 1;
            float offset = side*rng.Next(13,24);
            batch.Draw(low,Foot(x+offset)+Vector3.Back*2,rng.Next(24,37)*.01f,paint,
                low == Form.Snowbank ? Ice : trim,slope);
            batch.Draw(Packs[tile.Zone].Scatter,Foot(x-side*12)+Vector3.Back*3,.16f,paint.Darkened(.25f),paint,slope);
            placed.Add(x);
            break;
        }
        batch.Attach(view,_armor,tile.NaturalGround ? "HillsideProps" : "DeckEdgeProps");
    }

    private void UpdateAmbientProps(Vector3 focus,float time,WeatherState weather)
    {
        int used = 0;
        foreach (var source in _vents)
        {
            if (Mathf.Abs(source.X-focus.X)>680 || Mathf.Abs(source.Y-focus.Y)>340) continue;
            for (int i=0;i<8 && used<_steam.Length;i++)
            {
                float age = Mathf.PosMod(time+source.X*.018f-i*.14f,4.6f)/1.85f;
                if (age>=1) continue;
                var puff = _steam[used++];
                puff.Visible = true;
                puff.Position = source+new Vector3(age*(weather.Wind*.8f+8*Mathf.Sin(i+time)),age*99,0);
                puff.Scale = Vector3.One*(7+age*29);
                puff.Transparency = .52f+.48f*age;
            }
        }
        while (used<_steam.Length) _steam[used++].Visible = false;

        // Bind one rolling silhouette to each nearby terrain tile; never roll across a void.
        int current = Mathf.FloorToInt(focus.X/MissionRoute.Width);
        for (int i=0;i<_weeds.Length;i++)
        {
            var weed = _weeds[i];
            int index = current+i-1;
            weed.Visible = false;
            if (index<0 || index>=_land.Count) continue;
            var tile = _land[index];
            if (tile.Zone != Biome.Desert || tile.CrossingHint.Length>0) continue;
            float x = Mathf.PosMod(time*65+_weather.WindTravel*.55f+index*373+420,MissionRoute.Width);
            float y = tile.GetGroundYAt(x);
            if (y == -1) continue;
            float size = Mathf.Clamp(Mathf.Min(x,MissionRoute.Width-x)/42,0,1);
            weed.Visible = size>.01f;
            weed.Scale = Vector3.One*Mathf.Max(.01f,size);
            weed.Position = new(tile.Position.X+x,-tile.Position.Y-y+8+Mathf.Abs(7*Mathf.Sin(x*.04f)),-17);
            weed.Rotation = new(0,0,-x/10);
        }

        for (int i=0;i<_bugs.Length;i++)
        {
            var insect = _bugs[i];
            float x = focus.X+Mathf.PosMod((i/5)*386+i%5*13-focus.X+16*Mathf.Sin(time*2+i),1158)-579;
            int index = Mathf.FloorToInt(x/MissionRoute.Width);
            insect.Visible = false;
            if (index<0 || index>=_land.Count) continue;
            var tile = _land[index];
            if (tile.Zone is not (Biome.Jungle or Biome.Hills or Biome.Ruins)) continue;
            float y = tile.GetGroundYAt(x-tile.Position.X);
            if (y == -1) continue;
            insect.Visible = true;
            insect.Position = new(x,-tile.Position.Y-y+34+i%5*8+12*Mathf.Sin(time*3.5f+i*7),-37);
            insect.Scale = new(1,.72f+.28f*Mathf.Sin(time*24+i),1);
        }
        for (int i=0;i<_debris.Length;i++)
        {
            var fleck = _debris[i];
            float size = Mathf.SmoothStep(8,42,weather.Wind);
            fleck.Visible = size>.01f;
            if (!fleck.Visible) continue;
            float x = Mathf.PosMod(i*339+_weather.WindTravel*(.65f+i%3*.27f)-focus.X*.94f,1100)-550;
            float y = Mathf.PosMod(i*137-focus.Y*.85f,305)-135+14*Mathf.Sin(i+time*2);
            fleck.Position = focus+new Vector3(x,y,-28);
            fleck.Rotation = new(0,time*2+i,time*(i%3+1)+i);
            fleck.Scale = Vector3.One*size;
        }
    }
}
