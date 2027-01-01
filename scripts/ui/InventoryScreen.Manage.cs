using Godot;
using System;
using System.Linq;

public partial class InventoryScreen
{
    private void UpgradeLoose(SubmoduleItem chip)
    {
        var dialog = new AcceptDialog { Name = "ChipUpgrade", Title = "Upgrade chip" };
        AddChild(dialog);
        GameUi.Dialog(dialog);
        const int width = 435;
        var rows = new VBoxContainer { CustomMinimumSize = new(width,0) };
        rows.AddThemeConstantOverride("separation",9);
        dialog.AddChild(rows);
        var title = GameUi.Heading($"{chip.Active.Name}   /   {chip.LevelLabel}",17);
        EquipmentArt.Prefix(title,EquipmentArt.RoleIcon(chip.Active.Role),23);
        rows.AddChild(title);
        var next = chip with { Rank = chip.Rank+1 };
        var stats = new GridContainer { Columns = 3 };
        rows.AddChild(stats);
        GameUi.StripeRows(stats);
        void Row(string name,string before,string after,PassiveRoll roll = null,bool heading = false)
        {
            var label = new Label { Text = name, SizeFlagsHorizontal = SizeFlags.ExpandFill,
                Modulate = heading ? GameUi.Cyan : Colors.White };
            if (roll != null) new EquipmentArt.RollBadge(roll).Attach(label);
            stats.AddChild(label);
            foreach (var value in new[] { before,after })
                stats.AddChild(new Label { Text = value, Modulate = value == before ? Muted : heading ? GameUi.Cyan : GameUi.Mint,
                    CustomMinimumSize = new(75,0), HorizontalAlignment = HorizontalAlignment.Right });
        }
        Row("Chip bonuses","Current","Upgraded",heading:true);
        Row("Active output",$"×{chip.Strength:0.##}",$"×{next.Strength:0.##}");
        foreach (var roll in chip.Passives)
        {
            var stat = PassiveCatalog.Get(roll.Id);
            string Value(SubmoduleItem item) => $"{item.Upgraded(roll)*stat.BonusSign:0.##}{EquipmentArt.Unit(stat)}";
            Row(stat.BonusName(true),Value(chip),Value(next),roll);
        }
        var recipe = TrickWorkshop.RecipeText(chip,_state.Data);
        // Measure wrapped recipes at the dialog width before PopupCentered sizes the window.
        var cost = new RichTextLabel { BbcodeEnabled = true, Size = new(width,0), FitContent = true, ScrollActive = false };
        rows.AddChild(cost);
        cost.Text = recipe.Text;
        var upgrade = new Button { Name = "Upgrade", Text = $"Upgrade to {next.UpgradeLabel}" };
        rows.AddChild(upgrade);
        GameUi.Primary(upgrade);
        GameUi.SetEnabled(upgrade,recipe.Affordable);
        var pin = new Button { Name = "PinRecipe", Text = _state.Data.PinnedChip == chip.InstanceId ? "Unpin" : "Pin recipe" };
        rows.AddChild(pin);
        void Finish(string message)
        {
            dialog.Hide();
            Populate(chip.InstanceId,reveal:true);
            SetHint(message);
        }
        upgrade.Pressed += () => Finish(_state.UpgradeLooseChip(chip.InstanceId));
        pin.Pressed += () => Finish(_state.PinRecipe(chip));
        dialog.PopupCentered();
        GameUi.FocusLine(true,true,upgrade,pin,dialog.GetOkButton());
        (recipe.Affordable ? upgrade : pin).GrabFocus();
    }

    private (int Type, int Quality, int Mineral, int Status) _filter;
    private const int PowerUpgrades = 6;
    private bool ByPower => _filter.Status == PowerUpgrades;

    // Only resolve the entire bag when this filter is selected. Rebuild the
    // suggestions with the rest of the comparison data after a change of kit.
    private readonly System.Collections.Generic.Dictionary<string,(int Slot,int Gain)> _upgrades = new();
    private int _currentPower;
    private bool Upgrade(Spare spare)
    {
        if (spare.Item is not { } item) return false;
        var (key,power) = Campaign.BestSwap(_state.Data,_loadout,item);
        if (power <= _currentPower) return false;
        _upgrades[spare.Id] = (EquipmentArt.ModuleSlot(item,key+1),power-_currentPower);
        return true;
    }

