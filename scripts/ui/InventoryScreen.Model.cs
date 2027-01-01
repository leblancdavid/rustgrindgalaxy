using Godot;
using System;
using System.Linq;

public partial class InventoryScreen
{
    private readonly Button _rotate = new() { Name = "View3D", Text = "3D view" };
    private Control _showcase, _origin;
    private Node3D _sample;
    private SubViewport _turntable;
    private bool _spin;

    private void RevealPage(Control page)
    {
        if (_state.Settings.ReducedMotion) return;
        page.Modulate = new Color(Colors.White,.6f);
        page.CreateTween().TweenProperty(page,"modulate",Colors.White,.14);
    }

    private void CloseShowcase()
    {
        _showcase.Hide();
        _showcase.QueueFree();
        _showcase = null;
        _sample = null;
        _page.Show();
        RevealPage(_page);
        if (IsInstanceValid(_origin)) _origin.GrabFocus();
        else _chosen?.GrabFocus();
    }

    private void TurnModel(float dt)
    {
        if (_sample!=null && _spin)
        {
            _sample.RotateY(dt*1.14f);
            _turntable.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
        }
    }

    // Static markings match the 30° controls. Only the model viewport needs
    // to redraw while it spins; keep a quiet backdrop behind the glass.
    private static void DrawStand(Control panel,Color accent)
    {
        var center = new Vector2(162,197);
        var tint = GameUi.Cyan.Lerp(accent,.52f);
        var rim = new Vector2[128];
        var sky = new Vector2[rim.Length];
        for (int i=0;i<rim.Length;i++)
        {
            var p = Vector2.FromAngle(i*Mathf.Tau/rim.Length);
            rim[i] = center+p*132;
            sky[i] = new Vector2(.5f,.5f)+p*new Vector2(.28f,.5f);
        }
        panel.DrawColoredPolygon(rim,new Color(1,1,1,.35f),sky,GameUi.Nebula);
        panel.DrawArc(center,132,0,Mathf.Tau,128,new Color(tint,.26f),1,true);
        for (int i=0;i<12;i++)
        {
            var spoke = Vector2.FromAngle(i*Mathf.Tau/12);
            panel.DrawLine(center+spoke*127,center+spoke*137,new Color(tint,.46f),1.5f,true);
        }
        // Project the base at the inspection camera's 13° elevation.
        var basePoint = center+Vector2.Down*112;
        var slope = new Vector2(1,Mathf.Sin(Mathf.DegToRad(13)));
        panel.DrawSetTransform(basePoint+Vector2.Down*8,0,slope);
        panel.DrawCircle(default,123,GameUi.Ink,antialiased:true);
        panel.DrawSetTransform(basePoint,0,slope);
        panel.DrawCircle(default,124,new("31425e"),antialiased:true);
        panel.DrawCircle(default,120,new("121c32"),antialiased:true);
        panel.DrawCircle(default,111,new Color(tint,.36f),antialiased:true);
        panel.DrawCircle(default,107,new("1a2a40"),antialiased:true);
        for (int i=0;i<12;i++)
        {
            float angle = i*Mathf.Tau/12;
            panel.DrawArc(default,116,angle-.13f,angle+.13f,12,new Color(accent,.91f),3,true);
        }
        for (int i=0;i<12;i++) panel.DrawCircle(default,88-6*i,new Color(Colors.Black,.064f));
        panel.DrawSetTransformMatrix(Transform2D.Identity);
    }

    private void InspectModel()
    {
        var item = _selected;
        var part = _loose;
        if (item==null && part==null || _placing) return;
        var gear = item?.Gear==null ? null : _state.FindGear(item.InstanceId) ??
            _state.ActiveMission?.Cargo.FirstOrDefault(g => g.Id==item.InstanceId);
        if (item?.Gear!=null && gear==null) return;
        _origin = GetViewport().GuiGetFocusOwner();
        _page.Hide();
        _showcase = new Control { Name = "ItemViewer", Size = new(960,540) };
        AddChild(_showcase);
        _showcase.SetAnchorsAndOffsetsPreset(LayoutPreset.Center,LayoutPresetMode.KeepSize);
        RevealPage(_showcase);
        T At<T>(T node,int x,int y,int w,int h) where T:Control
        {
            _showcase.AddChild(node);
            node.Position = new(x,y);
            node.Size = new(w,h);
            return node;
        }
        Button ActionButton(string id,string text,int x,int y,int width,Action action)
        {
            var button = At(new Button { Name = id, Text = text },x,y,width,35);
            button.Pressed += action;
            return button;
        }
        At(GameUi.Title("INSPECT   /   "+(part?.Active.Name ?? EquipmentArt.Name(item)),25),25,13,740,39);
        var back = ActionButton("Back","Back",804,12,132,CloseShowcase);
        GameUi.BackHint(back,_state.Settings,"Back");
        var stand = At(new Panel(),20,62,325,456);
        GameUi.Frame(stand);
        GameUi.Frame(At(new Panel(),358,62,581,456));
        var picture = At(new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize },34,111,296,296);
        var models = new PlaceholderModels();
        _turntable = GameUi.PortraitView(picture,new(640,640));
        var pickup = gear!=null ? models.GearDrop(gear) : models.ModuleCase(item,part);
        var accent = pickup.Tint;
        stand.Draw += () => DrawStand(stand,accent);
        pickup.Glow.Hide();
        _sample = pickup;
        _turntable.AddChild(_sample);
        _sample.RotationDegrees = new(0,-25,0);
        _turntable.AddChild(new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal, Size = 54,
            Position = new(0,23,100), RotationDegrees = new(-13,0,0),
            Environment = new Godot.Environment {
                AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new("b4d3ed"),
                AmbientLightEnergy = .53f } });
        _turntable.AddChild(new DirectionalLight3D { RotationDegrees = new(-38,-25,0), LightEnergy = 1.52f,
            LightColor = new("fff4df"), LightSpecular = .68f });
        _turntable.AddChild(new DirectionalLight3D { RotationDegrees = new(-16,131,0), LightColor = new("87daff"),
            LightEnergy = 1.37f });
        picture.Texture = _turntable.GetTexture();
        var grade = part?.Quality ?? item.Rarity;
        bool practice = item?.IsPracticeSample == true;
        var heading = At(GameUi.Heading($"{(practice ? "Practice" : grade.ToString())}    /    {part?.Mineral.ToString() ?? item.ModuleType.ToString()}",19),383,87,519,32);
        heading.AddThemeColorOverride("font_color",practice ? Gold : EquipmentArt.QualityColor(grade));
        var description = At(new RichTextLabel { BbcodeEnabled = true, HintUnderlined = false,
            Text = ItemSummary(item,part), FocusMode = FocusModeEnum.All },
            383,137,532,352);
        GameUi.StickScroll(description.GetVScrollBar(),_state.Settings);
        At(GameUi.Heading("ROTATE MODEL",14),44,86,230,25);
        _spin = !_state.Settings.ReducedMotion;
        Button toggle = null;
        void Turn(int direction)
        {
            _spin = false;
            toggle.Text = "Spin";
            _sample.RotateY(direction*Mathf.Pi/6);
            _turntable.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
        }
        var left = ActionButton("Left","−30°",36,451,82,() => Turn(-1));
        toggle = ActionButton("Spin",_spin ? "Stop" : "Spin",123,451,114,() =>
        {
            _spin = !_spin;
            toggle.Text = _spin ? "Stop" : "Spin";
        });
        var right = ActionButton("Right","+30°",242,451,82,() => Turn(1));
        GameUi.FocusLine(false,false,left,toggle,right);
        toggle.GrabFocus();
    }
}
