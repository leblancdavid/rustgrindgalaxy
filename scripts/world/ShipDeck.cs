using Godot;

// Same XY simulation and orthographic model presentation as MissionView3D.
public partial class ShipDeck : Node2D
{
    public enum Station { Mining, Workshop, Bridge, Upgrades, Hangar }
    private static readonly string[] Lights = { "52ff98", "ffb43c", "33eeff", "d4a2ff", "ffdb71" };
    private static readonly string[] Names = { "Foundry", "Augments", "Bridge", "Systems", "Hangar" };
    private static readonly string[] Actions = { "Refine & craft", "Sockets & tuning", "Discover & launch", "Permanent upgrades", "Ship & drill expeditions" };
    private readonly PlaceholderModels _models = new();
    private readonly Node3D _scene = new() { Name = "ShipInterior" };
    private readonly Node3D[] _lights = new Node3D[5];
    private readonly OmniLight3D[] _bayLights = new OmniLight3D[5];
    private readonly ShaderMaterial[] _shafts = new ShaderMaterial[5];
    private readonly Node3D[] _machines = new Node3D[5];
    private Node3D _tug;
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
    private bool _pad;
    public override void _ExitTree() => _state?.Sounds.StopScore();
    private static int X(int i) => 72 + i * 124;

    public override void _Ready()
    {
        _state = GetNode<GameState>("/root/GameState");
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
        _player = GD.Load<PackedScene>("res://scenes/player/Player.tscn").Instantiate<PlayerController>();
        _player.GetNode<Camera2D>("Camera2D").Enabled = false;
        _player.Position = new(320,278);
        _player.Hide();
        AddChild(_player);
        AddChild(_scene);
        _rider = new RiderModel(_scene,_player,_models);
        BuildInterior(rail);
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
        var nebula = SurfaceMaps.Sky();
        nebula.SetShaderParameter("zenith",new Color("0a102c"));
        nebula.SetShaderParameter("dusk",new Color("633773"));
        nebula.SetShaderParameter("open_sky",1f);
        nebula.SetShaderParameter("orbital",true);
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
        Box(320,-235,-73,650,133,14,"172237");
        Box(320,-291,-8,650,26,104,"34455b");
        var rail = new Node3D { Position = new(line.Position.X,-line.Position.Y,PlaceholderModels.RailDepth) };
        _scene.AddChild(rail);
        _models.BuildGrindSurface(rail,line);
        using var frames = new ArmorDetails();
        for (int x = 10; x <= 630; x += 124)
        {
            Box(x,-154,-53,10,250,20,"384965");
            Box(x,-47,-46,22,21,28,"1e3148");
            Box(x,-173,-45,19,18,27,"516581");
            Box(x,-173,-31,13,11,3,"101d32");
            for (int j=-1;j<=1;j++)
                Box(x+j*3.5f,-173,-29,1.8f,6,1,"ffb43c").Rotation = new(0,0,-.32f);
            Box(x,-110,-41,6,110,4,"14263e");
            Box(x,-101,-38,2,75,2,"60a5be");
            frames.Bar(ArmorDetails.Carbon,-40,new(x,-182),new(x,-266),7,6);
            frames.Bar(ArmorDetails.Iron,-36,new(x,-190),new(x,-248),3,5);
            frames.Bar(ArmorDetails.Brass,-33,new(x,-202),new(x,-236),1.3f);
            frames.Bar(ArmorDetails.Iron,-33,new(x,-250),new(x,-268),11,6);
            for (int j=0;j<3;j++)
                frames.Bar(ArmorDetails.Carbon,-32,new(x-4,-255-j*4),new(x+4,-255-j*4),2);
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
            for (int row=0;row<4;row++) Box(x,-80-row*19,-37,13,3,9,"516581");
        }
        _models.Fit(_scene,frames.Bake());
        for (int x = 16; x < 640; x += 32)
        {
            _models.Box(_scene,new(x,-280,0),new(30,4,86),new("60748c"),finish:FinishMap.Grate)
                .Layers |= PlaceholderModels.TrackLayer;
            Box(x,-279,40,26,3,5,"18263c");
            Box(x,-278,42,15,2,3,"64ccd7");
            Box(x,-293,45,25,8,4,"142138");
            for (int v=-1;v<=1;v++)
                Box(x+v*6,-293,48,2,6,2,"435978").Rotation = new(0,0,-.4f);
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
        _models.Hull(_scene,new(x,-249,-44),new(108,64,35),new("34405a"));
        _models.Hull(_scene,new(x,-237,-24),new(94,46,9),new("101d32"));
        _models.Hull(_scene,new(x,-206,-33),new(114,18,10),new("0a1526"));
        _models.Hull(_scene,new(x,-40,-18),new(68,9,12),new("172032"));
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
            _models.Hull(_scene,new(x+s*47,-240,-18),new(12,48,13),new("506886"));
            Box(x+s*47,-237,-10,5,27,3,"152538");
            for (int n=0;n<4;n++) Box(x+s*47,-230-5*n,-8,3,2,2,n<=i ? tint : "3a5366");
            Box(x+s*33,-219,-18,12,1,2,tint);
        }
        Box(x,-263,-21,108,10,37,"596882");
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
        for (int i=0;i<_badges.Length;i++) _badges[i].Visible = d.Medals.Contains(Campaign.Guardians[i]);
        _player.ConfigureRider(_state.Loadout(), d);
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
        QueueRedraw();
    }