    private bool Matches(Spare spare)
    {
        var (type,quality,mineral,status) = _filter;
        if (type==1 && spare.Part==null || type>1 && (int?)spare.Type!=type-2) return false;
        if (quality!=0 && (int)(spare.Part?.Quality ?? spare.Gear?.Rarity ?? spare.Sample.Rarity)!=quality-1) return false;
        if (mineral!=0)
        {
            var item = spare.Item;
            var ore = MineralWheel.Order[mineral-1];
            if (spare.Part?.Mineral!=ore && item?.Gear?.Mineral!=ore &&
                item?.Trick?.Slots.Values.Any(p=>p.Mineral==ore)!=true && item?.CategoryMinerals.Contains(ore)!=true) return false;
        }
        return status switch
        {
            1 => _recent.Contains(spare.Id),
            2 => _state.Data.Favorites.Contains(spare.Id),
            3 => _state.SalePrice(spare.Id)==0,
            4 => spare.Gear?.Synergy!=null,
            5 => _state.SalePrice(spare.Id)>0,
            PowerUpgrades => Upgrade(spare),
            _ => true
        };
    }

    private void Filters()
    {
        var dialog = new AcceptDialog { Name = "Filters", Title = "Filter spares" };
        AddChild(dialog);
        GameUi.Dialog(dialog);
        var list = new VBoxContainer { CustomMinimumSize = new(360,0) };
        dialog.AddChild(list);
        OptionButton Choice(string name, string label, int selected, string[] values)
        {
            var field = new OptionButton { Name = name, AccessibilityName = label };
            list.AddChild(field);
            GameUi.InlineChoice(field);
            field.AddItem(label);
            foreach (string value in values) field.AddItem(value);
            field.Select(selected);
            return field;
        }
        var type = Choice("Kind","All types",_filter.Type,["Loose chips",.. Enum.GetNames<ModuleType>()]);
        var quality = Choice("Quality","All qualities",_filter.Quality,Enum.GetNames<ModuleRarity>());
        var mineral = Choice("Mineral","All minerals",_filter.Mineral,MineralWheel.Order.Select(m=>m.ToString()).ToArray());
        var status = Choice("Status","All spares",_filter.Status,["Recent","Favorites","Protected","Synergy","Scrappable","Power upgrades"]);
        void Apply(bool clear)
        {
            _filter = clear ? default : (type.Selected,quality.Selected,mineral.Selected,status.Selected);
            dialog.Hide();
            Populate(null);
            if (!ByPower || _items.Length==0)
                SetHint(_filter==default ? GearHint : $"{_items.Length} matching spares. Change or clear filters in Manage.");
        }
        var apply = new Button { Name = "Apply", Text = "Apply filters" };
        var reset = new Button { Name = "Reset", Text = "Clear filters" };
        GameUi.Primary(apply);
        list.AddChild(apply);
        list.AddChild(reset);
        apply.Pressed += () => Apply(false);
        reset.Pressed += () => Apply(true);
        dialog.PopupCentered();
        GameUi.FocusLine(true,false,type,quality,mineral,status,apply,reset,dialog.GetOkButton());
        type.GrabFocus();
    }

