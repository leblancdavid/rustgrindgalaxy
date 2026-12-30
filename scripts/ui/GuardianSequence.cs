using Godot;
using static ArmorDetails;
using Crew = MinerModel.Crew;

// A single shot over the settled receipt. The transmission and the campaign
// log remain available after a skip, including on the last trip home.
internal partial class GuardianSequence : Control
{
    private static readonly string[] Titles =
        ["Flight recorder", "Two tugs down", "Tug Nine", "The last weld", "Ma’s plans", "Home on Rill"];
    private const float Duration = 8;
    private readonly Node3D _stage = new();
    private readonly PlaceholderModels _parts = new();
    private readonly MinerModel[] _crew = new MinerModel[3];
    private readonly Node3D[] _doors = new Node3D[2];
    private readonly Node3D[] _wrecks = new Node3D[2];
    private readonly Camera3D _camera = new() { Name = "StoryCamera", Projection = Camera3D.ProjectionType.Orthogonal,
        RotationDegrees = new(-8,0,0), Position = new(0,21,150) };
    private Node3D _ren, _lift;
    private GameSettings _settings;
    private Texture2D _sky, _planet, _shot;
    private int _sector;
    private float _age;
    private Color _accent;
    internal event System.Action Finished;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var state = GetNode<GameState>("/root/GameState");
        _settings = state.Settings;
        _sector = state.Data.Sector;
        _accent = new(Campaign.OrbitColors[_sector]);
        _sky = GameUi.Nebula;
        _planet = GameUi.PlanetTexture(this,_sector==1 ? new("81c496") : _accent,960);
        var view = GameUi.PortraitView(this,new(1920,640));
        view.AddChild(_stage);
        view.AddChild(_camera);
        _camera.Environment = new Godot.Environment {
            AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new("a2bde5"),
            AmbientLightEnergy = .55f };
        view.AddChild(new DirectionalLight3D { RotationDegrees = new(-38,-24,0),
            LightColor = new("ffdfbb"), LightEnergy = 1.85f });
        view.AddChild(new DirectionalLight3D { RotationDegrees = new(-15,143,0), LightColor = _accent, LightEnergy = 2.1f });
        _shot = view.GetTexture();
        if (_sector==1) Wrecks();
        else Interior(state);
        if (!_settings.ReducedMotion) view.RenderTargetUpdateMode = SubViewport.UpdateMode.Always;
        Pose(_settings.ReducedMotion ? 5 : 0);

        var caption = new Label { Name = "Transmission", Position = new(63,398), Size = new(834,87),
            Text = state.LastMissionResult.Transmission, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        caption.AddThemeFontOverride("font",GameUi.Body);
        caption.AddThemeFontSizeOverride("font_size",21);
        caption.AddThemeColorOverride("font_color",GameUi.Cream);
        AddChild(caption);
    }

    private void Wrecks()
    {
        for (int i=0;i<2;i++)
        {
            var ship = _wrecks[i] = GameUi.Wreck(_parts,ShipDeck.MiningShip());
            ship.Scale = Vector3.One*(i==0 ? 1.65f : 1.07f);
            _stage.AddChild(ship);
            _parts.Halo(ship,new("ff732c"),28,17).Position = new(-14,0,6);
            for (int j=0;j<9;j++)
                _parts.Hull(ship,new(-22-j*3,3*Mathf.Sin(j*1.4f),1),new(1+j%4,1,2),j%3==0 ? Brass : Iron,j*.71f);
        }
    }

