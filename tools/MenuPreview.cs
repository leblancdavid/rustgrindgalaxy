using Godot;
using System;

// The alternate looks stay in tools/ so release builds use Overdrive directly.
internal partial class MenuPreview : OverdriveMenu
{
    private enum Look { Overdrive, Orbit, Ticket, Original }
    private static Look _look;
    private static readonly Color Ink = new("142335");
    private Texture2D? _planet;

    internal static void Next() => _look = _look == Look.Original ? Look.Overdrive : _look + 1;
    internal override bool Framed => _look == Look.Original;
    internal override bool PausePortrait => _look == Look.Ticket;
    internal override float PauseShade => _look == Look.Ticket ? .76f : base.PauseShade;
    internal override Color MessageInk => _look == Look.Ticket ? Ink : base.MessageInk;
    internal override Vector2 ListOrigin => _look switch
    {
        Look.Orbit => new(514,159), Look.Ticket => new(486,126), _ => base.ListOrigin
    };
    internal override Vector2 RadioOrigin => _look switch
    {
        Look.Orbit => new(38,412), Look.Ticket => new(79,359),
        Look.Original => new(20,455), _ => base.RadioOrigin
    };

    internal override void SetPage(string heading, bool pause, bool back, Texture2D? rider)
    {
        base.SetPage(heading,pause,back,rider);
        if (_look == Look.Orbit && !pause) _planet ??= GameUi.PlanetTexture(this,new("5cdeff"),1024);
    }

    public override void _Draw()
    {
        if (_look == Look.Overdrive) { base._Draw(); return; }
        bool orbit = _look == Look.Orbit;
        if (orbit) Chart(); else Pass();
        bool pauseMenu = Heading == "PAUSED";
        Hints(pauseMenu ? 524 : orbit ? 503 : 460,orbit || pauseMenu ? GameUi.Paper : Ink);
        float x = orbit || pauseMenu ? 38 : 752;
        DrawRect(new(x,492,169,26),new Color(Night,.9f));
        Type(this,orbit ? "F6    /    B   ORBIT" : "F6    /    C   TICKET",x,510,13,new("c8dcea"),169,HorizontalAlignment.Center);
    }

    private void Chart()
    {
        if (!Paused)
        {
            var center = new Vector2(182,216);
            for (int i=0;i<3;i++)
                DrawArc(center,162+51*i,0,Mathf.Tau,192,new Color(Ice,.31f),.9f,true);
            for (int i=0;i<120;i++)
            {
                var normal = Vector2.FromAngle(i*Mathf.Tau/120);
                DrawLine(center+normal*213,center+normal*(i%5==0 ? 224 : 217),new Color(Ice,.54f),1,true);
            }
            foreach (float angle in new[] { -2.1f,-.64f,.2f,2.8f })
            {
                var point = center+Vector2.FromAngle(angle)*213;
                DrawCircle(point,8,new Color(Ice,.2f));
                DrawCircle(point,3,Ice);
            }
            DrawTextureRect(_planet,new(-114,-6,592,444),false);
            Rail(new(-6,482),new(545,355));
            DrawTextureRect(Rider,new(111,132,316,316),false);
        }
        DrawPolygon([new(364,0),new(545,0),new(545,540),new(364,540)],
            [new(Night,0),new(Night,.94f),new(Night,.94f),new(Night,0)]);
        DrawRect(new(545,0,415,540),new Color(Night,.94f));
        if (!HasBack)
        {
            Type(this,"RUST GRIND",510,102,64,Colors.White,402,HorizontalAlignment.Center);
            Type(this,"G  A  L  A  X  Y",516,144,31,Ice,390,HorizontalAlignment.Center);
            foreach (int x in new[]{521,843})
            {
                DrawLine(new(x,133),new(x+56,133),Ice,1);
                DrawColoredPolygon([new(x+23,133),new(x+28,128),new(x+33,133),new(x+28,138)],Ice);
            }
        }
        else
        {
            Type(this,"R U S T   G R I N D    /    G A L A X Y",514,81,15,Ice);
            Type(this,Heading,512,142,52,Colors.White,394);
        }
    }

