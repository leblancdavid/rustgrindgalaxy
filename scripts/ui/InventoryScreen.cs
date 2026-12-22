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
    private readonly Button _sell = new() { Name = "Sell" };
    private readonly Label _hint = new() { Modulate = Muted };
    private readonly VBoxContainer _grid = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly OptionButton _filter = new() { Name = "ItemFilter", FitToLongestItem = false };
    private readonly Label _empty = new() { Text = "No matching items", Modulate = Muted };
    private ScrollContainer _bag;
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
    private bool _statsFirst;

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
        _statsFirst = stats;
        _close = close;
        Color = new("090d16");
        Theme = new Theme { DefaultFontSize = 11 };
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_page);
        _page.SetAnchorsAndOffsetsPreset(LayoutPreset.Center, LayoutPresetMode.KeepSize);
        Place(new Label { Text = "EQUIPPED", Modulate = Gold }, 12, 9, 140, 19);
        Place(_filter,174,5,190,25);
        foreach (var name in new[] { "All items", "Unequipped gear", "Flips", "Grabs", "Grinds", "Jumps", "Ultimates", "Loose submodules" })
            _filter.AddItem(name);
        _filter.TooltipText = "Filter inventory. Newest gear appears first.";
        _filter.ItemSelected += _ =>
        {
            ApplyFilter();
            _bag.ScrollVertical = 0;
            _filter.GrabFocus();
        };
        Place(new Label { Text = _mission ? "PAUSED" : "DETAILS", Modulate = Gold }, 374, 9, 74, 19);
        Place(new Button { Text = "Stats  [C]", Name = "Stats" }, 464, 5, 84, 24).Pressed += ShowStats;
        Place(new Button { Text = "Back  [I]", Name = "Back" }, 554, 5, 74, 24).Pressed += Close;
        Place(_slots, 12, 36, 151, 276);
        _bag = Place(new ScrollContainer { FollowFocus = true, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled },174,36,190,276);
        _bag.AddChild(_grid);
        Place(_empty,178,42,180,24);
        Place(new ColorRect { Color = new("141e2d") }, 368, 35, 260, 277);
        Place(_info, 378, 42, 244, 263);
        _info.FocusMode = FocusModeEnum.All;
        _info.AddThemeConstantOverride("line_separation", 0);
        _hint.Text = _mission ? "Change gear aboard ship." : "Select an item to see its effects.";
        _hint.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        Place(_hint, 12, 320, 230, 27);
        Place(_sell, 248, 320, 112, 28).Pressed += ConfirmSale;
        Place(_key, 368, 320, 74, 28);
        _key.TooltipText = "Choose the numbered slot to equip. A trick can use more than one key.";
        _work.TooltipText = "Install or upgrade submodules and tune this trick.";
        _sell.TooltipText = "Review the sale before permanently removing this item.";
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

    private void ConfirmSale()
    {
        string id = _selected?.InstanceId ?? _loose.InstanceId;
        int price = _state.SalePrice(id);
        if (price == 0) return;
        string name = _selected == null ? _loose.Active.Name : EquipmentArt.Name(_selected);
        var dialog = new ConfirmationDialog
        {
            Title = "Sell equipment", OkButtonText = "Sell",
            DialogText = $"Sell {name} for {price} scrap?" +
                (_selected?.Trick is { } trick ? $"\nIncludes all {trick.Slots.Count} installed submodules." : "") +
                "\nThis cannot be undone."
        };
        AddChild(dialog);
        dialog.Confirmed += () =>
        {
            _hint.Text = _state.SellItem(id);
            _loadout = _state.Loadout();
            Populate(_loadout.TrickFor(1).InstanceId);
        };
        dialog.VisibilityChanged += () => { if (!dialog.Visible) dialog.QueueFree(); };
        dialog.PopupCentered();
        dialog.GetCancelButton().GrabFocus();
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
        _statsFirst = false;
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
        else if (_sheet != null && (key.Keycode == Key.I || key.Keycode == Key.Escape && !_statsFirst)) ShowItems();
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
        for (int i = 0; i < Keys.Length; i++)
        {
            if (Slot(_loadout,i) is { } slot) Cell(slot, null, i);
            else _slots.AddChild(new Label { Text = $"  {Keys[i]}     {(i == 6 ? "Ultimate offline" : "Empty")}",
                Modulate = Muted, CustomMinimumSize = new(151,36) });
        }
        var data = _state.Data;
        foreach (var gear in data.Inventory.AsEnumerable().Reverse().Concat(data.StarterTricks))
            Cell(gear.Build(), null, -1);
        Cell(_state.BasicJump(), null, -1);
        foreach (var sub in data.Loose) Cell(null, sub, -1);
        ApplyFilter();
        var focus = _slots.GetChildren().OfType<Button>().FirstOrDefault(b => b.GetMeta("id").AsString() == selected)
            ?? _grid.GetChildren().OfType<Button>().FirstOrDefault(b => b.Visible && b.GetMeta("id").AsString() == selected)
            ?? _slots.GetNode<Button>("Slot2");
        focus.GrabFocus();
        focus.EmitSignal(Button.SignalName.Pressed);
    }

    private void ApplyFilter()
    {
        int count = 0;
        foreach (var b in _grid.GetChildren().OfType<Button>())
        {
            b.Visible = _filter.Selected switch
            {
                0 => true,
                1 => b.GetMeta("spare").AsBool(),
                _ => b.GetMeta("category").AsInt32() == _filter.Selected
            };
            if (b.Visible) count++;
        }
        _empty.Visible = count == 0;
        if (_chosen != null && !_chosen.Visible)
        {
            var next = _grid.GetChildren().OfType<Button>().FirstOrDefault(b => b.Visible) ?? _slots.GetNode<Button>("Slot2");
            next.EmitSignal(Button.SignalName.Pressed);
        }
    }

    private void Cell(ModuleInstance item, SubmoduleItem sub, int slot)
    {
        bool row = slot >= 0;
        var b = new Button { Flat = true, CustomMinimumSize = row ? new(151,36) : new(166,36) };
        b.SetMeta("id", item?.InstanceId ?? sub.InstanceId);
        if (row) b.Name = $"Slot{slot}";
        var bound = item == null ? "" : Bindings(item);
        var color = Rarity(item?.Rarity ?? sub.Quality);
        b.SetMeta("spare",item != null && bound.Length == 0);
        b.SetMeta("category",item?.ModuleType switch {
            ModuleType.Flip => 2, ModuleType.Grab => 3, ModuleType.Grind => 4,
            ModuleType.Ollie => 5, ModuleType.Ultimate => 6, _ => 7
        });
        string name = item == null ? sub.Active.Name : EquipmentArt.Name(item);
        string grade = item == null ? $"{sub.Quality} · {sub.Mineral}" : $"{item.Rarity} · {item.ModuleType}";
        b.TooltipText = $"{name}  ·  {grade}" + (bound.Length > 0 ? $"\nEquipped: {bound}" : "") +
            (item?.Trick != null ? $"\n{item.Trick.Slots.Count}/3 slots filled" : "");
        b.Draw += () =>
        {
            bool selected = b == _chosen;
            var rect = new Rect2(Vector2.Zero,b.Size);
            b.DrawRect(rect, Ink.Lerp(color, selected ? .27f : b.IsHovered() ? .19f : .09f));
            b.DrawRect(rect, b.HasFocus() || b.IsHovered() ? Colors.White : selected ? Gold : color.Darkened(.48f), false, selected ? 2 : 1);
            void Label(string text, int x, int y, int size, Color c) =>
                b.DrawString(ThemeDB.FallbackFont, new(x,y), text, HorizontalAlignment.Left, -1, size, c);
            if (item == null) Crystal(b,new(18,18),sub.Mineral);
            else Glyph(b, row ? new(47,18) : new(18,18), item, .79f);
            if (row)
            {
                Label(Keys[slot], 4, 22, 10, Gold);
                Label(slot == 0 ? "Jump" : EquipmentArt.Name(item), 64, 15, 11, Colors.White);
                Label(item.ModuleType.ToString(), 64, 29, 9, Accent(item.ModuleType));
            }
            else
            {
                Label(name,36,15,11,Colors.White);
                Label(grade,36,29,10,color);
                if (item?.Trick != null) Label($"Lv {item.Trick.Level}",(int)b.Size.X-34,15,10,Muted);
                if (sub != null) Label($"+{sub.Rank}",(int)b.Size.X-28,15,10,Muted);
                if (bound.Length > 0) Label(bound,3,10,8,Gold);
            }
            Sockets(b,item?.Trick,row ? new(133,26) : new(b.Size.X-20,26));
        };
        b.Pressed += () =>
        {
            _chosen?.QueueRedraw();
            _chosen = b;
            b.QueueRedraw();
            _selected = item;
            _loose = sub;
            if (slot is >= 2 and <= 5) _key.Select(slot - 2);
            else if (item?.ModuleType is ModuleType.Flip or ModuleType.Grab)
            {
                int key = Enumerable.Range(1,4).FirstOrDefault(k => _loadout.TrickFor(k)?.InstanceId == item.InstanceId);
                if (key == 0) key = Enumerable.Range(1,4).FirstOrDefault(k => _loadout.TrickFor(k) == null);
                if (key != 0) _key.Select(key-1);
            }
            _work.Visible = !_mission && item?.Trick != null;
            int price = _mission ? 0 : _state.SalePrice(item?.InstanceId ?? sub.InstanceId);
            _sell.Visible = price > 0;
            _sell.Text = $"Sell · {price} scrap";
            Inspect(item,sub);
        };
        b.FocusEntered += () => b.EmitSignal(Button.SignalName.Pressed);
        (row ? (Container)_slots : _grid).AddChild(b);
    }

    private void Inspect(ModuleInstance item, SubmoduleItem loose)
    {
        if (item == null && loose == null) return;
        bool numbered = item?.ModuleType is ModuleType.Flip or ModuleType.Grab;
        var current = numbered ? _loadout.TrickFor(_key.Selected + 1) : item == null ? null : _loadout.GetModule(item.ModuleType);
        _key.Visible = !_mission && numbered;
        _equip.Visible = !_mission && item != null;
        _equip.Disabled = current?.InstanceId == item?.InstanceId;
        _equip.Text = _equip.Disabled ? "Equipped" : current == null ? "Equip" : "Replace";
        static string Paint(string value, Color tint) => $"[color=#{tint.ToHtml(false)}]{value}[/color]";
        if (loose != null)
        {
            _info.Text = Paint("LOOSE SUBMODULE\n" + loose.Describe(), Mineral(loose.Mineral)) +
                $"\n\nStart / Complete\n{loose.Active.OneShot}\n\nDuring\n{loose.Active.During}\n\nInstall through a trick’s workshop.";
            _info.ScrollToLine(0);
            return;
        }
        var keys = Bindings(item);
        var text = Paint($"{EquipmentArt.Name(item)}   /   {item.Rarity} {item.ModuleType}", Rarity(item.Rarity)) +
            "\n" + Paint(keys.Length > 0 ? $"Equipped   ·   {keys}" : "In inventory", Gold);
        if (!_mission && _state.Data.CampaignVersion > 0)
        {
            var projected = new PlayerLoadout(item.ModuleType == ModuleType.Ollie ? item : _loadout.Ollie,
                item.ModuleType == ModuleType.Grind ? item : _loadout.Grind, _loadout.TrickFor(1), null,
                item.ModuleType == ModuleType.Ultimate ? item : _loadout.Ultimate);
            for (int key = 1; key <= 4; key++)
                if ((numbered && key == _key.Selected+1 ? item : _loadout.TrickFor(key)) is { } bound)
                    projected.BindTrick(key,bound);
            int before = Campaign.Rating(_state.Data,_loadout), after = Campaign.Rating(_state.Data,projected);
            text += $"\nRider Power  {before}" + (before == after ? "" : $" → {after}  ({after-before:+#;-#})");
            if (current != null && current.InstanceId != item.InstanceId)
                text += "\n" + Paint($"Replaces {EquipmentArt.Name(current)}",Gold);
        }
        if (item.Trick is { } t)
        {
            var type = item.ModuleType;
            text += $"\nLv {t.Level}    Output {t.Rating(type):0}    {t.Duration(type):0.00}s base";
            if (type == ModuleType.Grab) text += "    Hold ×1–2";
            if (type == ModuleType.Ultimate) text += "    ×2 passives";
            foreach (var slot in Enum.GetValues<TrickTrigger>())
            {
                var label = slot == TrickTrigger.OnStart ? "Start" : slot == TrickTrigger.During ? "During" : "Complete";
                if (!t.Slots.TryGetValue(slot, out var s)) continue;
                var rank = s.Rank > 0 ? $" +{s.Rank}" : "";
                text += "\n\n" + Paint($"{label}   /   {s.Active.Name}{rank}   ·   {s.Mineral}", Mineral(s.Mineral));
                text += "\n" + s.Active.Describe(slot);
                foreach (var p in s.Passives)
                {
                    var stat = SubmoduleCatalog.Passive(p.Id);
                    decimal value = s.Upgraded(p) * (type == ModuleType.Ultimate ? TrickModule.UltimatePassive : 1);
                    text += "\n" + Paint($"{value:+0.##;-0.##;0}{(stat.Unit == BonusUnit.Percent ? "%" : " pp")} {stat.Stat}", new("80e6bc"));
                }
            }
            if (t.Slots.Count < 3) text += "\n\n" + Paint($"{3-t.Slots.Count} empty slots · Workshop",Muted);
        }
        else text += "\n" + GearItem.Describe(item);
        if (item.Properties.Any()) text += "\n\n" + GearItem.IntrinsicDetails(item);
        if (current != null && current.InstanceId != item.InstanceId)
            text += "\n\n" + Paint("CURRENT   /   " + GearItem.Describe(current), Gold);
        _info.Text = text + (_state.SaveError.Length > 0 ? "\n" + _state.SaveError : "");
        _info.ScrollToLine(0);
    }
}