    private void Interior(GameState state)
    {
        // Set the actors behind a foreground rail. All the machinery is visual.
        _parts.Box(_stage,new(0,-33,0),new(290,5,74),Iron,finish:FinishMap.Grate);
        using var frame = new ArmorDetails();
        for (int s=-1;s<=1;s+=2)
        {
            frame.Bar(Carbon,-32,new(s*90,-34),new(s*90,52),14,12);
            frame.Bar(Iron,-25,new(s*90,-34),new(s*90,52),9,4);
            frame.Bar(Brass,-22,new(s*89,-34),new(s*89,52),1);
            frame.Bar(Iron,-29,new(s*61,51),new(s*89,23),8,7);
            frame.Bar(Iron,-29,new(s*63,-34),new(s*89,-8),8,7);
            for (int i=0;i<5;i++) frame.Hinge(new(s*90,i*17-28),-22,2.6f);
            _parts.Cowl(_stage,new(s*102,0,-23),new(14,118,13),_sector==3 ? Brass : Iron,finish:FinishMap.Radiator);
            _parts.Halo(_stage,_accent,55,105).Position = new(s*87,0,-20);
        }
        frame.Bar(Iron,-29,new(-98,43),new(98,43),8,8);
        frame.Bar(Carbon,29,new(-137,-31),new(137,-31),8,6);
        for (int i=-6;i<=6;i++) frame.Grille(Iron,33,6,new(i*21,-31),17,5);
        _parts.Fit(_stage,frame.Bake());

        void Miner(Crew who,float x,float yaw)
        {
            var miner = _crew[(int)who] = new MinerModel(_stage,_parts,who);
            miner.Frame.Position = new(x,-30+27*miner.Frame.Scale.Y,0);
            miner.Frame.Rotation = Vector3.Up*yaw;
        }
        if (_sector!=0)
        {
            _ren = new Node3D { Position = new(_sector==5 ? -23 : -32,0,2), RotationDegrees = new(0,-32,0) };
            _stage.AddChild(_ren);
            var ren = RiderModel.Display(_ren,_parts,state.Loadout());
            ren.ColorsFor(state.Data.Style);
            ren.ReflectSky(_accent);
            if (_sector==2) ren.PhotoPose()(1);
        }
        switch (_sector)
        {
            case 0:
                Miner(Crew.Pa,-46,.28f);
                Miner(Crew.Iva,0,0);
                Miner(Crew.Ma,46,-.28f);
                for (int i=0;i<2;i++)
                {
                    var door = _doors[i] = new Node3D();
                    _stage.AddChild(door);
                    for (int j=-2;j<=2;j++)
                        _parts.Hull(door,new(j*23,0,20),new(3,98,4),Iron);
                    _parts.Hull(door,new(0,-17,21),new(112,5,5),Brass);
                }
                break;
            case 2:
                Miner(Crew.Iva,29,-.42f);
                // A cut tow cable still hangs from the open hatch.
                for (int i=0;i<8;i++)
                    _parts.Cowl(_stage,new(64+i,39-i*5,-7),new(5,6,5),i%3==0 ? Brass : Carbon,-.2f);
                _parts.Hull(_stage,new(72,-2,-7),new(8,8,8),Brass,.75f);
                break;
            case 3:
                Miner(Crew.Pa,20,-.58f);
                _parts.Cowl(_stage,new(62,-21,4),new(27,18,21),Brass,finish:FinishMap.Bulkhead);
                _parts.Hull(_stage,new(62,-11,4),new(30,3,23),Iron);
                for (int i=0;i<3;i++)
                    _parts.Hull(_stage,new(56+i*7,-8,4),new(3,3,3),Alloy,i);
                break;
            case 4:
                Miner(Crew.Pa,-69,.58f);
                LiftPlan();
                break;
            case 5:
                Miner(Crew.Iva,-62,.42f);
                Miner(Crew.Pa,63,-.45f);
                Miner(Crew.Ma,21,-.28f);
                _parts.Cowl(_stage,new(0,-15,22),new(166,5,20),new("9d5434"),profile:PlaceholderModels.Casting);
                for (int s=-1;s<=1;s+=2)
                {
                    _parts.Hull(_stage,new(s*74,-24,22),new(6,14,12),Brass);
                    _parts.Hull(_stage,new(s*74,-29,22),new(11,3,16),Iron);
                    _parts.Hull(_stage,new(s*48,42,-10),new(1,24,1),Carbon);
                    _parts.Cowl(_stage,new(s*48,30,-10),new(14,6,11),Brass);
                    _parts.Cowl(_stage,new(s*48,27,-10),new(9,3,7),new("ffb43c"));
                    _parts.Halo(_stage,new("ffa747"),39,33).Position = new(s*48,26,-5);
                }
                for (int i=0;i<4;i++)
                {
                    float x = i*41-61.5f;
                    _parts.Hull(_stage,new(x,-11,21),new(12,4,9),Iron);
                    _parts.Hull(_stage,new(x,-10,26),new(6,1.6f,1),new("33eeff"));
                    _parts.Hull(_stage,new(x,-9,14),new(2,2,13),Carbon);
                }
                break;
        }
    }

