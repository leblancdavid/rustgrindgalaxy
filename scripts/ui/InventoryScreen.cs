using Godot;
using System;
using System.Linq;
using static EquipmentArt;

public partial class InventoryScreen : ColorRect
{
    private static readonly Color Gold = new("ffd28a"), Muted = new("97adc4"), Ink = new("0b101c");
    private readonly Control _page = new() { Size = new(960,540) };
    private readonly RichTextLabel _info = new() { BbcodeEnabled = true };
    private readonly OptionButton _key = new();
    private readonly Button _equip = new() { Name = "Equip" }, _work = new() { Name = "Workshop", Text = "Augment" };
    private readonly Button _sell = new() { Name = "Sell" };
    private readonly Label _hint = new() { Modulate = Muted };
    private readonly GridContainer _grid = new() { Name = "SpareItems", Columns = 4, SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly OptionButton _filter = new() { Name = "ItemFilter", FitToLongestItem = false };
    private readonly OptionButton _sort = new() { Name = "Sort", FitToLongestItem = false };
    private readonly Label _empty = new() { Text = "No matching items", Modulate = Muted };
    private ScrollContainer _bag;
    private readonly Control _slots = new();
    private readonly Label _power = new() { Modulate = Gold };
    private GameState _state;
    private PlayerLoadout _loadout;
    private ModuleInstance _selected;
    private SubmoduleItem _loose;
    private bool _mission;
    private bool _practice;
    private Action _close;
    private TrickWorkshop _bench;
    private Button _chosen;
    private PlayerController _player;
    private CharacterSheet _sheet;
    private Control _materials;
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
        _practice = _mission && state.ActiveMission?.Practice == true;
        _player = current;
        _loadout = current?.Loadout ?? state.Loadout();
        _statsFirst = stats;
        _close = close;
        Color = new("090d16");
        Theme = GameUi.Create();
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_page);
        _page.SetAnchorsAndOffsetsPreset(LayoutPreset.Center, LayoutPresetMode.KeepSize);
        Place(new Label { Text = _mission ? "LOADOUT   /   PAUSED" : "LOADOUT", Modulate = new("78e4f2") }, 20, 14, 170, 30);
        Place(_power,190,14,122,30);
        Place(_filter,328,12,210,34);
        foreach (var name in new[] { "All items", "Modules", "Flips", "Grabs", "Grinds", "Jumps", "Ultimates", "Loose submodules", "Favorites", "Locked" })
            _filter.AddItem(name);
        Place(new Panel(),16,58,300,406);
        if (!_mission)
        {
            Place(new Button { Name = "Manage", Text = "Manage" },200,62,104,30).Pressed += Manage;
            Place(new Button { Name = "Train", Text = "Practice" },101,62,96,30).Pressed += () =>
            {
                if (state.StartPractice() && GetTree().ChangeSceneToFile("res://scenes/world/World.tscn") != Error.Ok)
                    state.EndPractice();
            };
        }
        _filter.TooltipText = "Filter inventory";
        _filter.ItemSelected += _ =>
        {
            ApplyFilter();
            _bag.ScrollVertical = 0;
            _filter.GrabFocus();
        };
        Place(new Button { Text = "Materials", Name = "Materials" }, 556, 12, 122, 34).Pressed += ShowMaterials;
        Place(new Button { Text = $"Stats [{state.Settings.NameOf(11)}]", Name = "Stats" }, 686, 12, 130, 34).Pressed += ShowStats;
        Place(new Button { Text = "Back  [Esc]", Name = "Back" }, 824, 12, 116, 34).Pressed += Close;
        Place(new Panel(),326,58,277,406);
        Place(new Panel(),613,58,331,406);
        if (_mission) Place(new Label { Text = "RIDER", Modulate = Muted },30,67,66,22);
        else Place(new Button { Name = "Race", Text = "Race", TooltipText = "Local ghost race · Two riders take turns on the same course" },22,62,76,30).Pressed += () =>
        {
            if (state.StartRace() && GetTree().ChangeSceneToFile("res://scenes/world/World.tscn") != Error.Ok)
                state.EndPractice();
        };
        Place(_bagTitle,338,67,113,22);
        Place(_prev,335,62,31,31).Pressed += () => ShowPage(_pageIndex-1);
        Place(_next,419,62,31,31).Pressed += () => ShowPage(_pageIndex+1);
        Place(_sort,455,62,136,30);
        foreach (var mode in new[] { "Newest", "Rarity", "Level / rank", "Type" }) _sort.AddItem(mode);
        _sort.ItemSelected += _ =>
        {
            Populate(_selected?.InstanceId ?? _loose.InstanceId);
            _bag.ScrollVertical = 0;
            _sort.GrabFocus();
        };
        Place(new Label { Text = "INSPECT", Modulate = Muted },627,67,82,22);
        Place(_search,713,62,218,30);
        _search.TextChanged += _ => ApplyFilter();
        _search.TextSubmitted += _ => _filter.GrabFocus();
        Preview();
        Place(_slots, 28, 100, 276, 352);
        _grid.AddThemeConstantOverride("h_separation",5);
        _grid.AddThemeConstantOverride("v_separation",5);
        _bag = Place(new ScrollContainer { FollowFocus = true, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled },337,100,260,350);
        _bag.AddChild(_grid);
        Place(_empty,340,104,248,32);
        Place(_info, 627, 98, 306, 354);
        _info.FocusMode = FocusModeEnum.All;
        _info.AddThemeConstantOverride("line_separation", 2);
        _info.AddThemeFontSizeOverride("normal_font_size",13);
        _hint.Text = _mission ? "Change gear aboard ship." : "Drag gear onto the rider. Click to pin details.";
        if (_practice) _hint.Text = "Practice only. Changing gear resets the damage meter.";
        _hint.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        Place(_hint, 20, 474, 325, 44);
        Place(_sell, 354, 478, 150, 36).Pressed += ConfirmSale;
        Place(_key, 516, 478, 87, 36);
        _key.TooltipText = "Choose the numbered slot to equip. A trick can use more than one key.";
        _work.TooltipText = "Install or upgrade submodules and tune this trick.";
        _sell.TooltipText = "Review the sale before permanently removing this item.";
        for (int i = 1; i <= 4; i++) _key.AddItem($"[{Keys[i+1]}]");
        _key.ItemSelected += _ => Inspect(_selected, _loose);
        Place(_equip, 613, 478, 160, 36);
        _equip.Pressed += () => Equip(_selected,_key.Selected+2);
        Place(_work, 783, 478, 161, 36);
        _work.Pressed += () => Workshop(_selected,null);
        var firstGrab = !_mission && state.Data.CampaignVersion > 0 && state.Data.CompletedMissionCount == 1
            ? state.Data.Inventory.FirstOrDefault(g => g.Name == "Nose grab" && !state.Data.TrickKeys.ContainsValue(g.Id))
            : null;
        int emptyKey = Enumerable.Range(1,4).FirstOrDefault(k => _loadout.TrickFor(k) == null);
        if (firstGrab != null && emptyKey > 0)
        {
            _hint.Text = $"Equip Nose grab on [{Keys[emptyKey+1]}]. Alternate tricks for full power.";
            _key.Select(emptyKey-1);
            Populate(firstGrab.Id);
        }
        else Populate(Slot(_loadout, 2).InstanceId);
        if (stats) ShowStats();
    }

    private PlayerLoadout PreviewLoadout(ModuleInstance item, int target)
    {
        bool numbered = item.ModuleType is ModuleType.Flip or ModuleType.Grab;
        var projected = new PlayerLoadout(item.ModuleType == ModuleType.Ollie ? item : _loadout.Ollie,
            item.ModuleType == ModuleType.Grind ? item : _loadout.Grind, _loadout.TrickFor(1), null,
            item.ModuleType == ModuleType.Ultimate ? item : _loadout.Ultimate);
        for (int key = 1; key <= 4; key++)
            if ((numbered && key == target ? item : _loadout.TrickFor(key)) is { } bound)
                projected.BindTrick(key,bound);
        return projected;
    }

    private void Equip(ModuleInstance item, int slot)
    {
        if (_mission && !_practice || item == null) return;
        if (_practice)
        {
            _loadout = PreviewLoadout(item,slot-1);
            _player.GetParent<World>().TryPracticeKit(_loadout);
        }
        else
        {
            _state.Equip(item,slot-1);
            _loadout = _state.Loadout();
        }
        Populate(item.InstanceId);
        if (item.ModuleType is ModuleType.Flip or ModuleType.Grab)
            _slots.GetNode<Button>($"Slot{slot}").GrabFocus();
        _hint.Text = _state.SaveError.Length > 0 ? _state.SaveError : $"Equipped   ·   {EquipmentArt.Name(item)}";
        if (_practice) _hint.Text = $"Practice only   ·   {EquipmentArt.Name(item)}";
    }

    private void Preview()
    {
        var viewport = new SubViewport { Size = new(570,840), OwnWorld3D = true, TransparentBg = true,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Once, Msaa3D = Viewport.Msaa.Msaa4X };
        var portrait = Place(new TextureRect { MouseFilter = MouseFilterEnum.Ignore,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize },71,117,190,280);
        portrait.AddChild(viewport);
        var scene = new Node3D { RotationDegrees = new(0,-29,0) };
        viewport.AddChild(scene);
        RiderModel.Preview(scene);
        viewport.AddChild(new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal, Size = 72,
            Position = new(0,9,100), RotationDegrees = new(-6,0,0), Environment = new Godot.Environment {
                AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new("accbea"),
                AmbientLightEnergy = .65f } });
        viewport.AddChild(new DirectionalLight3D { RotationDegrees = new(-35,25,0), LightEnergy = 1.6f });
        portrait.Texture = viewport.GetTexture();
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

    private void ShowMaterials()
    {
        _page.Hide();
        _materials = new Control { Name = "MaterialsPage", Size = new(960,540) };
        AddChild(_materials);
        _materials.SetAnchorsAndOffsetsPreset(LayoutPreset.Center, LayoutPresetMode.KeepSize);
        var data = _state.Data;
        var world = _mission ? GetTree().CurrentScene as World : null;
        var back = new Button { Text = "Inventory  [Esc]", Position = new(776,24), Size = new(154,36) };
        _materials.AddChild(back);
        back.Pressed += HideMaterials;
        back.GrabFocus();
        void Text(string text, int x, int y, Color color, int width = 330)
        {
            _materials.AddChild(new Label {
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                Text = text, Position = new(x,y), Size = new(width,0), Modulate = color
            });
        }
        Text(_mission ? "MATERIALS   /   PAUSED" : "MATERIALS   /   SHIP", 30,32,Gold);
        _materials.AddChild(new ColorRect { Color = new("141e2d"), Position = new(30,84), Size = new(536,270) });
        var table = MaterialTable.Build(_state, world);
        _materials.AddChild(table);
        table.Position = new(48,102);
        table.Size = new(500,234);
        Text(_mission ? "Extract to keep carried cargo. Stored counts exclude this run."
            : "Stored minerals are raw. Plasma is shown separately.", 30,368,Muted,536);
        Text("Verdant and Lumen are secondary only. Look for them on routes or deploy a drill at a matching site.",30,394,Colors.White,536);
        Text("TOOLS   /   FOUNDRY",30,448,Gold);
        Text($"{data.Extractors} extractors   ·   Remove a part and keep its upgrades.\n" +
            $"{data.Installers} installers   ·   Fit a loose part into an empty socket.",30,474,Colors.White,536);
        Text("SCRAP",598,88,Gold);
        Text("Craft tools, deploy drills or upgrade ships. Hull and ollie use scrap first, then raw minerals.",598,115,Colors.White);
        Text("RAW MINERALS",598,218,Gold);
        Text(data.WorkshopUnlocked ? "Foundry   /   1 raw → 1 matching plasma."
            : "After one clear, unlock Augments to refine at the Foundry (1:1).",598,245,Colors.White);
        Text("PLASMA",598,320,Gold);
        Text("Inject matching plasma to rank up a submodule. Reactor, armor and core upgrades accept any type.",598,347,Colors.White);
        Text("TUNERS",598,424,Gold);
        Text("Augments   /   Shift a trick toward power or speed.",598,451,Colors.White);
    }

    private void HideMaterials()
    {
        _materials.QueueFree();
        _materials = null;
        _page.Show();
        _page.GetNode<Button>("Materials").GrabFocus();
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
        if (_search.HasFocus() && e is InputEventKey)
        {
            if (e.IsActionPressed("ui_cancel")) { _filter.GrabFocus(); GetViewport().SetInputAsHandled(); }
            return;
        }
        if (!e.IsActionPressed("inventory") && !e.IsActionPressed("stats") && !e.IsActionPressed("ui_cancel")) return;
        GetViewport().SetInputAsHandled();
        if (_materials != null)
        {
            HideMaterials();
            if (e.IsActionPressed("stats")) ShowStats();
        }
        else if (_bench != null) ReturnFromWorkshop();
        else if (_sheet != null && (e.IsActionPressed("inventory") || e.IsActionPressed("ui_cancel") && !_statsFirst)) ShowItems();
        else if (_sheet == null && e.IsActionPressed("stats")) ShowStats();
        else Close();
    }

    private void Workshop(ModuleInstance host, SubmoduleItem part)
    {
        _page.Hide();
        _bench = new TrickWorkshop { Name = "TrickWorkshop" };
        AddChild(_bench);
        _bench.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, margin: 32);
        _bench.Open(_state,host.InstanceId,ReturnFromWorkshop,part:part);
    }

    private void ReturnFromWorkshop()
    {
        var id = _bench.HostId;
        _bench.QueueFree();
        _bench = null;
        _page.Show();
        _loadout = _state.Loadout();
        Populate(id);
    }

    private string Bindings(ModuleInstance item) => string.Join(" ", Enumerable.Range(0, Keys.Length)
        .Where(i => Slot(_loadout,i)?.InstanceId == item.InstanceId).Select(i => Keys[i]));

    private void Populate(string selected)
    {
        _power.Text = $"Power   {Campaign.Rating(_state.Data,_loadout)}";
        foreach (var parent in new Control[] { _grid, _slots })
            foreach (Node child in parent.GetChildren()) { parent.RemoveChild(child); child.QueueFree(); }
        _chosen = null;
        for (int i = 0; i < Keys.Length; i++)
        {
            Cell(Slot(_loadout,i), null, i);
        }
        var data = _state.Data;
        var equipped = _loadout.GetAllModules().Select(module => module.InstanceId).ToHashSet();
        _spares.Clear();
        foreach (var gear in data.Inventory.AsEnumerable().Reverse().Concat(data.StarterTricks))
            if (!equipped.Contains(gear.Id)) _spares.Add(new(gear.Build(),null));
        var jump = _state.BasicJump();
        if (!equipped.Contains(jump.InstanceId)) _spares.Add(new(jump,null));
        foreach (var sub in data.Loose.AsEnumerable().Reverse()) _spares.Add(new(null,sub));
        ApplyFilter(selected);
        var focus = _slots.GetChildren().OfType<Button>().FirstOrDefault(b => b.GetMeta("id").AsString() == selected)
            ?? _grid.GetChildren().OfType<Button>().FirstOrDefault(b => b.Visible && b.GetMeta("id").AsString() == selected)
            ?? _slots.GetNode<Button>("Slot2");
        focus.GrabFocus();
        focus.EmitSignal(Button.SignalName.Pressed);
    }

    private readonly record struct Spare(ModuleInstance Item, SubmoduleItem Part)
    {
        public string Id => Item?.InstanceId ?? Part.InstanceId;
    }
    private readonly System.Collections.Generic.List<Spare> _spares = new();
    private Spare[] _matches = Array.Empty<Spare>();
    private const int PageSize = 20;
    private readonly Button _prev = new() { Text = "‹", Name = "PreviousPage" }, _next = new() { Text = "›", Name = "NextPage" };
    private readonly Label _bagTitle = new() { Modulate = Muted, HorizontalAlignment = HorizontalAlignment.Center };
    private int _pageIndex;
    private static int Category(ModuleInstance item) => item?.ModuleType switch {
        ModuleType.Flip => 2, ModuleType.Grab => 3, ModuleType.Grind => 4,
        ModuleType.Ollie => 5, ModuleType.Ultimate => 6, _ => 7
    };

    private void ApplyFilter(string selected = "")
    {
        string query = _search.Text.Trim();
        int filter = _filter.Selected, sort = _sort.Selected;
        bool Match(Spare b)
        {
            bool show = filter switch
            {
                0 => true,
                1 => b.Item != null,
                8 => _state.Data.Favorites.Contains(b.Id),
                9 => _state.Data.Locked.Contains(b.Id),
                _ => Category(b.Item) == filter
            };
            if (show && query.Length > 0)
            {
                string text = b.Item == null ? $"{b.Part.Active.Name} {b.Part.Mineral} {b.Part.Quality}" :
                    $"{EquipmentArt.Name(b.Item)} {b.Item.Rarity} {b.Item.ModuleType} " +
                    (b.Item.Trick == null ? "" : string.Join(" ", b.Item.Trick.Slots.Values.Select(s => $"{s.Active.Name} {s.Mineral}")));
                return text.Contains(query, StringComparison.OrdinalIgnoreCase);
            }
            return show;
        }
        var items = _spares.Where(Match);
        if (sort > 0) items = items.OrderBy(b => sort switch
        {
            1 => -(int)(b.Item?.Rarity ?? b.Part.Quality),
            2 => -(b.Item?.Trick?.Level ?? b.Part?.Rank ?? 0),
            _ => Category(b.Item)
        });
        _matches = items.ToArray();
        ShowPage(Math.Max(0,Array.FindIndex(_matches,s => s.Id == selected))/PageSize);
    }

    private void ShowPage(int index)
    {
        bool replace = _chosen?.GetParent() == _grid;
        if (replace) _chosen = null;
        foreach (Node child in _grid.GetChildren()) { _grid.RemoveChild(child); child.QueueFree(); }
        int pages = Math.Max(1,(_matches.Length+PageSize-1)/PageSize);
        _pageIndex = Math.Clamp(index,0,pages-1);
        _prev.Visible = _next.Visible = pages > 1;
        _prev.Disabled = _pageIndex == 0;
        _next.Disabled = _pageIndex == pages-1;
        _bagTitle.Text = pages == 1 ? "INVENTORY" : $"{_pageIndex+1}/{pages}";
        _bag.ScrollVertical = 0;
        foreach (var b in _matches.Skip(_pageIndex*PageSize).Take(PageSize)) Cell(b.Item,b.Part,-1);
        int count = _grid.GetChildCount();
        _empty.Visible = count == 0;
        _empty.Text = _filter.Selected == 0 && _search.Text == "" ? "No spare items" : "No matching items";
        if (count > 0)
            for (int i=count; i<PageSize; i++)
                _grid.AddChild(new Panel { CustomMinimumSize = new(56,61), Modulate = new Color("8290a3") });
        if (replace)
        {
            var next = _grid.GetChildren().OfType<Button>().FirstOrDefault(b => b.Visible) ?? _slots.GetNode<Button>("Slot2");
            next.EmitSignal(Button.SignalName.Pressed);
        }
    }

    private void Cell(ModuleInstance item, SubmoduleItem sub, int slot)
    {
        bool row = slot >= 0;
        bool empty = item == null && sub == null;
        var b = new EquipmentCell { Item = item, Part = sub, SlotIndex = slot, Equip = Equip, Augment = Workshop, Editable = !_mission || _practice && sub == null,
            Flat = true, CustomMinimumSize = row ? new(63,72) : new(56,61) };
        b.SetMeta("id", item?.InstanceId ?? sub?.InstanceId ?? "");
        if (row) b.Name = $"Slot{slot}";
        var color = empty ? Muted : Rarity(item?.Rarity ?? sub.Quality);
        b.SetMeta("category",empty ? 0 : Category(item));
        string kind = slot switch { 0 => "Jump", 1 => "Grind", 6 => "Ultimate", _ => "Trick" };
        if (row)
        {
            b.Position = slot switch {
                0 => new(0,268), 1 => new(213,268), 6 => new(107,278),
                _ => new(slot % 2 == 0 ? 0 : 213, slot < 4 ? 0 : 112)
            };
            b.Size = b.CustomMinimumSize;
        }
        b.Draw += () =>
        {
            bool selected = b == _chosen;
            var rect = new Rect2(Vector2.Zero,b.Size);
            b.DrawRect(rect, Ink.Lerp(color, selected ? .27f : b.IsHovered() ? .19f : .09f));
            var drag = GetViewport().GuiGetDragData();
            bool valid = drag.VariantType == Variant.Type.Object && drag.AsGodotObject() is EquipmentCell source && b.Accepts(source);
            b.DrawRect(rect, valid ? new Color("69f5bc") : b.IsHovered() ? Colors.White : selected ? Gold : color.Darkened(.48f), false, selected || valid ? 2 : 1);
            void Label(string text, int x, int y, int size, Color c, float width = -1) =>
                b.DrawString(ThemeDB.FallbackFont, new(x,y), text, HorizontalAlignment.Left, width, size, c);
            var center = new Vector2(b.Size.X/2,row ? 33 : 29);
            if (empty) Label("+",(int)center.X-7,40,20,Muted);
            else if (item == null) Crystal(b,center,sub.Mineral);
            else Glyph(b,center,item,1.06f);
            if (row)
            {
                Label(Keys[slot],5,13,10,Gold,55);
                b.DrawString(ThemeDB.FallbackFont,new(0,66), empty && slot == 6 ? "Ultimate" : empty ? "Empty" : slot == 0 ? kind : item.ModuleType.ToString(),
                    HorizontalAlignment.Center,b.Size.X,11,empty ? Muted : Colors.White);
            }
            else
            {
                if (item?.Trick != null) Label($"{item.Trick.Level}",36,12,10,color,19);
                if (sub != null)
                {
                    Label($"+{sub.Rank}",30,12,10,color);
                    string role = sub.Active.Role switch { SubmoduleRole.Offense => "ATK", SubmoduleRole.Defense => "DEF",
                        SubmoduleRole.Movement => "MOVE", _ => "UTIL" };
                    b.DrawString(ThemeDB.FallbackFont,new(0,55),role,HorizontalAlignment.Center,b.Size.X,10,Muted);
                }
            }
            Sockets(b,item?.Trick,new(center.X,51));
            string id = item?.InstanceId ?? sub?.InstanceId;
            if (_state.Data.Favorites.Contains(id)) Label("★",3,26,12,Gold);
            if (_state.Data.Locked.Contains(id)) Label("L",3,39,11,Colors.Cyan);
        };
        void PreviewCell()
        {
            if (GetViewport().GuiIsDragging()) return;
            if (!empty) Inspect(item,sub,true,slot);
            else _info.Text = $"[color=#ffd28a]{kind}   /   {Keys[slot]}[/color]\n\nEmpty\n" +
                (slot == 6 ? "Accepts Ultimate modules." : "Accepts Flip and Grab modules.");
        }
        b.MouseEntered += PreviewCell;
        b.MouseExited += () => Inspect(_selected,_loose);
        (row ? _slots : _grid).AddChild(b);
        if (empty)
        {
            b.FocusEntered += PreviewCell;
            b.FocusExited += () => Inspect(_selected,_loose);
            b.Pressed += () => { if (_chosen?.GetParent() == _grid && b.Accepts(_selected)) Equip(_selected,slot); };
            return;
        }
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
    }

    private void Inspect(ModuleInstance item, SubmoduleItem loose, bool preview = false, int slotIndex = -1)
    {
        if (item == null && loose == null) return;
        bool numbered = item?.ModuleType is ModuleType.Flip or ModuleType.Grab;
        int target = slotIndex is >= 2 and <= 5 ? slotIndex-1 : _key.Selected+1;
        var current = numbered ? _loadout.TrickFor(target) : item == null ? null : _loadout.GetModule(item.ModuleType);
        if (!preview)
        {
            _key.Visible = (!_mission || _practice) && numbered;
            _equip.Visible = (!_mission || _practice) && item != null;
            _equip.Disabled = current?.InstanceId == item?.InstanceId;
            _equip.Text = _equip.Disabled ? "Equipped" : current == null ? "Equip" : "Replace";
        }
        static string Paint(string value, Color tint) => $"[color=#{tint.ToHtml(false)}]{value}[/color]";
        if (loose != null)
        {
            _info.Text = Paint($"{loose.Active.Name}   +{loose.Rank}\n{loose.Quality}   /   {loose.Mineral}", Mineral(loose.Mineral)) +
                $"\n\n[color=#7feaff]▶ ACTIVE   /   {loose.Active.Role}[/color]\nStart or finish   ·   {loose.Active.OneShot}\nDuring   ·   {loose.Active.During}" +
                "\n\n[color=#80e6bc]◆ PASSIVE[/color]\n" + string.Join("\n",loose.Describe().Split('\n').Skip(1)) +
                (_mission ? "\n\nInstall aboard ship." : "\n\nDrag onto an equipped trick to preview installation.");
            _info.ScrollToLine(0);
            return;
        }
        var keys = Bindings(item);
        var text = Paint($"{EquipmentArt.Name(item)}   /   {item.Rarity} {item.ModuleType}", Rarity(item.Rarity)) +
            "\n" + Paint(keys.Length > 0 ? $"Equipped   ·   {keys}" : "In inventory", Gold);
        if ((!_mission || _practice) && _state.Data.CampaignVersion > 0)
        {
            var projected = PreviewLoadout(item,target);
            int before = Campaign.Rating(_state.Data,_loadout), after = Campaign.Rating(_state.Data,projected);
            text += $"\nRider Power  {before}" + (before == after ? "" : $" → {after}  ({after-before:+#;-#})");
            if (current != null && current.InstanceId != item.InstanceId)
            {
                text += "\n" + Paint($"Replaces {EquipmentArt.Name(current)}",Gold);
                if (item.Trick is {} next && current.Trick is {} old)
                    text += $"\nOutput {old.Rating(current.ModuleType):0} → {next.Rating(item.ModuleType):0}" +
                        $"    Time {old.Duration(current.ModuleType):0.00} → {next.Duration(item.ModuleType):0.00}s";
            }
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
                if (!t.Slots.TryGetValue(slot, out var s))
                {
                    text += "\n\n" + Paint($"◇  {label}   /   Empty",Muted);
                    continue;
                }
                var rank = s.Rank > 0 ? $" +{s.Rank}" : "";
                text += "\n\n" + Paint($"{label}   /   {s.Active.Name}{rank}   ·   {s.Mineral}", Mineral(s.Mineral));
                text += $"\n[color=#7feaff]▶ ACTIVE   /   {s.Active.Role}[/color]\n" + s.Active.Describe(slot);
                if (s.Passives.Length > 0) text += "\n[color=#80e6bc]◆ PASSIVE[/color]";
                foreach (var p in s.Passives)
                {
                    var stat = SubmoduleCatalog.Passive(p.Id);
                    decimal value = s.Upgraded(p) * (type == ModuleType.Ultimate ? TrickModule.UltimatePassive : 1);
                    text += "\n" + Paint($"{value:+0.##;-0.##;0}{(stat.Unit == BonusUnit.Percent ? "%" : " pp")} {stat.Stat}", new("80e6bc"));
                }
            }
        }
        else text += "\n" + GearItem.Describe(item);
        if (item.Properties.Any())
        {
            text += "\n\n" + Paint("PROPERTIES",Gold);
            foreach (var roll in item.Properties)
            {
                var def = ModulePropertyCatalog.GetDefinition(roll.PropertyId);
                text += "\n" + Paint($"{def.DisplayName}   ×{roll.BaseRollValue+.05f*roll.RefinementLevel:0.##}",Mineral(def.Mineral))
                    + "\n" + def.Description;
            }
        }
        if (current != null && current.InstanceId != item.InstanceId)
            text += "\n\n" + Paint("CURRENT   /   " + GearItem.Describe(current), Gold);
        _info.Text = text + (_state.SaveError.Length > 0 ? "\n" + _state.SaveError : "");
        _info.ScrollToLine(0);
    }
}
