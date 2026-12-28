using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static EquipmentArt;

public partial class InventoryScreen
{
    private readonly Control _trickHeader = new();
    private readonly Label _timing = new();
    private readonly Label _bound = new() { HorizontalAlignment = HorizontalAlignment.Right,
        TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis };
    private readonly Control _sockets = new() { Name = "TrickSockets" };
    private ModuleInstance _detailHost;
    private PlayerLoadout _detailLoadout;
    private RiderStats _detailStats;
    private TrickTrigger? _selectedSocket;
    private TrickTrigger _shownSocket;
    private Control DetailsFocus => _detailHost == null ? _info : _sockets.GetChild<Button>((int)_shownSocket);

    private void AddSockets()
    {
        Place(_trickHeader,629,105,300,146);
        _trickHeader.AddChild(_timing);
        var heading = GameUi.Heading("SUBMODULES",13);
        heading.Position = new(0,25);
        _trickHeader.AddChild(heading);
        _bound.Position = new(97,23);
        _bound.Size = new(203,21);
        _bound.AddThemeColorOverride("font_color",Muted);
        _bound.AddThemeFontSizeOverride("font_size",14);
        _trickHeader.AddChild(_bound);
        _sockets.Position = new(0,47);
        _sockets.Size = new(300,92);
        _trickHeader.AddChild(_sockets);
        foreach (var slot in Enum.GetValues<TrickTrigger>())
        {
            var button = new Button { Name = Trigger(slot), Position = new(102*(int)slot,0),
                Size = new(96,92), ToggleMode = true };
            _sockets.AddChild(button);
            // Keep tall sockets square so their selection never overlaps the next socket.
            button.AddThemeStyleboxOverride("normal",GameUi.Box("0c1528","43597b"));
            button.AddThemeStyleboxOverride("hover",GameUi.Box("203752","6cf9ee"));
            var active = GameUi.Box("183651","6cf9ee");
            active.BorderWidthTop = 3;
            button.AddThemeStyleboxOverride("pressed",active);
            button.AddThemeStyleboxOverride("hover_pressed",active);
            var focus = GameUi.Box("26243b","ffcc44");
            focus.SetBorderWidthAll(3);
            button.AddThemeStyleboxOverride("focus",focus);
            button.Draw += () => DrawSocket(button,slot);
            var label = new Label { Name = "PartName", MouseFilter = MouseFilterEnum.Ignore,
                Position = new(3,52), Size = new(90,37), AutowrapMode = TextServer.AutowrapMode.WordSmart,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            label.AddThemeFontSizeOverride("font_size",13);
            label.AddThemeConstantOverride("line_spacing",0);
            button.AddChild(label);
            void Select()
            {
                _selectedSocket = slot;
                ShowSocket(slot);
            }
            button.FocusEntered += Select;
            button.Pressed += Select;
            button.FocusNeighborBottom = button.GetPathTo(_info);
            button.GuiInput += input =>
            {
                if (!_work.IsVisibleInTree() || !input.IsActionPressed("ui_accept")) return;
                AcceptEvent();
                Workshop(_selected,null);
            };
        }
    }

    private void DrawSocket(Button button,TrickTrigger slot)
    {
        if (_detailHost == null) return;
        var part = _detailHost.Trick.Slots.GetValueOrDefault(slot);
        bool focus = button.HasFocus();
        if (focus) button.DrawColoredPolygon([new(0,6),new(6,0),new(96,0),new(96,12),new(88,20),new(0,20)],Gold);
        button.DrawString(GameUi.Italic,new(0,15),Trigger(slot).ToUpperInvariant(),
            HorizontalAlignment.Center,96,12,focus ? Ink : button.ButtonPressed ? GameUi.Cyan : Muted);
        var center = new Vector2(48,38);
        if (part == null) Symbol(button,"EmptySocket",center,36);
        else
        {
            Symbol(button,"Socket",center,36,Mineral(part.Mineral).Darkened(.4f));
            Crystal(button,center,part.Mineral);
            if ((PotentialBonuses(_detailLoadout,_detailHost) & (1 << (int)slot)) != 0)
                button.DrawCircle(center,17,Gold,false,1.5f,true);
        }
    }

    // Only the description scrolls. All three sockets stay visible, including on the comparison's Details tab.
    private void LayoutDetails()
    {
        int top = _views.Visible ? 137 : 105;
        _grade.Visible = _views.Visible || _detailHost != null;
        float space = _grade.Visible ? 292-_grade.GetMinimumSize().X : 300;
        _inspect.Size = new(space,25);
        _inspect.AddThemeFontSizeOverride("font_size",GameUi.Italic.GetStringSize(_inspect.Text,fontSize:15).X > space ? 13 : 15);
        _trickHeader.Visible = _detailHost != null && _info.Visible;
        if (_trickHeader.Visible)
        {
            GameUi.FocusLine(false,true,_sockets.GetChildren().Cast<Button>().ToArray());
            _trickHeader.Position = new(629,top);
            top += (int)_trickHeader.Size.Y;
        }
        _info.Position = new(629,top);
        _info.Size = new(300,454-top);
        _info.FocusNeighborTop = _trickHeader.Visible ? _info.GetPathTo(DetailsFocus) : "";
        bool empty = _trickHeader.Visible && !_detailHost.Trick.Slots.ContainsKey(_shownSocket);
        _work.Text = _loose != null ? "Preview fit" : empty && _state.Data.WorkshopUnlocked ? "Choose part…" : "Augment";
    }

    private bool IsSample(ModuleInstance item) => _practice && item.InstanceId.StartsWith("practice-",StringComparison.Ordinal);

    private void BoundLabel(ModuleInstance item)
    {
        var keys = Bindings(item);
        _bound.Text = keys.Length == 0 ? IsSample(item) ? "Trick library" : "In inventory" : $"Equipped   {keys}";
        _bound.TooltipText = _bound.Text;
    }

    private void ShowTrick(ModuleInstance item,RiderStats stats,PlayerLoadout projected)
    {
        _detailHost = item;
        _detailLoadout = projected;
        _detailStats = stats;
        var trick = item.Trick;
        var type = item.ModuleType;
        string time = type == ModuleType.Grind ? "Min. time" : "Duration";
        _timing.Text = $"{type}    Output {trick.Rating(type):0.#}    {time} {trick.Duration(type,stats.TrickSpeed(type)):0.00}s" +
            (type == ModuleType.Grab ? " + hold" : "");
        BoundLabel(item);
        foreach (var slot in Enum.GetValues<TrickTrigger>())
        {
            var button = _sockets.GetChild<Button>((int)slot);
            var part = trick.Slots.GetValueOrDefault(slot);
            var label = button.GetNode<Label>("PartName");
            label.Text = part?.Active.Name ?? "Empty";
            button.AccessibilityName = $"{Trigger(slot)}: {label.Text}";
            label.AddThemeColorOverride("font_color",part == null ? Muted : Mineral(part.Mineral));
            button.QueueRedraw();
        }
        var first = trick.Slots.Keys.Order().FirstOrDefault();
        ShowSocket(item == _selected ? _selectedSocket ?? first : first);
    }

    private void ShowSocket(TrickTrigger slot)
    {
        _shownSocket = slot;
        foreach (Button button in _sockets.GetChildren()) button.ButtonPressed = button.GetIndex() == (int)slot;
        LayoutDetails();
        var trick = _detailHost.Trick;
        var type = _detailHost.ModuleType;
        string text;
        if (trick.Slots.TryGetValue(slot,out var part))
        {
            text = Section(part.Active.Name,Mineral(part.Mineral)) + $"   ·   {part.Mineral}   /   {part.Active.Role}\n" +
                Paint(Grade(part.Quality),Gold) + $"   ·   {part.UpgradeLabel}";
            if (part.Rank > 0) text += $"   ·   Output {trick.Rating(type)*part.Strength:0.#}";
            string range = AttackRange(part.Active,slot,type,_detailStats);
            if (range != "") text += "\n" + Paint(range,GameUi.Cyan);
            if (range != "" && slot == TrickTrigger.During)
                text += "\n" + Paint(AttackTiming(part.Active,type,trick.Duration(type,_detailStats.TrickSpeed(type)),_detailStats),GameUi.Cyan);
            if (type == ModuleType.Flip && part.Active.Target(slot == TrickTrigger.During) is AttackTarget.Burst or AttackTarget.Orbit)
                text += slot == TrickTrigger.OnComplete ? "\nFinish the flip near the target." :
                    "\nMove close and start at the target’s height.";
            text += "\n" + part.Active.Describe(slot);
            if (part.ActiveId == "shatter") text += "\nFrost Nova also chills. Ice Lance doesn't.";
            var matches = PotentialSources(_detailLoadout,_detailHost).Where(s => s.Targets(type,slot,part)).Select(s => s.Name).Distinct();
            string sources = string.Join(", ",matches);
            if (sources.Length > 0) text += Paint($"\nCan gain: {sources}",Gold);
        }
        else
        {
            string when = slot switch { TrickTrigger.OnStart => "Triggers when the trick starts.",
                TrickTrigger.During when type == ModuleType.Grab => "Triggers only while holding the board.",
                TrickTrigger.OnComplete when type == ModuleType.Grab => "Triggers after release, before landing.",
                TrickTrigger.During => "Runs while the trick is active.", _ => "Triggers when the trick finishes." };
            text = Section($"{Trigger(slot)}   /   Empty",GameUi.Cyan) + $"\n{when}\n";
            text += Paint(IsSample(_detailHost) ? "Practice copies have empty sockets. Extract the trick as cargo to customize it." :
                _mission ? "Install parts at Augments aboard ship." :
                !_state.Data.WorkshopUnlocked ? "Unlock Augments after your first clear." :
                $"Loose parts: {_state.Data.Loose.Count}    Installers: {_state.Data.Installers}    Cost: 1 installer",Muted);
        }
        if (_detailHost.Synergy is { } line)
            text = Paint($"Synergy   /   {line.Describe(trick)}",Gold) + "\n" + text;
        if (type == ModuleType.Grab)
        {
            text = Paint(GrabTiming(_detailHost,_detailStats),Gold) + "\n" + text;
            text += trick.Slots.ContainsKey(TrickTrigger.During)
                ? "\nHold through reach. Release before landing." : "\nFinish the release before landing.";
        }
        if (type == ModuleType.Grind) text += Paint("\nGrind for the minimum time and exit cleanly to trigger Complete.",Muted);
        if (type == ModuleType.Ultimate && trick.Variant == 0) text += Paint("\nImmune to damage while active.",GameUi.Cyan);
        if (trick.Slots.Count > 0)
        {
            bool ultimate = type == ModuleType.Ultimate;
            text += "\n" + Section(ultimate ? "MODULE BONUSES   /   2× INCLUDED" : "MODULE BONUSES",GameUi.Mint);
            foreach (var (trigger,sub) in trick.Slots.OrderBy(pair => pair.Key))
                foreach (var roll in sub.Passives)
                    text += $"\n{Inline(sub.Mineral.ToString())} " + Paint(Trigger(trigger),Muted) + "   " +
                        Passive(sub,roll,ultimate ? TrickModule.UltimatePassive : 1);
        }
        _info.Text = text + Properties(_detailHost);
        _info.ScrollToLine(0);
    }
}
