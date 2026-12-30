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
        upgrade.Pressed += () =>
        {
            var message = _state.UpgradeLooseChip(chip.InstanceId);
            dialog.Hide();
            Populate(chip.InstanceId,reveal:true);
            SetHint(message);
        };
        dialog.PopupCentered();
        GameUi.FocusLine(true,true,upgrade,dialog.GetOkButton());
        (recipe.Affordable ? upgrade : dialog.GetOkButton()).GrabFocus();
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
        list.AddChild(new Label { Text = "Presets, favorites and locks protect items from scrapping." });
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
        dialog.PopupCentered();
        foreach (var row in list.GetChildren().OfType<HBoxContainer>())
            GameUi.FocusLine(false,true,row.GetChildren().OfType<Button>().ToArray());
        list.FindChildren("*","Button",owned:false).OfType<Button>().First(b => !b.Disabled).GrabFocus();
    }
}
