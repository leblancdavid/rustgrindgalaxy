using Godot;

// A side view of an example jump. The two paths share the same takeoff and
// clock. Timing within the jump is illustrative; it depends on player input.
internal partial class MovementPreview : Control
{
    private bool _spring;
    private float _trigger, _time;
    private string _caption;

    internal MovementPreview()
    {
        Name = "MovementPreview";
        CustomMinimumSize = new(0,104);
        MouseFilter = MouseFilterEnum.Ignore;
        Hide();
        SetProcess(false);
    }

    internal void Preview(SubmoduleItem part, ModuleType host, TrickTrigger slot, bool still)
    {
        Visible = part?.ActiveId is "rocket_kick" or "spring_tendon";
        SetProcess(Visible && !still);
        if (!Visible) return;
        _spring = part.ActiveId == "spring_tendon";
        _trigger = _spring || host == ModuleType.Grind ? 0 : slot switch
        {
            TrickTrigger.OnStart => .18f, TrickTrigger.During => .32f, _ => .56f
        };
        _time = 0;
        _caption = _spring ? "Next takeoff" : host == ModuleType.Grind ? "Rail boost" : "Forward burst";
        AccessibilityName = $"Example jump with {part.Active.Name}";
        AccessibilityDescription = _spring ? "The next jump arcs higher and lands later." :
            "Extra forward speed carries you farther at the same height.";
        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        if (!IsVisibleInTree()) return;
        _time = (_time+(float)delta*.52f)%1.65f;
        QueueRedraw();
    }

    public override void _Draw()
    {
        const float floor = 91;
        float length = Size.X-188;
        float flight = _spring ? 1.25f : 1;
        float reach = _spring ? flight : 1+.45f*(1-_trigger);
        Vector2 Point(float t,bool boosted)
        {
            float x = boosted && !_spring ? t+.45f*Mathf.Max(0,t-_trigger) : t;
            return new(18+length*x/reach,floor-172*t*((boosted ? flight : 1)-t));
        }
        var gray = new Color("a3b1be");
        DrawRect(new(0,4,Size.X,99),new("0a1424"));
        DrawLine(new(8,floor+1),new(length+30,floor+1),new("536579"),2);
        for (int i=0;i<40;i++)
        {
            if (i%2==0) DrawLine(Point(i/40f,false),Point((i+1)/40f,false),gray,2,true);
            DrawLine(Point(flight*i/40,true),Point(flight*(i+1)/40,true),GameUi.Cyan,2,true);
        }
        DrawCircle(Point(_trigger,true),5,GameUi.Amber,false,2,true);
        foreach (bool boosted in new[]{false,true})
        {
            float end = boosted ? flight : 1;
            var p = Point(IsProcessing() ? Mathf.Min(_time,end) : end,boosted);
            DrawLine(p+new Vector2(-6,0),p+new Vector2(6,0),boosted ? GameUi.Cyan : gray,4,true);
        }
        void Key(int y, string label, Color color)
        {
            DrawString(GameUi.Body,new(length+65,y),label,fontSize:14,modulate:color);
        }
        DrawString(GameUi.Italic,new(length+45,25),"EXAMPLE JUMP",fontSize:13,modulate:GameUi.Cream);
        DrawDashedLine(new(length+44,42),new(length+59,42),gray,2,3);
        Key(47,"Without chip",gray);
        DrawLine(new(length+44,63),new(length+59,63),GameUi.Cyan,2);
        Key(68,_spring ? "Spring Tendon" : "Rocket Kick",GameUi.Cyan);
        DrawCircle(new(length+51,84),4,GameUi.Amber,false,2,true);
        Key(89,_caption,GameUi.Amber);
    }
}
