using Godot;
using System;
using System.Linq;
using static EquipmentArt;

public partial class InventoryScreen
{
    private Control _shortcuts;
    private int _bagIndex, _returnPage, _priorAirSlot, _gearIndex = 2;
    private Button _returnSlot;
    private EquipmentCell _linkSlot;
    private string ReturnHeading => _selected.IsPracticeSample ? "TO LIBRARY" : "TO INVENTORY";

    private EquipmentCell DefaultSlot() => _slots.GetChild<EquipmentCell>(2);

    private void SetPlacement(bool active)
    {
        if (_placing == active) return;
        _placing = active;
        // Scope focus and clicks to destinations. The visible Cancel and Scrap
        // buttons remain clickable; their shortcuts don't need to take focus.
        _page.FocusBehaviorRecursive = active ? FocusBehaviorRecursiveEnum.Disabled : FocusBehaviorRecursiveEnum.Inherited;
        _page.MouseBehaviorRecursive = active ? MouseBehaviorRecursiveEnum.Disabled : MouseBehaviorRecursiveEnum.Inherited;
        foreach (var panel in new Control[] { _grid, _slots })
        {
            panel.FocusBehaviorRecursive = active ? FocusBehaviorRecursiveEnum.Enabled : FocusBehaviorRecursiveEnum.Inherited;
            panel.MouseBehaviorRecursive = active ? MouseBehaviorRecursiveEnum.Enabled : MouseBehaviorRecursiveEnum.Inherited;
        }
        foreach (var control in _page.GetChildren().OfType<Control>())
            if (control != _back && control != _scrap && control is BaseButton)
                control.Modulate = active ? new Color(.5f,.55f,.65f) : Colors.White;
        if (!active) { _returnSlot = null; _linkSlot = null; }
        _placement.Text = active ? Returning ? ReturnHeading : "CHOOSE SLOT" : "";
        _equip.Visible = _work.Visible = false;
        UpdateBindings();
        _shortcuts.QueueRedraw();
    }

    private void BeginPlacement()
    {
        _priorAirSlot = _airSlot;
        _returnPage = _pageIndex;
        _hovered = null;
        SetPlacement(true);
        if (Returning)
        {
            // Even an empty bag or a completely full page needs an open slot.
            ShowPage(_library ? _pageIndex : _items.Length/PageSize);
        }
        else WireCells();
        var first = Returning ? _returnSlot : _slots.GetChild<Button>(TargetSlot(_selected));
        if (first is { Disabled:true }) first = _slots.GetChildren().OfType<Button>().FirstOrDefault(b => !b.Disabled);
        if (first == null) { CancelPlacement(); SetHint("Already equipped."); return; }
        first.GrabFocus();
    }

    private void CancelPlacement()
    {
        bool returning = Returning;
        _airSlot = _priorAirSlot;
        SetPlacement(false);
        if (returning) ShowPage(_returnPage);
        else WireCells();
        _chosen.GrabFocus();
        SetHint(GearHint);
    }

    private void PreviewPlacement(EquipmentCell slot)
    {
        if (slot.Disabled) return;
        if (Returning)
        {
            _linkSlot = slot;
            _placement.Text = "LINK TRICK";
        }
        if (slot.SlotIndex is >= 2 and < UltimateSlot) _airSlot = slot.SlotIndex;
        Inspect(_selected,null,false,slot.SlotIndex);
        string action = Returning ? "Link another key to" : slot.Item == null ? "Equip" : $"Replace {EquipmentArt.Name(slot.Item)} with";
        SetHint($"{action} {EquipmentArt.Name(_selected)}",slot.SlotIndex);
    }

