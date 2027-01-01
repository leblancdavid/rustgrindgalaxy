using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static EquipmentArt;

public partial class InventoryScreen : ColorRect
{
    private static readonly Color Gold = GameUi.Amber, Muted = GameUi.Muted, Ink = GameUi.Ink;
    private readonly Control _page = new() { Size = new(960,540) };
    private readonly RichTextLabel _info = new() { Name = "ItemDetails", BbcodeEnabled = true, HintUnderlined = false };
    private readonly Button _equip = new() { Name = "Equip" }, _work = new() { Name = "Workshop" };
    private readonly Button _scrap = new() { Name = "Scrap" }, _back = new() { Name = "Back" };
    private readonly Button _stats = new() { Name = "Stats" };
    private readonly Label _placement = GameUi.Heading("",14);
    private readonly Label _hint = new() { Name = "GearHint", Modulate = Muted };
    private (string Text, int Slot, string AfterKey) _hintContent;
    private readonly GridContainer _grid = new() { Name = "SpareItems", Columns = 4, SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly Label _bagSummary = GameUi.Heading("BAG",14);
    private readonly Label _bagCounts = new() { Name = "BagCounts", ClipText = true, Modulate = GameUi.Cream,
        VerticalAlignment = VerticalAlignment.Center };
    private readonly Label _recentLabel = GameUi.Heading("RECENT",13);
    private readonly OptionButton _sort = new() { Name = "Sort", AccessibilityName = "Sort spares" };
    private readonly Label _empty = new() { Text = "No spare items", Modulate = Muted };
    private readonly VBoxContainer _legend = new() { Name = "ItemLegend" };
    private readonly Label _inspect = GameUi.Heading("INSPECT",15);
    private ScrollContainer _bag;
    private readonly Control _slots = new();
    private RiderModel _portrait;
    private readonly Label _power = new();
    private GameState _state;
    private PlayerLoadout _loadout;
    private ModuleInstance _selected => _chosen?.Item;
    private SubmoduleItem _loose => _chosen?.Part;
    private bool _mission;
    private bool _augments;
    private bool _practice;
    private bool _library;
    private Action _close;
    private TrickWorkshop _bench;
    private ColorRect _shade;
    private Control _beforeWorkshop;
    private EquipmentCell _chosen;
    private int _airSlot = 2;
    private bool _placing;
    private bool FromRider => _placing && _chosen.SlotIndex >= 0;
    private PlayerController _player;
    private CharacterSheet _sheet;
    private Control _materials;
    private string _bagPin = "";
    private bool _statsFirst;
    private string GearHint => _library ? "Practice copies have empty sockets." :
        _practice ? "Practice only. Changing gear resets the damage meter." :
        _mission && _loose != null ? "Install chips aboard ship." :
        _mission ? "Extract to keep finds and equipment changes." :
        _loose != null ? "Choose a trick and socket to preview the fit." :
        _selected?.Gear != null ? "Fixed bonuses. Find higher levels on missions." :
        _selected?.ModuleType == ModuleType.Ollie ? "Upgrade your jump at Systems." :
        _selected == null ? _equip.Visible ? "Choose a matching spare." : "No matching spares." :
        !_state.Data.WorkshopUnlocked ? _state.Data.CompletedMissionCount > 0 ?
            "Unlock upgrades to claim your free tools." : "Clear one mission to unlock upgrades." :
        _chosen.SlotIndex >= 0 ? "Return this item to the bag or choose a replacement." : "Choose a slot to compare.";

    private void SetHint(string text, int slot = -1, string afterKey = "")
    {
        _hintContent = (text,slot,afterKey);
        RefreshHint();
    }

    private void SelectionHint()
    {
        if (ByPower && _chosen?.SlotIndex<0 && _selected!=null && _upgrades.TryGetValue(_selected.InstanceId,out var swap))
            SetHint($"+{swap.Gain} Power in slot",swap.Slot,". Pick up to compare.");
        else SetHint(GearHint);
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

    public void Open(GameState state, PlayerController current, Action close, bool stats = false, bool augments = false,
        string compareReward = null)
    {
        _state = state;
        _mission = current != null;
        _augments = augments;
        _practice = _mission && state.ActiveMission.TrainingDeck;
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
        RevealPage(_page);
        Place(GameUi.Title(_augments ? "AUGMENTS" : "INVENTORY",21,
            _augments ? () => EquipmentArt.StationIcon(ShipDeck.Station.Workshop) : null),16,11,154,30);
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
        var bag = Frame("InventoryPanel",16,277);
        var mount = Frame("EquippedPanel",303,300);
        HighlightSections(bag,mount,Frame("InspectorPanel",613,331));
        GameUi.InlineChoice(_sort,FocusFirstSpare);
        Place(_bagSummary,29,72,181,25);
        Place(_bagCounts,66,72,145,25);
        Place(_recentLabel,217,72,63,25);
        _recentLabel.Modulate = GameUi.Mint;
        _recentLabel.Draw += () => _recentLabel.DrawRect(new Rect2(0,23,54,2),Colors.White);
        _recentLabel.TooltipText = "Mint lines mark recent gear and parts, including equipped finds.";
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
            var roles = Place(new HBoxContainer { Name = "ChipRoles" },314,10,294,34);
            roles.AddThemeConstantOverride("separation",10);
            foreach (var role in Enum.GetValues<SubmoduleRole>())
            {
                var label = new Label { Text = RoleName(role), Modulate = GameUi.Cream };
                label.AddThemeFontSizeOverride("font_size",13);
                Prefix(label,RoleIcon(role),19);
                roles.AddChild(label);
            }
        }
        if (!_mission && !_augments)
        {
            var manage = Place(new Button { Name = "Manage" },618,10,108,34);
            manage.Pressed += Manage;
            GameUi.FollowInput(manage,state.Settings,() =>
            {
                var key = state.Settings.MenuKey(Key.M,JoyButton.LeftStick);
                manage.Text = key == "" ? "Manage" : $"Manage [{key}]";
            });
        }
        var materials = Place(new Button { Text = "Materials", Name = "Materials", Icon = Icon("Minerals"), ExpandIcon = true },732,10,112,34);
        materials.AddThemeConstantOverride("icon_max_width",21);
        materials.Pressed += ShowMaterials;
        Place(_stats,412,68,96,32).Pressed += ShowStats;
        Place(_back,850,10,94,34).Pressed += Back;
        _back.MouseBehaviorRecursive = MouseBehaviorRecursiveEnum.Enabled;
        Place(GameUi.Heading("EQUIPPED",16),319,72,110,28);
        Place(_placement,429,72,158,28);
        _placement.HorizontalAlignment = HorizontalAlignment.Right;
        _placement.AddThemeColorOverride("font_color",GameUi.Cyan);
        Place(_rotate,512,68,78,32).Pressed += InspectModel;
        if (_practice)
        {
            var library = Place(new Button { Name = "TrickLibrary", Text = "Trick library" },478,10,130,34);
            library.Pressed += () =>
            {
                SetLibrary(!_library);
                Populate(Slot(_loadout,2)?.InstanceId);
                if (_grid.GetChildCount()>0) _grid.GetChild<Control>(0).GrabFocus();
                SetHint(GearHint);
            };
        }
        if (_mission) Place(GameUi.Heading(_practice ? "PRACTICE" : "RIDE   /   PAUSED",15),320,13,150,27);
        if (_mission && !_practice && state.ActiveMission is { } ride && ride.Cargo.Count + ride.Parts.Count > 0)
        {
            var legend = Place(GameUi.Heading("NEW CARGO",13),490,13,104,27);
            legend.Modulate = GameUi.Mint;
            legend.Draw += () => legend.DrawRect(new Rect2(0,24,82,2),Colors.White);
        }
        Place(_bagTitle,162,109,119,22);
        _bagTitle.MouseFilter = MouseFilterEnum.Ignore;
        Place(_prev,162,105,30,30).Pressed += () => TurnPage(-1);
        Place(_next,251,105,30,30).Pressed += () => TurnPage(1);
        Place(_sort,28,105,129,30);
        Place(_returnSlot,28,105,129,30).Pressed += () =>
        {
            if (FromRider && _selected != null) ChangeSlot(_selected,_chosen.SlotIndex,true);
        };
        _returnSlot.FocusEntered += PreviewRemoval;
        _returnSlot.GuiInput += input => FollowPointer(_returnSlot,input);
        foreach (var mode in BagOrder) _sort.AddItem(mode);
        _sort.ItemSelected += _ =>
        {
            Populate(null);
            FocusFirstSpare();
        };
        AddInspectorHeading();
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
        Place(_legend,39,174,232,282);
        _legend.AddThemeConstantOverride("separation",2);
        _legend.AddChild(GameUi.Heading("ITEM ICONS",14));
        foreach (var (icon,description) in new[] { ("Flip","Disc   /   Equip a module"), ("Socket","Chip   /   Install a submodule"),
            ("RiderHull","Gear   /   Wear for bonuses") })
        {
            var entry = new Label { Text = description };
            Prefix(entry,icon,19);
            _legend.AddChild(entry);
        }
        _legend.AddChild(new Label { Text = "One stripe per mineral." });
        _legend.AddChild(GameUi.Heading("QUALITY BY COLOR",14));
        var grades = new GridContainer { Columns = 2 };
        _legend.AddChild(grades);
        foreach (var grade in Enum.GetValues<ModuleRarity>())
        {
            var label = new Label { Text = grade.ToString(), SizeFlagsHorizontal = SizeFlags.ExpandFill };
            label.AddThemeStyleboxOverride("normal",new StyleBoxEmpty { ContentMarginLeft = 26 });
            label.Draw += () => new LevelBadge(grade).Draw(label,new(10,label.Size.Y/2));
            grades.AddChild(label);
        }
        _legend.AddChild(new Label { Text = "Number = level   ·   ★ = Chromatic" });
        Place(_info,629,105,300,349);
        _info.FocusMode = FocusModeEnum.All;
        _info.AddThemeConstantOverride("line_separation",1);
        _info.AddThemeFontSizeOverride("normal_font_size",13);
        _info.AddThemeFontSizeOverride("bold_font_size",13);
        _hint.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _hint.VerticalAlignment = VerticalAlignment.Center;
        Place(_hint,20,474,434,44);
        Place(_scrap,463,478,140,36).Pressed += ConfirmScrap;
        GameUi.Danger(_scrap);
        Place(_equip,783,478,161,36);
        GameUi.Primary(_equip);
        _equip.Pressed += () =>
        {
            if (!_equip.Visible || _placing) return;
            if (_mission) Equip(_selected,TargetSlot(_selected));
            else ActivateItem();
        };
        Place(_work,613,478,160,36);
        _work.Pressed += UpgradeItem;
        AddComparison();
        AddSockets();
        _shortcuts = GameUi.Shortcuts(_page,state.Settings,InventoryShortcuts);
        _shortcuts.Position = new(20,515);
        _shortcuts.Size = new(920,20);
        var firstGrab = !_mission && state.Data.CampaignVersion > 0 && state.Data.CompletedMissionCount == 1
            ? state.Data.Inventory.FirstOrDefault(g => g.Name == "Nose grab" && !state.Data.TrickKeys.ContainsValue(g.Id))
            : null;
        int emptyKey = Enumerable.Range(1,PlayerLoadout.TrickCount).FirstOrDefault(k => _loadout.TrickFor(k) == null);
        if (_augments)
        {
            Populate(RideOrder.Select(i => Slot(_loadout,i)).FirstOrDefault(m => m?.Trick != null)?.InstanceId ?? "starter-Flip");
            SetHint(GearHint);
        }
        else if (compareReward != null)
        {
            Populate(compareReward);
            if (_chosen?.SlotIndex == -1 && _selected?.InstanceId == compareReward)
            {
                var (key,_) = Campaign.BestSwap(state.Data,_loadout,_selected);
                if (key>0) _airSlot = key+1;
                BeginPlacement();
            }
            else SetHint(GearHint);
        }
        else if (firstGrab != null && emptyKey > 0)
        {
            SetHint("Learn Chain Lightning: equip Nose grab, then tap",emptyKey+1," in the air.");
            Populate(firstGrab.Id);
        }
        else
        {
            Populate(_mission ? FirstRideSelection() : null);
            SetHint(GearHint);
        }
        GameUi.FollowInput(this,state.Settings,() =>
        {
            _stats.Text = $"Stats [{state.Settings.StatsHint}]";
            UpdateBindings();
        });
        if (stats) ShowStats();
    }

    private void SetLibrary(bool active)
    {
        _library = active;
        _page.GetNode<Button>("TrickLibrary").Text = active ? "My gear" : "Trick library";
        _grid.Columns = active ? 1 : 4;
        _sort.AccessibilityName = active ? "Practice family" : "Sort spares";
        _sort.Clear();
        foreach (var mode in active ? new[] { "Flips", "Grabs", "Grinds" } : BagOrder) _sort.AddItem(mode);
    }

    private string FirstRideSelection()
    {
        var cargo = _state.ActiveMission?.Cargo;
        return cargo?.LastOrDefault(g => !_loadout.GetAllModules().Any(m => m.InstanceId == g.Id))?.Id
            ?? _state.ActiveMission?.Parts.LastOrDefault()?.InstanceId
            ?? Slot(_loadout,2)?.InstanceId;
    }

    private int TargetSlot(ModuleInstance item, int hovered = -1) =>
        ModuleSlot(item,hovered is >= 2 and < UltimateSlot ? hovered : _airSlot);

    private int SpareTarget()
    {
        for (int i=2;i<UltimateSlot;i++)
            if (Slot(_loadout,i) == null) return i;
        return _airSlot;
    }

    private void Equip(ModuleInstance item, int slot) => ChangeSlot(item,slot,false);

    private void ChangeSlot(ModuleInstance item, int slot, bool remove)
    {
        if (item == null || !_slots.GetChild<EquipmentCell>(slot).Accepts(item)) return;
        var before = _loadout;
        bool keepParts = _parts.IsVisibleInTree() && item == _previewItem && slot == _target;
        if (_practice)
        {
            _loadout = remove ? _loadout.WithoutModule(item.ModuleType,slot-1) : _loadout.WithModule(item,slot-1);
            _player.GetParent<World>().TryPracticeKit(_loadout);
            if (remove && _library != item.IsPracticeSample && Bindings(item).Length == 0) SetLibrary(item.IsPracticeSample);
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
            if (remove) _state.Unequip(item,slot-1);
            else _state.Equip(item,slot-1);
            _loadout = _state.Loadout();
        }
        Populate(item.InstanceId,reveal:remove);
        if (remove)
        {
            if (Slot(_loadout,slot) != null) { SetHint(_state.SaveError); return; }
            if (item.Gear != null) _portrait.ApplyGear(_loadout);
            var keys = Bindings(item);
            SetHint(keys.Length > 0 ? $"Unbound one key. {EquipmentArt.Name(item)} is still equipped on {keys}." :
                item.IsPracticeSample ? "Practice copy returned to the trick library." :
                $"Returned {EquipmentArt.Name(item)} to inventory." + (item.Gear != null ? " Original equipment restored." : ""));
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
        string advice = item.ModuleType == ModuleType.Grab ? ". Tap for a full grab. Hold to extend the grip." : "";
        SetHint($"{(_practice ? "Practice only" : "Equipped")}   ·   {EquipmentArt.Name(item)}",item.Gear != null ? -1 : slot,advice);
    }

    private void Preview()
    {
        var portrait = Place(new TextureRect { Name = "RiderPreview", MouseFilter = MouseFilterEnum.Ignore,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize },370,103,166,245);
        portrait.Texture = RiderModel.Portrait(portrait, out _portrait);
        _portrait.ColorsFor(_state.Data.Style);
    }

    public override void _Process(double delta)
    {
        if (_showcase!=null) { TurnModel((float)delta); return; }
        _rotate.Disabled = _selected==null && _loose==null;
        if (_portrait != null && _page.IsVisibleInTree() && !_state.Settings.ReducedMotion)
            _portrait.TurnPreview((float)delta,_state.Settings.ReducedFlash);
    }

    private void ConfirmScrap()
    {
        if (_mission || _augments || _placing || _chosen?.SlotIndex != -1 || !_scrap.Visible) return;
        string id = _selected?.InstanceId ?? _loose.InstanceId;
        // A highlighted socket is a separate target. Never fall through to selling its host.
        if (_selectedSocket is { } slot)
        {
            if (!_selected.Trick.Slots.TryGetValue(slot,out var chip)) return;
            TrickWorkshop.ConfirmChipScrap(this,chip,() =>
            {
                var result = _state.Modify(GameState.Work.Salvage,id,slot,confirmed:true);
                _loadout = _state.Loadout();
                Populate(id,reveal:true);
                if (_selected?.InstanceId == id) _sockets.GetChild<Button>((int)slot).GrabFocus();
                SetHint(result);
            });
            return;
        }
        int price = _state.SalePrice(id);
        if (price == 0) return;
        string name = _selected == null ? _loose.Active.Name : EquipmentArt.Name(_selected);
        var warning = $"Scrap {name} for {price} scrap?" +
            (_selected?.Trick is { Slots.Count: > 0 } trick ? $"\nAlso destroys: {string.Join(", ",trick.Slots.Values.Select(p => p.Active.Name))}." : "") +
            "\nThis cannot be undone.";
        int index = Array.FindIndex(_items,s => s.Id == id);
        string neighbor = index+1 < _items.Length ? _items[index+1].Id : index > 0 ? _items[index-1].Id : null;
        _chosen.GrabFocus();
        GameUi.Confirm(this,"Scrap item",warning,"Scrap",() =>
        {
            var result = _state.SellItem(id);
            _loadout = _state.Loadout();
            Populate(_state.SalePrice(id) > 0 ? id : neighbor);
            SetHint(result);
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
            : "Spend stored minerals directly at Augments, Systems and the Foundry.", 30,357,Muted,536);
        var recipe = _state.RecipeProgress(world?.CollectedMinerals);
        if (recipe.Text=="")
            Text("Check Main and Other on the orbital map. Mining ships collect the main mineral and drills collect the other one.",30,384,Colors.White,536);
        else
        {
            var pin = new Label { Name = "RecipeProgress", Position = new(30,383), Size = new(435,50), Text = recipe.Text,
                AutowrapMode = TextServer.AutowrapMode.WordSmart, MaxLinesVisible = 2, TooltipText = recipe.Text,
                MouseFilter = MouseFilterEnum.Stop, Modulate = GameUi.Mint };
            pin.AddThemeFontSizeOverride("font_size",14);
            _materials.AddChild(pin);
            if (!_mission)
            {
                var unpin = new Button { Name = "Unpin", Position = new(469,384), Size = new(87,33), Text = "Unpin" };
                _materials.AddChild(unpin);
                unpin.Pressed += () =>
                {
                    pin.Text = _state.PinRecipe(null);
                    if (_state.SaveError.Length>0) return;
                    unpin.Hide();
                    back.GrabFocus();
                };
            }
        }
        Part("Extractor",$"Extractors   {data.Extractors}",30,440);
        Text("Remove a part and keep its upgrades.",239,443,Colors.White,321);
        Part("Installer",$"Installers   {data.Installers}",30,480);
        Text("Fit a loose part into an empty socket.",239,483,Colors.White,321);
        Part("Scrap","SCRAP",598,86);
        var prices = string.Join("/",Enum.GetValues<ProbeTier>().Select(Campaign.PaidProbeCost));
        Text($"Probes cost {prices} scrap after the first. Hull and ollie use scrap first, then minerals.",598,115,Colors.White,314);
        Part("Minerals","MINERALS",598,195);
        Text("Focus uses matching minerals. Higher tiers add neighbors on the wheel. Systems accept any type.",598,224,Colors.White,314);
        Part("Socket","FOUNDRY",598,294);
        Text(data.WorkshopUnlocked ? "Craft loose parts, installers, extractors and tuners with minerals and scrap. Fit parts at Augments."
            : "After one clear, unlock crafting at Augments. The Foundry makes parts and tools.",598,323,Colors.White,314);
        Part("Tuner","TUNERS",598,407);
        Text("Spend minerals to level up a trick. Tuners trade speed for output or vice versa.",598,436,Colors.White,314);
    }

    private void HideMaterials()
    {
        _materials.QueueFree();
        _materials = null;
        _page.Show();
        if (_bagPin!=_state.Data.PinnedChip) Populate(_loose?.InstanceId ?? _selected?.InstanceId);
        _page.GetNode<Button>("Materials").GrabFocus();
    }

    private Control _beforeStats;

    private void ShowStats()
    {
        _beforeStats = GetViewport().GuiGetFocusOwner();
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
        if (_beforeStats != null && _beforeStats.IsVisibleInTree()) _beforeStats.GrabFocus();
        else _chosen.GrabFocus();
    }

    private void Close()
    {
        Hide();
        QueueFree();
        _close();
    }

    private void Back()
    {
        if (_placing) CancelPlacement();
        else Close();
    }

    public override void _Input(InputEvent e)
    {
        if (_bench != null)
        {
            if (e.IsActionPressed("ui_cancel") || e.IsActionPressed("inventory") || e.IsActionPressed("stats"))
            {
                GetViewport().SetInputAsHandled();
                ReturnFromWorkshop();
            }
            return;
        }
        if (_showcase!=null)
        {
            if (e.IsActionPressed("ui_cancel") || e.IsActionPressed("inventory"))
            {
                GetViewport().SetInputAsHandled();
                CloseShowcase();
            }
            return;
        }
        if (_placing && (e.IsActionPressed("ui_cancel") || e.IsActionPressed("inventory") ||
            e.IsActionPressed("stats") || e is InputEventMouseButton { Pressed:true, ButtonIndex:MouseButton.Right }))
        {
            GetViewport().SetInputAsHandled();
            if (e.IsActionPressed("ui_cancel") && InInspector(GetViewport().GuiGetFocusOwner())) _destination.GrabFocus();
            else CancelPlacement();
            return;
        }
        if (!e.IsActionPressed("inventory") && !e.IsActionPressed("stats") && !e.IsActionPressed("ui_cancel"))
        {
            if (_page.Visible && !GetViewport().GuiIsDragging()) HandleShortcut(e);
            return;
        }
        GetViewport().SetInputAsHandled();
        if (_page.Visible && e.IsActionPressed("ui_cancel") && InInspector(GetViewport().GuiGetFocusOwner()))
            _chosen.GrabFocus();
        else if (_page.Visible && e.IsActionPressed("ui_cancel") && _selectedSocket != null && _chosen.HasFocus())
            SelectCell(_chosen);
        else if (_materials != null)
        {
            HideMaterials();
            if (e.IsActionPressed("stats")) ShowStats();
        }
        else if (_sheet != null && (e.IsActionPressed("inventory") || e.IsActionPressed("ui_cancel") && !_statsFirst)) ShowItems();
        else if (_sheet == null && e.IsActionPressed("stats")) ShowStats();
        else Close();
    }

    private void ActivateItem()
    {
        if (_placing || _chosen == null) return;
        if (_loose != null && !_mission) Workshop(null,_loose);
        else if (_selected != null || CanFillSlot()) BeginPlacement();
        else FocusInspector();
    }

    private bool CanFillSlot() => _chosen?.SlotIndex >= 0 && _items.Any(s => _chosen.Accepts(s.Type));

    private void UpgradeItem()
    {
        if (_mission || _placing || !_work.Visible) return;
        if (_loose != null) UpgradeLoose(_loose);
        else Workshop(_selected,null,SelectedChipSlot,upgrades:true);
    }

    private void Workshop(ModuleInstance host, SubmoduleItem part, TrickTrigger? trigger = null, bool upgrades = false)
    {
        if (_mission || _placing || _bench != null || host?.Trick == null && part == null) return;
        _beforeWorkshop = GetViewport().GuiGetFocusOwner();
        _page.FocusBehaviorRecursive = FocusBehaviorRecursiveEnum.Disabled;
        _shortcuts.Hide();
        _shade = new ColorRect { Color = new Color("04091799") };
        AddChild(_shade);
        _shade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var window = new Panel();
        _shade.AddChild(window);
        window.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect,margin:16);
        window.AddThemeStyleboxOverride("panel",GameUi.Box("0a1121","53789c"));
        _bench = new TrickWorkshop { Name = "TrickWorkshop", AllowUpgrades = upgrades };
        AddChild(_bench);
        _bench.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect,margin:30);
        _bench.OffsetTop = 24;
        _bench.OffsetBottom = -24;
        _bench.Open(_state,host?.InstanceId,ReturnFromWorkshop,_augments,part,part == null ? trigger : null);
    }

    private void ReturnFromWorkshop()
    {
        var edited = _bench.EditedItem;
        _bench.QueueFree();
        _bench = null;
        _shade.QueueFree();
        _shade = null;
        _page.FocusBehaviorRecursive = FocusBehaviorRecursiveEnum.Inherited;
        _shortcuts.Show();
        // Browsing alone preserves the bag page, comparison and exact key of a shared trick.
        if (edited == null && _state.SaveError.Length == 0 && _bagPin==_state.Data.PinnedChip)
        {
            (_beforeWorkshop?.IsVisibleInTree() == true ? _beforeWorkshop : _chosen).GrabFocus();
            return;
        }
        _loadout = _state.Loadout();
        Populate(edited?.Id ?? _loose?.InstanceId ?? _selected?.InstanceId,reveal:true);
        SelectionHint();
        if (edited is { } change && _selected?.InstanceId == change.Id && _selected.Trick != null)
        {
            if (_views.Visible) PinView(2);
            if (change.Slot is { } slot && !_augments) _sockets.GetChild<Button>((int)slot).GrabFocus();
        }
    }

    private string Bindings(ModuleInstance item) => string.Join(" ", Enumerable.Range(0, Keys.Length)
        .Where(i => Slot(_loadout,i)?.InstanceId == item.InstanceId).Select(i => Keys[i]));

    // Switching input devices must not rebuild the grid or reset scroll and focus.
    private void UpdateBindings()
    {
        RefreshHint();
        _back.Text = $"{(_placing ? "Cancel" : "Back")} [{_state.Settings.BackHint}]";
        foreach (Control cell in _slots.GetChildren()) cell.QueueRedraw();
        if (_library) foreach (Control cell in _grid.GetChildren()) cell.QueueRedraw();
        if (_detailHost != null) BoundLabel(_detailHost);
        if (_chosen != null && _equip.Visible) EquipLabel();
        if (_views.Visible && _previewItem != null) UpdatePairLabel();
        WorkLabel();
        UpdateScrap();
    }

    private int ScrapPrice()
    {
        if (_placing || _mission || _augments || _chosen?.SlotIndex != -1) return 0;
        if (_selectedSocket is not { } slot) return _state.SalePrice(_selected?.InstanceId ?? _loose.InstanceId);
        if (!_state.Data.WorkshopUnlocked || !_selected.Trick.Slots.TryGetValue(slot,out var chip)) return 0;
        return _state.ChipScrapBlock(_state.FindGear(_selected.InstanceId),chip,_loadout) == "" ? 1 : 0;
    }

    private void UpdateScrap()
    {
        int price = ScrapPrice();
        _scrap.Visible = price > 0;
        if (price == 0) return;
        string action = _selectedSocket == null ? "Scrap" : "Scrap chip";
        _scrap.TooltipText = _selectedSocket is { } slot ? $"Review scrapping {_selected.Trick.Slots[slot].Active.Name} for 1 scrap." :
            $"Review sale for {price} scrap and any chips that will be destroyed.";
        var key = _state.Settings.MenuKey(Key.Delete,JoyButton.Y);
        _scrap.Text = key == "" ? action : $"{action} [{key}]";
        _scrap.AddThemeFontSizeOverride("font_size",GameUi.Italic.GetStringSize(_scrap.Text,fontSize:14).X > 122 ? 12 : 14);
    }

    private void Populate(string selected, bool reveal = false)
    {
        if (FromRider) _pageIndex = _returnPage;
        SetPlacement(false);
        _lastSwap = null;
        _pinnedView = null;
        _selectedSocket = null;
        _dragSlot = -1;
        // Removing the old drop target can emit MouseExited while its siblings are being removed.
        _chosen = null;
        _target = -1;
        _upgrades.Clear();
        _currentPower = Campaign.Rating(_state.Data,_loadout);
        _power.Text = $"Power   {_currentPower}";
        foreach (var parent in new Control[] { _grid, _slots })
            foreach (Node child in parent.GetChildren()) { parent.RemoveChild(child); child.QueueFree(); }
        var data = _state.Data;
        _recent.Clear();
        _bagPin = data.PinnedChip;
        if (!_mission && data.CompletedMissionCount > 0)
        {
            foreach (var gear in data.Inventory)
                if (gear.Received == data.CompletedMissionCount) _recent.Add(gear.Id);
            foreach (var part in data.Loose)
                if (part.Received == data.CompletedMissionCount) _recent.Add(part.InstanceId);
        }
        for (int i = 0; i < FirstGearSlot + RiderGear.Slots.Count; i++) Cell(Slot(_loadout,i), null, i);
        UpdateBindings();
        var equipped = _loadout.GetAllModules().ToDictionary(module => module.InstanceId);
        var spares = new List<Spare>();
        if (_library)
        {
            // Temporary equipment lives only in this inventory and the practice
            // rider's loadout. Never add it to a campaign or a race.
            var families = SubmoduleCatalog.Families;
            if (reveal && selected != null)
            {
                int category = Array.FindIndex(families,type => selected.StartsWith($"practice-{type}-",StringComparison.Ordinal));
                if (category >= 0) _sort.Select(category);
            }
            var family = families[_sort.Selected];
            for (int index=0;index<TrickModule.Count(family);index++)
            {
                string id = $"practice-{family}-{index}";
                var sample = equipped.GetValueOrDefault(id) ?? TrickModule.PracticeSample(family,index);
                spares.Add(new(sample,null));
            }
            _items = spares.ToArray();
        }
        else
        {
            if (_mission && _state.ActiveMission is { Practice:false } run)
            {
                foreach (var gear in run.Cargo.AsEnumerable().Reverse())
                    if (!equipped.ContainsKey(gear.Id)) spares.Add(new(null,null,int.MaxValue,gear));
                foreach (var sub in run.Parts.AsEnumerable().Reverse()) spares.Add(new(null,sub,int.MaxValue));
            }
            // Older saves have no receipt numbers. Interleave the two old lists
            // so a recent loose part can still appear on page one.
            int order = 0;
            foreach (var gear in data.Inventory.AsEnumerable().Reverse())
                if (!equipped.ContainsKey(gear.Id)) spares.Add(new(null,null,gear.Received > 0 ? gear.Received : order--,gear));
            order = 0;
            foreach (var sub in data.Loose.AsEnumerable().Reverse())
                spares.Add(new(null,sub,sub.Received > 0 ? sub.Received : order--));
            foreach (var gear in data.StarterTricks)
                if (!equipped.ContainsKey(gear.Id)) spares.Add(new(null,null,int.MinValue,gear));
            var jump = _state.BasicJump();
            if (!equipped.ContainsKey(jump.InstanceId)) spares.Add(new(jump,null,int.MinValue));
            if (reveal && _filter!=default && spares.Any(s=>s.Id==selected && !Matches(s))) _filter = default;
            var newest = spares.Where(Matches).OrderByDescending(b => b.Received)
                .ThenByDescending(b => b.Received is > 0 and < int.MaxValue && b.Part != null);
            _items = (_sort.Selected == 1 ? newest.OrderBy(b => Category(b.Type)).ThenBy(b => b.Part?.Active.Role) : newest).ToArray();
        }
        ShowCounts();
        int selectedIndex = Array.FindIndex(_items,s => s.Id == selected);
        ShowPage(selectedIndex < 0 && !string.IsNullOrEmpty(selected) ? _pageIndex : Math.Max(0,selectedIndex)/PageSize);
        if (selected == null && _items.Length > 0) selected = _items[0].Id;
        var focus = _slots.GetChildren().OfType<EquipmentCell>().FirstOrDefault(b => b.Item != null && b.Item.InstanceId == selected)
            ?? _grid.GetChildren().OfType<EquipmentCell>().FirstOrDefault(b => b.GetMeta("id").AsString() == selected)
            ?? DefaultSlot();
        focus.GrabFocus();
    }

    private readonly HashSet<string> _recent = new();
    // Ordinary gear only needs its full stat and category resolution when
    // it enters the visible grid or a mineral comparison.
    private sealed record Spare(ModuleInstance Sample, SubmoduleItem Part, int Received = 0, GearItem Gear = null)
    {
        private ModuleInstance _built = Sample;
        public ModuleInstance Item => _built ??= Gear?.Build();
        public ModuleType? Type => Gear?.Type ?? Sample?.ModuleType;
        public string Id => Gear?.Id ?? Sample?.InstanceId ?? Part.InstanceId;
    }
    private Spare[] _items = [];
    private void ShowCounts()
    {
        if (FromRider)
        {
            _recentLabel.Visible = _bagCounts.Visible = false;
            _bagSummary.Position = new(29,72);
            _bagSummary.Text = "COMPATIBLE ITEMS";
            _empty.Text = _filter == default ? "No matching spares" : "No matches in this filter";
            return;
        }
        _recentLabel.Visible = !_library && (_recent.Count > 0 || _filter!=default);
        _recentLabel.Text = _filter==default ? "RECENT" : ByPower ? "POWER ↑" : "FILTER";
        _recentLabel.TooltipText = _filter==default ? "Mint lines mark recent gear and parts, including equipped finds." :
            "Choose Manage → Edit filters to change or clear this selection.";
        _empty.Text = _filter==default ? "No spare items" : "No matches · Manage filters";
        _bagSummary.Text = _library ? "TRICK LIBRARY" : "BAG";
        _bagCounts.Visible = !_library && _items.Length > 0;
        int chips = _items.Count(b => b.Part != null);
        int gear = _items.Count(b => b.Gear?.Gear != null);
        int modules = _items.Length-gear-chips;
        var counts = new List<string>();
        if (modules > 0) counts.Add($"Modules {modules}");
        if (chips > 0) counts.Add($"Chips {chips}");
        if (gear > 0) counts.Add($"Gear {gear}");
        _bagCounts.Text = string.Join(" · ",counts);
        _bagCounts.TooltipText = _bagCounts.Text;
        // A late-game haul can leave three triple-digit counts beside RECENT.
        bool stack = _bagCounts.Visible && GameUi.Body.GetStringSize(_bagCounts.Text,fontSize:13).X > 145;
        _bagSummary.Position = new(29,stack ? 63 : 72);
        _bagCounts.Position = stack ? new(29,81) : new(66,72);
        _bagCounts.Size = new(stack ? 182 : 145,25);
        _bagCounts.AddThemeFontSizeOverride("font_size",stack ? 12 : 13);
    }

    private static readonly string[] BagOrder = { "Newest", "By type" };
    private int PageSize => _library ? 8 : 20;
    private readonly Button _prev = new() { Text = "‹", Name = "PreviousPage" }, _next = new() { Text = "›", Name = "NextPage" };
    private readonly Label _bagTitle = new() { Modulate = Muted, HorizontalAlignment = HorizontalAlignment.Center };
    private int _pageIndex;
    private static int Category(ModuleType? type) => type switch {
        ModuleType.Flip => 2, ModuleType.Grab => 3, ModuleType.Grind => 4,
        ModuleType.Ollie => 5, ModuleType.Ultimate => 6,
        ModuleType.Visor => 14, ModuleType.Hull => 15, ModuleType.Board => 16, _ => 7
    };

    private void ShowPage(int index)
    {
        // TurnPage restores focus at the same position. Let that one focus
        // event build the inspector, even when the position is the first cell.
        if (_chosen?.GetParent() == _grid) _chosen = null;
        foreach (Node child in _grid.GetChildren()) { _grid.RemoveChild(child); child.QueueFree(); }
        int pages = Math.Max(1,(PageItems.Length+PageSize-1)/PageSize);
        _pageIndex = Math.Clamp(index,0,pages-1);
        _prev.Visible = _next.Visible = pages > 1;
        GameUi.SetEnabled(_prev,_pageIndex > 0);
        GameUi.SetEnabled(_next,_pageIndex < pages-1);
        _bagTitle.Text = pages > 1 ? $"{_pageIndex+1}/{pages}" :
            PageItems.Length == 1 ? "1 item" : $"{PageItems.Length} items";
        _bag.ScrollVertical = 0;
        foreach (var b in PageItems.Skip(_pageIndex*PageSize).Take(PageSize)) Cell(b.Item,b.Part,-1);
        int count = _grid.GetChildCount();
        _empty.Visible = count == 0;
        _legend.Visible = _empty.Visible && !FromRider;
        if (count > 0 && !_library)
            for (int i=count; i<PageSize; i++)
            {
                var space = new Control { CustomMinimumSize = new(59,60), MouseFilter = MouseFilterEnum.Ignore };
                space.Draw += () => space.DrawCircle(space.Size*.5f,1.6f,new("7792b653"),true,-1,true);
                _grid.AddChild(space);
            }
        WireCells();
    }

    private void Cell(ModuleInstance item, SubmoduleItem sub, int slot)
    {
        bool row = slot >= 0;
        bool gearSlot = slot >= FirstGearSlot;
        bool sample = !row && _library;
        bool empty = item == null && sub == null;
        var b = new EquipmentCell { Item = item, Part = sub, SlotIndex = slot, Equip = Equip, Augment = (host,chip) => Workshop(host,chip), Editable = !_mission || sub == null,
            ThemeTypeVariation = "Equipment", CustomMinimumSize = gearSlot ? new(88,79) : row ? new(63,72) : sample ? new(242,35) : new(59,60) };
        b.AccessibilityName = item != null ? EquipmentArt.Name(item) : sub?.Active.Name ?? $"Empty {SlotLabel(slot)}";
        if (!empty) b.AccessibilityDescription = ItemKind(item) + ". " +
            (sub != null ? $"{RoleName(sub.Active.Role)}. {sub.Describe()}" : item.Trick != null ?
                LevelLabel(item) + ". " + SocketSummary(item) : GearItem.Describe(item));
        b.SetMeta("id", item?.InstanceId ?? sub?.InstanceId ?? "");
        bool cargo = !empty && _mission && _state.ActiveMission is { } run &&
            (item != null ? run.Cargo.Any(g => g.Id == item.InstanceId) : run.Parts.Contains(sub));
        bool recent = !empty && _recent.Contains(item?.InstanceId ?? sub?.InstanceId);
        if (recent)
        {
            b.SetMeta("recent",true);
            b.AccessibilityDescription = "Recent find. " + b.AccessibilityDescription;
        }
        if (cargo)
        {
            b.SetMeta("cargo",true);
            b.AccessibilityDescription = "Mission cargo. Extract to keep. " + b.AccessibilityDescription;
        }
        if (row) b.Name = $"Slot{slot}";
        var color = empty ? Muted : item != null ? Accent(item) : Mineral(sub.Mineral);
        var badge = item != null ? new LevelBadge(item) : sub != null ? new LevelBadge(sub) : default;
        string caption = !row && !sample && item != null ? BagName(item) : "";
        int captionSize = GameUi.Body.GetStringSize(caption,fontSize:12).X > 53 ? 11 : 12;
        b.SetMeta("category",empty ? 0 : Category(item?.ModuleType));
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
            bool valid = _placing ? row && !b.Disabled :
                drag.VariantType == Variant.Type.Object && drag.AsGodotObject() is EquipmentCell source && b.Accepts(source);
            bool focus = b.HasFocus() || _placing && b == _destination;
            var edge = focus ? Gold : target || _placing && selected ? GameUi.Cyan : valid ? GameUi.Mint : selected ? GameUi.Paper :
                !b.Disabled && b.IsHovered() ? Colors.White : new Color("233753").Lerp(color,.08f);
            float w = b.Size.X, h = b.Size.Y;
            // Fill both cuts inside the cell: the ScrollContainer clips strokes on the outermost slots.
            Vector2[] Rim(int d) => [new(6+d,d),new(w-d,d),new(w-d,h-6-d),new(w-6-d,h-d),new(d,h-d),new(d,6+d)];
            var lit = focus ? new Color("724622") : target || _placing && selected ? new Color("124459") :
                new Color("162842").Lerp(color,selected || b.IsHovered() ? .17f : .045f);
            if (focus || selected || valid || target || !b.Disabled && b.IsHovered())
            {
                b.DrawColoredPolygon(Rim(0),edge);
                b.DrawPolygon(Rim(focus ? 3 : 2),[lit,lit,Ink,Ink,Ink,lit]);
            }
            else if (row && !gearSlot)
            {
                // The mounted keys sit over Ren's portrait. Darken the icon
                // area, with the outline reserved for a selection or swap.
                b.DrawPolygon(Rim(0),[lit,lit,Ink,Ink,Ink,lit]);
            }
            else if (!empty)
                GameUi.Wash(b,new(1,1,w-2,h-2),new Color(color,.1f),new Color(color,0),true);
            if (focus) b.DrawColoredPolygon([new(2,h/2-6),new(row ? 8 : 6,h/2),new(2,h/2+6)],Gold);
            void Label(string text, int x, int y, int size, Color c, float width = -1) =>
                b.DrawString(GameUi.Display, new(x,y), text, HorizontalAlignment.Left, width, size, c);
            if (cargo || recent) b.DrawRect(new Rect2(4,h-4,w-11,2),GameUi.Mint);
            if (sample)
            {
                Glyph(b,new(20,17),item,29);
                b.DrawString(GameUi.Body,new(39,23),EquipmentArt.Name(item),HorizontalAlignment.Left,147,14,GameUi.Paper);
                string binding = Bindings(item);
                string suffix = binding.Length>0 ? $"[{binding}]" : $"{item.Trick.Duration(item.ModuleType):0.00}s";
                b.DrawString(GameUi.Body,new(177,23),suffix,HorizontalAlignment.Right,59,13,binding.Length>0 ? GameUi.Mint : Muted);
                return;
            }
            string id = item?.InstanceId ?? sub?.InstanceId;
            // Key bindings occupy the top left. Keep marks clear of the focus arrow.
            bool keyed = row && !gearSlot;
            if (_state.Data.Favorites.Contains(id)) Label("♥",5,keyed ? 28 : 14,12,Gold);
            if (_state.Data.Locked.Contains(id)) Label("L",keyed ? 5 : 16,keyed ? 52 : 12,11,Colors.Cyan);
            if (gearSlot)
            {
                string title = SlotLabel(slot);
                var ink = empty ? Muted : color;
                GameUi.Wash(b,new(6,h-36,w-12,30),new Color(ink,0),new Color(ink,.1f),true);
                GearGlyph(b,new(w/2,33),RiderGear.Slots[slot-FirstGearSlot],43,empty ? null : color);
                b.DrawString(GameUi.Italic,new(0,h-8),title.ToUpperInvariant(),HorizontalAlignment.Center,w,13,empty ? Muted : GameUi.Cream);
                if (empty) Label("+",69,17,15,target ? GameUi.Cyan : Muted);
                else badge.Draw(b,new(w-15,13));
                if (item?.Synergy != null) SynergyMark(b,new(w-12,44));
                return;
            }
            bool tag = row && (focus || target || selected);
            if (tag)
                b.DrawColoredPolygon([new(6,0),new(w-18,0),new(w-25,17),new(0,17),new(0,6)],edge);
            var center = row ? new Vector2(w/2,36) :
                caption.Length > 0 ? new Vector2(w/2-4,27) : new Vector2(w/2-2,33);
            if (empty) Label("+",(int)center.X-7,40,20,Muted);
            else if (sub != null)
            {
                DrawPart(b,center,sub.Active,38);
                Symbol(b,RoleIcon(sub.Active.Role),new(13,h-13),19);
            }
            else if (!row && caption.Length == 0) Glyph(b,center,item,item.ModuleType == ModuleType.Board ? 36 : 38);
            else Glyph(b,center,item,row ? 36 : 32);
            if (row)
            {
                var keyColor = tag ? Ink : GameUi.Cream;
                if (Keys[slot].Length > 5)
                    b.DrawString(GameUi.Body,new(5,14),Keys[slot],HorizontalAlignment.Left,36,11,keyColor);
                else Label(Keys[slot],6,14,12,keyColor,36);
                string name = empty ? slot switch { 0 => "Jump", 1 => "Grind", UltimateSlot => "Ultimate", _ => "Empty" } :
                    slot == 0 ? "Jump" : SlotName(item);
                int fontSize = GameUi.Body.GetStringSize(name,fontSize:13).X > b.Size.X-3 ? 11 : 13;
                b.DrawString(GameUi.Body,new(0,65),name,HorizontalAlignment.Center,b.Size.X,fontSize,empty ? Muted : Colors.White);
            }
            else if (caption.Length > 0)
                b.DrawString(GameUi.Body,new(0,53),caption,HorizontalAlignment.Center,w,captionSize,GameUi.Cream);
            if (!empty && item?.IsPracticeSample != true)
                badge.Draw(b,new(w-Math.Max(12,badge.Width/2),11));
            if (item?.Synergy != null) SynergyMark(b,new(w-10,caption.Length > 0 ? 36 : 48));
        };
        b.MouseExited += () =>
        {
            if (_dragSlot >= 0 && _dragSlot == slot) EndPreview();
        };
        (row ? _slots : _grid).AddChild(b);
        b.FocusEntered += () =>
        {
            if (_placing) PreviewPlacement(b);
            else SelectCell(b);
        };
        b.Pressed += () =>
        {
            if (b.Disabled) return;
            if (_placing)
            {
                if (row && b.Accepts(_selected)) Equip(_selected,slot);
                else if (!row && FromRider && _chosen.Accepts(item)) Equip(item,_chosen.SlotIndex);
                return;
            }
            if (!b.HasFocus()) b.GrabFocus();
            ActivateItem();
        };
        b.GuiInput += input => CellInput(b,input);
    }