    public void Suspend()
    {
        ProcessMode = ProcessModeEnum.Disabled;
        _scene.Hide();
        Hide();
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        AnimateEquipment((float)delta);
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
        if (near == Nearby && _pad == GameSettings.UsingPad) return;
        _pad = GameSettings.UsingPad;
        Nearby = near;
        for (int n = 0; n < 5; n++) _lights[n].Visible = near == (Station)n;
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_showBalance) GrindMeter.Draw(this,GetViewport().GetCamera3D(),_player,_player.Position,_state.Settings);
        // Project the 640x360 deck coordinates into the UI canvas without scaling physics.
        float scale = GetViewportRect().Size.Y / 360f;
        DrawSetTransform(Vector2.Zero, 0, Vector2.One * scale);
        void Label(int x,int y,int w,string text,string color,int size = 10) =>
            DrawString(GameUi.Body,new(x,y),text,HorizontalAlignment.Center,w,size,new Color(color));
        DrawRect(new Rect2(0,0,640,24),GameUi.Ink);
        DrawRect(new Rect2(0,307,640,53),GameUi.Ink);
        DrawLine(new(0,23),new(640,23),new("ad653e"));
        DrawLine(new(0,307),new(640,307),new("576872"));
        for (int i=0;i<5;i++)
        {
            float x = X(i);
            bool selected = Nearby == (Station)i;
            Color tint = selected ? new("ffcf76") : new("496380");
            DrawLine(new(x-52,307),new(x+52,307),tint,selected ? 2 : 1);
            DrawColoredPolygon(new Vector2[] { new(x-4,307),new(x,selected ? 312 : 309),new(x+4,307) },tint);
        }
        for (int side=-1;side<=1;side+=2)
        {
            float x = 320+side*151;
            DrawLine(new(x,5),new(x,18),new("46607a"));
            GameUi.Stripes(this,new(307+side*285,329),3,GameUi.Rust);
        }
        DrawString(GameUi.Display,new(0,16),_state.ExpeditionReady ? "Cargo ready at hangar" : "RUST GRIND GALAXY",
            HorizontalAlignment.Center,164,11,GameUi.Cyan);
        Label(172,16,296,_title,"ffdb91",11);
        EquipmentArt.Symbol(this,"Scrap",new(484,12),15);
        Label(493,16,57,$"{_state.Data.Scrap} scrap","ffbd70",11);
        EquipmentArt.Symbol(this,"Minerals",new(559,12),15);
        Label(568,16,68,$"{_state.GetTotalRecoveredMinerals()} minerals","b6edff",11);
        string K(int i) => _state.Settings.NameOf(i);
        Label(0,328,640,Nearby is Station s ? $"[{K(9)}]   {Names[(int)s]}    /    {Actions[(int)s]}" : "Approach a station","ffda92",11);
        var d = _state.Data;
        string tip = $"{K(0)} / {K(1)}  Ride      {K(10)}  Inventory      {K(11)}  Stats      Esc  Menu";
        if (d.CampaignVersion > 0 && d.CompletedMissionCount == 0)
            tip = $"Ride with {K(0)} / {K(1)} to the Bridge. Press [{K(9)}] to plan your first flight.";
        else if (d.CampaignVersion > 0 && d.CompletedMissionCount == 1 && d.Inventory.Exists(g => g.Name == "Nose grab" && !d.TrickKeys.ContainsValue(g.Id)))
            tip = $"Open [{K(10)}] Inventory and equip Nose grab on a second key to alternate attacks.";
        Label(0,348,640,tip,"b9d1dc",10);
    }
}