    private void AddReturnSlots(int count)
    {
        string destination = _selected.IsPracticeSample ? "trick library" : "inventory";
        string action = $"Return {EquipmentArt.Name(_selected)} to {destination}";
        bool shared = Enumerable.Range(2,PlayerLoadout.TrickCount)
            .Any(i => i != _chosen.SlotIndex && Slot(_loadout,i)?.InstanceId == _selected.InstanceId);
        for (int i=count;i<(_library ? 1 : PageSize);i++)
        {
            var tile = new Button { Name = $"Return{i}", Text = _library ? $"Return to {destination}" : "+",
                AccessibilityName = action, CustomMinimumSize = new(59,60) };
            _returnSlot ??= tile;
            _grid.AddChild(tile);
            tile.AddThemeStyleboxOverride("normal",GameUi.Box("102637","397d87"));
            tile.AddThemeColorOverride("font_color",GameUi.Cyan);
            tile.AddThemeColorOverride("font_focus_color",GameUi.Ink);
            if (!_library) tile.AddThemeFontSizeOverride("font_size",22);
            tile.FocusEntered += () =>
            {
                _returnSlot = tile;
                _placement.Text = ReturnHeading;
                _airSlot = _priorAirSlot;
                Inspect(_selected,null);
                if (_selected.Gear != null) _portrait.ApplyGear(_loadout.WithoutGear(_selected.ModuleType));
                SetHint(shared ? "Clear this key only. The trick stays equipped on its other keys." :
                    _library ? action + "." : action + ". Choose any open space.");
            };
            tile.GuiInput += input =>
            {
                if (input is InputEventMouseMotion && !GameSettings.UsingPad && !tile.HasFocus()) tile.GrabFocus();
            };
            tile.Pressed += () => { if (Returning) ChangeSlot(_selected,_chosen.SlotIndex,true); };
        }
    }

    private void WireCells()
    {
        var gear = _slots.GetChildren().Cast<EquipmentCell>().ToArray();
        var bag = _grid.GetChildren().OfType<Button>().ToArray();
        foreach (var cell in gear.Concat(bag.OfType<EquipmentCell>()))
        {
            bool valid = !_placing || cell.Accepts(_selected) && cell.Item?.InstanceId != _selected.InstanceId;
            GameUi.SetEnabled(cell,valid);
            cell.DragEnabled = !_placing;
            cell.Modulate = valid || cell == _chosen ? Colors.White : new Color(.44f,.48f,.56f);
            cell.QueueRedraw();
        }
        if (_placing)
        {
            var targets = gear.Where(c => !c.Disabled).ToArray();
            GameUi.FocusLine(false,true,targets);
            GameUi.FocusLine(true,true,targets.Length == 3 ? [targets[0],targets[2],targets[1]] : targets);
            // The other air keys are also valid destinations for a shared binding.
            var spaces = bag.Where(b => !b.Disabled).ToArray();
            if (targets.Length > 0 && spaces.Length > 0)
            {
                _linkSlot = targets[0];
                foreach (var b in spaces)
                {
                    if ((b.GetIndex()+1)%_grid.Columns == 0) b.FocusNeighborRight = b.GetPathTo(targets[0]);
                    b.FocusEntered += () => targets[0].FocusNeighborLeft = targets[0].GetPathTo(b);
                }
            }
            return;
        }

        // Follow the physical layout on either side of the rider, then the three gear slots.
        GameUi.FocusLine(true,false,gear[2],gear[4],gear[0],gear[6]);
        GameUi.FocusLine(true,false,gear[3],gear[1],gear[5],gear[8]);
        GameUi.FocusLine(false,false,gear[2],gear[3]);
        GameUi.FocusLine(false,false,gear[4],gear[1]);
        GameUi.FocusLine(false,false,gear[0],gear[5]);
        GameUi.FocusLine(false,false,gear[6],gear[7],gear[8]);
        if (!_mission && !_augments)
        {
            var arcade = _page.GetNode<Button>("Arcade");
            gear[2].FocusNeighborTop = gear[2].GetPathTo(arcade);
            arcade.FocusNeighborBottom = arcade.GetPathTo(gear[2]);
            GameUi.FocusLine(false,false,arcade,_rotate);
        }
        gear[3].FocusNeighborTop = gear[3].GetPathTo(_rotate);
        _rotate.FocusNeighborBottom = _rotate.GetPathTo(gear[3]);
        gear[7].FocusNeighborTop = gear[7].GetPathTo(gear[0]);
        int columns = _grid.Columns;
        _sort.FocusNeighborBottom = bag.Length > 0 ? _sort.GetPathTo(bag[0]) : _sort.GetPathTo(gear[2]);
        for (int i=0;i<bag.Length;i++)
        {
            var b = bag[i];
            int row = i/columns;
            int nearest = _library ? row/2 : row;
            var across = gear[nearest switch { 0 => 2, 1 => 4, 2 or 3 => 0, _ => 6 }];
            b.FocusNeighborRight = b.GetPathTo(i+1 < bag.Length && (i+1)%columns != 0 ? bag[i+1] : across);
            b.FocusNeighborTop = b.GetPathTo(i >= columns ? bag[i-columns] : _sort);
            if ((row+1)*columns < bag.Length) b.FocusNeighborBottom = b.GetPathTo(bag[Math.Min(i+columns,bag.Length-1)]);
        }
    }

