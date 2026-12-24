using Godot;
using System;

internal partial class OpeningSequence : Control
{
    private Action _finish = null!;
    private int _shot;
    private float _age;
    private GameState _state = null!;
    private Texture2D _sky, _planet, _ship, _wreck, _carrier, _rider;
    private readonly Label _caption = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };

    internal static void Play(Node host, Action finish, Texture2D rider = null)
    {
        var layer = new CanvasLayer { Layer = 120, Name = "Prologue", ProcessMode = ProcessModeEnum.Always };
        host.ProcessMode = ProcessModeEnum.Disabled;
        host.AddChild(layer);
        layer.AddChild(new OpeningSequence { Name = "Signal", _finish = finish, _rider = rider });
    }

    public override void _Ready()
    {
        _state = GetNode<GameState>("/root/GameState");
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Theme = GameUi.Create();
        _sky = GameUi.Nebula;
        _planet = GameUi.PlanetTexture(this,new("86deff"),1152);
        _rider ??= RiderModel.Portrait(this,true);
        var models = new PlaceholderModels();
        var hull = new Node3D { Position = new(-3,-2,0) };
        using var parts = new ArmorDetails();
        ShipDeck.MiningShip(parts);
        var mesh = parts.Bake();
        models.Fit(hull,mesh);
        models.Box(hull,new(-20,0,1),new(2,8,9),new("33eeff"));
        models.Box(hull,new(8,4,6),new(7,1.5f,1),new("33eeff"));
        _ship = GameUi.Craft(this,hull,26);
        _wreck = GameUi.Craft(this,GameUi.Wreck(models,mesh),26,1024);
        var carrier = models.MobModel(MobRoster.Carrier);
        carrier.RotationDegrees = new(0,24,6);
        _carrier = GameUi.Craft(this,carrier,34);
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
        if (_shot == 3) _state.Sounds.Signal(this,false);
        else _state.Sounds.Play(_shot == 1 ? GameAudio.Cue.Alarm : GameAudio.Cue.Click);
    }

    private void Advance(bool skip)
    {
        if (!skip && _shot + 1 < CampaignStory.Opening.Length) { _shot++; ShowShot(); return; }
        ProcessMode = ProcessModeEnum.Disabled;
        _finish();
    }

    public override void _Input(InputEvent e)
    {
        if (!e.IsActionPressed("ui_cancel") && !e.IsActionPressed("ui_accept") &&
            e is not InputEventMouseButton { Pressed:true, ButtonIndex:MouseButton.Left }) return;
        GetViewport().SetInputAsHandled();
        Advance(e.IsActionPressed("ui_cancel"));
    }

    public override void _Process(double delta)
    {
        _age += (float)delta;
        if (_age >= 8) Advance(false);
        QueueRedraw();
    }

    private void Miner(Vector2 p, float scale, Color flame)
    {
        var nozzle = p+new Vector2(-67,6)*scale;
        var tail = nozzle+Vector2.Left*97*scale;
        DrawPolygon([nozzle+Vector2.Up*10*scale,tail,nozzle+Vector2.Down*10*scale],
            [new(flame,.64f),new(flame,0),new(flame,.64f)]);
        DrawLine(nozzle.Lerp(tail,.54f),nozzle,flame,3*scale,true);
        DrawTextureRect(_ship,new Rect2(p-new Vector2(78,39)*scale,new Vector2(156,78)*scale),false);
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
        Color ice = new("80f4f1"), amber = new("ffbc69"), night = new("090f1d");
        DrawRect(new Rect2(0,0,960,540),night);
        var tint = _shot == 1 ? new Color("ff7962") : Colors.White;
        DrawTextureRect(_sky,new(-12-t,0,1000,334),false,new Color(tint,.79f));
        for (int i=0;i<125;i++)
            DrawCircle(new(Mathf.PosMod(i*227-t*(2+i%7),960),i*i*17%302),i%3*.45f+.5f,ice.Darkened(i%5*.16f));
        switch (_shot)
        {
            case 0:
                DrawTextureRect(_planet,new(393-t*3,-44,650,487),false);
                Miner(new(423+t*9,79),.55f,ice);
                // Rotate the cover pose just enough to meet the horizontal ore rail.
                float x = 189+t*22;
                DrawSetTransformMatrix(canvas*new Transform2D(.223f,new(x,177)));
                DrawTextureRect(_rider,new(-118,-118,236,236),false);
                DrawSetTransformMatrix(canvas);
                for (int i=0;i<16;i++)
                {
                    float f = Mathf.PosMod(t*2.4f+i*.37f,1);
                    var spark = new Vector2(x-36-f*140,262-f*(1-f)*(19+i*5));
                    DrawLine(spark,spark+Vector2.Left*(4+i),new Color(amber,1-f),1.6f,true);
                }
                break;
            case 1:
                DrawTextureRect(_planet,new(-50-t*3,-119,486,365),false,tint);
                for (int i=0;i<7;i++)
                    Miner(new(86+i*84+t*13,72+i%3*65),.46f+.13f*(i%3),amber);
                DrawSetTransformMatrix(canvas*new Transform2D(new(-1,0),new(0,1),new(960,0)));
                DrawTextureRect(_carrier,new(136+t*12,4,177,89),false,new Color("db91a1"));
                DrawTextureRect(_carrier,new(-66+t*19,64,432,216),false);
                DrawSetTransformMatrix(canvas);
                break;
            case 2:
                DrawTextureRect(_planet,new(635-t*2,-48,317,238),false);
                for (int i=0;i<23;i++)
                {
                    var p = new Vector2(313-i*13-t*(2+i%6),163+69*Mathf.Sin(i*1.73f));
                    var dir = Vector2.FromAngle(i+t*.35f)*(6+i%5*2);
                    DrawLine(p,p+dir,i%3==0 ? amber : new("8c99ae"),2+i%4,true);
                }
                // Severed lines hang from the empty drive collar.
                for (int i=0;i<3;i++)
                {
                    var socket = new Vector2(298+t*3,143+i*26);
                    var end = socket+new Vector2(-52-i*13,17*Mathf.Sin(t+i*2)+i*10);
                    Vector2[] cable = [socket,socket+new Vector2(-29,-5+i*6),end+new Vector2(13,7),end];
                    DrawPolyline(cable,night,5,true);
                    DrawPolyline(cable,new("647891"),2,true);
                    DrawLine(end,end+new Vector2(-6,-2),amber,2,true);
                }
                DrawTextureRect(_wreck,new(259+t*3,45,422,211),false,new Color("a3b8d8"));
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
            float x = Mathf.PosMod(i*63-t*79,1071)-70;
            DrawLine(new(x,265),new(x-35,340),new Color("23364b"),11,true);
            DrawRect(new Rect2(x-6,270,12,14),new Color("435978"));
            DrawCircle(new(x,277),3,night);
            DrawLine(new(x+13,276),new(x+44,276),ice,2);
        }
        DrawLine(new(0,264),new(960,264),new Color(amber,.2f),12);
        DrawLine(new(0,264),new(960,264),amber,4);
        DrawLine(new(0,287),new(960,287),new Color("445972"),5);
        DrawRect(new Rect2(0,310,960,230),night);
        void Text(string s,int x,int y,Color c) => DrawString(ThemeDB.FallbackFont,new(x,y),s,HorizontalAlignment.Left,-1,15,c);
        Text("REN   /   RUST BELT",86,342,amber);
        Text($"0{_shot+1}   /   04",808,342,amber);
        Text(GameSettings.UsingPad ? "A   Next       Start   Skip" : "Enter   Next       Esc   Skip",86,501,ice);
        for (int i=0;i<4;i++)
        {
            float x = 86+i*199;
            DrawRect(new Rect2(x,464,191,2),new Color("34475a"));
            DrawRect(new Rect2(x,464,191*Mathf.Clamp(_shot-i+_age/8,0,1),2),ice);
        }
    }
}
