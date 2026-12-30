using Godot;

// Same XY simulation as MissionView3D, with a fixed orthographic view of the deck.
public partial class ShipDeck : Node2D
{
    public enum Station { Mining, Workshop, Bridge, Upgrades, Hangar }
    private static readonly string[] Lights = { "52ff98", "ffb43c", "33eeff", "d4a2ff", "ffdb71" };
    private static readonly string[] Names = { "Foundry", "Augments", "Bridge", "Systems", "Hangar" };
    private static readonly string[] Actions = { "Craft parts & tools", "Sockets & tuning", "Discover & launch", "Permanent upgrades", "Ship & drill expeditions" };
    private readonly PlaceholderModels _models = new();
    private readonly Node3D _scene = new() { Name = "ShipInterior" };
    private readonly Node3D[] _lights = new Node3D[5];
    private readonly OmniLight3D[] _bayLights = new OmniLight3D[5];
    private readonly ShaderMaterial[] _shafts = new ShaderMaterial[5];
    private readonly Node3D[] _machines = new Node3D[5];
    private Node3D _tug;
    private ShaderMaterial _sky;
    private GameState _state = null!;
    private PlayerController _player = null!;
    private bool _showBalance;
    private RiderModel _rider = null!;
    // The ship has its own station UI and balance meter. Only the shared 3D
    // geometry and lights are needed here, so keep the combat HUD hidden.
    private readonly CombatFeedback _feedback = new() { Visible = false };
    private CombatLighting _combatLights = null!;
    private float _time;
    private string _title = "";
    public Station? Nearby { get; private set; }
    private readonly MeshInstance3D[] _badges = new MeshInstance3D[Campaign.Last+1];
    public override void _ExitTree() => _state?.Sounds.StopScore();
    private static int X(int i) => 72 + i * 124;

    public override void _Ready()
    {
        _state = GetNode<GameState>("/root/GameState");
        GameUi.FollowInput(this,_state.Settings,QueueRedraw);
        var hull = new StaticBody2D { Name = "Hull" };
        AddChild(hull);
        void Wall(int x,int y,int w,int h) => hull.AddChild(new CollisionShape2D
        {
            Position = new(x,y), Shape = new RectangleShape2D { Size = new(w,h) }
        });
        Wall(320,294,640,32);
        Wall(320,12,640,24);
        Wall(0,150,24,300);
        Wall(640,150,24,300);
        var rail = GrindRail.Create();
        rail.Position = new(320,166);
        rail.Width = 494;
        rail.Hide();
        AddChild(rail);
        _player = PlayerController.Create();
        _player.GetNode<Camera2D>("Camera2D").Enabled = false;
        _player.Position = new(320,278);
        _player.Hide();
        AddChild(_player);
        AddChild(_scene);
        _rider = new RiderModel(_scene,_player,_models);
        _rider.ReflectSky(new("78bcf7"));
        BuildInterior(rail);
        BuildServiceDeck();
        PrepareDeckAudio();
        Resume();
    }

