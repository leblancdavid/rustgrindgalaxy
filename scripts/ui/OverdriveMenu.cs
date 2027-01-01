#nullable enable
using Godot;
using System;

internal enum MenuWarning { None, Replace, FailMission, Confirm }

// The native button owns focus, input and the accessible label. Its child paints the slanted face.
internal sealed record MenuAction(Button Button, string Caption, string? Detail, MenuWarning Warning, int Number)
{
    private readonly Control _art = new() { Name = "ActionArt", MouseFilter = Control.MouseFilterEnum.Ignore };
    internal bool Caution => Warning != MenuWarning.None;

    internal void Attach(OverdriveMenu display)
    {
        if (Detail != null) Button.Text = $"{Caption}     /     {Detail}";
        if (Warning == MenuWarning.FailMission) Button.Text += "   /   Fail mission";
        if (Warning == MenuWarning.Replace) Button.AccessibilityDescription = "Replaces this campaign after confirmation.";
        Button.AddChild(_art);
        _art.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _art.Draw += () => display.DrawAction(_art,this);
        Button.Draw += _art.QueueRedraw;
        SetFramed(display.Framed);
    }

    internal void SetFramed(bool framed)
    {
        Button.SelfModulate = framed ? Colors.White : Colors.Transparent;
        Button.ClipText = !framed;
        Button.CustomMinimumSize = new(0,framed ? 39 : Detail == null ? 44 : 60);
        _art.Visible = !framed;
        _art.QueueRedraw();
    }
}

// Title, pause and short action lists use the game's 960 x 540 logical viewport.
internal partial class OverdriveMenu : Control
{
    protected static readonly Color Night = GameUi.Ink, Paper = GameUi.Cream,
        Orange = GameUi.Rust, Gold = GameUi.Amber, Ice = GameUi.Cyan;
    protected string Heading { get; private set; } = "";
    protected bool Paused { get; private set; }
    protected bool HasBack { get; private set; }
    protected Texture2D? Rider { get; private set; }
    internal GameSettings Settings { private get; set; } = null!;
    internal virtual Vector2 ListOrigin => new(55,159);
    internal virtual Vector2 RadioOrigin => new(600,439);
    internal virtual Color MessageInk => new("d2e5f9");
    internal virtual float PauseShade => .36f;
    internal virtual bool PausePortrait => false;
    internal virtual bool Framed => false;

    internal virtual void SetPage(string heading, bool pause, bool back, Texture2D? rider)
    {
        Heading = heading;
        Paused = pause;
        HasBack = back;
        Rider = rider;
        AccessibilityName = heading;
        QueueRedraw();
    }

    public override void _Ready() => GameUi.FollowInput(this,Settings,QueueRedraw);

    private static int Fit(string word, int size, float width)
    {
        while (width > 0 && size > 13 && GameUi.Display.GetStringSize(word,fontSize:size).X > width) size--;
        return size;
    }

    protected static void Type(CanvasItem c, string word, float x, float y, int size, Color color,
        float width = -1, HorizontalAlignment align = HorizontalAlignment.Left) =>
        c.DrawString(GameUi.Display,new(x,y),word,align,width,Fit(word,size,width),color);

    protected void Hints(float y, Color ink)
    {
        float x = ListOrigin.X;
        void KeyHint(string key, string action, bool accept = false) =>
            x += GameUi.Prompt(this,new(x,y-14),key,action,ink,accept);
        KeyHint(Settings.Pad >= 0 ? "D-PAD" : "↑ ↓","Move");
        KeyHint(Settings.AcceptHint.ToUpperInvariant(),"Select",true);
        if (HasBack) KeyHint(Settings.BackHint.ToUpperInvariant(),Heading == "PAUSED" ? "Resume" : "Back");
    }

