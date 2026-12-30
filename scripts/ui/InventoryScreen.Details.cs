using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static EquipmentArt;

public partial class InventoryScreen
{
    private const int InspectorTop = 130;
    private readonly Control _previewIcon = new() { Name = "ItemIcon" };
    private readonly Label _kind = new() { Name = "ItemKind", HorizontalAlignment = HorizontalAlignment.Right };
    private readonly Label _grade = new() { Name = "ItemGrade" };
    private readonly Label _motion = new() { Name = "ItemMotion" };
    private ModuleInstance _previewItem;
    private SubmoduleItem _previewPart;
    private readonly Control _trickHeader = new();
    private readonly Label _timing = new();
    private readonly Label _bound = new() { HorizontalAlignment = HorizontalAlignment.Right,
        TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis };
    private readonly Control _sockets = new() { Name = "TrickSockets" };
    private ModuleInstance _detailHost;
    private PlayerLoadout _detailLoadout;
    private RiderStats _detailStats;
    private TrickTrigger? _selectedSocket;
    private TrickTrigger? SelectedChipSlot => _selectedSocket is { } slot &&
        _selected?.Trick?.Slots.ContainsKey(slot) == true ? slot : null;
    private TrickTrigger _shownSocket;
    private Control DetailsFocus => _detailHost == null ? _info : _sockets.GetChild<Button>((int)_shownSocket);

    private void AddInspectorHeading()
    {
        Place(_previewIcon,629,69,54,54);
        _previewIcon.Draw += () =>
        {
            if (_previewItem != null) Glyph(_previewIcon,new(27,27),_previewItem,54);
            else if (_previewPart != null)
            {
                DrawPart(_previewIcon,new(27,27),_previewPart.Active,50);
                Symbol(_previewIcon,RoleIcon(_previewPart.Active.Role),new(9,44),21);
            }
        };
        Place(_inspect,691,67,162,22);
        _inspect.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        Place(_kind,854,68,75,20);
        Place(_grade,691,88,238,18);
        Place(_motion,691,106,238,18);
        _kind.AddThemeFontSizeOverride("font_size",13);
        _kind.AddThemeColorOverride("font_color",Muted);
        _grade.AddThemeFontSizeOverride("font_size",14);
        _motion.AddThemeFontSizeOverride("font_size",14);
    }

    // The inspector follows pointer previews as well as the selected cell.
    private void InspectHeading(ModuleInstance item,SubmoduleItem loose,string name)
    {
        _previewItem = item;
        _previewPart = loose;
        _previewIcon.Visible = item != null || loose != null;
        _previewIcon.QueueRedraw();
        _inspect.TooltipText = _inspect.Text = name;
        _inspect.AddThemeColorOverride("font_color",item != null ? Accent(item) : loose != null ? Mineral(loose.Mineral) : GameUi.Paper);
        _inspect.AddThemeFontSizeOverride("font_size",GameUi.Italic.GetStringSize(name,fontSize:15).X > 160 ? 13 : 15);
        _kind.Text = _previewIcon.Visible ? ItemKind(item) : "";
        _grade.Text = loose != null ? $"{loose.Quality} · {loose.LevelLabel}" :
            item == null ? "" : LevelLabel(item);
        _grade.AddThemeColorOverride("font_color",loose != null ? QualityColor(loose.Quality) :
            item == null || item.IsPracticeSample ? Gold : QualityColor(item.Rarity));
        _motion.Text = item?.Trick?.MotionLabel(item.ModuleType) ?? "";
        // Very high Chromatic levels can use the chip's otherwise empty third line.
        if (loose != null && GameUi.Body.GetStringSize(_grade.Text,fontSize:14).X > 238)
        {
            _grade.Text = $"{loose.Quality} · Level {loose.Rank}";
            _motion.Text = loose.UpgradeLabel;
        }
        bool motion = _motion.Text.Length > 0;
        _inspect.Position = _previewIcon.Visible ? new(691,motion ? 67 : 73) : new(629,72);
        _kind.Position = new(854,motion ? 68 : 74);
        _grade.Position = new(691,motion ? 88 : 96);
    }