    private void SelectCell(EquipmentCell cell)
    {
        bool updateHint = _chosen != null && _chosen != cell;
        if (_chosen != cell)
        {
            _lastSwap = null;
            _pinnedView = null;
        }
        _selectedSocket = null;
        _chosen?.QueueRedraw();
        _chosen = cell;
        cell.QueueRedraw();
        if (cell.SlotIndex < 0) _bagIndex = cell.GetIndex();
        else _gearIndex = cell.SlotIndex;
        if (ByPower && cell.SlotIndex<0 && _selected != null && _upgrades.TryGetValue(_selected.InstanceId,out var swap))
        {
            if (swap.Slot is >= 2 and < UltimateSlot) _airSlot = swap.Slot;
            updateHint = true;
        }
        else if (cell.SlotIndex is >= 2 and < UltimateSlot) _airSlot = cell.SlotIndex;
        else if (_selected?.ModuleType is ModuleType.Flip or ModuleType.Grab) _airSlot = SpareTarget();
        _work.Visible = !_mission && (_selected?.Trick != null || _loose != null && _state.Data.WorkshopUnlocked);
        _equip.Visible = _mission ? _selected != null && cell.SlotIndex < 0 :
            _loose != null || _selected != null || CanFillSlot();
        if (_equip.Visible) EquipLabel();
        UpdateScrap();
        Inspect(_selected,_loose);
        if (updateHint) SelectionHint();
    }

