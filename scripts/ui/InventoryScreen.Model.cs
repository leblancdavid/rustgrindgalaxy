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
        GameUi.Frame(At(new Panel(),20,62,325,456));
        GameUi.Frame(At(new Panel(),358,62,581,456));
        var picture = At(new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize },34,111,296,296);
        var models = new PlaceholderModels();
        _turntable = GameUi.PortraitView(picture,new(640,640));
        _sample = gear!=null ? models.GearDrop(gear) : models.ModuleCase(item,part);
        _turntable.AddChild(_sample);
        if (_sample is PickupModel pickup) pickup.Glow.Hide();
        _sample.RotationDegrees = new(0,-25,0);
        _turntable.AddChild(new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal, Size = 54,
            Position = new(0,23,100), RotationDegrees = new(-13,0,0) });
        _turntable.AddChild(new DirectionalLight3D { RotationDegrees = new(-33,-22,0), LightEnergy = 2 });
        _turntable.AddChild(new DirectionalLight3D { RotationDegrees = new(-15,139,0), LightColor = GameUi.Cyan });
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
