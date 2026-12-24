using Godot;
using System.Collections.Generic;
using System.Linq;
using Beam = GrindRail.Surface;

public sealed partial class PlaceholderModels
{
    private enum Form
    {
        Rubble, Grass, Fern, Shards, Scrap, Pipes, Vent, Spire, Broadleaf, Pine, Cactus,
        Coral, Kelp, Mushroom, Cairn, Pillar, Arch, Stack, Tank, Antenna, Dish, Tower, Billboard,
        Derrick, Dock, Palm, Windmill, Hoodoo, Fir, Tubes, Geode, Obelisk, Hotel,
        Drum, Snowbank, Stanchion
    }
    private record Pack(Form Edge, Form Scatter, Form Near, Form Landmark, params Beam[] Rails);
    private static readonly Dictionary<Biome, Pack> Packs = new()
    {
        [Biome.Industrial] = new(Form.Vent, Form.Scrap, Form.Tank, Form.Stack, Beam.Pipe, Beam.Girder, Beam.Ledge, Beam.Wall),
        [Biome.Station] = new(Form.Pipes, Form.Scrap, Form.Antenna, Form.Dish, Beam.Cable, Beam.Pipe, Beam.Ledge),
        [Biome.Jungle] = new(Form.Fern, Form.Grass, Form.Broadleaf, Form.Mushroom, Beam.Vine, Beam.Wall, Beam.Stone),
        [Biome.Hills] = new(Form.Grass, Form.Rubble, Form.Broadleaf, Form.Cairn, Beam.Girder, Beam.Vine, Beam.Wall),
        [Biome.Desert] = new(Form.Rubble, Form.Grass, Form.Cactus, Form.Spire, Beam.Pipe, Beam.Stone, Beam.Wall),
        [Biome.Mountain] = new(Form.Shards, Form.Rubble, Form.Pine, Form.Spire, Beam.Cable, Beam.IceShelf, Beam.Ledge),
        [Biome.Underwater] = new(Form.Coral, Form.Shards, Form.Kelp, Form.Coral, Beam.Pipe, Beam.Neon, Beam.Vine),
        [Biome.Caves] = new(Form.Shards, Form.Rubble, Form.Mushroom, Form.Spire, Beam.Stone, Beam.Neon, Beam.Ledge),
        [Biome.Ruins] = new(Form.Rubble, Form.Fern, Form.Pillar, Form.Arch, Beam.Wall, Beam.Stone, Beam.Vine),
        [Biome.City] = new(Form.Vent, Form.Pipes, Form.Billboard, Form.Tower, Beam.Neon, Beam.Ledge, Beam.Wall)
    };