    private static string Paint(string value, Color tint) => $"[color=#{tint.ToHtml(false)}]{value}[/color]";
    private static string Section(string text, Color tint) => $"[b]{Paint(text,tint)}[/b]";
    private static string Passive(PassiveRoll roll, decimal amount, bool loose = false)
    {
        var stat = PassiveCatalog.Get(roll.Id);
        string value = Paint($"{amount*stat.BonusSign:0.###}{Unit(stat)}",GameUi.Mint);
        return new RollBadge(roll).Inline(value + "  " + stat.BonusName(loose));
    }

    private static string ItemSummary(ModuleInstance item, SubmoduleItem loose = null)
    {
        string Format(PassiveRoll roll, decimal value) => Passive(roll,value,loose != null);
        return loose?.Describe(formatBonus:Format) ?? GearItem.Describe(item,Format);
    }

    private void EquipLabel()
    {
        if (_mission)
        {
            int target = TargetSlot(_selected);
            var current = Slot(_loadout,target);
            bool equipped = current?.InstanceId == _selected.InstanceId;
            GameUi.SetEnabled(_equip,!equipped);
            _equip.Text = equipped ? "Equipped" :
                $"{(current == null ? "Equip" : "Replace")} · {SlotLabel(target)}";
        }
        else
        {
            var focus = GetViewport().GuiGetFocusOwner();
            _equip.Text = focus == _chosen || focus == _equip ? $"{ItemAction} [{_state.Settings.AcceptHint}]" : ItemAction;
        }
        _equip.AddThemeFontSizeOverride("font_size",GameUi.Italic.GetStringSize(_equip.Text,fontSize:16).X > 140 ? 13 : 16);
    }

