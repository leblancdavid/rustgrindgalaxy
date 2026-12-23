using Godot;
using System.Collections.Generic;
using System.Linq;

public sealed partial class PlaceholderModels
{
    private enum Form
    {
        Rubble, Grass, Fern, Shards, Scrap, Pipes, Vent, Spire, Broadleaf, Pine, Cactus,
        Coral, Kelp, Mushroom, Cairn, Pillar, Arch, Stack, Tank, Antenna, Dish, Tower, Billboard,
        Derrick, Dock, Palm, Windmill, Hoodoo, Fir, Tubes, Geode, Obelisk, Hotel
    }
    private enum Beam { Girder, Pipe, Cable, Stone, Neon }
    private record Pack(Form Edge, Form Scatter, Form Near, Form Landmark, Beam Rail, Beam Alternate);
    private static readonly Dictionary<Biome, Pack> Packs = new()
    {
        [Biome.Industrial] = new(Form.Vent, Form.Scrap, Form.Tank, Form.Stack, Beam.Pipe, Beam.Girder),
        [Biome.Station] = new(Form.Pipes, Form.Scrap, Form.Antenna, Form.Dish, Beam.Cable, Beam.Pipe),
        [Biome.Jungle] = new(Form.Fern, Form.Grass, Form.Broadleaf, Form.Mushroom, Beam.Cable, Beam.Stone),
        [Biome.Hills] = new(Form.Grass, Form.Rubble, Form.Broadleaf, Form.Cairn, Beam.Girder, Beam.Cable),
        [Biome.Desert] = new(Form.Rubble, Form.Grass, Form.Cactus, Form.Spire, Beam.Pipe, Beam.Stone),
        [Biome.Mountain] = new(Form.Shards, Form.Rubble, Form.Pine, Form.Spire, Beam.Cable, Beam.Girder),
        [Biome.Underwater] = new(Form.Coral, Form.Shards, Form.Kelp, Form.Coral, Beam.Pipe, Beam.Neon),
        [Biome.Caves] = new(Form.Shards, Form.Rubble, Form.Mushroom, Form.Spire, Beam.Stone, Beam.Neon),
        [Biome.Ruins] = new(Form.Rubble, Form.Fern, Form.Pillar, Form.Arch, Beam.Stone, Beam.Girder),
        [Biome.City] = new(Form.Vent, Form.Pipes, Form.Billboard, Form.Tower, Beam.Neon, Beam.Cable)
    };

    private Node3D _middle;
    private readonly Dictionary<Color, StandardMaterial3D> _lamps = new();
    private readonly MultiMesh _motes = new() { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D };
    private int _landscapeSeed;
    private Color _wash;