    private Node3D _middle;
    private readonly ShaderMaterial _foliage = (ShaderMaterial)GD.Load<ShaderMaterial>("res://scripts/world/Scenery.tres").Duplicate();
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
            BuildVista(_middle,new(x,-152,-182),zone,haze,new Color(region.Ground),new Color(region.Accent));
            var batch = new Scenery(_foliage);
            batch.Draw(rng.Next(3) == 0 ? pack.Near : pack.Landmark,
                new(x, -260, -150), rng.Next(160, 312) / 100f,
                haze.Lerp(new Color(region.Ground), .36f), haze.Lerp(new Color(region.Accent), .24f));
            batch.Attach(_middle, _armor ??= ArmorMesh());
        }
    }

    internal WeatherState UpdateLandscape(Vector3 focus, RiderModel rider, float time, LevelTile tile, Biome previous, float fraction)
    {
        var zone = tile.Zone;
        float blend = tile.Transition ? Mathf.SmoothStep(0,1,fraction) : 1;
        var weather = _weather.Update(focus,rider.Position,time,previous,zone,blend);
        _vistaLights.SetShaderParameter("clock",_weather.SteadyLights ? 0 : time);
        _vistaLights.SetShaderParameter("power",.64f+.23f*weather.Cloud+.22f*weather.Fog-.18f*weather.Sun);
        _lighting.SetRegion(previous,zone,blend,weather);
        UpdateAmbientProps(focus,time,weather);
        _middle.Position = new(focus.X * .44f, focus.Y, 0);
        MoveDepthLayers(focus, time, zone);
        MoveLandmarks(focus,time,weather.Wind);
        _finishes.TryGetValue("grate",out var deck);
        _lighting.UpdateFixtures(focus,time,weather,deck);
        if (deck != null && weather.Rain > .001f)
            deck.SetShaderParameter("board",rider.BoardReflection);
        // Wrap a camera-sized band. Keep particles behind actors and smaller than pickups.
        var drift = zone switch
        {
            Biome.Mountain => new Vector2(13,-8), Biome.Desert => new Vector2(64,-4),
            Biome.Underwater => new Vector2(3,24), Biome.Jungle or Biome.Hills => new Vector2(18,-10),
            _ => new Vector2(-9,8)
        };
        for (int i = 0; i < 42; i++)
        {
            var offset = drift * time * (.55f + i%7*.13f);
            float x = Mathf.PosMod(i*307 + offset.X + _weather.WindTravel*.35f - focus.X*.8f, 960) - 480;
            float y = Mathf.PosMod(i*139 + offset.Y - focus.Y*.8f, 420) - 226;
            var size = Vector3.One * (.42f + i%4*.21f);
            if (zone == Biome.Desert) size.X *= 4;
            _motes.SetInstanceTransform(i,new(Basis.FromScale(size),focus+new Vector3(x+4*Mathf.Sin(i+time),y,-60)));
        }
        return weather;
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
        var batch = new Scenery(_foliage);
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
            if (tile.CrossingHint.Length > 0 || tile.Event != RideEvent.None || tile.Transition) continue;
            if (rng.Next(3) == 0)
                Landmark(view,batch,rng.Next(3) == 0 ? Signature(tile.Zone) : pack.Near,
                    Anchor(x,-76)+Vector3.Down*25, rng.Next(72,151)*.01f, shade, body);
            if (tile.NaturalGround) continue;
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
        if (!tile.NaturalGround) PlaceLights(view,tile,batch);
        PlaceAmbientProps(tile,batch);
        var name = tile.LeftGroundY > tile.RightGroundY ? "StairAscent" : "StairDescent";
        var dressing = batch.Attach(view,_armor ??= ArmorMesh(),stairs ? name : "DeckDressing");
        if (stairs) dressing.SetMeta("tile_index", (int)(tile.Position.X / MissionRoute.Width));
        return stairs;
    }

    private void BuildGrindSurface(Node3D root, GrindRail rail, float fragmentWidth = 0)
    {
        var style = Beam.Girder;
        var tint = Steel;
        if (rail.GetParent() is LevelTile tile)
        {
            var choices = Packs[tile.Zone].Rails;
            // Keep bends on one material, vary separate lines on the same tile.
            var first = rail;
            while (first.PrevRail is { } prev && prev.GetParent() == tile) first = prev;
            int index = tile.GetChildren().OfType<GrindRail>().TakeWhile(r => r != first)
                .Count(r => r.PrevRail?.GetParent() != tile);
            style = choices[(int)((uint)(TileSeed(tile)+index) % choices.Length)];
            if (rail.Finish != Beam.Auto)
                style = rail.Finish;
            else if (rail.Suspended)
                style = tile.Zone is Biome.Jungle or Biome.Hills or Biome.Underwater ? Beam.Vine : Beam.Rope;
            else if (style == Beam.Wall && tile.GetGroundYAt(first.Position.X)-first.Position.Y > 58)
                style = Beam.Ledge;
            tint = new Color(MissionRoute.Regions[(int)tile.Zone].Ground).Lerp(_wash,.2f);
            if (fragmentWidth == 0) AddBiomeTrim(root,rail,tile.Zone,style,tint);
        }
        if (fragmentWidth == 0) rail.RenderedFinish = style;
        float w = fragmentWidth > 0 ? fragmentWidth : rail.Width;
        // Leave the supporting wall and hanging trim out of the loose rail sections.
        if (fragmentWidth > 0 && style is Beam.Wall or Beam.Ledge or Beam.IceShelf or Beam.Vine or Beam.Rope)
            style = Beam.Girder;
        switch (style)
        {
            case Beam.Wall:
            case Beam.Ledge:
            case Beam.IceShelf:
            case Beam.Vine:
            case Beam.Rope:
                BuildGrindDetails(root,rail,style,tint);
                break;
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
        RailCap(root,w,rail.IsWorn);
        if (style is Beam.Girder or Beam.Neon or Beam.Pipe)
        {
            var fittings = new Scenery();
            for (float x = 24-w/2; x < w/2-10; x += 96)
            {
                fittings.Part(new(x,-5,6),new(11,7,2),Ink);
                fittings.Part(new(x,-5,7),new(6,2,1),tint.Lightened(.45f));
                for (int j=0; j<3; j++)
                    fittings.Part(new(x-12-j*4,-5,5),new(2,5,2),tint.Lightened(.23f),-.41f);
            }
            if (w > 34) fittings.Attach(root,_box,"RailClamps");
        }
    }

    // Keep all biome details below the contact strip, including on worn lines.
    private void AddBiomeTrim(Node3D root, GrindRail rail, Biome zone, Beam style, Color tint)
    {
        var trim = new Scenery();
        var accent = new Color(MissionRoute.Regions[(int)zone].Accent);
        bool hanging = style is Beam.Rope or Beam.Vine or Beam.Cable;
        float y = style switch { Beam.Wall => -21, Beam.Ledge or Beam.IceShelf => -12, _ => -7 };
        float z = style switch { Beam.Wall => 0, Beam.Ledge or Beam.IceShelf => 9, _ => 7 };
        if (rail.Width < 24) return;
        // Space fittings along a curved rope instead of repeating at every bend.
        if (rail.Suspended && rail.Width < 72 && rail.PrevRail != null && rail.NextRail != null &&
            rail.GetIndex()%3 != 0) return;
        int count = Mathf.Max(1, Mathf.RoundToInt(rail.Width / (hanging ? 112 : 92)));
        for (int i=0; i<count; i++)
        {
            var p = new Vector3(rail.Width*((i+.5f)/count-.5f), y, z);
            void Part(float x,float dy,float w,float h,Color color,float angle=0,float depth=0)
                => trim.Part(p+new Vector3(x,dy,depth),new(w,h,3),color,angle);
            switch (zone)
            {
                case Biome.Industrial: // hazard bands on the joint plates
                    Part(0,-2,24,10,Ink);
                    for (int j=-1;j<=1;j++) Part(j*6,-2,3,8,accent,-.4f,2);
                    break;
                case Biome.Station: // paired docking latches
                    Part(0,-2,24,7,Steel);
                    foreach (int s in new[]{-1,1})
                    {
                        Part(s*9,-3,5,12,Ice,0,2);
                        Part(s*4,-2,4,3,accent,0,2);
                    }
                    break;
                case Biome.Jungle:
                case Biome.Hills:
                    int leaves = zone == Biome.Jungle ? 5 : 3;
                    for (int j=0;j<leaves;j++)
                    {
                        float angle = (j-(leaves-1)*.5f)*.56f;
                        float length = zone == Biome.Jungle ? 18+j%2*7 : 10;
                        Part(Mathf.Sin(angle)*length*.5f,-Mathf.Cos(angle)*length*.5f,
                            6,length,tint.Lerp(accent,.3f+.12f*j),angle,j*.35f);
                    }
                    if (zone == Biome.Hills) Part(0,-2,5,5,Gold,.78f,2);
                    break;
                case Biome.Desert: // sun-bleached wraps with loose ends
                    Part(0,-1,13,9,tint.Lightened(.3f));
                    Part(-3,-8,4,17,accent,-.25f,2);
                    Part(5,-6,3,12,accent,.2f,2);
                    break;
                case Biome.Mountain:
                    Part(0,1,24,4,Ice);
                    for (int j=-1;j<=1;j++) Part(j*6,-4,4,8+(j+1)*3,Ice.Darkened(.1f),-.12f);
                    break;
                case Biome.Underwater: // branching coral
                    Part(0,-7,4,18,accent);
                    Part(-5,-9,4,13,accent.Darkened(.2f),-.8f);
                    Part(5,-13,4,14,accent,.72f);
                    Part(9,-18,5,5,Ice,.6f,1);
                    break;
                case Biome.Caves:
                    for (int j=-1;j<=1;j++)
                        Part(6*j,-6,6,j == 0 ? 20 : 12,accent.Darkened(.18f*(j+1)),j*.44f);
                    break;
                case Biome.Ruins:
                    Part(0,-4,14,14,tint.Darkened(.5f),Mathf.Pi/4);
                    Part(0,-4,9,9,accent,Mathf.Pi/4,2);
                    Part(0,-4,5,5,Ink,Mathf.Pi/4,4);
                    break;
                case Biome.City:
                    Part(0,-3,30,8,Ink);
                    for (int j=-1;j<=1;j++) Part(8*j,-3,5,4,j==1 ? Ice : accent,0,2);
                    break;
            }
        }
        trim.Attach(root,_box,"BiomeTrim");
    }

    private void BuildGrindDetails(Node3D root, GrindRail rail, Beam style, Color tint)
    {
        var parts = new Scenery();
        float w = rail.Width;
        var shade = tint.Darkened(.42f);
        var face = tint.Lightened(.25f);
        if (style == Beam.Wall)
        {
            // Recess the masonry behind the rider so the lower route stays readable.
            parts.Part(new(0,-23,-9),new(w,44,11),shade);
            parts.Part(new(0,-5,-5),new(w,7,18),face);
            for (int row=0; row<3; row++)
                for (float x = -w/2-24*(row%2); x < w/2; x+=48)
                {
                    float l = Mathf.Max(x,-w/2), r = Mathf.Min(x+48,w/2);
                    if (r-l > 2) parts.Part(new((l+r)/2,-14-row*12,-3),new(r-l-2,10,3),
                        row == 1 ? tint : tint.Lightened(.1f));
                }
        }
        else if (style is Beam.Ledge or Beam.IceShelf)
        {
            bool frost = style == Beam.IceShelf;
            parts.Part(new(0,-9,-5),new(w,14,21),shade);
            parts.Part(new(0,-5,-3),new(w,6,24),frost ? Ice : face);
            for (float x=20-w/2; x<w/2-16; x+=64)
            {
                if (frost)
                {
                    for (int j=0;j<3;j++)
                    {
                        float h = 8+Mathf.PosMod(x*7+j*13,21);
                        parts.Part(new(x+j*6,-14-h/2,1),new(5-j,h,5),Ice.Darkened(j*.16f),-.09f);
                    }
                }
                else
                {
                    parts.Part(new(x,-21,-4),new(29,6,12),tint,.7f);
                    parts.Part(new(x+9,-12,6),new(11,7,3),Ink);
                    parts.Part(new(x+9,-12,8),new(5,2,1),Cyan);
                }
            }
        }
        else
        {
            bool vine = style == Beam.Vine;
            var strand = vine ? new Color("539752").Lerp(tint,.55f) : new Color("cd8852").Lerp(tint,.45f);
            parts.Part(new(0,-4,0),new(w,6,7),Ink);
            for (float x=5-w/2; x<w/2-3; x+=9)
                parts.Part(new(x,-4,4),new(5,6,2),strand,-.52f);
            for (float x=25-w/2; x<w/2-10; x+=73)
            {
                float h = 12+Mathf.PosMod(x*3,21);
                parts.Part(new(x,-5,0),new(7,10,10),vine ? strand.Darkened(.3f) : Steel);
                parts.Part(new(x,-7-h/2,0),new(2,h,2),strand);
                if (vine)
                    for (int side=-1;side<=1;side+=2)
                        parts.Part(new(x+side*6,-h+side*4,1),new(14,6,5),strand.Lightened(.2f),-side*.55f);
                else
                    parts.Part(new(x,-7-h,0),new(5,6,5),Gold);
            }
        }
        parts.Attach(root,_box,style.ToString());
    }

    private void BuildBreakable(Node3D root, LootProp loot)
    {
        var body = loot.GetParent() is LevelTile tile
            ? new Color(MissionRoute.Regions[(int)tile.Zone].Ground).Lerp(_wash,.3f) : Steel;
        int variant = Mathf.Abs((int)loot.Position.X)%7;
        switch (loot.Type)
        {
            case LootType.Crate:
                Hull(root,default,new(31,24,17),Ink);
                Hull(root,new(0,0,1),new(28,21,17),body);
                for (int i=-1;i<=1;i++)
                    Box(root,new(i*4,0,9.5f),new(1.5f,15,1),Ink,variant%2==0 ? .28f : -.28f);
                foreach (int side in new[]{-1,1})
                {
                    Box(root,new(side*9,0,0),new(3,23,20),Gold);
                    Box(root,new(0,side*8,10),new(28,3,2),Steel);
                    Box(root,new(side*9,8,11),new(2,2,1),Ice);
                }
                Hull(root,new(0,0,10),new(10,10,2),Ink);
                Box(root,new(0,0,12),new(5,5,2),Gold,Mathf.Pi/4);
                Box(root,new(0,0,13.2f),new(2,2,1),Ice,Mathf.Pi/4);
                break;
            case LootType.Scrap:
                Box(root,new(0,-4,0),new(36,9,15),body);
                for (int i=-1; i<=1; i++)
                    Box(root,new(i*11,3,0),new(8,14,13),i == 0 ? Gold : Steel,i*.54f);
                Box(root,new(0,-3,8),new(34,3,2),Gold);
                var cog = new Node3D { Position = new(-8,5,10), Rotation = new(.18f,.3f,.36f) };
                root.AddChild(cog);
                Fit(cog,ScrapGear());
                for (int i=0;i<3;i++)
                    Hull(root,new(i*6,(i+variant)%3,10),new(6,6+i%3,4),i%2==0 ? Steel : body,.5f*i);
                break;
            case LootType.MineralPatch:
                Box(root,new(0,-4,0),new(24,10,16),body);
                for (int i=-1; i<=1; i++)
                {
                    Color ore = loot.OreColor(i+1);
                    Hull(root,new(i*7,3,0),new(6,i == 0 ? 21 : 13,7),ore,-i*.48f);
                    Strip(root,new(i*9,8,3.6f),new(1.4f,i==0 ? 9 : 4,1),ore.Lightened(.28f),-i*.48f);
                }
                for (int i=-1;i<=1;i++)
                    Hull(root,new(i*8,-3,8),new(9,9,7),body.Lightened(.16f),i*.42f);
                break;
        }
    }

    // Batch static, non-interactive pieces locally so offscreen tiles can be culled.
    private sealed class Scenery
    {
        private readonly List<(Transform3D Pose, Color Color, Color Bend)> _pieces = new();
        private readonly ShaderMaterial _foliage;
        private bool _flexible;

        public Scenery(ShaderMaterial foliage = null) => _foliage = foliage;
        public void Lamp(Vector3 center, float width, float height, Color tint, float angle = 0)
            => Part(center,new(width+10,height+10,1),tint,angle);
        public void Part(Vector3 center, Vector3 size, Color color, float angle = 0, Color bend = default)
        {
            var basis = new Basis(Vector3.Back, angle) * Basis.FromScale(size);
            _pieces.Add((new Transform3D(basis, center), color, bend));
        }

        public MultiMeshInstance3D Attach(Node3D parent, Mesh mesh, string name = "Landmark")
        {
            if (_pieces.Count == 0) return null;
            var batch = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                UseColors = true, UseCustomData = _flexible, Mesh = mesh, InstanceCount = _pieces.Count };
            for (int i = 0; i < _pieces.Count; i++)
            {
                batch.SetInstanceTransform(i, _pieces[i].Pose);
                batch.SetInstanceColor(i, _pieces[i].Color);
                if (_flexible) batch.SetInstanceCustomData(i,_pieces[i].Bend);
            }
            var instance = new MultiMeshInstance3D { Name = name, Multimesh = batch,
                MaterialOverride = _flexible ? _foliage : GD.Load<ShaderMaterial>("res://scripts/world/Scenery.tres"),
                ExtraCullMargin = _flexible ? 32 : 0,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            parent.AddChild(instance);
            return instance;
        }

        // Base pivot; silhouettes use a nominal 100-unit height.
        public void Draw(Form form, Vector3 p, float scale, Color body, Color accent, float slope = 0)
        {
            var shade = body.Darkened(.32f);
            var frame = slope == 0 ? Basis.Identity : new Basis(Vector3.Back,slope);
            float flex = form switch {
                Form.Grass or Form.Fern => .14f, Form.Palm => .08f, Form.Kelp => -.16f,
                Form.Pine or Form.Fir or Form.Broadleaf => .035f, _ => 0
            };
            bool plant = flex!=0 && _foliage!=null;
            _flexible |= plant;
            float phase = Mathf.PosMod(p.X*.014f,Mathf.Tau);
            void B(float x, float y, float w, float h, Color color, float tilt = 0, float z = 0, float depth = 20)
            {
                var offset = frame*new Vector3(x,y,z)*scale;
                // Height above root, nominal height, shared wave phase, flexibility.
                Color bend = plant ? new(offset.Y,100*scale,phase,flex) : default;
                Part(p+offset,new Vector3(w,h,depth)*scale,color,tilt+slope,bend);
            }
            switch (form)
            {
                case Form.Derrick:
                    B(0,44,7,88,body); B(19,84,104,5,body); B(-19,76,24,11,shade);
                    B(17,93,44,2,body,-.42f); B(0,93,4,22,body);
                    B(56,81,12,8,shade,0,0,12);
                    B(56,81,6,5,accent,0,7,2);
                    B(-13,83,13,9,accent,0,12,4);
                    for (int i=0;i<5;i++) B(0,10+i*15,18,3,shade,.65f);
                    for (int i=0;i<8;i++) B(-26+i*12,90,2,13,body,i%2==0 ? .85f : -.85f,2,4);
                    B(16,95,97,2,body,0,2,4);
                    break;
                case Form.Dock:
                    B(0,26,15,52,shade);
                    B(0,57,10,25,body);
                    B(0,65,16,16,shade,.785f,0,14);
                    B(0,65,10,10,accent,.785f,17,4);
                    B(0,65,5,5,shade,.785f,20,3);
                    break;
                case Form.Palm:
                    B(-4,38,8,82,shade,.14f);
                    for (int i=-3;i<=3;i++)
                    {
                        float a = i*.69f;
                        float x = -10+Mathf.Sin(a)*32, y = 76+Mathf.Cos(a)*32;
                        B(-10+Mathf.Sin(a)*16,76+Mathf.Cos(a)*16,11,34,body,-a,i*2,9);
                        float bend = a + Mathf.Sign(i)*.68f;
                        B(x+Mathf.Sin(bend)*11,y+Mathf.Cos(bend)*11,6,24,i%2==0 ? accent : body,-bend,i*2,7);
                        B(x-Mathf.Sin(a)*9,y-Mathf.Cos(a)*9,2,18,accent,-a,i*2+5,2);
                    }
                    B(-17,65,6,14,accent); B(-8,69,7,13,body);
                    break;
                case Form.Windmill:
                    B(0,33,8,66,body);
                    B(0,66,16,11,shade,0,0,20);
                    B(0,66,10,10,shade,.4f,17,6);
                    B(0,66,5,5,accent,.4f,21,3);
                    B(0,12,16,24,shade); B(0,22,19,3,accent,0,0,23);
                    break;
                case Form.Hoodoo:
                    B(0,31,32,66,body,.08f); B(3,67,42,21,shade);
                    B(0,85,64,19,body,-.08f); B(0,96,55,4,accent,-.08f);
                    B(0,9,52,18,body); B(0,26,38,5,shade);
                    B(-1,44,33,4,accent,.08f,11,3);
                    B(8,51,18,3,shade,.08f,11,3);
                    B(-19,12,22,27,shade,-.21f,8,16);
                    break;
                case Form.Fir:
                    B(0,50,6,100,shade);
                    for (int i=0;i<4;i++)
                        for (int side=-1;side<=1;side+=2)
                        {
                            float x = side*(13-3*i);
                            B(x,26+19*i,39-8*i,12,body,-side*.68f);
                            B(x,33+19*i,38-8*i,5,accent,-side*.68f);
                            B(x+side*7,22+19*i,4,12,accent,-side*.22f,9,4);
                        }
                    break;
                case Form.Tubes:
                    for (int i=-2;i<=2;i++)
                    {
                        float h = 68+24*Mathf.Cos(2.6f*i+.4f);
                        B(i*15,h/2,11,h,body,-i*.12f);
                        B(i*(15+.06f*h),h,15,6,accent,-i*.12f);
                        B(i*(15+.06f*h),h+3,9,3,shade,-i*.12f);
                        B(i*(15+.06f*h)-2,h-9,3,10,accent,-i*.12f,11,3);
                    }
                    break;
                case Form.Geode:
                    for (int i=-3;i<=3;i++)
                    {
                        float a = .34f*i, h = 90-12*Mathf.Abs(i);
                        B(Mathf.Sin(a)*h/2,Mathf.Cos(a)*h/2,13,h,body,-a,i*2);
                        B(Mathf.Sin(a)*h,Mathf.Cos(a)*h,9,9,accent,.785f-a,i*2);
                        B(Mathf.Sin(a)*h*.74f,Mathf.Cos(a)*h*.74f,3,h*.46f,accent,-a,i*2+11,3);
                    }
                    B(0,8,82,16,shade,0,12);
                    break;
                case Form.Obelisk:
                    B(0,8,45,16,shade); B(0,49,24,70,body);
                    B(0,84,17,17,body,.785f); B(0,48,3,49,accent,0,11,3);
                    B(0,65,11,11,shade,.785f,14,4); B(0,65,6,6,accent,.785f,17,3);
                    for (int j=0;j<3;j++) B(0,21+j*6,18-4*j,2,accent,0,12,3);
                    break;
                case Form.Hotel:
                    B(-9,48,32,96,body); B(16,32,24,64,shade);
                    B(-10,99,42,6,accent);
                    B(17,66,29,4,accent); B(-24,105,2,18,shade); B(-24,115,4,4,accent);
                    for (int i=0;i<6;i++)
                    {
                        B(-10,84-i*12,22,3,accent,0,11,3);
                        if (i>2) B(18,84-i*12,12,3,body,0,11,3);
                    }
                    break;
                case Form.Drum:
                    B(0,45,61,90,body,0,0,45);
                    for (int j=0;j<4;j++)
                        B(0,4+j*28,66,7,shade,0,0,49);
                    B(-14,46,15,17,accent,0,23,3);
                    B(-14,48,11,3,shade,0,25,2);
                    B(17,92,13,5,shade);
                    break;
                case Form.Snowbank:
                    for (int j=-2;j<=2;j++)
                    {
                        float h = 72-22*Mathf.Abs(j)+j*5;
                        B(j*36,h/2-6,52,h,body,0,j*3,38);
                        B(j*36,h-9,56,20,accent,-j*.16f,j*3,43);
                    }
                    break;
                case Form.Stanchion:
                    B(0,47,18,94,body);
                    B(0,12,32,24,shade,0,0,28);
                    B(0,93,26,12,shade,0,0,24);
                    B(0,82,21,7,accent,0,0,22);
                    B(0,51,5,42,shade,0,10,3);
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
                        // More joints on long stems keep the leaf bases on the
                        // same curve as the stalk when the current changes.
                        int sections = (form is Form.Kelp or Form.Fern) && scale>.4f ? 4 : 1;
                        for (int segment=0;segment<sections;segment++)
                        {
                            float t = h*(segment+.5f)/sections;
                            float stemWidth = w*(1-.32f*segment/sections);
                            B(i*9+Mathf.Sin(i*a)*t,Mathf.Cos(i*a)*t,stemWidth,
                                sections==1 ? h : h/sections+2,i%2==0 ? body : accent,-i*a,i*2,9);
                        }
                        if (form == Form.Shards) B(x*2-i*9,Mathf.Cos(i*a)*h,13,13,accent,.78f-i*a,i*2,9);
                        if (form is Form.Fern or Form.Kelp)
                            for (int j=0;j<3;j++)
                            {
                                float t = h*(.38f+.21f*j);
                                int side = j%2==0 ? 1 : -1;
                                B(i*9+Mathf.Sin(i*a)*t+side*8,Mathf.Cos(i*a)*t,7,21,
                                    j==2 ? accent : body,-i*a-side*.73f,i*2+4,5);
                            }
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
                        for (int s=-1;s<=1;s+=2)
                        {
                            B(s*15,49,6,47,shade,-s*.7f,0,8);
                            B(s*32,81,32,5,accent,-s*.16f,5,17);
                            B(s*25,54,14,14,shade,.52f,6,14);
                        }
                    }
                    else for (int i=-1;i<=1;i++)
                    {
                        B(i*25,66,4,17,accent);
                        B(i*25,81+i*3,9,6,accent,.22f*i,11,3);
                        B(i*25,57,6,6,accent,.785f,1,7);
                    }
                    break;
                case Form.Cactus: case Form.Coral:
                    B(0,47,17,94,body);
                    B(-4,49,3,78,shade,0,11,2);
                    B(0,94,12,10,accent,.78f);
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
                    for (int j=-1;j<=1;j++) B(j*6,44,2,54,shade,0,11,3);
                    B(0,72,8,8,accent,.78f,13,2);
                    if (form == Form.Arch)
                    {
                        B(17,75,6,40,shade,-.78f); B(63,75,6,40,shade,.78f);
                        B(40,89,14,17,accent,0,10,6);
                    }
                    break;
                case Form.Stack: case Form.Tank:
                    float width = form == Form.Stack ? 23 : 63;
                    B(0,46,width,92,body); B(0,91,width+7,9,shade);
                    B(0,72,width+1,6,accent,0,0,22); B(0,16,width+4,10,shade,0,0,22);
                    B(12,97,11,9,body);
                    B(-width*.28f,46,3,64,shade,0,11,3);
                    for (int j=0;j<6;j++) B(width*.24f,24+j*8,8,1.4f,shade,0,11,4);
                    B(width*.24f-4,44,1.4f,44,shade,0,11,4);
                    B(width*.24f+4,44,1.4f,44,shade,0,11,4);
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
                    B(0,76,sign ? 73 : 48,34,shade,0,11,3);
                    for (int i=-1;i<=1;i++) B(i*13,76,7,24,accent,-.35f,14,3);
                    if (!sign) for (int i=0;i<4;i++) B(0,12+i*11,31,3,body,0,11,3);
                    break;
            }
        }
    }
}
