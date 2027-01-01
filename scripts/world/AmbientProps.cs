using Godot;
using System.Collections.Generic;

public sealed partial class PlaceholderModels
{
    private readonly List<LevelTile> _land = new();
    private readonly List<Vector3> _vents = new();
    internal readonly List<(Vector3 Point, Biome Zone)> SoundSites = new();
    private readonly MeshInstance3D[] _steam = new MeshInstance3D[24];
    private readonly Node3D[] _weeds = new Node3D[3];
    private readonly Node3D[] _bugs = new Node3D[15];
    private readonly Node3D[] _debris = new Node3D[14];
    private ArrayMesh _windScrap;
    private Biome? _windZone;

    private Vector2 _wakeCenter;
    private float _wakeSpeed;

    internal void StirPlants(PlayerController player, Vector4 mobWake,float dt)
    {
        var p = player.GlobalPosition;
        _foliage.SetShaderParameter("wall_contact",new Vector3(p.X,-p.Y,
            player.IsWallRiding ? (_weather.SteadyLights ? .48f : 1) : 0));
        var center = new Vector2(p.X,-p.Y);
        if (_weather.ReducedMotion || player.IsDead || _wakeCenter.DistanceSquaredTo(center)>240*240)
        {
            _wakeCenter = center;
            _wakeSpeed = 0;
            if (_weather.ReducedMotion) return;
        }
        float push = player.IsDead || player.BoardCharge <= 0 ? 0 : Mathf.Clamp(player.Velocity.X/260,-1,1);
        // Let displaced stems swing back after the board passes. A fast stop
        // leaves the spring-back in place; a teleport starts a fresh wake.
        _wakeCenter = _wakeCenter.Lerp(center,1-Mathf.Exp(-3.9f*dt));
        _wakeSpeed = Mathf.Lerp(_wakeSpeed,push,1-Mathf.Exp(-7*dt));
        float force = _wakeSpeed*Mathf.SmoothStep(.43f,.96f,Mathf.Abs(_wakeSpeed));
        _foliage.SetShaderParameter("rebound",new Vector4(_wakeCenter.X,_wakeCenter.Y,-.51f*force,73));
        _foliage.SetShaderParameter("board_wake",new Vector4(p.X,-p.Y,push,94));
        _foliage.SetShaderParameter("mob_wake",mobWake);
    }