    private void CellInput(EquipmentCell cell, InputEvent input)
    {
        if (cell.Disabled) return;
        if (input is InputEventMouseMotion)
        {
            if (!_placing) PreviewCell(cell);
            else if (!GameSettings.UsingPad && !cell.HasFocus()) cell.GrabFocus();
            return;
        }
        if (_placing) return;
        if (input is InputEventMouseButton { ButtonIndex:MouseButton.Right, Pressed:true } &&
            !_mission && !_augments && cell.SlotIndex < 0)
        {
            cell.GrabFocus();
            cell.AcceptEvent();
            ConfirmScrap();
            return;
        }
        if (GameSettings.MenuPress(input,"ui_left") && cell.SlotIndex is 2 or 4 or 0 or 6) FocusBag();
        else if (GameSettings.MenuPress(input,"ui_right") && cell.SlotIndex is 3 or 1 or UltimateSlot or 8) FocusInspector();
        else return;
        cell.AcceptEvent();
    }

    private void FocusBag()
    {
        int count = Math.Min(PageSize,_items.Length-_pageIndex*PageSize);
        var dest = count > 0 ? _grid.GetChild<Control>(Math.Min(_bagIndex,count-1)) : _sort;
        dest.GrabFocus();
    }

    private void FocusInspector()
    {
        if (!_views.Visible) { DetailsFocus.GrabFocus(); return; }
        foreach (Button tab in _views.GetChildren())
            if (tab.ButtonPressed && tab.Visible) { tab.GrabFocus(); return; }
    }

    private void FocusFirstSpare()
    {
        if (_grid.GetChildCount() == 0) _sort.GrabFocus();
        else _grid.GetChild<Button>(0).GrabFocus();
        SetHint(GearHint);
    }

    private void TurnPage(int step)
    {
        int pages = (_items.Length+PageSize-1)/PageSize;
        if (pages < 2) return;
        int position = _chosen?.GetParent() == _grid ? _chosen.GetIndex() : 0;
        ShowPage((_pageIndex+step+pages)%pages);
        int last = Math.Min(PageSize,_items.Length-_pageIndex*PageSize)-1;
        _grid.GetChild<Button>(Math.Min(position,last)).GrabFocus();
        SetHint(GearHint);
    }

    private bool InInspector(Control focus) => focus == _comparison || focus == _info ||
        focus?.GetParent() == _views || focus?.GetParent() == _sockets;

    // A pointer preview may be showing a different spare for the same slot.
    private bool CanQuickEquip(Control focus) =>
        !_placing && _comparingSelection && _chosen?.GetParent() == _grid && _equip.IsVisibleInTree() && !_equip.Disabled &&
        (focus == _chosen || focus == _equip || InInspector(focus));

    private bool CanOpenSockets(Control focus) => !_mission && !_placing && _hovered == null &&
        focus == _chosen && (_augments || _chosen?.SlotIndex >= 0) && _selected?.Trick != null;