    private void BuildInterior(GrindRail line)
    {
        var camera = new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal, Size = 360,
            Far = 2200, Position = new(320,-55,790), RotationDegrees = new(-9,0,0) };
        _scene.AddChild(camera);
        camera.Current = true;
        AddChild(_feedback);
        _feedback.Initialize(camera,_player,_rider);
        _combatLights = new CombatLighting(_scene);
        camera.Environment = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new("0b1025"),
            AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new("a8bde6"),
            AmbientLightEnergy = .39f, SsaoEnabled = true, SsaoRadius = 7, SsaoIntensity = 1.48f
        };
        MissionLighting.Glow(camera.Environment);
        var sun = MissionLighting.Sun("DeckSun",1100);
        sun.RotationDegrees = new(-44,-55,0);
        sun.LightColor = new("ffdfbd");
        sun.LightEnergy = 1.04f;
        sun.ShadowOpacity = .86f;
        _scene.AddChild(sun);
        _scene.AddChild(new DirectionalLight3D { Name = "PlanetBounce", RotationDegrees = new(-14,139,0),
            LightColor = new("ff9762"), LightEnergy = .82f, LightSpecular = .4f });
        var nebula = _sky = SurfaceMaps.Sky();
        nebula.SetShaderParameter("zenith",new Color("0a102c"));
        nebula.SetShaderParameter("dusk",new Color("633773"));
        nebula.SetShaderParameter("open_sky",1f);
        nebula.SetShaderParameter("orbital",true);
        nebula.SetShaderParameter("ship_deck",true);
        _scene.AddChild(new MeshInstance3D
        {
            Name = "OrbitalSky", Mesh = new QuadMesh { Size = new(2400,640) },
            Position = new(320,-270,-530), MaterialOverride = nebula,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        });
        _tug = _models.BuildShipyard(_scene);
        PlaceholderModels.Planet(_scene,new(446,-147,-212),66,new("ff9661"),new("341e47"),
            sun.Basis.Z,Mathf.DegToRad(14),new("cb8956"));
        Box(320,-16,-24,650,40,88,"23334e");
        Box(320,-36,-30,640,3,12,"567390");
        _models.Box(_scene,new(320,-235,-73),new(650,133,14),new("172237"),finish:FinishMap.Panel);
        Box(320,-291,-8,650,26,104,"34455b");
        var rail = new Node3D { Position = new(line.Position.X,-line.Position.Y,PlaceholderModels.RailDepth) };
        _scene.AddChild(rail);
        _models.BuildGrindSurface(rail,line);
        using var frames = new ArmorDetails();
        for (int x = 10; x <= 630; x += 124)
        {
            Box(x,-154,-53,10,250,20,"384965");
            _models.Cowl(_scene,new(x,-47,-46),new(22,21,28),new("1e3148"),finish:FinishMap.Bulkhead);
            _models.Cowl(_scene,new(x,-173,-45),new(19,18,27),new("516581"),profile:PlaceholderModels.Casting);
            frames.Grille(ArmorDetails.Brass,-29.5f,5,new(x,-173),13,10);
            Box(x,-110,-41,6,110,4,"14263e");
            Box(x,-101,-38,2,75,2,"60a5be");
            frames.Bar(ArmorDetails.Carbon,-40,new(x,-182),new(x,-266),7,6);
            frames.Bar(ArmorDetails.Iron,-36,new(x,-190),new(x,-248),3,5);
            frames.Bar(ArmorDetails.Brass,-33,new(x,-202),new(x,-236),1.3f);
            frames.Grille(ArmorDetails.Iron,-33,6,new(x,-259),11,18);
            for (int s=-1;s<=1;s+=2)
            {
                // Window braces run from the jamb to the lintel and sill, with the copper line inset.
                foreach (int end in new[]{-1,1})
                {
                    int y = end==1 ? -46 : -161;
                    Vector2 P(float dx,float dy) => new(x+s*dx,y-end*dy);
                    frames.Bar(ArmorDetails.Iron,-33,P(1,27),P(29,-1),6,16);
                    frames.Bar(ArmorDetails.Carbon,-32,P(5,27),P(31,1),2,3);
                    frames.Bar(ArmorDetails.Brass,-31,P(8,24),P(28,4),1);
                    frames.Bar(ArmorDetails.Carbon,-34,P(3,1),P(37,1),5,6);
                    frames.Bar(ArmorDetails.Alloy,-31,P(17,1),P(34,1),1.2f);
                    frames.Bar(ArmorDetails.Iron,-32,P(6,8),P(18,8),11,9);
                    frames.Disc(ArmorDetails.Carbon,-31,P(11,8),3);
                    frames.Disc(ArmorDetails.Alloy,-30,P(11,8),1.4f);
                }
            }
            for (int row=0;row<4;row++)
            {
                int y = -80-row*19;
                _models.Cowl(_scene,new(x,y,-37),new(13,4,9),new("516581"),profile:PlaceholderModels.Casting);
                frames.Bar(ArmorDetails.Carbon,-32,new(x-4,y),new(x+4,y),1.7f,2);
                for (int side=-1;side<=1;side+=2)
                    frames.Disc(ArmorDetails.Alloy,-31.6f,new(x+side*4,y),.82f);
            }
        }
        _models.Fit(_scene,frames.Bake());
        for (int x = 16; x < 640; x += 32)
        {
            _models.Box(_scene,new(x,-280,0),new(30,4,86),new("60748c"),finish:FinishMap.Grate)
                .Layers |= PlaceholderModels.TrackLayer;
            Box(x,-279,40,26,3,5,"18263c");
            Box(x,-278,42,15,2,3,"64ccd7");
            _models.Cowl(_scene,new(x,-293,45),new(25,8,4),new("384e68"),finish:FinishMap.Radiator,
                profile:PlaceholderModels.Casting);
        }
        for (int i = 0; i < 5; i++) StationModel(i);
        for (int i=0;i<_badges.Length;i++)
        {
            int x = 260+i*24;
            Box(x,-55,-42,17,17,3,"101d32").RotationDegrees = new(0,0,45);
            _badges[i] = Box(x,-55,-39,12,12,4,"ffbd55");
            _badges[i].RotationDegrees = new(0,0,45);
        }
    }

    private MeshInstance3D Box(float x,float y,float z,float w,float h,float d,string color) =>
        _models.Box(_scene,new(x,y,z),new(w,h,d),new Color(color));

    private void StationModel(int i)
    {
        int x = X(i);
        string tint = Lights[i];
        _models.Cowl(_scene,new(x,-249,-44),new(108,64,35),new("34405a"),finish:FinishMap.Panel);
        _models.Cowl(_scene,new(x,-237,-24),new(94,46,9),new("101d32"),finish:FinishMap.Bulkhead,
            profile:PlaceholderModels.Casting);
        _models.Cowl(_scene,new(x,-206,-33),new(114,18,10),new("0a1526"),profile:PlaceholderModels.Casting)
            .PrintPanel(PanelPrint.Engine);
        _models.Cowl(_scene,new(x,-40,-18),new(68,9,12),new("172032"),finish:FinishMap.Panel);
        Box(x,-43,-10,51,2,3,"bce7ff");
        var ceiling = new Color(tint).Lerp(new Color("d8edff"),.64f);
        _models.Halo(_scene,ceiling,104,38).Position = new(x,-44,-12);
        var shaft = _models.LampBeam(_scene,new(x,-44,-17),ceiling,227);
        shaft.Scale *= new Vector3(1.45f,1,1);
        _shafts[i] = (ShaderMaterial)shaft.MaterialOverride;
        var lamp = _bayLights[i] = new OmniLight3D { Name = $"BayLight{i}",
            Position = new(x,-218,17), LightColor = new(tint),
            OmniRange = 117, LightEnergy = 3, OmniAttenuation = .23f, LightSpecular = .46f };
        _scene.AddChild(lamp);
        for (int s=-1;s<=1;s+=2)
        {
            _models.Cowl(_scene,new(x+s*47,-240,-18),new(13,48,13),new("506886"),finish:FinishMap.Bulkhead);
            _models.Cowl(_scene,new(x+s*47,-237,-10),new(6,27,3),new("152538"),profile:PlaceholderModels.Casting);
            for (int n=0;n<4;n++)
                _models.Cowl(_scene,new(x+s*47,-230-5*n,-8),new(3.5f,2,2),new(n<=i ? tint : "3a5366"));
            Box(x+s*33,-219,-18,12,1,2,tint);
        }
        _models.Cowl(_scene,new(x,-263,-21),new(108,10,37),new("596882"),finish:FinishMap.Panel,
            profile:PlaceholderModels.Casting);
        Box(x-36,-258,-9,17,2,5,tint);
        Box(x+38,-258,-9,9,2,5,tint);
        _lights[i] = Box(x,-280,43,96,4,5,tint);
        _scene.AddChild(new Label3D { Text = Names[i].ToUpperInvariant(), PixelSize = .18f,
            FontSize = 64, Position = new(x,-202,-16), Modulate = new Color(tint), OutlineSize = 16 });
        BuildEquipment((Station)i,x,new Color(tint));
    }

    public void Resume()
    {
        var d = _state.Data;
        _state.Sounds.StartScore(d.Sector,true);
        var planet = _scene.GetNode<MeshInstance3D>("Planet");
        var day = new Color(Campaign.OrbitColors[d.Sector]);
        var dusk = new Color("633773").Lerp(day,.28f);
        _sky.SetShaderParameter("dusk",dusk);
        ((ShaderMaterial)planet.MaterialOverride).SetShaderParameter("sunlit",day);
        ((ShaderMaterial)planet.GetNode<MeshInstance3D>("Limb").MaterialOverride)
            .SetShaderParameter("tint",day.Lerp(new Color("9ad8ff"),.48f));
        ((ShaderMaterial)planet.GetNode<MeshInstance3D>("Rings").MaterialOverride)
            .SetShaderParameter("dust",day.Lerp(new Color("cb8956"),.42f));
        _scene.GetNode<DirectionalLight3D>("PlanetBounce").LightColor = day;
        DisplayTrophies(d);
        _player.ConfigureRider(_state.Loadout(), d);
        _rider.ColorsFor(d.Style);
        _machines[4].Visible = d.ExpeditionDestination.Length == 0 || _state.ExpeditionReady;
        _cargo.Visible = _state.ExpeditionReady;
        _away.Visible = !_machines[4].Visible;
        _machines[4].Scale = Vector3.One * (1 + d.MiningShipLevel * .08f);
        _machines[1].Scale = Vector3.One * (d.WorkshopUnlocked ? 1 : .68f);
        _machines[3].Scale = Vector3.One * (.75f + (d.HullLevel + d.OllieLevel)*.04f);
        for (int i=0;i<GameState.MaxLevel;i++)
        {
            _meters[0,i].Visible = i<d.HullLevel;
            _meters[1,i].Visible = i<d.OllieLevel;
        }
        _title = d.CampaignVersion > 0 ? Campaign.Title(d) : "CREW DECK";
        _scene.Show();
        Show();
        ProcessMode = ProcessModeEnum.Inherit;
        if (_stationOpen) _state.Sounds.Play(GameAudio.Cue.Seal);
        _stationOpen = false;
        QueueRedraw();
    }

    public void Suspend(bool station = false)
    {
        if (station)
        {
            _stationOpen = true;
            _state.Sounds.Play(GameAudio.Cue.Hydraulic, pitch:Nearby == Station.Hangar ? .81f : 1);
        }
        StopDeckAudio();
        _state.Sounds.StopRide();
        ProcessMode = ProcessModeEnum.Disabled;
        _scene.Hide();
        Hide();
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        _state.Sounds.BoardSound(_player,(float)delta);
        UpdateDeckAudio((float)delta);
        AnimateEquipment((float)delta);
        ServiceDeck();
        _tug.Position = new(Mathf.PosMod(112+_equipmentTime*13,728)-44,
            -137+6*Mathf.Sin(_equipmentTime*.45f),-129);
        _models.UpdateHighlights(_state.Settings.ReducedFlash || _state.Settings.ReducedMotion ? 0 : _equipmentTime);
        _rider.Update(_player,_time,_feedback);
        _combatLights.Rider = _rider.Position;
        _feedback.UpdateEffects(_combatLights);
        _combatLights.Present(_state.Settings.ReducedFlash);
        if (_showBalance || _player.IsGrinding) QueueRedraw();
        _showBalance = _player.IsGrinding;
        int i = Mathf.Clamp(Mathf.RoundToInt((_player.Position.X-X(0))/124),0,4);
        Station? near = Mathf.Abs(_player.Position.X-X(i)) <= 53 && _player.Position.Y >= 262 ? (Station)i : null;
        for (int n=0;n<_bayLights.Length;n++)
        {
            float proximity = 1-Mathf.SmoothStep(18,101,Mathf.Abs(_player.Position.X-X(n)));
            float target = 3+proximity*(_state.Settings.ReducedFlash ? 1.5f : 4);
            var lamp = _bayLights[n];
            lamp.LightEnergy = Mathf.Lerp(lamp.LightEnergy,target,1-Mathf.Exp(-7*(float)delta));
            _shafts[n].SetShaderParameter("intensity",.19f+.15f*(lamp.LightEnergy-3));
        }
        if (near == Nearby) return;
        Nearby = near;
        if (near != null && _time > .35f) _state.Sounds.Play(GameAudio.Cue.Focus);
        for (int n = 0; n < 5; n++) _lights[n].Visible = near == (Station)n;
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_showBalance) GrindMeter.Draw(this,GetViewport().GetCamera3D(),_player,_player.Position,_state.Settings);
        // Project the station centers from the 640×360 deck. Draw type at native UI resolution.
        float scale = GetViewportRect().Size.Y / 360f;
        void Label(int x,int y,int w,string text,string color,int size = 15) =>
            DrawString(GameUi.Body,new(x,y),text,HorizontalAlignment.Center,w,size,new Color(color));
        DrawRect(new Rect2(0,0,960,36),GameUi.Ink);
        DrawRect(new Rect2(0,461,960,79),GameUi.Ink);
        GameUi.Wash(this,new(0,0,295,36),new("203451"),GameUi.Ink);
        GameUi.Wash(this,new(680,0,280,36),GameUi.Ink,new("182943"));
        DrawLine(new(0,461),new(960,461),new("526382"));
        for (int i=0;i<5;i++)
        {
            float x = X(i)*scale;
            bool selected = Nearby == (Station)i;
            Color tint = selected ? GameUi.Amber : new("526382");
            GameUi.Slab(this,new(x-78,459,156,selected ? 4 : 3),tint,3);
            DrawColoredPolygon([new(x-6,461),new(x,selected ? 468 : 464),new(x+6,461)],tint);
        }
        GameUi.Stripes(this,new(16,24),3,GameUi.Cyan);
        DrawString(GameUi.Italic,new(48,24),_state.ExpeditionReady ? "UNLOAD AT HANGAR" : "RUST GRIND GALAXY",
            HorizontalAlignment.Left,190,16,_state.ExpeditionReady ? GameUi.Amber : GameUi.Cream);
        Label(258,24,444,_title,"ffda77",17);
        EquipmentArt.Symbol(this,"Scrap",new(726,18),23);
        Label(740,24,85,$"{_state.Data.Scrap} scrap","ffbd70",16);
        EquipmentArt.Symbol(this,"Minerals",new(838,18),23);
        Label(852,24,102,$"{_state.GetTotalRecoveredMinerals()} minerals","b6edff",16);
        string K(int i) => _state.Settings.NameOf(i);
        if (Nearby is Station s)
        {
            var action = $"[{_state.Settings.InteractHint}]   {Names[(int)s].ToUpperInvariant()}     /     {Actions[(int)s]}";
            float w = GameUi.Italic.GetStringSize(action,fontSize:17).X+54;
            float x = Mathf.Round(480-w/2);
            DrawString(GameUi.Italic,new(x,493),action,HorizontalAlignment.Center,w,17,GameUi.Amber);
            GameUi.Wash(this,new(x-36,486,44,2),new Color(GameUi.Amber,0),GameUi.Amber);
            GameUi.Wash(this,new(x+w-8,486,44,2),GameUi.Amber,new Color(GameUi.Amber,0));
        }
        else Label(0,492,960,"Approach a station","ffda92",17);
        var d = _state.Data;
        string tip = $"{K(0)} / {K(1)}  Ride      {_state.Settings.InventoryHint}  Inventory      {_state.Settings.StatsHint}  Stats      {_state.Settings.PauseHint}  Menu";
        if (d.CampaignVersion > 0 && d.CompletedMissionCount == 0)
            tip = $"Find your family   /   Ride {K(0)} / {K(1)} to the Bridge. Press [{_state.Settings.InteractHint}] to trace the ship.";
        else if (d.CampaignVersion > 0 && d.CompletedMissionCount == 1 && d.Inventory.Exists(g => g.Name == "Nose grab" && !d.TrickKeys.ContainsValue(g.Id)))
            tip = $"Open [{_state.Settings.InventoryHint}] Inventory and equip Nose grab on a second key to alternate attacks.";
        else if (d.CampaignVersion > 0 && !d.WorkshopUnlocked && d.CompletedMissionCount <= 3)
        {
            var key = _state.Settings.MenuKey(Key.F,JoyButton.X);
            var unlock = key == "" ? "Choose Unlock upgrades" : $"Press [{key}] on a trick";
            tip = $"Open Augments [{_state.Settings.InteractHint}] left of the Bridge. {unlock} to unlock the Foundry and claim Rocket Kick.";
        }
        Label(0,524,960,tip,"c2d5eb");
        if (_radio.Length>0)
        {
            float w = GameUi.Body.GetStringSize(_radio,fontSize:15).X+34;
            GameUi.CaptionShade(this,new(480-w/2,414,w,32));
            Label(0,436,960,_radio,"d2faf5");
        }
    }
}