    private void LiftPlan()
    {
        _parts.Cowl(_stage,new(38,1,0),new(70,62,5),new("0c2539"),profile:PlaceholderModels.Casting);
        Color line = new("33eeff");
        for (int s=-1;s<=1;s+=2)
        {
            _parts.Box(_stage,new(38+s*14,0,3),new(1,52,1),line);
            for (int i=-3;i<=3;i++)
                _parts.Box(_stage,new(38+s*20,i*7,3),new(8,1,1),line);
        }
        _lift = new Node3D();
        _stage.AddChild(_lift);
        for (int s=-1;s<=1;s+=2)
            _parts.Box(_lift,new(0,s*7,0),new(23,1,1),line);
        for (int i=-2;i<=2;i++) _parts.Box(_lift,new(i*5,0,0),new(1,14,1),line);
        _parts.Box(_lift,new(0,-10,0),new(5,3,1),new("ffb43c"));
        _parts.Halo(_lift,line,38,38);
    }

    private void Pose(float time)
    {
        float ease = Mathf.SmoothStep(0,Duration,time);
        _camera.Size = Mathf.Lerp(89,74,ease);
        if (_ren!=null) _ren.Position = new(_sector==5 ? -23 : -32+(_sector==4 ? 0 : 10*ease),Mathf.Sin(time*2),2);
        for (int i=0;i<3;i++)
            if (_crew[i] is { } miner)
            {
                float greet = _sector==2 ? Mathf.SmoothStep(.3f,1.4f,time)*(1-Mathf.SmoothStep(3,4,time)) : 0;
                miner.Pose(time+i,.2f*Mathf.Sin(time*.9f+i),greet);
            }
        if (_lift!=null) _lift.Position = new(38,-14+32*ease,5);
        for (int i=0;i<2;i++)
        {
            if (_doors[i]!=null) _doors[i].Position = Vector3.Right*((2*i-1)*(56+44*(1-Mathf.SmoothStep(.6f,4,time))));
            if (_wrecks[i]==null) continue;
            _wrecks[i].Position = new(-51+i*100+time*1.7f,15-25*i-time*1.8f,-15*i);
            _wrecks[i].Rotation = new(.15f,.32f,(i==0 ? -.4f : .17f)+time*.037f);
        }
    }

    public override void _Process(double delta)
    {
        _age += (float)delta;
        if (_age>=Duration) { Close(); return; }
        if (!_settings.ReducedMotion) Pose(_age);
        QueueRedraw();
    }

    public override void _Input(InputEvent e)
    {
        if (!e.IsActionPressed("ui_accept") && !e.IsActionPressed("ui_cancel") &&
            e is not InputEventMouseButton { Pressed:true, ButtonIndex:MouseButton.Left }) return;
        GetViewport().SetInputAsHandled();
        Close();
    }

    private void Close()
    {
        ProcessMode = ProcessModeEnum.Disabled;
        Hide();
        Finished?.Invoke();
        QueueFree();
    }

    public override void _Draw()
    {
        DrawRect(new(0,0,960,540),GameUi.Ink);
        DrawTextureRect(_sky,new(0,54,960,320),false,new Color("9789b0"));
        DrawTextureRect(_planet,new(350,-57,680,510),false);
        DrawRect(new(0,54,960,320),new Color(GameUi.Ink,.31f));
        DrawTextureRect(_shot,new(0,54,960,320),false);
        DrawRect(new(0,0,960,54),GameUi.Ink);
        DrawRect(new(0,374,960,166),GameUi.Ink);
        GameUi.Stripes(this,new(28,33),3,_accent);
        DrawString(GameUi.Italic,new(66,36),Titles[_sector].ToUpperInvariant(),fontSize:23,modulate:GameUi.Cream);
        DrawString(GameUi.Italic,new(0,35),$"{_sector+1:00}   /   {Campaign.Sectors[_sector].ToUpperInvariant()}",
            HorizontalAlignment.Right,895,16,_accent);
        DrawRect(new(0,374,960,3),new("324360"));
        DrawRect(new(0,374,960*_age/Duration,3),_accent);
        DrawString(GameUi.Italic,new(0,510),$"[{_settings.AcceptHint}]   Results      [{_settings.BackHint}]   Skip",
            HorizontalAlignment.Right,896,16,GameUi.Amber);
    }
}
