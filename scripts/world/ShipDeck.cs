using Godot;

// The practice rail, rider and five work areas share the same XY plane as a mission.
public partial class ShipDeck : Node2D
{
    public enum Station { Mining, Workshop, Bridge, Upgrades, Hangar }
    private const int BayCount = 5, BayWidth = 256, Width = BayCount*BayWidth, ConsoleOffset = 54;
    private static readonly string[] Lights = { "52ff98", "ff9944", "33eeff", "c79aff", "ffdc60" };
    private static readonly string[] Names = { "Foundry", "Augments", "Bridge", "Systems", "Hangar" };
    private readonly PlaceholderModels _models = new();
    private readonly Node3D _scene = new() { Name = "ShipInterior" };
    private readonly OmniLight3D[] _bayLights = new OmniLight3D[BayCount];
    private readonly ShaderMaterial[] _shafts = new ShaderMaterial[BayCount];
    private readonly Node3D[] _machines = new Node3D[BayCount];
    private readonly Camera3D _camera = new() { Name = "DeckCamera", Near = 50, Far = 2200,
        RotationDegrees = new(-12,0,0) };
    private Node3D _tug, _yard, _stars;
    private MeshInstance3D _planet;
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
    public override void _ExitTree() => _state?.Sounds.StopScore();
    private static int X(int i) => BayWidth/2 + i*BayWidth;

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
        Wall(Width/2,294,Width,32);
        Wall(Width/2,12,Width,24);
        Wall(0,150,24,300);
        Wall(Width,150,24,300);
        var rail = GrindRail.Create();
        rail.Position = new(Width/2,166);
        rail.Width = Width-104;
        rail.Hide();
        AddChild(rail);
        _player = PlayerController.Create();
        _player.GetNode<Camera2D>("Camera2D").Enabled = false;
        _player.Position = new(X((int)Station.Bridge),278);
        // Make it possible to coast to a stop within a single work area.
        _player.GroundAcceleration = 1120;
        _player.CoastDeceleration = 1250;
        _player.Hide();
        AddChild(_player);
        AddChild(_scene);
        _rider = new RiderModel(_scene,_player,_models);
        _rider.ReflectSky(new("78bcf7"));
        BuildInterior(rail);
        BuildServiceDeck();
        PrepareDeckAudio();
        BuildNavigation();
        Resume();
    }

    private void FrameDeck(float delta)
    {
        bool steady = _state.Settings.ReducedMotion;
        float x = Mathf.Clamp(_player.Position.X,X(0)-22,X(BayCount-1)+22);
        float y = steady ? 181 : 203-.74f*Mathf.Max(0,211-_player.Position.Y);
        var aim = new Vector3(x,-y,0) + _camera.Basis.Z*MissionView3D.RideDistance;
        var camera = steady || delta == 0 ? aim : _camera.Position.Lerp(aim,1-Mathf.Exp(-11*delta));
        // On a fast descent, keep the board above the console prompts.
        if (!steady) camera.Y = Mathf.Min(camera.Y,_camera.Basis.Z.Y*MissionView3D.RideDistance+79-_player.Position.Y);
        _camera.Position = camera;
        MissionView3D.FrameHeight(_camera,steady ? 360 : 292);

        // Distant objects move more slowly across successive observation windows.
        float offset = _camera.Position.X-Width/2;
        _planet.Position = new(Width/2+66+offset*.79f,-141,-212);
        _yard.Position = new(Width/2-83+offset*.65f,-156,-262);
        _stars.Position = Vector3.Right*(Width/2-320+offset*.93f);
        _tug.Position = new(offset*.46f+Mathf.PosMod(150+_equipmentTime*19,Width),
            -145+6*Mathf.Sin(_equipmentTime*.45f),-129);
    }

    private void BuildInterior(GrindRail line)
    {
        _scene.AddChild(_camera);
        _camera.Current = true;
        AddChild(_feedback);
        _feedback.Initialize(_camera,_player,_rider);
        _combatLights = new CombatLighting(_scene);
        _camera.Environment = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new("0b1025"),
            AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new("a8bde6"),
            AmbientLightEnergy = .39f, SsaoEnabled = true, SsaoRadius = 7, SsaoIntensity = 1.48f
        };
        MissionLighting.Glow(_camera.Environment);
        var sun = MissionLighting.Sun("DeckSun",1480);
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
            Position = new(Width/2,-270,-530), MaterialOverride = nebula,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        });
        _tug = _models.BuildShipyard(_scene);
        PlaceholderModels.Planet(_scene,default,36,new("ff9661"),new("341e47"),
            sun.Basis.Z,Mathf.DegToRad(14),new("cb8956"));
        _planet = _scene.GetNode<MeshInstance3D>("Planet");
        _yard = _scene.GetNode<Node3D>("OrbitalStation");
        _stars = _scene.GetNode<Node3D>("Stars");
        FrameDeck(0);
        Box(Width/2,14,-24,Width+10,100,88,"23334e");
        Box(Width/2,-36,-30,Width,3,12,"567390");
        _models.Box(_scene,new(Width/2,-235,-73),new(Width,148,14),new("172237"),finish:FinishMap.Cladding);
        Box(Width/2,-300,-8,Width+10,44,104,"34455b");
        var rail = new Node3D { Position = new(line.Position.X,-line.Position.Y,PlaceholderModels.RailDepth) };
        _scene.AddChild(rail);
        _models.BuildGrindSurface(rail,line);
        using var frames = new ArmorDetails();
        for (int x = 0; x <= Width; x += BayWidth)
        {
            Bulkhead(frames,x);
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
                    frames.Disc(ArmorDetails.Alloy,-30,P(11,8),1.95f,1,ArmorDetails.Mark.Bolt);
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
        // Recessed threshold plates repeat at the five bays. Keep their
        // trim below the deck and clear of the active station light.
        for (int i=0;i<BayCount;i++)
        {
            int x = X(i);
            for (int side=-1;side<=1;side+=2)
            {
                int corner = x+side*107;
                frames.Bar(ArmorDetails.Carbon,48,new(corner,-283),new(corner,-299),9,8);
                frames.Disc(ArmorDetails.Iron,49,new(corner,-291),4.3f,2,ArmorDetails.Mark.Bezel);
                frames.Disc(ArmorDetails.Brass,49.6f,new(corner,-291),1.85f,1,ArmorDetails.Mark.Bolt);
                frames.Bar(ArmorDetails.Alloy,48,new(x+side*12,-299),new(x+side*98,-299),1.3f,5);
            }
        }
        _models.Fit(_scene,frames.Bake());
        _models.DeckFloor(_scene,Width);
        for (int i = 0; i < Names.Length; i++) StationModel(i);
        BuildGuideLights();
    }

    private MeshInstance3D Box(float x,float y,float z,float w,float h,float d,string color) =>
        _models.Box(_scene,new(x,y,z),new(w,h,d),new Color(color));

    private void StationModel(int i)
    {
        int center = X(i), x = center+ConsoleOffset;
        string tint = Lights[i];
        _models.Cowl(_scene,new(x,-249,-44),new(108,64,35),new("34405a"),finish:FinishMap.Insulation);
        _models.Cowl(_scene,new(x,-237,-24),new(94,46,9),new("101d32"),finish:FinishMap.Carbon,
            profile:PlaceholderModels.Casting);
        _models.Cowl(_scene,new(center,-196,-33),new(210,20,16),new("0a1526"),profile:PlaceholderModels.Casting)
            .PrintPanel(PanelPrint.Engine);
        _models.Cowl(_scene,new(center,-40,-18),new(88,9,12),new("172032"),finish:FinishMap.Panel);
        Box(center,-43,-10,66,2,3,"bce7ff");
        var ceiling = new Color(tint).Lerp(new Color("d8edff"),.64f);
        _models.Halo(_scene,ceiling,104,38).Position = new(center,-44,-12);
        var shaft = _models.LampBeam(_scene,new(center,-44,-17),ceiling,227);
        shaft.Scale *= new Vector3(2.1f,1,1);
        _shafts[i] = (ShaderMaterial)shaft.MaterialOverride;
        var lamp = _bayLights[i] = new OmniLight3D { Name = $"BayLight{i}",
            Position = new(center-10,-211,24), LightColor = new(tint),
            OmniRange = 152, LightEnergy = 2, OmniAttenuation = .23f, LightSpecular = .27f };
        _scene.AddChild(lamp);
        for (int s=-1;s<=1;s+=2)
        {
            _models.Cowl(_scene,new(x+s*47,-240,-18),new(13,48,13),new("506886"),finish:FinishMap.Bulkhead);
            _models.Cowl(_scene,new(x+s*47,-237,-10),new(6,27,3),new("152538"),profile:PlaceholderModels.Casting);
        }
        _models.Cowl(_scene,new(x,-263,-21),new(108,10,37),new("52647c"),finish:FinishMap.Armor,
            profile:PlaceholderModels.Casting);
        BuildBay((Station)i,center,new(tint));
        BuildEquipment((Station)i,x,new Color(tint));
    }

    public void Resume()
    {
        var d = _state.Data;
        _state.Sounds.StartScore(d.Sector,true);
        var day = new Color(Campaign.OrbitColors[d.Sector]);
        var dusk = new Color("633773").Lerp(day,.28f);
        _sky.SetShaderParameter("dusk",dusk);
        ((ShaderMaterial)_planet.MaterialOverride).SetShaderParameter("sunlit",day);
        ((ShaderMaterial)_planet.GetNode<MeshInstance3D>("Limb").MaterialOverride)
            .SetShaderParameter("tint",day.Lerp(new Color("9ad8ff"),.48f));
        ((ShaderMaterial)_planet.GetNode<MeshInstance3D>("Rings").MaterialOverride)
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
        _title = d.CampaignVersion > 0 ? Campaign.Title(d) : Campaign.Sectors[d.Sector];
        _scene.Show();
        Show();
        ProcessMode = ProcessModeEnum.Inherit;
        if (_stationOpen) _state.Sounds.Play(GameAudio.Cue.Seal);
        _stationOpen = false;
        QueueRedraw();
    }

    public void Suspend(bool station = false)
    {
        if (_destination != null || station) _player.Velocity = Vector2.Zero;
        CancelTravel();
        if (station)
        {
            _stationOpen = true;
            _state.Sounds.Play(GameAudio.Cue.Hydraulic, pitch:Nearby == Station.Hangar ? .81f : 1);
        }
        StopDeckAudio();
        _state.Sounds.StopRide();
        ProcessMode = ProcessModeEnum.Disabled;
        // Leave the room in view at the edges of the console, with the board stopped.
        _scene.Visible = _stationOpen;
        Hide();
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        FrameDeck((float)delta);
        _state.Sounds.BoardSound(_player,(float)delta);
        UpdateDeckAudio((float)delta);
        AnimateEquipment((float)delta);
        ServiceDeck();
        _models.UpdateHighlights(_state.Settings.ReducedFlash || _state.Settings.ReducedMotion ? 0 : _equipmentTime);
        _rider.Update(_player,_time,_feedback);
        _combatLights.Rider = _rider.Position;
        _feedback.UpdateEffects(_combatLights);
        _combatLights.Present(_state.Settings.ReducedFlash);
        if (_showBalance || _player.IsGrinding) QueueRedraw();
        _showBalance = _player.IsGrinding;
        UpdateNavigation((float)delta);
    }

    public override void _Draw()
    {
        // Anchor to Ren's torso so the closer deck camera leaves the helmet clear.
        if (_showBalance) GrindMeter.Draw(this,_camera,_player,_player.RiderCenter,_state.Settings);
        DrawNavigation();
        if (_radio.Length>0)
        {
            float w = GameUi.Body.GetStringSize(_radio,fontSize:15).X+34;
            GameUi.CaptionShade(this,new(480-w/2,42,w,32));
            DrawString(GameUi.Body,new(0,64),_radio,HorizontalAlignment.Center,960,15,new("d2faf5"));
        }
    }
}
