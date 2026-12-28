using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static EquipmentArt;

public partial class InventoryScreen : ColorRect
{
    private static readonly Color Gold = GameUi.Amber, Muted = GameUi.Muted, Ink = GameUi.Ink;
    private readonly Control _page = new() { Size = new(960,540) };
    private readonly RichTextLabel _info = new() { Name = "ItemDetails", BbcodeEnabled = true };
    private readonly OptionButton _key = new() { Name = "TargetSlot", FitToLongestItem = false };
    private readonly Button _equip = new() { Name = "Equip" }, _work = new() { Name = "Workshop", Text = "Augment" };
    private readonly Button _sell = new() { Name = "Sell" };
    private readonly Label _hint = new() { Name = "GearHint", Modulate = Muted };
    private (string Text, int Slot, string AfterKey) _hintContent;
    private readonly GridContainer _grid = new() { Name = "SpareItems", Columns = 4, SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly OptionButton _filter = new() { Name = "ItemFilter", FitToLongestItem = false };
    private readonly OptionButton _sort = new() { Name = "Sort", FitToLongestItem = false };
    private readonly Label _empty = new() { Text = "No matching items", Modulate = Muted };
    private readonly VBoxContainer _legend = new();
    private readonly Label _inspect = GameUi.Heading("INSPECT",15);
    private ScrollContainer _bag;
    private readonly Control _slots = new();
    private RiderModel _portrait;
    private readonly Label _power = new();
    private GameState _state;
    private PlayerLoadout _loadout;
    private ModuleInstance _selected;
    private SubmoduleItem _loose;
    private bool _mission;
    private bool _practice;
    private bool _library;
    private Action _close;
    private TrickWorkshop _bench;
    private Button _chosen;
    private EquipmentCell _hovered;
    private PlayerController _player;
    private CharacterSheet _sheet;
    private Control _materials;
    private bool _statsFirst;
    private string GearHint => _library ? "Try a trick with empty sockets. These bindings last for this practice ride." :
        _practice ? "Practice only. Changing gear resets the damage meter." :
        _mission && _loose != null ? "Install loose parts at Augments aboard ship." :
        _mission ? "Equip now. Extract to keep your finds and loadout changes." :
        _selected?.Gear != null ? (_loadout.GetModule(_selected.ModuleType)?.InstanceId == _selected.InstanceId
            ? "Equipped. Remove to restore the default color."
            : "Preview the color here. Equip to apply bonuses.") :
        PowerSort ? "Best Power gain per module. Filter by range or change keys." :
        "Drag a module onto Ren or choose a slot to compare.";

    private void SetHint(string text, int slot = -1, string afterKey = "")
    {
        _hintContent = (text,slot,afterKey);
        RefreshHint();
    }

    private void RefreshHint()
    {
        var (text,slot,afterKey) = _hintContent;
        _hint.Text = slot < 0 ? text : $"{text} [{SlotLabel(slot)}]{afterKey}";
    }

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
        _practice = _mission && state.ActiveMission is { Practice:true, Race:null };
        _player = current;
        _loadout = current?.Loadout ?? state.Loadout();
        _statsFirst = stats;
        _close = close;
        Color = Ink;
        Theme = GameUi.Create();
        GameUi.Deck(this);
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_page);
        _page.SetAnchorsAndOffsetsPreset(LayoutPreset.Center, LayoutPresetMode.KeepSize);
        Place(GameUi.Title("INVENTORY",21),16,11,154,30);
        Prefix(_power,"Power",23);
        _power.AddThemeColorOverride("font_color",Gold);
        _power.AddThemeFontOverride("font",GameUi.Display);
        Place(_power,175,11,140,30);
        Panel Frame(string name,int x,int width)
        {
            var frame = Place(new Panel { Name = name },x,59,width,411);
            GameUi.Frame(frame);
            return frame;
        }
        Frame("InventoryPanel",16,277);
        var mount = Frame("EquippedPanel",303,300);
        Frame("InspectorPanel",613,331);
        Place(_filter,28,71,120,30);
        Place(_search,153,71,128,30);
        foreach (var name in new[] { "All items", "Modules", "Flips", "Grabs", "Grinds", "Jumps", "Ultimates", "Loose parts",
            "Favorites", "Locked", "Ranged", "Close range", "Hold attacks", "Rider gear", "Visors", "Hulls", "Boards" })
            _filter.AddItem(name);
        var sky = GameUi.Nebula;
        mount.Draw += () =>
        {
            var center = new Vector2(150,168);
            mount.DrawTextureRect(sky,new Rect2(10,43,280,249),false,new Color(1,1,1,.38f));
            MenuArt.Sunset(mount,center,84,new("181833"));
            var trails = new Random(74);
            for (int i=0;i<22;i++)
            {
                var p = new Vector2(trails.Next(16,203),trails.Next(66,277));
                mount.DrawLine(p,p+new Vector2(1,-.23f)*trails.Next(24,80),new Color(i%2==0 ? GameUi.Cyan : Gold,.37f),1,true);
            }
            for (int i=0;i<3;i++)
            {
                float half = 66-15*i;
                mount.DrawLine(new(150-half,281+4*i),new(150+half,281+4*i),new Color(GameUi.Cyan,.54f-.18f*i),1);
            }
        };
        if (!_mission)
        {
            Place(new Button { Name = "Manage", Text = "Manage" },499,10,104,34).Pressed += Manage;
            Place(new Button { Name = "Train", Text = "Practice" },397,10,96,34).Pressed += () =>
            {
                if (state.StartPractice() && GetTree().ChangeSceneToFile("res://scenes/world/World.tscn") != Error.Ok)
                    state.EndPractice();
            };
        }
        _filter.TooltipText = "A trick can have both ranges. Hold attacks finds grabs with an offensive During socket.";
        _search.TooltipText = "Search by name, passive, mineral, quality, synergy, ranged or close range.";
        _filter.ItemSelected += _ =>
        {
            ApplyFilter();
            _bag.ScrollVertical = 0;
            _filter.GrabFocus();
        };
        var materials = Place(new Button { Text = "Materials", Name = "Materials", Icon = Icon("Minerals"), ExpandIcon = true },618,10,109,34);
        materials.AddThemeConstantOverride("icon_max_width",21);
        materials.Pressed += ShowMaterials;
        var statsButton = Place(new Button { Name = "Stats" },733,10,111,34);
        statsButton.Pressed += ShowStats;
        var back = Place(new Button { Name = "Back" },850,10,94,34);
        back.Pressed += Close;
        GameUi.BackHint(back,state.Settings,"Back");
        Place(GameUi.Heading("EQUIPPED",16),319,72,110,28);
        if (_practice)
        {
            var library = Place(new Button { Name = "TrickLibrary", Text = "Trick library" },478,10,130,34);
            library.Pressed += () =>
            {
                _search.Clear();
                _library = !_library;
                library.Text = _library ? "My gear" : "Trick library";
                _search.PlaceholderText = _library ? "Find trick" : "Search spares";
                _grid.Columns = _library ? 1 : 4;
                // Keep the category IDs shared with the normal bag.
                for (int i=0;i<_filter.ItemCount;i++)
                    _filter.SetItemDisabled(i,_library && i is not (2 or 3 or 4));
                _filter.Select(_library ? 2 : 0);
                _sort.Clear();
                foreach (var mode in _library ? new[] { "Trick order", "Name", "Base time" } : BagOrder)
                    _sort.AddItem(mode);
                Populate(Slot(_loadout,2).InstanceId);
                if (_grid.GetChildCount()>0) _grid.GetChild<Control>(0).GrabFocus();
                SetHint(GearHint);
            };
        }
        if (_mission) Place(GameUi.Heading(_practice ? "PRACTICE" : "RIDE   /   PAUSED",15),320,13,150,27);
        else Place(new Button { Name = "Race", Text = "Race", TooltipText = "Local ghost race · Two riders take turns on the same course" },319,10,72,34).Pressed += () =>
        {
            if (state.StartRace() && GetTree().ChangeSceneToFile("res://scenes/world/World.tscn") != Error.Ok)
                state.EndPractice();
        };
        if (_mission && !_practice && state.ActiveMission is { } ride && ride.Cargo.Count + ride.Parts.Count > 0)
        {
            var legend = Place(GameUi.Heading("NEW CARGO",13),490,13,104,27);
            legend.Modulate = GameUi.Mint;
            legend.Draw += () => legend.DrawRect(new Rect2(0,24,82,2),Colors.White);
        }
        Place(_bagTitle,162,109,119,22);
        _bagTitle.MouseFilter = MouseFilterEnum.Ignore;
        Place(_prev,162,105,30,30).Pressed += () => ShowPage(_pageIndex-1);
        Place(_next,251,105,30,30).Pressed += () => ShowPage(_pageIndex+1);
        Place(_sort,28,105,129,30);
        foreach (var mode in BagOrder) _sort.AddItem(mode);
        if (!_practice)
        {
            _sort.AddItem("Power gain");
            _sort.TooltipText = "Power gain compares each spare in its best slot. Loose parts appear last.";
        }
        _sort.ItemSelected += _ =>
        {
            Populate(PowerSort ? null : _selected?.InstanceId ?? _loose.InstanceId);
            _bag.ScrollVertical = 0;
            _sort.GrabFocus();
            SetHint(GearHint);
        };
        Place(_inspect,629,72,205,25);
        _inspect.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _search.TextChanged += _ => ApplyFilter();
        _search.TextSubmitted += _ => _filter.GrabFocus();
        Preview();
        Place(GameUi.Heading("RIDER GEAR",13),319,352,141,22).MouseFilter = MouseFilterEnum.Ignore;
        Place(new Label { Text = "PASSIVE", Modulate = Muted, HorizontalAlignment = HorizontalAlignment.Right },
            490,351,98,22).MouseFilter = MouseFilterEnum.Ignore;
        Place(_slots,315,107,276,352);
        _grid.AddThemeConstantOverride("h_separation",5);
        _grid.AddThemeConstantOverride("v_separation",4);
        _bag = Place(new ScrollContainer { FollowFocus = true, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled },29,141,251,317);
        _bag.AddChild(_grid);
        Place(_empty,39,141,232,24);
        Place(_legend,39,176,232,279);
        _legend.AddChild(GameUi.Heading("TRICK ICONS",14));
        _legend.AddChild(new Label { Text = "One stripe per mineral.\nStart   →   During   →   Complete" });
        _legend.AddChild(GameUi.Heading("ITEM QUALITY",14));
        foreach (var grade in Enum.GetValues<ModuleRarity>())
        {
            var label = new Label { Text = grade.ToString() };
            label.AddThemeStyleboxOverride("normal",new StyleBoxEmpty { ContentMarginLeft = 26 });
            label.Draw += () => QualityBolt(label,grade,new(10,label.Size.Y/2));
            _legend.AddChild(label);
        }
        Place(_info,629,105,300,349);
        _info.FocusMode = FocusModeEnum.All;
        _info.AddThemeConstantOverride("line_separation", 2);
        _info.AddThemeFontSizeOverride("normal_font_size",15);
        SetHint(GearHint);
        _hint.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _hint.VerticalAlignment = VerticalAlignment.Center;
        Place(_hint,20,474,578,44);
        Place(_sell,16,478,166,36).Pressed += ConfirmSale;
        GameUi.Danger(_sell);
        Place(_key,426,71,164,30);
        _key.TooltipText = "Compare with this slot. A trick bound to several keys contributes its bonuses once.";
        _work.TooltipText = "Install or upgrade submodules and tune this trick.";
        _sell.TooltipText = "Review the sale before permanently removing this item.";
        for (int i = 0; i < PlayerLoadout.TrickCount; i++) _key.AddItem("");
        _key.ItemSelected += _ =>
        {
            _explicitTarget = true;
            _lastSwap = null;
            _pinnedView = null;
            Inspect(_selected,_loose);
            SetHint(GearHint);
        };
        Place(_equip,613,478,160,36);
        GameUi.Primary(_equip);
        _equip.Pressed += () => Equip(_selected,TargetSlot(_selected));
        Place(_work, 783, 478, 161, 36);
        _work.Pressed += () => Workshop(_selected,null);
        AddComparison();
        AddSockets();
        var firstGrab = !_mission && state.Data.CampaignVersion > 0 && state.Data.CompletedMissionCount == 1
            ? state.Data.Inventory.FirstOrDefault(g => g.Name == "Nose grab" && !state.Data.TrickKeys.ContainsValue(g.Id))
            : null;
        int emptyKey = Enumerable.Range(1,PlayerLoadout.TrickCount).FirstOrDefault(k => _loadout.TrickFor(k) == null);
        if (firstGrab != null && emptyKey > 0)
        {
            SetHint("Equip Nose grab on",emptyKey+1,". Alternate tricks for full power.");
            _key.Select(emptyKey-1);
            Populate(firstGrab.Id);
        }
        else Populate(_mission ? FirstRideSelection() : Slot(_loadout, 2).InstanceId);
        GameUi.FollowInput(this,state.Settings,() =>
        {
            statsButton.Text = $"Stats [{state.Settings.StatsHint}]";
            UpdateBindings();
        });
        if (stats) ShowStats();
    }

    private string FirstRideSelection()
    {
        var cargo = _state.ActiveMission?.Cargo;
        return cargo?.LastOrDefault(g => !_loadout.GetAllModules().Any(m => m.InstanceId == g.Id))?.Id
            ?? Slot(_loadout,2).InstanceId;
    }

    private int TargetSlot(ModuleInstance item, int hovered = -1) => item?.ModuleType switch
    {
        ModuleType.Ollie => 0, ModuleType.Grind => 1, ModuleType.Ultimate => UltimateSlot,
        ModuleType.Visor or ModuleType.Hull or ModuleType.Board => GearIndex(item.ModuleType),
        ModuleType.Flip or ModuleType.Grab => hovered is >= 2 and < UltimateSlot ? hovered : _key.Selected+2,
        _ => -1
    };

    private int SpareTarget(ModuleInstance item)
    {
        if (PowerSort && item?.ModuleType is (ModuleType.Flip or ModuleType.Grab) &&
            (!_explicitTarget || item != _selected)) return _swaps[item.InstanceId].Key+1;
        if (!_explicitTarget)
            for (int i=2;i<UltimateSlot;i++)
                if (Slot(_loadout,i) == null) return i;
        return _key.Selected+2;
    }

    private void Equip(ModuleInstance item, int slot)
    {
        if (item == null) return;
        var before = _loadout;
        bool remove = item.Gear != null && Slot(before,slot)?.InstanceId == item.InstanceId;
        bool keepParts = _parts.IsVisibleInTree() && item == _selected && slot == _target;
        if (_practice)
        {
            _loadout = remove ? _loadout.WithoutGear(item.ModuleType) : _loadout.WithModule(item,slot-1);
            _player.GetParent<World>().TryPracticeKit(_loadout);
            _state.Sounds.Play(GameAudio.Cue.Equip);
        }
        else if (_mission)
        {
            if (!_state.EquipForRide(_player,item,slot-1,remove))
            {
                SetHint("Could not change this slot.");
                return;
            }
            _loadout = _player.Loadout;
        }
        else
        {
            if (remove) _state.RemoveGear(item.ModuleType);
            else _state.Equip(item,slot-1);
            _loadout = _state.Loadout();
        }
        Populate(remove ? before.TrickFor(1).InstanceId : item.InstanceId);
        if (remove)
        {
            SetHint(Slot(_loadout,slot) == null ? $"Removed {EquipmentArt.Name(item)}. Original color restored." : _state.SaveError);
            return;
        }
        if (Slot(_loadout,slot)?.InstanceId != item.InstanceId)
        {
            SetHint(_state.SaveError.Length > 0 ? _state.SaveError : "Could not equip this module.");
            return;
        }
        _slots.GetNode<Button>($"Slot{slot}").GrabFocus();
        if (Slot(before,slot) is { } previous && previous.InstanceId != item.InstanceId)
        {
            _lastSwap = (before,slot);
            if (keepParts) _pinnedView = 1;
            Inspect(_selected,null);
        }
        string advice = item.ModuleType != ModuleType.Grab ? "" : TapGrab(item)
            ? ". Tap in the air." : ". Hold through reach. Release before landing.";
        SetHint($"{(_practice ? "Practice only" : "Equipped")}   ·   {EquipmentArt.Name(item)}",item.Gear != null ? -1 : slot,advice);
    }

    private void Preview()
    {
        var portrait = Place(new TextureRect { Name = "RiderPreview", MouseFilter = MouseFilterEnum.Ignore,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize },370,103,166,245);
        portrait.Texture = RiderModel.Portrait(portrait, out _portrait);
    }

    private void ConfirmSale()
    {
        string id = _selected?.InstanceId ?? _loose.InstanceId;
        int price = _state.SalePrice(id);
        if (price == 0) return;
        string name = _selected == null ? _loose.Active.Name : EquipmentArt.Name(_selected);
        var warning = $"Sell {name} for {price} scrap?" +
            (_selected?.Trick is { } trick ? $"\nIncludes all {trick.Slots.Count} installed submodules." : "") +
            "\nThis cannot be undone.";
        GameUi.Confirm(this,"Sell equipment",warning,"Sell",() =>
        {
            SetHint(_state.SellItem(id));
            _loadout = _state.Loadout();
            Populate(_loadout.TrickFor(1).InstanceId);
        });
    }

    private void ShowMaterials()
    {
        _page.Hide();
        _materials = new Control { Name = "MaterialsPage", Size = new(960,540) };
        AddChild(_materials);
        _materials.SetAnchorsAndOffsetsPreset(LayoutPreset.Center, LayoutPresetMode.KeepSize);
        var data = _state.Data;
        var world = _mission ? GetTree().CurrentScene as World : null;
        var back = new Button { Position = new(776,9), Size = new(154,36) };
        _materials.AddChild(back);
        GameUi.BackHint(back,_state.Settings,"Inventory");
        back.Pressed += HideMaterials;
        back.GrabFocus();
        void Text(string text, int x, int y, Color color, int width = 330)
        {
            _materials.AddChild(new Label {
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                Text = text, Position = new(x,y), Size = new(width,0), Modulate = color
            });
        }
        var title = GameUi.Title(_mission ? "Materials   /   Paused" : "Materials   /   Ship");
        title.Position = new(30,13);
        _materials.AddChild(title);
        void PanelAt(int x,int y,int w,int h)
        {
            var panel = new Panel { Position = new(x,y), Size = new(w,h) };
            GameUi.Frame(panel);
            _materials.AddChild(panel);
        }
        PanelAt(22,68,544,278);
        PanelAt(578,68,360,449);
        void Part(string icon,string name,int x,int y)
        {
            var label = GameUi.Heading(name,16);
            Prefix(label,icon,24);
            label.Position = new(x,y);
            _materials.AddChild(label);
        }
        var table = MaterialTable.Build(_state, world);
        _materials.AddChild(table);
        table.Position = new(46,87);
        table.Size = new(496,240);
        Text(_mission ? "Extract to keep carried cargo. Stored counts exclude this run."
            : "Stored minerals are raw. Plasma is shown separately.", 30,357,Muted,536);
        Text("Verdant and Lumen are secondary minerals. Collect them on routes or deploy a drill at a matching site.",30,384,Colors.White,536);
        Part("Extractor",$"Extractors   {data.Extractors}",30,440);
        Text("Remove a part and keep its upgrades.",239,443,Colors.White,321);
        Part("Installer",$"Installers   {data.Installers}",30,480);
        Text("Fit a loose part into an empty socket.",239,483,Colors.White,321);
        Part("Scrap","SCRAP",598,86);
        Text("Probes cost 3, 6 or 9 scrap after the first. Hull and ollie use scrap first, then raw minerals.",598,115,Colors.White,314);
        Part("Minerals","RAW MINERALS",598,195);
        Text(data.WorkshopUnlocked ? "Foundry   /   1 raw → 1 matching plasma."
            : "After one clear, unlock Augments to refine at the Foundry (1:1).",598,224,Colors.White,314);
        Part("Plasma","PLASMA",598,294);
        Text("Focus uses matching plasma. Higher tiers add neighbors on the wheel. Reactor, armor and core accept any type.",598,323,Colors.White,314);
        Part("Tuner","TUNERS",598,407);
        Text("At Augments, tune a trick for power or speed.",598,436,Colors.White,314);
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
        if (!e.IsActionPressed("inventory") && !e.IsActionPressed("stats") && !e.IsActionPressed("ui_cancel"))
        {
            if (_page.Visible && !GetViewport().GuiIsDragging()) HandleShortcut(e);
            return;
        }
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
        _bench.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect,margin:18);
        _bench.OffsetTop = 10;
        _bench.Open(_state,host.InstanceId,ReturnFromWorkshop,part:part,
            trigger:part == null ? _selectedSocket : null);
    }

    private void ReturnFromWorkshop()
    {
        var id = _bench.HostId;
        var slot = _bench.SelectedTrigger;
        _bench.QueueFree();
        _bench = null;
        _page.Show();
        _loadout = _state.Loadout();
        Populate(id);
        if (_selected?.InstanceId == id && _selected.Trick != null)
        {
            if (_views.Visible) PinView(2);
            _sockets.GetChild<Button>((int)slot).GrabFocus();
        }
    }

    private string Bindings(ModuleInstance item) => string.Join(" ", Enumerable.Range(0, Keys.Length)
        .Where(i => Slot(_loadout,i)?.InstanceId == item.InstanceId).Select(i => Keys[i]));

    // Switching input devices must not rebuild the grid or reset scroll and focus.
    private void UpdateBindings()
    {
        RefreshHint();
        foreach (Control cell in _slots.GetChildren()) cell.QueueRedraw();
        if (_library) foreach (Control cell in _grid.GetChildren()) cell.QueueRedraw();
        for (int i=2;i<UltimateSlot;i++)
        {
            var bound = Slot(_loadout,i);
            _key.SetItemText(i-2,$"[{Keys[i]}]   {(bound == null ? "Empty" : SlotName(bound))}");
        }
        if (_detailHost != null) BoundLabel(_detailHost);
        if (_selected != null && _equip.Visible) EquipLabel(_selected,TargetSlot(_selected));
    }

    private void Populate(string selected)
    {
        _lastSwap = null;
        _pinnedView = null;
        _selectedSocket = null;
        _explicitTarget = false;
        _originalKey = _dragSlot = -1;
        // Removing the old drop target can emit MouseExited while its siblings are being removed.
        _chosen = _hovered = null;
        _selected = null;
        _loose = null;
        int power = Campaign.Rating(_state.Data,_loadout);
        _power.Text = $"Power   {power}";
        foreach (var parent in new Control[] { _grid, _slots })
            foreach (Node child in parent.GetChildren()) { parent.RemoveChild(child); child.QueueFree(); }
        for (int i = 0; i < FirstGearSlot + RiderGear.Slots.Count; i++) Cell(Slot(_loadout,i), null, i);
        UpdateBindings();
        var data = _state.Data;
        var equipped = _loadout.GetAllModules().ToDictionary(module => module.InstanceId);
        _spares.Clear();
        if (_library)
        {
            // Temporary equipment lives only in this inventory and the practice
            // rider's loadout. Never add it to a campaign or a race.
            foreach (var family in new[] { ModuleType.Flip, ModuleType.Grab, ModuleType.Grind })
            for (int index=0;index<TrickModule.Count(family);index++)
            {
                string id = $"practice-{family}-{index}";
                var sample = equipped.GetValueOrDefault(id)
                    ?? new ModuleInstance(id,family,ModuleRarity.Common,Array.Empty<RolledModuleProperty>(),
                        TrickModule.Technique(family,index).Name) { Trick = new() { Variant = index } };
                _spares.Add(new(sample,null));
            }
        }
        else
        {
            if (_mission && _state.ActiveMission is { Practice:false } run)
            {
                foreach (var gear in run.Cargo.AsEnumerable().Reverse())
                    if (!equipped.ContainsKey(gear.Id)) _spares.Add(new(gear.Build(),null));
                foreach (var sub in run.Parts.AsEnumerable().Reverse()) _spares.Add(new(null,sub));
            }
            foreach (var gear in data.Inventory.AsEnumerable().Reverse().Concat(data.StarterTricks))
                if (!equipped.ContainsKey(gear.Id)) _spares.Add(new(gear.Build(),null));
            var jump = _state.BasicJump();
            if (!equipped.ContainsKey(jump.InstanceId)) _spares.Add(new(jump,null));
            foreach (var sub in data.Loose.AsEnumerable().Reverse()) _spares.Add(new(null,sub));
        }
        _swaps.Clear();
        if (PowerSort)
        {
            foreach (var spare in _spares)
            {
                if (spare.Item == null) continue;
                var (key,rating) = Campaign.BestSwap(data,_loadout,spare.Item);
                _swaps[spare.Id] = (key,rating-power);
            }
        }
        ApplyFilter(selected);
        if (selected == null && _matches.Length > 0) selected = _matches[0].Id;
        var focus = _slots.GetChildren().OfType<Button>().FirstOrDefault(b => b.GetMeta("id").AsString() == selected)
            ?? _grid.GetChildren().OfType<Button>().FirstOrDefault(b => b.Visible && b.GetMeta("id").AsString() == selected)
            ?? _slots.GetNode<Button>("Slot2");
        focus.GrabFocus();
        focus.EmitSignal(Button.SignalName.Pressed);
    }

    private readonly record struct Spare(ModuleInstance Item, SubmoduleItem Part)
    {
        public string Id => Item?.InstanceId ?? Part.InstanceId;
        public bool HasAttack(bool ranged) => Item?.Trick?.HasAttack(ranged) == true;
    }
    private readonly List<Spare> _spares = new();
    private Spare[] _matches = Array.Empty<Spare>();
    private static readonly string[] BagOrder = { "Newest", "Quality", "Level / rank", "Type" };
    private bool PowerSort => !_practice && _sort.Selected == BagOrder.Length;
    private readonly Dictionary<string,(int Key,int Gain)> _swaps = new();
    private int PageSize => _library ? 8 : 20;
    private readonly Button _prev = new() { Text = "‹", Name = "PreviousPage" }, _next = new() { Text = "›", Name = "NextPage" };
    private readonly Label _bagTitle = new() { Modulate = Muted, HorizontalAlignment = HorizontalAlignment.Center };
    private int _pageIndex;
    private static int Category(ModuleInstance item) => item?.ModuleType switch {
        ModuleType.Flip => 2, ModuleType.Grab => 3, ModuleType.Grind => 4,
        ModuleType.Ollie => 5, ModuleType.Ultimate => 6,
        ModuleType.Visor => 14, ModuleType.Hull => 15, ModuleType.Board => 16, _ => 7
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
                1 => b.Item != null && b.Item.Gear == null,
                8 => _state.Data.Favorites.Contains(b.Id),
                9 => _state.Data.Locked.Contains(b.Id),
                10 => b.HasAttack(true),
                11 => b.HasAttack(false),
                12 => b.Item?.ModuleType == ModuleType.Grab &&
                    b.Item.Trick?.Slots.GetValueOrDefault(TrickTrigger.During)?.Active.Role == SubmoduleRole.Offense,
                13 => b.Item?.Gear != null,
                _ => Category(b.Item) == filter
            };
            if (show && query.Length > 0)
            {
                if (query.Equals("ranged",StringComparison.OrdinalIgnoreCase)) return b.HasAttack(true);
                if (query.Equals("close range",StringComparison.OrdinalIgnoreCase)) return b.HasAttack(false);
                string text = b.Item == null ? $"{b.Part.Active.Name} {b.Part.Mineral} {b.Part.Quality} {b.Part.UpgradeLabel}" :
                    $"{EquipmentArt.Name(b.Item)} {b.Item.Rarity} {b.Item.ModuleType} " +
                    (b.Item.Synergy == null ? "" : $"Synergy {b.Item.Synergy.Describe(b.Item.Trick)} ") +
                    (b.Item.Trick == null ? "" : string.Join(" ", b.Item.Trick.Slots.Values.Select(s => $"{s.Active.Name} {s.Mineral}")));
                var rolls = b.Item?.Gear?.Passives ?? b.Part?.Passives ?? b.Item?.Trick?.Slots.Values.SelectMany(s => s.Passives);
                return text.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                    rolls?.Any(p => PassiveCatalog.Get(p.Id).Stat.Contains(query,StringComparison.OrdinalIgnoreCase)) == true;
            }
            return show;
        }
        var items = _spares.Where(Match);
        if (_library && sort==1) items = items.OrderBy(b => b.Item.DisplayName);
        else if (_library && sort==2) items = items.OrderBy(b => b.Item.Trick.Duration(b.Item.ModuleType));
        else if (PowerSort) items = items.OrderByDescending(b => b.Item == null ? int.MinValue : _swaps[b.Id].Gain);
        else if (sort > 0) items = items.OrderBy(b => sort switch
        {
            1 => -(int)(b.Item?.Rarity ?? b.Part.Quality),
            2 => -(b.Item?.Level ?? b.Part?.Rank ?? 0),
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
        _bagTitle.Text = pages == 1 ? (_matches.Length == 1 ? "1 item" : $"{_matches.Length} items") : $"{_pageIndex+1}/{pages}";
        _bag.ScrollVertical = 0;
        foreach (var b in _matches.Skip(_pageIndex*PageSize).Take(PageSize)) Cell(b.Item,b.Part,-1);
        int count = _grid.GetChildCount();
        _empty.Visible = count == 0;
        _legend.Visible = count == 0;
        _empty.Text = _filter.Selected == 0 && _search.Text == "" ? "No spare items" : "No matching items";
        if (count > 0 && !_library)
            for (int i=count; i<PageSize; i++)
                _grid.AddChild(new Panel { CustomMinimumSize = new(56,60), Modulate = new Color("8290a3") });
        if (replace)
        {
            var next = _grid.GetChildren().OfType<Button>().FirstOrDefault(b => b.Visible) ?? _slots.GetNode<Button>("Slot2");
            next.EmitSignal(Button.SignalName.Pressed);
        }
    }

    private void Cell(ModuleInstance item, SubmoduleItem sub, int slot)
    {
        bool row = slot >= 0;
        bool gearSlot = slot >= FirstGearSlot;
        bool sample = !row && _library;
        bool empty = item == null && sub == null;
        var b = new EquipmentCell { Item = item, Part = sub, SlotIndex = slot, Equip = Equip, Augment = Workshop, Editable = !_mission || sub == null,
            Flat = true, CustomMinimumSize = gearSlot ? new(88,79) : row ? new(63,72) : sample ? new(242,35) : new(56,60) };
        b.AccessibilityName = item != null ? EquipmentArt.Name(item) : sub?.Active.Name ?? (gearSlot ? $"Empty {SlotLabel(slot)}" : "Empty slot");
        if (item?.Trick != null) b.AccessibilityDescription = SocketSummary(item);
        if (item?.Gear != null) b.AccessibilityDescription = GearItem.Describe(item);
        int? gain = !row && item != null && PowerSort ? _swaps[item.InstanceId].Gain : null;
        if (gain.HasValue)
        {
            b.SetMeta("power_gain",gain.Value);
            b.AccessibilityDescription = $"Best swap: {gain:+#;-#;0} Power. {b.AccessibilityDescription}";
        }
        b.SetMeta("id", item?.InstanceId ?? sub?.InstanceId ?? "");
        bool cargo = !empty && _mission && _state.ActiveMission is { } run &&
            (item != null ? run.Cargo.Any(g => g.Id == item.InstanceId) : run.Parts.Contains(sub));
        if (cargo)
        {
            b.SetMeta("cargo",true);
            b.AccessibilityDescription = "Mission cargo. Extract to keep. " + b.AccessibilityDescription;
        }
        if (row) b.Name = $"Slot{slot}";
        var color = empty ? Muted : item != null ? Accent(item) : Mineral(sub.Mineral);
        b.SetMeta("category",empty ? 0 : Category(item));
        if (row)
        {
            b.PreviewDrop = PreviewDrop;
            b.Position = slot switch {
                >= FirstGearSlot => new(94*(slot-FirstGearSlot),270),
                0 => new(0,167), 1 => new(213,83), UltimateSlot => new(213,167),
                _ => new(slot % 2 == 0 ? 0 : 213, slot < 4 ? 0 : 83)
            };
            b.Size = b.CustomMinimumSize;
        }
        b.Draw += () =>
        {
            bool selected = b == _chosen;
            bool target = row && slot == _target;
            var drag = GetViewport().GuiGetDragData();
            bool valid = drag.VariantType == Variant.Type.Object && drag.AsGodotObject() is EquipmentCell source && b.Accepts(source);
            var edge = target ? GameUi.Cyan : valid ? GameUi.Mint : selected || b.HasFocus() ? Gold :
                b.IsHovered() ? Colors.White : color.Darkened(.55f);
            float w = b.Size.X, h = b.Size.Y;
            Vector2[] rim = [new(6,0),new(w,0),new(w,h-6),new(w-6,h),new(0,h),new(0,6),new(6,0)];
            b.DrawColoredPolygon(rim[..6],Ink.Lerp(color,selected ? .16f : b.IsHovered() ? .14f : .06f));
            b.DrawPolyline(rim,edge,selected || valid || target || b.HasFocus() ? 2 : 1,true);
            if (selected || target || b.HasFocus()) GameUi.Slab(b,new(5,0,w-10,3),edge,2);
            void Label(string text, int x, int y, int size, Color c, float width = -1) =>
                b.DrawString(GameUi.Display, new(x,y), text, HorizontalAlignment.Left, width, size, c);
            if (cargo) b.DrawRect(new Rect2(4,h-4,w-11,2),GameUi.Mint);
            if (sample)
            {
                Glyph(b,new(19,17),item,.88f);
                b.DrawString(GameUi.Body,new(39,23),EquipmentArt.Name(item),HorizontalAlignment.Left,147,14,GameUi.Paper);
                string binding = Bindings(item);
                string suffix = binding.Length>0 ? $"[{binding}]" : $"{item.Trick.Duration(item.ModuleType):0.00}s";
                b.DrawString(GameUi.Body,new(177,23),suffix,HorizontalAlignment.Right,59,13,binding.Length>0 ? GameUi.Mint : Muted);
                return;
            }
            if (gearSlot)
            {
                string title = SlotLabel(slot);
                var ink = empty ? Muted : color;
                GameUi.Slab(b,new(6,h-22,w-12,18),new Color(ink,.12f),4);
                Symbol(b,SlotIcon(RiderGear.Slots[slot-FirstGearSlot]),new(w/2,33),39,empty ? new Color(Muted,.52f) : color);
                b.DrawString(GameUi.Italic,new(0,h-8),title.ToUpperInvariant(),HorizontalAlignment.Center,w,13,empty ? Muted : GameUi.Cream);
                if (empty) Label("+",69,17,15,target ? GameUi.Cyan : Muted);
                else Label($"Lv {item.Level}",6,15,11,b.HasFocus() ? Gold : color);
                if (item?.Synergy != null) SynergyMark(b,new(w-12,44));
                if (!empty) QualityBolt(b,item.Rarity,new(w-12,12));
                return;
            }
            var center = new Vector2(b.Size.X/2,sub == null ? 36 : 30);
            if (empty) Label("+",(int)center.X-7,40,20,Muted);
            else if (item == null) Crystal(b,center,sub.Mineral);
            else Glyph(b,center,item,1.25f);
            if (row)
            {
                if (selected || target) GameUi.Slab(b,new(2,2,40,15),edge,3);
                var keyColor = selected || target ? Ink : GameUi.Cream;
                if (Keys[slot].Length > 5)
                    b.DrawString(GameUi.Body,new(5,14),Keys[slot],HorizontalAlignment.Left,36,11,keyColor);
                else Label(Keys[slot],6,14,12,keyColor,36);
                string name = empty ? slot == UltimateSlot ? "Ultimate" : "Empty" : slot == 0 ? "Jump" : SlotName(item);
                int fontSize = GameUi.Body.GetStringSize(name,fontSize:13).X > b.Size.X-3 ? 11 : 13;
                b.DrawString(GameUi.Body,new(0,67),name,HorizontalAlignment.Center,b.Size.X,fontSize,empty ? Muted : Colors.White);
            }
            else
            {
                if (gain.HasValue) Label($"{gain:+#;-#;0}",4,14,12,gain > 0 ? GameUi.Mint : gain < 0 ? GameUi.Warning : Muted,34);
                else if (item?.Level > 0) Label($"Lv {item.Level}",4,14,11,Muted,34);
                if (sub != null)
                {
                    if (sub.Rank > 0) Label(MineralWheel.ShortLabel(sub.Rank),4,14,11,Muted,34);
                    string role = sub.Active.Role switch { SubmoduleRole.Offense => "ATK", SubmoduleRole.Defense => "DEF",
                        SubmoduleRole.Movement => "MOVE", _ => "UTIL" };
                    b.DrawString(GameUi.Display,new(0,56),role,HorizontalAlignment.Center,b.Size.X,11,Muted);
                }
            }
            if (!empty) QualityBolt(b,item?.Rarity ?? sub.Quality,new(b.Size.X-11,11));
            if (item?.Synergy != null) SynergyMark(b,new(b.Size.X-9,48));
            string id = item?.InstanceId ?? sub?.InstanceId;
            if (_state.Data.Favorites.Contains(id)) Label("★",3,26,12,Gold);
            if (_state.Data.Locked.Contains(id)) Label("L",3,39,11,Colors.Cyan);
        };
        void PreviewCell()
        {
            if (GetViewport().GuiIsDragging() || _chosen == b) return;
            if (!empty) Inspect(item,sub,true,row ? slot : SpareTarget(item));
            else if (_chosen?.GetParent() == _grid && b.Accepts(_selected)) Inspect(_selected,null,true,slot);
            else
            {
                ResetComparison();
                _portrait.ApplyGear(_loadout);
                _inspect.AddThemeColorOverride("font_color",GameUi.Paper);
                _inspect.Text = gearSlot ? $"EMPTY   /   {SlotLabel(slot).ToUpperInvariant()}" :
                    slot == UltimateSlot ? "EMPTY   /   ULTIMATE" : $"EMPTY   /   TRICK {slot-1}";
                _info.Text = gearSlot ? GearAbout(RiderGear.Slots[slot-FirstGearSlot]) +
                    "\n\nExtract to keep gear. Your second, third and fourth clears each award a different slot." :
                    slot == UltimateSlot ? "Accepts Ultimate modules." : "Accepts Flip and Grab modules.";
            }
            if (!b.HasFocus()) _hovered = b;
        }
        b.MouseEntered += () => { if (!GameSettings.UsingPad) PreviewCell(); };
        b.MouseExited += () =>
        {
            if (_dragSlot >= 0 && _dragSlot == slot) EndPreview();
            else if (_hovered == b && _dragSlot < 0) Inspect(_selected,_loose);
        };
        (row ? _slots : _grid).AddChild(b);
        if (empty)
        {
            b.FocusEntered += PreviewCell;
            b.FocusExited += () => Inspect(_selected,_loose);
            b.Pressed += () => { if (_chosen?.GetParent() == _grid && b.Accepts(_selected)) Equip(_selected,slot); };
            return;
        }
        void SelectItem()
        {
            bool updateHint = _chosen != null && _chosen != b;
            if (_chosen != b)
            {
                if (PowerSort) _explicitTarget = false;
                _lastSwap = null;
                _pinnedView = null;
                _selectedSocket = null;
            }
            _chosen?.QueueRedraw();
            _chosen = b;
            b.QueueRedraw();
            _selected = item;
            _loose = sub;
            if (slot is >= 2 and < UltimateSlot)
            {
                _explicitTarget = false;
                _key.Select(slot-2);
            }
            else if (item?.ModuleType is ModuleType.Flip or ModuleType.Grab)
                _key.Select(SpareTarget(item)-2);
            _work.Visible = !_mission && item?.Trick != null;
            int price = _mission ? 0 : _state.SalePrice(item?.InstanceId ?? sub.InstanceId);
            _sell.Visible = price > 0;
            _sell.Text = $"Sell · {price} scrap";
            _hint.Position = new(price > 0 ? 196 : 20,474);
            _hint.Size = new(598-_hint.Position.X,44);
            Inspect(item,sub);
            if (updateHint) SetHint(GearHint);
        }
        b.Pressed += SelectItem;
        b.FocusEntered += SelectItem;
        // Jump to the inspector without changing the pinned item on the way.
        b.GuiInput += input =>
        {
            if (!input.IsActionPressed("ui_accept")) return;
            if (!row && _key.Visible) _key.GrabFocus();
            else if (_views.Visible) _views.GetChild<Button>(0).GrabFocus();
            else if (_sockets.IsVisibleInTree()) _sockets.GetChild<Button>((int)_shownSocket).GrabFocus();
            else _info.GrabFocus();
            AcceptEvent();
        };
    }

    private static string Paint(string value, Color tint) => $"[color=#{tint.ToHtml(false)}]{value}[/color]";
    private static string Section(string text, Color tint) => $"[b]{Paint(text,tint)}[/b]";
    private static string Passive(SubmoduleItem sub,PassiveRoll p,decimal scale)
    {
        var stat = SubmoduleCatalog.Passive(p.Id);
        var value = sub.Upgraded(p)*scale;
        return Paint($"{value:+0.##;-0.##;0}{Unit(stat)}",GameUi.Mint) + "  " + stat.Stat;
    }

    private void EquipLabel(ModuleInstance item, int target)
    {
        var current = Slot(_loadout,target);
        bool equipped = current?.InstanceId == item.InstanceId;
        _equip.Disabled = equipped && item.Gear == null;
        _equip.Text = equipped ? item.Gear == null ? "Equipped" : $"Remove {item.ModuleType}" :
            $"{(current == null ? "Equip" : "Replace")} · {(item.Gear == null ? "Slot " : "")}{SlotLabel(target)}";
        _equip.AddThemeFontSizeOverride("font_size",GameUi.Italic.GetStringSize(_equip.Text,fontSize:16).X > 140 ? 13 : 16);
    }

    private void Inspect(ModuleInstance item, SubmoduleItem loose, bool preview = false, int slotIndex = -1)
    {
        if (item == null && loose == null) return;
        bool numbered = item?.ModuleType is ModuleType.Flip or ModuleType.Grab;
        int target = TargetSlot(item,slotIndex);
        var current = item == null ? null : Slot(_loadout,target);
        if (!preview || _dragSlot >= 0)
        {
            _key.Visible = numbered;
            _equip.Visible = item != null;
            if (item != null) EquipLabel(item,target);
        }
        _inspect.Text = loose?.Active.Name ?? EquipmentArt.Name(item);
        _inspect.TooltipText = _inspect.Text;
        _inspect.AddThemeColorOverride("font_color",loose != null ? Mineral(loose.Mineral) : Accent(item));
        ResetComparison();
        var projected = item?.Gear != null && current?.InstanceId != item.InstanceId ? _loadout.WithModule(item) : _loadout;
        _portrait.ApplyGear(projected);
        if (loose != null)
        {
            _info.Text = Paint(Grade(loose.Quality),Gold) + $"   ·   {loose.UpgradeLabel}\n" +
                $"{Inline(loose.Mineral.ToString())} {loose.Mineral}   /   {loose.Active.Role}\n\n" +
                Section("START OR COMPLETE",GameUi.Cyan) + "\n" + loose.Active.OneShot + "\n" +
                Section("DURING",GameUi.Cyan) + "\n" + loose.Active.During +
                "\n\n" + Section("PASSIVE BONUSES",GameUi.Mint) + "\n" +
                string.Join("\n",loose.Passives.Select(p => Passive(loose,p,1))) +
                (_mission ? "\n\nInstall aboard ship." : "\n\nDrag onto an equipped trick to preview installation.");
            return;
        }
        bool replace = current?.InstanceId != item.InstanceId;
        var afterStats = new RiderStats();
        if (replace && item.Gear == null) projected = _loadout.WithModule(item,target-1);
        afterStats.Resolve(projected);
        _grade.Text = IsSample(item) ? "Practice" : Grade(item.Rarity) + (item.Level == 0 ? "" : $"   ·   Lv {item.Level}");
        if (item.Trick != null) ShowTrick(item,afterStats,projected);
        else if (item.Gear is { } gear)
        {
            _info.Text = $"{Inline(gear.Mineral.ToString(),23)}  {Paint(gear.Mineral.ToString(),Accent(item))}   /   " +
                $"{item.Rarity}   ·   Lv {gear.Level}\n{GearAbout(item.ModuleType)}\n\n" +
                Section("PASSIVE BONUSES",GameUi.Mint) + (gear.Level > 1 ? $"    +{RiderGear.PercentPerLevel*(gear.Level-1)}% from level" : "") + "\n" +
                string.Join("\n",gear.Passives.Select(p => GearLine(gear,p,afterStats))) +
                (item.Synergy == null ? "" : "\n\n" + Section("COMBO SYNERGY",Gold) + "\n" + item.Synergy.Describe(null,projected));
        }
        else
        {
            _info.Text = Paint(Grade(item.Rarity),Gold) + $"   ·   {item.ModuleType}   ·   " +
                Paint(current?.InstanceId == item.InstanceId ? "Equipped" : "In inventory",Muted) + "\n" +
                string.Join("\n",GearItem.Describe(item).Split('\n').Skip(1)) + Properties(item);
        }
        if (replace) Compare(_loadout,projected,afterStats,target,false);
        else if (_lastSwap is { } swap && swap.Slot == target)
            Compare(swap.Before,_loadout,afterStats,target,true);
    }

    private static string GearAbout(ModuleType slot) => slot switch
    {
        ModuleType.Visor => "Offense  ·  Tints the visor glass.",
        ModuleType.Hull => "Defense  ·  Repaints the armor panels.",
        _ => "Movement  ·  Tints the board and hover beam."
    };

    private static string GearLine(RiderGear gear, PassiveRoll roll, RiderStats stats)
    {
        var stat = PassiveCatalog.Get(roll.Id);
        string line = Paint($"{gear.Scaled(roll):+0.###;-0.###}{Unit(stat)}",GameUi.Mint) + "  " + stat.Stat;
        if (roll.Id == "ultimate_trick_speed" && !stats.TimedUltimate) line += "\n" + Paint("Inactive · needs a timed During attack",Gold);
        return line;
    }

    private string Properties(ModuleInstance item)
    {
        string text = "";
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
        return text + (_state.SaveError.Length > 0 ? "\n" + _state.SaveError : "");
    }
}
