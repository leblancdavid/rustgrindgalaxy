using Godot;
using System;
using System.Linq;

public partial class InventoryScreen
{
    private readonly LineEdit _search = new() { Name = "Search", PlaceholderText = "Search spares", ClearButtonEnabled = true };

    private void Manage()
    {
        string id = _selected?.InstanceId ?? _loose.InstanceId;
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
        Button Button(Control row, string text, Action action)
        {
            var b = new Button { Text = text, SizeFlagsHorizontal = SizeFlags.ExpandFill };
            row.AddChild(b);
            b.Pressed += action;
            return b;
        }
        list.AddChild(GameUi.Title(_selected == null ? _loose.Active.Name : EquipmentArt.Name(_selected),19));
        var marks = new HBoxContainer();
        list.AddChild(marks);
        Button(marks, data.Favorites.Contains(id) ? "Unfavorite" : "Favorite", () => Refresh(_state.Mark(id,true)));
        Button(marks, data.Locked.Contains(id) ? "Unlock" : "Lock", () => Refresh(_state.Mark(id,false)));
        list.AddChild(new Label { Text = "Presets, favorites and locks protect against sale." });
        foreach (int index in Enumerable.Range(1,5))
        {
            var row = new HBoxContainer();
            list.AddChild(row);
            bool saved = data.Presets.ContainsKey(index);
            row.AddChild(new Label { Text = $"Loadout {index}", CustomMinimumSize = new(100,0) });
            foreach (string action in new[] { "Store", "Use", "Clear" })
                Button(row, action == "Store" && saved ? "Replace" : action,
                    () => Refresh(_state.Preset(index,action))).Disabled = !saved && action != "Store";
        }
        var ids = _matches.Select(c => c.Id).Where(i => _state.SalePrice(i) > 0).ToArray();
        int price = ids.Sum(_state.SalePrice);
        var sale = Button(list, $"Sell filtered spares ({ids.Length})   ·   {price} scrap", () =>
        {
            GameUi.Confirm(dialog,"Permanent sale",
                $"Sell {ids.Length} matching unprotected items for {price} scrap?\nIncludes installed parts and off-screen matches. This cannot be undone.",
                "Sell",() => Refresh(_state.SellItems(ids)));
        });
        GameUi.Danger(sale);
        sale.Disabled = ids.Length == 0;
        dialog.PopupCentered();
    }
}