    private void Pass()
    {
        DrawRect(new(55,51,854,440),new Color(Night,.72f));
        DrawRect(new(442,41,470,438),Paper);
        DrawRect(new(48,41,394,438),Orange);
        for (int i=0;i<24;i++)
            for (int j=0;j<32-i;j++)
                DrawCircle(new(52+i*7,426-j*7),2.2f-(i+j)*.06f,new Color(Ink,.38f));
        DrawDashedLine(new(443,48),new(443,475),Ink,1.5f,6);
        foreach (int y in new[]{41,479}) DrawCircle(new(443,y),15,Night,true,-1,true);
        for (int i=0;i<15;i++) DrawCircle(new(912,64+i*28),4,Night,true,-1,true);
        DrawCircle(new(235,290),151,Paper,true,-1,true);
        for (int i=0;i<8;i++)
            DrawLine(new(48,319+i*8),new(442,228+i*8),Ink,4,true);
        DrawRect(new(48,431,394,48),Ink);
        GameUi.Stripes(this,new(64,461),8,Orange);
        Type(this,"RILL MINER",173,461,17,Paper);
        GameUi.Stripes(this,new(351,461),8,Orange);
        DrawTextureRect(Rider,new(72,118,336,336),false,new Color(Ink,.94f));
        DrawTextureRect(Rider,new(72,111,336,336),false);
        DrawSetTransformMatrix(new(new(1,0),new(-.16f,1),new(0,0)));
        Type(this,"RUST GRIND",97,100,53,Ink,330,HorizontalAlignment.Center);
        Type(this,"G  A  L  A  X  Y",102,132,26,Paper,330,HorizontalAlignment.Center);
        DrawSetTransformMatrix(Transform2D.Identity);
        Type(this,Heading,485,110,34,Ink,285);
        var rng = new Random(432);
        for (int x=787;x<873;x+=rng.Next(3,8))
            DrawRect(new(x,85,rng.Next(1,4),26),Ink);
        DrawLine(new(486,122),new(876,122),Ink,2);
    }

    internal override void DrawAction(Control c, MenuAction row)
    {
        if (_look == Look.Overdrive) { base.DrawAction(c,row); return; }
        float w = c.Size.X, h = c.Size.Y, mid = h/2;
        var button = row.Button;
        bool focus = button.HasFocus(), hover = !button.Disabled && button.IsHovered();
        var tint = row.Caution ? new Color("ff907d") : GameUi.Paper;
        float x = 47;
        if (_look == Look.Orbit)
        {
            if (focus || hover)
                c.DrawPolygon([new(0,0),new(w,0),new(w,h),new(0,h)],
                    [new(Ice,focus ? .25f : .12f),new(Ice,.03f),new(Ice,.03f),new(Ice,focus ? .25f : .12f)]);
            c.DrawLine(new(16,-4),new(16,h+4),new Color(Ice,.42f),1);
            c.DrawLine(new(40,h),new(w,h),focus ? Ice : new Color("2c4357"),1);
            var p = new Vector2(16,mid);
            c.DrawCircle(p,7,Night);
            c.DrawCircle(p,6,focus ? Ice : new("80a2b9"),focus,focus ? -1 : 1.5f,true);
            if (focus) c.DrawCircle(p,10,Ice,false,1,true);
            if (focus && !row.Caution) tint = Ice;
            x = 40;
        }
        else
        {
            tint = focus ? Paper : row.Caution ? new("a42813") : Ink;
            if (focus || hover) c.DrawRect(new(0,0,w,h),focus ? Ink : new("efdcbb"));
            if (focus) c.DrawRect(new(0,0,6,h),row.Caution ? new("ff907d") : Orange);
            else c.DrawDashedLine(new(0,h+2),new(w,h+2),new Color(Ink,.38f),1,4);
            if (row.Detail != null || row.Caption == "Back")
                Icon(c,new(24,mid),row.Detail == "Empty" ? "New game" : row.Caption,row.Caution,tint);
            else Type(c,row.Number.ToString("00"),14,mid+5,14,focus ? Gold : tint);
        }
        if (button.Disabled) tint = _look == Look.Ticket ? new("6d6a62") : new("91a3ba");
        if (button.ButtonPressed) x += 3;
        Type(c,row.Caption,x,mid+(row.Detail == null ? 7 : -3),20,tint,w-x-36);
        DrawNotes(c,row,x,tint);
    }
}
