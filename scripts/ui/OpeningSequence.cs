using Godot;
using System;

internal partial class OpeningSequence : Control
{
    private Action _finish = null!;
    private int _shot;
    private float _age;
    private GameState _state = null!;
    private readonly Label _caption = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };

    internal static void Play(Node host, Action finish)
    {
        var layer = new CanvasLayer { Layer = 120, Name = "Prologue", ProcessMode = ProcessModeEnum.Always };
        host.ProcessMode = ProcessModeEnum.Disabled;
        host.AddChild(layer);
        layer.AddChild(new OpeningSequence { Name = "Signal", _finish = finish });
    }

    public override void _Ready()
    {
        _state = GetNode<GameState>("/root/GameState");
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Theme = GameUi.Create();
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

    public override void _Draw()
    {
        DrawSetTransform(Vector2.Zero,0,Size / new Vector2(960,540));
        float t = _state.Settings.ReducedMotion ? 3 : _age;
        Color ice = new("80f4f1"), amber = new("ffbc69"), night = new("090f1d");
        DrawRect(new Rect2(0,0,960,540),night);
        for (int i=0;i<125;i++)
            DrawCircle(new(Mathf.PosMod(i*227-t*(2+i%7),960),i*i*17%302),i%3*.45f+.5f,ice.Darkened(i%5*.16f));
        var planet = new Vector2(718-t*3,257);
        DrawCircle(planet,176,new Color(_shot == 1 ? "762d39" : "16405a"));
        DrawCircle(planet + new Vector2(25,16),169,new Color("111d31"));
        DrawArc(planet,180,Mathf.Pi,Mathf.Tau,64,_shot == 1 ? amber : ice,2,true);
        for (int i=0;i<(_shot == 1 ? 7 : 1);i++)
        {
            var p = new Vector2(180+i*103+t*17,145+i%3*33);
            DrawRect(new Rect2(p-new Vector2(35,0),new(38,4)),ice);
            DrawRect(new Rect2(p,new(84,19)),new Color("657e95"));
            DrawRect(new Rect2(p+new Vector2(41,-12),new(34,17)),amber);
            DrawRect(new Rect2(p+new Vector2(61,-8),new(14,5)),night);
            if (_shot >= 2)
                for (int j=0;j<2;j++) DrawArc(p,48+j*23+Mathf.PosMod(t*30,38),-.9f,.9f,32,ice,2,true);
        }
        for (int i=0;i<17;i++)
        {
            float x = Mathf.PosMod(i*63-t*79,1071)-70;
            DrawLine(new(x,265),new(x-35,340),new Color("23364b"),11);
        }
        DrawLine(new(0,264),new(960,264),amber,4);
        DrawLine(new(0,287),new(960,287),new Color("445972"),5);
        DrawRect(new Rect2(0,310,960,230),night);
        void Text(string s,int x,int y,Color c) => DrawString(ThemeDB.FallbackFont,new(x,y),s,HorizontalAlignment.Left,-1,15,c);
        Text($"REN   /   RUST BELT                                      0{_shot+1}   /   04",86,342,amber);
        Text(GameSettings.UsingPad ? "A   Next       Start   Skip" : "Enter   Next       Esc   Skip",86,501,ice);
        DrawRect(new Rect2(86,464,788*(_shot+_age/8)/4,2),ice);
    }
}