    public override void _Draw()
    {
        var edge = new Color("241538");
        DrawPolygon([Vector2.Zero,new(960,0),new(960,540),new(0,540)],
            [Night,new(edge,Paused ? .04f : .82f),new(Night,Paused ? .04f : 1),Night]);
        if (Paused)
        {
            DrawColoredPolygon([new(0,0),new(604,0),new(445,540),new(0,540)],new Color(Night,.87f));
            DrawLine(new(608,0),new(449,540),Orange,5,true);
        }
        else
        {
            // A striped sun and a fan of trails follow the actual pitch of Ren's board.
            MenuArt.Sunset(this,new(706,230),196,edge);
            var rng = new Random(72);
            for (int i=0;i<72;i++)
            {
                var end = new Vector2(rng.Next(485,990),rng.Next(-20,492));
                var tint = i%3 == 0 ? Orange : i%3 == 1 ? Gold : Ice;
                DrawLine(end-new Vector2(1,-.23f)*rng.Next(18,138),end,new Color(tint,rng.NextSingle()*.65f),1+i%3,true);
            }
            // Tuck the streamers behind the pitched hover coils. Each strand
            // narrows at the nozzle and fades out independently at the tail.
            var axis = new Vector2(1,-.23f);
            for (int i=0;i<11;i++)
            {
                float offset = i-5;
                var end = new Vector2(713,385)+axis*rng.Next(-21,21)+Vector2.Down*offset*2.7f;
                var jet = end-axis*rng.Next(31,63)+Vector2.Down*offset*.76f;
                var tail = jet-axis*rng.Next(147,245)+Vector2.Down*offset*2.1f;
                var streak = i%3 == 0 ? Ice : new("118ccd");
                var width = Vector2.Down*(i%3==0 ? 1.3f : 2.2f);
                DrawPolygon([tail,jet-width,end,jet+width],
                    [new(streak,0),new(streak,.82f),new(Ice,.04f),new(streak,.82f)]);
            }
            Rail(new(381,545),new(968,410));
            DrawTextureRect(Rider!,new(426,10,527,527),false);
        }
        DrawSetTransformMatrix(new(new(1,-.045f),new(-.21f,1),new(49,99)));
        void Stamp(string text, float y, int size, Color paint)
        {
            var p = new Vector2(0,y);
            size = Fit(text,size,405);
            DrawStringOutline(GameUi.Display,p,text,HorizontalAlignment.Center,405,size,7,Night);
            Type(this,text,0,y+5,size,new("aa3125"),405,HorizontalAlignment.Center);
            Type(this,text,0,y,size,paint,405,HorizontalAlignment.Center);
        }
        if (!HasBack)
        {
            Stamp("RUST GRIND",0,66,Paper);
            Stamp("G A L A X Y",53,51,Gold);
            for (int side=-1;side<=1;side+=2)
                for (int i=0;i<3;i++)
                    DrawLine(new(204+side*145,25+10*i),new(204+side*(203-i*11),25+10*i),Ice,6,true);
        }
        else
        {
            Type(this,"RUST GRIND   /   GALAXY",9,-27,16,Gold);
            Stamp(Heading,42,61,Paper);
        }
        DrawSetTransformMatrix(Transform2D.Identity);
        Hints(Heading == "PAUSED" ? 524 : 503,GameUi.Paper);
    }

    protected void Rail(Vector2 a, Vector2 b)
    {
        DrawLine(a+Vector2.Down*9,b+Vector2.Down*9,Night,18,true);
        DrawLine(a+Vector2.Down*6,b+Vector2.Down*6,new("637698"),3,true);
        for (int i=0;i<12;i++)
        {
            var point = a.Lerp(b,(i+.5f)/12)+Vector2.Down*10;
            DrawLine(point+new Vector2(3,-6),point+new Vector2(-3,6),new("39516a"),7,true);
            DrawCircle(point,1.3f,Gold);
        }
        DrawLine(a,b,new Color(Gold,.3f),14,true);
        DrawLine(a,b,Gold,5,true);
        DrawLine(a,b,Paper,2,true);
        var rng = new Random(12);
        for (int i=0;i<23;i++)
        {
            var point = a.Lerp(b,.36f+rng.NextSingle()*.16f);
            DrawLine(point,point+new Vector2(-rng.Next(6,50),rng.Next(-17,24)),Gold,1.4f,true);
        }
    }

    internal virtual void DrawAction(Control c, MenuAction row)
    {
        float w = c.Size.X, h = c.Size.Y, mid = h/2;
        var button = row.Button;
        bool focus = button.HasFocus(), hover = !button.Disabled && button.IsHovered();
        var warning = GameUi.Warning;
        var tint = focus ? Night : row.Caution ? warning : GameUi.Paper;
        var fill = focus ? (row.Caution ? warning : Gold) : new Color(hover ? "244663" : "161f35");
        if (button.Disabled) tint = new("91a3ba");
        if (focus)
        {
            GameUi.Faceplate(c,new(0,0,w,h),10,fill,Orange);
            c.DrawPolyline([new(-13,mid-6),new(-7,mid),new(-13,mid+6)],Gold,3,true);
        }
        else
        {
            GameUi.Wash(c,new(0,0,w,h),new Color(fill,hover ? .97f : .72f),new Color(fill,0));
            GameUi.Wash(c,new(14,h-1,w-28,1),new Color(Ice,.25f),new Color(Ice,0));
        }
        Icon(c,new(26,mid),row.Caption,row.Caution,button.Disabled || focus || row.Caution ? tint : Ice);
        float x = button.ButtonPressed ? 50 : 47;
        float baseline = mid+(row.Detail == null ? 7 : -3);
        c.DrawSetTransformMatrix(new(Vector2.Right,new(-.16f,1),new(x,baseline)));
        Type(c,row.Caption.ToUpperInvariant(),0,0,22,tint,w-x-36);
        c.DrawSetTransformMatrix(Transform2D.Identity);
        DrawNotes(c,row,x,tint);
    }

