using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using Work = GameState.Work;

public partial class TrickWorkshop : ScrollContainer
{
    private readonly VBoxContainer _rows = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly Label _header = new() { Modulate = new Color("5cefff") };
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
        HorizontalScrollMode = ScrollMode.Disabled;
        AddChild(_rows);
        HBoxContainer Row()
        {
            var row = new HBoxContainer();
            _rows.AddChild(row);
            return row;
        }
        Button Add(HBoxContainer row, string text, Action press)
        {
            var button = new Button { Text = text, SizeFlagsHorizontal = SizeFlags.ExpandFill };
            button.Pressed += press;
            row.AddChild(button);
            return button;
        }
        void Actions(params Work[] ops)
        {
            var row = Row();
            foreach (var op in ops)
            {
                var button = Add(row, op.ToString(), () => Run(op));
                button.Name = op.ToString();
                _buttons.Add(op, button);
            }
        }
        var top = Row();
        top.AddChild(_header);
        var back = Add(top, "Back to loadout", close);
        back.Name = "Back";
        _rows.AddChild(_status);
        Actions(Work.Unlock);
        var tabs = Row();
        foreach (var slot in Enum.GetValues<TrickTrigger>())
            _tabs.Add(slot, Add(tabs, "", () => { _slot = slot; Refresh(); }));
        _rows.AddChild(_loose);
        _loose.ItemSelected += _ => Refresh();
        _rows.AddChild(_details);
        Actions(Work.Refine, Work.Inject, Work.Extract, Work.Install, Work.Salvage);
        Actions(Work.BuyExtractor, Work.BuyInstaller);
        Actions(Work.Speed, Work.Power);
        _slot = Gear.Trick.Slots.Keys.FirstOrDefault();
        Refresh();
        back.GrabFocus();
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
        _header.Text = $"{trick.Technique(type).Name}  Lv {trick.Level}    {trick.Rating(type):0} power   {trick.Duration(type, speed):0.00}s";
        _status.Text = $"{message}  Scrap {Data.Scrap}   Extractors {Data.Extractors}   Installers {Data.Installers}   Tuners {Data.Tuners}";
        foreach (var (slot, button) in _tabs)
        {
            button.Text = $"{(slot == _slot ? "◆ " : "")}{slot}\n{trick.Slots.GetValueOrDefault(slot)?.Active.Name ?? "Empty"}";
            button.ClipText = true;
        }
        var index = Math.Max(0, _loose.Selected);
        _loose.Clear();
        foreach (var item in Data.Loose)
            _loose.AddItem($"Inventory: {item.Mineral} · {item.Active.Name} +{item.Rank} · {item.Quality}");
        if (Data.Loose.Count > 0) _loose.Select(Math.Min(index, Data.Loose.Count - 1));
        _loose.Visible = sub == null && Data.Loose.Count > 0;
        var shown = sub ?? Data.Loose.ElementAtOrDefault(_loose.Selected);
        _details.Text = "Empty slot. Recover loose submodules from enemies.";
        if (shown != null)
        {
            bool preview = sub != null && sub.Rank < SubmoduleItem.MaxRank;
            var next = shown with { Rank = shown.Rank + 1 };
            string Output(SubmoduleItem s) => $"{s.Strength * trick.Rating(type):0.#}";
            var scale = type == ModuleType.Ultimate ? TrickModule.UltimatePassive : 1;
            bool equipped = loadout.GetAllModules().Any(m => m.InstanceId == _id);
            var text = $"{shown.Mineral} · {shown.Quality} · {shown.Active.Role} · {shown.Active.Name} +{shown.Rank}    Output {Output(shown)}";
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
        Set(Work.Refine, "1 raw → plasma", sub != null, sub != null);
        Set(Work.Inject, sub?.Rank == SubmoduleItem.MaxRank ? "Max" : $"Inject · {sub?.Cost}", sub?.Rank < SubmoduleItem.MaxRank, sub != null);
        Set(Work.Extract, "Extract · 1", Data.Extractors > 0 && trick.Slots.Count > 1, sub != null);
        Set(Work.Install, "Install · 1 installer", Data.Installers > 0 && shown != null, sub == null);
        Set(Work.Salvage, "Salvage", trick.Slots.Count > 1, sub != null);
        Set(Work.BuyExtractor, "Extractor · 3 scrap", Data.Scrap >= 3);
        Set(Work.BuyInstaller, "Installer · 2 scrap", Data.Scrap >= 2);
        foreach (int direction in new[] { -1, 1 })
        {
            int n = trick.Tune + direction;
            var op = direction < 0 ? Work.Speed : Work.Power;
            Set(op, $"{op} · 1 tuner → {trick.Rating(type, n):0} power / {trick.Duration(type, speed, n):0.00}s",
                Data.Tuners > 0 && Math.Abs(n) <= 2);
        }
    }
}
