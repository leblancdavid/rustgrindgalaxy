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
    private GameState _state = null!;
    private PlayerController _player = null!;
    private Node3D _balance = null!, _needle = null!;
    private RiderModel _rider = null!;
    private float _time;
    private string _title = "", _stock = "";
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
        var rail = GD.Load<PackedScene>("res://scenes/world/GrindRail.tscn").Instantiate<GrindRail>();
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
        _balance = _models.BalanceMeter(out _needle);
        _scene.AddChild(_balance);
        BuildInterior();
        Resume();
    }

    private void BuildInterior()
    {
        var camera = new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal, Size = 360,
            Far = 2200, Position = new(320,-55,790), RotationDegrees = new(-9,0,0) };
        _scene.AddChild(camera);
        camera.Current = true;
        camera.Environment = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new("0b1025"),
            AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new("a8bde6"),
            AmbientLightEnergy = .39f, GlowEnabled = true, GlowIntensity = .50f,
            GlowHdrThreshold = 1.25f, GlowStrength = .83f,
            SsaoEnabled = true, SsaoRadius = 7, SsaoIntensity = 1.1f
        };
        var sun = new DirectionalLight3D { RotationDegrees = new(-38,-30,0), LightEnergy = .93f,
            LightColor = new("ffdfbd"), ShadowEnabled = true, DirectionalShadowMaxDistance = 1100,
            ShadowOpacity = .56f, ShadowBlur = 1.5f };
        _scene.AddChild(sun);
        _scene.AddChild(new DirectionalLight3D { Name = "PlanetBounce", RotationDegrees = new(-14,139,0),
            LightColor = new("ff9762"), LightEnergy = .82f, LightSpecular = .4f });
        var stars = new System.Random(31);
        for (int i = 0; i < 120; i++)
            Box(stars.Next(640),-stars.Next(65,232),-345,1+(i%3)*.45f,1,1,"e6edff");
        _models.Planet(_scene,new(446,-147,-212),66,new("ff9661"),new("341e47"),
            sun.Basis.Z,Mathf.DegToRad(14),new("cb8956"));
        Box(320,-16,-24,650,40,88,"23334e");
        Box(320,-36,-30,640,3,12,"567390");
        Box(320,-235,-73,650,133,14,"172237");
        Box(320,-291,-8,650,26,104,"34455b");
        var rail = new Node3D { Position = new(320,-164,1) };
        _scene.AddChild(rail);
        _models.RailCap(rail,494);
        Box(320,-169,0,494,4,7,"445b72");
        for (int x=80;x<=560;x+=48)
        {
            Box(x,-170,4,9,7,5,"19243b");
            Box(x,-170,7,4,2,2,"ffa440");
        }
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
            for (int s=-1;s<=1;s+=2)
            {
                Box(x+s*15,-52,-43,8,46,13,"384965").Rotation = new(0,0,s*.77f);
                Box(x+s*11,-155,-43,6,31,11,"263655").Rotation = new(0,0,-s*.77f);
            }
            for (int row=0;row<4;row++) Box(x,-80-row*19,-37,13,3,9,"516581");
        }
        for (int x = 16; x < 640; x += 32)
        {
            Box(x,-280,0,30,4,86,"60748c").Layers |= PlaceholderModels.TrackLayer;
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
            OmniRange = 117, LightEnergy = 3, OmniAttenuation = .28f, LightSpecular = .38f };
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
        var machine = _machines[i] = new Node3D { Position = i == 2 ? new(x+20,-231,-13) : new(x,-236,-13) };
        _scene.AddChild(machine);
        void Piece(float a,float b,float w,float h,string c) =>
            _models.Hull(machine,new(a,b,0),new(w,h,6),new Color(c));
        switch ((Station)i)
        {
            case Station.Mining:
                for (int n = -1; n <= 1; n++) Piece(n*19,0,10,22+n*5,tint);
                break;
            case Station.Workshop:
                for (int n = 0; n < 4; n++)
                    _models.Box(machine,Vector3.Zero,new(32,6,6),new Color(tint),n*Mathf.Pi/4);
                _models.Box(machine,new(0,0,4),new(10,10,4),new Color("314059"));
                break;
            case Station.Bridge:
                machine.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 11, Height = 22 },
                    MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(tint) } });
                Piece(0,0,42,2,tint);
                break;
            case Station.Upgrades:
                Piece(0,0,10,32,tint);
                Piece(0,0,32,10,tint);
                break;
            case Station.Hangar:
                Piece(0,0,46,9,tint);
                Piece(0,8,22,7,"91aabb");
                Piece(-22,0,7,17,"d06843");
                break;
        }
    }

    public void Resume()
    {
        var d = _state.Data;
        _state.Sounds.StartScore(d.Sector,true);
        for (int i=0;i<_badges.Length;i++) _badges[i].Visible = d.Medals.Contains(Campaign.Guardians[i]);
        _player.ConfigureRider(_state.Loadout(), d);
        _machines[4].Visible = d.ExpeditionDestination.Length == 0 || _state.ExpeditionReady;
        _machines[4].Scale = Vector3.One * (1 + d.MiningShipLevel * .08f);
        _machines[1].Scale = Vector3.One * (d.WorkshopUnlocked ? 1 : .68f);
        _machines[3].Scale = Vector3.One * (.75f + (d.HullLevel + d.OllieLevel)*.04f);
        _title = d.CampaignVersion > 0 ? Campaign.Title(d) : "CREW DECK";
        _stock = $"{d.Scrap} scrap   ·   {_state.GetTotalRecoveredMinerals()} minerals";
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
        _machines[0].Scale = new(1,.86f+.14f*Mathf.Sin(_time*3),1);
        _machines[1].Rotation = new(0,0,_time*.5f);
        _machines[2].Rotation = new(0,_time,.35f);
        _machines[4].Rotation = new(0,.6f*Mathf.Sin(_time),0);
        _rider.Update(_player,_time);
        _balance.Visible = _player.IsGrinding;
        _balance.Position = new(_player.Position.X,56-_player.Position.Y,18);
        _needle.Position = new(_player.GrindBalance*20,0,2);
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
        // Project the 640x360 deck coordinates into the UI canvas without scaling physics.
        float scale = GetViewportRect().Size.Y / 360f;
        DrawSetTransform(Vector2.Zero, 0, Vector2.One * scale);
        void Label(int x,int y,int w,string text,string color,int size = 10) =>
            DrawString(ThemeDB.FallbackFont,new(x,y),text,HorizontalAlignment.Center,w,size,new Color(color));
        DrawRect(new Rect2(0,0,640,24),new Color("0a1120"));
        DrawRect(new Rect2(0,307,640,53),new Color("0a1120"));
        Label(0,17,164,_state.ExpeditionReady ? "Cargo ready at hangar" : "RUST GRIND GALAXY","68e8ff");
        Label(164,17,296,_title,"ffdb91");
        Label(460,17,180,_stock,"cedeec");
        string K(int i) => _state.Settings.NameOf(i);
        Label(0,328,640,Nearby is Station s ? $"[{K(9)}]   {Names[(int)s]}    /    {Actions[(int)s]}" : "Approach a station","ffda92",11);
        var d = _state.Data;
        string tip = $"{K(0)} / {K(1)}  Ride      {K(10)}  Inventory      {K(11)}  Stats      Esc  Menu";
        if (d.CampaignVersion > 0 && d.CompletedMissionCount == 0)
            tip = $"Ride with {K(0)} / {K(1)} to the Bridge. Press [{K(9)}] to plan your first flight.";
        else if (d.CampaignVersion > 0 && d.CompletedMissionCount == 1 && d.Inventory.Exists(g => g.Name == "Nose grab" && !d.TrickKeys.ContainsValue(g.Id)))
            tip = $"Open [{K(10)}] Inventory and equip Nose grab on a second key to alternate attacks.";
        Label(0,348,640,tip,"adc2db",9);
    }
}
