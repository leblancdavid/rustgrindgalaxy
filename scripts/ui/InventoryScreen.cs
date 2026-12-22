using Godot;
using System;
using System.Linq;
using static EquipmentArt;

public partial class InventoryScreen : ColorRect
{
    private static readonly Color Gold = new("ffd28a"), Muted = new("97adc4"), Ink = new("0b101c");
    private readonly Control _page = new() { Size = new(640,360) };
    private readonly RichTextLabel _info = new() { BbcodeEnabled = true };
    private readonly OptionButton _key = new();
    private readonly Button _equip = new() { Name = "Equip" }, _work = new() { Name = "Workshop", Text = "Workshop" };
    private readonly GridContainer _grid = new() { Columns = 4 };
    private readonly VBoxContainer _slots = new();
    private GameState _state;
    private PlayerLoadout _loadout;
    private ModuleInstance _selected;
    private SubmoduleItem _loose;
    private bool _mission;
    private Action _close;
    private TrickWorkshop _bench;
    private Button _chosen;
    private PlayerController _player;
    private CharacterSheet _sheet;

    private T Place<T>(T node, int x, int y, int w, int h) where T : Control
    {
        _page.AddChild(node);
        node.Position = new(x,y);
        node.Size = new(w,h);
        return node;
    }

    public void Open(GameState state, PlayerController current, Action close, bool stats = false)
    {
        _state = state;
        _mission = current != null;
        _player = current;
        _loadout = current?.Loadout ?? state.Loadout();
        _close = close;
        Color = new("090d16");
        Theme = new Theme { DefaultFontSize = 11 };
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_page);
        _page.SetAnchorsAndOffsetsPreset(LayoutPreset.Center, LayoutPresetMode.KeepSize);
        Place(new Label { Text = "EQUIPPED", Modulate = Gold }, 12, 9, 140, 19);
        Place(new Label { Text = "INVENTORY   /   ALL ITEMS", Modulate = Gold }, 174, 9, 190, 19);
        Place(new Label { Text = _mission ? "PAUSED" : "DETAILS", Modulate = Gold }, 374, 9, 74, 19);
        Place(new Button { Text = "Stats  [C]", Name = "Stats" }, 464, 5, 84, 24).Pressed += ShowStats;
        Place(new Button { Text = "Back  [I]", Name = "Back" }, 554, 5, 74, 24).Pressed += Close;
        Place(_slots, 12, 36, 151, 276);
        var bag = Place(new ScrollContainer { FollowFocus = true, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled },174,36,190,276);
        bag.AddChild(_grid);
        Place(new ColorRect { Color = new("141e2d") }, 368, 35, 260, 277);
        Place(_info, 378, 42, 244, 263);
        _info.AddThemeConstantOverride("line_separation", 0);
        Place(new Label { Text = _mission ? "Equipment changes are available at the terminal." : "Hover to inspect   /   Select an item, then choose its slot.", Modulate = Muted }, 12, 320, 350, 27);
        Place(_key, 368, 320, 74, 28);
        for (int i = 1; i <= 4; i++) _key.AddItem($"Key {i}");
        _key.ItemSelected += _ => Inspect(_selected, _loose);
        Place(_equip, 447, 320, 88, 28);
        _equip.Pressed += () =>
        {
            _state.Equip(_selected, _key.Selected + 1);
            _loadout = _state.Loadout();
            Populate(_selected.InstanceId);
        };
        Place(_work, 540, 320, 88, 28);
        _work.Pressed += Workshop;
        Populate(Slot(_loadout, 2).InstanceId);
        if (stats) ShowStats();
    }

    private void ShowStats()
    {
        _page.Hide();
        _sheet = new CharacterSheet { Name = "CharacterSheet" };
        AddChild(_sheet);
        _sheet.Open(_player, _loadout, _state.Data, ShowItems, Close);
    }

    private void ShowItems()
    {
        _sheet.QueueFree();
        _sheet = null;
        _page.Show();
        _chosen.GrabFocus();
    }

    private void Close()
    {
        Hide();
        QueueFree();
        _close();
    }

    public override void _Input(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true, Echo: false, Keycode: Key.I or Key.C or Key.Escape } key) return;
        GetViewport().SetInputAsHandled();
        if (_bench != null) ReturnFromWorkshop();
        else if (_sheet != null && key.Keycode == Key.I) ShowItems();
        else if (_sheet == null && key.Keycode == Key.C) ShowStats();
        else Close();
    }

    private void Workshop()
    {
        _page.Hide();
        _bench = new TrickWorkshop { Name = "TrickWorkshop" };
        AddChild(_bench);
        _bench.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, margin: 16);
        _bench.Open(_state, _selected.InstanceId, ReturnFromWorkshop);
    }

    private void ReturnFromWorkshop()
    {
        _bench.QueueFree();
        _bench = null;
        _page.Show();
        _loadout = _state.Loadout();
        Populate(_selected.InstanceId);
    }

    private string Bindings(ModuleInstance item) => string.Join(" ", Enumerable.Range(0, Keys.Length)
        .Where(i => Slot(_loadout,i)?.InstanceId == item.InstanceId).Select(i => Keys[i]));

    private void Populate(string selected)
    {
        foreach (var parent in new Container[] { _grid, _slots })
            foreach (Node child in parent.GetChildren()) { parent.RemoveChild(child); child.QueueFree(); }
        _chosen = null;
        for (int i = 0; i < Keys.Length; i++) Cell(Slot(_loadout,i), null, i);
        var data = _state.Data;
        foreach (var gear in data.Inventory.AsEnumerable().Reverse().Concat(data.StarterTricks))
            Cell(gear.Build(), null, -1);
        Cell(ModuleGenerator.CreateStarterLoadout().Ollie, null, -1);
        foreach (var sub in data.Loose) Cell(null, sub, -1);
        while (_grid.GetChildCount() < 24 || _grid.GetChildCount() % 4 != 0)
            _grid.AddChild(new ColorRect { Color = new("101827"), CustomMinimumSize = new(40,42) });
        var focus = _slots.GetChildren().OfType<Button>().FirstOrDefault(b => b.GetMeta("id").AsString() == selected)
            ?? _grid.GetChildren().OfType<Button>().First(b => b.GetMeta("id").AsString() == selected);
        focus.GrabFocus();
        focus.EmitSignal(Button.SignalName.Pressed);
    }

    private void Cell(ModuleInstance item, SubmoduleItem sub, int slot)
    {
        bool row = slot >= 0;
        var b = new Button { Flat = true, CustomMinimumSize = row ? new(151,36) : new(40,42) };
        b.SetMeta("id", item?.InstanceId ?? sub.InstanceId);
        if (row) b.Name = $"Slot{slot}";
        var bound = item == null ? "" : Bindings(item);
        var color = Rarity(item?.Rarity ?? sub.Quality);
        b.Draw += () =>
        {
            bool selected = b == _chosen;
            var rect = new Rect2(Vector2.Zero,b.Size);
            b.DrawRect(rect, Ink.Lerp(color, selected ? .27f : b.IsHovered() ? .19f : .09f));
            b.DrawRect(rect, b.HasFocus() || b.IsHovered() ? Colors.White : selected ? Gold : color.Darkened(.48f), false, selected ? 2 : 1);
            void Label(string text, int x, int y, int size, Color c) =>
                b.DrawString(ThemeDB.FallbackFont, new(x,y), text, HorizontalAlignment.Left, -1, size, c);
            if (item == null) { Crystal(b,new(20,21),sub.Mineral); return; }
            Glyph(b, row ? new(47,18) : new(20,21), item, .79f);
            if (row)
            {
                Label(Keys[slot], 4, 22, 10, Gold);
                Label(slot == 0 ? "Jump" : EquipmentArt.Name(item), 64, 15, 11, Colors.White);
                Label(item.ModuleType.ToString(), 64, 29, 9, Accent(item.ModuleType));
            }
            else if (bound != "") Label(bound, 3, 10, 8, Gold);
            Sockets(b,item.Trick,row ? new(133,26) : new(20,36));
        };
        void Preview() => Inspect(item,sub);
        b.MouseEntered += Preview;
        b.FocusEntered += Preview;
        b.MouseExited += () => Inspect(_selected,_loose);
        b.FocusExited += () => Inspect(_selected,_loose);
        b.Pressed += () =>
        {
            _chosen?.QueueRedraw();
            _chosen = b;
            b.QueueRedraw();
            _selected = item;
            _loose = sub;
            if (slot is >= 2 and <= 5) _key.Select(slot - 2);
            _work.Visible = !_mission && item?.Trick != null;
            Preview();
        };
        (row ? (Container)_slots : _grid).AddChild(b);
    }

    private void Inspect(ModuleInstance item, SubmoduleItem loose)
    {
        if (item == null && loose == null) return;
        bool numbered = item?.ModuleType is ModuleType.Flip or ModuleType.Grab;
        var current = numbered ? _loadout.TrickFor(_key.Selected + 1) : item == null ? null : _loadout.GetModule(item.ModuleType);
        if (item == _selected && loose == _loose)
        {
            _key.Visible = !_mission && numbered;
            _equip.Visible = !_mission && item != null;
            _equip.Disabled = current?.InstanceId == item?.InstanceId;
            _equip.Text = _equip.Disabled ? "Equipped" : "Equip";
        }
        static string Paint(string value, Color tint) => $"[color=#{tint.ToHtml(false)}]{value}[/color]";
        if (loose != null)
        {
            _info.Text = Paint("LOOSE SUBMODULE\n" + loose.Describe(), Mineral(loose.Mineral)) +
                $"\n\nStart / Complete\n{loose.Active.OneShot}\n\nDuring\n{loose.Active.During}\n\nInstall through a trick’s workshop.";
            return;
        }
        var keys = Bindings(item);
        var text = Paint($"{EquipmentArt.Name(item)}   /   {item.Rarity} {item.ModuleType}", Rarity(item.Rarity)) +
            "\n" + Paint(keys.Length > 0 ? $"Equipped   ·   {keys}" : "In inventory", Gold);
        if (item.Trick is { } t)
        {
            var type = item.ModuleType;
            text += $"\nLv {t.Level}    {t.Rating(type):0} power    {t.Duration(type):0.00}s base";
            if (type == ModuleType.Grab) text += "    Hold ×1–2";
            if (type == ModuleType.Ultimate) text += "    ×2 passives";
            foreach (var slot in Enum.GetValues<TrickTrigger>())
            {
                var label = slot == TrickTrigger.OnStart ? "Start" : slot == TrickTrigger.During ? "During" : "Complete";
                if (!t.Slots.TryGetValue(slot, out var s)) { text += $"\n\n{label}   /   Empty"; continue; }
                var rank = s.Rank > 0 ? $" +{s.Rank}" : "";
                text += "\n" + Paint($"{label}   /   {s.Active.Name}{rank}   ·   {s.Mineral}", Mineral(s.Mineral));
                text += "\n" + s.Active.Describe(slot);
                foreach (var p in s.Passives)
                {
                    var stat = SubmoduleCatalog.Passive(p.Id);
                    decimal value = s.Upgraded(p) * (type == ModuleType.Ultimate ? TrickModule.UltimatePassive : 1);
                    text += "\n" + Paint($"{value:+0.##;-0.##;0}{(stat.Unit == BonusUnit.Percent ? "%" : " pp")} {stat.Stat}", new("80e6bc"));
                }
            }
        }
        else text += "\n" + GearItem.Describe(item);
        if (item.Properties.Any()) text += "\n\n" + GearItem.IntrinsicDetails(item);
        if (current != null && current.InstanceId != item.InstanceId)
            text += "\n\n" + Paint("REPLACES   /   " + GearItem.Describe(current), Gold);
        _info.Text = text + (_state.SaveError.Length > 0 ? "\n" + _state.SaveError : "");
        _info.ScrollToLine(0);
    }
}