    private string ItemAction => _selected != null || _loose != null ? "Pick up" : "Choose item";

    private void Inspect(ModuleInstance item, SubmoduleItem loose, bool preview = false, int slotIndex = -1)
    {
        if (item == null && loose == null)
        {
            int slot = slotIndex >= 0 ? slotIndex : _chosen?.SlotIndex ?? -1;
            if (slot < 0) return;
            _portrait.ApplyGear(_loadout);
            var name = slot switch { 0 => "JUMP", 1 => "GRIND", UltimateSlot => "ULTIMATE",
                >= FirstGearSlot => SlotLabel(slot).ToUpperInvariant(), _ => $"TRICK {slot-1}" };
            InspectHeading(null,null,$"EMPTY   /   {name}");
            ResetComparison();
            _info.Text = slot switch {
                >= FirstGearSlot => GearAbout(RiderGear.Slots[slot-FirstGearSlot]) +
                    "\n\nExtract to keep gear. Your second, third and fourth clears each award a different slot.",
                0 => "Accepts jump modules. You can still jump without one.",
                1 => "Accepts grind modules. You can still grind without one.",
                UltimateSlot => "Accepts Ultimate modules.", _ => "Accepts Flip and Grab modules."
            };
            return;
        }
        int target = TargetSlot(item,slotIndex);
        var current = item == null ? null : Slot(_loadout,target);
        InspectHeading(item,loose,loose?.Active.Name ?? EquipmentArt.Name(item));
        ResetComparison();
        var projected = item?.Gear != null && current?.InstanceId != item.InstanceId ? _loadout.WithModule(item) : _loadout;
        _portrait.ApplyGear(projected);
        if (loose != null)
        {
            _info.Text = $"{Inline(loose.Mineral.ToString())} {loose.Mineral}   /   {RoleName(loose.Active.Role)}\n\n" +
                Section("START OR COMPLETE",GameUi.Cyan) + "\n" + loose.Active.OneShot + "\n" +
                Section("DURING",GameUi.Cyan) + "\n" + loose.Active.During +
                $"\n\n{Inline("Socket",16)} " + Section("PASSIVE BONUSES",GameUi.Mint) + "\n" +
                string.Join("\n",loose.Passives.Select(p => Passive(p,loose.Upgraded(p),loose:true))) +
                "\n\n" + Paint("Bonuses adapt to the trick." +
                    (_state.Data.Sector >= 2 || _state.FullKit ? " 2× on Ultimates." : ""),Muted);
            return;
        }
        bool replace = current?.InstanceId != item.InstanceId;
        var afterStats = new RiderStats();
        if (replace && item.Gear == null) projected = _loadout.WithModule(item,target-1);
        afterStats.Resolve(projected);
        if (item.Trick != null) ShowTrick(item,afterStats,projected);
        else if (item.Gear is { } gear)
        {
            _info.Text = $"{Inline(gear.Mineral.ToString(),23)}  {Paint(gear.Mineral.ToString(),Accent(item))}   /   {item.ModuleType}\n{GearAbout(item.ModuleType)}\n\n" +
                $"{Inline("Socket",16)} " + Section("PASSIVE BONUSES",GameUi.Mint) + (gear.Level > 1 ? $"    +{RiderGear.PercentPerLevel*(gear.Level-1)}% from level" : "") + "\n" +
                string.Join("\n",gear.Passives.Select(p => GearLine(gear,p,afterStats))) +
                (item.Synergy == null ? "" : "\n\n" + Section("COMBO SYNERGY",Gold) + "\n" + item.Synergy.Describe(null,projected));
        }
        else
        {
            _info.Text = $"{item.ModuleType}   ·   " +
                Paint(current?.InstanceId == item.InstanceId ? "Equipped" : "In inventory",Muted) + "\n" +
                string.Join("\n",ItemSummary(item).Split('\n').Skip(1)) + Properties(item);
        }
        if (replace && (_placing || preview || _mission)) Compare(_loadout,projected,afterStats,target,false);
        else if (_lastSwap is { } swap && swap.Slot == target)
            Compare(swap.Before,_loadout,afterStats,target,true);
    }

    private static string GearAbout(ModuleType slot) => slot switch
    {
        ModuleType.Visor => "Offense  ·  Helmet fins and visor glass.",
        ModuleType.Hull => "Defense  ·  Chest and shoulder armor.",
        _ => "Movement  ·  Board shape and thrusters."
    };

    private static string GearLine(RiderGear gear, PassiveRoll roll, RiderStats stats)
    {
        string line = Passive(roll,gear.Scaled(roll));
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
