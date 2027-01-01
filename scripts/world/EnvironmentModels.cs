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
        Drum, Snowbank, Stanchion,
        Kiln, Collector, Heliconia, Sunflower, Yucca, Windsock, SeaFan, ShelfFungus, SunShrine, Marquee,
        CoreDrill, BasaltColumns, Radome, Loader, Magazine, CoolantPump,
        Fumarole, TeslaCoil, SunAloe, LanternCaps, Serac, Pitcher
    }
    private record Pack(Form Edge, Form Scatter, Form Near, Form Landmark, params Beam[] Rails);
    private static readonly Dictionary<Biome, Pack> Packs = new()
    {
        [Biome.Industrial] = new(Form.Vent, Form.Scrap, Form.Tank, Form.Stack, Beam.Pipe, Beam.Girder, Beam.Truss, Beam.Ledge, Beam.Wall),
        [Biome.Station] = new(Form.Pipes, Form.Scrap, Form.Antenna, Form.Dish, Beam.Cable, Beam.Pipe, Beam.Induction, Beam.Ledge, Beam.Truss),
        [Biome.Jungle] = new(Form.Fern, Form.Grass, Form.Broadleaf, Form.Mushroom, Beam.Vine, Beam.Timber, Beam.Wall, Beam.Stone),
        [Biome.Hills] = new(Form.Grass, Form.Rubble, Form.Broadleaf, Form.Cairn, Beam.Timber, Beam.Girder, Beam.Vine, Beam.Wall),
        [Biome.Desert] = new(Form.Rubble, Form.Grass, Form.Cactus, Form.Spire, Beam.Pipe, Beam.Stone, Beam.Spine, Beam.Wall),
        [Biome.Mountain] = new(Form.Shards, Form.Rubble, Form.Pine, Form.Spire, Beam.Cable, Beam.IceShelf, Beam.Truss, Beam.Geode),
        [Biome.Underwater] = new(Form.Coral, Form.Shards, Form.Kelp, Form.Coral, Beam.Spine, Beam.Pipe, Beam.Neon, Beam.Vine),
        [Biome.Caves] = new(Form.Shards, Form.Rubble, Form.Mushroom, Form.Spire, Beam.Geode, Beam.Stone, Beam.Neon, Beam.Spine),
        [Biome.Ruins] = new(Form.Rubble, Form.Fern, Form.Pillar, Form.Arch, Beam.Wall, Beam.Stone, Beam.Vine, Beam.Geode),
        [Biome.City] = new(Form.Vent, Form.Pipes, Form.Billboard, Form.Tower, Beam.Neon, Beam.Ledge, Beam.Induction, Beam.Wall),
        [Biome.Asteroid] = new(Form.Rubble, Form.Shards, Form.Cairn, Form.Geode, Beam.Cable, Beam.Stone, Beam.Geode),
        [Biome.Barrens] = new(Form.Rubble, Form.Cairn, Form.Spire, Form.Hoodoo, Beam.Stone, Beam.Spine, Beam.Wall),
        [Biome.Outpost] = new(Form.Pipes, Form.Scrap, Form.Dish, Form.Tank, Beam.Pipe, Beam.Girder, Beam.Cable),
        [Biome.Hangar] = new(Form.Stanchion, Form.Scrap, Form.Dock, Form.Derrick, Beam.Induction, Beam.Ledge, Beam.Truss),
        [Biome.GunDeck] = new(Form.Pipes, Form.Drum, Form.Stanchion, Form.Antenna, Beam.Girder, Beam.Pipe, Beam.Wall),
        [Biome.Reactor] = new(Form.Vent, Form.Pipes, Form.Tank, Form.Stack, Beam.Neon, Beam.Pipe, Beam.Induction),
        [Biome.Caldera] = new(Form.Shards, Form.Rubble, Form.Spire, Form.Geode, Beam.Spine, Beam.Stone, Beam.Pipe),
        [Biome.Dynamo] = new(Form.Pipes, Form.Scrap, Form.Antenna, Form.Dish, Beam.Induction, Beam.Neon, Beam.Cable),
        [Biome.SunDunes] = new(Form.Rubble, Form.Shards, Form.Cactus, Form.Spire, Beam.Geode, Beam.Stone, Beam.Wall),
        [Biome.Abyss] = new(Form.Shards, Form.Rubble, Form.Geode, Form.Spire, Beam.Geode, Beam.Neon, Beam.Cable),
        [Biome.IceFjord] = new(Form.Shards, Form.Snowbank, Form.Spire, Form.Fir, Beam.IceShelf, Beam.Geode, Beam.Cable),
        [Biome.Wildwood] = new(Form.Fern, Form.Grass, Form.Mushroom, Form.Broadleaf, Beam.Vine, Beam.Timber, Beam.Geode)
    };

    private readonly ShaderMaterial _foliage = (ShaderMaterial)SurfaceMaps.Scenery.Duplicate();
    private readonly MultiMesh _motes = new() { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D };
    private int _landscapeSeed;
    private Faction _faction;
    private Color DeckTrim(Biome zone) => _faction != null && (MissionRoute.ShipDeck(zone) || zone == Biome.Outpost)
        ? _faction.Paint.Primary : new Color(MissionRoute.Regions[(int)zone].Accent);
    private Color _wash;
    private float _lastLandscapeTime, _motionTime;
    private Vector3 _deposits;
    private Vector2 _moteTravel;

    // The roof is visible up to half a screen beyond a change of biome.
    // Measure the taper in projected pixels on each parallax layer.
    private static float CaveDepth(MissionRoute route,int index,float x,float scale)
    {
        float width = MissionRoute.Width/scale;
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

    private void BuildLandscape(Node3D view, MissionRoute route, IReadOnlyList<LevelTile> tiles)
    {
        _landscapeSeed = route.LandscapeSeed;
        _faction = route.Owner;
        var tint = route.Theme switch
        {
            EnvironmentTheme.Frozen => Ice, EnvironmentTheme.Derelict => new Color("bf7869"),
            EnvironmentTheme.Industrial => Steel, _ => new Color("c7a479")
        };
        var rng = new System.Random(_landscapeSeed);
        _wash = tint.Lerp(Color.FromHsv(rng.NextSingle(), .55f, .85f), .35f);
        // ShipDeck also uses PlaceholderModels and never builds a landscape.
        BuildDepthLayers(view,route,tiles);
        var centers = BuildRegionalSkylines(route);
        _motes.Mesh = _box;
        _motes.InstanceCount = 42;
        view.AddChild(new MultiMeshInstance3D { Name = "Atmosphere", Multimesh = _motes,
            MaterialOverride = new StandardMaterial3D { AlbedoColor = _wash.Lightened(.2f),
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        var middleProps = new SceneryRow();
        float lastVista = float.NegativeInfinity;
        for (float x = -200; x < route.Segments.Count * MissionRoute.Width / MiddleScale + 300; x += rng.Next(148, 324))
        {
            int index = Mathf.Clamp((int)(x*MiddleScale / MissionRoute.Width), 0, route.Segments.Count - 1);
            var middle = _sections[index].Middle;
            var zone = route.Segments[index].Zone;
            // The belt and ship have open space behind the regional landmarks.
            if (zone is Biome.Asteroid or Biome.Barrens or Biome.Outpost or Biome.Caldera or Biome.Dynamo or Biome.Abyss ||
                MissionRoute.ShipDeck(zone)) continue;
            var pack = Packs[zone];
            var region = MissionRoute.Regions[(int)zone];
            var haze = new Color(region.Sky).Lerp(_wash, .08f);
            // Keep large rock masses behind the observatory, arch and trees.
            // Compensate for the camera pitch so their bases stay on the ridge.
            var foot = MissionRoute.Habitat(zone) is Biome.Mountain or Biome.Desert or Biome.Ruins
                ? new Vector3(x,-175,-282) : new Vector3(x,-152,-182);
            float ceiling = zone==Biome.Caves ? 167+181*(1-CaveDepth(route,index,x,MiddleScale)) : 0;
            // Three rows at middle distance: rooflines, dishes and towers,
            // then the regional landmark. Recess the roofs along the view axis.
            bool built = zone is Biome.Industrial or Biome.Station or Biome.City or Biome.Ruins;
            if (built && zone!=Biome.Ruins) foot -= MissionView3D.RideBasis.Z*106;
            bool canopyGap = zone is Biome.Wildwood or Biome.SunDunes && Mathf.Abs(x-centers[index])<165;
            if (!canopyGap && (!built || x-lastVista>=296))
            {
                BuildVista(middle,foot,centers[index],MissionRoute.Habitat(zone),haze,new Color(region.Ground),new Color(region.Accent),ceiling);
                if (built) lastVista = x;
            }
            var batch = new Scenery(_foliage,GroundFinish(zone));
            var shape = rng.Next(3) == 0 ? pack.Near : pack.Landmark;
            // Keep large spires behind the entire near ridge. Lower them by
            // the rise caused by the 13 degree view when moving farther back.
            var anchor = shape==Form.Spire ? new Vector3(x,-280,-258) : new Vector3(x,-260,-172);
            float scale = rng.Next(160,312)*.01f;
            // Leave breaks in the understory beneath the crowns and crystal ceiling.
            if (shape==Form.Mushroom) scale *= .78f;
            if (shape==Form.Arch) scale *= .81f;
            middleProps.Advance(x);
            if (!middleProps.Place(shape,x,scale)) continue;
            // Extend the plinth below the widest camera view, including
            // where the nearer terrace drops away on a descent.
            if (shape is Form.Pillar or Form.Arch)
            {
                for (int j=0;j<(shape==Form.Arch ? 2 : 1);j++)
                    batch.Part(anchor+new Vector3(j*80*scale,-54,0),new(35*scale,125,25*scale),
                        new Color(region.Ground).Darkened(.34f),finish:FinishMap.Masonry);
            }
            batch.Draw(shape,anchor,scale,
                haze.Lerp(new Color(region.Ground), .36f), haze.Lerp(new Color(region.Accent), .24f));
            var prop = batch.Attach(middle,Casting);
            // The arch has broad feet. Keep the cactus, including its thorns
            // and flowers, in front of them without lifting it off the ground.
            if (shape==Form.Cactus) prop.Position = MissionView3D.RideBasis.Z*107;
        }
    }

    internal void ReflectLights(CombatLighting combat) => _lighting.ReflectLights(combat);

    internal WeatherState UpdateLandscape(Vector3 focus, RiderModel rider, float velocityX, float time, float rideTime,
        Biome previous, LevelTile tile, float blend)
    {
        var zone = tile.Zone;
        _lighting.SetTime(rideTime);
        var weather = _weather.Update(focus,rider.Position,time,previous,tile,blend,_lighting);
        float lightTime = _weather.SteadyLights ? 0 : time;
        UpdateHighlights(lightTime);
        _railCap?.SetShaderParameter("board_shadow",rider.RailShadow);
        _vistaLights.SetShaderParameter("clock",lightTime);
        _plume?.SetShaderParameter("clock",lightTime);
        _vistaLights.SetShaderParameter("power",.64f+.23f*weather.Cloud+.22f*weather.Fog-.18f*weather.Sun+.38f*_lighting.Hour.Night);
        _lighting.SetRegion(previous,zone,blend,weather);
        rider.ReflectSky(_lighting.SkyReflection);
        _gem.SetShaderParameter("sky_tint",_lighting.SkyReflection);
        float elapsed = Mathf.Max(0,time-_lastLandscapeTime);
        float dt = _weather.ReducedMotion ? 0 : elapsed;
        _lastLandscapeTime = time;
        _motionTime += dt;
        UpdateAmbientProps(focus,_motionTime,weather,zone);
        MoveGroundAnimals(focus,rider.Position,velocityX,dt);
        UpdateTraffic(focus,rider.Position,dt,zone);
        // A front leaves damp metal, drifts or dust behind after the last
        // particles have passed. Clear faster in sun or under a fresh shower.
        float Deposit(float amount,float source,float fade) =>
            Mathf.MoveToward(amount,source,elapsed*(source>amount ? .28f : fade));
        _deposits = new(Deposit(_deposits.X,weather.Rain,.055f+.09f*weather.Sun),
            Deposit(_deposits.Y,weather.Snow,.031f+.12f*weather.Sun),
            Deposit(_deposits.Z,weather.Sand,.046f+.32f*weather.Rain));
        // Project the three passing lanes onto the ride. Their distant meshes
        // are outside the directional light's shadow split.
        var traffic = new Vector3(_groups[0].GlobalPosition.X,_groups[1].GlobalPosition.X,_groups[2].GlobalPosition.X);
        foreach (var finish in _finishes.Values)
        {
            finish.SetShaderParameter("sunlight",_weather.Sunlight);
            finish.SetShaderParameter("deposits",_deposits);
            finish.SetShaderParameter("flyover",traffic);
        }
        MoveLandmarks(focus,dt,weather.Wind);
        _finishes.TryGetValue(FinishMap.Grate,out var deck);
        _lighting.UpdateFixtures(focus,lightTime,weather,deck);
        if (deck != null && weather.Rain > .001f)
        {
            deck.SetShaderParameter("board",rider.BoardReflection);
            deck.SetShaderParameter("board_tint",rider.BoardTint);
        }
        // Wrap a camera-sized band. Keep particles behind actors and smaller than pickups.
        static Vector2 Drift(Biome region) => region switch
        {
            Biome.Caldera => new Vector2(16,48), Biome.Dynamo => new Vector2(66,12),
            Biome.SunDunes => new Vector2(36,-4), Biome.IceFjord => new Vector2(18,-15),
            Biome.Wildwood => new Vector2(13,-11), Biome.Abyss => new Vector2(3,5),
            Biome.Mountain => new Vector2(13,-8), Biome.Desert => new Vector2(64,-4),
            Biome.Underwater => new Vector2(3,24), Biome.Jungle or Biome.Hills => new Vector2(18,-10),
            _ => new Vector2(-9,8)
        };
        _moteTravel += Drift(previous).Lerp(Drift(zone),blend)*dt;
        float sand = Mathf.Lerp(MissionRoute.Habitat(previous)==Biome.Desert ? 1 : 0,
            MissionRoute.Habitat(zone)==Biome.Desert ? 1 : 0,blend);
        for (int i = 0; i < 42; i++)
        {
            var offset = _moteTravel * (.55f + i%7*.13f);
            float x = Mathf.PosMod(i*307 + offset.X + _weather.WindTravel*.35f - focus.X, 1200) - 600;
            float y = Mathf.PosMod(i*139 + offset.Y - focus.Y, 620) - 320;
            var size = Vector3.One * (.42f + i%4*.21f);
            size.X *= 1+3*sand;
            _motes.SetInstanceTransform(i,new(Basis.FromScale(size),focus+new Vector3(x+4*Mathf.Sin(i+_motionTime),y,-60)));
        }
        return weather;
    }

    private int TileSeed(LevelTile tile) => unchecked(_landscapeSeed + (int)(tile.Position.X / MissionRoute.Width) * 7919);

    private static bool IsStairSlope(FloorSegment s) =>
        s.EndX-s.StartX == 256 && Mathf.Abs(Mathf.Abs(s.EndY-s.StartY)-256) < .5f;

    private bool DressDeck(Node3D view, LevelTile tile,List<float>? actorXs)
    {
        var pack = Packs[tile.Zone];
        var region = MissionRoute.Regions[(int)tile.Zone];
        var body = new Color(region.Ground).Lerp(_wash, .24f);
        var trim = DeckTrim(tile.Zone);
        var shade = body.Darkened(.48f);
        var rng = new System.Random(TileSeed(tile));
        var batch = new Scenery(_foliage,GroundFinish(tile.Zone));
        _backdrop.Advance(tile.Position.X);
        _pylons.Advance(tile.Position.X);
        _deckProps.Advance(tile.Position.X);
        _frontLip.Advance(tile.Position.X);
        bool stairs = false;
        bool split = tile.HasNode("UpperPlatform");
        Vector3 Anchor(float x, float z) => new(tile.Position.X+x, -tile.Position.Y-tile.GetGroundYAt(x), z);
        Vector3 Base(float x,float z) => split ? new(tile.Position.X+x,-tile.Position.Y-tile.LeftGroundY,z) : Anchor(x,z);

        DressFoundations(view, tile, rng);
        if (!tile.Transition && tile.Event==RideEvent.None && tile.CrossingHint.Length==0)
            DressBackdrop(tile,batch,split,actorXs);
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
        if (!tile.NaturalGround) PlaceLights(view,tile,batch);
        PlaceAmbientProps(tile,batch);
        // A cluster needs more room than a single piece of loose scatter.
        if (actorXs!=null) BuildDeckProps(view,tile,actorXs);
        int platform = Mathf.PosMod(TileSeed(tile),3);
        for (float x = 64; x < MissionRoute.Width-36; x += rng.Next(54,116))
        {
            if (!tile.FloorSegments.Any(s => x >= s.StartX && x <= s.EndX)) continue;
            var p = Anchor(x,-24);
            // Sink the downhill end of each tuft or scree pile into its own shoulder.
            float slope = ScatterSlope(tile,x);
            var kind = rng.Next(2) == 0 ? pack.Scatter : pack.Edge;
            float size = rng.Next(14,31)*.01f;
            if (_deckProps.Place(kind,p.X,size,slope))
                batch.Draw(kind,p+Vector3.Down*(6+4*Mathf.Abs(slope)),size,body,body.Lerp(trim,.36f),slope);
            if (tile.CrossingHint.Length > 0 || tile.Event != RideEvent.None || tile.Transition) continue;
            if (rng.Next(3) == 0)
            {
                var foot = Base(x,-94)+Vector3.Down*25;
                var form = rng.Next(3) == 0 ? Signature(tile.Zone) : pack.Near;
                float scale = rng.Next(72,151)*.01f;
                if (MissionRoute.ShipDeck(tile.Zone)) scale *= .64f;
                float grade = split ? 0 : slope;
                if (_backdrop.Place(form,foot.X,scale,grade))
                {
                    Landmark(view,batch,form,foot,scale,shade,body,grade);
                    SoundSites.Add((foot+Vector3.Up.Rotated(Vector3.Back,grade)*56*scale,tile.Zone));
                    if (scale>=1 && form is (Form.Broadleaf or Form.Palm))
                        ExposedRoots(batch,new(foot.X,foot.Y+25,0),grade,scale*.79f);
                }
            }
            if (tile.NaturalGround) continue;
            if (rng.Next(3) == 0 && _frontLip.Place(pack.Edge,p.X,.12f,slope))
                batch.Draw(pack.Edge, Base(x,24)+Vector3.Down*6, .12f, shade, body,slope);
            if (rng.Next(6) == 0 && !RockBed(tile) && Mathf.Abs(tile.GetGroundYAt(x+32)-tile.GetGroundYAt(x-32)) < 24
                && _pylons.Reserve(p.X,58,58))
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
                // Vary the load without changing the seeded positions along the route.
                int load = platform++ % 3;
                if (pack.Scatter==Form.Scrap && load!=1) ScrapRack(batch,foot,body,load==2);
                else batch.Draw(pack.Scatter, foot, .82f, Ink, shade);
            }
        }
        var name = tile.LeftGroundY > tile.RightGroundY ? "StairAscent" : "StairDescent";
        var dressing = batch.Attach(view,Casting,stairs ? name : "DeckDressing",castShadow:true);
        if (stairs) dressing.Layers |= TrackLayer;
        if (stairs) dressing.SetMeta("tile_index", (int)(tile.Position.X / MissionRoute.Width));
        return stairs;
    }

    private static void ScrapRack(Scenery batch,Vector3 foot,Color body,bool loaded)
    {
        var iron = Ink.Lerp(Steel,.58f);
        var belt = body.Lerp(new Color("91522f"),.68f);
        batch.Part(foot+Vector3.Up*6,new(108,14,30),Ink,finish:FinishMap.Bulkhead);
        batch.Part(foot+new Vector3(0,12,15),new(94,4,5),iron);
        for (int s=-1;s<=1;s+=2)
        {
            batch.Part(foot+new Vector3(s*47,18,17),new(9,35,6),iron,-s*.27f);
            batch.Part(foot+new Vector3(s*51,33,17),new(12,8,8),Ink);
            batch.Part(foot+new Vector3(s*52,36,17),new(12,5,9),belt);
            batch.Part(foot+new Vector3(s*39,6,19),new(6,7,4),body,.78f);
        }
        if (!loaded) return;
        for (int row=0;row<3;row++)
        {
            float width = 94-row*12, y = 19+row*14;
            batch.Part(foot+Vector3.Up*y,new(width,13,23),iron,finish:FinishMap.Radiator);
            batch.Part(foot+new Vector3(0,y+5,11),new(width,3,4),body);
            batch.Part(foot+new Vector3(-2,y,11),new(width-13,6,2),Ink);
        }
        for (int s=-1;s<=1;s+=2)
        {
            batch.Part(foot+new Vector3(s*23,33,0),new(8,47,32),belt);
            batch.Part(foot+new Vector3(s*23,23,16),new(12,13,3),Ink);
            batch.Part(foot+new Vector3(s*23,23,18),new(7,6,3),iron);
        }
    }

    private static float ScatterSlope(LevelTile tile,float x)
    {
        float left = tile.GetGroundYAt(x-10), right = tile.GetGroundYAt(x+10);
        // At a gap or a step, use just the segment that supports the foot.
        return left == -1 || right == -1 || Mathf.Abs(left-right)>28
            ? -tile.GetGroundAngleAt(x) : Mathf.Atan2(left-right,20);
    }

    internal void BuildGrindSurface(Node3D root, GrindRail rail)
    {
        var style = Beam.Girder;
        var tint = Steel;
        float offset = 0;
        var first = rail;
        while (first.PrevRail is { } prev)
        {
            first = prev;
            offset += prev.Width;
        }
        // A through line, including a tile seam, has one profile and one glint.
        if (first.GetParent() is LevelTile tile)
        {
            var choices = Packs[tile.Zone].Rails;
            int index = tile.GetChildren().OfType<GrindRail>().TakeWhile(r => r != first)
                .Count(r => r.PrevRail?.GetParent() != tile);
            style = choices[(int)((uint)(TileSeed(tile)+index) % choices.Length)];
            if (rail.Finish != Beam.Auto)
                style = rail.Finish;
            else if (rail.Suspended)
                style = tile.Zone switch
                {
                    Biome.Jungle or Biome.Hills or Biome.Underwater => Beam.Vine,
                    Biome.Asteroid => Beam.Cable,
                    _ when GroundFinish(tile.Zone)==FinishMap.Panel => Beam.Chain,
                    _ => Beam.Rope
                };
            else if (style == Beam.Wall && tile.GetGroundYAt(first.Position.X)-first.Position.Y > 58)
                style = Beam.Ledge;
            tint = new Color(MissionRoute.Regions[(int)tile.Zone].Ground).Lerp(_wash,.2f);
        }
        rail.RenderedFinish = style;
        var parts = new Scenery();
        if (rail.GetParent() is LevelTile local) AddBiomeTrim(parts,rail,local.Zone,style,tint,offset);
        BuildGrindProfile(root,parts,rail,style,tint,offset);
        parts.Attach(root,Casting,style.ToString(),castShadow:true);
    }

    // Keep all biome details below the contact strip, including on worn lines.
    private void AddBiomeTrim(Scenery trim, GrindRail rail, Biome zone, Beam style, Color tint,float offset)
    {
        var accent = DeckTrim(zone);
        zone = MissionRoute.Habitat(zone);
        bool hanging = style is Beam.Rope or Beam.Vine or Beam.Cable or Beam.Chain;
        float y = style switch { Beam.Wall => -21, Beam.Truss => -14, _ => -11 };
        float z = style switch { Beam.Wall => 0, Beam.Ledge or Beam.IceShelf => 9, _ => 7 };
        if (rail.Width < 39 || style is Beam.Geode or Beam.Spine or Beam.Induction) return;
        // Measure along the whole crossing. Skip a fitting if its plate
        // would straddle a bend or cover the terminal.
        var rng = RailRandom(rail,style,offset);
        float gap = hanging ? 172 : 138;
        bool single = rail.PrevRail==null && rail.NextRail==null && rail.Width<gap*1.5f;
        float first = single ? rail.Width*.5f : Mathf.PosMod(gap*.5f-offset,gap);
        for (float along=first; along<rail.Width; along+=gap)
        {
            if (along<18 || along>rail.Width-18) continue;
            var p = new Vector3(along-rail.Width*.5f, y, z);
            if (zone is Biome.Jungle or Biome.Hills or Biome.Underwater or Biome.Caves)
            {
                // Growth follows the beam between fittings. Leave both
                // corners clear and carry the root back into the substrate.
                float drift = Mathf.Min(24,Mathf.Min(along,rail.Width-along)-18);
                p.X += drift*(rng.NextSingle()*2-1);
                trim.Branch(new(p.X,-6,0),p,4,tint,zone switch {
                    Biome.Underwater => FinishMap.Reef, Biome.Caves => FinishMap.Basalt, _ => FinishMap.Bark
                });
            }
            // A collar surrounds the beam. Recessed walls and ledges have
            // their own centerlines behind the grind cap.
            float center = style switch { Beam.Wall => -7.5f, Beam.Ledge or Beam.IceShelf => -3, _ => 0 };
            void Collar(float x,float dy,float w,float h,Color color,float angle=0,float lip=0,
                FinishMap finish=FinishMap.Alloy,bool striped=false)
                => trim.Part(new(p.X+x,p.Y+dy,center),new(w,h,2*(z+1.5f+lip-center)),color,angle,
                    finish:finish,striped:striped);
            switch (zone)
            {
                case Biome.Industrial: // hazard bands on the joint plates
                case Biome.Outpost: case Biome.GunDeck:
                    Collar(0,0,18,8,accent,finish:FinishMap.Enamel,striped:!rail.IsWorn);
                    break;
                case Biome.Station: // paired docking latches
                case Biome.Hangar: case Biome.Reactor:
                    Collar(0,0,24,7,Steel);
                    for (int s=-1;s<=1;s+=2)
                    {
                        Collar(s*9,-1,5,11,Ice,lip:1.2f);
                        Collar(s*4,0,4,3,accent,lip:.65f);
                    }
                    break;
                case Biome.Jungle:
                case Biome.Hills:
                    int leaves = zone == Biome.Jungle ? rng.Next(3,7) : rng.Next(2,5);
                    float sway = rng.NextSingle()*.54f-.27f;
                    for (int j=0;j<leaves;j++)
                    {
                        float angle = (2f*j/(leaves-1)-1)*1.09f+sway+rng.NextSingle()*.19f;
                        float length = zone == Biome.Jungle ? rng.Next(14,28) : rng.Next(8,18);
                        var axis = new Vector3(Mathf.Sin(angle),-Mathf.Cos(angle),0);
                        trim.Leaves.Part(p+axis*(length*.45f)+Vector3.Back*(2+j*.48f),
                            new(8,length,4),tint.Lerp(accent,.25f+.14f*j),angle+Mathf.Pi);
                    }
                    trim.Part(p+new Vector3(0,-1,2),new(5,4,8),tint.Darkened(.27f),sway,finish:FinishMap.Bark);
                    if (zone == Biome.Hills) trim.Part(p+new Vector3(0,-2,6),new(5,5,3),Gold,.78f);
                    break;
                case Biome.Desert: // sun-bleached wraps with loose ends
                    Collar(0,1,13,9,tint.Lightened(.3f),finish:FinishMap.Braid);
                    trim.Part(p+new Vector3(-3,-8,1),new(4,17,3),accent,-.25f,finish:FinishMap.Canvas);
                    trim.Part(p+new Vector3(5,-6,-2),new(3,12,3),accent,.2f,finish:FinishMap.Canvas);
                    break;
                case Biome.Mountain:
                    Collar(0,1,24,5,Ice,finish:FinishMap.Ice);
                    for (int j=-1;j<=1;j++)
                    {
                        float h = rng.Next(7,20);
                        trim.Shards.Part(p+new Vector3(j*6,-h*.5f,0),new(5,h,5),Ice.Darkened(.1f),Mathf.Pi-.2f*rng.NextSingle(),finish:FinishMap.Ice);
                    }
                    break;
                case Biome.Underwater:
                {
                    var coral = accent.Lerp(new Color("d78bac"),rng.NextSingle()*.57f);
                    var tip = p+new Vector3(rng.Next(-4,5),-rng.Next(9,19),1);
                    trim.Branch(p,tip,4,coral,FinishMap.Reef);
                    int forks = rng.Next(2,5);
                    for (int j=0;j<forks;j++)
                    {
                        float s = j%2==0 ? 1 : -1;
                        var joint = p.Lerp(tip,(j+1f)/forks);
                        var bud = joint+new Vector3(s*rng.Next(4,10),-rng.Next(4,11),1);
                        trim.Branch(joint,bud,2.8f,coral,FinishMap.Reef);
                        trim.Part(bud,new(4,5,4),coral.Lerp(Ice,.43f),-s*.4f,finish:FinishMap.Reef);
                    }
                    break;
                }
                case Biome.Caves:
                {
                    int spikes = rng.Next(2,6);
                    float lean = rng.NextSingle()*.46f-.23f;
                    for (int j=0;j<spikes;j++)
                    {
                        float f = 2f*j/(spikes-1)-1;
                        float a = lean+f*(.21f+rng.NextSingle()*.37f);
                        float h = rng.Next(7,24);
                        var root = p+new Vector3(4*f,1,f);
                        var axis = new Vector3(Mathf.Sin(a),-Mathf.Cos(a),0);
                        trim.Shards.Part(root+axis*h*.46f,new(7,h,6),accent.Darkened(rng.NextSingle()*.36f),
                            Mathf.Pi+a,yaw:a*3);
                    }
                    break;
                }
                case Biome.Ruins:
                case Biome.Asteroid: case Biome.Barrens:
                    Collar(0,-4,14,14,tint.Darkened(.5f),Mathf.Pi/4,finish:FinishMap.Masonry);
                    Collar(0,-4,9,9,accent,Mathf.Pi/4,1,FinishMap.Inlay);
                    break;
                case Biome.City:
                    Collar(0,-1,28,8,Ink);
                    Collar(0,-1,18,3,accent,lip:.7f,finish:FinishMap.Enamel);
                    break;
            }
        }
    }

    private static void BuildGrindDetails(Scenery parts, Scenery core, float w, Beam style, Color tint, System.Random rng)
    {
        var shade = tint.Darkened(.42f);
        var face = tint.Lightened(.25f);
        if (style == Beam.Wall)
        {
            // Recess the masonry behind the rider so the lower route stays readable.
            core.Part(new(0,-24,-9),new(w,42,11),shade,finish:FinishMap.Masonry);
            core.Part(new(0,-6,-5),new(w,6,18),face,finish:FinishMap.Inlay);
            for (int row=0; row<3; row++)
                for (float x = -w/2-24*(row%2); x < w/2; x+=48)
                {
                    float l = Mathf.Max(x,-w/2), r = Mathf.Min(x+48,w/2);
                    if (r-l <= 2) continue;
                    parts.Part(new((l+r)/2,-14-row*12,-8.5f),new(r-l-2,10,14),
                        row == 1 ? tint : tint.Lightened(rng.NextSingle()*.21f),finish:row==1 ? FinishMap.Inlay : FinishMap.Masonry);
                    if (r-l>30 && row==0)
                        parts.Part(new(l+6,-11,-8.5f),new(6,6,17),face,.785f,finish:FinishMap.Sandstone);
                }
        }
        else if (style is Beam.Ledge or Beam.IceShelf)
        {
            bool frost = style == Beam.IceShelf;
            var map = frost ? FinishMap.Ice : FinishMap.Panel;
            core.Part(new(0,-10,-5),new(w,13,21),shade,finish:map);
            core.Part(new(0,-6,-3),new(w,5,24),frost ? Ice : face,finish:map);
            if (frost)
                for (float x=10-w/2; x<w/2-7; x+=rng.Next(10,19))
                    parts.Rocks.Part(new(x,-10,4),new(rng.Next(13,22),rng.Next(6,13),12),Ice.Lerp(tint,.44f),
                        .14f*Mathf.Sin(x),finish:map,yaw:x);
            for (float x=20-w/2; x<w/2-16; x+=frost ? rng.Next(39,83) : 64)
            {
                if (frost)
                {
                    int tips = rng.Next(2,6);
                    float tilt = rng.NextSingle()*.26f-.13f;
                    for (int j=0;j<tips;j++)
                    {
                        float h = rng.Next(8,30), angle = tilt+rng.NextSingle()*.13f-.065f;
                        var start = new Vector3(x+(j-(tips-1)*.5f)*5,-13,rng.Next(-1,4));
                        var tip = start+new Vector3(Mathf.Sin(angle),-Mathf.Cos(angle),0)*h;
                        parts.Shards.Part(start.Lerp(tip,.47f),new(rng.Next(3,8),h,6),Ice.Darkened(rng.NextSingle()*.31f),
                            Mathf.Pi+angle,finish:map,yaw:x+j);
                    }
                }
                else
                {
                    parts.Part(new(x,-21,-4),new(29,6,12),tint,.7f,finish:FinishMap.Alloy);
                    parts.Part(new(x-8,-27,-4),new(4,4,14),shade,.785f);
                    parts.Part(new(x+9,-12,-4),new(11,7,23),Ink);
                    parts.Part(new(x+9,-12,-4),new(5,2,24),Cyan);
                }
            }
        }
    }

    private void BuildBreakable(Node3D root, LootProp loot)
    {
        var body = loot.GetParent() is LevelTile tile
            ? new Color(MissionRoute.Regions[(int)tile.Zone].Ground).Lerp(_wash,.3f) : Steel;
        int seed = loot.GetParent() is LevelTile owner ? TileSeed(owner) : 0;
        // Stable at a given site, independent of the reward and combat RNGs.
        int variant = Mathf.PosMod(unchecked(seed+Mathf.RoundToInt(loot.Position.X)),3);
        var details = new Scenery();
        switch (loot.Type)
        {
            case LootType.Crate:
                if (variant==2) PressureTank(root,details,body);
                else if (variant==1) FieldPack(root,details,body);
                else
                {
                    // The carbon shell forms the lid and both ends. The
                    // bulkhead panels project through it on the long faces.
                    Cowl(root,default,new(31,24,17),Ink,finish:FinishMap.Carbon,profile:Casting)
                        .PrintPanel(end:PanelPrint.Vent,top:PanelPrint.Pack);
                    Cowl(root,default,new(28,21,19),body,finish:FinishMap.Bulkhead,profile:Casting);
                    for (int s=-1;s<=1;s+=2)
                    {
                        Cowl(root,new(s*9,0,0),new(3.2f,24.6f,21),Gold,finish:FinishMap.Braid);
                        details.Part(new(0,s*8,0),new(28,3,20),Steel,finish:FinishMap.DeckPlate);
                        details.Part(new(s*13,0,0),new(3,12,20),Steel,finish:FinishMap.Grate);
                        details.Part(new(s*15.43f,5,0),new(.88f,2.4f,11),Steel);
                        details.Part(new(s*15.84f,5,0),new(.54f,1.1f,8),Ink);
                        for (int end=-1;end<=1;end+=2)
                        {
                            var buckle = new Vector3(s*9,end*7,0);
                            details.Part(buckle,new(5,4,22),Ink);
                            details.Part(buckle,new(3.6f,2.8f,23),ArmorDetails.Alloy);
                            details.Part(buckle,new(2.1f,1.23f,23.35f),Ink);
                            details.Part(buckle,new(.7f,1.55f,23.65f),ArmorDetails.Brass);
                            details.Part(new(s*13,end*9,0),new(7,3,21),Steel,-s*end*.73f,finish:FinishMap.Armor);
                            details.Part(new(s*13,end*9,0),new(3.7f,.73f,21.4f),ArmorDetails.Alloy,-s*end*.73f);
                        }
                    }
                    Cowl(root,default,new(11,11,22),Ink,profile:Casting).PrintPanel(PanelPrint.Bezel);
                    Hull(root,default,new(6,6,24),Gold,Mathf.Pi/4);
                    details.Part(default,new(2.6f,2.6f,25),Ice,Mathf.Pi/4);
                }
                break;
            case LootType.Scrap:
                Cowl(root,new(0,-4,0),new(36,9,19),body,finish:FinishMap.Copper);
                if (variant==0)
                    for (int i=-1; i<=1; i++)
                        Cowl(root,new(i*11,3,0),new(8,14,15),i == 0 ? ArmorDetails.Brass : Steel,
                            i*.54f,FinishMap.Radiator,Collar);
                else if (variant==1)
                {
                    // A cut motor with exposed copper windings.
                    Cowl(root,new(1,4,0),new(15,27,15),Steel,1.38f,FinishMap.HeatShield,Collar);
                    for (int i=-2;i<=2;i++)
                        Cowl(root,new(i*4,4-i*.77f,0),new(16,2.7f,16),ArmorDetails.Brass,
                            1.38f,FinishMap.Copper,Collar);
                }
                else
                {
                    Cowl(root,new(-5,4,0),new(21,14,12),Ink,-.18f,FinishMap.Radiator,Casting);
                    for (int i=-2;i<=2;i++)
                        details.Part(new(i*3.7f-5,5-i*.67f,0),new(2.1f,17,15),Steel,-.18f);
                    for (int j=0;j<2;j++)
                        details.Part(new(10+j*4,5-j*2,1),new(4,16,6),ArmorDetails.Brass,-.41f,finish:FinishMap.Copper);
                }
                Cowl(root,new(0,-3,0),new(34,3,20),Gold);
                details.Part(new(0,-6,0),new(34,3,21),Ink,finish:FinishMap.Grate);
                details.Part(new(0,-3,0),new(13,2.55f,20.33f),ArmorDetails.Brass,striped:true);
                for (int s=-1;s<=1;s+=2)
                {
                    details.Part(new(14*s,-4,0),new(5,8,21.5f),ArmorDetails.Iron);
                    details.Part(new(14*s,-4,0),new(3,3,22),ArmorDetails.Alloy,.785f);
                    details.Part(new(14*s,-4,0),new(1.45f,1.45f,22.4f),Ink,.785f);
                    details.Part(new(9*s,-3,0),new(1.24f,3.6f,20.35f),ArmorDetails.Brass,-s*.38f);
                }
                if (variant!=0)
                {
                    // The motor has a bent supply pipe; the radiator has a split feed.
                    var hose = variant==1 ? ArmorDetails.Brass : new Color("b04a31");
                    details.Part(new(-13,5,7),new(3,11,3),Ink,.17f);
                    details.Part(new(-12,11,7.25f),new(3,7,3),hose,-.63f);
                    details.Part(new(-6,13,7.6f),new(10,2.4f,3),hose,-.1f);
                    details.Part(new(-2,10,7.2f),new(3,7,3),Ink,.13f);
                    for (int x=-10;x<=-2;x+=8)
                        details.Part(new(x,12.6f-(x+6)*.1f,7.8f),new(2.2f,3.3f,3.4f),Steel,-.1f,finish:FinishMap.Alloy);
                }
                int sideOfGear = variant==0 ? -1 : 1;
                var cog = new Node3D { Position = new(sideOfGear*9,variant==1 ? 3 : 5,10),
                    Rotation = new(.18f,.3f,.36f+variant*.32f) };
                root.AddChild(cog);
                Fit(cog,ScrapGear());
                // The shaft runs into the pile and the hub on the opposite face.
                details.Part(new(sideOfGear*9,variant==1 ? 3 : 5,0),new(5,5,21),Steel,.45f);
                details.Part(new(sideOfGear*9,variant==1 ? 3 : 5,-8),new(8,8,3),ArmorDetails.Iron);
                break;
            case LootType.MineralPatch:
                Cowl(root,new(0,-4,0),new(24,11,16),body,finish:FinishMap.Fault,profile:Boulder);
                var crystals = SiteRandom(new(loot.Position.X,loot.Position.Y,0),seed);
                for (int i=-1; i<=1; i++)
                {
                    float angle = variant switch { 1 => .32f-i*.17f, 2 => -i*.7f, _ => -i*.48f };
                    float h = variant switch { 1 => 18-i*5, 2 => i==0 ? 13 : 20, _ => i==0 ? 22 : 15+i*2 };
                    h += (crystals.NextSingle()-.5f)*3;
                    angle += (crystals.NextSingle()-.5f)*.21f;
                    var axis = new Vector3(-Mathf.Sin(angle),Mathf.Cos(angle),0);
                    var center = new Vector3(i*5,-5,i==0 ? -3 : 0)+axis*(h*.5f);
                    OreShard(root,loot,i+1,center,new(variant==2 ? 6 : 8,h,8),angle);
                    details.Splinter(loot,i+1,new(i*6+2,2,5),new(4,8+i,4),.34f-i*.53f,.2f);
                    details.Splinter(loot,i+1,new(i*7,-1+i,-6),new(3.5f,7+i,4),-i*.6f+.21f);
                    if (variant==2)
                        details.Splinter(loot,i+1,new(i*4-1,2,3),new(4,15-i*3,5),-.18f-i*.34f);
                    for (int k=0;k<3;k++)
                    {
                        float size = 1.4f+crystals.NextSingle()*2.6f;
                        var at = new Vector3(i*8+3*crystals.NextSingle()-1.5f,-2+k*.91f,k==1 ? -7 : 9);
                        details.Splinter(loot,i+1,at,new(size*.86f,size*1.54f,size),crystals.NextSingle()*1.6f-.8f,k*.12f);
                    }
                }
                // Turn each exposed rock to a different face and let a few
                // slivers of the same ore emerge between the front stones.
                for (int i=-1;i<=1;i++)
                {
                    var rock = Cowl(root,new(i*8,-3.8f,8),new(10.6f-i,8+i,8),body.Lightened(.1f+i*.045f),
                        finish:FinishMap.Fault,profile:Boulder);
                    rock.Rotation = new(.11f*i,variant*.85f+i*1.7f,i*.42f);
                    if (i==0) continue;
                    details.Splinter(loot,i+1,new(i*4,-1.9f,10.4f),new(2.1f,5+i,2.8f),-i*.48f);
                    details.Splinter(loot,1,new(i*5.5f,-2.4f,10.1f),new(1.4f,3.4f,2.1f),-i*.86f);
                }
                details.Attach(root,Quartz,"OreSplinters",castShadow:true).MaterialOverride = _gem;
                return;
        }
        details.Attach(root,Casting,"SalvageHardware",castShadow:true);
    }

    // Each site owns its detail rolls. Changing a branch count cannot move
    // the next plant, alter a mission roll or reshuffle another layer.
    private static System.Random SiteRandom(Vector3 p,int kind) => new(unchecked(
        Mathf.RoundToInt(p.X*8)*73856093 ^ Mathf.RoundToInt(p.Y*8)*19349663 ^
        Mathf.RoundToInt(p.Z*8)*83492791 ^ kind*104729));

    // VistaLights reads the optic from instance alpha in place of a finish.
    private enum VistaLight { Lamp, Window, Exhaust }

    // Batch static, non-interactive pieces locally so offscreen tiles can be culled.
    private sealed partial class Scenery
    {
        private readonly List<(Transform3D Pose, Color Color, Color Bend)> _pieces = new();
        private readonly ShaderMaterial _foliage;
        private readonly FinishMap _finish;
        private bool _flexible;
        private Scenery _leaves, _shards, _crowns, _rocks, _stems, _sprigs, _sponges, _limbs, _vessels, _caps, _blades;
        private Scenery _asteroids, _columns, _cones, _radomes;
        public Scenery Radomes => _radomes ??= new(_foliage,FinishMap.Alloy);
        public Scenery Columns => _columns ??= new(_foliage,FinishMap.Basalt);
        public Scenery Cones => _cones ??= new(_foliage,FinishMap.Fault);
        public Scenery Asteroids => _asteroids ??= new(_foliage,FinishMap.Basalt);
        public Scenery Leaves => _leaves ??= new(_foliage,FinishMap.Frond);
        public Scenery Shards => _shards ??= new(_foliage,FinishMap.Prism);
        public Scenery Crowns => _crowns ??= new(_foliage,FinishMap.Leaf);
        private Scenery Stems => _stems ??= new(_foliage,FinishMap.Leaf);
        private Scenery Sprigs => _sprigs ??= new(_foliage,FinishMap.Moss);
        public Scenery Sponges => _sponges ??= new(_foliage,FinishMap.Polyp);
        public Scenery Limbs => _limbs ??= new(_foliage,FinishMap.Bark);
        public Scenery Vessels => _vessels ??= new(_foliage,FinishMap.Panel);
        public Scenery Caps => _caps ??= new(_foliage,FinishMap.Spore);
        private Scenery Blades => _blades ??= new(_foliage,FinishMap.Leaf);
        public Scenery Rocks => _rocks ??= new(_foliage,FinishMap.Basalt);

        public Scenery(ShaderMaterial foliage = null, FinishMap finish = FinishMap.Alloy)
        {
            _foliage = foliage;
            _finish = finish;
        }
        public void Lamp(Vector3 center, float width, float height, Color tint, float angle = 0,
            VistaLight kind = VistaLight.Lamp)
        {
            var pose = new Basis(Vector3.Back,angle)*Basis.FromScale(new(width+10,height+10,1));
            _pieces.Add((new(pose,center),new(tint,.5f*(int)kind),default));
        }
        public void SideLights(Vector3 center, float offset, float width, float height, Color tint, float angle = 0,
            VistaLight kind = VistaLight.Lamp)
        {
            Lamp(center+Vector3.Back*offset,width,height,tint,angle,kind);
            Lamp(center+Vector3.Forward*offset,width,height,tint,angle,kind);
        }
        public void Wheel(Vector3 center,float diameter,float depth,Color color)
        {
            var pose = new Basis(Vector3.Right,Mathf.Pi/2)*Basis.FromScale(new(diameter,depth,diameter));
            Vessels._pieces.Add((new(pose,center),SurfaceMaps.WithFinish(color,FinishMap.Alloy),default));
        }
        public void Branch(Vector3 a,Vector3 b,float width,Color wood,FinishMap finish=FinishMap.Bark)
        {
            var d = b-a;
            float length = d.Length();
            if (length<.01f) return;
            // Aim the local X axis along the limb, overlapping at each joint.
            Part((a+b)*.5f,new(length+width*.8f,width,width*1.2f),wood,
                Mathf.Atan2(d.Y,d.X),finish:finish,yaw:-Mathf.Asin(d.Z/length));
        }

        // The bough mesh grows along local Y, with its wide end at the root.
        // Swing it onto the full 3D segment so deep forks still meet the stem.
        public void Taper(Vector3 root,Vector3 tip,float width,Color color,FinishMap finish=FinishMap.Bark)
        {
            var d = tip-root;
            float length = d.Length();
            if (length<.01f) return;
            var aim = new Basis(new Quaternion(Vector3.Up,d/length));
            var pose = aim*Basis.FromScale(new(width*1.2f,length+width*.69f,width*1.2f));
            _pieces.Add((new(pose,(root+tip)*.5f),SurfaceMaps.WithFinish(color,finish),default));
        }

        public void Splinter(LootProp loot,int index,Vector3 center,Vector3 size,float angle,float pale=0)
        {
            // MineralCut reads the mineral ID in place of the scenery finish byte.
            var tint = new Color(loot.OreColor(index).Lightened(pale),(1+(int)loot.OreMineral(index))/255f);
            var basis = new Basis(Vector3.Back,angle)*Basis.FromScale(size);
            _pieces.Add((new Transform3D(basis,center),tint,default));
        }

        public void Part(Vector3 center, Vector3 size, Color color, float angle = 0, Color bend = default,
            FinishMap? finish = null, float yaw = 0, bool striped = false, bool lit = false)
        {
            var basis = new Basis(Vector3.Back, angle);
            if (yaw!=0) basis *= new Basis(Vector3.Up,yaw);
            basis *= Basis.FromScale(size);
            _flexible |= bend.A != 0;
            var paint = SurfaceMaps.WithFinish(color,finish ?? _finish);
            // Six bits for the finish, then glow and hazard stripes.
            // Custom data remains available for plant motion.
            if (striped) paint.A += 128/255f;
            if (lit) paint.A += 64/255f;
            _pieces.Add((new Transform3D(basis, center), paint, bend));
        }

        // Limit shadow casting to the track and its immediate surroundings.
        public MultiMeshInstance3D Attach(Node3D parent, Mesh mesh, string name = "Landmark", bool castShadow = false)
        {
            // Keep specialized silhouettes in the same local space and culling group.
            var root = AttachPieces(parent,mesh,name,castShadow);
            void Group(Scenery pieces, Mesh shape, string label)
            {
                var batch = pieces.AttachPieces(root ?? parent,shape,root == null ? name : label,castShadow);
                root ??= batch;
            }
            if (_leaves != null) Group(_leaves,Leaf,"Leaves");
            if (_shards != null) Group(_shards,Quartz,"Shards");
            if (_crowns != null) Group(_crowns,Canopy,"Crowns");
            if (_rocks != null) Group(_rocks,Boulder,"Boulders");
            if (_asteroids != null) Group(_asteroids,_asteroid ??= ImpactRock(),"ImpactBasins");
            if (_columns != null) Group(_columns,_column ??= Escarpment(false),"Columns");
            if (_cones != null) Group(_cones,_cone ??= Escarpment(true),"Volcanoes");
            if (_radomes != null) Group(_radomes,_radome ??= Radome(),"Radomes");
            if (_stems != null) Group(_stems,CactusStem,"CactusStems");
            if (_sprigs != null) Group(_sprigs,Sprig,"EvergreenSprigs");
            if (_sponges != null) Group(_sponges,Sponge,"SpongeTubes");
            if (_limbs != null) Group(_limbs,Bough,"Branches");
            if (_vessels != null) Group(_vessels,Vessel,"Vessels");
            if (_caps != null) Group(_caps,Cap,"MushroomCaps");
            if (_blades != null) Group(_blades,KelpBlade,"KelpBlades");
            return root;
        }

        private MultiMeshInstance3D AttachPieces(Node3D parent, Mesh mesh, string name, bool castShadow)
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
                CastShadow = castShadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off };
            parent.AddChild(instance);
            return instance;
        }

        // Base pivot; silhouettes use a nominal 100-unit height.
        public void Draw(Form form, Vector3 p, float scale, Color body, Color accent, float slope = 0)
        {
            if (form >= Form.Kiln)
            {
                DrawRegional(form,p,scale,body,accent,slope);
                return;
            }
            float flex = form switch {
                Form.Grass or Form.Fern => .14f, Form.Palm => .08f, Form.Kelp => -.16f,
                Form.Pine or Form.Fir or Form.Broadleaf => .035f, _ => 0
            };
            bool plant = flex!=0 && _foliage!=null;
            float phase = Mathf.PosMod(p.X*.014f,Mathf.Tau);
            var random = SiteRandom(p,(int)form);
            float Range(float low,float high) => Mathf.Lerp(low,high,random.NextSingle());
            float variant = Range(-1,1), habit = Range(-1,1), spread = Range(-1,1);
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
            // Reserve the same depth on either side of the root. A wide
            // capstone turned edge-on can otherwise reach the traffic lane.
            float thickness = wild && p.Z < -50 ? Mathf.Min(scale,(-p.Z-50)/62) : scale;
            void B(float x, float y, float w, float h, Color color, float tilt = 0, float z = 0, float depth = 20,
                Scenery shape = null, FinishMap? finish = null,float yaw=0)
            {
                var offset = frame*new Vector3(facing*x*scale,y*scale,z*thickness);
                var size = new Vector3(w*scale,h*scale,depth*thickness);
                if (wild && yaw!=0 && p.Z < -50)
                {
                    // Fit the rotated cross-section without pushing its center
                    // behind the stem or changing the height of adjoining beds.
                    float reach = .55f*(Mathf.Abs(Mathf.Sin(yaw))*size.X+Mathf.Abs(Mathf.Cos(yaw))*size.Z);
                    float room = -50-p.Z-Mathf.Abs(offset.Z);
                    if (reach>room) { size.X *= room/reach; size.Z *= room/reach; }
                }
                // Height above root, nominal height, shared wave phase, flexibility.
                Color bend = plant ? new(offset.Y,100*scale,phase,flex) : default;
                (shape ?? this).Part(p+offset,size,color,facing*tilt+slope,bend,
                    finish ?? (shape == null ? surface : null),yaw*facing);
            }
            void Limb(Vector2 from,Vector2 to,float width,Color color,float z=0)
            {
                var d = to-from;
                var center = (from+to)*.5f;
                B(center.X,center.Y,width,d.Length()+width*.56f,color,-Mathf.Atan2(d.X,d.Y),z,width,Limbs);
            }
            switch (form)
            {
                case Form.Derrick:
                {
                    var alloy = body.Lerp(new Color("788694"),.45f);
                    var paint = accent.Lerp(new Color("dd843a"),.55f);
                    B(0,44,7,88,body); B(19,84,104,5,body); B(-19,76,24,11,shade);
                    B(17,93,44,2,body,-.42f); B(0,93,4,22,body);
                    B(56,81,12,8,shade,0,0,12);
                    B(56,81,6,5,accent,0,0,14);
                    B(-13,83,13,9,accent,0,0,23);
                    for (int i=0;i<5;i++) B(0,10+i*15,18,3,shade,i%2==0 ? .74f : -.74f);
                    for (int i=0;i<8;i++) B(-26+i*12,90,2,13,body,i%2==0 ? .85f : -.85f,2,4);
                    B(16,95,97,2,body,0,2,4);
                    for (int i=0;i<5;i++)
                        B(-15+i*17,90,2,19,shade,i%2==0 ? 1.05f : -1.05f,4,3);
                    B(-20,85,19,6,accent,0,0,24);
                    for (int s=-1;s<=1;s+=2)
                    {
                        B(s*7,38,3,79,body,0,5,6);
                        B(s*7,15,6,29,shade,s*.33f,4,9);
                        B(s*5,69,4,6,accent,0,11,3);
                    }
                    B(-20,76,18,7,paint,0,0,23,finish:FinishMap.Radiator);
                    B(0,48,19,6,body,0,0,22);
                    B(0,48,12,2,accent,0,0,24);
                    // Operator cab, glazing and sun visor sit just below the
                    // truss, opposite the moving load.
                    B(17,74,21,16,alloy,0,7,15,finish:FinishMap.Bulkhead);
                    B(17,76,17,8,shade,0,7,18,finish:FinishMap.Carbon);
                    for (int j=-1;j<=1;j++)
                        B(17+j*5.5f,76,4.4f,6,j==1 ? highlight : alloy.Lightened(.16f),0,7,20);
                    B(18,81,24,2,paint,0,12,13,finish:FinishMap.Copper);
                    B(16,67,28,3,shade,0,9,19);
                    B(16,71,28,1,alloy,0,19,1);
                    for (int j=-2;j<=2;j++) B(16+j*6.5f,69,1,5,alloy,0,19,1);
                    B(0,72,12,12,shade,.785f,0,24);
                    B(0,72,7,7,alloy,.785f,0,26);
                    for (int k=0;k<4;k++) B(33+k*10,85,4,2,paint,0,0,23);
                    break;
                }
                case Form.Dock:
                    B(0,26,15,52,shade);
                    B(0,57,10,25,body);
                    B(0,65,16,16,shade,.785f,0,14);
                    // The axle joins the fixed bearing to the ring at Z = 11.
                    B(0,65,8,8,shade,.785f,8,16);
                    B(0,65,10,10,accent,.785f,17,5);
                    B(0,65,5,5,shade,.785f,19.5f,3);
                    B(0,12,28,22,shade);
                    for (int s=-1;s<=1;s+=2)
                    {
                        B(s*8,24,4,44,body,s*.13f,4,8);
                        B(s*12,17,3,25,shade,s*.41f,4,7);
                    }
                    B(0,18,11,19,body,0,0,23,finish:FinishMap.Radiator);
                    for (int s=-1;s<=1;s+=2)
                    {
                        B(9*s,41,5,28,shade,-s*.19f,-4,6);
                        B(11*s,52,7,9,body,0,-3,7,finish:FinishMap.Panel);
                        B(11*s,52,4,3,highlight,0,-3,9);
                        B(s*14,9,7,14,body,0,2,14);
                    }
                    break;
                case Form.Palm:
                {
                    var wood = body.Lerp(new Color("80503c"),.58f);
                    int rings = random.Next(6,10);
                    float height = 74+13*habit;
                    Vector2 Spine(float t) => new((-14+11*variant)*t+spread*9*Mathf.Sin(t*3.8f),height*t);
                    for (int j=0;j<rings;j++)
                    {
                        float t = (float)j/rings;
                        var from = Spine(t);
                        var to = Spine((j+1f)/rings);
                        float width = 17-7*t;
                        Limb(from,to,width,wood);
                        B(from.X,from.Y,width,Range(2,4),wood.Lightened(.17f),(to-from).Angle()-Mathf.Pi/2,0,width,Limbs);
                    }
                    var heart = Spine(1);
                    int fronds = random.Next(6,10);
                    for (int i=0;i<fronds;i++)
                    {
                        float fan = 2f*i/(fronds-1)-1;
                        float a = fan*1.87f+Range(-.18f,.18f)+.22f*variant;
                        float len = Range(24,42)+6*Mathf.Abs(fan);
                        var axis = new Vector2(Mathf.Sin(a),Mathf.Cos(a));
                        var knuckle = heart+axis*len;
                        float z = Range(-6,5);
                        var tint = body.Lerp(accent,Range(.04f,.72f));
                        var mid = heart+axis*len*.48f;
                        B(mid.X,mid.Y,Range(13,20),len+9,tint,-a,z,9,Leaves,yaw:Range(-.55f,.55f));
                        float bend = a+Mathf.Sign(a)*Range(.54f,1.24f);
                        B(knuckle.X+Mathf.Sin(bend)*9,knuckle.Y+Mathf.Cos(bend)*9,11,26,tint,-bend,z,7,Leaves);
                        int splits = random.Next(2,6);
                        for (int j=0;j<splits;j++)
                        {
                            var basePoint = heart+axis*len*(.27f+j*.71f/splits);
                            float angle = Mathf.Sign(a)*Range(.26f,1.19f);
                            float blade = Range(14,27)-j*1.7f;
                            B(basePoint.X+Mathf.Sin(angle)*blade*.34f,basePoint.Y-Mathf.Cos(angle)*blade*.34f,
                                7,blade,j==1 ? accent : tint,angle+Mathf.Pi,z+3,6,Leaves,yaw:Range(-.6f,.6f));
                        }
                    }
                    int fruit = random.Next(1,5);
                    for (int j=0;j<fruit;j++)
                        B(heart.X-7+j*5,heart.Y-Range(5,10),9,13,wood.Lightened(.15f),.3f*j,7,9,Crowns,FinishMap.Bark);
                    break;
                }
                case Form.Windmill:
                    B(0,33,8,66,body);
                    B(0,66,16,11,shade,0,0,20);
                    B(0,66,6,6,body,.4f,12,10);
                    B(0,66,10,10,shade,.4f,17,6);
                    B(0,66,5,5,accent,.4f,21,3);
                    B(0,12,16,24,shade); B(0,22,19,3,accent,0,0,23);
                    B(0,12,12,10,body,0,0,22,finish:FinishMap.Radiator);
                    B(0,55,16,2,shade,0,0,17);
                    for (int s=-1;s<=1;s+=2)
                    {
                        B(s*7,58,1,8,body,0,6,1);
                        B(s*6,48,2,14,body,-s*.27f,1,5);
                        B(s*3,39,1.4f,34,shade,0,9.5f,3,finish:FinishMap.Copper);
                    }
                    B(0,61,15,1,body,0,7,1);
                    for (int j=0;j<7;j++) B(0,26+4*j,7,1,body,0,10.5f,2);
                    B(0,3,21,6,shade,0,0,22);
                    break;
                case Form.Hoodoo:
                {
                    // Keep the core behind the projecting bands. Different
                    // neck heights and cap widths break up adjacent stacks.
                    int beds = random.Next(5,10);
                    float rise = (77+9*variant)/(beds-1);
                    B(0,33,24,111,shade,variant*.035f,-6,20,Rocks,surface,habit);
                    float y = 5, dip = Range(-.13f,.13f);
                    for (int j=0;j<beds;j++)
                    {
                        float t = (float)j/(beds-1);
                        float neck = Mathf.Abs(t-.57f-spread*.18f);
                        float w = Range(22,34)+neck*43;
                        if (j==beds-1) w += Range(6,25);
                        float x = 5*Mathf.Sin(j*.81f)+9*t*habit+Range(-3,3);
                        float a = dip+Range(-.092f,.092f);
                        float h = rise*Range(.72f,1.23f);
                        B(x,y,w,h*1.94f,body.Lerp(shade,Range(.05f,.78f)),a,0,w*.87f,Rocks,surface,j*1.4f);
                        if (j==beds-1 || random.Next(4)>0)
                            B(x-2,y+h*.49f,w+Range(-7,7),Range(4,11),j==beds-1 ? accent : body.Lightened(.13f),
                                a,3,w*.81f,Rocks,surface,j*.8f);
                        y += h;
                    }
                    B(-19,13,34,Range(29,59),shade,-.21f,8,26,Rocks,surface,habit);
                    break;
                }
                case Form.Fir: case Form.Pine:
                {
                    var trunk = body.Lerp(new Color("624139"),.68f);
                    float wind = Range(-.94f,.94f);
                    Vector2 Stem(float y) => new(wind*y*.09f+variant*Mathf.Max(0,y-57)*.14f,y);
                    Limb(Stem(-2),Stem(57),13,trunk);
                    Limb(Stem(57),Stem(98),9,trunk);
                    for (int j=-1;j<=1;j+=2)
                        Limb(Stem(17),new(j*Range(7,15),-2),6,trunk.Lightened(.12f),3);
                    bool snowy = form==Form.Fir;
                    var needles = body.Lerp(new Color("216054"),.63f);
                    var snow = accent.Lerp(Ice,.59f);
                    float low = Range(29,48);
                    for (int side=-1;side<=1;side+=2)
                    {
                        // Wind shears off the exposed tips. Each side has its
                        // own starting height, branch count and snow pockets.
                        int branches = random.Next(4,7);
                        float start = low+side*Range(2,9);
                        for (int i=0;i<branches;i++)
                        {
                            float t = (float)i/(branches-1);
                            var root = Stem(Mathf.Lerp(start,94,t)+Range(-3,3));
                            float reach = (36-23*t)*(1+.18f*spread+side*wind*.19f)*Range(.78f,1.16f);
                            float fall = Mathf.Min(root.Y-9,reach*Range(.21f,.83f));
                            var tip = root+new Vector2(side*reach,-fall);
                            Limb(root,tip,5-t*2,trunk);
                            var tint = needles.Lightened(Range(-.13f,.14f));
                            int tufts = Mathf.Clamp(Mathf.RoundToInt(reach/7)+1,3,6);
                            for (int j=0;j<tufts;j++)
                            {
                                float f = (j+Range(.03f,.42f))/tufts;
                                var at = root.Lerp(tip,f);
                                float a = .39f+f*.92f+Range(-.22f,.26f);
                                float len = (28-10*t-f*7)*Range(.82f,1.25f);
                                B(at.X+side*Mathf.Sin(a)*len*.32f,at.Y-Mathf.Cos(a)*len*.32f,
                                    17-6*t,len,j%2==0 ? tint : tint.Darkened(.17f),
                                    Mathf.Pi+side*a,Range(0,7),15,Sprigs,yaw:Range(-.8f,.8f));
                            }
                            float tilt = -side*Mathf.Atan2(fall,reach);
                            var mid = root.Lerp(tip,.5f);
                            B(mid.X,mid.Y+2,13-t*4,root.DistanceTo(tip)+7,tint.Lightened(.11f),
                                tilt-side*Mathf.Pi/2,4,13,Sprigs);
                            if (snowy && Range(0,1)>.19f+side*wind*.17f)
                            {
                                float cover = Range(.46f,1);
                                var drift = root.Lerp(tip,cover*.5f);
                                // Pack snow along the bough and let a thin scalloped lip
                                // hang over the needles. Keep the icicle seated in the lip.
                                float length = root.DistanceTo(tip)*cover+5;
                                float thick = Range(4,8);
                                B(drift.X,drift.Y+4,length,thick,snow,tilt,7,15,Crowns,FinishMap.Ice);
                                var crest = root.Lerp(tip,cover*(.29f+.12f*wind));
                                B(crest.X,crest.Y+5.5f,length*.59f,thick*.89f,snow.Lightened(.17f),
                                    tilt*.8f,8,13,Crowns,FinishMap.Ice);
                                var lip = root.Lerp(tip,cover*.87f);
                                B(lip.X,lip.Y+2,Range(8,15),Range(4,7),snow,tilt*.65f,10,13,Crowns,FinishMap.Ice);
                                if (random.Next(3)==0)
                                    B(lip.X,lip.Y-2,4,Range(8,17),snow,Mathf.Pi+side*.11f,11,5,Shards,FinishMap.Ice);
                            }
                            if (t<.68f && random.Next(4)==0)
                                B(tip.X-side*4,tip.Y-6,5,11,trunk.Lightened(.25f),side*.26f,10,6,Crowns,FinishMap.Bark);
                        }
                    }
                    B(Stem(97).X,97,17,29,needles,-wind*.32f,0,16,Sprigs);
                    if (snowy) B(Stem(97).X,102,13,Range(6,10),snow,-wind*.32f,3,11,Crowns,FinishMap.Ice);
                    break;
                }
                case Form.Tubes:
                {
                    // Each tube grows out of the encrusted base at its own angle.
                    var colony = new Color(habit<-.28f ? "579dcc" : habit<.52f ? "a063a4" : "c25657");
                    var lip = new Color(habit<-.28f ? "61e5c4" : habit<.52f ? "f59eb8" : "ffb85d");
                    int tubes = random.Next(3,7);
                    int oldest = random.Next(tubes);
                    for (int i=0;i<tubes;i++)
                    {
                        float fan = 2f*i/(tubes-1)-1;
                        float age = i==oldest ? 1 : Range(.11f,.89f);
                        float h = 25+age*72;
                        float w = Range(13,22)+age*9;
                        float tilt = fan*(.36f+.15f*spread)+variant*.17f+Range(-.12f,.12f);
                        var axis = new Vector2(Mathf.Sin(tilt),Mathf.Cos(tilt));
                        var foot = new Vector2(fan*19+Range(-3,3),-6);
                        var tint = colony.Lerp(lip,Range(.39f,.87f)).Lerp(accent,.13f);
                        if (p.Z>0) tint = tint.Darkened(.44f);
                        float z = (i%2==0 ? 8 : -8)-age*4;
                        var mid = foot+axis*(h*.5f+2);
                        B(mid.X,mid.Y,w,h+5,tint,-tilt,z,w,Sponges,yaw:Range(-2,2));
                        B(foot.X,foot.Y+4,31,28,body,tilt,z,28,Rocks,surface,i+habit);
                        if (age<.52f || random.Next(2)==0) continue;
                        var offshoot = foot+axis*(h*.29f);
                        float a = tilt+Mathf.Sign(fan)*.58f;
                        float len = h*Range(.22f,.43f);
                        B(offshoot.X+Mathf.Sin(a)*len*.42f,offshoot.Y+Mathf.Cos(a)*len*.42f,
                            w*.53f,len,lip.Lerp(tint,.48f),-a,z+w*.31f,w*.58f,Sponges,FinishMap.Nacre,yaw:habit);
                    }
                    break;
                }
                case Form.Geode:
                {
                    // A dominant prism and a few shorter twins, sometimes
                    // growing almost parallel, sometimes splayed wide apart.
                    int count = random.Next(4,9);
                    int leader = random.Next(1,count-1);
                    float fan = Range(.34f,.98f);
                    for (int i=0;i<count;i++)
                    {
                        float t = i*2f/(count-1)-1;
                        float a = (t+Range(-.16f,.16f))*fan+variant*.23f;
                        float h = i==leader ? 103 : Range(32,86)-13*t*t;
                        float w = i==leader ? 27 : Range(10,22);
                        float z = i==leader ? -7 : Range(-4,10);
                        var axis = new Vector2(Mathf.Sin(a),Mathf.Cos(a));
                        var foot = new Vector2(t*Range(11,24),-3);
                        var center = foot+axis*h*.5f;
                        var color = body.Lerp(accent,Range(.04f,.83f));
                        B(center.X,center.Y,w,h,color,-a,z,w,Shards,yaw:Range(-1,1));
                        float tilt = a+Range(-.34f,.34f);
                        float len = Range(17,42);
                        var twin = foot+new Vector2(Mathf.Sin(tilt),Mathf.Cos(tilt))*len*.5f;
                        B(twin.X,twin.Y,Range(7,13),len,accent,-tilt,14,11,Shards,yaw:habit+i);
                    }
                    for (int i=-2;i<=2;i++)
                        B(i*15,3-i*i,Range(25,41),Range(18,35),shade,.17f*i,12,28,Rocks,FinishMap.Basalt,i+spread);
                    break;
                }
                case Form.Obelisk:
                    B(0,8,45,16,shade); B(0,49,24,70,body);
                    B(0,84,17,17,body,.785f);
                    B(0,43,12,46,body,0,0,22,finish:FinishMap.Inlay);
                    B(0,65,11,11,shade,.785f,0,25); B(0,65,6,6,accent,.785f,0,27,finish:FinishMap.Frieze);
                    for (int s=-1;s<=1;s+=2)
                    {
                        B(s*6,79,3,15,accent,s*.55f,0,22);
                        B(s*14,18,7,21,body,s*.26f,0,18);
                    }
                    B(0,7,28,3,accent,0,0,23);
                    break;
                case Form.Hotel:
                {
                    var glass = new Color(variant<0 ? "72ccdf" : "ea92bc").Lerp(accent,.25f);
                    B(-9,48,32,96,body); B(16,32,24,64,shade);
                    B(-10,99,42,6,accent);
                    B(17,66,29,4,accent); B(-24,105,2,18,shade); B(-24,115,4,4,accent);
                    for (int i=0;i<6;i++)
                    {
                        B(-10,84-i*12,22,3,random.Next(3)==0 ? accent : glass,0,0,23);
                        B(-10,81-i*12,26,2,shade,0,0,25);
                        B(-15+(i%3)*6,84-i*12,2,4,body,0,0,24);
                        if (i>2) B(18,84-i*12,12,3,body,0,0,23);
                    }
                    B(2,68,7,39,shade,0,0,28);
                    for (int i=0;i<4;i++) B(2,55+i*8,4,4,i==1 ? highlight : glass,.785f,0,30);
                    if (habit<-.26f)
                    {
                        B(-7,107,26,11,shade);
                        B(-7,110,22,4,body,0,0,23);
                        B(-7,115,18,6,body);
                        B(-7,119,10,2,accent);
                    }
                    else
                    {
                        B(-6,105,20,9,shade);
                        B(-6,106,14,2,body,0,0,23);
                        B(13,76,3,17,body);
                        B(13,82,12,2,accent);
                    }
                    // Staggered balconies along the wing, with lit doors
                    // and a cantilevered canopy over the ground floor.
                    for (int j=0;j<4;j++)
                    {
                        float y = 14+j*12;
                        float x = 18+(j%2==0 ? 2 : -2)*Mathf.Sign(variant);
                        if (random.Next(3)!=0) B(x,y+4,7,8,glass,0,0,23);
                        B(x,y,17,2,body,0,13,8);
                        B(x,y+4,17,1,accent,0,17,1);
                        for (int k=-1;k<=1;k++) B(x+k*7,y+2,1,4,shade,0,17,2);
                    }
                    B(-8,14,36,3,accent,0,13,10);
                    B(-8,6,26,12,shade,0,0,23);
                    for (int k=-1;k<=1;k++) B(-8+k*7,6,5,10,body,0,0,25);
                    break;
                }
                case Form.Drum:
                    B(0,45,61,90,body,0,0,45,Vessels,FinishMap.Copper);
                    for (int j=0;j<4;j++)
                        B(0,4+j*28,66,7,shade,0,0,49,Vessels,FinishMap.Alloy);
                    B(-14,46,15,17,accent,0,0,46,finish:FinishMap.Bulkhead);
                    B(17,92,13,5,shade);
                    B(14,46,13,40,shade,0,0,47);
                    B(14,46,6,34,body,0,0,49);
                    B(14,39+variant*8,6,12,accent,0,0,51);
                    break;
                case Form.Snowbank:
                {
                    int lobes = random.Next(4,8);
                    float extent = Range(57,74);
                    for (int j=0;j<lobes;j++)
                    {
                        float f = 2f*j/(lobes-1)-1;
                        float x = extent*f+Range(-5,5), z = Range(-8,9);
                        float h = 68-41*Mathf.Abs(f-variant*.32f)+Range(-4,11);
                        float w = Range(61,79);
                        B(x,h*.42f-6,w,h*1.34f,body,variant*.18f,z,52,Rocks,surface,j+habit);
                        float drift = -.34f*f+spread*.13f;
                        B(x,h-9,w*.97f,Range(25,37),accent,drift,z,51,Crowns,surface);
                        if (random.Next(4)!=0)
                            B(x+11*spread,h-19,Range(24,43),17,accent,drift,z+15,27,Crowns,surface);
                    }
                    break;
                }
                case Form.Stanchion:
                    B(0,47,18,94,body);
                    B(0,12,32,24,shade,0,0,28);
                    B(0,93,26,12,shade,0,0,24);
                    B(0,82,21,7,accent,0,0,22);
                    B(0,51,9,42,shade,0,0,22);
                    for (int j=0;j<4;j++) B(0,36+j*9,7,4,j<2+variant ? accent : body,0,0,23);
                    for (int s=-1;s<=1;s+=2)
                    {
                        B(s*12,19,5,31,shade,-s*.33f,4,10);
                        B(s*10,94,4,6,highlight,0,0,25);
                    }
                    break;
                case Form.Rubble:
                {
                    float slab = 57+26*spread;
                    float x = Range(-21,3);
                    float breadth = Range(53,86);
                    B(x,slab*.34f,breadth,slab,body,.26f*variant,0,60,Rocks,surface,habit*3);
                    B(x+32,13,Range(35,56),Range(24,57),shade,-.39f,6,47,Rocks,surface,variant*4);
                    bool moss = _finish is FinishMap.Moss or FinishMap.Masonry or FinishMap.Bark;
                    if (habit<.69f)
                        B(x-2,slab*.64f,breadth*.75f,slab*.37f,body.Lerp(accent,.42f),.21f*variant,3,43,
                            Rocks,moss ? FinishMap.Lichen : surface,-1.4f*habit);
                    int chips = random.Next(3,8);
                    for (int j=0;j<chips;j++)
                    {
                        float w = Range(9,31);
                        B(Range(-43,44),w*.17f,w,w*Range(.52f,1.18f),j%2==0 ? body : shade,
                            Range(-.64f,.64f),Range(12,26),w*.89f,Rocks,surface,j*2.1f);
                    }
                    break;
                }
                case Form.Grass: case Form.Fern: case Form.Shards: case Form.Kelp:
                {
                    int count = form==Form.Grass ? random.Next(4,10) : random.Next(3,7);
                    int leader = random.Next(count);
                    float fan = form switch { Form.Kelp => .17f, Form.Fern => .94f, _ => .54f };
                    for (int i=0;i<count;i++)
                    {
                        float f = i*2f/(count-1)-1;
                        float wave = Range(-1,1);
                        float h = i==leader ? Range(83,101) : Range(44,94)-f*f*18;
                        float a = fan*(f+Range(-.17f,.17f))*(1+.22f*habit)+.23f*variant;
                        float w = form switch { Form.Grass => 8, Form.Shards => 21, Form.Kelp => 7, _ => 5 };
                        var basePoint = new Vector2(f*Range(10,19),-3);
                        var axis = new Vector2(Mathf.Sin(a),Mathf.Cos(a));
                        float z = Range(-7,7);
                        var center = basePoint+axis*h*.5f;
                        var color = body.Lerp(accent,Range(.04f,.92f));
                        if (form == Form.Shards)
                        {
                            B(center.X,center.Y,w+8*wave,h,color,-a,z,17,Shards,yaw:spread*2+i);
                            if (scale>.35f) B(center.X-2,center.Y,2,h*.42f,highlight,-a,z+6,2);
                            continue;
                        }
                        if (form == Form.Grass)
                        {
                            B(center.X,center.Y,w+wave*3,h,color,-a,z,7,Leaves,yaw:habit*f*1.2f);
                            if (i%2==0)
                                B(basePoint.X+14*Mathf.Sin(a*1.6f),11,11,Range(29,46),shade,-a*1.6f,z+4,9,Leaves,yaw:wave);
                            if (i==leader && spread>.27f && scale>.2f)
                                for (int j=0;j<5;j++)
                                {
                                    var seed = basePoint+axis*(h-j*4);
                                    B(seed.X+(j%2==0 ? -3 : 3),seed.Y,5,12,highlight,
                                        -a+(j%2==0 ? .48f : -.48f),z+2,6,Leaves);
                                }
                            continue;
                        }
                        bool fern = form==Form.Fern;
                        var frond = fern ? Leaves : Blades;
                        var tips = accent;
                        if (!fern)
                        {
                            color = color.Lerp(new Color("308771"),.38f);
                            tips = accent.Lerp(new Color(habit<-.39f ? "c7b75a" : "73cf98"),.56f);
                        }
                        int sections = scale>.4f ? 4 : 2;
                        float curl = fern ? f*.84f : wave*.55f;
                        var point = basePoint;
                        for (int segment=0;segment<sections;segment++)
                        {
                            float t = (segment+.5f)/sections;
                            float angle = a+curl*(fern ? t-.56f : Mathf.Sin(t*5));
                            var d = new Vector2(Mathf.Sin(angle),Mathf.Cos(angle))*(h/sections);
                            var mid = point+d*.5f;
                            B(mid.X,mid.Y,w*(1-.4f*t)*(fern ? 1 : .63f),d.Length()+2,color,-angle,z,5);
                            for (int s=-1;s<=1;s+=2)
                            {
                                if (!fern && s<0 && random.Next(3)==0) continue;
                                var node = point+d*(s<0 ? .42f : .84f);
                                float tilt = angle+s*(fern ? 1.33f-.47f*t : Range(.34f,1.22f));
                                float len = (fern ? 29 : 42)*(1-.48f*t)*Range(.75f,1.12f);
                                var blade = node+new Vector2(Mathf.Sin(tilt),Mathf.Cos(tilt))*len*(fern ? .38f : .46f);
                                B(blade.X,blade.Y,fern ? 10 : Range(8,14),len,color.Lerp(tips,t*.73f),
                                    -tilt,z+2,8,frond,yaw:wave*s*.71f);
                                // Air bladders grow at the leaf joints of mature fronds.
                                if (!fern && scale>.52f && t>.35f && random.Next(3)==0)
                                    B(node.X,node.Y+1,6,8,tips.Lerp(new Color("eac363"),.51f),-tilt,z+3,6,Crowns);
                            }
                            point += d;
                            if (segment==sections-1) B(point.X,point.Y,10,Range(14,26),tips,-angle,z+2,6,frond);
                        }
                    }
                    break;
                }
                case Form.Scrap: case Form.Pipes:
                    for (int i = -1; i <= 1; i++)
                    {
                        int h = form==Form.Pipes ? random.Next(43,98) : 72-i*21;
                        float tilt = form == Form.Scrap ? i*.64f : 0;
                        var pipe = form==Form.Pipes ? Vessels : null;
                        B(i*34,h*.5f,26,h,body,tilt,i*3,20,pipe,FinishMap.Copper);
                        B(i*34-Mathf.Sin(tilt)*h*.35f,h*.5f+Mathf.Cos(tilt)*h*.35f,32,9,accent,tilt,i*3,23,pipe);
                        B(i*34+Mathf.Sin(tilt)*h*.23f,h/2-Mathf.Cos(tilt)*h*.23f,30,6,shade,tilt,i*3,25,pipe);
                        if (form==Form.Pipes)
                        {
                            B(i*34,h,29,6,body,0,i*3,24,Vessels);
                            B(i*34,h+3,19,2,shade,0,i*3,17,Vessels,FinishMap.Grate);
                        }
                        else if (scale>.35f)
                            B(i*34,h*.5f,15,17,accent,tilt,i*3,22,finish:FinishMap.Grate);
                    }
                    break;
                case Form.Vent:
                    B(0,34,139,68,shade);
                    if (habit<0 && scale>.22f)
                    {
                        for (int s=-1;s<=1;s+=2)
                        {
                            float x = s*31;
                            for (int j=0;j<8;j++)
                            {
                                float a = j*Mathf.Pi/4;
                                B(x+24*Mathf.Cos(a),34+24*Mathf.Sin(a),4,22,body,a,0,32);
                                B(x+12*Mathf.Cos(a),34+12*Mathf.Sin(a),22,8,body,a+.35f,0,26,finish:FinishMap.Grate);
                            }
                            B(x,34,13,13,shade,.785f,0,33);
                            B(x,34,7,7,accent,.785f,0,36);
                        }
                    }
                    else B(0,34,115,54,body,0,0,24,finish:FinishMap.Radiator);
                    B(0,72,150,12,accent,0,0,27);
                    for (int s=-1;s<=1;s+=2)
                    {
                        B(58*s,33,6,68,shade,0,0,30);
                        B(58*s,61,5,5,highlight,.785f,0,32);
                        B(58*s,8,5,5,body,.785f,0,32);
                    }
                    break;
                case Form.Spire:
                {
                    int count = random.Next(2,6);
                    int tallest = random.Next(count);
                    for (int j=0;j<count;j++)
                    {
                        float offset = 2f*j/(count-1)-1;
                        float h = j==tallest ? Range(82,106) : Range(29,77);
                        float w = j==tallest ? Range(29,43) : Range(17,31);
                        float a = offset*Range(.07f,.32f)+variant*.16f;
                        float x = offset*14+Range(-4,4);
                        float z = j==tallest ? -6 : Range(-4,6);
                        var tint = j==tallest ? body : body.Lerp(shade,Range(.19f,.82f));
                        if (surface==FinishMap.Sandstone)
                        {
                            B(x,h*.42f,w,h*1.12f,tint,-a,z,30,Rocks,surface,habit+j);
                            for (int k=0;k<3;k++)
                            {
                                float y = h*(.65f+.12f*k);
                                B(x+(y-h*.42f)*Mathf.Tan(a),y,w+4-k*3,Range(12,19),
                                    k==2 ? accent : body,-a*.41f,z,28,Rocks,surface,habit+k);
                            }
                        }
                        else B(x,h*.46f,w,h,tint,-a,z,26,Shards,surface,habit+j);
                        B(x,8,Range(24,39),Range(17,36),body,offset*variant*.3f,12,25,Rocks,surface,variant*2+j);
                        B(x-5,h*.24f,w*.78f,h*.51f,body.Lerp(accent,.3f),-a-.23f,z+9,17,Rocks,surface,habit);
                    }
                    break;
                }
                case Form.Cairn:
                {
                    B(0,9,77,35,shade,variant*.1f,0,49,Rocks,surface,habit);
                    int count = random.Next(3,6);
                    float y = 17;
                    for (int i=0;i<count;i++)
                    {
                        float w = 68-46f*i/(count-1)+Range(-6,6);
                        float h = Range(17,33);
                        float x = Range(-5,5)+i*habit*2;
                        B(x,y+h*.36f,w,h,i==count-1 ? accent : body,Range(-.19f,.19f),0,w*.83f,
                            Rocks,i==1 && spread>.14f ? FinishMap.Lichen : surface,i+habit*4);
                        y += h*.64f;
                    }
                    break;
                }
                case Form.Broadleaf:
                {
                    var bark = body.Lerp(new Color("774a37"),.66f);
                    var leaf = body.Lerp(new Color(habit<-.69f ? "927139" : "548d48"),.37f);
                    var bud = accent.Lerp(new Color(habit<-.69f ? "dda648" : "a0be55"),.38f+.16f*spread);
                    var fork = new Vector2(12*variant,Range(24,44));
                    var leader = fork+new Vector2(Range(-16,14),Range(29,49));
                    Limb(new(0,-4),fork,21,bark);
                    Limb(fork,leader,14,bark.Darkened(.1f));
                    for (int s=-1;s<=1;s+=2)
                    {
                        Limb(fork*.49f,new(s*Range(13,25),-3),11,bark,3);
                        var knot = fork*Range(.36f,.79f);
                        B(knot.X+3*s,knot.Y,6,8,bark.Darkened(.36f),s*.46f,7,5,Crowns,FinishMap.Bark);
                        B(knot.X+3*s,knot.Y,3,5,bark.Lightened(.24f),s*.46f,9,3,Crowns,FinishMap.Timber);
                    }
                    void Crown(Vector2 center,float w,float h,float z)
                    {
                        var tint = leaf.Lerp(bud,Range(.02f,.41f));
                        float lean = Range(-.32f,.32f);
                        B(center.X,center.Y,w,h,tint,lean,z,38,Crowns,FinishMap.Canopy,Range(-.67f,.67f));
                        B(center.X+Range(-6,6),center.Y+h*.32f,w*.76f,h*.74f,bud,
                            lean*.46f,z+6,31,Crowns,FinishMap.Canopy,Range(-.76f,.76f));
                        int sprays = random.Next(5,10);
                        for (int j=0;j<sprays;j++)
                        {
                            float a = (j+Range(0,.8f))*Mathf.Tau/sprays;
                            float x = Mathf.Sin(a)*w*.39f;
                            float y = Mathf.Cos(a)*h*.43f+x*lean+3;
                            var shoot = y<0 ? leaf : bud;
                            B(center.X+x,center.Y+y,Range(9,16),Range(14,31),shoot,-a,
                                z+Range(6,15),12,Leaves,yaw:Range(-1,1));
                            if (random.Next(3)==0)
                                B(center.X+x*.86f,center.Y+y,21,Range(11,21),shoot,
                                    -.5f*a,z+10,19,Crowns,FinishMap.Canopy);
                        }
                    }
                    Crown(leader,Range(51,69),Range(33,49),4);
                    int boughs = random.Next(2,5);
                    for (int i=0;i<boughs;i++)
                    {
                        int s = i%2==0 ? -1 : 1;
                        var start = i<2 ? fork*Range(.7f,1) : fork.Lerp(leader,Range(.28f,.73f));
                        var elbow = start+new Vector2(s*Range(12,23),Range(4,17));
                        var tip = elbow+new Vector2(s*Range(6,21),Range(9,24));
                        float z = i<2 ? 0 : -7;
                        Limb(start,elbow,10,bark,z*.54f);
                        Limb(elbow,tip,7,bark,z);
                        Limb(elbow,tip+new Vector2(-s*14,0),5,bark,z);
                        float w = Range(35,54)+spread*6;
                        Crown(tip,w,Range(23,38),z);
                        if (random.Next(3)!=0) continue;
                        for (int j=0;j<3;j++)
                            B(tip.X+s*(3+j*4),tip.Y-Range(8,14),6,9,bud.Lerp(new Color("e98643"),.69f),
                                -.26f*j,z+12,8,Crowns,FinishMap.Enamel);
                    }
                    break;
                }
                case Form.Mushroom:
                {
                    bool cavern = _finish==FinishMap.Basalt;
                    var shell = body.Lerp(new Color(cavern ? "9061a5" : "bc5637"),.67f+.17f*habit);
                    var fleck = accent.Lerp(new Color(cavern ? "90c6ee" : "ffbe72"),.57f);
                    var stalk = body.Lerp(fleck,.34f);
                    float height = Range(69,88);
                    float tilt = variant*.19f;
                    var top = new Vector2(variant*10,height);
                    var waist = new Vector2(-habit*5,height*.5f);
                    void Stem(Vector2 from,Vector2 to,float w)
                    {
                        var mid = (from+to)*.5f;
                        B(mid.X,mid.Y,w,from.DistanceTo(to)+7,stalk,(to-from).Angle()-Mathf.Pi/2,0,w,Limbs,FinishMap.Reef);
                    }
                    Stem(new(0,-4),waist,23);
                    Stem(waist,top,15);
                    B(-2,12,25,40,stalk,0,0,23,Crowns,surface);
                    B(waist.X,waist.Y,26,9,fleck,.08f,0,24,Crowns,surface);
                    float cap = 81+18*spread;
                    float dome = 42+habit*12;
                    B(top.X,top.Y,cap,dome,shell,tilt,0,61,Caps);
                    int spots = random.Next(3,8);
                    for (int i=0;i<spots;i++)
                    {
                        float a = Mathf.Pi*(i+Range(.16f,.84f))/spots;
                        float t = Range(0,1);
                        // Sample the same two shoulder rings as the cap mesh.
                        var ring = FoldCap(CapRings[4].Lerp(CapRings[5],t),facing<0 ? Mathf.Pi-a : a);
                        var spot = top+new Vector2(cap*ring.X*Mathf.Cos(a),dome*ring.Y).Rotated(tilt);
                        float size = Range(4,10);
                        B(spot.X,spot.Y,size,size*.53f,fleck.Lerp(shell,Range(0,.37f)),tilt-.54f*Mathf.Cos(a),
                            61*ring.X*Mathf.Sin(a),size*.79f,Crowns,FinishMap.Enamel);
                    }
                    for (int side=-1;side<=1;side+=2)
                    {
                        if (random.Next(3)==0) continue;
                        float h = Range(26,48);
                        float x = side*Range(15,31);
                        Stem(new(x*.53f,-3),new(x,h),9);
                        B(x,h,Range(25,43),Range(17,24),shell.Lightened(.15f),-.32f*side,0,29,Caps);
                        B(x-2,h+5,7,4,fleck,0,9,6,Crowns,FinishMap.Enamel);
                        float drop = Range(8,22);
                        var gill = top+new Vector2(side*cap*.31f,-dome*.27f).Rotated(tilt);
                        B(gill.X,gill.Y-drop*.5f,2,drop+6,stalk,0,9,3);
                        B(gill.X,gill.Y-drop,5,7,fleck,0,9,6,Crowns,surface);
                    }
                    break;
                }
                case Form.Cactus:
                {
                    var skin = body.Lerp(new Color("548151"),.62f+.14f*spread);
                    var ribs = skin.Lerp(new Color("b4be60"),.31f);
                    var thorn = ribs.Lerp(new Color("e9d2a2"),.62f);
                    void Flower(Vector2 tip,float tilt,float size)
                    {
                        var petal = new Color("c4385b").Lerp(new Color("eb7629"),Range(0,1));
                        int petals = random.Next(4,8);
                        float open = Range(.61f,1.49f);
                        for (int j=0;j<petals;j++)
                        {
                            float a = tilt+(2f*j/(petals-1)-1)*open+Range(-.11f,.11f);
                            float h = Range(9,14)*size;
                            var mid = tip+new Vector2(Mathf.Sin(a),Mathf.Cos(a))*(h*.39f);
                            B(mid.X,mid.Y,7*size,h,petal.Lightened(Range(0,.29f)),-a,3-j%2,6,Leaves,yaw:variant);
                        }
                        B(tip.X,tip.Y+2,8*size,7*size,new("ffc95a"),-tilt,6,7,Crowns);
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
                            var elbow = Pad(first,s*Range(.58f,.94f)+.28f*habit,39+s*7*variant,23,skin);
                            float a = s*Range(.15f,.48f)+.29f*variant;
                            float height = 29+s*9*habit;
                            var tip = Pad(elbow,a,height,19,ribs);
                            if (habit*s>-.53f)
                                Flower(tip+new Vector2(Mathf.Sin(a),Mathf.Cos(a))*(height*.13f),a,Range(.59f,.91f));
                            if (s*variant>.22f) Pad(elbow,s*1.31f,23,15,skin);
                        }
                        break;
                    }
                    for (int i=-1;i<=1;i++)
                    {
                        if (i==1 && habit<-.48f) continue;
                        float x = i*(Range(23,30)+6*spread);
                        float y = i==0 ? 0 : Range(30,44)+i*11*variant;
                        float h = i==0 ? 84+12*variant : Range(22,43)+habit*8;
                        float w = i==0 ? 22+5*habit : 13;
                        if (i!=0)
                        {
                            B(x*.5f,y+1,15,Mathf.Abs(x)+13,skin,i*(.24f-Mathf.Pi/2),0,15,Stems);
                            B(x,y+4,16,24,skin,-i*.34f,0,15,Crowns);
                        }
                        B(x,y+h*.5f+1,w,h+10,ribs,0,0,w,Stems);
                        int buds = Mathf.Max(2,Mathf.RoundToInt(h/11));
                        for (int j=0;j<buds;j++)
                        {
                            float side = j%2==0 ? 1 : -1;
                            float t = (j+Range(.28f,.78f))/buds;
                            float r = w*(.49f-.055f*Mathf.Abs(t*2-1));
                            float level = y+h*t;
                            // Each pair of spines fans out from one raised pad.
                            B(x+side*r*.31f,level,2.1f,2.7f,thorn,0,r*.93f,2.4f,Crowns);
                            float pad = x+side*r*.79f;
                            B(pad,level,2.5f,2.6f,ribs.Lightened(.21f),0,r*.56f,2.6f,Crowns);
                            for (int k=0;k<2;k++)
                            {
                                float a = side*(.64f+k*.54f+.11f*variant);
                                float len = 5.8f-1.2f*k;
                                B(pad+Mathf.Sin(a)*len*.36f,level+Mathf.Cos(a)*len*.36f,1.04f,len,
                                    thorn,-a,r*.61f,1.4f,Leaves,FinishMap.Leaf);
                            }
                        }
                        if (i!=0 && random.Next(3)!=0) continue;
                        Flower(new(x,y+h+4),Range(-.48f,.48f),Range(.64f,1.05f));
                    }
                    break;
                }
                case Form.Coral:
                {
                    // Each successive fork starts on the previous branch.
                    // Cool blue and warm pink fans alternate along the reef.
                    var coral = body.Lerp(new Color("b0526b"),.23f+.17f*habit);
                    var polyps = accent.Lerp(new Color("f88c6e"),.29f+.24f*habit);
                    void Arm(Vector2 from,Vector2 to,float diameter,Color tint)
                    {
                        var d = to-from;
                        var mid = (to+from)*.5f;
                        B(mid.X,mid.Y,diameter,d.Length()+diameter*.76f,tint,
                            -Mathf.Atan2(d.X,d.Y),0,diameter*1.14f,Limbs,surface);
                        B(to.X,to.Y,diameter*1.35f,diameter*1.5f,tint,0,0,diameter*1.33f,Crowns,surface);
                    }
                    var stem = new Vector2(8*variant,37+9*spread);
                    Arm(new(0,-7),stem,16,coral);
                    int arms = random.Next(2,5);
                    for (int i=0;i<arms;i++)
                    {
                        float f = 2f*i/(arms-1)-1;
                        var basePoint = stem*(1-Range(.13f,.49f)*Mathf.Abs(f));
                        var elbow = basePoint+new Vector2(f*(29+8*spread)+habit*6,Range(12,29)-7*f*f);
                        var tip = elbow+new Vector2(f*Range(4,16)-variant*8,Range(12,26));
                        Arm(basePoint,elbow,11,coral);
                        Arm(elbow,tip,8,coral.Lerp(polyps,.32f));
                        if (habit>.34f && scale>.38f)
                        {
                            // Plate corals spread out from the fork in shelves
                            // with a pale growing edge and a darker center.
                            int shelves = random.Next(2,4);
                            for (int j=0;j<shelves;j++)
                            {
                                var ledge = tip.Lerp(elbow,(float)j/shelves);
                                float width = Range(23,44), tilt = Range(-.17f,.17f);
                                B(ledge.X,ledge.Y,width,8,polyps,tilt,0,width*.71f,Crowns,surface);
                                B(ledge.X,ledge.Y+2,width*.82f,7,coral,tilt,0,width*.56f,Crowns,surface);
                            }
                            continue;
                        }
                        int forks = scale>.38f ? random.Next(2,5) : 2;
                        for (int j=0;j<forks;j++)
                        {
                            float a = (j*2f/(forks-1)-1)*.93f+f*.23f+Range(-.31f,.31f);
                            var start = j==1 ? tip : elbow.Lerp(tip,Range(.23f,.8f));
                            var polyp = start+new Vector2(Mathf.Sin(a),Mathf.Cos(a))*Range(9,23);
                            Arm(start,polyp,5,polyps);
                            if (scale>.38f)
                                B(polyp.X,polyp.Y+2,5,6,polyps.Lerp(highlight,.34f),-a,2,5,Crowns,surface);
                        }
                    }
                    break;
                }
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
                            B(x+twist,26+j*16,24,16,j%2==0 ? body : body.Darkened(.12f),twist*.05f,0,23,
                                Vessels,j==1 ? FinishMap.Frieze : FinishMap.Masonry,.12f*twist);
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
                            B(x,71,11,11,shade,.78f,0,26);
                            B(x,71,7,7,accent,.78f,0,28,finish:FinishMap.Frieze);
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
                    if (!broken) B(form == Form.Arch ? 40 : 0,94,form == Form.Arch ? 124 : 46,14,body,finish:FinishMap.Inlay);
                    if (form == Form.Arch)
                    {
                        B(17,75,6,40,shade,-.78f); B(63,75,6,40,shade,.78f);
                        B(40,89,14,17,accent,0,0,25,finish:FinishMap.Frieze);
                        B(40,90,7,7,shade,.785f,0,28);
                        for (int s=-1;s<=1;s+=2)
                        {
                            B(40+s*35,104,25,6,shade,0,0,24);
                            B(40+s*39,104,6,5,accent,0,0,26);
                            B(40+s*18,80,3,16,shade,0,8,4);
                            B(40+s*18,71,6,6,accent,.785f,8,5);
                        }
                        B(40,104,15,15,shade,.785f);
                        B(40,104,8,8,accent,.785f,0,24);
                    }
                    break;
                case Form.Stack: case Form.Tank:
                {
                    bool tank = form==Form.Tank;
                    float width = tank ? 59+4*spread : 23;
                    float height = tank ? 87+8*habit : 91+12*habit;
                    float z = tank ? 15 : 10;
                    var steel = body.Lerp(new Color("708395"),.44f);
                    var paint = accent.Lerp(new Color("cf753f"),.4f);
                    B(0,height*.5f,width,height,body,0,0,z*2,Vessels);
                    B(0,height-3,width+7,9,shade,0,0,z*2+3,Vessels);
                    B(0,height-18,width+2,6,paint,0,0,z*2+2,Vessels,FinishMap.Enamel);
                    B(0,14,width+4,9,shade,0,0,z*2+2,Vessels);
                    B(0,4,width+6,8,steel,0,0,z*2+4,Vessels);
                    B(0,height-6,width+6,2,highlight,0,0,z*2+4,Vessels);
                    float ladder = width*.22f;
                    for (int j=0;j<9;j++) B(ladder,20+j*(height-33)/8,8,1.3f,steel,0,z,2);
                    for (int s=-1;s<=1;s+=2)
                    {
                        B(ladder+s*4,height*.54f,1.5f,height-21,shade,0,z,3);
                        float x = s*(width*.5f+2);
                        B(x,height*.47f,4,height*.76f,steel,0,2,6,finish:FinishMap.Copper);
                        for (int k=0;k<3;k++) B(x,17+k*height*.26f,7,4,body,0,3,9);
                    }
                    if (tank)
                    {
                        // Sight glass, inspection hatch and handrail wrap the
                        // cylinder. Some roofs carry a twin heat exchanger.
                        B(-18,47,6,47,shade,0,12,6);
                        B(-18,47,3,41,steel,0,15,2);
                        B(-18,36+6*variant,2,18+12*variant,highlight,0,16,2);
                        B(-2,48,14,14,shade,.785f,0,34);
                        B(-2,48,11,11,paint,.785f,0,36,finish:FinishMap.Bulkhead);
                        B(-2,48,6,6,shade,.785f,0,38);
                        B(-2,28,14,10,shade,0,0,32,finish:FinishMap.Grate);
                        B(0,height,82,5,shade,0,1,34,finish:FinishMap.Grate);
                        B(0,height+14,80,2,steel,0,17,2);
                        for (int j=-3;j<=3;j++) B(j*13,height+7,2,15,steel,0,17,2);
                        if (variant<0)
                        {
                            for (int j=0;j<2;j++)
                            {
                                B(-19+j*14,height+9,11,21,body,0,0,13,Vessels,FinishMap.Copper);
                                B(-19+j*14,height+17,13,4,paint,0,0,15,Vessels);
                            }
                            B(-12,height+21,18,4,steel);
                        }
                        else
                        {
                            B(-13,height+6,21,11,body,0,0,20,Vessels);
                            B(-13,height+11,24,3,paint,0,0,21,Vessels);
                            B(21,height+9,4,17,steel);
                            B(21,height+17,7,4,highlight);
                        }
                    }
                    else
                    {
                        B(0,height+1,18,3,shade,0,0,16,Vessels,FinishMap.Carbon);
                        B(-6,height*.49f,3,height-28,steel,0,10,3,finish:FinishMap.Copper);
                        if (variant<0) B(0,height+4,31,4,steel,0,0,26,Vessels);
                    }
                    break;
                }
                case Form.Dish: case Form.Antenna:
                    B(0,40,7,80,body); B(0,8,36,16,shade);
                    for (int s=-1;s<=1;s+=2)
                    {
                        B(s*9,29,4,36,shade,s*.4f,1,8);
                        B(s*9,11,6,6,accent,.785f,0,23);
                    }
                    B(0,45,12,6,shade);
                    B(0,45,6,3,accent,0,0,23);
                    if (form == Form.Dish)
                    {
                        // Receiver arms run from the two outer panels to the feed.
                        float angle = (.43f+variant*.23f)*Mathf.Sign(habit);
                        float fx = 38*Mathf.Sin(angle), fy = 61+38*Mathf.Cos(angle);
                        for (int j=-4;j<=4;j++)
                        {
                            float a = angle-j*.22f;
                            float x = fx-38*Mathf.Sin(a), y = fy-38*Mathf.Cos(a);
                            B(x,y,10,6,j%2==0 ? body : shade,-a,0,22);
                            B(x,y+2,10,2,accent,-a,0,24);
                            if (j%4==0) B((x+fx)/2,(y+fy)/2,2,38,body,-a,2,4);
                        }
                        B(fx,fy,9,8,shade,-angle);
                        B(fx,fy,6,4,accent,-angle,0,23);
                        B(0,55,12,12,shade,.785f,0,24);
                        B(0,55,6,6,accent,.785f,0,26);
                    }
                    else
                    {
                        B(0,94,5,26,accent);
                        int frames = habit<-.18f ? 2 : 3;
                        for (int i=0;i<frames;i++)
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
                        if (frames==2)
                        {
                            for (int s=-1;s<=1;s+=2)
                            {
                                B(s*11,77,13,23,body,s*.14f,0,9,finish:FinishMap.Grate);
                                B(s*11,77,8,19,shade,s*.14f,0,12,finish:FinishMap.Panel);
                                B(s*11,77,2,16,accent,s*.14f,0,14);
                                B(s*5,81,12,3,body);
                            }
                        }
                    }
                    break;
                case Form.Tower: case Form.Billboard:
                    bool sign = form == Form.Billboard;
                    B(0,44,sign ? 9 : 48,88,shade);
                    B(0,76,sign ? 80 : 54,42,body,finish:FinishMap.Bulkhead);
                    B(0,76,sign ? 73 : 48,34,shade,0,0,23);
                    if (sign)
                    {
                        for (int s=-1;s<=1;s+=2)
                        {
                            B(s*15,43,4,44,shade,-s*.89f);
                            B(s*28,51,17,3,accent);
                            B(s*29,76,3,19,body,0,0,25);
                            for (int j=0;j<2;j++) B(s*29,70+j*9,3,3,accent,0,0,27);
                        }
                        B(0,24,16,6,body);
                        if (variant>.32f)
                        {
                            B(0,76,21,21,accent,0,0,25);
                            B(0,76,47,6,shade,.32f,0,27);
                            B(0,76,44,2,highlight,.32f,0,29);
                            B(-17,85,4,4,accent,.785f,0,25);
                        }
                        else if (variant<-.33f)
                        {
                            // A local line map with two changes of direction.
                            B(-15,72,18,2,accent,0,0,25);
                            B(0,76,16,2,accent,.61f,0,25);
                            B(15,80,18,2,accent,0,0,25);
                            for (int s=-1;s<=1;s+=2)
                            for (int j=0;j<2;j++)
                            {
                                float x = s*(7+15*j), y = 76+s*4;
                                B(x,y,6,6,highlight,.785f,0,27);
                                B(x,y,3,3,shade,.785f,0,29);
                            }
                        }
                        else for (int i=-1;i<=1;i++) B(i*13,76,7,24,accent,-.35f,0,25);
                    }
                    else
                    {
                        for (int i=0;i<5;i++)
                        {
                            B(0,8+i*10,41,4,body,0,0,23);
                            B(i%2==0 ? 13 : -13,8+i*10,9,2,accent,0,0,25);
                        }
                        for (int j=-1;j<=1;j++)
                        {
                            B(j*13,76,9,26,body,0,0,25);
                            for (int k=0;k<4;k++)
                                if (random.Next(4)!=0) B(j*13,67+k*6,6,3,accent,0,0,27);
                        }
                        if (habit<-.21f)
                        {
                            B(6,102,31,11,shade,0,0,18,finish:FinishMap.Radiator);
                            B(6,109,34,4,body);
                            for (int i=-1;i<=1;i++) B(6+i*8,102,5,5,accent,0,0,21);
                        }
                        else
                        {
                            B(-4,100,32,7,shade);
                            B(-12,109,3,18,body);
                            B(-12,118,5,4,accent);
                            B(13,103,17,16,body,0,0,16,Vessels);
                            B(13,108,18,3,accent,0,0,17,Vessels);
                        }
                    }
                    break;
            }
        }
    }
}
