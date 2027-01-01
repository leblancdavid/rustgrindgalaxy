using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class ArcadeScreen : ColorRect
{
    private readonly Control _showcase = new() { Size = new(960,540) };
    private RiderModel _artist;
    private GameState _state;
    private Action _switchArcadeSide, _close;

    public override void _Process(double delta)
    {
        if (!_state.Settings.ReducedMotion) _artist.TurnPreview((float)delta,_state.Settings.ReducedFlash);
    }

    public override void _Input(InputEvent input)
    {
        if (GameSettings.SwitchSide(input)) _switchArcadeSide();
        else if (input.IsActionPressed("ui_cancel")) Close();
        else return;
        GetViewport().SetInputAsHandled();
    }

    private void Close()
    {
        Hide();
        QueueFree();
        _close();
    }

    internal void Open(GameState state,Action close)
    {
        _state = state;
        _close = close;
        Color = GameUi.Ink;
        GameUi.Deck(this);
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_showcase);
        _showcase.SetAnchorsAndOffsetsPreset(LayoutPreset.Center,LayoutPresetMode.KeepSize);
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
        At(GameUi.Title("ARCADE",25),25,13,400,39);
        var back = ActionButton("Back","Back",804,12,132,Close);
        GameUi.BackHint(back,state.Settings,"Bridge");
        var courses = At(new Panel(),20,62,325,456);
        var records = At(new Panel(),358,62,581,456);
        GameUi.Frame(courses);
        GameUi.Frame(records);
        var data = _state.Data;
        var style = data.Style;
        string Time(TrialRecord record) => record==null ? "No time yet" : $"Best  {record.Seconds:0.000}s";
        var explanation = At(new Label { Text = "No campaign rewards. Pause to leave.",
            AutowrapMode = TextServer.AutowrapMode.WordSmart, Modulate = GameUi.Muted },39,326,282,38);
        var train = ActionButton("Train","Practice",37,283,139,() => Start(state.StartPractice()));
        var race = ActionButton("Race","Local race",182,283,145,() => Start(state.StartRace()));
        race.TooltipText = "Two riders take turns racing a ghost on the same course.";
        train.TooltipText = "Test your gear or try any trick in the practice library.";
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
        void Launch(DiscoveryRecord site = null,int index = 0) => Start(_state.StartTrial(site,index));
        void Start(bool ready)
        {
            if (ready)
            {
                if (GetTree().ChangeSceneToFile("res://scenes/world/World.tscn")==Error.Ok) return;
                _state.EndPractice();
            }
            explanation.Text = _state.SaveError.Length==0 ? "Could not load that course." : _state.SaveError;
        }
        At(GameUi.Heading("CAREER BESTS",15),40,364,280,25).Modulate = GameUi.Cyan;
        At(new Label { Text = $"Style      {style.HighScore:N0} pts\nAir           {style.AirSeconds:0.00} s\nGrind      {RideUnits.Distance(style.RailPixels)}" },40,391,275,93);

        var families = new[] { ModuleType.Flip,ModuleType.Grab,ModuleType.Grind };
        At(GameUi.Heading($"MASTERY   /   {style.Mastered.Count} of 72",17),380,80,225,28).Modulate = GameUi.Amber;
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
        _artist.ApplyGear(state.Loadout());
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
        int next = style.Available;
        var note = At(new Label { Text = next==StyleRecords.Unlock.Length ? "All colors unlocked!" :
            $"Next: {StyleRecords.Paints[next]} + {StyleRecords.Trails[next]} at {StyleRecords.Unlock[next]} mastered", Modulate = GameUi.Muted },381,407,373,34);
        var apply = ActionButton("ApplyColors","Apply colors",380,452,179,() => note.Text = _state.Repaint(paint.Selected,trail.Selected));
        GameUi.FocusLine(true,false,sprint,routes,trial,train);
        GameUi.FocusLine(false,false,train,race);
        race.FocusNeighborTop = race.GetPathTo(trial.Disabled ? sprint : trial);
        GameUi.FocusLine(true,false,_showcase.GetNode<Button>("Back"),family,grid,paint,trail,apply);
        grid.ItemActivated += _ => paint.GrabFocus();
        sprint.FocusNeighborRight = sprint.GetPathTo(family);
        trial.FocusNeighborRight = trial.GetPathTo(paint);
        apply.FocusNeighborLeft = apply.GetPathTo(sprint);
        var hint = At(new Label { Modulate = GameUi.Cyan, HorizontalAlignment = HorizontalAlignment.Right },578,17,204,26);
        GameUi.FollowInput(hint,_state.Settings,() => hint.Text = $"[{_state.Settings.SideHint}]   Switch side");
        bool InCourses(Control focus) => focus==sprint || focus==routes || focus==trial || focus==train || focus==race;
        var viewport = GetViewport();
        void Focus(Control focus)
        {
            GameUi.HighlightSection(courses,InCourses(focus));
            GameUi.HighlightSection(records,focus!=back && !InCourses(focus));
        }
        viewport.GuiFocusChanged += Focus;
        TreeExiting += () => viewport.GuiFocusChanged -= Focus;
        _switchArcadeSide = () => (InCourses(viewport.GuiGetFocusOwner()) ? (Button)family : sprint).GrabFocus();
        sprint.GrabFocus();
    }
}
