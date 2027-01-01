using Godot;

internal partial class OpeningSequence : Control
{
    private static readonly string[] Locations = ["RILL   /   SHAFT NINE", "EARLIER   /   END OF SHIFT", "SHAFT NINE   /   FIRST HOVER", "RILL   /   THE LOADING LINE"];
    private int _shot;
    private float _age;
    private GameState _state = null!;
    private Texture2D _sky, _planet, _ship, _carrier, _warship, _rider, _miner, _board;
    private readonly Label _caption = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };

    internal static void EnterCampaign(Node host, GameState state)
    {
        var tree = host.GetTree();
        if (state.Data.ProloguePending)
        {
            state.StartPrologue();
            if (tree.ChangeSceneToFile("res://scenes/world/World.tscn") == Error.Ok) return;
            state.EndPractice();
            GD.PushError("Could not load the mine ride.");
        }
        tree.ChangeSceneToFile("res://scenes/game/MissionTerminal.tscn");
    }

    internal static void Play(Node host, Texture2D rider = null)
    {
        var layer = new CanvasLayer { Layer = 120, Name = "Prologue", ProcessMode = ProcessModeEnum.Always };
        host.ProcessMode = ProcessModeEnum.Disabled;
        host.AddChild(layer);
        layer.AddChild(new OpeningSequence { Name = "Signal", _rider = rider });
    }

    public override void _Ready()
    {
        _state = GetNode<GameState>("/root/GameState");
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Theme = GameUi.Create();
        _sky = GameUi.Nebula;
        _planet = GameUi.PlanetTexture(this,new("86deff"),1152);
        _rider ??= RiderModel.Portrait(this,true);
        _miner = RiderModel.MinePortrait(this,false);
        _board = RiderModel.MinePortrait(this,true);
        var models = new PlaceholderModels();
        _ship = GameUi.MinerPortrait(this,models);
        _warship = GameUi.WarshipPortrait(this,models,Faction.IronVow);
        var carrier = models.MobModel(MobRoster.Carrier,Faction.IronVow.Paint);
        carrier.RotationDegrees = new(6,26,6);
        // Leave room above the banked wingtip and below the drop tubes.
        carrier.Position = new(0,-2.5f,0);
        _carrier = GameUi.ShipPortrait(this,carrier,44);
        AddChild(_caption);
        _caption.AddThemeFontSizeOverride("font_size",21);
        _caption.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _caption.AnchorLeft = .09f;
        _caption.AnchorRight = .91f;
        _caption.AnchorTop = .67f;
        _caption.AnchorBottom = .9f;
        ShowShot();
    }

    private void ShowShot()
    {
        _age = 0;
        _caption.Text = CampaignStory.Opening[_shot];
        _state.Sounds.Opening(this, _shot);
    }

    private void Advance(bool skip, bool ride = false)
    {
        if (!skip && !ride && _shot + 1 < CampaignStory.Opening.Length) { _shot++; ShowShot(); return; }
        if (skip && !_state.FinishPrologue())
        {
            _caption.Text = "Couldn’t save. Check disk space and try skipping again, or ride from Shaft Nine.";
            _age = 0;
            return;
        }
        ProcessMode = ProcessModeEnum.Disabled;
        EnterCampaign(this,_state);
    }

    public override void _Input(InputEvent e)
    {
        bool skip = e.IsActionPressed("ui_cancel");
        bool ride = !skip && e.IsActionPressed("interact") && !e.IsActionPressed("ui_accept");
        if (!ride && !skip && !e.IsActionPressed("ui_accept") &&
            e is not InputEventMouseButton { Pressed:true, ButtonIndex:MouseButton.Left }) return;
        GetViewport().SetInputAsHandled();
        Advance(skip,ride);
    }

    public override void _Process(double delta)
    {
        _age += (float)delta;
        if (_age >= 8) Advance(false);
        QueueRedraw();
    }

    private void Tug(Vector2 p, float scale, Color flame)
    {
        for (int side=-1;side<=1;side+=2)
        {
            var nozzle = p+new Vector2(-66-side*3,6+side*3)*scale;
            for (int i=1;i<=3;i++)
            {
                var tail = nozzle+Vector2.Left*((19+i*15)*scale);
                var edge = Vector2.Up*((2+i*2)*scale);
                var hot = new Color(flame.Lerp(Colors.White,.61f/i),.74f/i);
                DrawPolygon([nozzle-edge,tail-edge*.25f,tail+edge*.25f,nozzle+edge],
                    [hot,new(flame,0),new(flame,0),hot]);
            }
        }
        DrawTextureRect(_ship,new Rect2(p-new Vector2(78,39)*scale,new Vector2(156,78)*scale),false);
    }

    private void Shaft(float t)
    {
        // The broken hoist hangs over the same track in both views of the mine.
        var ink = GameUi.Ink;
        var steel = new Color("344361");
        DrawTextureRect(_planet,new(410-t*2,-168,630,472),false,new Color("a2accf"));
        DrawRect(new(0,0,960,264),new Color(ink,.43f));
        for (int i=0;i<17;i++)
        {
            float x = i*63-30;
            float h = 46+Mathf.PosMod(i*81,55);
            DrawColoredPolygon([new(x-53,265),new(x,265-h),new(x+33,283-h),new(x+65,265)],new("19263c"));
        }
        for (int i=0;i<3;i++)
        {
            float x = 93+i*335;
            DrawLine(new(x-164,262),new(x+29,9),ink,20,true);
            DrawLine(new(x,0),new(x,265),ink,32);
            DrawLine(new(x+13,0),new(x+13,265),steel,4);
            DrawLine(new(x-11,0),new(x-11,265),steel.Darkened(.5f),3);
            for (int j=0;j<5;j++)
            {
                float y = 41+j*46;
                DrawLine(new(x-9,y),new(x+11,y+27),steel.Darkened(.24f),4,true);
                DrawLine(new(x+11,y+27),new(x-10,y+46),steel,3,true);
                GameUi.Slab(this,new(x-15,y+24,29,5),new("a86233"));
                DrawCircle(new(x+8,y+26),1.8f,ink);
            }
        }
        DrawLine(new(0,4),new(880,38),ink,42,true);
        DrawLine(new(0,23),new(873,57),steel,4,true);
        for (int i=0;i<12;i++)
        {
            float y = 11+i*2.79f;
            DrawLine(new(i*72,y),new(i*72+59,y+2),steel,3,true);
            DrawLine(new(i*72+61,y-8),new(i*72+67,y+8),steel,5,true);
        }
        if (_shot == 1) return;
        for (int i=0;i<3;i++)
        {
            var socket = new Vector2(590+i*27,30);
            var end = socket+new Vector2(13*Mathf.Sin(t+i),79+i*17);
            Vector2[] cable = [socket, socket+new Vector2(-7,39),end+new Vector2(-8,-14),end];
            DrawPolyline(cable,ink,7,true);
            DrawPolyline(cable,new("617899"),2,true);
            DrawLine(end,end+new Vector2(2,7),GameUi.Amber,3,true);
        }
        for (int i=0;i<44;i++)
        {
            float f = Mathf.PosMod(i*.41f+t*.26f,1);
            var dust = new Vector2(617+Mathf.Sin(i*12)*f*280,124+f*149);
            DrawLine(dust,dust+new Vector2(1,3+i%4),new Color(GameUi.Amber,(1-f)*.8f),2,true);
        }
    }

    private void Sleeve(float x,float y,float radius,float height,Color tint)
    {
        var shine = tint.Lightened(.25f);
        GameUi.Wash(this,new(x-radius,y,radius*.7f,height),tint.Darkened(.47f),shine);
        GameUi.Wash(this,new(x-radius*.3f,y,radius*1.3f,height),shine,tint.Darkened(.68f));
        DrawLine(new(x-radius*.3f,y),new(x-radius*.3f,y+height),new Color(Colors.White,.32f));
    }

    // The copper windings on the miner's actuators reappear under the deck.
    private void Coil(float x, float y, Color glow)
    {
        Sleeve(x,y-12,9,24,new("253142"));
        Sleeve(x,y-13,10,3,ArmorDetails.Iron);
        Sleeve(x,y+10,10,3,ArmorDetails.Iron);
        for (int i=-2;i<=2;i++)
        {
            float h = y+i*3.7f;
            DrawLine(new(x-8,h+1),new(x+8,h-1),glow.Darkened(.52f),3,true);
            DrawLine(new(x-6,h+.7f),new(x+5,h-.65f),glow,2,true);
            DrawLine(new(x-4,h+.3f),new(x-1,h),glow.Lightened(.72f),1.4f,true);
        }
    }

    private void RockDrill(float t)
    {
        float y = 208+1.4f*Mathf.Sin(t*31);
        var ink = GameUi.Ink;
        var steel = ArmorDetails.Iron;
        DrawLine(new(251,y),new(297,y),ink,8);
        DrawLine(new(251,y-2),new(297,y-2),ArmorDetails.Alloy,2);
        Sleeve(278,y+23,4,34,steel);
        for (int i=0;i<4;i++)
        {
            float h = y+39+i*4;
            DrawLine(new(273,h),new(283,h-3),ArmorDetails.Alloy,2,true);
        }
        Sleeve(278,y+26,7,10,ArmorDetails.Carbon);
        Sleeve(278,y+29,8,3,ArmorDetails.Brass);
        Sleeve(278,y-8,11,36,steel);
        Sleeve(278,y-5,13,29,new("db6d23"));
        Sleeve(278,y+21,13,4,ink);
        GameUi.Faceplate(this,new(269,y,17,16),3,ink);
        for (int i=0;i<3;i++) DrawLine(new(272,y+5+i*4),new(283,y+3+i*4),steel,2,true);
        DrawLine(new(288,y-2),new(288,y+12),GameUi.Amber,1.5f);
    }

    private void Shift(float t)
    {
        float drop = Mathf.SmoothStep(1,2.2f,t);
        var steel = new Color("62758c");
        var left = new Vector2(157,86);
        var right = new Vector2(354-4*drop,86+38*drop);
        foreach (int x in new[]{157,354})
        {
            DrawLine(new(x,19),new(x,59),GameUi.Ink,11);
            DrawLine(new(x,21),new(x,59),steel,6);
            DrawLine(new(x-2,21),new(x-2,59),new("abc0c6"),1);
            DrawRect(new(x-7,47,14,9),GameUi.Rust);
            for (int s=-1;s<=1;s+=2)
                DrawLine(new(x+s*2,58),new(x+s*2,x==157 ? 84 : 77),steel,2);
        }
        DrawLine(right,new(354+9*drop,77+32*drop),steel,5,true);
        LiftBeam(left,right,steel);
        foreach (int x in new[] { 211,239 })
        {
            Sleeve(x,209,6,48,ArmorDetails.Alloy);
            Coil(x,240,GameUi.Amber);
            GameUi.Faceplate(this,new(x-11,252,27,12),3,ArmorDetails.Carbon);
            GameUi.Faceplate(this,new(x-10,253,25,7),3,steel);
            DrawLine(new(x-6,254),new(x+12,254),ArmorDetails.Alloy,1.5f);
            DrawCircle(new(x-4,257),2.5f,GameUi.Ink,true,-1,true);
            DrawCircle(new(x-4,257),1,ArmorDetails.Brass,true,-1,true);
        }
        RockDrill(t);
        DrawTextureRect(_miner,new(146,110,158,158),false);
    }

    private void LiftBeam(Vector2 left, Vector2 right, Color steel)
    {
        var along = left.DirectionTo(right);
        var up = along.Orthogonal();
        DrawLine(left,right,GameUi.Ink,38,true);
        DrawLine(left,right,steel,24,true);
        DrawLine(left+up*13,right+up*13,ArmorDetails.Alloy,2,true);
        DrawLine(left,right,new("b97a38"),18,true);
        for (int i=0;i<10;i++)
        {
            var p = left.Lerp(right,(i+.5f)/10);
            var slash = up*9+along*5;
            DrawLine(p-slash,p+slash,GameUi.Ink,9,true);
            DrawLine(p+up*(i%5-4),p+up*(i%5-6)+along*(i%3+3),steel,1.6f,true);
        }
        DrawLine(left-up*16,right-up*16,GameUi.Amber,3,true);
        foreach (var pivot in new[]{left,right})
        {
            DrawCircle(pivot,18,GameUi.Ink,true,-1,true);
            DrawCircle(pivot,14,steel,true,-1,true);
            DrawCircle(pivot,11,GameUi.Ink,true,-1,true);
            DrawCircle(pivot,8,ArmorDetails.Brass,false,2,true);
            DrawCircle(pivot,5,steel,true,-1,true);
            DrawLine(pivot+new Vector2(-3,2),pivot+new Vector2(3,-2),GameUi.Ink,2,true);
            for (int i=0;i<6;i++)
                DrawCircle(pivot+Vector2.FromAngle(i*Mathf.Tau/6)*12.5f,1.2f,ArmorDetails.Alloy,true,-1,true);
        }
    }

    private void FallenLift(bool wake)
    {
        var steel = new Color("58677a");
        Vector2 left = new(146,180), right = new(416,248);
        Vector2[] piston = [right,new(471,189),new(454,105)];
        DrawPolyline(piston,GameUi.Ink,18,true);
        DrawPolyline(piston,steel,11,true);
        DrawPolyline(piston,ArmorDetails.Alloy,3,true);
        DrawLine(new(461,153),new(454,104),ArmorDetails.Iron,18,true);
        DrawLine(new(460,146),new(458,137),ArmorDetails.Brass,19,true);
        DrawLine(new(451,101),new(445,83),ArmorDetails.Alloy,4,true);
        DrawLine(new(458,100),new(461,87),GameUi.Rust,3,true);
        DrawLine(new(143,181),new(165,265),ArmorDetails.Carbon,22,true);
        LiftBeam(left,right,steel);
        if (!wake) return;
        foreach (int x in new[] { 212,241 })
        {
            Sleeve(x,214,6,46,ArmorDetails.Alloy);
            Coil(x,240,GameUi.Amber);
            GameUi.Faceplate(this,new(x-15,252,26,11),3,steel);
        }
    }

    private void FirstHover(Transform2D canvas, float t)
    {
        float lift = Mathf.SmoothStep(.45f,3,t);
        float bob = lift*4*Mathf.Sin(t*2);
        var board = new Vector2(526-98*lift,232-11*lift+bob);
        var rider = new Vector2(198+102*lift,67-83*lift+bob);
        DrawSetTransformMatrix(canvas*new Transform2D(.23f,board));
        var copper = GameUi.Amber.Lerp(GameUi.Cyan,lift);
        Coil(-61,28,copper);
        Coil(61,10,copper);
        DrawTextureRect(_board,new(-166,-166,332,332),false,new Color("596a88").Lerp(Colors.White,lift));
        DrawSetTransformMatrix(canvas);

        // As the two portraits converge, keep the rings between the jet and deck.
        float power = Mathf.SmoothStep(.71f,.98f,lift);
        if (power>0)
        {
            var jet = rider+new Vector2(124,182);
            var contact = board+new Vector2(2,-11);
            var light = GameUi.Cyan;
            DrawPolygon([jet+Vector2.Left*8,jet+Vector2.Right*8,contact+Vector2.Right*25,contact+Vector2.Left*25],
                [new(light,.28f*power),new(light,.28f*power),new(light,0),new(light,0)]);
            for (int i=0;i<3;i++)
            {
                var p = jet.Lerp(contact,.18f+.275f*i);
                DrawSetTransformMatrix(canvas*new Transform2D(new(1,.04f),new(0,.22f),p));
                float radius = (13+5*i)*power;
                DrawCircle(default,radius,new Color(light,.4f*power),false,3*power,true);
                DrawArc(default,radius,0,Mathf.Pi,32,new Color(light.Lightened(.54f),power),3*power,true);
            }
            DrawSetTransformMatrix(canvas);
        }
        DrawTextureRect(_miner,new Rect2(rider,new(242,242)),false);
    }

    private void Signal(float time, Color ice)
    {
        // The last shot traces the same two pairs of taps as the sound cue.
        float beat = 0;
        DrawLine(new(450,149),new(877,149),new Color(ice,.44f),1);
        foreach (float delay in GameAudio.KnockIntervals)
        {
            beat += delay;
            var p = new Vector2(495+beat*228,149);
            float strength = Mathf.SmoothStep(0,.11f,time-beat);
            for (int i=-5;i<=5;i++)
            {
                float height = 1+strength*58*Mathf.Exp(-.52f*Mathf.Abs(i))*(i%2==0 ? 1 : .58f);
                var center = p+Vector2.Right*(i*4);
                DrawLine(center+Vector2.Up*height,center+Vector2.Down*height,ice,2,true);
            }
            if (time < beat || time > beat+1 || _state.Settings.ReducedFlash) continue;
            DrawCircle(p,12+76*(time-beat),new Color(ice,.47f*(1+beat-time)),false,2,true);
        }
    }

    public override void _Draw()
    {
        var canvas = Transform2D.Identity.Scaled(Size/new Vector2(960,540));
        DrawSetTransformMatrix(canvas);
        float t = _state.Settings.ReducedMotion ? 3 : _age;
        Color ice = GameUi.Cyan, amber = GameUi.Amber, night = GameUi.Ink;
        DrawRect(new Rect2(0,0,960,540),night);
        var tint = _shot == 1 ? new Color("ff7962") : Colors.White;
        DrawTextureRect(_sky,new(-12-t,0,1000,334),false,new Color(tint,.79f));
        for (int i=0;i<125;i++)
            DrawCircle(new(Mathf.PosMod(i*227-t*(2+i%7),960),i*i*17%302),i%3*.45f+.5f,ice.Darkened(i%5*.16f));
        switch (_shot)
        {
            case 0:
                Shaft(t);
                float wake = Mathf.SmoothStep(0,2.2f,t);
                DrawSetTransformMatrix(canvas*new Transform2D(-.69f+.39f*wake,new(303,172)));
                DrawTextureRect(_miner,new(-148,-148,296,296),false);
                DrawSetTransformMatrix(canvas);
                FallenLift(true);
                DrawRect(new(0,0,960,265),new Color(night,.72f*(1-wake)));
                GameUi.Faceplate(this,new(546,174,256,64),10,new("171e30"),GameUi.Rust);
                DrawString(GameUi.Italic,new(574,199),"REN   /   MINING UNIT 09",fontSize:16,modulate:amber);
                DrawString(GameUi.Body,new(571,222),wake < .6f ? "Optics restarting…" : "Leg drives offline",fontSize:17,modulate:GameUi.Paper);
                break;
            case 1:
                Shaft(t);
                Tug(new(91+t*6,128-t*4),1.06f,ice);
                Shift(t);
                var hit = new Vector2(354,77);
                var muzzle = new Vector2(695-t*13,135);
                DrawLine(muzzle,hit,new Color(GameUi.Rust,.38f),15,true);
                DrawLine(muzzle,hit,amber,3,true);
                for (int i=0;i<32;i++)
                {
                    float f = Mathf.PosMod(i*.24f+t*.84f,1);
                    var p = hit+new Vector2((i-16)*f*12,f*f*182-f*(1-f)*(73+i%9*34));
                    DrawLine(p,p.Lerp(hit,.06f),new Color(amber,1-f),2+i%4,true);
                }
                DrawSetTransformMatrix(canvas*new Transform2D(new(-1,0),new(0,1),new(960,0)));
                DrawTextureRect(_warship,new(354+t*6,3,199,99.5f),false,new Color("d5b7b8"));
                DrawTextureRect(_carrier,new(-45+t*13,-4,504,252),false);
                DrawSetTransformMatrix(canvas);
                break;
            case 2:
                Shaft(t);
                FallenLift(false);
                FirstHover(canvas,t);
                break;
            case 3:
                DrawTextureRect(_planet,new(-192-t*4,-184,800,600),false,new Color("7295b2"));
                DrawRect(new Rect2(0,0,960,310),new Color(night,.4f));
                DrawTextureRect(_rider,new(-91+t*2,-10,525,525),false);
                Signal(t,ice);
                break;
        }
        DrawRect(new Rect2(0,265,960,45),new Color(night,.87f));
        for (int i=0;i<17;i++)
        {
            float x = i*63;
            DrawLine(new(x,265),new(x-35,340),new Color("23364b"),11,true);
            DrawRect(new Rect2(x-6,270,12,14),new Color("435978"));
            DrawCircle(new(x,277),3,night);
            DrawLine(new(x+13,276),new(x+44,276),ice,2);
        }
        DrawLine(new(0,264),new(960,264),new Color(amber,.2f),12);
        DrawLine(new(0,264),new(960,264),amber,4);
        DrawLine(new(0,287),new(960,287),new Color("445972"),5);
        DrawRect(new Rect2(0,310,960,230),night);
        void Text(string s,int x,int y,Color c) => DrawString(GameUi.Italic,new(x,y),s,HorizontalAlignment.Left,-1,15,c);
        GameUi.Stripes(this,new(86,342),3,GameUi.Rust);
        Text(Locations[_shot],120,342,amber);
        Text($"0{_shot+1}   /   04",808,342,amber);
        var settings = _state.Settings;
        string advance = _shot == CampaignStory.Opening.Length-1 ? "Ride" : "Next";
        if (advance == "Next" && settings.InteractHint != settings.AcceptHint && settings.InteractHint != settings.BackHint &&
            !(settings.Pad < 0 && settings.Keys[8] == Key.Space))
            advance += $"       [{settings.InteractHint}]   Ride now";
        Text($"[{settings.AcceptHint}]   {advance}       [{settings.BackHint}]   Skip to ship",86,501,ice);
        GameUi.Meter(this,new(86,462,788,5),4,_shot+_age/8,ice);
    }
}
