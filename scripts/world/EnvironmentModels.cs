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
    private readonly ShaderMaterial _foliage = (ShaderMaterial)SurfaceMaps.Scenery.Duplicate();
    private readonly MultiMesh _motes = new() { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D };
    private int _landscapeSeed;
    private Color _wash;

    // The roof is visible up to half a screen beyond a change of biome.
    // Measure the taper in projected pixels on each parallax layer.
    private static float CaveDepth(MissionRoute route,int index,float x,float speed)
    {
        float width = MissionRoute.Width*speed;
        float distance = 430;
        for (int n=1;n<=Mathf.CeilToInt(430/width);n++)
        {
            if (index>=n && route.Segments[index-n].Zone!=Biome.Caves)
                distance = Mathf.Min(distance,x-(index-n+1)*width);
            if (index+n<route.Segments.Count && route.Segments[index+n].Zone!=Biome.Caves)
                distance = Mathf.Min(distance,(index+n)*width-x);
        }
        return Mathf.SmoothStep(164,430,distance);
    }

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
        var centers = BuildRegionalSkylines(route);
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
            // Keep large rock masses behind the observatory, arch and trees.
            // Compensate for the camera pitch so their bases stay on the ridge.
            var foot = zone is Biome.Mountain or Biome.Desert or Biome.Ruins
                ? new Vector3(x,-175,-282) : new Vector3(x,-152,-182);
            float ceiling = zone==Biome.Caves ? 167+181*(1-CaveDepth(route,index,x,.56f)) : 0;
            BuildVista(_middle,foot,centers[index],zone,haze,new Color(region.Ground),new Color(region.Accent),ceiling);
            var batch = new Scenery(_foliage,GroundFinish(zone));
            var shape = rng.Next(3) == 0 ? pack.Near : pack.Landmark;
            // Keep large spires behind the entire near ridge. Lower them by
            // the rise caused by the 13 degree view when moving farther back.
            var anchor = shape==Form.Spire ? new Vector3(x,-280,-258) : new Vector3(x,-260,-172);
            float scale = rng.Next(160,312)*.01f;
            // Leave breaks in the understory beneath the crowns and crystal ceiling.
            if (shape==Form.Mushroom) scale *= .78f;
            if (shape==Form.Arch) scale *= .81f;
            batch.Draw(shape,anchor,scale,
                haze.Lerp(new Color(region.Ground), .36f), haze.Lerp(new Color(region.Accent), .24f));
            var prop = batch.Attach(_middle, _armor ??= ArmorMesh());
            // The arch has broad feet. Keep the cactus, including its thorns
            // and flowers, in front of them without lifting it off the ground.
            if (shape==Form.Cactus) prop.Position = MissionView3D.RideBasis.Z*107;
        }
    }

    internal WeatherState UpdateLandscape(Vector3 focus, RiderModel rider, float time, LevelTile tile, Biome previous, float fraction)
    {
        var zone = tile.Zone;
        float blend = tile.Transition ? Mathf.SmoothStep(0,1,fraction) : 1;
        var weather = _weather.Update(focus,rider.Position,time,previous,zone,blend);
        float lightTime = _weather.SteadyLights ? 0 : time;
        UpdateHighlights(lightTime);
        _vistaLights.SetShaderParameter("clock",lightTime);
        _vistaLights.SetShaderParameter("power",.64f+.23f*weather.Cloud+.22f*weather.Fog-.18f*weather.Sun);
        _lighting.SetRegion(previous,zone,blend,weather);
        float motionTime = _weather.ReducedMotion ? 0 : time;
        UpdateAmbientProps(focus,motionTime,weather,zone);
        MoveDepthLayers(focus, rider.Position.Y, motionTime, zone);
        MoveLandmarks(focus,time,weather.Wind);
        _finishes.TryGetValue(FinishMap.Grate,out var deck);
        _lighting.UpdateFixtures(focus,lightTime,weather,deck);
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
            var offset = drift * motionTime * (.55f + i%7*.13f);
            float x = Mathf.PosMod(i*307 + offset.X + _weather.WindTravel*.35f - focus.X*.8f, 960) - 480;
            float y = Mathf.PosMod(i*139 + offset.Y - focus.Y*.8f, 420) - 226;
            var size = Vector3.One * (.42f + i%4*.21f);
            if (zone == Biome.Desert) size.X *= 4;
            _motes.SetInstanceTransform(i,new(Basis.FromScale(size),focus+new Vector3(x+4*Mathf.Sin(i+motionTime),y,-60)));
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
        var batch = new Scenery(_foliage,GroundFinish(tile.Zone));
        bool stairs = false;
        bool split = tile.HasNode("UpperPlatform");
        Vector3 Anchor(float x, float z) => new(tile.Position.X+x, -tile.Position.Y-tile.GetGroundYAt(x), z);
        Vector3 Base(float x,float z) => split ? new(tile.Position.X+x,-tile.Position.Y-tile.LeftGroundY,z) : Anchor(x,z);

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
            // Sink the downhill end of each tuft or scree pile into its own
            // shoulder. A gap or the end of a bridge has no common tangent.
            float slope = ScatterSlope(tile,x);
            batch.Draw(rng.Next(2) == 0 ? pack.Scatter : pack.Edge, p+Vector3.Down*(6+4*Mathf.Abs(slope)),
                rng.Next(14,31)*.01f, body, body.Lerp(trim,.36f),slope);
            if (tile.CrossingHint.Length > 0 || tile.Event != RideEvent.None || tile.Transition) continue;
            if (rng.Next(3) == 0)
            {
                var foot = Base(x,-94)+Vector3.Down*25;
                var form = rng.Next(3) == 0 ? Signature(tile.Zone) : pack.Near;
                float scale = rng.Next(72,151)*.01f;
                // Upright outcrops have a wider base than a trunk. Bury the
                // downhill side without pitching the whole formation over.
                if (!split && form is Form.Hoodoo or Form.Geode or Form.Tubes or Form.Obelisk or Form.Pillar)
                {
                    float radius = (form==Form.Geode ? 31 : 21)*scale;
                    float low = Mathf.Max(tile.GetGroundYAt(x-radius),tile.GetGroundYAt(x+radius));
                    foot.Y = Mathf.Min(foot.Y,-tile.Position.Y-low-25);
                }
                Landmark(view,batch,form,foot,scale,shade,body);
                if (scale>=1 && form is (Form.Broadleaf or Form.Palm))
                    ExposedRoots(batch,new(foot.X,foot.Y+25,0),slope,scale*.79f);
            }
            if (tile.NaturalGround) continue;
            if (rng.Next(3) == 0)
                batch.Draw(pack.Edge, Base(x,24)+Vector3.Down*6, .12f, shade, body,slope);
            if (rng.Next(6) == 0 && !RockBed(tile) && Mathf.Abs(tile.GetGroundYAt(x+32)-tile.GetGroundYAt(x-32)) < 24)
            {
                var foot = Base(x,89)+Vector3.Down*94;
                batch.Part(foot+Vector3.Down*5,new(116,12,34),Ink);
                batch.Part(foot+new Vector3(0,-274,0),new(26,548,24),Ink,finish:FinishMap.Panel);
                batch.Part(foot+new Vector3(0,-3,17),new(112,3,3),shade);
                for (int side=-1;side<=1;side+=2)
                {
                    batch.Part(foot+new Vector3(side*29,-28,0),new(8,57,13),Ink,-side*.72f);
                    batch.Part(foot+new Vector3(side*44,-7,18),new(5,5,3),body,.785f);
                    batch.Part(foot+new Vector3(side*9,-75,12),new(3,130,3),shade);
                }
                batch.Part(foot+new Vector3(0,-49,0),new(34,9,30),Ink);
                batch.Part(foot+new Vector3(0,-49,16),new(29,5,4),shade);
                for (int i=-2;i<=2;i++)
                    batch.Part(foot+new Vector3(i*5,-49,19),new(2.5f,5,2),body,-.44f,finish:FinishMap.Copper);
                for (int j=0;j<4;j++)
                    batch.Part(foot+new Vector3(0,-18-j*6,14),new(12,3,4),shade,finish:FinishMap.Grate);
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

    private static float ScatterSlope(LevelTile tile,float x)
    {
        float left = tile.GetGroundYAt(x-10), right = tile.GetGroundYAt(x+10);
        return left == -1 || right == -1 || Mathf.Abs(left-right)>28 ? 0 : Mathf.Atan2(left-right,20);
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
                Box(root,new(0,-6,0),new(w,12,11),tint,finish:FinishMap.Masonry);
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
                    float sway = .18f*Mathf.Sin(p.X*.07f);
                    for (int j=0;j<leaves;j++)
                    {
                        float angle = (j-(leaves-1)*.5f)*.61f+sway;
                        float length = (zone == Biome.Jungle ? 19+j%2*7 : 11)+3*Mathf.Sin(i*7+j);
                        var axis = new Vector3(Mathf.Sin(angle),-Mathf.Cos(angle),0);
                        trim.Leaves.Part(p+axis*(length*.45f)+Vector3.Back*(2+j*.48f),
                            new(8,length,4),tint.Lerp(accent,.25f+.14f*j),angle+Mathf.Pi);
                    }
                    Part(0,-1,5,4,tint.Darkened(.27f),sway,5);
                    if (zone == Biome.Hills) Part(0,-2,5,5,Gold,.78f,2);
                    break;
                case Biome.Desert: // sun-bleached wraps with loose ends
                    Part(0,-1,13,9,tint.Lightened(.3f));
                    Part(-3,-8,4,17,accent,-.25f,2);
                    Part(5,-6,3,12,accent,.2f,2);
                    break;
                case Biome.Mountain:
                    Part(0,1,24,4,Ice);
                    for (int j=-1;j<=1;j++)
                    {
                        float h = 10+(j+1)*3;
                        trim.Shards.Part(p+new Vector3(j*6,-h*.5f,0),new(5,h,5),Ice.Darkened(.1f),Mathf.Pi-.12f,finish:FinishMap.Ice);
                    }
                    break;
                case Biome.Underwater: // branching coral
                    Part(0,-7,4,18,accent);
                    Part(-5,-9,4,13,accent.Darkened(.2f),-.8f);
                    Part(5,-13,4,14,accent,.72f);
                    Part(9,-18,5,5,Ice,.6f,1);
                    Part(-9,-15,4,5,accent.Lightened(.45f),-.28f,1);
                    trim.Leaves.Part(p+new Vector3(-2,-16,3),new(5,13,4),tint.Lerp(accent,.45f),3.5f);
                    break;
                case Biome.Caves:
                    for (int j=-1;j<=1;j++)
                        trim.Shards.Part(p+new Vector3(5*j,-7,j),new(7,j == 0 ? 22 : 15,6),
                            accent.Darkened(.18f*(j+1)),Mathf.Pi+j*.44f);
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
        trim.Attach(root,_armor ??= ArmorMesh(),"BiomeTrim");
    }

    private void BuildGrindDetails(Node3D root, GrindRail rail, Beam style, Color tint)
    {
        var parts = new Scenery(finish:style switch
        {
            Beam.IceShelf => FinishMap.Ice, Beam.Wall => FinishMap.Masonry,
            Beam.Vine => FinishMap.Bark, Beam.Rope => FinishMap.Carbon, _ => FinishMap.Alloy
        });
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
                        parts.Shards.Part(new(x+j*6,-14-h/2,1),new(6-j,h,5),Ice.Darkened(j*.16f),Mathf.Pi-.09f,finish:FinishMap.Ice);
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
                        parts.Leaves.Part(new(x+side*6,-h+side*4,1),new(7,16,5),strand.Lightened(.2f),Mathf.Pi+side*.95f);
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
        var details = new Scenery(finish:loot.Type==LootType.MineralPatch ? FinishMap.Crystal : FinishMap.Alloy);
        switch (loot.Type)
        {
            case LootType.Crate:
                Hull(root,default,new(31,24,17),Ink);
                Hull(root,new(0,0,1),new(28,21,17),body,finish:FinishMap.Panel);
                for (int i=-1;i<=1;i++)
                    Box(root,new(i*4,0,9.5f),new(1.5f,15,1),Ink,variant%2==0 ? .28f : -.28f);
                foreach (int side in new[]{-1,1})
                {
                    Box(root,new(side*9,0,0),new(3,24.6f,20),Gold);
                    Box(root,new(0,side*8,10),new(28,3,2),Steel);
                    for (int end=-1;end<=1;end+=2)
                    {
                        var buckle = new Vector3(side*9,end*7,11.5f);
                        details.Part(buckle,new(5,4,2),Ink);
                        details.Part(buckle+Vector3.Back,new(3.6f,2.8f,1),ArmorDetails.Alloy);
                        details.Part(buckle+Vector3.Back*1.6f,new(2,.8f,1),Ink);
                        details.Part(new(side*13,end*7,11),new(1.5f,1.5f,2),ArmorDetails.Brass,.78f);
                    }
                    details.Part(new(side*13,0,9),new(2,9,3),Steel);
                    for (int j=-1;j<=1;j++)
                        details.Part(new(side*13,j*2,11),new(1.5f,.8f,1),Ink,-.26f);
                    details.Part(new(side*5,0,11),new(2,6,1.5f),ArmorDetails.Iron);
                    details.Part(new(side*4,10,1),new(1.8f,4,5),Ink);
                }
                details.Part(new(0,12,1),new(9,1.6f,4),ArmorDetails.Alloy);
                details.Part(new(0,8,11),new(10,1.5f,1),Ink);
                for (int j=-1;j<=1;j++)
                    details.Part(new(j*2.5f,8,12),new(1.2f,1.3f,1),Gold,-.38f,finish:FinishMap.Copper);
                Hull(root,new(0,0,10),new(10,10,2),Ink);
                Box(root,new(0,0,12),new(5,5,2),Gold,Mathf.Pi/4);
                Box(root,new(0,0,13.2f),new(2,2,1),Ice,Mathf.Pi/4);
                break;
            case LootType.Scrap:
                Box(root,new(0,-4,0),new(36,9,15),body,finish:FinishMap.Copper);
                for (int i=-1; i<=1; i++)
                    Box(root,new(i*11,3,0),new(8,14,13),i == 0 ? Gold : Steel,i*.54f);
                Box(root,new(0,-3,8),new(34,3,2),Gold);
                details.Part(new(0,-6,8),new(34,3,2),Ink);
                for (int j=-2;j<=2;j++)
                    details.Part(new(j*6,-6,9),new(3,1.5f,1),ArmorDetails.Alloy);
                for (int j=-1;j<=1;j++)
                    details.Part(new(10+j*2,7-j,7),new(1,7,2),ArmorDetails.Brass,.54f);
                details.Part(new(0,8,7),new(6,3,2),Ink);
                details.Part(new(0,8,8),new(4,1,1),Ice);
                var cog = new Node3D { Position = new(-8,5,10), Rotation = new(.18f,.3f,.36f) };
                root.AddChild(cog);
                Fit(cog,ScrapGear());
                for (int i=0;i<3;i++)
                {
                    Hull(root,new(i*6,(i+variant)%3,10),new(6,6+i%3,4),i%2==0 ? Steel : body,.5f*i);
                    var end = new Vector3(i*6,(i+variant)%3,12.5f);
                    details.Part(end,new(4.5f,4.5f,1.5f),ArmorDetails.Alloy,.45f*i);
                    details.Part(end+Vector3.Back,new(3,3,1),Ink,.45f*i);
                }
                break;
            case LootType.MineralPatch:
                Box(root,new(0,-4,0),new(24,10,16),body,finish:FinishMap.Basalt);
                for (int i=-1; i<=1; i++)
                {
                    Color ore = loot.OreColor(i+1);
                    float angle = -i*.48f;
                    float h = i==0 ? 22 : 15+i*2;
                    var center = new Vector3(i*7,3,0);
                    Hull(root,center,new(8,h,8),ore,angle,FinishMap.Crystal).Mesh = Quartz;
                    Strip(root,center+new Vector3(-1,1,3.5f).Rotated(Vector3.Back,angle),
                        new(1,h*.43f,1),ore.Lightened(.28f),angle);
                    details.Part(new(i*6+2,2,5),new(4,8+i,4),ore.Lightened(.2f),.34f-i*.53f);
                    details.Part(new(i*7,-3+i,12),new(2.5f,4+i,2),ore,-i*.6f+.21f);
                }
                for (int i=-1;i<=1;i++)
                    Hull(root,new(i*8,-3,8),new(9,9+i,7),body.Lightened(.16f),i*.42f,FinishMap.Basalt);
                details.Attach(root,Quartz,"OreSplinters");
                return;
        }
        details.Attach(root,_armor,"SalvageHardware");
    }

    // Batch static, non-interactive pieces locally so offscreen tiles can be culled.
    private sealed class Scenery
    {
        private readonly List<(Transform3D Pose, Color Color, Color Bend)> _pieces = new();
        private readonly ShaderMaterial _foliage;
        private readonly FinishMap _finish;
        private bool _flexible;
        private Scenery _leaves, _shards, _crowns, _rocks, _stems, _sprigs, _sponges;
        public Scenery Leaves => _leaves ??= new(_foliage,FinishMap.Leaf);
        public Scenery Shards => _shards ??= new(_foliage,FinishMap.Crystal);
        private Scenery Crowns => _crowns ??= new(_foliage,FinishMap.Leaf);
        private Scenery Stems => _stems ??= new(_foliage,FinishMap.Leaf);
        private Scenery Sprigs => _sprigs ??= new(_foliage,FinishMap.Moss);
        private Scenery Sponges => _sponges ??= new(_foliage,FinishMap.Reef);
        public Scenery Rocks => _rocks ??= new(_foliage,FinishMap.Basalt);

        public Scenery(ShaderMaterial foliage = null, FinishMap finish = FinishMap.Alloy)
        {
            _foliage = foliage;
            _finish = finish;
        }
        public void Lamp(Vector3 center, float width, float height, Color tint, float angle = 0)
            => Part(center,new(width+10,height+10,1),tint,angle);
        public void Branch(Vector3 a,Vector3 b,float width,Color wood,FinishMap finish=FinishMap.Bark)
        {
            var d = b-a;
            float length = d.Length();
            if (length<.01f) return;
            // Aim the local X axis along the limb, overlapping at each joint.
            Part((a+b)*.5f,new(length+width*.8f,width,width*1.2f),wood,
                Mathf.Atan2(d.Y,d.X),finish:finish,yaw:-Mathf.Asin(d.Z/length));
        }

        public void Part(Vector3 center, Vector3 size, Color color, float angle = 0, Color bend = default,
            FinishMap? finish = null, float yaw = 0)
        {
            var basis = new Basis(Vector3.Back, angle);
            if (yaw!=0) basis *= new Basis(Vector3.Up,yaw);
            basis *= Basis.FromScale(size);
            _flexible |= bend.A != 0;
            _pieces.Add((new Transform3D(basis, center), SurfaceMaps.WithFinish(color,finish ?? _finish), bend));
        }

        public MultiMeshInstance3D Attach(Node3D parent, Mesh mesh, string name = "Landmark")
        {
            // Keep specialized silhouettes in the same local space and culling group.
            var root = AttachPieces(parent,mesh,name);
            void Group(Scenery pieces, Mesh shape, string label)
            {
                var batch = pieces.AttachPieces(root ?? parent,shape,root == null ? name : label);
                root ??= batch;
            }
            if (_leaves != null) Group(_leaves,Leaf,"Leaves");
            if (_shards != null) Group(_shards,Quartz,"Shards");
            if (_crowns != null) Group(_crowns,Canopy,"Crowns");
            if (_rocks != null) Group(_rocks,Boulder,"Boulders");
            if (_stems != null) Group(_stems,CactusStem,"CactusStems");
            if (_sprigs != null) Group(_sprigs,Sprig,"EvergreenSprigs");
            if (_sponges != null) Group(_sponges,Sponge,"SpongeTubes");
            return root;
        }

        private MultiMeshInstance3D AttachPieces(Node3D parent, Mesh mesh, string name)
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
                MaterialOverride = _flexible ? _foliage : SurfaceMaps.Scenery,
                ExtraCullMargin = _flexible ? 32 : 0,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            parent.AddChild(instance);
            return instance;
        }

        // Base pivot; silhouettes use a nominal 100-unit height.
        public void Draw(Form form, Vector3 p, float scale, Color body, Color accent, float slope = 0)
        {
            float flex = form switch {
                Form.Grass or Form.Fern => .14f, Form.Palm => .08f, Form.Kelp => -.16f,
                Form.Pine or Form.Fir or Form.Broadleaf => .035f, _ => 0
            };
            bool plant = flex!=0 && _foliage!=null;
            float phase = Mathf.PosMod(p.X*.014f,Mathf.Tau);
            float variant = Mathf.Sin(p.X*.27f+p.Z*.31f);
            float habit = Mathf.Sin(p.X*.079f+p.Y*.263f-p.Z*.17f);
            float spread = Mathf.Cos(p.X*.47f-p.Y*.065f);
            float facing = 1;
            bool wild = flex!=0 || form is Form.Shards or Form.Rubble or Form.Spire or Form.Mushroom or
                Form.Hoodoo or Form.Cactus or Form.Coral or Form.Cairn or Form.Tubes or Form.Geode;
            if (wild)
            {
                // Vary the whole plant around its root. Keep the size of close
                // foreground scatter bounded so that it cannot mask the board.
                facing = spread>0 ? 1 : -1;
                scale *= p.Z>0 ? .9f+.1f*habit : 1+.19f*habit;
                slope += (form is Form.Rubble or Form.Shards ? .27f : .13f)*variant;
                body = body.Lerp(accent,.09f+.09f*habit).Darkened(.055f*(1+spread));
                accent = accent.Lerp(body,.13f-.13f*variant);
            }
            var shade = body.Darkened(.32f);
            var frame = new Basis(Vector3.Back,slope);
            var highlight = accent.Lerp(Ice,.24f);
            var surface = form switch
            {
                Form.Grass or Form.Fern or Form.Kelp or Form.Cactus or Form.Mushroom => FinishMap.Leaf,
                Form.Palm or Form.Broadleaf or Form.Pine or Form.Fir => FinishMap.Bark,
                Form.Coral or Form.Tubes => FinishMap.Reef,
                Form.Shards or Form.Geode => FinishMap.Crystal,
                Form.Rubble or Form.Cairn or Form.Spire => _finish is FinishMap.Sandstone or FinishMap.Ice or FinishMap.Masonry
                    ? _finish : FinishMap.Basalt,
                Form.Pillar or Form.Arch or Form.Obelisk => FinishMap.Masonry,
                Form.Hoodoo => FinishMap.Sandstone, Form.Snowbank => FinishMap.Ice,
                Form.Scrap or Form.Pipes or Form.Drum => FinishMap.Copper,
                Form.Tank or Form.Tower or Form.Hotel or Form.Stack => FinishMap.Panel,
                _ => FinishMap.Enamel
            };
            // Compress only the depth of large plants behind the weather plane.
            // Moving machinery retains the full scale of its matching joints.
            float thickness = wild && p.Z < -50 ? Mathf.Min(scale,(-p.Z-50)/62) : scale;
            void B(float x, float y, float w, float h, Color color, float tilt = 0, float z = 0, float depth = 20,
                Scenery shape = null, FinishMap? finish = null,float yaw=0)
            {
                var offset = frame*new Vector3(facing*x*scale,y*scale,z*thickness);
                if (yaw!=0 && p.Z < -50)
                {
                    float reach = .55f*(Mathf.Abs(Mathf.Sin(yaw))*w*scale+Mathf.Abs(Mathf.Cos(yaw))*depth*thickness);
                    offset.Z = Mathf.Min(offset.Z,-50-p.Z-reach);
                }
                // Height above root, nominal height, shared wave phase, flexibility.
                Color bend = plant ? new(offset.Y,100*scale,phase,flex) : default;
                (shape ?? this).Part(p+offset,new Vector3(w*scale,h*scale,depth*thickness),color,facing*tilt+slope,bend,
                    finish ?? (shape == null ? surface : null),yaw*facing);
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
                    for (int i=0;i<5;i++)
                        B(-15+i*17,90,2,19,shade,i%2==0 ? 1.05f : -1.05f,4,3);
                    B(-20,85,19,6,accent,0,11,3);
                    B(-20,85,2,7,body,0,13,2);
                    for (int s=-1;s<=1;s+=2)
                    {
                        B(s*7,38,3,79,body,0,5,6);
                        B(s*7,15,6,29,shade,s*.33f,4,9);
                        B(s*5,69,4,6,accent,0,11,3);
                    }
                    B(-21,76,18,2,body,0,10,2);
                    B(0,48,19,6,body,0,10,3);
                    B(0,48,12,2,accent,0,12,1);
                    break;
                case Form.Dock:
                    B(0,26,15,52,shade);
                    B(0,57,10,25,body);
                    B(0,65,16,16,shade,.785f,0,14);
                    B(0,65,10,10,accent,.785f,17,4);
                    B(0,65,5,5,shade,.785f,20,3);
                    B(0,12,28,22,shade);
                    for (int s=-1;s<=1;s+=2)
                    {
                        B(s*8,24,4,44,body,s*.13f,4,8);
                        B(s*12,17,3,25,shade,s*.41f,4,7);
                    }
                    for (int j=0;j<4;j++) B(0,10+j*6,10,2,j==2 ? accent : body,0,11,3);
                    break;
                case Form.Palm:
                    var wood = body.Lerp(new Color("80503c"),.58f);
                    for (int j=0;j<7;j++)
                    {
                        float y = 5+j*11;
                        float x = -y*.13f+spread*6*Mathf.Sin(y*.041f);
                        float angle = .13f-spread*.24f*Mathf.Cos(y*.041f);
                        B(x,y,14-j,17,wood,angle,0,13);
                        B(x,y-4,15-j,4,wood.Lightened(.18f),angle,0,15);
                    }
                    for (int i=-3;i<=3;i++)
                    {
                        float a = i*(.61f+.1f*spread)+variant*.19f;
                        float len = 35+9*Mathf.Sin(habit*4+i*2);
                        float x = -10+Mathf.Sin(a)*len, y = 76+Mathf.Cos(a)*len;
                        B((x-10)/2,(y+76)/2,17,len+10,body,-a,i*2,9,Leaves,yaw:.44f*variant);
                        float bend = a + Mathf.Sign(i)*(.74f+.21f*habit);
                        B(x+Mathf.Sin(bend)*9,y+Mathf.Cos(bend)*9,12,28,i%2==0 ? accent : body,-bend,i*2,7,Leaves);
                        for (int j=0;j<4;j++)
                        {
                            float t = len*(.25f+j*.21f);
                            B(-10+Mathf.Sin(a)*t,70+Mathf.Cos(a)*t,7,23-j*2,
                                j==1 ? accent : body,.28f*i+Mathf.Pi,i*2+4,6,Leaves,yaw:j*.38f-.6f);
                        }
                    }
                    for (int j=0;j<3;j++)
                        B(-17+j*6,68-j%2*6,9,13,wood.Lightened(.15f),.3f*j,7,9,Crowns,FinishMap.Bark);
                    break;
                case Form.Windmill:
                    B(0,33,8,66,body);
                    B(0,66,16,11,shade,0,0,20);
                    B(0,66,10,10,shade,.4f,17,6);
                    B(0,66,5,5,accent,.4f,21,3);
                    B(0,12,16,24,shade); B(0,22,19,3,accent,0,0,23);
                    B(-3,42,2,39,accent,0,10,2);
                    for (int j=0;j<3;j++) B(0,31+j*10,10,2,shade,0,0,22);
                    for (int j=-1;j<=1;j++) B(j*4,12,2,7,body,-.21f,11,3);
                    break;
                case Form.Hoodoo:
                    // Keep the core behind the projecting bands. Different
                    // neck heights and cap widths break up adjacent stacks.
                    int beds = habit<-.44f ? 6 : habit>.68f ? 8 : 7;
                    float rise = (77+9*variant)/(beds-1);
                    B(0,33,24,111,shade,variant*.035f,-6,20,Rocks,surface,habit);
                    for (int j=0;j<beds;j++)
                    {
                        float t = (float)j/(beds-1);
                        float neck = Mathf.Abs(t-.57f-spread*.18f);
                        float w = 27+7*Mathf.Cos(j+variant)+neck*43;
                        if (j==beds-1) w += 12+9*spread;
                        float x = 4*Mathf.Sin(j*.81f)+5*t*habit;
                        float y = 7+j*rise;
                        float a = variant*.11f+.09f*Mathf.Sin(j*4+spread);
                        B(x,y,w,rise*1.94f,j%3==1 ? shade : body,a,0,w*.87f,Rocks,surface,j*1.4f);
                        B(x-2,y+5,w+3,8,j==beds-1 ? accent : body.Lightened(.13f),a,3,w*.81f,Rocks,surface,j*.8f);
                    }
                    B(-19,12,34,37,shade,-.21f,8,26,Rocks,surface,habit);
                    break;
                case Form.Fir: case Form.Pine:
                    var trunk = body.Lerp(new Color("624139"),.68f);
                    B(0,49,9,103,trunk,0,0,11);
                    for (int j=-1;j<=1;j+=2)
                        B(j*5,8,4,25,trunk.Lightened(.12f),j*.42f,3,6);
                    bool snowy = form==Form.Fir;
                    var needles = body.Lerp(new Color("216054"),.63f);
                    var snow = accent.Lerp(Ice,.59f);
                    int tiers = habit<-.53f ? 4 : habit>.64f ? 6 : 5;
                    for (int i=0;i<tiers;i++)
                    for (int side=-1;side<=1;side+=2)
                    {
                        float tier = (float)i/(tiers-1);
                        float curl = Mathf.Sin(i*3.7f+side*2+variant*6);
                        float reach = (39-tier*24+variant*side*4)*(.89f+spread*.24f+.12f*curl);
                        float angle = .43f+.22f*tier+side*variant*.14f;
                        float y = 42+tier*52+side*3*habit+curl*2;
                        float x = side*reach*.5f;
                        float drop = reach*(.68f+.16f*curl+.13f*tier);
                        float tilt = -side*Mathf.Atan2(drop,reach);
                        float span = new Vector2(reach,drop).Length();
                        B(x,y-drop*.5f,span+3,4,trunk,tilt,0,8);
                        for (int j=0;j<5;j++)
                        {
                            float t = j*.18f;
                            float a = angle+.18f*j+.11f*curl;
                            float length = 27-tier*10-j*1.6f+2*curl;
                            B(side*(reach*t+Mathf.Sin(a)*length*.34f),y-drop*t-Mathf.Cos(a)*length*.34f,
                                16-i,length,j%2==0 ? needles : needles.Darkened(.18f),
                                Mathf.Pi+side*a,j%3*3,16,Sprigs,yaw:Mathf.Sin(j*7+i)*.71f);
                        }
                        if (snowy)
                        {
                            // Wind leaves the ends of some boughs bare, and
                            // piles an uneven lip of snow on the sheltered side.
                            float cover = .83f+.17f*curl;
                            B(x*cover,y-drop*.5f*cover+4,span*cover+7,9+3*curl,snow,tilt,6,19,Crowns,FinishMap.Ice);
                            if (curl>-.32f)
                            {
                                B(side*reach*.64f,y-drop*.64f+5,14,11,snow,tilt*.46f,10,14,Crowns,FinishMap.Ice);
                                B(side*reach*.8f,y-drop*.81f,5,16-i*2,snow,Mathf.Pi+side*.11f,11,5,Shards,FinishMap.Ice);
                            }
                        }
                        else B(x,y-drop*.5f+3,13,span+7,needles.Lightened(.15f),tilt-side*Mathf.Pi/2,5,13,Sprigs);
                        if (curl<-.52f && tier<.68f)
                            B(x*1.49f,y-drop*.75f-8,5,11,trunk.Lightened(.25f),side*.26f,10,6,Crowns,FinishMap.Bark);
                    }
                    if (snowy) B(0,95,14,20,snow,0,0,16,Shards,FinishMap.Ice);
                    else B(0,97,17,29,needles,0,0,16,Sprigs);
                    break;
                case Form.Tubes:
                    // Each tube grows out of the encrusted base at its own angle.
                    var colony = new Color(habit<-.28f ? "579dcc" : habit<.52f ? "a063a4" : "c25657");
                    var lip = new Color(habit<-.28f ? "61e5c4" : habit<.52f ? "f59eb8" : "ffb85d");
                    for (int i=-2;i<=2;i++)
                    {
                        float wave = Mathf.Cos(2.6f*i+.4f+variant*3);
                        float h = 70+26*wave-4*i*i;
                        float w = 23+4*Mathf.Sin(i*4+habit);
                        float tilt = i*(.16f+.06f*spread)+variant*.17f;
                        var axis = new Vector2(Mathf.Sin(tilt),Mathf.Cos(tilt));
                        var foot = new Vector2(i*9,-6);
                        var tint = colony.Lerp(lip,.69f+.15f*wave).Lerp(accent,.13f);
                        if (p.Z>0) tint = tint.Darkened(.44f);
                        float z = 6*Mathf.Sin(i*2+spread);
                        var mid = foot+axis*(h*.5f+2);
                        B(mid.X,mid.Y,w,h+5,tint,-tilt,z,w,Sponges,yaw:wave*.86f);
                        B(foot.X,foot.Y+4,31,28,body,tilt,z,28,Rocks,surface,i+habit);
                    }
                    break;
                case Form.Geode:
                    for (int i=-3;i<=3;i++)
                    {
                        float a = .31f*i+.09f*variant, h = 96-12*Mathf.Abs(i)+9*Mathf.Sin(i*4+variant);
                        B(Mathf.Sin(a)*h/2,Mathf.Cos(a)*h/2,18,h,i%2==0 ? body : accent,-a,i*2,18,Shards);
                        B(Mathf.Sin(a)*h*.48f-2,Mathf.Cos(a)*h*.48f,2,h*.42f,highlight,-a,i*2+7,2);
                        B(Mathf.Sin(a)*h*.24f+6,Mathf.Cos(a)*h*.24f,11,h*.43f,accent,-a-.18f,13,11,Shards);
                    }
                    for (int i=-2;i<=2;i++)
                        B(i*15,3-i*i,36,32+8*Mathf.Sin(i+habit),shade,.17f*i,9,28,Rocks,FinishMap.Basalt,i+spread);
                    break;
                case Form.Obelisk:
                    B(0,8,45,16,shade); B(0,49,24,70,body);
                    B(0,84,17,17,body,.785f); B(0,48,3,49,accent,0,11,3);
                    B(0,65,11,11,shade,.785f,14,4); B(0,65,6,6,accent,.785f,17,3);
                    for (int j=0;j<3;j++) B(0,21+j*6,18-4*j,2,accent,0,12,3);
                    for (int s=-1;s<=1;s+=2)
                    {
                        B(s*9,46,2,49,shade,0,11,2);
                        B(s*6,79,3,15,accent,s*.55f,10,3);
                        B(s*14,18,7,21,body,s*.26f,3,14);
                        for (int j=0;j<3;j++) B(s*6,44+j*6,3,3,accent,.785f,11,3);
                    }
                    B(0,7,28,3,accent,0,11,3);
                    break;
                case Form.Hotel:
                    B(-9,48,32,96,body); B(16,32,24,64,shade);
                    B(-10,99,42,6,accent);
                    B(17,66,29,4,accent); B(-24,105,2,18,shade); B(-24,115,4,4,accent);
                    for (int i=0;i<6;i++)
                    {
                        B(-10,84-i*12,22,3,accent,0,11,3);
                        B(-10,81-i*12,26,2,shade,0,12,4);
                        B(-15+(i%3)*6,84-i*12,2,4,body,0,13,2);
                        if (i>2) B(18,84-i*12,12,3,body,0,11,3);
                    }
                    B(2,68,7,39,shade,0,14,4);
                    for (int i=0;i<4;i++) B(2,55+i*8,4,4,i==1 ? highlight : accent,.785f,17,2);
                    B(-6,105,20,9,shade);
                    B(-6,106,14,2,body,0,11,3);
                    B(13,76,3,17,body);
                    B(13,82,12,2,accent);
                    break;
                case Form.Drum:
                    B(0,45,61,90,body,0,0,45);
                    for (int j=0;j<4;j++)
                        B(0,4+j*28,66,7,shade,0,0,49);
                    B(-14,46,15,17,accent,0,23,3);
                    B(-14,48,11,3,shade,0,25,2);
                    B(17,92,13,5,shade);
                    B(14,46,13,40,shade,0,23,3);
                    B(14,46,6,34,body,0,25,2);
                    B(14,39+variant*8,6,12,accent,0,26,2);
                    for (int j=0;j<3;j++) B(-13+j*7,77,4,8,accent,-.4f,24,3);
                    break;
                case Form.Snowbank:
                    for (int j=-2;j<=2;j++)
                    {
                        float h = 72-22*Mathf.Abs(j)+j*5+7*Mathf.Sin(variant+j);
                        B(j*36,h*.42f-6,74,h*1.34f,body,variant*.18f,j*3,52,Rocks,FinishMap.Ice,j+habit);
                        B(j*36,h-9,66,31,accent,-j*.18f,j*3,51,Crowns,FinishMap.Ice);
                        B(j*36+11,h-22,34,17,accent,-j*.24f,j*3+14,27,Crowns,FinishMap.Ice);
                    }
                    break;
                case Form.Stanchion:
                    B(0,47,18,94,body);
                    B(0,12,32,24,shade,0,0,28);
                    B(0,93,26,12,shade,0,0,24);
                    B(0,82,21,7,accent,0,0,22);
                    B(0,51,5,42,shade,0,10,3);
                    for (int j=0;j<4;j++) B(0,36+j*9,7,3,j<2+variant ? accent : body,0,12,2);
                    for (int s=-1;s<=1;s+=2)
                    {
                        B(s*12,19,5,31,shade,-s*.33f,4,10);
                        B(s*10,94,4,6,highlight,0,13,2);
                    }
                    break;
                case Form.Rubble:
                    float slab = 57+22*spread;
                    B(-18,slab*.38f,84,slab,body,.16f*variant,0,60,Rocks,surface,habit*3);
                    B(26,16,51,46,shade,-.39f,6,47,Rocks,surface,variant*4);
                    B(-20,slab*.7f,52,slab*.35f,body.Lerp(accent,.42f),.21f*variant,3,43,Rocks,surface,-1.4f*habit);
                    for (int j=-2;j<=2;j++)
                    {
                        float w = 23+11*Mathf.Cos(j*4+habit);
                        B(j*18,3,w,w*.84f,j%2==0 ? body : shade,spread*.48f,18,w*.89f,Rocks,surface,j*2.1f);
                    }
                    break;
                case Form.Grass: case Form.Fern: case Form.Shards: case Form.Kelp:
                    for (int i = -2; i <= 2; i++)
                    {
                        float wave = Mathf.Sin(variant*3+i*2);
                        float h = 90-Mathf.Abs(i)*17+19*wave;
                        float a = (form == Form.Kelp ? .08f : form == Form.Fern ? .5f : .27f)*i*(1+.24f*habit)+.17f*variant;
                        float w = form switch { Form.Grass => 8, Form.Shards => 21, Form.Kelp => 7, _ => 5 };
                        float X(float d) => i*9+Mathf.Sin(a)*d;
                        float Y(float d) => Mathf.Cos(a)*d;
                        var color = i%2==0 ? body : accent;
                        if (form == Form.Shards)
                        {
                            B(X(h/2),Y(h/2),w+6*wave,h,color,-a,i*2,17,Shards,yaw:spread*2+i);
                            if (scale>.35f) B(X(h*.44f)-3,Y(h*.44f),2,h*.5f,highlight,-a,i*2+7,2);
                            continue;
                        }
                        if (form == Form.Grass)
                        {
                            B(X(h/2),Y(h/2),w+wave*3,h,color,-a,i*2,7,Leaves,yaw:habit*i*.57f);
                            B(i*7+12*Mathf.Sin(a*2),13,11,42,shade,-a*1.8f,i*2+5,9,Leaves,yaw:wave);
                            if (i==0 && spread>.4f && scale>.2f)
                                for (int j=0;j<5;j++)
                                    B(X(h-j*4)+(j%2==0 ? -3 : 3),Y(h-j*4),5,12,highlight,
                                        -a+(j%2==0 ? .48f : -.48f),3,6,Leaves);
                            continue;
                        }
                        // More joints on long stems keep the leaf bases on the
                        // same curve as the stalk when the current changes.
                        int sections = scale>.4f ? 4 : 1;
                        for (int segment=0;segment<sections;segment++)
                        {
                            float t = h*(segment+.5f)/sections;
                            float stemWidth = w*(1-.32f*segment/sections);
                            B(X(t),Y(t),stemWidth,h/sections+2,color,-a,i*2,6);
                        }
                        int pairs = scale>.35f ? 4 : 2;
                        for (int j=0;j<pairs;j++)
                        for (int s=-1;s<=1;s+=2)
                        {
                            float t = h*(.25f+.65f*j/pairs+.03f*s);
                            float angle = a+s*(form==Form.Fern ? 1.14f-.09f*j : .72f);
                            float len = (form==Form.Fern ? 28 : 37)-j*4+wave*5;
                            B(X(t)+Mathf.Sin(angle)*len*.4f,Y(t)+Mathf.Cos(angle)*len*.4f,
                                form==Form.Fern ? 10 : 15,len,j%2==0 ? color : accent,-angle,i*2+4,9,Leaves,yaw:wave*s*.71f);
                        }
                        B(X(h),Y(h),10,25,accent,-a,i*2+3,6,Leaves);
                    }
                    break;
                case Form.Scrap: case Form.Pipes:
                    for (int i = -1; i <= 1; i++)
                    {
                        int h = 72-i*21;
                        float tilt = form == Form.Scrap ? i*.64f : 0;
                        B(i*34,h/2,26,h,body,tilt,i*3);
                        B(i*34-Mathf.Sin(tilt)*h*.35f,h/2+Mathf.Cos(tilt)*h*.35f,32,9,accent,tilt,i*3,23);
                        B(i*34,h/2,4,h*.48f,shade,tilt,i*3+11,3);
                        B(i*34+Mathf.Sin(tilt)*h*.23f,h/2-Mathf.Cos(tilt)*h*.23f,30,6,shade,tilt,i*3,25);
                        if (form==Form.Pipes)
                        {
                            B(i*34,h,29,6,body,0,i*3,24);
                            B(i*34,h+3,19,2,shade,0,i*3,17);
                            if (scale>.35f)
                                for (int j=-1;j<=1;j++) B(i*34+j*9,h*.85f,4,4,shade,.785f,i*3+13,3);
                        }
                        else if (scale>.35f)
                            for (int j=-1;j<=1;j++)
                                B(i*34+j*6*Mathf.Sin(tilt),h*.5f-j*6*Mathf.Cos(tilt),15,2,accent,tilt+.15f,i*3+13,3);
                    }
                    break;
                case Form.Vent:
                    B(0,34,139,68,shade);
                    for (int i = 0; i < 4; i++) B(0,12+i*18,124,9,body,0,12);
                    B(0,74,150,10,accent);
                    for (int s=-1;s<=1;s+=2)
                    {
                        B(58*s,33,6,66,shade,0,22,3);
                        B(58*s,61,5,5,highlight,.785f,25,3);
                        B(58*s,8,5,5,body,.785f,25,3);
                    }
                    break;
                case Form.Spire:
                    for (int j=-1;j<=1;j++)
                    {
                        float h = 98-41*j*j+12*variant*j;
                        float a = j*.23f+variant*.09f;
                        if (surface==FinishMap.Sandstone)
                        {
                            B(j*11,h*.42f,34-j*j*8,h*1.12f,j==0 ? body : shade,-a,j*5,30,Rocks,surface,habit+j);
                            for (int k=0;k<3;k++)
                            {
                                float y = h*(.65f+.12f*k);
                                B(j*11+(y-h*.42f)*Mathf.Sin(a),y,36-j*j*6-k*3,15,
                                    k==2 ? accent : body,-a*.41f,j*5,28,Rocks,surface,habit+k);
                            }
                        }
                        else B(j*11,h*.46f,32-j*j*9,h,j==0 ? body : shade,-a,j*5,26,Shards,surface,habit+j);
                        B(j*15,9,36,32,body,j*variant*.3f,12,25,Rocks,surface,variant*2+j);
                        B(j*11-5,h*.24f,24,h*.51f,body.Lerp(accent,.3f),-a-.23f,j*5+9,17,Rocks,surface,habit);
                    }
                    break;
                case Form.Cairn:
                    B(0,9,77,35,shade,variant*.1f,0,49,Rocks,surface,habit);
                    for (int i = 0; i < 4; i++)
                    {
                        float w = 69-14*i;
                        float tilt = .11f*Mathf.Sin(i*4+variant);
                        float x = 3*Mathf.Sin(i*2+spread)+i*habit;
                        B(x,28+17*i,w,i==3 ? 23 : 32,i==3 ? accent : body,tilt,0,w*.83f,Rocks,surface,i+habit*4);
                    }
                    break;
                case Form.Broadleaf:
                    var bark = body.Lerp(new Color("774a37"),.66f);
                    var leaf = body.Lerp(new Color(habit<-.7f ? "927139" : "548d48"),.37f);
                    var bud = accent.Lerp(new Color(habit<-.7f ? "dda648" : "a0be55"),.38f+.16f*spread);
                    float fork = 8*variant;
                    B(fork*.5f,20,17,47,bark,-fork*.025f,0,15);
                    B(fork*.5f,54,12,44,bark.Darkened(.1f),fork*.025f,0,12);
                    for (int j=-1;j<=1;j++)
                        B(j*4,20,2.5f,32-j*j*9,bark.Lightened(.14f),-fork*.025f,7,4);
                    for (int s=-1;s<=1;s+=2)
                    {
                        float y = 59+12*s*variant+6*habit;
                        float x = s*(32+11*spread)+fork;
                        var limb = new Vector2(x-fork,y-32);
                        B((x+fork)/2,(y+32)/2,8,limb.Length()+6,bark,-Mathf.Atan2(limb.X,limb.Y),0,10);
                        B(s*10,8,8,29,bark,s*.87f,3,11);
                        B(x*.68f,y-9,5,23,bark,-s*.21f,0,7);
                        B(x,y,55+9*spread,32,leaf,-s*.18f,0,38,Crowns,yaw:habit+s);
                        B(x+s*4,y+10,42,26,bud,s*.22f,6,31,Crowns,yaw:variant);
                        for (int j=-2;j<=2;j++)
                        {
                            float wave = Mathf.Sin(j*1.74f+habit*4);
                            B(x+j*9,y-9+wave*4,13,21+wave*8,j%2==0 ? leaf : shade,
                                Mathf.Pi+j*.5f,14,12,Leaves,yaw:wave);
                            B(x+j*9,y+16-j*j*1.8f,12,21+wave*9,j%2==0 ? bud : leaf,
                                -j*.6f,15,13,Leaves,yaw:-wave);
                        }
                        if (s*habit>.2f)
                            for (int j=0;j<4;j++)
                                B(x+s*(5+j*4),y-13+j%2*5,6,9,bud.Lerp(new Color("e98643"),.63f),
                                    -.26f*j,19,8,Crowns);
                    }
                    float crownY = 78-10*spread;
                    B(0,crownY,66,47,leaf,-.21f*variant,3,46,Crowns,yaw:habit);
                    B(variant*9,crownY+12,54,32,bud,.19f*variant,8,34,Crowns,yaw:spread);
                    for (int j=-3;j<=3;j++) B(j*9,crownY+16-j*j*2,15,28, j%2==0 ? bud : leaf,
                        -j*.48f,19,16,Leaves,yaw:variant*j*.46f);
                    break;
                case Form.Mushroom:
                    bool cavern = _finish==FinishMap.Basalt;
                    var shell = body.Lerp(new Color(cavern ? "9061a5" : "bc5637"),.67f+.17f*habit);
                    var fleck = accent.Lerp(new Color(cavern ? "90c6ee" : "ffbe72"),.57f);
                    var stalk = body.Lerp(fleck,.34f);
                    B(0,35,15,81,stalk,-.09f);
                    B(-2,12,25,40,stalk,0,0,23,Crowns,surface);
                    B(1,49,26,9,fleck,.08f,0,24,Crowns,surface);
                    float cap = 87+18*spread;
                    B(4,72,cap*.89f,23,stalk,variant*.1f,0,52,Crowns,surface);
                    B(4,81,cap,32,shell,variant*.1f,0,61,Crowns,FinishMap.Reef);
                    B(4,90,cap*.78f,27+habit*9,shell.Lightened(.15f),variant*.1f,2,47,Crowns,FinishMap.Reef);
                    for (int i=-3;i<=3;i++)
                    {
                        float x = 4+i*cap*.1f;
                        float y = 65+i*variant+i*i*.68f;
                        float wave = Mathf.Sin(i*2+habit*5);
                        B(x,y,4,15,stalk,-i*.26f,8,19);
                        B(x,y+18+wave*5-i*i*.45f,7+wave*3,4+wave*2,fleck,.22f*i,26-i*i,8,Crowns,FinishMap.Enamel);
                        if (wave<-.23f) continue;
                        float length = 12+9*wave;
                        B(x,y-length*.5f,2,length+2,stalk,0,9,3);
                        B(x,y-length,5,7,fleck,0,9,6,Crowns,surface);
                    }
                    break;
                case Form.Cactus:
                    var skin = body.Lerp(new Color("548151"),.62f+.14f*spread);
                    var ribs = skin.Lerp(new Color("b4be60"),.31f);
                    var thorn = ribs.Lerp(new Color("e9d2a2"),.62f);
                    void Flower(float x,float y,float size)
                    {
                        var petal = new Color(habit<0 ? "c4385b" : "d95130");
                        for (int j=-2;j<=2;j++)
                        {
                            float a = j*.69f+.21f*habit;
                            B(x+Mathf.Sin(a)*6*size,y+Mathf.Cos(a)*5*size,7*size,11*size,
                                j%2==0 ? petal : petal.Lightened(.32f),-a,4-j%2,6,Leaves,yaw:variant);
                        }
                        B(x,y+2,8*size,7*size,new("ffc95a"),0,8,7,Crowns);
                    }
                    if (spread<-.25f)
                    {
                        // Overlapping prickly pear pads grow from the rim of
                        // the previous pad. Give each fork a different spread.
                        Vector2 Pad(Vector2 origin,float a,float h,float w,Color green)
                        {
                            var axis = new Vector2(Mathf.Sin(a),Mathf.Cos(a));
                            var mid = origin+axis*(h*.37f);
                            B(mid.X,mid.Y,w,h,green,-a,0,13,Crowns);
                            B(mid.X-2,mid.Y+2,w*.72f,h*.83f,green.Lightened(.12f),-a,3,9,Crowns);
                            for (int j=-2;j<=2;j++)
                            {
                                var bud = mid+axis*(j*h*.13f)+axis.Orthogonal()*(j%2==0 ? w*.13f : -w*.19f);
                                B(bud.X,bud.Y,2.1f,2.8f,thorn,.6f-a,7,3,Crowns);
                            }
                            return origin+axis*(h*.7f);
                        }
                        var first = Pad(Vector2.Zero,.19f*variant,42,27,skin.Darkened(.18f));
                        for (int s=-1;s<=1;s+=2)
                        {
                            var elbow = Pad(first,s*.77f+.28f*habit,39+s*7*variant,23,skin);
                            var tip = Pad(elbow,s*.32f+.29f*variant,29+s*9*habit,19,ribs);
                            if (habit*s>-.53f) Flower(tip.X,tip.Y+5,.76f);
                            if (s*variant>.22f) Pad(elbow,s*1.31f,23,15,skin);
                        }
                        break;
                    }
                    for (int i=-1;i<=1;i++)
                    {
                        if (i==1 && habit<-.48f) continue;
                        float x = i*(26+6*spread);
                        float y = i==0 ? 0 : 36+i*13*variant;
                        float h = i==0 ? 84+12*variant : 37+habit*11+i*7;
                        float w = i==0 ? 22+5*habit : 13;
                        if (i!=0)
                        {
                            B(x*.5f,y+1,Mathf.Abs(x)+9,14,skin,i*.24f,0,14);
                            B(x,y+4,16,24,skin,-i*.34f,0,15,Crowns);
                        }
                        B(x,y+h*.5f+1,w,h+10,ribs,0,0,w,Stems);
                        int buds = Mathf.Max(2,Mathf.RoundToInt(h/11));
                        for (int j=0;j<buds;j++)
                        {
                            float side = j%2==0 ? 1 : -1;
                            float t = (j+.54f)/buds;
                            float r = w*(.49f-.055f*Mathf.Abs(t*2-1));
                            float level = y+h*t;
                            // Follow the front pair of ribs and the shoulders.
                            B(x+side*r*.31f,level,2.4f,3.4f,thorn,0,r*.94f,2.5f,Crowns);
                            B(x+side*(r*.81f+1),level+1,6,1.2f,thorn,side*.64f,r*.58f,2);
                        }
                        if (i!=0 && i*variant<.22f) continue;
                        Flower(x,y+h+4,.81f+.21f*spread);
                    }
                    break;
                case Form.Coral:
                    // Each successive fork starts on the previous branch.
                    // Cool blue and warm pink fans alternate along the reef.
                    var coral = body.Lerp(new Color("b0526b"),.23f+.17f*habit);
                    var polyps = accent.Lerp(new Color("f88c6e"),.29f+.24f*habit);
                    void Arm(Vector2 from,Vector2 to,float diameter,Color tint)
                    {
                        var d = to-from;
                        var mid = (to+from)*.5f;
                        B(mid.X,mid.Y,diameter,d.Length()+diameter*.76f,tint,
                            -Mathf.Atan2(d.X,d.Y),0,diameter*1.14f);
                        B(to.X,to.Y,diameter*1.35f,diameter*1.5f,tint,0,0,diameter*1.33f,Crowns,surface);
                    }
                    var stem = new Vector2(8*variant,37+9*spread);
                    Arm(new(0,-7),stem,16,coral);
                    for (int i=-1;i<=1;i++)
                    {
                        var basePoint = stem*(1-.24f*i*i);
                        var elbow = basePoint+new Vector2(i*(28+9*spread)+habit*6,28-11*i*i+i*7*variant);
                        var tip = elbow+new Vector2(i*9-variant*8,23+7*Mathf.Sin(i*3+habit));
                        Arm(basePoint,elbow,11,coral);
                        Arm(elbow,tip,8,coral.Lerp(polyps,.32f));
                        int forks = scale>.38f ? 3 : 2;
                        for (int j=0;j<forks;j++)
                        {
                            float a = (j*2f/(forks-1)-1)*.93f+i*.23f+.21f*habit;
                            var start = j==1 ? tip : elbow.Lerp(tip,.64f);
                            var polyp = start+new Vector2(Mathf.Sin(a),Mathf.Cos(a))*(15+6*Mathf.Cos(i*5+j+variant));
                            Arm(start,polyp,5,polyps);
                            if (scale>.38f)
                                B(polyp.X,polyp.Y+2,5,6,polyps.Lerp(highlight,.34f),-a,2,5,Crowns,surface);
                        }
                    }
                    break;
                case Form.Pillar: case Form.Arch:
                    bool broken = form==Form.Pillar && variant<-.38f;
                    for (int column=0;column<(form==Form.Arch ? 2 : 1);column++)
                    {
                        float x = column*80;
                        B(x,8,39,16,shade,0,0,28);
                        B(x,17,30,5,accent,0,0,25);
                        int drums = broken ? 2 : 4;
                        B(x,18+drums*8,19,drums*16,shade);
                        for (int j=0;j<drums;j++)
                        {
                            float twist = Mathf.Sin(j*5+variant*3+column);
                            B(x+twist,26+j*16,24,16,j%2==0 ? body : body.Darkened(.12f),twist*.05f,0,23,yaw:.12f*twist);
                            for (int k=-1;k<=1;k++)
                                B(x+twist+k*6,26+j*16,2,13,shade,0,11,3);
                        }
                        float capY = 18+16*drums;
                        if (broken)
                        {
                            B(x,capY+3,24,16,body,-.39f,0,22,Rocks,FinishMap.Masonry,habit);
                            B(x+16,14,26,18,body,-.41f,9,17,Rocks,FinishMap.Masonry,spread);
                        }
                        else
                        {
                            B(x,81,33,6,accent,0,0,26);
                            B(x,86,39,7,shade,0,0,29);
                            B(x,71,11,11,shade,.78f,13,4);
                            B(x,71,7,7,accent,.78f,16,3,finish:FinishMap.Copper);
                            B(x,71,3,3,shade,.78f,18,2);
                            for (int j=-2;j<=2;j++) B(x+j*7,94,4,4,accent,.785f,11,3);
                        }
                        if (spread<.21f && scale>.45f)
                        {
                            float side = column==1 ? -1 : 1;
                            var moss = new Color("697842").Lerp(body,.31f);
                            for (int j=0;j<7;j++)
                            {
                                float offset = side*(13+2*Mathf.Sin(j));
                                B(x+offset,capY-j*6,2,9,moss,side*Mathf.Cos(j)*.3f,12,2,finish:FinishMap.Bark);
                                B(x+offset+side*(j%2==0 ? -3 : 3),capY-j*6,6,11,
                                    j%2==1 ? moss : moss.Lightened(.14f),Mathf.Pi+(j%2==1 ? .75f : -.75f),14,4,Leaves);
                            }
                        }
                    }
                    if (!broken) B(form == Form.Arch ? 40 : 0,94,form == Form.Arch ? 124 : 46,14,body);
                    if (form == Form.Arch)
                    {
                        B(17,75,6,40,shade,-.78f); B(63,75,6,40,shade,.78f);
                        B(40,89,14,17,accent,0,10,6);
                        B(40,90,7,7,shade,.785f,15,3);
                        for (int s=-1;s<=1;s+=2)
                        {
                            B(40+s*35,104,25,6,shade,0,0,24);
                            B(40+s*39,104,6,5,accent,0,13,2);
                            for (int j=0;j<3;j++) B(40+s*(13+j*7),94,4,4,accent,.785f,11,3);
                            B(40+s*18,80,3,16,shade,0,8,4);
                            B(40+s*18,71,6,6,accent,.785f,8,5);
                        }
                        B(40,104,15,15,shade,.785f);
                        B(40,104,8,8,accent,.785f,11,3);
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
                    B(-width*.28f,76,6,14,shade,0,12,6);
                    B(-width*.28f,76,3,9,accent,0,15,2);
                    B(0,88,width+6,2,highlight,0,0,23);
                    if (form==Form.Tank)
                    {
                        B(-18,98,14,8,shade);
                        B(0,48,11,11,accent,.785f,12,3);
                        B(0,48,5,5,shade,.785f,14,3);
                        B(0,90,82,5,shade,0,3,31);
                        B(0,104,80,2,body,0,17,2);
                        for (int j=-3;j<=3;j++) B(j*13,97,2,15,body,0,17,2);
                        B(-23,44,6,15,shade,0,13,4);
                        B(-23,44+4*variant,3,6,accent,0,16,3);
                        for (int k=0;k<3;k++)
                            B(0,28+k*4,15-k*3,1.6f,k==1 ? accent : shade,0,11,3);
                    }
                    else for (int j=0;j<3;j++) B(j*6-6,83,3,6,accent,-.37f,11,2);
                    for (int s=-1;s<=1;s+=2)
                    {
                        float x = s*(width*.5f+2);
                        B(x,43,4,59,shade,0,5,7);
                        for (int k=0;k<3;k++) B(x,19+k*22,7,4,body,0,5,9);
                    }
                    break;
                case Form.Dish: case Form.Antenna:
                    B(0,40,7,80,body); B(0,8,36,16,shade);
                    for (int s=-1;s<=1;s+=2)
                    {
                        B(s*9,29,4,36,shade,s*.4f,1,8);
                        B(s*9,11,6,6,accent,.785f,11,2);
                    }
                    B(0,45,12,6,shade);
                    B(0,45,6,3,accent,0,11,3);
                    if (form == Form.Dish)
                    {
                        // Receiver arms run from the two outer panels to the feed.
                        float angle = .43f+variant*.23f;
                        float fx = 38*Mathf.Sin(angle), fy = 61+38*Mathf.Cos(angle);
                        for (int j=-4;j<=4;j++)
                        {
                            float a = angle-j*.22f;
                            float x = fx-38*Mathf.Sin(a), y = fy-38*Mathf.Cos(a);
                            B(x,y,10,6,j%2==0 ? body : shade,-a,0,22);
                            B(x,y+2,10,2,accent,-a,10,4);
                            if (j%4==0) B((x+fx)/2,(y+fy)/2,2,38,body,-a,2,4);
                        }
                        B(fx,fy,9,8,shade,-angle);
                        B(fx,fy,6,4,accent,-angle,11,3);
                        B(0,55,12,12,shade,.785f,10,5);
                        B(0,55,6,6,accent,.785f,13,3);
                    }
                    else
                    {
                        B(0,94,5,26,accent);
                        for (int i=0;i<3;i++)
                        {
                            B(0,46+i*14,56-i*11,5,body);
                            for (int s=-1;s<=1;s+=2)
                            {
                                float x = s*(25-i*5);
                                B(x,48+i*14,4,14,shade);
                                B(x,53+i*14,6,3,accent,0,0,22);
                            }
                        }
                        B(0,87,10,6,body);
                        B(0,108,6,6,accent,.785f);
                    }
                    break;
                case Form.Tower: case Form.Billboard:
                    bool sign = form == Form.Billboard;
                    B(0,44,sign ? 9 : 48,88,shade);
                    B(0,76,sign ? 80 : 54,42,body);
                    B(0,76,sign ? 73 : 48,34,shade,0,11,3);
                    if (sign)
                    {
                        for (int s=-1;s<=1;s+=2)
                        {
                            B(s*15,43,4,44,shade,-s*.89f);
                            B(s*28,51,17,3,accent);
                            B(s*29,76,3,19,body,0,13,3);
                            for (int j=0;j<2;j++) B(s*29,70+j*9,3,3,accent,0,15,2);
                        }
                        B(0,24,16,6,body);
                        if (variant>.16f)
                        {
                            B(0,76,21,21,accent,0,14,3);
                            B(0,76,47,6,shade,.32f,16,3);
                            B(0,76,44,2,highlight,.32f,18,2);
                            B(-17,85,4,4,accent,.785f,14,3);
                        }
                        else for (int i=-1;i<=1;i++) B(i*13,76,7,24,accent,-.35f,14,3);
                    }
                    else
                    {
                        for (int i=0;i<5;i++)
                        {
                            B(0,8+i*10,41,4,body,0,11,3);
                            B(i%2==0 ? 13 : -13,8+i*10,9,2,accent,0,13,2);
                        }
                        for (int j=-1;j<=1;j++)
                        {
                            B(j*13,76,9,26,body,0,14,3);
                            for (int k=0;k<4;k++)
                                if ((j+k)%3!=0) B(j*13,67+k*6,6,3,accent,0,16,2);
                        }
                        B(-4,100,32,7,shade);
                        B(-12,109,3,18,body);
                        B(-12,118,5,4,accent);
                    }
                    break;
            }
        }
    }
}