    private Control ShoulderTabs(Control focus)
    {
        if (focus == null) return null;
        if (_placing) return _views.Visible ? _views : null;
        if (focus == _chosen)
        {
            if (_next.Visible && focus.GetParent() == _grid) return null;
        }
        else if (focus != _equip && !InInspector(focus)) return null;
        return _views.Visible ? _views : _sockets.IsVisibleInTree() ? _sockets : null;
    }

    private void SwitchTab(Control tabs, int step, Control focus)
    {
        int count = tabs.GetChildCount();
        if (tabs == _sockets && _selectedSocket == null)
        {
            var first = tabs.GetChild<Button>((int)_shownSocket);
            if (InInspector(focus)) first.GrabFocus();
            else first.EmitSignal(Button.SignalName.Pressed);
            return;
        }
        for (int i=0;i<count;i++)
        {
            if (!tabs.GetChild<Button>(i).ButtonPressed) continue;
            for (int offset=1;offset<count;offset++)
            {
                var next = tabs.GetChild<Button>((i+step*offset+count)%count);
                if (!next.Visible || next.Disabled) continue;
                // Keep the selected spare or slot under the D-pad while reading its other views.
                if (InInspector(focus)) next.GrabFocus();
                else next.EmitSignal(Button.SignalName.Pressed);
                return;
            }
        }
    }

    private void HandleShortcut(InputEvent input)
    {
        // A stationary pointer won't send MouseExited when the player picks up the pad.
        if (_hovered != null && GameSettings.UsingPad)
        {
            Inspect(_selected,_loose);
            if (GetViewport().GuiGetFocusOwner() == null) _chosen?.GrabFocus();
            if (GameSettings.QuickAction(input) || input.IsActionPressed("ui_accept") || ScrapInput(input))
            {
                GetViewport().SetInputAsHandled();
                return;
            }
        }
        var focus = GetViewport().GuiGetFocusOwner();
        int step = GameSettings.PageStep(input);
        // Moving through the equipped grid changes the item. Let the rider
        // go straight from a spare's inspector to the turntable instead.
        if (!_placing && !_rotate.Disabled && InInspector(focus) && GameSettings.MenuPress(input,"ui_up") &&
            (focus?.GetParent()==_views || !_views.Visible && focus==DetailsFocus && (focus!=_info || InspectorBar.Value==0)))
        {
            GetViewport().SetInputAsHandled();
            _rotate.GrabFocus();
        }
        else if (_placing && input is InputEventKey { Pressed:true, Keycode:Key.Pageup or Key.Pagedown } key)
        {
            GetViewport().SetInputAsHandled();
            var bar = InspectorBar;
            bar.Value += (key.Keycode == Key.Pageup ? -1 : 1) * bar.Page * .8;
        }
        else if (GameSettings.SwitchSide(input))
        {
            GetViewport().SetInputAsHandled();
            if (_placing)
            {
                if (_linkSlot != null) (focus is EquipmentCell ? _returnSlot : _linkSlot).GrabFocus();
            }
            else if (_chosen.SlotIndex < 0 || focus is OptionButton)
                _slots.GetChild<Control>(_gearIndex).GrabFocus();
            else FocusBag();
        }
        else if (!_placing && GameSettings.InspectItem(input))
        {
            GetViewport().SetInputAsHandled();
            if (InInspector(focus) || focus==_rotate) _chosen.GrabFocus();
            else FocusInspector();
        }
        else if (step != 0)
        {
            var tabs = ShoulderTabs(focus);
            if (tabs == null && (_placing || !_next.Visible)) return;
            GetViewport().SetInputAsHandled();
            if (tabs != null) SwitchTab(tabs,step,focus);
            else TurnPage(step);
        }
        else if (ScrapInput(input) && CanScrap(focus))
        {
            GetViewport().SetInputAsHandled();
            ConfirmScrap();
        }
        else if (GameSettings.QuickAction(input) && CanOpenSockets(focus))
        {
            GetViewport().SetInputAsHandled();
            Workshop(_selected,null,_selectedSocket ?? _shownSocket);
        }
        else if (GameSettings.QuickAction(input) && CanQuickEquip(focus))
        {
            GetViewport().SetInputAsHandled();
            Equip(_selected,_target);
        }
        else if (!_mission && !_augments && !_placing && input is (InputEventKey { Pressed:true, Echo:false, Keycode:Key.M } or
            InputEventJoypadButton { Pressed:true, ButtonIndex:JoyButton.LeftStick }))
        {
            GetViewport().SetInputAsHandled();
            Manage();
        }
    }

