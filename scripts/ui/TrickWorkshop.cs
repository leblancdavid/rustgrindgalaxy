using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using Work = GameState.Work;

public partial class TrickWorkshop : ScrollContainer
{
    private readonly VBoxContainer _rows = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly Label _header = new() { Modulate = new Color("5cefff") };
    private readonly Label _stock = new() { Modulate = new Color("afc5de") };
    private readonly Label _guidance = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart, Modulate = new Color("afc5de") };
    private readonly VBoxContainer _sockets = new(), _tools = new();
    private Button _manage, _tune;
    private readonly Label _status = new() { Modulate = new Color("ffcf82"), AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private readonly Label _details = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private readonly OptionButton _loose = new() { Name = "Loose", FitToLongestItem = false };
    private readonly Dictionary<Work, Button> _buttons = new();
    private readonly Dictionary<TrickTrigger, Button> _tabs = new();
    private TrickTrigger _slot;
    private GameState _state;
    private string _id;
    private bool _confirm;
    private GameData Data => _state.Data;
    private GearItem Gear => _state.FindGear(_id);

    public void Open(GameState state, string id, Action close)
    {
        _state = state;
        _id = id;
        FollowFocus = true;
        _rows.AddThemeConstantOverride("separation",10);
        _header.AddThemeFontSizeOverride("font_size",18);
        _stock.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        HorizontalScrollMode = ScrollMode.Disabled;
        AddChild(_rows);
        HBoxContainer Row(VBoxContainer parent)
        {
            var row = new HBoxContainer();
            parent.AddChild(row);
            return row;
        }
        Button Add(HBoxContainer row, string text, Action press)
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
                button.Name = op.ToString();
                _buttons.Add(op, button);
            }
        }
        var top = Row(_rows);
        _header.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        top.AddChild(_header);
        var back = Add(top, "Inventory [Esc]", close);
        back.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
        back.Name = "Back";
        _rows.AddChild(_stock);
        Actions(_rows, Work.Unlock);
        var pages = Row(_rows);
        _manage = Add(pages,"Submodules",() => Page(false));
        _tune = Add(pages,"Tools & tuning",() => Page(true));
        _manage.ToggleMode = _tune.ToggleMode = true;
        _rows.AddChild(_sockets);
        _rows.AddChild(_tools);
        var tabs = Row(_sockets);
        foreach (var slot in Enum.GetValues<TrickTrigger>())
            _tabs.Add(slot, Add(tabs, "", () => { _slot = slot; Refresh(); }));
        _sockets.AddChild(_loose);
        _loose.ItemSelected += _ => Refresh();
        _sockets.AddChild(_details);
        Actions(_sockets,Work.Refine, Work.Inject, Work.Extract, Work.Install, Work.Salvage);
        _sockets.AddChild(_guidance);
        _tools.AddChild(new Label { Text = "TOOLS   /   Extractors remove a part intact. Installers fit a loose part into an empty slot." });
        Actions(_tools,Work.BuyExtractor, Work.BuyInstaller);
        _tools.AddChild(new Label { Text = "\nTUNING   /   Spend one tuner to change trick speed and output together." });
        Actions(_tools,Work.Speed, Work.Power);
        _rows.AddChild(_status);
        _slot = Gear.Trick.Slots.Keys.FirstOrDefault();
        Page(false);
        _tabs[_slot].GrabFocus();
    }

    private void Page(bool tools)
    {
        _tools.Visible = _tune.ButtonPressed = tools;
        _sockets.Visible = _manage.ButtonPressed = !tools;
        _manage.Modulate = tools ? Colors.White : new Color("66eaff");
        _tune.Modulate = tools ? new Color("66eaff") : Colors.White;
        Refresh();
    }

    private void Run(Work op)
    {
        if (op == Work.Salvage && !_confirm)
        {
            _confirm = true;
            _status.Text = "Destroy this submodule and all its upgrades for 1 scrap? Press Confirm to destroy.";
            _buttons[op].Text = "Confirm";
            return;
        }
        var looseId = Data.Loose.ElementAtOrDefault(_loose.Selected)?.InstanceId;
        var result = _state.Modify(op, _id, _slot, looseId, _confirm);
        Refresh(result);
    }

    private void Refresh(string message = "")
    {
        _confirm = false;
        var trick = Gear.Trick;
        var type = Gear.Type;
        var sub = trick.Slots.GetValueOrDefault(_slot);
        var locked = !Data.WorkshopUnlocked;
        var loadout = _state.Loadout();
        var stats = new RiderStats();
        stats.Resolve(loadout);
        var speed = stats["trick_speed"];
        _header.Text = $"WORKSHOP   /   {trick.Technique(type).Name}   Lv {trick.Level}    Output {trick.Rating(type):0}   ·   {trick.Duration(type, speed):0.00}s";
        _stock.Text = $"{Data.Scrap} scrap     {Data.Extractors} extractors     {Data.Installers} installers     {Data.Tuners} tuners";
        _status.Text = message;
        _tune.GetParent<Control>().Visible = !locked;
        foreach (var (slot, button) in _tabs)
        {
            string trigger = slot == TrickTrigger.OnStart ? "On start" : slot == TrickTrigger.OnComplete ? "On completion" : "During";
            button.Text = $"{trigger}\n{trick.Slots.GetValueOrDefault(slot)?.Active.Name ?? "Empty"}";
            button.Modulate = slot == _slot ? new Color("ffcf82") : Colors.White;
            button.ClipText = true;
        }
        var index = Math.Max(0, _loose.Selected);
        _loose.Clear();
        foreach (var item in Data.Loose)
            _loose.AddItem($"Inventory: {item.Mineral} · {item.Active.Name} +{item.Rank} · {item.Quality}");
        if (Data.Loose.Count > 0) _loose.Select(Math.Min(index, Data.Loose.Count - 1));
        _loose.Visible = sub == null && Data.Loose.Count > 0;
        var shown = sub ?? Data.Loose.ElementAtOrDefault(_loose.Selected);
        _details.Text = "Empty slot. Extract a part from another trick or bring one back from a mission.";
        if (shown != null)
        {
            bool preview = !locked && sub != null && sub.Rank < SubmoduleItem.MaxRank;
            var next = shown with { Rank = shown.Rank + 1 };
            string Output(SubmoduleItem s) => $"{s.Strength * trick.Rating(type):0.#}";
            var scale = type == ModuleType.Ultimate ? TrickModule.UltimatePassive : 1;
            bool equipped = loadout.GetAllModules().Any(m => m.InstanceId == _id);
            var text = $"{shown.Mineral} · {shown.Quality} · {shown.Active.Role}    Rank {shown.Rank}/{SubmoduleItem.MaxRank}    Output {Output(shown)}";
            if (preview) text += $" → {Output(next)}";
            if (type == ModuleType.Ultimate) text += "\nUltimate slot only · 3× base power · 2× passives (included)";
            text += $"\n{shown.Active.Describe(_slot)}";
            foreach (var roll in shown.Passives)
            {
                var stat = SubmoduleCatalog.Passive(roll.Id);
                var unit = stat.Unit == BonusUnit.Percent ? "%" : " pp";
                text += $"\n{stat.Stat}  {shown.Upgraded(roll) * scale:+0.##;-0.##}{unit}";
                if (preview) text += $" → {next.Upgraded(roll) * scale:+0.##;-0.##}{unit}";
                var cap = RiderStats.Limit(roll.Id);
                float gain = (float)((next.Upgraded(roll) - shown.Upgraded(roll)) * scale / 100);
                if (cap < .85f || Math.Abs(stats[roll.Id]) >= cap)
                    text += $"    Cap {cap:0%} · equipped total {stats[roll.Id]:0.#%}";
                if (preview && equipped && Math.Abs(stats[roll.Id] + gain) > cap)
                    text += $" · effective change {Math.Max(0, cap - Math.Abs(stats[roll.Id])) * Math.Sign(gain) * 100:0.##}{unit}";
            }
            if (sub != null) text += $"\n{shown.Mineral}: {Data.RecoveredMinerals.GetValueOrDefault(shown.Mineral.ToString())} raw / {Data.Plasma.GetValueOrDefault(shown.Mineral)} plasma";
            _details.Text = text;
        }
        void Set(Work op, string label, bool enabled, bool visible = true)
        {
            var button = _buttons[op];
            button.Text = label;
            button.Disabled = !enabled;
            button.Visible = visible && (op == Work.Unlock ? locked : !locked);
        }
        Set(Work.Unlock, Data.CompletedMissionCount > 0 ? "Unlock workshop · free starter tools" : "Locked · complete a mission", Data.CompletedMissionCount > 0);
        Set(Work.Refine, "Refine 1 raw", sub != null && Data.RecoveredMinerals.GetValueOrDefault(sub.Mineral.ToString()) > 0, sub != null);
        Set(Work.Inject, sub?.Rank == SubmoduleItem.MaxRank ? "Max rank" : $"Upgrade · {sub?.Cost} plasma",
            sub != null && sub.Rank < SubmoduleItem.MaxRank && Data.Plasma.GetValueOrDefault(sub.Mineral) >= sub.Cost, sub != null);
        bool removable = trick.Slots.Count > 1 && sub?.InstanceId is not ("basic-Flip" or "basic-Grind");
        Set(Work.Extract, "Extract · 1 tool", Data.Extractors > 0 && removable, sub != null);
        Set(Work.Install, "Install · 1 installer", Data.Installers > 0 && shown != null, sub == null);
        Set(Work.Salvage, "Salvage · +1 scrap", removable, sub != null);
        _buttons[Work.Refine].TooltipText = "Convert one matching raw mineral into one plasma.";
        _buttons[Work.Salvage].TooltipText = "Destroy this part and its upgrades for one scrap. Requires confirmation.";
        _buttons[Work.Extract].TooltipText = "Use one extractor to move the part to inventory with its rank intact.";
        _guidance.Text = locked ? "" : sub == null ? "Install a loose part with one installer. Buy tools under Tools & tuning."
            : !removable ? "Starter effects and the last installed part must stay in place."
            : "Extract to keep the part. Salvage destroys it. Buy extractors under Tools & tuning.";
        Set(Work.BuyExtractor, "Buy extractor · 3 scrap", Data.Scrap >= 3);
        Set(Work.BuyInstaller, "Buy installer · 2 scrap", Data.Scrap >= 2);
        foreach (int direction in new[] { -1, 1 })
        {
            int n = trick.Tune + direction;
            var op = direction < 0 ? Work.Speed : Work.Power;
            Set(op, Math.Abs(n) > 2 ? $"{op} limit reached" :
                $"{(direction < 0 ? "Faster" : "Stronger")} → Output {trick.Rating(type, n):0} · {trick.Duration(type, speed, n):0.00}s",
                Data.Tuners > 0 && Math.Abs(n) <= 2);
        }
    }
}