    private void BuildLandscape(Node3D view, MissionRoute route)
    {
        _landscapeSeed = route.LandscapeSeed;
        var tint = route.Theme switch
        {
            EnvironmentTheme.Frozen => Ice, EnvironmentTheme.Derelict => new Color("bf7869"),
            EnvironmentTheme.Industrial => Steel, _ => new Color("c7a479")
        };
        var rng = new System.Random(_landscapeSeed);
        _wash = tint.Lerp(Color.FromHsv(rng.NextSingle(), .55f, .85f), .35f);
        // ShipDeck also uses PlaceholderModels and never builds a landscape.
        view.AddChild(_middle = new Node3D { Name = "MiddleDistance" });
        BuildDepthLayers(view, route);
        _motes.Mesh = _box;
        _motes.InstanceCount = 42;
        view.AddChild(new MultiMeshInstance3D { Name = "Atmosphere", Multimesh = _motes,
            MaterialOverride = new StandardMaterial3D { AlbedoColor = _wash.Lightened(.2f),
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        for (float x = -200; x < route.Segments.Count * MissionRoute.Width * .56f + 300; x += rng.Next(148, 324))
        {
            int index = Mathf.Clamp((int)(x / (.56f * MissionRoute.Width)), 0, route.Segments.Count - 1);
            var zone = route.Segments[index].Zone;
            var pack = Packs[zone];
            var region = MissionRoute.Regions[(int)zone];
            var haze = new Color(region.Sky).Lerp(_wash, .08f);
            var batch = new Scenery();
            batch.Draw(rng.Next(3) == 0 ? pack.Near : pack.Landmark,
                new(x, -260, -150), rng.Next(160, 312) / 100f,
                haze.Lerp(new Color(region.Ground), .36f), haze.Lerp(new Color(region.Accent), .24f));
            batch.Attach(_middle, _box);
        }
    }

    public void UpdateLandscape(Vector3 focus, float time, Biome zone)
    {
        _middle.Position = new(focus.X * .44f, focus.Y, 0);
        MoveDepthLayers(focus, time, zone);
        int phase = 0;
        foreach (var lamp in _lamps.Values)
            lamp.EmissionEnergyMultiplier = .7f + .42f * Mathf.Sin(time * 2.7f + phase++ * 2);
        // Wrap a camera-sized band. Keep particles behind actors and smaller than pickups.
        var drift = zone switch
        {
            Biome.Mountain => new Vector2(13,-31), Biome.Desert => new Vector2(64,-4),
            Biome.Underwater => new Vector2(3,24), Biome.Jungle or Biome.Hills => new Vector2(18,-10),
            _ => new Vector2(-9,8)
        };
        for (int i = 0; i < 42; i++)
        {
            var offset = drift * time * (.55f + i%7*.13f);
            float x = Mathf.PosMod(i*307 + offset.X - focus.X*.8f, 960) - 480;
            float y = Mathf.PosMod(i*139 + offset.Y - focus.Y*.8f, 420) - 226;
            var size = Vector3.One * (.42f + i%4*.21f);
            if (zone == Biome.Desert) size.X *= 4;
            _motes.SetInstanceTransform(i,new(Basis.FromScale(size),focus+new Vector3(x+4*Mathf.Sin(i+time),y,-60)));
        }
    }

    private int TileSeed(LevelTile tile) => unchecked(_landscapeSeed + (int)(tile.Position.X / MissionRoute.Width) * 7919);

    private static bool IsStairSlope(FloorSegment s) =>
        s.EndX-s.StartX == 256 && Mathf.Abs(Mathf.Abs(s.EndY-s.StartY)-256) < .5f;

    private bool DressDeck(Node3D view, LevelTile tile)
    {
        var pack = Packs[tile.Zone];
        var region = MissionRoute.Regions[(int)tile.Zone];
        var body = new Color(region.Ground).Lerp(_wash, .24f);
        var trim = new Color(region.Accent);
        var shade = body.Darkened(.48f);
        var rng = new System.Random(TileSeed(tile));
        var batch = new Scenery();
        bool stairs = false;
        Vector3 Anchor(float x, float z) => new(tile.Position.X+x, -tile.Position.Y-tile.GetGroundYAt(x), z);

        DressFoundations(view, tile, rng);
        foreach (var s in tile.FloorSegments)
        {
            if (IsStairSlope(s) && rng.Next(3) == 0)
            {
                stairs = true;
                // Leave collision and the continuous rail chain untouched.
                for (int i = 0; i < 16; i++)
                {
                    var p = Anchor(s.StartX+i*16+8,0);
                    batch.Part(p, new(16,16,45), body);
                    batch.Part(p+new Vector3(0,7,23),new(16,2,3),trim);
                }
            }
        }
        for (float x = 64; x < MissionRoute.Width-36; x += rng.Next(54,116))
        {
            if (!tile.FloorSegments.Any(s => x >= s.StartX && x <= s.EndX)) continue;
            var p = Anchor(x,-24);
            batch.Draw(rng.Next(2) == 0 ? pack.Scatter : pack.Edge, p+Vector3.Down*6,
                rng.Next(14,31)*.01f, body, body.Lerp(trim,.36f));
            if (tile.CrossingHint.Length > 0 || tile.Transition) continue;
            if (rng.Next(3) == 0)
                batch.Draw(rng.Next(3) == 0 ? Signature(tile.Zone) : pack.Near,
                    Anchor(x,-76)+Vector3.Down*25, rng.Next(72,151)*.01f, shade, body);
            if (tile.Downhill) continue;
            if (rng.Next(3) == 0)
                batch.Draw(pack.Edge, Anchor(x,24)+Vector3.Down*6, .12f, shade, body);
            if (rng.Next(6) == 0 && Mathf.Abs(tile.GetGroundYAt(x+32)-tile.GetGroundYAt(x-32)) < 24)
            {
                var foot = Anchor(x,89)+Vector3.Down*94;
                batch.Part(foot+Vector3.Down*5,new(116,12,34),Ink);
                batch.Part(foot+new Vector3(0,-74,0),new(26,140,24),Ink);
                batch.Draw(pack.Scatter, foot, .82f, Ink, shade);
            }
        }
        if (!tile.Downhill && !tile.Transition && tile.CrossingHint.Length == 0)
        {
            float x = rng.Next(100,1180);
            var p = Anchor(x,-29);
            bool tall = rng.Next(2) == 0;
            float h = tall ? 78 : 26;
            batch.Part(p+Vector3.Up*(h/2), new(4,h,5), shade);
            batch.Part(p+Vector3.Up*h, new(tall ? 28 : 11,10,9),shade);
            if (!_lamps.TryGetValue(trim, out var lamp))
                _lamps[trim] = lamp = new StandardMaterial3D { AlbedoColor = trim, EmissionEnabled = true, Emission = trim };
            Box(view,p+new Vector3(0,h,5),new(tall ? 23 : 6,5,2),trim).MaterialOverride = lamp;
        }
        var name = tile.LeftGroundY > tile.RightGroundY ? "StairAscent" : "StairDescent";
        var dressing = batch.Attach(view,_box,stairs ? name : "DeckDressing");
        if (stairs) dressing.SetMeta("tile_index", (int)(tile.Position.X / MissionRoute.Width));
        return stairs;
    }

    private void BuildGrindSurface(Node3D root, GrindRail rail)
    {
        var style = Beam.Girder;
        var tint = Steel;
        if (rail.GetParent() is LevelTile tile)
        {
            var pack = Packs[tile.Zone];
            style = (TileSeed(tile) & 1) == 0 ? pack.Rail : pack.Alternate;
            tint = new Color(MissionRoute.Regions[(int)tile.Zone].Ground).Lerp(_wash,.2f);
        }
        float w = rail.Width;
        switch (style)
        {
            case Beam.Girder:
                Box(root,new(0,-5,0),new(w,8,4),tint);
                Box(root,new(0,-9,0),new(w,2,9),Steel);
                break;
            case Beam.Pipe:
                Box(root,new(0,-5,0),new(w,9,9),tint);
                for (float x = 32; x < w-8; x+=88)
                    Box(root,new(x-w/2,-6,0),new(7,10,12),Steel);
                break;
            case Beam.Cable:
                Box(root,new(0,-2,0),new(w,3,4),Ink);
                Box(root,new(0,-8,0),new(w,2,3),tint.Lightened(.2f));
                break;
            case Beam.Stone:
                Box(root,new(0,-6,0),new(w,12,11),tint);
                for (float x = 38; x < w-2; x+=44)
                    Box(root,new(x-w/2,-7,6),new(2,10,2),Ink);
                break;
            case Beam.Neon:
                Box(root,new(0,-5,0),new(w,9,8),Ink);
                Box(root,new(0,-6,4),new(w,2,2),Cyan);
                break;
        }
        Box(root,default,new(w,2,10),Gold);
    }

    private void BuildBreakable(Node3D root, LootProp loot)
    {
        var body = loot.GetParent() is LevelTile tile
            ? new Color(MissionRoute.Regions[(int)tile.Zone].Ground).Lerp(_wash,.3f) : Steel;
        switch (loot.Type)
        {
            case LootType.Crate:
                Box(root,default,new(31,24,17),body);
                Box(root,default,new(6,25,18),Gold);
                Box(root,default,new(32,4,19),Gold);
                break;
            case LootType.Scrap:
                Box(root,new(0,-4,0),new(36,9,15),body);
                for (int i=-1; i<=1; i++)
                    Box(root,new(i*11,3,0),new(8,14,13),i == 0 ? Gold : Steel,i*.54f);
                Box(root,new(0,-3,8),new(34,3,2),Gold);
                break;
            case LootType.MineralPatch:
                Box(root,new(0,-4,0),new(24,10,16),body);
                for (int i=-1; i<=1; i++)
                    Box(root,new(i*7,3,0),new(5,i == 0 ? 21 : 13,7),Cyan,-i*.48f);
                break;
        }
    }

    // Batch static, non-interactive pieces locally so offscreen tiles can be culled.
    private sealed class Scenery
    {
        private readonly List<(Transform3D Pose, Color Color)> _pieces = new();
        public void Part(Vector3 center, Vector3 size, Color color, float angle = 0)
        {
            var basis = new Basis(Vector3.Back, angle) * Basis.FromScale(size);
            _pieces.Add((new Transform3D(basis, center), color));
        }

        public MultiMeshInstance3D Attach(Node3D parent, Mesh mesh, string name = "Landmark")
        {
            if (_pieces.Count == 0) return null;
            var batch = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                UseColors = true, Mesh = mesh, InstanceCount = _pieces.Count };
            for (int i = 0; i < _pieces.Count; i++)
            {
                batch.SetInstanceTransform(i, _pieces[i].Pose);
                batch.SetInstanceColor(i, _pieces[i].Color);
            }
            var instance = new MultiMeshInstance3D { Name = name, Multimesh = batch,
                MaterialOverride = new StandardMaterial3D { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true },
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            parent.AddChild(instance);
            return instance;
        }

        // Base pivot; silhouettes use a nominal 100-unit height.
        public void Draw(Form form, Vector3 p, float scale, Color body, Color accent)
        {
            var shade = body.Darkened(.32f);
            void B(float x, float y, float w, float h, Color color, float tilt = 0, float z = 0, float depth = 20)
                => Part(p + new Vector3(x,y,z)*scale, new Vector3(w,h,depth)*scale, color, tilt);
            switch (form)
            {
                case Form.Derrick:
                    B(0,44,7,88,body); B(19,84,104,5,body); B(-19,76,24,11,shade);
                    B(17,93,44,2,body,-.42f); B(0,93,4,22,body);
                    B(56,67,1.5f,32,shade); B(56,46,24,12,accent);
                    for (int i=0;i<5;i++) B(0,10+i*15,18,3,shade,.65f);
                    break;
                case Form.Dock:
                    B(0,26,15,52,shade);
                    for (int i=0;i<8;i++)
                    {
                        float a = i*Mathf.Tau/8;
                        B(31*Mathf.Cos(a),65+31*Mathf.Sin(a),28,6,body,a+Mathf.Pi/2);
                    }
                    B(0,65,71,3,accent); B(0,65,9,18,body);
                    break;
                case Form.Palm:
                    B(-4,38,8,82,shade,.14f);
                    for (int i=-3;i<=3;i++)
                    {
                        float a = i*.69f;
                        B(-10+Mathf.Sin(a)*21,76+Mathf.Cos(a)*21,10,43,i%2 == 0 ? accent : body,-a,i*2,9);
                    }
                    B(-17,65,6,14,accent); B(-8,69,7,13,body);
                    break;
                case Form.Windmill:
                    B(0,33,8,66,body);
                    for (int i=0;i<3;i++)
                    {
                        float a = i*Mathf.Tau/3+.4f;
                        B(-19*Mathf.Sin(a),66+19*Mathf.Cos(a),5,38,accent,a,12,4);
                    }
                    B(0,66,9,9,shade,.4f,15,6);
                    break;
                case Form.Hoodoo:
                    B(0,31,32,66,body,.08f); B(3,67,42,21,shade);
                    B(0,85,64,19,body,-.08f); B(0,96,55,4,accent,-.08f);
                    B(0,9,52,18,body); B(0,26,38,5,shade);
                    break;
                case Form.Fir:
                    B(0,50,6,100,shade);
                    for (int i=0;i<4;i++)
                        for (int side=-1;side<=1;side+=2)
                        {
                            float x = side*(13-3*i);
                            B(x,26+19*i,39-8*i,12,body,-side*.68f);
                            B(x,33+19*i,38-8*i,5,accent,-side*.68f);
                        }
                    break;
                case Form.Tubes:
                    for (int i=-2;i<=2;i++)
                    {
                        float h = 68+24*Mathf.Cos(2.6f*i+.4f);
                        B(i*15,h/2,11,h,body,-i*.12f);
                        B(i*(15+.06f*h),h,15,6,accent,-i*.12f);
                        B(i*(15+.06f*h),h+3,9,3,shade,-i*.12f);
                    }
                    break;
                case Form.Geode:
                    for (int i=-3;i<=3;i++)
                    {
                        float a = .34f*i, h = 90-12*Mathf.Abs(i);
                        B(Mathf.Sin(a)*h/2,Mathf.Cos(a)*h/2,13,h,body,-a,i*2);
                        B(Mathf.Sin(a)*h,Mathf.Cos(a)*h,9,9,accent,.785f-a,i*2);
                    }
                    B(0,8,82,16,shade,0,12);
                    break;
                case Form.Obelisk:
                    B(0,8,45,16,shade); B(0,49,24,70,body);
                    B(0,84,17,17,body,.785f); B(0,48,3,49,accent,0,11,3);
                    B(0,65,11,11,shade,.785f,14,4); B(0,65,6,6,accent,.785f,17,3);
                    break;
                case Form.Hotel:
                    B(-9,48,32,96,body); B(16,32,24,64,shade);
                    B(-10,99,42,6,accent);
                    for (int i=0;i<6;i++)
                    {
                        B(-10,84-i*12,22,3,accent,0,11,3);
                        if (i>2) B(18,84-i*12,12,3,body,0,11,3);
                    }
                    break;
                case Form.Rubble:
                    B(-24,26,90,64,body,.22f); B(28,21,62,50,shade,-.3f,7); B(-16,56,68,10,accent,.22f);
                    break;
                case Form.Grass: case Form.Fern: case Form.Shards: case Form.Kelp:
                    for (int i = -2; i <= 2; i++)
                    {
                        float h = 96 - Mathf.Abs(i)*17 + (i == 1 ? 10 : 0);
                        float a = form == Form.Kelp ? .08f : form == Form.Fern ? .55f : .27f;
                        float w = form switch { Form.Grass => 5, Form.Shards => 19, Form.Kelp => 10, _ => 13 };
                        float x = i*9 + Mathf.Sin(i*a)*h/2;
                        B(x,Mathf.Cos(i*a)*h/2,w,h,i%2 == 0 ? body : accent,-i*a,i*2,9);
                        if (form == Form.Shards) B(x*2-i*9,Mathf.Cos(i*a)*h,13,13,accent,.78f-i*a,i*2,9);
                    }
                    break;
                case Form.Scrap: case Form.Pipes:
                    for (int i = -1; i <= 1; i++)
                    {
                        int h = 72-i*21;
                        float tilt = form == Form.Scrap ? i*.64f : 0;
                        B(i*34,h/2,26,h,body,tilt,i*3);
                        B(i*34-Mathf.Sin(tilt)*h*.35f,h/2+Mathf.Cos(tilt)*h*.35f,32,9,accent,tilt,i*3,23);
                    }
                    break;
                case Form.Vent:
                    B(0,34,139,68,shade);
                    for (int i = 0; i < 4; i++) B(0,12+i*18,124,9,body,0,12);
                    B(0,74,150,10,accent);
                    break;
                case Form.Spire: case Form.Pine: case Form.Cairn:
                    B(0,20,16,40,shade);
                    for (int i = 0; i < 4; i++)
                    {
                        float w = (4-i)*(form == Form.Spire ? 10 : 18);
                        B(i%2*5,23+21*i,w,24,i == 3 ? accent : body,form == Form.Cairn ? .12f : 0,0,w*.6f);
                    }
                    break;
                case Form.Broadleaf: case Form.Mushroom:
                    B(0,38,13,78,shade,-.09f);
                    B(4,78,93,19,body);
                    B(4,92,58,12,accent);
                    if (form == Form.Broadleaf)
                    {
                        B(-34,68,44,32,body,.24f); B(36,61,37,28,body,-.17f);
                    }
                    else for (int i=-1;i<=1;i++) B(i*25,69,4,17,accent);
                    break;
                case Form.Cactus: case Form.Coral:
                    B(0,47,17,94,body);
                    for (int i=-1;i<=1;i+=2)
                    {
                        B(i*13,40+i*10,32,11,body); B(i*25,55+i*10,11,38,body);
                        B(i*25,75+i*10,14,8,accent);
                        if (form == Form.Coral) B(i*37,54+i*10,8,32,accent,-i*.8f);
                    }
                    break;
                case Form.Pillar: case Form.Arch:
                    B(0,44,23,88,body); B(0,8,39,16,shade); B(0,80,28,6,accent);
                    if (form == Form.Arch) B(80,46,23,92,body);
                    B(form == Form.Arch ? 40 : 0,94,form == Form.Arch ? 124 : 46,14,body);
                    break;
                case Form.Stack: case Form.Tank:
                    float width = form == Form.Stack ? 23 : 63;
                    B(0,46,width,92,body); B(0,91,width+7,9,shade);
                    B(0,72,width+1,6,accent,0,0,22); B(0,16,width+4,10,shade,0,0,22);
                    B(12,97,11,9,body);
                    break;
                case Form.Dish: case Form.Antenna:
                    B(0,40,7,80,body); B(0,8,36,16,shade);
                    if (form == Form.Dish)
                    {
                        B(-12,72,42,10,body,-.78f); B(22,60,44,10,body,.16f);
                        B(13,78,4,40,body,-.41f); B(21,96,8,8,accent);
                    }
                    else
                    {
                        B(0,94,5,26,accent);
                        for (int i=0;i<3;i++) B(0,46+i*14,56-i*11,5,body);
                    }
                    break;
                case Form.Tower: case Form.Billboard:
                    bool sign = form == Form.Billboard;
                    B(0,44,sign ? 9 : 48,88,shade);
                    B(0,76,sign ? 80 : 54,42,body);
                    for (int i=0;i<3;i++) B(i*14,76,7,24,accent,-.35f,11,3);
                    break;
            }
        }
    }
}