    private void AddSockets()
    {
        Place(_trickHeader,629,105,300,140);
        _timing.AddThemeFontSizeOverride("font_size",14);
        _trickHeader.AddChild(_timing);
        var heading = GameUi.Heading("ACTIVE CHIPS",13);
        Prefix(heading,"Plasma",16);
        heading.Position = new(0,22);
        heading.Modulate = GameUi.Cyan;
        _trickHeader.AddChild(heading);
        _bound.Position = new(120,20);
        _bound.Size = new(180,21);
        _bound.AddThemeColorOverride("font_color",Muted);
        _bound.AddThemeFontSizeOverride("font_size",14);
        _trickHeader.AddChild(_bound);
        _sockets.Position = new(0,42);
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
                UpdateScrap();
            }
            button.FocusEntered += Select;
            button.GuiInput += input =>
            {
                if (_placing) return;
                FollowPointer(button,input);
                if (input is not InputEventMouseButton { ButtonIndex:MouseButton.Right, Pressed:true }) return;
                button.GrabFocus();
                button.AcceptEvent();
                ConfirmScrap();
            };
            button.Pressed += () =>
            {
                Select();
                // Cycling with the shoulders previews sockets while focus stays on the trick.
                if (button.HasFocus() && _work.IsVisibleInTree()) Workshop(_selected,null,slot);
            };
            button.FocusNeighborBottom = button.GetPathTo(_info);
        }
    }

    private void DrawSocket(Button button,TrickTrigger slot)
    {
        if (_detailHost == null) return;
        var part = _detailHost.Trick.Slots.GetValueOrDefault(slot);
        bool focus = button.HasFocus();
        if (focus) button.DrawColoredPolygon([new(0,6),new(6,0),new(96,0),new(96,12),new(88,20),new(0,20)],Gold);
        var tint = focus ? Ink : button.ButtonPressed ? GameUi.Cyan : Muted;
        DrawTrigger(button,new(7,6),slot,tint);
        button.DrawString(GameUi.Italic,new(26,15),Trigger(slot).ToUpperInvariant(),
            HorizontalAlignment.Center,66,12,tint);
        var center = new Vector2(48,38);
        if (part == null) Symbol(button,"EmptySocket",center,36);
        else
        {
            bool boosted = (PotentialBonuses(_detailLoadout,_detailHost) & (1 << (int)slot)) != 0;
            center.X = 43;
            DrawPart(button,center,part.Active,boosted ? 30 : 33);
            if (boosted) button.DrawCircle(center,18,Gold,false,1.5f,true);
            Symbol(button,RoleIcon(part.Active.Role),new(14,38),20);
            new LevelBadge(part).Draw(button,new(77,37));
        }
    }

    // Only the description scrolls. All three sockets stay visible, including on the comparison's Details tab.
    private void LayoutDetails()
    {
        int top = _views.Visible ? InspectorTop+36 : _previewIcon.Visible ? InspectorTop : 105;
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
        WorkLabel();
    }

    private void WorkLabel()
    {
        if (!_work.Visible) return;
        var shortcut = _state.Settings.MenuKey(Key.F,JoyButton.X);
        var title = !_state.Data.WorkshopUnlocked && _state.Data.CompletedMissionCount > 0 ? "Unlock upgrades" :
            _loose != null || SelectedChipSlot != null ? "Upgrade chip" : _selectedSocket == null ? "Upgrade" : "Upgrade module";
        _work.Text = shortcut.Length == 0 ? title : $"{title} [{shortcut}]";
        _work.AddThemeFontSizeOverride("font_size",title.Length > 13 ? 14 : 16);
        _work.TooltipText = _loose == null ? "Upgrade or tune this module and manage its chips." :
            "Preview the next level of this loose chip.";
    }

    private void BoundLabel(ModuleInstance item)
    {
        var keys = Bindings(item);
        _bound.Text = keys.Length == 0 ? item.IsPracticeSample ? "Trick library" : "In inventory" : $"Equipped   {keys}";
        _bound.TooltipText = _bound.Text;
    }

    private void ShowTrick(ModuleInstance item,RiderStats stats,PlayerLoadout projected)
    {
        _detailHost = item;
        _detailLoadout = projected;
        _detailStats = stats;
        var trick = item.Trick;
        var type = item.ModuleType;
        string time = type is ModuleType.Grind or ModuleType.Grab ? "Min. time" : "Duration";
        _timing.Text = $"{type}    Output {trick.Rating(type):0.#}    {time} {trick.Duration(type,stats.TrickSpeed(type)):0.00}s";
        BoundLabel(item);
        foreach (var slot in Enum.GetValues<TrickTrigger>())
        {
            var button = _sockets.GetChild<Button>((int)slot);
            var part = trick.Slots.GetValueOrDefault(slot);
            var label = button.GetNode<Label>("PartName");
            label.Text = part?.Active.Name ?? "Empty";
            button.AccessibilityName = $"{Trigger(slot)}: {label.Text}" +
                (part == null ? "" : $". {RoleName(part.Active.Role)}, {part.Quality}, {part.LevelLabel}");
            button.AccessibilityDescription = button.TooltipText = When(type,slot) +
                (part == null ? "" : $"\n{part.Active.Describe(slot)}\n{part.Describe(type)}");
            label.AddThemeColorOverride("font_color",part == null ? Muted : Mineral(part.Mineral));
            button.QueueRedraw();
        }
        if (item == _selected && _selectedSocket is { } selected) ShowSocket(selected);
        else ShowOverview();
    }

    private void ShowOverview()
    {
        var item = _detailHost;
        var trick = item.Trick;
        var type = item.ModuleType;
        _shownSocket = trick.Slots.Keys.Order().FirstOrDefault();
        foreach (Button button in _sockets.GetChildren()) button.SetPressedNoSignal(false);
        LayoutDetails();
        string text = $"{Inline("Socket",16)} " + Section("COMBINED PASSIVES",GameUi.Mint);
        if (type == ModuleType.Ultimate) text += Paint("   ·   2× included",Gold);
        // Use the fitted contributions from the projected loadout. Multiple keys
        // bound to one item still give one contribution per chip.
        foreach (var id in trick.Slots.Values.SelectMany(c => c.PassivesFor(type)).Select(p => p.Id).Distinct())
        {
            var stat = PassiveCatalog.Get(id);
            var sources = _detailStats.Sources(id).Where(s => s.Host.InstanceId == item.InstanceId).ToArray();
            // A sum of several chips has no single roll. Inspect each socket for its meter.
            if (sources.Length == 1) text += "\n" + Passive(sources[0].Roll,sources[0].Percent);
            else text += "\n" + Paint($"{sources.Sum(s => s.Percent)*stat.BonusSign:0.##}{Unit(stat)}",GameUi.Mint) + "  " + stat.BonusName();
            if (id == "ultimate_trick_speed" && !_detailStats.TimedUltimate) text += Paint("  ·  Inactive",Gold);
            else if (_detailStats.Raw(id) != _detailStats[id])
                text += Paint($"  ·  Rider cap {_detailStats[id]*100*stat.BonusSign:0.##}{Unit(stat)}",Gold);
        }
        if (trick.Slots.Count == 0)
            text += Paint(item.IsPracticeSample ? "\nPractice copy · no chips. Extract this trick to customize it." :
                "\nNo chips installed.",Muted);
        if (type == ModuleType.Grab) text += "\n" + Paint(GrabTiming(item,_detailStats),Gold);
        if (type == ModuleType.Ultimate && trick.Variant == 0)
            text += Paint($"\nImmune while active · {PlayerController.OverclockRecoverySeconds:0.0}s recovery",GameUi.Cyan);
        if (item.Synergy is { } line) text += "\n" + Paint(line.Describe(trick),Gold);
        foreach (var (trigger,chip) in trick.Slots.OrderBy(p => p.Key))
        {
            string range = AttackRange(chip.Active,trigger,type,_detailStats);
            text += $"\n{Inline(chip.Mineral.ToString(),14)} " + Paint(Trigger(trigger),Muted) + "   " +
                Paint(chip.Active.Name,Mineral(chip.Mineral)) + "   " + (range == "" ? RoleName(chip.Active.Role) : range);
            if (trick.Slots.Count == 1) text += "\n" + chip.Active.Describe(trigger);
        }
        _info.Text = text + Properties(item);
        _info.ScrollToLine(0);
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
            text = Section(RoleName(part.Active.Role).ToUpperInvariant(),GameUi.Cyan) + "   " + When(type,slot) +
                "\n" + part.Active.Describe(slot);
            string range = AttackRange(part.Active,slot,type,_detailStats);
            if (range != "") text += "\n" + Paint(range,GameUi.Cyan);
            if (slot == TrickTrigger.During)
            {
                if (range != "")
                    text += "\n" + Paint(AttackTiming(part.Active,type,trick.Duration(type,_detailStats.TrickSpeed(type)),_detailStats),GameUi.Cyan);
                string buildup = HoldTiming(part.Active,type,_detailStats);
                if (buildup != "") text += "\n" + Paint(buildup,GameUi.Mint);
            }
            if (type == ModuleType.Flip && part.Active.Target(slot == TrickTrigger.During) is AttackTarget.Burst or AttackTarget.Orbit)
                text += slot == TrickTrigger.OnComplete ? "\nFinish the flip near the target." :
                    "\nMove close and start at the target’s height.";
            if (part.ActiveId == "shatter") text += "\nFrost Nova also chills. Ice Lance doesn't.";
            text += $"\n{Inline("Socket",16)} " + Section("CHIP PASSIVES",GameUi.Mint) +
                (type == ModuleType.Ultimate ? Paint("   ·   2× included",Gold) : "");
            foreach (var roll in part.PassivesFor(type)) text += "\n" + Passive(roll,part.FittedValue(roll,type));
            text += "\n" + Paint(part.Quality.ToString(),QualityColor(part.Quality)) + $" · {part.LevelLabel}" +
                "\n" + Paint(part.Mineral.ToString(),Mineral(part.Mineral)) + $" · Output {trick.Rating(type)*part.Strength:0.#}";
            var matches = PotentialSources(_detailLoadout,_detailHost).Where(s => s.Targets(type,slot,part)).Select(s => s.Name).Distinct();
            string sources = string.Join(", ",matches);
            if (sources.Length > 0) text += Paint($"\nCan gain: {sources}",Gold);
        }
        else
        {
            text = Section($"{Trigger(slot)}   /   Empty",GameUi.Cyan) + $"\n{When(type,slot)}.\n";
            text += Paint(_detailHost.IsPracticeSample ? "Practice copies have empty sockets. Extract the trick as cargo to customize it." :
                _mission ? "Install chips aboard ship." :
                !_state.Data.WorkshopUnlocked ? "Unlock Augments after your first clear." :
                $"Loose parts: {_state.Data.Loose.Count}    Installers: {_state.Data.Installers}    Cost: 1 installer",Muted);
        }
        _info.Text = text;
        _info.ScrollToLine(0);
    }
}