    private void BulkScrap()
    {
        var dialog = new AcceptDialog { Name = "BulkScrap", Title = "Scrap spares" };
        AddChild(dialog);
        GameUi.Dialog(dialog);
        var list = new VBoxContainer { CustomMinimumSize = new(565,0) };
        dialog.AddChild(list);
        list.AddChild(new Label { Text = "Only unprotected spares are listed. Installed chips will also be lost." });
        var all = new CheckBox { Name = "All", Text = "Select all matching spares across pages" };
        list.AddChild(all);
        var scroll = new ScrollContainer { FollowFocus = true, CustomMinimumSize = new(0,245),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        list.AddChild(scroll);
        var choices = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        scroll.AddChild(choices);
        GameUi.StickScroll(scroll.GetVScrollBar(),_state.Settings);
        var review = new Button { Name = "Review" };
        list.AddChild(review);
        GameUi.Danger(review);
        var rows = new System.Collections.Generic.List<(CheckBox Check,Spare Spare,int Price)>();
        void Update()
        {
            var selected = rows.Where(r=>r.Check.ButtonPressed).ToArray();
            review.Text = $"Review {selected.Length} spares   /   +{selected.Sum(r=>r.Price)} scrap";
            GameUi.SetEnabled(review,selected.Length>0);
            all.SetPressedNoSignal(selected.Length==rows.Count);
            // Let a controller user review the full selection without
            // traversing every row of a large inventory.
            all.FocusNeighborTop = selected.Length>0 ? all.GetPathTo(review) : "";
            all.Text = "Select all matching spares across pages" + (selected.Length>0 ? "   ·   ↑ Review" : "");
        }
        foreach (var spare in _items)
        {
            int price = _state.SalePrice(spare.Id);
            if (price<=0) continue;
            string name = spare.Part is { } part ? $"{part.Quality} {part.Active.Name} · Lv {part.Rank}" :
                $"{spare.Item.Rarity} {EquipmentArt.Name(spare.Item)} · Lv {spare.Item.Level}";
            if (spare.Item?.Trick is { } trick)
                name += "\n"+string.Join(", ",trick.Slots.Values.Select(p=>$"{p.Active.Name} Lv {p.Rank}"));
            var check = new CheckBox { Text = $"+{price}   {name}", TooltipText = name, ClipText = true };
            choices.AddChild(check);
            rows.Add((check,spare,price));
            check.Toggled += _ => Update();
        }
        all.Toggled += value =>
        {
            foreach (var row in rows) row.Check.SetPressedNoSignal(value);
            Update();
        };
        review.Pressed += () =>
        {
            var selected = rows.Where(r=>r.Check.ButtonPressed).ToArray();
            if (selected.Length==0) return;
            var ids = selected.Select(r=>r.Spare.Id).ToArray();
            int price = selected.Sum(r=>r.Price);
            dialog.Hide();
            GameUi.Confirm(this,"Scrap selected items",
                $"Scrap {ids.Length} spares and {price-ids.Length} installed chips for {price} scrap?\nThis cannot be undone.",
                "Scrap",() =>
                {
                    var result = _state.SellItems(ids);
                    _loadout = _state.Loadout();
                    Populate(null);
                    SetHint(result);
                });
        };
        Update();
        dialog.PopupCentered();
        all.GrabFocus();
    }

    private void Manage()
    {
        string id = _selected?.InstanceId ?? _loose?.InstanceId;
        var data = _state.Data;
        var dialog = new AcceptDialog { Name = "Organizer", Title = "Equipment management", OkButtonText = "Back" };
        AddChild(dialog);
        GameUi.Dialog(dialog);
        var list = new VBoxContainer { CustomMinimumSize = new(440,260) };
        dialog.AddChild(list);
        void Refresh(string message)
        {
            dialog.Hide();
            _loadout = _state.Loadout();
            Populate(id);
            SetHint(message);
        }
        Button Button(Control row, string text, Action action, bool enabled = true)
        {
            var b = new Button { Text = text, SizeFlagsHorizontal = SizeFlags.ExpandFill };
            GameUi.SetEnabled(b,enabled);
            row.AddChild(b);
            b.Pressed += action;
            return b;
        }
        list.AddChild(GameUi.Title(_selected == null ? _loose?.Active.Name ?? "Loadouts" : EquipmentArt.Name(_selected),19));
        var marks = new HBoxContainer();
        list.AddChild(marks);
        Button(marks, data.Favorites.Contains(id) ? "Unfavorite" : "Favorite", () => Refresh(_state.Mark(id,true)),id != null);
        Button(marks, data.Locked.Contains(id) ? "Unlock" : "Lock", () => Refresh(_state.Mark(id,false)),id != null);
        list.AddChild(new Label { Text = "Presets, favorites, locks and pins prevent scrapping." });
        foreach (int index in Enumerable.Range(1,5))
        {
            var row = new HBoxContainer();
            list.AddChild(row);
            bool saved = data.Presets.ContainsKey(index);
            row.AddChild(new Label { Text = $"Loadout {index}", CustomMinimumSize = new(100,0) });
            foreach (string action in new[] { "Store", "Use", "Clear" })
                Button(row, action == "Store" && saved ? "Replace" : action,
                    () => Refresh(_state.Preset(index,action)),saved || action == "Store");
        }
        var bag = new HBoxContainer();
        list.AddChild(bag);
        Button(bag,_filter==default ? "Filter spares…" : "Edit filters…",() => { dialog.Hide(); Filters(); }).Name = "Filter";
        Button(bag,"Bulk scrap…",() => { dialog.Hide(); BulkScrap(); },_items.Any(s=>_state.SalePrice(s.Id)>0)).Name = "Bulk";
        dialog.PopupCentered();
        foreach (var row in list.GetChildren().OfType<HBoxContainer>())
            GameUi.FocusLine(false,true,row.GetChildren().OfType<Button>().ToArray());
        list.FindChildren("*","Button",owned:false).OfType<Button>().First(b => !b.Disabled).GrabFocus();
    }
}