    private void BuildAmbientProps(Node3D view)
    {
        var root = new Node3D { Name = "AmbientProps" };
        view.AddChild(root);
        root.AddChild(_groundWildlife = new Node3D { Name = "GroundWildlife" });
        var vapor = new ShaderMaterial { Shader = GD.Load<Shader>("res://scripts/world/Vapor.gdshader") };
        for (int i=0;i<_steam.Length;i++)
        {
            _steam[i] = new MeshInstance3D { Name = $"Steam{i}", Mesh = _halo, MaterialOverride = vapor,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            root.AddChild(_steam[i]);
        }
        Node3D Actor(string name)
        {
            var actor = new Node3D { Name = name };
            root.AddChild(actor);
            return actor;
        }
        // Interlock three sprays through the center. Each rolling bush uses
        // one draw and shares the same mesh with the rest of the pool.
        using var twigs = new ArmorDetails(paired:true);
        for (int j=0;j<5;j++)
        {
            var axis = Vector2.FromAngle(j*Mathf.Tau/5);
            var tip = axis*(7+1.7f*Mathf.Sin(j*4));
            var twig = axis.Rotated(.53f)*8;
            twigs.Bar(new("895c38"),.6f,-axis*4,tip,1.25f);
            twigs.Bar(new("ca8d46"),.5f,tip,twig,.94f);
            twigs.Bar(new("e4ad63"),.4f,twig,axis.Rotated(.41f)*10,.91f);
        }
        using var spray = twigs.Bake();
        using var bush = new SurfaceTool();
        for (int i=0;i<3;i++)
            bush.AppendFrom(spray,0,new Transform3D(new Basis(Vector3.Up,i*Mathf.Pi/3)*new Basis(Vector3.Back,i*.69f),default));
        var tumbleweed = bush.Commit();
        for (int i=0;i<_weeds.Length;i++) Fit(_weeds[i] = Actor($"Tumbleweed{i}"),tumbleweed);
        using var insectParts = new ArmorDetails(paired:true);
        insectParts.Solid(_crown,new(0,1.4f,0),new(1.6f,2,1.6f),Steel,Ink);
        for (int side=-1;side<=1;side+=2)
            insectParts.Plate(Ice,.41f,1,new(side*.25f,.91f),new(side*2.77f,2.6f),
                new(side*3,1.48f),new(side*1.3f,.72f));
        var wings = insectParts.Bake();
        var light = _lighting.Lens(new("baff73"));
        for (int i=0;i<_bugs.Length;i++)
        {
            var insect = _bugs[i] = Actor($"Firefly{i}");
            insect.AddChild(new MeshInstance3D { Mesh = _crown, Scale = new(2.7f,2.7f,2), MaterialOverride = light,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            Fit(insect,wings,castShadow:false);
        }
        using var chip = new ArmorDetails(paired:true);
        chip.Plate(ArmorDetails.Iron,.7f,2,new(-3,.9f),new(2,1.2f),new(3,-.7f),new(-2,-1.4f));
        chip.Bar(ArmorDetails.Brass,.85f,new(2,0),new(4,1.5f),1.4f);
        _windScrap = chip.Bake();
        for (int i=0;i<_debris.Length;i++)
        {
            var fleck = _debris[i] = Actor($"WindDebris{i}");
            fleck.AddChild(new MeshInstance3D { CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }
    }

    // Keep the flight paths through a region change. Only swap the debris
    // itself, so the snow and forest canopies stay clear of metal offcuts.
    private void WindDebris(Biome zone)
    {
        _windZone = zone;
        for (int i=0;i<_debris.Length;i++)
        {
            var part = _debris[i].GetChild<MeshInstance3D>(0);
            if (i%3==0 && zone is Biome.Industrial or Biome.Station or Biome.City or Biome.Outpost or Biome.Dynamo)
            {
                part.Mesh = _windScrap;
                part.MaterialOverride = _hardware;
                part.Scale = Vector3.One;
                continue;
            }
            bool snow = zone is Biome.Mountain or Biome.IceFjord;
            bool grit = zone is Biome.Caldera or Biome.Dynamo or Biome.Barrens or Biome.Outpost;
            Color tint = zone switch
            {
                Biome.Mountain or Biome.IceFjord => i%2==0 ? Ice : new("cee5eb"),
                Biome.Desert or Biome.SunDunes or Biome.Outpost or Biome.Barrens => i%2==0 ? new("cc864b") : new("e2b672"),
                Biome.Dynamo => i%2==0 ? new("ffe75e") : new("9896c5"),
                Biome.Caldera => i%2==0 ? new("ff7532") : new("a85336"),
                Biome.Wildwood => i%3==0 ? new("ec9881") : new("81b968"),
                _ => i%2==0 ? new("b99565") : new("788658")
            };
            part.Mesh = snow || grit ? Quartz : Leaf;
            part.Scale = snow || grit ? new(1.5f,2+i%3,1.5f) : new(3,6+i%4,2);
            part.MaterialOverride = Paint(tint,true,snow ? FinishMap.Ice : grit ? FinishMap.Basalt : FinishMap.Leaf);
        }
    }

    private void PlaceAmbientProps(LevelTile tile,Scenery batch)
    {
        _land.Add(tile);
        if (tile.NaturalGround || tile.Zone is not (Biome.Industrial or Biome.City or Biome.Station or Biome.Reactor)) return;
        for (int i=0;i<2;i++)
        {
            float x = 320+640*i;
            float y = tile.GetGroundYAt(x);
            if (y == -1 || tile.GetGroundYAt(x-16) == -1 || tile.GetGroundYAt(x+16) == -1) continue;
            var basePoint = new Vector3(tile.Position.X+x,-tile.Position.Y-y,-40);
            float slope = ScatterSlope(tile,x);
            var mount = new Basis(Vector3.Back,slope);
            float reach = 17+18*Mathf.Abs(mount.Y.X);
            if (!_deckProps.Reserve(basePoint.X,reach,reach)) continue;
            batch.Part(basePoint,new(22,30,16),Ink,slope);
            batch.Part(basePoint+mount.Y*14,new(32,6,22),Steel,slope);
            batch.Part(basePoint+mount.Y*17,new(24,3,16),Steel,slope,finish:FinishMap.Grate);
            for (int side=-1;side<=1;side+=2)
            {
                batch.Part(basePoint+mount*new Vector3(side*12,9,0),new(4,11,18),Steel,slope-side*.28f);
                batch.Part(basePoint+mount*new Vector3(side*12,14,0),new(3,3,24),ArmorDetails.Brass,slope+.785f);
            }
            batch.Part(basePoint+mount.Y*6,new(15,8,18),ArmorDetails.Brass,slope,finish:FinishMap.Grate);
            _vents.Add(basePoint+mount.Y*18);
            SoundSites.Add((_vents[^1],tile.Zone));
        }
    }

    private void BuildDeckProps(Node3D view, LevelTile tile, List<float> actorXs)
    {
        if (tile.Transition || tile.CrossingHint.Length > 0 || tile.Event != RideEvent.None) return;

        var clear = new List<float>();
        foreach (float x in actorXs)
            if (x >= tile.GlobalPosition.X && x <= tile.GlobalPosition.X + MissionRoute.Width)
                clear.Add(x - tile.GlobalPosition.X);
        var posts = new List<float>();
        foreach (var child in tile.GetChildren())
        {
            if (child is LootProp loot) clear.Add(loot.Position.X);
            if (child is BoostPad or LaunchPad or GrindBoost) clear.Add(((Node2D)child).Position.X);
            if (child is GrindRail rail)
            {
                foreach (var post in RailPosts(tile,rail)) posts.Add(post.FootX);
                if (rail.PrevRail == null) clear.Add(rail.StartPoint.X - tile.GlobalPosition.X);
                if (rail.NextRail == null) clear.Add(rail.EndPoint.X - tile.GlobalPosition.X);
            }
        }

        PlaceGroundAnimal(tile,clear,posts);
        var rng = new System.Random(TileSeed(tile) ^ 0x52494D);
        var region = MissionRoute.Regions[(int)tile.Zone];
        var body = new Color(region.Ground).Lerp(Ink,.38f);
        var trim = body.Lerp(DeckTrim(tile.Zone),.48f);
        var batch = new Scenery(_foliage,GroundFinish(tile.Zone));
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
            Biome.Asteroid => (Form.Geode, Form.Shards),
            Biome.Barrens => (Form.BasaltColumns, Form.Rubble),
            Biome.Outpost => (Form.Antenna, Form.Drum),
            Biome.Hangar => (Form.Stanchion, Form.Scrap),
            Biome.GunDeck => (Form.Magazine, Form.Drum),
            Biome.Reactor => (Form.CoolantPump, Form.Pipes),
            Biome.Caldera => (Form.Fumarole, Form.Rubble),
            Biome.Dynamo => (Form.TeslaCoil, Form.Pipes),
            Biome.SunDunes => (Form.SunAloe, Form.Shards),
            Biome.Abyss => (Form.LanternCaps, Form.Shards),
            Biome.IceFjord => (Form.Serac, Form.Snowbank),
            Biome.Wildwood => (Form.Pitcher, Form.Fern),
            _ => throw new System.ArgumentOutOfRangeException(nameof(tile.Zone))
        };
        var placed = new List<float>();
        int tallCluster = rng.Next(3) != 0 ? 0 : 1;
        int clusters = tile.NaturalGround ? 5 : 3;
        for (int i=0; i<clusters; i++)
        for (int attempt=0; attempt<24; attempt++)
        {
            bool front = i is 0 or 3;
            float x = rng.Next(100, MissionRoute.Width-100);
            if (placed.Exists(other => Mathf.Abs(other-x)<(tile.NaturalGround ? 155 : 210)) ||
                clear.Exists(obstacle => Mathf.Abs(obstacle-x)<78)) continue;
            float y = tile.GetGroundYAt(x);
            if (y < tile.LeftGroundY && tile.HasNode("UpperPlatform")) front = false;
            float left = tile.GetGroundYAt(x-40), right = tile.GetGroundYAt(x+40);
            // Accept a steady grade, but avoid sharp corners and stair risers.
            if (y == -1 || left == -1 || right == -1 || Mathf.Abs(left+right-2*y)>9 ||
                Mathf.Abs(left-right)>74) continue;
            float slope = Mathf.Atan2(left-right,80);
            bool hasTall = i == tallCluster || (tile.NaturalGround && i == 4);
            // A cluster spans the two offsets and their outermost fittings.
            // The tall stem always sits on the rear shoulder, even when its
            // companion drum or tuft is on the front edge.
            float site = tile.Position.X+x;
            bool hardware = !Footprint(low).Wild;
            bool wild = !hardware && (!hasTall || Footprint(tall).Wild);
            // A rear scrap pile can reach 23 + .36 * 74 px before the lean.
            // Check both rows before committing a cluster that straddles them.
            float lean = Mathf.Abs(Mathf.Sin(slope));
            bool tufts = tile.Zone is Biome.Hills or Biome.Jungle or Biome.Underwater or Biome.Ruins or Biome.Wildwood;
            var tuft = tile.Zone==Biome.Underwater ? Form.Kelp : Form.Grass;
            // Include the outermost grass and the low companion on the
            // opposite side of the stem, even when the cluster is mirrored.
            float spread = 23+(front ? .18f : .36f)*(Footprint(low).Right+156*lean);
            if (tufts) spread = Mathf.Max(spread,37+(front ? .22f : .3f)*(Footprint(tuft).Right+156*lean));
            float lip = hardware ? 42+20*lean : spread;
            float reach = front ? 32 : hardware ? 50+40*lean : spread;
            if (hasTall) reach = Mathf.Max(reach,.86f*(Footprint(tall).Right+110*lean));
            if (front && !_frontLip.Fits(site,lip,lip,!hardware)) continue;
            if ((hasTall || !front) && !_deckProps.Reserve(site,reach,reach,wild)) continue;
            if (front) _frontLip.Reserve(site,lip,lip,!hardware);

            // Both rows share the floor height; camera pitch supplies the depth offset.
            Vector3 Foot(float localX) => new(tile.Position.X+localX,
                -tile.Position.Y-tile.GetGroundYAt(localX)-3,front ? 21 : hardware ? -19 : -22);
            var paint = front ? body : body.Lerp(new Color(region.Ground),.65f);
            if (hasTall)
            {
                float scale = rng.Next(62,87)*.01f;
                var ground = new Vector3(tile.Position.X+x,-tile.Position.Y-y,0);
                // Leave room for a drum and its fittings in front of the mast.
                var stem = ground+new Vector3(0,-7,hardware ? -42 : -32);
                batch.Draw(tall,stem,scale,paint,trim,slope);
                SoundSites.Add((stem+Vector3.Up.Rotated(Vector3.Back,slope)*42*scale,tile.Zone));
                if (tile.NaturalGround && tall is (Form.Broadleaf or Form.Palm))
                    ExposedRoots(batch,ground,slope,scale);
            }
            float side = rng.Next(2)==0 ? -1 : 1;
            float offset = side*rng.Next(hardware ? 19 : 13,24);
            batch.Draw(low,Foot(x+offset)+Vector3.Back*2,rng.Next(24,37)*(front ? .005f : .01f),paint,
                low == Form.Snowbank ? Ice : trim,slope);
            batch.Draw(Packs[tile.Zone].Scatter,Foot(x-side*(hardware ? 23 : 12))+Vector3.Back*3,.16f,paint.Darkened(.25f),paint,slope);
            if (tufts)
            {
                for (int j=0;j<3;j++)
                {
                    float stem = x-side*(19+j*9);
                    if (tile.GetGroundYAt(stem) == -1) continue;
                    batch.Draw(tuft,Foot(stem)+Vector3.Back*j,(front ? .14f : .22f)+.08f*(j%2),
                        paint.Lerp(trim,.3f),trim,slope);
                }
            }
            if (!front && (tile.NaturalGround || tile.Zone==Biome.Wildwood) &&
                MissionRoute.Habitat(tile.Zone) is Biome.Hills or Biome.Jungle or Biome.Desert)
                TrailPlants(batch,Foot(x+offset),MissionRoute.Habitat(tile.Zone),slope);
            placed.Add(x);
            break;
        }
        batch.Attach(view,Casting,tile.NaturalGround ? "HillsideProps" : "DeckEdgeProps",castShadow:true);
    }

    // Grow in small groups among the rear tufts. The petals share their
    // stem's bend and phase so the tips stay attached in the wind.
    private static void TrailPlants(Scenery batch,Vector3 foot,Biome zone,float slope)
    {
        float phase = Mathf.PosMod(foot.X*.17f,Mathf.Tau);
        float lean = Mathf.Sin(phase);
        var rng = SiteRandom(foot,(int)zone);
        bool desert = zone==Biome.Desert, jungle = zone==Biome.Jungle;
        var leaf = new Color(desert ? "639585" : jungle ? "439448" : "97b749");
        var petal = new Color(jungle ? "ee654c" : lean<0 ? "db9aba" : "f6e3ac");
        void Blade(Vector3 origin,float tilt,float w,float h,Color tint)
        {
            var center = origin+new Vector3(Mathf.Sin(tilt),Mathf.Cos(tilt),0)*(.4f*h);
            var bend = new Color(center.Y-foot.Y,30,phase,desert ? .04f : .09f);
            batch.Leaves.Part(center,new(w,h,w),tint,-tilt,bend,yaw:.36f*Mathf.Sin(phase+h));
        }
        int blades = rng.Next(5,10);
        for (int i=0;i<blades;i++)
        {
            float f = 2f*i/(blades-1)-1;
            float a = f*1.26f+.09f*lean-slope*.6f+(rng.NextSingle()-.5f)*.37f;
            float length = (desert ? 24 : 17)+rng.Next(-4,6)-f*f*7;
            Blade(foot+Vector3.Back*rng.Next(-3,4),a,desert ? 7 : 5,length,leaf.Darkened(rng.NextSingle()*.36f));
        }
        if (desert) return;
        int flowers = rng.Next(1,5);
        for (int i=0;i<flowers;i++)
        {
            float tilt = (i-(flowers-1)*.5f)*.39f+.23f*lean-.37f*slope+rng.NextSingle()*.19f;
            float h = rng.Next(16,31);
            var head = foot+new Vector3(Mathf.Sin(tilt),Mathf.Cos(tilt),0)*h;
            Blade(foot.Lerp(head,.1f),tilt,1.9f,h*1.04f,leaf);
            float open = jungle ? .32f+rng.NextSingle()*.31f : Mathf.Tau/5;
            var tint = petal.Lerp(new Color("ffac69"),rng.NextSingle()*.36f);
            for (int j=-2;j<=2;j++)
            {
                float angle = tilt+j*open;
                Blade(head+Vector3.Back,angle,jungle ? 4 : 3,jungle ? 10-j*j : 4.7f+rng.NextSingle()*2,
                    j%2==0 ? tint : tint.Darkened(.17f));
            }
            Blade(head+Vector3.Back*2,tilt,3,4,new("ffbb49"));
        }
    }

    private void UpdateAmbientProps(Vector3 focus,float time,WeatherState weather,Biome zone)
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
                float drift = weather.Wind*age*.8f;
                puff.Position = source+new Vector3(drift+age*9*Mathf.Sin(time*1.7f+i*.62f),age*99,0);
                puff.Scale = new(19+age*54,24+age*57,1);
                puff.SetInstanceShaderParameter("flow",new Vector2(age,Mathf.PosMod(source.X*.011f+i*2.37f,31)));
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
            if (MissionRoute.Habitat(tile.Zone)!=Biome.Desert || tile.CrossingHint.Length>0) continue;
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
            if (tile.Zone is not (Biome.Jungle or Biome.Hills or Biome.Ruins or Biome.Wildwood)) continue;
            float y = tile.GetGroundYAt(x-tile.Position.X);
            if (y == -1) continue;
            insect.Visible = true;
            insect.Position = new(x,-tile.Position.Y-y+34+i%5*8+12*Mathf.Sin(time*3.5f+i*7),-37);
            insect.Scale = new(1,.72f+.28f*Mathf.Sin(time*24+i),1);
        }
        if (_windZone!=zone) WindDebris(zone);
        for (int i=0;i<_debris.Length;i++)
        {
            var fleck = _debris[i];
            float size = Mathf.SmoothStep(8,42,weather.Wind);
            fleck.Visible = size>.01f;
            if (!fleck.Visible) continue;
            float x = Mathf.PosMod(i*339+_weather.WindTravel*(.65f+i%3*.27f)-focus.X*.94f,1100)-550;
            float y = Mathf.PosMod(i*137-focus.Y*.85f,526)-270+14*Mathf.Sin(i+time*2);
            fleck.Position = focus+new Vector3(x,y,-28);
            fleck.Rotation = new(0,time*2+i,time*(i%3+1)+i);
            fleck.Scale = Vector3.One*size;
        }
    }
}
