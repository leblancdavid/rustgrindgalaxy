using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using Work = GameState.Work;
using static EquipmentArt;

public partial class TrickWorkshop : ScrollContainer
{
    private readonly OptionButton _picker = new() { Name = "Host", AccessibilityName = "Trick" };
    private readonly Label _hostName = GameUi.Heading("",18);
    private readonly Label _title = GameUi.Title("");
    private readonly OptionButton _loose = new() { Name = "Loose", AccessibilityName = "Chip from bag" };
    private readonly Label _module = GameUi.Heading("",14);
    private readonly Label _tuning = GameUi.Heading("",14);
    private readonly GridContainer _output = new() { Name = "ModuleOutput", Columns = 3 };
    private readonly RichTextLabel _price = TextBlock();
    private readonly RichTextLabel _stock = TextBlock(), _details = TextBlock(), _recipe = TextBlock();
    private readonly GridContainer _bonuses = new() { Name = "ChipBonuses" };
    private readonly MovementPreview _path = new();
    private readonly Label _synergy = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart, Modulate = GameUi.Amber };
    private readonly Label _guidance = new() { Name = "Guidance", AutowrapMode = TextServer.AutowrapMode.WordSmart,
        CustomMinimumSize = new(0,40), VerticalAlignment = VerticalAlignment.Center };
    private readonly Control _wheel = new() { Name = "MineralWheel", CustomMinimumSize = new(84,76) };
    private readonly ScrollContainer _readout = new() { Name = "ChipInfo", HorizontalScrollMode = ScrollMode.Disabled,
        SizeFlagsVertical = SizeFlags.ExpandFill };
    private readonly VBoxContainer _sockets = new() { SizeFlagsVertical = SizeFlags.ExpandFill }, _tools = new();
    private readonly Dictionary<TrickTrigger,Button> _tabs = new();
    private readonly Dictionary<Work,Button> _buttons = new();
    private Button _main, _replace, _back, _pin;
    private Button[] _actions, _moduleActions;
    private Control _shortcuts;
    private GameState _state;
    private GameData Data => _state.Data;
    private string[] _hosts;
    private int[] _bindings;
    private string HostId => _hosts[_picker.Selected];
    private GearItem Gear => _state.FindGear(HostId);
    private TrickTrigger _slot;
    private Button Socket => _tabs[_slot];
    private bool OnModule => _tools.Visible;
    private Button Selection => OnModule ? _main : Socket;
    private SubmoduleItem Installed => Gear.Trick.Slots.GetValueOrDefault(_slot);
    private SubmoduleItem Candidate => Data.Loose.ElementAtOrDefault(_loose.Selected);
    // A chip picked in Inventory follows the destination. Swap chip… previews just one occupied socket.
    private bool _fromBag, _replacing, _station;
    private bool PreviewingSwap => Data.WorkshopUnlocked && (_fromBag || _replacing);
    // Selecting a chip or socket is a transfer. Only the explicit upgrade action offers purchases.
    internal bool AllowUpgrades { get; init; }
    private bool CanUpgrade => AllowUpgrades && Data.WorkshopUnlocked;
    internal (string Id, TrickTrigger? Slot)? EditedItem { get; private set; }

    private static RichTextLabel TextBlock()
    {
        var label = new RichTextLabel { BbcodeEnabled = true, FitContent = true, ScrollActive = false,
            SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        label.AddThemeFontSizeOverride("normal_font_size",14);
        return label;
    }

    public void Open(GameState state, string id, Action close, bool station = false, SubmoduleItem part = null,
        TrickTrigger? trigger = null)
    {
        _state = state;
        _station = station;
        _fromBag = part != null;
        FollowFocus = true;
        HorizontalScrollMode = ScrollMode.Disabled;
        GameUi.StickScroll(GetVScrollBar(),state.Settings);
        var rows = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill };
        rows.AddThemeConstantOverride("separation",6);
        AddChild(rows);
        var top = new HBoxContainer();
        rows.AddChild(top);
        top.AddChild(_title);
        top.AddChild(_stock);
        _back = Add(top,"Back","",close);
        _back.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
        var columns = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        columns.AddThemeConstantOverride("separation",12);
        rows.AddChild(columns);
        var left = Column(columns,344);
        var right = Column(columns,0);
        var viewport = GetViewport();
        void Focus(Control focus)
        {
            GameUi.HighlightSection(columns.GetChild<Control>(0),left.IsAncestorOf(focus));
            GameUi.HighlightSection(columns.GetChild<Control>(1),right.IsAncestorOf(focus));
        }
        viewport.GuiFocusChanged += Focus;
        TreeExiting += () => viewport.GuiFocusChanged -= Focus;
        _hostName.Name = "HostName";
        left.AddChild(_hostName);
        left.AddChild(_picker);
        left.AddChild(_module);
        var kit = state.Loadout();
        var equipped = RideOrder.Select(i => Slot(kit,i)).Where(m => m?.Trick != null).Select(m => m.InstanceId).ToArray();
        // Only a loose chip without a destination needs the trick picker.
        var tricks = id != null ? new Dictionary<string,GearItem> { [id] = state.FindGear(id) } :
            Data.Inventory.AsEnumerable().Reverse().Concat(Data.StarterTricks).Where(g => g.Trick != null).ToDictionary(g => g.Id);
        _hosts = id != null ? [id] : equipped.Concat(tricks.Keys).Distinct().ToArray();
        foreach (var key in _hosts)
        {
            var host = tricks[key];
            AddChoice(_picker,TechniqueIcon(host.Type,host.Trick.Variant),
                HostTitle(host,equipped.Contains(key)));
        }
        id ??= _hosts.FirstOrDefault(key => tricks[key].Trick.Slots.Count < 3) ?? _hosts[0];
        _picker.Select(Array.IndexOf(_hosts,id));
        _picker.ItemSelected += _ => ChangeTrick();
        _main = Add(left,"MainModule","",() =>
        {
            _main.SetPressedNoSignal(true);
            ModuleAction()?.GrabFocus();
        });
        _main.ThemeTypeVariation = "Equipment";
        _main.CustomMinimumSize = new(0,62);
        _main.ToggleMode = true;
        _main.Draw += () => DrawModule(_main);
        _main.FocusEntered += () =>
        {
            if (!OnModule) Page(true);
            else Guidance();
        };
        foreach (var slot in Enum.GetValues<TrickTrigger>())
        {
            var tab = new Button { Name = Trigger(slot), ThemeTypeVariation = "Equipment", ToggleMode = true,
                CustomMinimumSize = new(0,74), SizeFlagsVertical = SizeFlags.ExpandFill };
            _tabs.Add(slot,tab);
            left.AddChild(tab);
            tab.Draw += () => DrawSocket(tab,slot);
            tab.FocusEntered += () =>
            {
                if (_slot == slot && !_tools.Visible && !_replacing) { Guidance(); return; }
                _slot = slot;
                Page(false);
            };
            tab.Pressed += () =>
            {
                tab.SetPressedNoSignal(true);
                SocketAction()?.GrabFocus();
            };
        }
        if (_hosts.Length > 1) GameUi.InlineChoice(_picker,() => Selection.GrabFocus(),[_main,.. _tabs.Values]);

        right.AddChild(_sockets);
        right.AddChild(_tools);
        _sockets.AddChild(_loose);
        GameUi.InlineChoice(_loose,() => (FitButton() ?? Socket).GrabFocus());
        _loose.ItemSelected += _ => Refresh();
        _sockets.AddChild(_readout);
        GameUi.StickScroll(_readout.GetVScrollBar(),state.Settings);
        var info = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _readout.AddChild(info);
        _details.Name = "ChipDetails";
        _details.AddThemeConstantOverride("line_separation",2);
        info.AddChild(_details);
        _bonuses.AddThemeConstantOverride("v_separation",4);
        _bonuses.AddThemeConstantOverride("h_separation",8);
        info.AddChild(_bonuses);
        GameUi.StripeRows(_bonuses);
        info.AddChild(_path);
        var cost = new HBoxContainer();
        info.AddChild(cost);
        cost.AddChild(_wheel);
        _wheel.Draw += DrawWheel;
        cost.AddChild(_recipe);
        info.AddChild(_synergy);
        var actions = new HBoxContainer();
        _sockets.AddChild(actions);
        void ActionButton(Container row, Work op, string text)
        {
            var b = Add(row,op.ToString(),text,() => Run(op));
            if (op is Work.Install or Work.Swap or Work.Unlock or Work.Inject or Work.LevelUp) GameUi.Primary(b);
            if (op == Work.Salvage) GameUi.Danger(b);
            b.FocusEntered += () => Guidance(b.TooltipText);
            _buttons.Add(op,b);
        }
        ActionButton(actions,Work.Unlock,"Unlock Augments & Foundry   ·   Free");
        ActionButton(actions,Work.Install,"Install   ·   1 installer");
        ActionButton(actions,Work.Swap,"Swap   ·   1 extractor + 1 installer");
        ActionButton(actions,Work.Inject,"Upgrade chip");
        _replace = Add(actions,"Replace","Swap chip…",() =>
        {
            _replacing = true;
            Refresh();
            SocketAction()?.GrabFocus();
        });
        _replace.FocusEntered += () => Guidance(_replace.TooltipText);
        ActionButton(actions,Work.Extract,AllowUpgrades ? "Extract" : "Extract   ·   1 extractor");
        ActionButton(actions,Work.Salvage,"Scrap…");
        _pin = Add(actions,"PinRecipe","Pin",() =>
        {
            var message = _state.PinRecipe(Installed);
            Refresh();
            Guidance(message);
        });
        _pin.TooltipText = "Track this upgrade in Materials and on the Bridge. Pinning protects the chip from scrap.";
        _pin.FocusEntered += () => Guidance(_pin.TooltipText);
        _actions = actions.GetChildren().Cast<Button>().ToArray();
        right.AddChild(_guidance);
        _guidance.AddThemeFontSizeOverride("font_size",13);
        _synergy.AddThemeFontSizeOverride("font_size",13);
        _tools.SizeFlagsVertical = SizeFlags.ExpandFill;
        _tools.AddThemeConstantOverride("separation",6);
        var title = GameUi.Heading("MAIN MODULE",16);
        Prefix(title,"Power",20);
        _tools.AddChild(title);
        _tools.AddChild(new Label { Text = "Each level adds 10 base power to every socket.",
            AutowrapMode = TextServer.AutowrapMode.WordSmart });
        _tools.AddChild(_output);
        GameUi.StripeRows(_output);
        _price.Name = "ModulePrice";
        _tools.AddChild(_price);
        ActionButton(_tools,Work.LevelUp,"Upgrade module");
        _tools.AddChild(new HSeparator());
        _tools.AddChild(_tuning);
        var adjustments = new HBoxContainer();
        _tools.AddChild(adjustments);
        ActionButton(adjustments,Work.Speed,"Faster");
        ActionButton(adjustments,Work.Power,"Stronger");
        _moduleActions = [_buttons[Work.LevelUp],_buttons[Work.Speed],_buttons[Work.Power]];
        _shortcuts = GameUi.Shortcuts(rows,state.Settings,Shortcuts);
        _readout.GetVScrollBar().VisibilityChanged += _shortcuts.QueueRedraw;
        ListChips(part?.InstanceId);
        _slot = trigger ?? (_fromBag ? OpenSocket() : Gear.Trick.Slots.Keys.Order().FirstOrDefault());
        Page(CanUpgrade && trigger == null);
        GameUi.FollowInput(this,state.Settings,UpdateLabels);
        if (!Data.WorkshopUnlocked && Data.CompletedMissionCount > 0) _buttons[Work.Unlock].GrabFocus();
        else Selection.GrabFocus();
    }

    private static VBoxContainer Column(Container parent, int width)
    {
        var panel = new PanelContainer { CustomMinimumSize = new(width,0),
            SizeFlagsHorizontal = width == 0 ? SizeFlags.ExpandFill : SizeFlags.Fill };
        GameUi.Frame(panel);
        parent.AddChild(panel);
        var margin = new MarginContainer();
        foreach (var side in new[] { "left","right","top","bottom" })
            margin.AddThemeConstantOverride("margin_"+side,7);
        panel.AddChild(margin);
        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation",6);
        margin.AddChild(content);
        return content;
    }

    private static Button Add(Container parent,string name,string text,Action press)
    {
        var button = new Button { Name = name, Text = text, SizeFlagsHorizontal = SizeFlags.ExpandFill,
            CustomMinimumSize = new(0,34) };
        button.Pressed += press;
        parent.AddChild(button);
        return button;
    }

    private void UpdateLabels()
    {
        _title.Text = _fromBag ? "Install chip" : AllowUpgrades ? "Upgrades" : "Move chips";
        _back.Text = _station ? "Items" : "Inventory";
        string binding = string.Join(" + ",_bindings.Select(SlotLabel));
        _module.Text = (binding == "" ? "IN BAG" : $"EQUIPPED   {binding}") +
            $"     /     {Gear.Type}     ·     {Gear.Trick.Slots.Count}/3 chips";
    }

    private static string HostTitle(GearItem gear,bool equipped) =>
        $"{(equipped ? "✓ " : "")}{(gear.Synergy != null ? "∞ " : "")}{gear.Trick.Technique(gear.Type).Name}  ·  Lv {gear.Trick.Level}  ·  {gear.Rarity}";

    private void ListChips(string selected)
    {
        _loose.Clear();
        foreach (var item in Data.Loose)
            AddChoice(_loose,PartIcon(item.Active),$"{item.Active.Name}   ·   {item.Quality}   ·   Lv {item.Rank}");
        if (Data.Loose.Count == 0) return;
        int index = Data.Loose.FindIndex(s => s.InstanceId == selected);
        _loose.Select(index >= 0 ? index : Data.Loose.Count-1);
    }

    private TrickTrigger OpenSocket()
    {
        var trick = Gear.Trick;
        if (_fromBag && Candidate?.Active.Role == SubmoduleRole.Movement && trick.MovementSlot is { } existing) return existing;
        var slots = Enum.GetValues<TrickTrigger>();
        if (trick.Slots.Count < slots.Length) return slots.First(s => !trick.Slots.ContainsKey(s));
        return slots.FirstOrDefault(s => _state.RemovalBlock(trick,trick.Slots[s],replacing:true) == "");
    }

    private void ChangeTrick()
    {
        bool onSocket = Socket.HasFocus();
        if (_fromBag && (GameState.PlacementBlock(Gear.Trick,_slot,Candidate) != "" ||
            Installed is { } part && (Gear.Trick.Slots.Count < 3 ||
            _state.RemovalBlock(Gear.Trick,part,replacing:true) != ""))) _slot = OpenSocket();
        Page(_tools.Visible);
        if (onSocket) Socket.GrabFocus();
    }

    private void Page(bool tools)
    {
        _replacing = false;
        _tools.Visible = tools;
        _main.SetPressedNoSignal(tools);
        _sockets.Visible = !tools;
        Refresh();
    }

    private void FocusSocket()
    {
        if (_tools.Visible || _replacing) Page(false);
        Socket.GrabFocus();
        Guidance();
    }

    private Button FitButton()
    {
        var button = _buttons[Installed == null ? Work.Install : Work.Swap];
        return button.IsVisibleInTree() && !button.Disabled ? button : null;
    }

    private Button SocketAction()
    {
        if (_loose.IsVisibleInTree() && (!_fromBag || FitButton() == null)) return _loose;
        if (!AllowUpgrades && _buttons[Work.Extract] is { Visible:true, Disabled:false } extract) return extract;
        return _actions.FirstOrDefault(b => b.IsVisibleInTree() && !b.Disabled);
    }

    private Button ModuleAction() => _moduleActions.FirstOrDefault(b => !b.Disabled);

    private string AcceptAction(Control focus, Button action)
    {
        if (focus == Socket)
        {
            if (action == null) return "";
            if (action == _loose) return "Choose chip";
            if (action == _buttons[Work.Install]) return "Review install";
            if (action == _buttons[Work.Swap]) return "Review swap";
            if (action == _buttons[Work.Extract]) return "Review extraction";
            return "Actions";
        }
        if (focus == _main) return action == null ? "" : "Actions";
        if (focus == _picker) return "Select";
        if (focus == _loose) return FitButton() == null ? "Sockets" : "Review";
        if (focus == _replace) return "Preview swap";
        if (focus == _buttons[Work.Salvage]) return "Review scrap";
        if (focus == _buttons[Work.Install]) return "Install";
        if (focus == _buttons[Work.Swap]) return "Swap";
        if (focus == _buttons[Work.LevelUp]) return "Upgrade module";
        if (focus == _buttons[Work.Speed] || focus == _buttons[Work.Power]) return "Tune";
        if (focus == _buttons[Work.Extract] || focus == _buttons[Work.Inject]) return ((Button)focus).Text;
        return "Select";
    }

    private (string,string)[] Shortcuts(Control focus)
    {
        var settings = _state.Settings;
        bool socket = focus == Selection;
        bool left = socket || focus == _picker;
        var action = OnModule ? ModuleAction() : SocketAction();
        string horizontal = left && !_picker.Disabled ? $"Trick  {_picker.Selected+1}/{_picker.ItemCount}" :
            focus == _loose ? $"Chip  {_loose.Selected+1}/{_loose.ItemCount}" :
            focus?.GetParent() == _replace.GetParent() && _actions.Count(b => b.Visible && !b.Disabled) > 1 ? "Action" : "";
        return [(settings.AcceptHint,AcceptAction(focus,action)),("↑ ↓",socket ? "Select" : ""),("← →",horizontal),
            (settings.MenuKey(Key.Delete,JoyButton.Y),focus == Socket && CanScrapChip ? "Scrap chip" : ""),
            (settings.SideHint,!left ? "Back" : _loose.IsVisibleInTree() ? "Choose chip" : action == null ? "" : "Switch side"),
            (_station ? settings.TabHint : settings.PageHint,_main.Visible ? OnModule ? "Chips" : "Main module" : ""),
            (settings.Pad >= 0 ? "RS" : "PgUp / PgDn",_readout.GetVScrollBar().IsVisibleInTree() ? "Scroll" : ""),
            (settings.BackHint,socket || !Data.WorkshopUnlocked ? _back.Text : "Back")];
    }

    public override void _Input(InputEvent input)
    {
        var focus = GetViewport().GuiGetFocusOwner();
        int step = _station ? GameSettings.TabStep(input) : GameSettings.PageStep(input);
        if (input.IsActionPressed("ui_cancel") && focus != Selection && Data.WorkshopUnlocked) Selection.GrabFocus();
        else if (GameSettings.ScrapAction(input) && focus == Socket && CanScrapChip &&
            !input.IsActionPressed("inventory") && !input.IsActionPressed("stats")) Run(Work.Salvage);
        else if (GameSettings.SwitchSide(input))
        {
            if (focus != Selection && focus != _picker) Selection.GrabFocus();
            else if (OnModule) ModuleAction()?.GrabFocus();
            else if (_loose.IsVisibleInTree()) _loose.GrabFocus();
            else SocketAction()?.GrabFocus();
        }
        else if (_picker.Disabled && focus == Selection && GameSettings.MenuPress(input,"ui_right"))
        {
            (OnModule ? ModuleAction() : SocketAction())?.GrabFocus();
        }
        else if (step != 0 && _main.Visible)
        {
            if (_tools.Visible) FocusSocket();
            else _main.GrabFocus();
        }
        else if (_sockets.Visible && input is InputEventKey { Pressed:true, Keycode:Key.Pageup or Key.Pagedown } key)
        {
            var bar = _readout.GetVScrollBar();
            bar.Value += (key.Keycode == Key.Pageup ? -1 : 1)*bar.Page*.8;
        }
        else return;
        GetViewport().SetInputAsHandled();
    }

    private bool CanScrapChip => _buttons[Work.Salvage].IsVisibleInTree() && !_buttons[Work.Salvage].Disabled;

    internal static void ConfirmChipScrap(Control owner, SubmoduleItem chip, Action apply) =>
        GameUi.Confirm(owner,"Scrap chip",
            $"Destroy {chip.Active.Name} for 1 scrap?\nAll upgrades on this chip will be lost.\nExtract it instead to keep it in your bag.",
            "Scrap",apply);

    private void Run(Work op)
    {
        if (!_buttons[op].IsVisibleInTree() || _buttons[op].Disabled) return;
        var id = HostId;
        var slot = _slot;
        var prior = Installed;
        var incoming = Candidate?.InstanceId;
        void Apply()
        {
            string result = _state.Modify(op,id,slot,incoming,confirmed:op == Work.Salvage);
            if (_state.SaveError.Length == 0)
            {
                if (op is Work.Install or Work.Swap) _fromBag = false;
                if (op == Work.Unlock && Data.CampaignVersion > 0)
                {
                    if (!_fromBag && Installed != null) _slot = OpenSocket();
                    result = "Free Rocket Kick chip added to your bag. Choose a socket to preview a chip.";
                }
                EditedItem = (id,OnModule ? null : _slot);
            }
            if (op is Work.Install or Work.Swap or Work.Unlock or Work.Extract)
                ListChips(_state.SaveError.Length > 0 || _fromBag ? incoming : op == Work.Extract ? prior.InstanceId : null);
            Page(_tools.Visible);
            if (OnModule) (_buttons[op].Disabled ? _main : _buttons[op]).GrabFocus();
            else if (op == Work.Inject && !_buttons[op].Disabled && _state.SaveError.Length == 0) _buttons[op].GrabFocus();
            else Socket.GrabFocus();
            Guidance(result);
        }
        if (op == Work.Salvage) ConfirmChipScrap(GetParent<Control>(),prior,Apply);
        else Apply();
    }

    private static void DrawCard(Button b)
    {
        var rect = new Rect2(Vector2.Zero,b.Size);
        var accent = b.HasFocus() ? GameUi.Amber : b.ButtonPressed || b.IsHovered() ? GameUi.Cyan : new Color("425b7c");
        b.DrawRect(rect,b.HasFocus() ? new("352e3c") : b.ButtonPressed ? new("163648") : new Color("111f37"));
        b.DrawRect(rect.Grow(-1),accent,false,b.HasFocus() ? 3 : 1);
        b.DrawRect(new Rect2(0,0,5,b.Size.Y),accent);
    }

    private void DrawModule(Button b)
    {
        DrawCard(b);
        var gear = Gear;
        b.DrawTextureRect(TechniqueIcon(gear.Type,gear.Trick.Variant),new Rect2(12,b.Size.Y/2-21,42,42),false);
        b.DrawString(GameUi.Italic,new(63,24),"MAIN MODULE",fontSize:14,modulate:b.HasFocus() ? GameUi.Amber : GameUi.Cyan);
        b.DrawString(GameUi.Display,new(63,24),$"Lv {gear.Trick.Level}",HorizontalAlignment.Right,b.Size.X-76,14,GameUi.Paper);
        b.DrawString(GameUi.Body,new(63,45),$"Output {gear.Trick.Rating(gear.Type):0.#}",
            HorizontalAlignment.Left,b.Size.X-73,14,GameUi.Paper);
    }

    private void DrawSocket(Button b,TrickTrigger slot)
    {
        DrawCard(b);
        var gear = Gear;
        var part = gear.Trick.Slots.GetValueOrDefault(slot);
        var center = new Vector2(33,b.Size.Y/2);
        if (part == null) Symbol(b,"EmptySocket",center,38);
        else
        {
            DrawPart(b,center+Vector2.Up*6,part.Active,43);
            new LevelBadge(part).Draw(b,center+new Vector2(10,18));
        }
        float width = b.Size.X-75;
        float mid = b.Size.Y/2;
        var tint = b.HasFocus() ? GameUi.Amber : GameUi.Cyan;
        DrawTrigger(b,new(63,mid-24),slot,tint);
        b.DrawString(GameUi.Italic,new(86,mid-15),Trigger(slot).ToUpperInvariant(),fontSize:13,modulate:tint);
        if (part != null)
            b.DrawString(GameUi.Body,new(63,mid-15),$"Chip Lv {part.Rank}",HorizontalAlignment.Right,width,13,QualityColor(part.Quality));
        if (part != null) Symbol(b,RoleIcon(part.Active.Role),new(73,mid),19);
        b.DrawString(GameUi.Display,new(part == null ? 63 : 87,mid+5),part?.Active.Name ?? "Empty socket",HorizontalAlignment.Left,width-24,15,
            part == null ? GameUi.Muted : Mineral(part.Mineral));
        b.DrawString(GameUi.Body,new(63,mid+25),When(gear.Type,slot),HorizontalAlignment.Left,width,13,GameUi.Paper);
    }

    private void DrawWheel()
    {
        if (Installed is not { } part) return;
        var center = _wheel.Size/2;
        var tier = MineralWheel.Tier(part.Rank+1);
        Vector2 Point(int i) => center + Vector2.Up.Rotated(i*Mathf.Tau/6)*26;
        for (int i=0;i<6;i++) _wheel.DrawLine(Point(i),Point(i+1),new Color("506979"),2,true);
        for (int i=0;i<6;i++)
        {
            var mineral = MineralWheel.Order[i];
            bool needed = MineralWheel.Includes(part.Mineral,tier,mineral);
            if (mineral == part.Mineral) _wheel.DrawCircle(Point(i),12,Mineral(mineral),false,1.5f,true);
            Symbol(_wheel,mineral.ToString(),Point(i),21,needed ? Colors.White : new Color(1,1,1,.35f));
        }
    }

    internal static (string Text,bool Affordable) RecipeText(SubmoduleItem part,GameData data)
    {
        var recipe = MineralWheel.NextRecipe(part,data.TotalMinerals);
        string text = "[b][color=#ffcf82]UPGRADE COST[/color][/b]   ·   Stored / required";
        if (recipe == null) text += "\nInsufficient minerals for this Chromatic level.";
        int column = 0;
        foreach (var (mineral,cost) in recipe ?? [])
        {
            var have = data.RecoveredMinerals.GetValueOrDefault(mineral);
            text += (column++ % 2 == 0 ? "\n" : "       ") + $"{Inline(mineral.ToString())} {mineral} " +
                $"[color=#{(have >= cost ? "8aefbb" : "ff9680")}]{have} / {cost}[/color]";
        }
        return (text,recipe != null && recipe.All(pair => data.RecoveredMinerals.GetValueOrDefault(pair.Key) >= pair.Value));
    }

    private bool ShowRecipe(SubmoduleItem part)
    {
        var recipe = RecipeText(part,Data);
        _recipe.Text = recipe.Text;
        _wheel.QueueRedraw();
        _wheel.TooltipText = _recipe.GetParsedText();
        return recipe.Affordable;
    }

    private void ShowChip(SubmoduleItem shown, bool fitting, RiderStats stats, bool equipped)
    {
        var type = Gear.Type;
        var trick = Gear.Trick;
        _bonuses.Visible = shown != null;
        _path.Preview(fitting ? shown : null,type,_slot,_state.Settings.ReducedMotion);
        _synergy.Visible = Gear.Synergy != null;
        if (Gear.Synergy is { } line)
        {
            var projected = fitting && shown != null ? new TrickModule { Slots = new(trick.Slots) { [_slot] = shown } } : trick;
            _synergy.Text = line.Describe(projected);
        }
        if (shown == null)
        {
            _details.Text = $"[b]{Trigger(_slot)}   /   Empty[/b]\n{When(type,_slot)}.\n\nNo chips in your bag.";
            return;
        }
        var current = Installed;
        string heading = !fitting ? "INSTALLED" : current == null ? "INSTALL PREVIEW" : "SWAP PREVIEW";
        string text = $"[b][color=#ffcf82]{heading}   /   {Trigger(_slot)}[/color][/b]     " +
            (fitting && current != null ? $"{current.Active.Name} → " : "") +
            $"[b][color=#{Mineral(shown.Mineral).ToHtml(false)}]{shown.Active.Name}[/color][/b]\n" +
            $"[color=#{QualityColor(shown.Quality).ToHtml(false)}]{shown.Quality}[/color]   ·   {shown.Mineral}   ·   {shown.LevelLabel}\n" +
            $"[b][color=#6cf9ee]{RoleName(shown.Active.Role).ToUpperInvariant()}[/color][/b]   {When(type,_slot)}\n{shown.Active.Describe(_slot)}";
        string range = AttackRange(shown.Active,_slot,type,stats);
        if (range != "") text += $"\n[color=#6cf9ee]{range}[/color]";
        if (_slot == TrickTrigger.During)
        {
            string timing = AttackTiming(shown.Active,type,trick.Duration(type,stats.TrickSpeed(type)),stats);
            string buildup = HoldTiming(shown.Active,type,equipped && !fitting ? stats : null);
            if (timing != "" || buildup != "")
                text += "\n[color=#ffcf82]" + (timing == "" ? "" : timing+". ") + buildup + "[/color]";
        }
        if (type == ModuleType.Ultimate) text += "\nUltimate · 3× base power · 2× bonuses included";
        _details.Text = text;
        ShowBonuses(current,shown,!fitting && CanUpgrade,stats,equipped);
    }

    private static void ClearRows(GridContainer grid)
    {
        foreach (Node child in grid.GetChildren()) { grid.RemoveChild(child); child.QueueFree(); }
    }

    private static Label AddCell(GridContainer grid,string text,Color color,bool number = false)
    {
        var cell = new Label { Text = text, CustomMinimumSize = new(number ? 80 : 0,0),
            SizeFlagsHorizontal = number ? SizeFlags.Fill : SizeFlags.ExpandFill,
            HorizontalAlignment = number ? HorizontalAlignment.Right : HorizontalAlignment.Left };
        if (!number) cell.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        cell.AddThemeFontSizeOverride("font_size",14);
        cell.AddThemeColorOverride("font_color",color);
        grid.AddChild(cell);
        return cell;
    }

    private void ShowModule()
    {
        var trick = Gear.Trick;
        int level = trick.Level;
        bool max = level == int.MaxValue;
        float rating = trick.Rating(Gear.Type);
        float next = max ? rating : trick.Rating(Gear.Type,level:level+1);
        ClearRows(_output);
        AddCell(_output,"Active output",GameUi.Cyan);
        AddCell(_output,$"Lv {level}",GameUi.Muted,true);
        AddCell(_output,max ? "Max" : $"Lv {level+1}",GameUi.Cyan,true);
        void Row(string name,float strength, SubmoduleActive chip = null)
        {
            var label = AddCell(_output,name,GameUi.Paper);
            if (chip != null) Prefix(label,RoleIcon(chip.Role),17);
            AddCell(_output,$"{rating*strength:0.#}",GameUi.Muted,true);
            AddCell(_output,$"{next*strength:0.#}",GameUi.Mint,true);
        }
        Row("Module rating",1);
        foreach (var (trigger,chip) in trick.Slots.OrderBy(p => p.Key))
            Row($"{Trigger(trigger)}   /   {chip.Active.Name}",chip.Strength,chip.Active);
        long cost = Campaign.ModuleCost(level);
        var stock = Data.TotalMinerals;
        string color = stock >= cost ? "8aefbb" : "ff9680";
        _price.Text = max ? "Module level limit reached." :
            $"{Inline("Minerals")} [color=#{color}]{stock} stored / {cost} required[/color]    ·    Largest stacks first";
        var buy = _buttons[Work.LevelUp];
        buy.Text = max ? "Max level" : $"Upgrade module   ·   {cost} minerals";
        buy.TooltipText = "Increase the output rating for all three sockets. Timing stays the same.";
        GameUi.SetEnabled(buy,!max && stock >= cost);
    }

    private void ShowBonuses(SubmoduleItem current, SubmoduleItem shown, bool upgrade, RiderStats stats, bool equipped)
    {
        var type = Gear.Type;
        var trick = Gear.Trick;
        var next = upgrade ? shown with { Rank = shown.Rank+1 } : shown;
        bool compare = current != null && (upgrade || PreviewingSwap);
        ClearRows(_bonuses);
        _bonuses.Columns = compare ? 3 : 2;
        Label Cell(string text,Color color,bool number = false) => AddCell(_bonuses,text,color,number);
        Cell(upgrade ? $"Chip upgrade   /   {next.UpgradeLabel}" : $"Chip bonuses   /   {type}",GameUi.Cyan);
        if (compare) Cell("Current",GameUi.Muted,true);
        Cell(upgrade ? "Upgraded" : compare ? "After swap" : current == null ? "On install" : "Current",GameUi.Cyan,true);
        string Output(SubmoduleItem chip) => $"{chip.Strength * trick.Rating(type):0.#}";
        Prefix(Cell("Active output",GameUi.Paper),RoleIcon(next.Active.Role),18);
        if (compare) Cell(Output(current),GameUi.Muted,true);
        Cell(Output(next),compare ? ChangeColor(next.Strength-current.Strength) : GameUi.Paper,true);
        var before = current?.PassivesFor(type).ToDictionary(r => r.Id,r => (Roll:r, Amount:current.FittedValue(r,type))) ?? [];
        var after = next.PassivesFor(type).ToDictionary(r => r.Id,r => (Roll:r, Amount:next.FittedValue(r,type)));
        foreach (var key in before.Keys.Union(after.Keys))
        {
            var stat = SubmoduleCatalog.Passive(key);
            var unit = Unit(stat);
            var prior = before.GetValueOrDefault(key);
            var proposed = after.GetValueOrDefault(key);
            void Value((PassiveRoll Roll, decimal Amount) bonus, Color tint, bool showRoll)
            {
                var cell = Cell(bonus.Roll == null ? "—" : $"{bonus.Amount*stat.BonusSign:0.##}{unit}",tint,true);
                if (showRoll && bonus.Roll != null) new RollBadge(bonus.Roll).Attach(cell);
            }
            string label = stat.BonusName();
            float cap = RiderStats.Limit(key);
            float gain = (float)((proposed.Amount-prior.Amount)/100);
            if (equipped && gain != 0 && (Math.Abs(stats.Raw(key)+gain) > cap || Math.Abs(stats.Raw(key)) > cap))
            {
                gain = Math.Clamp(stats.Raw(key)+gain,-cap,cap)-stats[key];
                label += $"   ·   Capped change {gain*100*stat.BonusSign:+0.##;-0.##;0}{unit}";
            }
            Prefix(Cell(label,GameUi.Paper),"Socket",16);
            // An upgrade keeps the same roll. A swap can compare two different ones.
            if (compare) Value(prior,GameUi.Muted,true);
            Value(proposed,ChangeColor(gain*stat.BonusSign),!upgrade);
        }
    }

    private string FitBlock(SubmoduleItem part)
    {
        if (part != null && _state.RemovalBlock(Gear.Trick,part,replacing:true) is { Length: > 0 } reason) return reason;
        if (Candidate == null) return "No loose chips. Recover one on a mission or craft one at the Foundry.";
        if (part == null || PreviewingSwap)
        {
            if (GameState.PlacementBlock(Gear.Trick,_slot,Candidate) is { Length: > 0 } block) return block;
        }
        if (Data.Installers == 0) return "No installers. Craft one at the Foundry.";
        if (part != null && Data.Extractors == 0) return "No extractors. Craft one at the Foundry or choose an empty socket.";
        return "";
    }

    private void Guidance(string message = "") => _guidance.Text = message.Length > 0 ? message : DefaultGuidance();

    private string DefaultGuidance()
    {
        if (!Data.WorkshopUnlocked)
        {
            if (Data.CompletedMissionCount == 0) return "Clear one mission to unlock chip changes.";
            return Data.CampaignVersion > 0 ? "Includes Rocket Kick, two installers and one extractor." : "Includes two installers and one extractor.";
        }
        if (OnModule) return Data.TotalMinerals < Campaign.ModuleCost(Gear.Trick.Level)
            ? $"Need {Campaign.ModuleCost(Gear.Trick.Level)-Data.TotalMinerals} more minerals of any type."
            : "Select a chip on the left to upgrade just that chip.";
        var part = Installed;
        if (part == null || PreviewingSwap)
        {
            if (FitBlock(part) is { Length: > 0 } reason) return reason;
            return part == null ? $"Install {Candidate.Active.Name} in {Gear.Trick.Technique(Gear.Type).Name} • {Trigger(_slot)}." :
                $"{part.Active.Name} returns to your bag with its upgrades. {Candidate.Active.Name} takes its place.";
        }
        if (_state.RemovalBlock(Gear.Trick,part) is { Length: > 0 } block) return block;
        if (Data.Extractors == 0) return "Craft an extractor at the Foundry to remove or swap this chip.";
        if (!AllowUpgrades) return "Extract returns this chip to your bag with all its upgrades.";
        if (_bindings.Length > 0) return "Equipped chips are protected. Extract to keep this chip and its upgrades.";
        if (_buttons[Work.Salvage].Disabled) return "Protected from scrap. Extract keeps the chip and all upgrades.";
        if (Data.Loose.Count == 0) return "Extract keeps this chip. To swap, recover a loose chip or craft one at the Foundry.";
        if (Data.Installers == 0) return "Craft an installer at the Foundry to swap. Extract keeps this chip.";
        return "Extract keeps the chip. Scrapping destroys it for 1 scrap.";
    }

    private void Refresh()
    {
        var trick = Gear.Trick;
        var type = Gear.Type;
        var part = Installed;
        bool locked = !Data.WorkshopUnlocked;
        bool fitting = part == null || PreviewingSwap;
        var shown = fitting ? Candidate : part;
        bool removable = part != null && _state.RemovalBlock(trick,part) == "";
        string fitBlock = FitBlock(part);
        var kit = _state.Loadout();
        var stats = new RiderStats();
        _bindings = RideOrder.Where(i => Slot(kit,i)?.InstanceId == HostId).ToArray();
        stats.Resolve(_bindings.Length > 0 ? kit : kit.WithModule(Gear.Build()));
        _picker.SetItemText(_picker.Selected,HostTitle(Gear,_bindings.Length > 0));
        _picker.Visible = _hosts.Length > 1 && _fromBag;
        GameUi.SetEnabled(_picker,_picker.Visible);
        _hostName.Visible = !_picker.Visible;
        _hostName.Text = trick.Technique(type).Name;
        UpdateLabels();
        _stock.Text = $"[center]{Inline("Installer",22)} Installers  {Data.Installers}       " +
            $"{Inline("Extractor",22)} Extractors  {Data.Extractors}       {Inline("Tuner",22)} Tuners  {Data.Tuners}[/center]";
        _main.Visible = CanUpgrade;
        _main.AccessibilityName = $"Main module: {trick.Technique(type).Name}, level {trick.Level}";
        _main.AccessibilityDescription = $"Output {trick.Rating(type):0.#}. Upgrade the module or tune its speed and output.";
        _main.QueueRedraw();
        foreach (var (slot,tab) in _tabs)
        {
            var chip = trick.Slots.GetValueOrDefault(slot);
            tab.AccessibilityName = $"{Trigger(slot)}: {chip?.Active.Name ?? "Empty"}";
            tab.AccessibilityDescription = $"{When(type,slot)}. " + (chip == null ? "" : $"{RoleName(chip.Active.Role)}. {chip.Describe(type)}");
            tab.SetPressedNoSignal(!OnModule && slot == _slot);
            tab.QueueRedraw();
        }
        _loose.Visible = fitting && !_fromBag && !locked && Data.Loose.Count > 1;
        if (OnModule) ShowModule();
        else ShowChip(shown,fitting,stats,_bindings.Length > 0);
        _readout.ScrollVertical = 0;
        bool upgrade = CanUpgrade && !fitting;
        _wheel.GetParent<Control>().Visible = upgrade;
        bool affordable = !OnModule && upgrade && ShowRecipe(part);
        void Set(Work op, bool visible, bool enabled)
        {
            var b = _buttons[op];
            b.Visible = visible;
            GameUi.SetEnabled(b,enabled);
        }
        Set(Work.Unlock,locked,Data.CompletedMissionCount > 0);
        _buttons[Work.Unlock].Text = Data.CompletedMissionCount > 0 ? "Unlock Augments & Foundry   ·   Free" : "Locked   /   Clear one mission";
        Set(Work.Install,!locked && part == null,fitBlock == "");
        Set(Work.Swap,PreviewingSwap && part != null,fitBlock == "");
        _replace.Visible = !locked && !fitting;
        _pin.Visible = upgrade;
        _pin.Text = Data.PinnedChip==part?.InstanceId ? "Unpin" : "Pin";
        GameUi.SetEnabled(_replace,fitBlock == "");
        _replace.TooltipText = fitBlock != "" ? fitBlock : "Preview a replacement. A swap returns the current chip to your bag.";
        Set(Work.Inject,upgrade,affordable);
        Set(Work.Extract,_replace.Visible,removable && Data.Extractors > 0);
        Set(Work.Salvage,upgrade && _bindings.Length == 0,
            upgrade && _state.ChipScrapBlock(Gear,part,kit) == "");
        _buttons[Work.Inject].TooltipText = "Spend the listed minerals to upgrade this chip by one level.";
        _buttons[Work.Salvage].TooltipText = "Destroy this chip and all its upgrades for 1 scrap. Requires confirmation.";
        _buttons[Work.Extract].TooltipText = "Spend 1 extractor to return this chip to your bag with all upgrades.";
        if (removable && Gear.Synergy is { } line && line.Missing(trick) == "" &&
            line.Missing(trick,_slot) is { Length: > 0 } requirement)
        {
            string warning = $" Disables {line.Name} until you restore a {requirement}.";
            _buttons[Work.Extract].TooltipText += warning;
            _buttons[Work.Salvage].TooltipText += warning;
        }
        _tuning.Text = $"TUNING   /   {trick.Duration(type,stats.TrickSpeed(type)):0.00}s" +
            (type == ModuleType.Grab ? " minimum" : "") + "   ·   1 tuner per step";
        foreach (int direction in new[] { -1,1 })
        {
            int n = trick.Tune + direction;
            var op = direction < 0 ? Work.Speed : Work.Power;
            _buttons[op].Text = Math.Abs(n) > 2 ? $"{op} limit reached" :
                $"{(direction < 0 ? "Faster" : "Stronger")} → Output {trick.Rating(type,n):0} · {trick.Duration(type,stats.TrickSpeed(type),n):0.00}s";
            Set(op,!locked,Data.Tuners > 0 && Math.Abs(n) <= 2);
        }
        Guidance();
        _shortcuts.QueueRedraw();
        GameUi.FocusLine(true,false,[_picker,_main,.. _tabs.Values]);
        var last = _tabs[TrickTrigger.OnComplete];
        last.FocusNeighborBottom = last.GetPathTo(last);
        var buy = _buttons[Work.LevelUp];
        var speed = _buttons[Work.Speed];
        var power = _buttons[Work.Power];
        GameUi.FocusLine(true,false,buy,speed.Disabled ? power : speed);
        GameUi.FocusLine(false,false,speed,power);
        buy.FocusNeighborLeft = buy.GetPathTo(_main);
        speed.FocusNeighborLeft = speed.GetPathTo(_main);
        if (speed.Disabled) power.FocusNeighborLeft = power.GetPathTo(_main);
        power.FocusNeighborTop = power.GetPathTo(buy.Disabled ? _main : buy);
        GameUi.FocusLine(false,true,_actions);
        _loose.FocusNeighborBottom = _loose.GetPathTo(FitButton() ?? Socket);
        foreach (var action in _actions)
        {
            action.FocusNeighborTop = action.GetPathTo(_loose.Visible ? _loose : Socket);
            action.FocusNeighborBottom = action.GetPathTo(Socket);
        }
    }
}
