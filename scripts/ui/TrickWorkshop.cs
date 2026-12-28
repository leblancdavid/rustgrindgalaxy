using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using Work = GameState.Work;

public partial class TrickWorkshop : ScrollContainer
{
    private readonly VBoxContainer _rows = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly Label _header = GameUi.Title("Augments");
    private readonly Label _module = GameUi.Heading("",16);
    private readonly RichTextLabel _stock = new() { BbcodeEnabled = true, FitContent = true, ScrollActive = false };
    private readonly Control _wheel = new() { Name = "MineralWheel", CustomMinimumSize = new(0,124) };
    private SubmoduleItem _wheelPart;
    private readonly Label _guidance = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart, Modulate = new Color("afc5de") };
    private readonly VBoxContainer _sockets = new(), _tools = new();
    private Button _manage, _tune;
    private Control _shortcuts;
    private bool _station;
    private readonly Label _status = new() { Modulate = new Color("ffcf82"), AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private readonly RichTextLabel _details = new() { BbcodeEnabled = true, FitContent = true, ScrollActive = false };
    private readonly OptionButton _loose = new() { Name = "Loose", AccessibilityName = "Loose part" };
    private readonly OptionButton _picker = new() { Name = "Host", AccessibilityName = "Module" };
    private readonly Dictionary<Work, Button> _buttons = new();
    private readonly Dictionary<TrickTrigger, Button> _tabs = new();
    private TrickTrigger _slot;
    private GameState _state;
    private string _id;
    public string HostId => _id;
    internal TrickTrigger SelectedTrigger => _slot;
    private GameData Data => _state.Data;
    private GearItem Gear => _state.FindGear(_id);

    public void Open(GameState state, string id, Action close, bool station = false, SubmoduleItem part = null,
        TrickTrigger? trigger = null)
    {
        _state = state;
        _station = station;
        _id = id;
        FollowFocus = true;
        _rows.AddThemeConstantOverride("separation",6);
        _details.AddThemeConstantOverride("line_separation",2);
        HorizontalScrollMode = ScrollMode.Disabled;
        GameUi.StickScroll(GetVScrollBar(),state.Settings);
        AddChild(_rows);
        HBoxContainer Row(VBoxContainer parent)
        {
            var row = new HBoxContainer();
            parent.AddChild(row);
            return row;
        }
        Button Add(Container row, string text, Action press)
        {
            var button = new Button { Text = text, SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new(0,34) };
            button.Pressed += press;
            row.AddChild(button);
            return button;
        }
        void Actions(VBoxContainer parent, params Work[] ops)
        {
            var row = Row(parent);
            foreach (var op in ops)
            {
                var button = Add(row, op.ToString(), () => Run(op));
                if (op is Work.Install or Work.Unlock or Work.Inject) GameUi.Primary(button);
                if (op == Work.Salvage) GameUi.Danger(button);
                button.Name = op.ToString();
                _buttons.Add(op, button);
            }
        }
        var top = Row(_rows);
        top.AddChild(_header);
        _module.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _module.HorizontalAlignment = HorizontalAlignment.Center;
        top.AddChild(_module);
        var back = Add(top,"",close);
        GameUi.BackHint(back,state.Settings,station ? "Deck" : "Inventory");
        back.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
        back.Name = "Back";
        var columns = Row(_rows);
        columns.AddThemeConstantOverride("separation",18);
        VBoxContainer Column(int width)
        {
            var panel = new PanelContainer { CustomMinimumSize = new(width,340),
                SizeFlagsHorizontal = width == 0 ? SizeFlags.ExpandFill : SizeFlags.Fill };
            GameUi.Frame(panel);
            columns.AddChild(panel);
            var margin = new MarginContainer();
            foreach (var side in new[] { "left","right","top","bottom" })
                margin.AddThemeConstantOverride("margin_"+side,10);
            panel.AddChild(margin);
            var content = new VBoxContainer();
            content.AddThemeConstantOverride("separation",7);
            margin.AddChild(content);
            return content;
        }
        var sockets = Column(285);
        var body = Column(0);
        var hosts = Data.Inventory.AsEnumerable().Reverse().Concat(Data.StarterTricks).Where(g => g.Trick != null).ToArray();
        var picker = _picker;
        GameUi.InlineChoice(picker,() => _tabs[_slot].GrabFocus());
        GameUi.SetEnabled(picker,hosts.Length > 1);
        var equipped = state.Loadout().GetAllModules().Select(m => m.InstanceId).ToHashSet();
        foreach (var host in hosts)
            EquipmentArt.AddChoice(picker,EquipmentArt.TechniqueIcon(host.Type,host.Trick.Variant),
                $"{(equipped.Contains(host.Id) ? "✓  " : "")}{(host.Synergy != null ? "∞ " : "")}{host.Trick.Technique(host.Type).Name}  ·  Lv {host.Trick.Level}  ·  {host.Rarity}");
        picker.Select(Array.FindIndex(hosts,h => h.Id == id));
        picker.ItemSelected += i =>
        {
            _id = hosts[i].Id;
            _slot = Gear.Trick.Slots.Keys.Order().FirstOrDefault();
            Page(_tools.Visible);
        };
        sockets.AddChild(GameUi.Heading("TRICK MODULE",14));
        sockets.AddChild(picker);
        sockets.AddChild(GameUi.Heading("TRIGGERS",14));
        body.AddChild(_stock);
        var pages = Row(body);
        _manage = Add(pages,"Socket",() => Page(false));
        _tune = Add(pages,"Tuning",() => Page(true));
        _manage.ToggleMode = _tune.ToggleMode = true;
        _manage.FocusEntered += () => { if (_tools.Visible) Page(false); };
        _tune.FocusEntered += () => { if (_sockets.Visible) Page(true); };
        GameUi.Tab(_manage);
        GameUi.Tab(_tune);
        body.AddChild(_sockets);
        body.AddChild(_tools);
        foreach (var slot in Enum.GetValues<TrickTrigger>())
        {
            void Preview()
            {
                if (_slot == slot && _sockets.Visible) return;
                _slot = slot;
                Page(false);
            }
            var tab = Add(sockets,"",() =>
            {
                Preview();
                _tabs[slot].SetPressedNoSignal(true);
                SocketAction()?.GrabFocus();
            });
            tab.FocusEntered += Preview;
            tab.ToggleMode = true;
            tab.ExpandIcon = true;
            tab.Alignment = HorizontalAlignment.Left;
            tab.AddThemeConstantOverride("icon_max_width",33);
            tab.AddThemeConstantOverride("h_separation",10);
            _tabs.Add(slot,tab);
        }
        GameUi.FocusLine(true,false,[picker,.. _tabs.Values]);
        _wheel.Draw += DrawWheel;
        sockets.AddChild(_wheel);
        GameUi.InlineChoice(_loose,() =>
        {
            var install = _buttons[Work.Install];
            if (install.IsVisibleInTree() && !install.Disabled) install.GrabFocus();
            else _tabs[_slot].GrabFocus();
        });
        _sockets.AddChild(_loose);
        _loose.ItemSelected += _ => Refresh();
        _sockets.AddChild(_details);
        Actions(_sockets, Work.Unlock);
        Actions(_sockets,Work.Inject, Work.Extract, Work.Install, Work.Salvage);
        _sockets.AddChild(_guidance);
        _tools.AddChild(new Label { Text = "1 tuner per step   /   Choose an output and duration." });
        Actions(_tools,Work.Speed, Work.Power);
        var footer = Row(_rows);
        _status.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        footer.AddChild(_status);
        _shortcuts = GameUi.Shortcuts(footer,state.Settings,focus =>
        {
            string pages = station ? state.Settings.TabHint : state.Settings.PageHint;
            string tabs = Data.WorkshopUnlocked ? "Socket / Tuning" : "";
            string back = station ? "Deck" : "Inventory";
            if (_status.Visible) return [(pages,tabs),(state.Settings.BackHint,back)];
            bool trigger = focus is Button b && _tabs.ContainsValue(b);
            string change = focus == picker ? $"Module   {picker.Selected+1}/{picker.ItemCount}" :
                focus == _loose ? $"Part   {_loose.Selected+1}/{_loose.ItemCount}" : "";
            string action = trigger ? SocketActionHint() : focus == picker ? "Triggers" :
                focus == _loose ? (_buttons[Work.Install].Disabled ? "Triggers" : "Go to Install") : "Select";
            return [(pages,tabs),(state.Settings.SideHint,CanSwitchSide() ? "Switch side" : ""),("↑ ↓",trigger ? "Trigger" : ""),
                ("← →",change),(state.Settings.AcceptHint,action),
                (state.Settings.BackHint,back)];
        });
        _shortcuts.CustomMinimumSize = new(284,20);
        _shortcuts.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _slot = trigger ?? Gear.Trick.Slots.Keys.Order().FirstOrDefault();
        Page(false);
        if (part != null)
        {
            _loose.Select(Data.Loose.IndexOf(part));
            _slot = Enum.GetValues<TrickTrigger>().FirstOrDefault(s => !Gear.Trick.Slots.ContainsKey(s));
            Refresh(Gear.Trick.Slots.Count == 3 ? "All sockets filled. Extract a part to make room." : "Preview   /   Install to confirm.");
        }
        if (!Data.WorkshopUnlocked && Data.CompletedMissionCount > 0) _buttons[Work.Unlock].GrabFocus();
        else if (part != null && _buttons[Work.Install] is { Visible:true, Disabled:false } install) install.GrabFocus();
        else _tabs[_slot].GrabFocus();
    }

    private Button SocketAction()
    {
        if (_loose.Visible && _loose.ItemCount > 1 && Data.WorkshopUnlocked) return _loose;
        foreach (var op in new[] { Work.Unlock, Work.Install, Work.Inject, Work.Extract, Work.Salvage })
            if (_buttons[op] is { Visible:true, Disabled:false } button) return button;
        return null;
    }

    private string SocketActionHint()
    {
        var action = SocketAction();
        if (action == null) return "";
        if (action == _loose) return "Choose part";
        return action == _buttons[Work.Inject] ? "Go to Upgrade" : $"Go to {action.Name}";
    }

    private bool CanSwitchSide() => Data.WorkshopUnlocked || SocketAction() != null;

    public override void _Input(InputEvent input)
    {
        if (GameSettings.SwitchSide(input) && CanSwitchSide())
        {
            var focus = GetViewport().GuiGetFocusOwner();
            bool left = focus == _picker || focus is Button b && _tabs.ContainsValue(b);
            (left ? SocketAction() ?? _manage : _tabs[_slot]).GrabFocus();
            GetViewport().SetInputAsHandled();
            return;
        }
        int step = _station ? GameSettings.TabStep(input) : GameSettings.PageStep(input);
        if (step == 0 || !Data.WorkshopUnlocked) return;
        GetViewport().SetInputAsHandled();
        if (_tools.Visible) _tabs[_slot].GrabFocus();
        else _tune.GrabFocus();
    }

    private void Page(bool tools)
    {
        _tools.Visible = _tune.ButtonPressed = tools;
        _sockets.Visible = _manage.ButtonPressed = !tools;
        Refresh();
    }

    private void DrawWheel()
    {
        if (_wheelPart == null) return;
        var center = _wheel.Size / 2;
        var tier = MineralWheel.Tier(_wheelPart.Rank + 1);
        Vector2 Point(int i) => center + Vector2.Up.Rotated(i * Mathf.Tau / 6) * 43;
        for (int i = 0; i < 6; i++)
            _wheel.DrawLine(Point(i),Point(i+1),new Color("506979"),2,true);
        for (int i = 0; i < 6; i++)
        {
            var mineral = MineralWheel.Order[i];
            bool needed = MineralWheel.Includes(_wheelPart.Mineral,tier,mineral);
            var color = needed ? EquipmentArt.Mineral(mineral) : GameUi.Muted.Darkened(.35f);
            var pos = Point(i);
            if (mineral == _wheelPart.Mineral) _wheel.DrawCircle(pos,15,color,false,1.5f,true);
            EquipmentArt.Symbol(_wheel,mineral.ToString(),pos,24,needed ? Colors.White : new Color(1,1,1,.35f));
            bool left = i >= 4;
            _wheel.DrawString(GameUi.Body,pos + new Vector2(left ? -88 : 17,5),mineral.ToString(),
                left ? HorizontalAlignment.Right : HorizontalAlignment.Left,71,14,color);
        }
        _wheel.DrawString(GameUi.Display,center+new Vector2(-33,5),"NEXT",HorizontalAlignment.Center,66,12,GameUi.Muted);
    }

    private void Run(Work op)
    {
        if (op == Work.Salvage)
        {
            var id = _id;
            var slot = _slot;
            if (!Gear.Trick.Slots.TryGetValue(slot,out var part)) return;
            GameUi.Confirm(GetParent<Control>(),"Salvage part",
                $"Destroy {part.Active.Name} for 1 scrap?\nAll upgrades on this part will be lost.\nExtract it instead to keep it in inventory.",
                "Salvage",() =>
            {
                Refresh(_state.Modify(op,id,slot,confirmed:true));
                _tabs[slot].GrabFocus();
            });
            return;
        }
        var looseId = Data.Loose.ElementAtOrDefault(_loose.Selected)?.InstanceId;
        var result = _state.Modify(op, _id, _slot, looseId);
        if (op == Work.Unlock && Data.WorkshopUnlocked && Data.CampaignVersion > 0 && Gear.Trick.Slots.Count < 3)
        {
            _slot = Enum.GetValues<TrickTrigger>().First(s => !Gear.Trick.Slots.ContainsKey(s));
            Refresh();
            _loose.Select(Data.Loose.Count-1);
            Refresh("Free part   /   Preview Rocket Kick. Choose Install to fit it, or keep it for another trick.");
            _buttons[Work.Install].GrabFocus();
            return;
        }
        Refresh(result);
        if (!_buttons[op].Visible || _buttons[op].Disabled)
            (_tools.Visible ? _tune : _tabs[_slot]).GrabFocus();
    }

    private void Refresh(string message = "")
    {
        var trick = Gear.Trick;
        var type = Gear.Type;
        var sub = trick.Slots.GetValueOrDefault(_slot);
        var locked = !Data.WorkshopUnlocked;
        var loadout = _state.Loadout();
        var stats = new RiderStats();
        stats.Resolve(loadout);
        var speed = stats.TrickSpeed(type);
        _module.Text = $"{trick.Technique(type).Name}   Lv {trick.Level}    /    Output {trick.Rating(type):0}   ·   {trick.Duration(type, speed):0.00}s" +
            (type == ModuleType.Grab ? " + hold" : "");
        _stock.Text = $"{EquipmentArt.Inline("Extractor",22)} Extractors  {Data.Extractors}      " +
            $"{EquipmentArt.Inline("Installer",22)} Installers  {Data.Installers}      " +
            $"{EquipmentArt.Inline("Tuner",22)} Tuners  {Data.Tuners}      Tune {trick.Tune:+0;-0;0}";
        if (Gear.Synergy is { } synergy)
            _stock.Text += $"\n[color=#ffcf82]Synergy   /   {synergy.Describe(trick)}[/color]";
        _status.Text = message;
        _tune.GetParent<Control>().Visible = !locked;
        static string PartName(SubmoduleItem item) => item.Active.Name + (item.Rank > 0 ? $"  ·  Level {item.Rank}" : "");
        foreach (var (slot, button) in _tabs)
        {
            string trigger = EquipmentArt.Trigger(slot);
            var part = trick.Slots.GetValueOrDefault(slot);
            button.Text = part == null ? $"{trigger}   /   Empty" :
                $"{trigger}   /   Level {part.Rank}\n{part.Active.Name}";
            button.TooltipText = part?.Describe(type) ?? "";
            button.Icon = part == null ? EquipmentArt.Icon("EmptySocket") : EquipmentArt.PartIcon(part.Active);
            button.CustomMinimumSize = new(0,56);
            button.ButtonPressed = slot == _slot;
            button.ClipText = true;
        }
        var index = Math.Max(0, _loose.Selected);
        _loose.Clear();
        foreach (var item in Data.Loose)
            EquipmentArt.AddChoice(_loose,EquipmentArt.PartIcon(item.Active),
                $"Inventory: {item.Mineral} · {PartName(item)} · {item.Quality}");
        if (Data.Loose.Count > 0) _loose.Select(Math.Min(index, Data.Loose.Count - 1));
        _loose.Visible = sub == null && Data.Loose.Count > 0;
        GameUi.SetEnabled(_loose,Data.Loose.Count > 1);
        var shown = sub ?? Data.Loose.ElementAtOrDefault(_loose.Selected);
        _wheelPart = shown;
        _wheel.Visible = shown != null && _sockets.Visible;
        _wheel.QueueRedraw();
        bool affordable = false;
        _details.Text = "Empty socket   /   Craft a part at the Foundry or recover one on a mission.";
        if (shown != null)
        {
            bool preview = !locked && sub != null;
            var next = shown with { Rank = shown.Rank + 1 };
            string Output(SubmoduleItem s) => $"{s.Strength * trick.Rating(type):0.#}";
            bool equipped = loadout.GetAllModules().Any(m => m.InstanceId == _id);
            var color = EquipmentArt.QualityColor(shown.Quality);
            var text = $"[color=#{color.ToHtml(false)}]{shown.Quality}[/color]   ·   {shown.Mineral}   ·   {shown.Active.Role}   ·   {shown.UpgradeLabel}    Output {Output(shown)}";
            if (preview) text += $" → {Output(next)}";
            if (type == ModuleType.Ultimate) text += "\nUltimate slot only · 3× base power · 2× passives (included)";
            text += $"\n[b][color=#79eff4]{EquipmentArt.Trigger(_slot).ToUpperInvariant()}   /   {shown.Active.Name}[/color][/b]\n{shown.Active.Describe(_slot)}";
            if (type == ModuleType.Grab && _slot == TrickTrigger.During)
            {
                string timing = EquipmentArt.AttackTiming(shown.Active,type,trick.Duration(type,speed),stats);
                text += "\n[color=#ffcf82]Hold through reach." + (timing == "" ? "" : " "+timing+".") + "[/color]";
            }
            if (shown.Passives.Length > 0) text += "\n[b][color=#8aefbb]PASSIVE BONUSES[/color][/b]";
            foreach (var roll in shown.PassivesFor(type))
            {
                var stat = SubmoduleCatalog.Passive(roll.Id);
                var unit = EquipmentArt.Unit(stat);
                text += $"\n{stat.Stat}   [color=#8aefbb]{shown.FittedValue(roll,type):+0.##;-0.##}{unit}";
                if (preview) text += $" → {next.FittedValue(roll,type):+0.##;-0.##}{unit}";
                text += "[/color]";
                var cap = RiderStats.Limit(roll.Id);
                float gain = (float)((next.FittedValue(roll,type) - shown.FittedValue(roll,type)) / 100);
                if (cap < .85f || Math.Abs(stats[roll.Id]) >= cap)
                    text += $"    Limit {(stat.Maximum < 0 ? -cap : cap)*100:0}{unit} · equipped {stats[roll.Id]*100:0.##}{unit}";
                if (preview && equipped && Math.Abs(stats.Raw(roll.Id) + gain) > cap)
                    text += $" · effective change {Math.Max(0, cap - Math.Abs(stats[roll.Id])) * Math.Sign(gain) * 100:0.##}{unit}";
            }
            var recipe = MineralWheel.NextRecipe(shown,Data.TotalMinerals);
            affordable = recipe != null && recipe.All(pair => Data.RecoveredMinerals.GetValueOrDefault(pair.Key) >= pair.Value);
            text += $"\n[b][color=#ffcf82]NEXT   /   {next.UpgradeLabel}[/color][/b]     {EquipmentArt.Inline("Minerals")} Minerals   ·   stored / cost";
            if (recipe == null) text += "\nInsufficient minerals for this Chromatic level.";
            int column = 0;
            foreach (var (mineral, cost) in recipe ?? [])
            {
                var have = Data.RecoveredMinerals.GetValueOrDefault(mineral);
                text += (column++ % 3 == 0 ? "\n" : "     ") + $"{EquipmentArt.Inline(mineral.ToString())} {mineral} " +
                    $"[color=#{(have >= cost ? "8aefbb" : "ff9680")}]{have} / {cost}[/color]";
            }
            _wheel.TooltipText = recipe == null ? "" : $"Minerals for {next.UpgradeLabel} · Stored / cost\n" +
                string.Join("\n",recipe.Select(pair => $"{pair.Key}: {Data.RecoveredMinerals.GetValueOrDefault(pair.Key)} / {pair.Value}"));
            _details.Text = text;
        }
        void Set(Work op, string label, bool enabled, bool visible = true)
        {
            var button = _buttons[op];
            button.Text = label;
            GameUi.SetEnabled(button,enabled);
            button.Visible = visible && (op == Work.Unlock ? locked : !locked);
        }
        Set(Work.Unlock, Data.CompletedMissionCount > 0 ? "Unlock Augments & Foundry   ·   Free" : "Locked   /   Clear one mission", Data.CompletedMissionCount > 0);
        Set(Work.Inject, "Upgrade", sub != null && affordable, sub != null);
        _buttons[Work.Inject].TooltipText = _wheel.TooltipText;
        bool removable = trick.Slots.Count > 1 && sub?.InstanceId is not ("basic-Flip" or "basic-Grind");
        Set(Work.Extract, "Extract · 1 tool", Data.Extractors > 0 && removable, sub != null);
        Set(Work.Install, "Install · 1 installer", Data.Installers > 0 && shown != null, sub == null);
        Set(Work.Salvage, "Salvage · +1 scrap", removable && sub != null &&
            !_state.Protected(sub.InstanceId) && !Data.Locked.Contains(_id), sub != null);
        _buttons[Work.Salvage].TooltipText = "Destroy this part and its upgrades for one scrap. Requires confirmation.";
        _buttons[Work.Extract].TooltipText = "Use one extractor to move the part to inventory. It keeps its level.";
        _guidance.Text = locked ? (Data.CampaignVersion > 0 ? "Includes Rocket Kick, two installers and an extractor." : "") :
            sub == null ? "Trick bonuses adapt to this module. Craft parts and installers at the Foundry."
            : !removable ? "Starter effects and the last part stay installed."
            : "Extract keeps the part. Salvage destroys it. Craft tools at the Foundry.";
        if (!locked && removable && sub != null && Gear.Synergy is { } line && line.Missing(trick) == "" &&
            line.Missing(trick,_slot) is { Length: > 0 } requirement)
            _guidance.Text = $"Removing this part disables {line.Name} until you restore a {requirement}.";
        foreach (int direction in new[] { -1, 1 })
        {
            int n = trick.Tune + direction;
            var op = direction < 0 ? Work.Speed : Work.Power;
            Set(op, Math.Abs(n) > 2 ? $"{op} limit reached" :
                $"{(direction < 0 ? "Faster" : "Stronger")} → Output {trick.Rating(type, n):0} · {trick.Duration(type, speed, n):0.00}s",
                Data.Tuners > 0 && Math.Abs(n) <= 2);
        }
        _status.Visible = _status.Text.Length > 0;
        _shortcuts.SizeFlagsHorizontal = _status.Visible ? SizeFlags.Fill : SizeFlags.ExpandFill;
        _shortcuts.QueueRedraw();
        GameUi.FocusLine(false,true,_manage,_tune);
        GameUi.FocusLine(false,false,_buttons[Work.Inject],_buttons[Work.Extract],_buttons[Work.Install],_buttons[Work.Salvage]);
        GameUi.FocusLine(false,true,_buttons[Work.Speed],_buttons[Work.Power]);
        var selected = _tabs[_slot];
        var action = SocketAction();
        selected.FocusNeighborRight = action != null ? selected.GetPathTo(action) : "";
        if (action != null) action.FocusNeighborLeft = action.GetPathTo(selected);
    }
}