    private static bool ScrapInput(InputEvent input) => input is
        InputEventKey { Pressed:true, Echo:false, Keycode:Key.Delete } or
        InputEventJoypadButton { Pressed:true, ButtonIndex:JoyButton.Y };

    private bool CanScrap(Control focus) => _scrap.Visible && _hovered == null &&
        (focus == _chosen || focus == _scrap || _placing || InInspector(focus));

    private string AcceptAction(Control focus)
    {
        if (focus == null || focus is BaseButton { Disabled:true }) return "";
        if (_placing && focus is EquipmentCell c) return Returning ? "Link" : c.Item == null ? "Equip here" : "Replace";
        if (_placing) return _selected.IsPracticeSample ? "Return sample" : "Return to bag";
        if (focus == _chosen)
        {
            if (_loose != null && !_mission) return "Choose socket";
            if (_augments) return _selected?.Trick != null ? "Upgrades" : "Inspect";
            if (_selected == null) return "Inspect";
            return _chosen.SlotIndex < 0 ? "Choose slot" : _selected.IsPracticeSample ? "Return sample" : "Move to bag";
        }
        if (focus.GetParent() == _sockets) return _work.Visible ? _work.Text : "";
        if (focus.GetParent() == _views || focus == _info || focus == _comparison) return "";
        if (focus == _equip) return _equip.Text;
        if (focus == _sort) return _grid.GetChildCount() > 0 ? "First item" : "";
        return focus == _scrap ? "Scrap" : "Select";
    }

    private (string,string)[] InventoryShortcuts(Control focus)
    {
        var settings = _state.Settings;
        bool socket = focus?.GetParent() == _sockets;
        bool view = focus?.GetParent() == _views;
        string horizontal = _placing ? Returning || _selected.ModuleType is ModuleType.Flip or ModuleType.Grab ? "Choose slot" : "" :
            focus == _sort ? (_library ? "Family" : "Sort") :
            socket ? "Socket" : view ? "View" : "";
        var tabs = ShoulderTabs(focus);
        string shoulders = tabs == _views ? "Tabs" : tabs == _sockets ? "Cycle socket" : !_placing && _next.Visible ? "Page" : "";
        string scroll = !InspectorBar.Visible ? "" : focus == _info || focus == _comparison ? "↑ ↓" :
            settings.Pad >= 0 ? "RS" : _placing ? "PgUp / PgDn" : "";
        string equip = CanOpenSockets(focus) ? "Sockets" : "";
        if (focus != _equip && CanQuickEquip(focus)) equip = EquipmentArt.Slot(_loadout,_target) == null ? "Equip" : "Replace";
        return [(settings.AcceptHint,AcceptAction(focus)),(settings.MenuKey(Key.F,JoyButton.X),equip),
            (settings.MenuKey(Key.Delete,JoyButton.Y),CanScrap(focus) ? "Scrap" : ""),
            (settings.SideHint,_placing ? _linkSlot == null ? "" : focus is EquipmentCell ? "Inventory" : "Link key" :
                _chosen?.SlotIndex < 0 || focus is OptionButton ? "Equipped" : "Inventory"),
            (settings.InspectHint,!_placing && focus == _chosen ? "Inspect" : ""),
            ("← →",horizontal),(scroll,"Scroll"),
            (settings.PageHint,shoulders),(settings.BackHint,_placing ? "Cancel" : InInspector(focus) ? "Back" : "Close")];
    }
}
