using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class InventoryScreen
{
    private readonly Button _rotate = new() { Name = "View3D", Text = "3D view" };
    private Control _showcase, _origin;
    private Node3D _sample;
    private RiderModel _artist;
    private SubViewport _turntable;
    private bool _spin;
    private Action _switchArcadeSide;

    private void RevealPage(Control page)
    {
        if (_state.Settings.ReducedMotion) return;
        page.Modulate = new Color(Colors.White,.6f);
        page.CreateTween().TweenProperty(page,"modulate",Colors.White,.14);
    }

    private T At<T>(T node,int x,int y,int w,int h) where T:Control
    {
        _showcase.AddChild(node);
        node.Position = new(x,y);
        node.Size = new(w,h);
        return node;
    }
    private Button ActionButton(string id,string text,int x,int y,int width,Action action)
    {
        var button = At(new Button { Name = id, Text = text },x,y,width,35);
        button.Pressed += action;
        return button;
    }
    private void Showcase(string name,string title)
    {
        _origin = GetViewport().GuiGetFocusOwner();
        _page.Hide();
        _showcase = new Control { Name = name, Size = new(960,540) };
        AddChild(_showcase);
        _showcase.SetAnchorsAndOffsetsPreset(LayoutPreset.Center,LayoutPresetMode.KeepSize);
        RevealPage(_showcase);
        At(GameUi.Title(title,25),25,13,740,39);
        var back = ActionButton("Back","Back",804,12,132,CloseShowcase);
        GameUi.FollowInput(back,_state.Settings,() => back.Text = $"Back   [{_state.Settings.BackHint}]");
        GameUi.Frame(At(new Panel(),20,62,325,456));
        GameUi.Frame(At(new Panel(),358,62,581,456));
    }
    private void CloseShowcase()
    {
        _showcase.Hide();
        _showcase.QueueFree();
        _showcase = null;
        _switchArcadeSide = null;
        _sample = null;
        _artist = null;
        _page.Show();
        RevealPage(_page);
        _portrait.ColorsFor(_state.Data.Style);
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
        if (_artist!=null && !_state.Settings.ReducedMotion) _artist.TurnPreview(dt,_state.Settings.ReducedFlash);
    }

    private void InspectModel()
    {
        var item = _selected;
        var part = _loose;
        if (item==null && part==null || _placing) return;
        var gear = item?.Gear==null ? null : _state.FindGear(item.InstanceId) ??
            _state.ActiveMission?.Cargo.FirstOrDefault(g => g.Id==item.InstanceId);
        if (item?.Gear!=null && gear==null) return;
        Showcase("ItemViewer","INSPECT   /   "+(part?.Active.Name ?? EquipmentArt.Name(item)));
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

    private void OpenArcade()
    {
        if (_mission || _placing) return;
        Showcase("ArcadePage","ARCADE   /   PERSONAL RECORDS");
        var data = _state.Data;
        var style = data.Style;
        string Time(TrialRecord record) => record==null ? "No time yet" : $"Best  {record.Ticks/(double)Engine.PhysicsTicksPerSecond:0.000}s";
        var explanation = At(new Label { Text = "Race your best ghost with your current gear. No enemies or rewards. Use pause to leave.",
            AutowrapMode = TextServer.AutowrapMode.WordSmart, Modulate = Muted },39,280,282,73);
        var date = At(GameUi.Heading("",17),40,79,282,29);
        date.Name = "SprintDay";
        var sprint = ActionButton("Daily","",37,113,290,() => Launch());
        GameUi.Primary(sprint);
        // The player can leave Arcade open across the UTC reset.
        int shownDay = -1;
        void RefreshDay()
        {
            int day = GameState.Today;
            if (day==shownDay) return;
            shownDay = day;
            date.Text = $"DAILY SPRINT    /    {DateOnly.FromDayNumber(day):dd MMM} UTC";
            var best = _state.Data.Daily;
            sprint.Text = "Ride today   ·   "+Time(best?.Day==day ? best : null);
        }
        RefreshDay();
        var clock = new Timer { WaitTime = 1, Autostart = true };
        clock.Timeout += RefreshDay;
        _showcase.AddChild(clock);
        At(GameUi.Heading("CLEARED ROUTES",15),40,166,280,25);
        var names = _state.SiteLabels();
        var sites = (from site in data.Discoveries.AsEnumerable().Reverse()
                     where site.Areas!=null
                     from i in Enumerable.Range(0,site.Areas.Length)
                     where site.Areas[i].Clears>0 && _state.CanLand(site,i)
                     select (site,i)).ToArray();
        var routes = At(new OptionButton { Name = "Routes", AccessibilityName = "Cleared routes" },37,197,290,34);
        foreach (var (site,i) in sites) routes.AddItem($"{names[site]}   /   {i+1:00}");
        var trial = ActionButton("Trial","Extract to unlock",37,238,290,() =>
        {
            var (site,i) = sites[routes.Selected];
            Launch(site,i);
        });
        void UpdateRoute(long row) => trial.Text = "Race   ·   "+Time(sites[row].site.Areas[sites[row].i].Trial);
        GameUi.InlineChoice(routes,() => trial.GrabFocus());
        if (sites.Length==0)
        {
            routes.AddItem("No cleared areas");
            GameUi.SetEnabled(routes,false);
            GameUi.SetEnabled(trial,false);
        }
        else { routes.ItemSelected += UpdateRoute; UpdateRoute(0); }
        void Launch(DiscoveryRecord site = null,int index = 0)
        {
            if (_state.StartTrial(site,index))
            {
                if (GetTree().ChangeSceneToFile("res://scenes/world/World.tscn")==Error.Ok) return;
                _state.EndPractice();
            }
            explanation.Text = _state.SaveError.Length==0 ? "Could not load that course." : _state.SaveError;
        }
        At(GameUi.Heading("CAREER BESTS",15),40,364,280,25).Modulate = GameUi.Cyan;
        At(new Label { Text = $"Style      {style.HighScore:N0} pts\nAir           {style.AirSeconds:0.00} s\nGrind      {RideUnits.Distance(style.RailPixels)}" },40,391,275,93);

        var families = new[] { ModuleType.Flip,ModuleType.Grab,ModuleType.Grind };
        At(GameUi.Heading($"MASTERY   /   {style.Mastered.Count} of 72",17),380,80,225,28).Modulate = Gold;
        var family = At(new OptionButton { Name = "Family", AccessibilityName = "Trick type" },619,77,119,32);
        foreach (var type in families) family.AddItem(type.ToString());
        GameUi.InlineChoice(family);
        var challenge = At(new Label(),380,119,530,26);
        var grid = At(new ItemList { Name = "TrickRecords", MaxColumns = 2, FixedColumnWidth = 248, SameColumnWidth = true },
            379,152,535,166);
        GameUi.StickScroll(grid.GetVScrollBar(),_state.Settings);
        void Fill(long index)
        {
            grid.Clear();
            var type = families[index];
            bool rail = type==ModuleType.Grind;
            challenge.Text = rail ? $"Finish a {RideUnits.Distance(RideStyle.LongGrind)} grind, then extract." : "Land this trick perfectly, then extract. PB = chain length.";
            for (int i=0;i<TrickModule.Count(type);i++)
            {
                int id = StyleRecords.Id(type,i);
                bool done = style.Mastered.Contains(id);
                int value = style.Best.GetValueOrDefault(id);
                string pb = value==0 ? "—" : rail ? RideUnits.Distance(value) : $"×{value}";
                grid.AddItem($"{(done ? "✓" : "·")}  {StyleRecords.Name(id)}   {pb}");
                grid.SetItemCustomFgColor(i,done ? GameUi.Mint : GameUi.Paper);
            }
            grid.Select(0);
        }
        family.ItemSelected += Fill;
        Fill(0);
        At(GameUi.Heading("PAINT",15),381,334,85,28).Modulate = GameUi.Cyan;
        At(GameUi.Heading("TRAIL",15),381,374,85,28).Modulate = GameUi.Cyan;
        var picture = At(new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize },793,330,113,167);
        picture.Texture = RiderModel.Portrait(picture,out _artist);
        _artist.ApplyGear(_loadout);
        var swatch = At(new ColorRect(),782,488,132,3);
        var paint = At(new OptionButton { Name = "Paint", AccessibilityName = "Paint" },478,332,267,33);
        var trail = At(new OptionButton { Name = "Trail", AccessibilityName = "Trail" },478,372,267,33);
        for (int i=0;i<style.Available;i++) { paint.AddItem(StyleRecords.Paints[i]); trail.AddItem(StyleRecords.Trails[i]); }
        GameUi.InlineChoice(paint);
        GameUi.InlineChoice(trail);
        paint.Select(style.Paint);
        trail.Select(style.Trail);
        void PreviewColor(long _)
        {
            _artist.ColorsFor(new() { Paint = paint.Selected, Trail = trail.Selected });
            swatch.Color = _artist.TrailTint;
        }
        paint.ItemSelected += PreviewColor;
        trail.ItemSelected += PreviewColor;
        PreviewColor(0);
        var note = At(new Label { Text = "Earn colors at 1, 3 and 6 mastered tricks.", Modulate = Muted },381,407,373,34);
        var apply = ActionButton("ApplyColors","Apply colors",380,452,179,() => note.Text = _state.Repaint(paint.Selected,trail.Selected));
        GameUi.FocusLine(true,false,sprint,routes,trial);
        GameUi.FocusLine(true,false,_showcase.GetNode<Button>("Back"),family,grid,paint,trail,apply);
        grid.ItemActivated += _ => paint.GrabFocus();
        sprint.FocusNeighborRight = sprint.GetPathTo(family);
        trial.FocusNeighborRight = trial.GetPathTo(paint);
        apply.FocusNeighborLeft = apply.GetPathTo(sprint);
        var hint = At(new Label { Modulate = GameUi.Cyan, HorizontalAlignment = HorizontalAlignment.Right },578,17,204,26);
        GameUi.FollowInput(hint,_state.Settings,() => hint.Text = $"[{_state.Settings.SideHint}]   Switch side");
        _switchArcadeSide = () =>
        {
            var focus = GetViewport().GuiGetFocusOwner();
            if (focus==sprint || focus==routes || focus==trial) family.GrabFocus();
            else sprint.GrabFocus();
        };
        sprint.GrabFocus();
    }
}