    protected static void DrawNotes(Control c, MenuAction row, float x, Color tint)
    {
        float w = c.Size.X, mid = c.Size.Y/2;
        if (row.Detail is string detail)
        {
            int size = GameUi.Body.GetStringSize(detail,fontSize:14).X > w-x-24 ? 12 : 14;
            c.DrawString(GameUi.Body,new(x,mid+17),detail,HorizontalAlignment.Left,w-x-24,size,tint);
            if (row.Warning == MenuWarning.Replace) Type(c,"REPLACE?",w-110,mid-4,13,tint);
        }
        if (row.Warning == MenuWarning.FailMission) Type(c,"FAIL MISSION",w-128,mid+5,13,tint);
        bool focus = row.Button.HasFocus();
        if (focus || (!row.Button.Disabled && row.Button.IsHovered()))
            c.DrawPolyline([new(w-28,mid-6),new(w-22,mid),new(w-28,mid+6)],tint,focus ? 3 : 1.5f,true);
    }

    protected static void Icon(Control c, Vector2 p, string label, bool caution, Color ink)
    {
        void Line(int a, int b, int x, int y) => c.DrawLine(p+new Vector2(a,b),p+new Vector2(x,y),ink,2,true);
        if (caution)
        {
            Line(-9,8,0,-9); Line(0,-9,9,8); Line(-10,8,10,8); Line(0,-2,0,3);
            c.DrawCircle(p+Vector2.Down*5,1,ink);
        }
        else if (label is "Continue" or "Resume" or "Save and continue")
            c.DrawColoredPolygon([p+new Vector2(-6,-9),p+new Vector2(9,0),p+new Vector2(-6,9)],ink);
        else if (label == "New game") { Line(0,-9,0,9); Line(-9,0,9,0); }
        else if (label == "Photo mode")
        {
            c.DrawRect(new(p.X-10,p.Y-6,20,13),ink,false,2);
            c.DrawCircle(p,4,ink,false,2,true);
            Line(-5,-9,2,-9);
        }
        else if (label is "Back" or "Cancel" or "Save and return to title")
        { Line(-8,0,9,0); Line(-8,0,-1,-7); Line(-8,0,-1,7); }
        else if (label is "Exit game" or "Save and exit")
        { c.DrawArc(p,8,-.87f,4.01f,32,ink,2,true); Line(0,-10,0,1); }
        else if (label is "Load game" or "Save game" || label.StartsWith("Slot "))
        { Line(-8,-6,8,-6); Line(-8,0,8,0); Line(-8,6,8,6); }
        else if (label == "Keyboard")
        {
            c.DrawRect(new(p.X-10,p.Y-7,20,14),ink,false,1.5f);
            for (int x=-6;x<=6;x+=4) Line(x,-3,x,0);
            Line(-5,3,5,3);
        }
        else if (label == "Controller")
        {
            c.DrawCircle(p+Vector2.Left*5,5.5f,ink,false,1.5f,true);
            c.DrawCircle(p+Vector2.Right*5,5.5f,ink,false,1.5f,true);
            Line(-8,0,-2,0); Line(-5,-3,-5,3); Line(5,-2,5,2);
        }
        else if (label == "Display and volume")
        { c.DrawRect(new(p.X-10,p.Y-8,20,13),ink,false,2); Line(0,5,0,8); Line(-6,8,6,8); }
        else if (label == "Sound and accessibility")
        { for (int x=-8;x<=8;x+=4) { int y = x == 0 ? 10 : Math.Abs(x) == 4 ? 6 : 3; Line(x,-y,x,y); } }
        else for (int i=-1;i<=1;i++)
        {
            Line(-9,6*i,9,6*i);
            c.DrawCircle(p+new Vector2(i==0 ? 4 : -4,6*i),2.6f,ink,true,-1,true);
        }
    }
}
