using Godot;
using System;
using System.Linq;
using static EquipmentArt;

public partial class InventoryScreen
{
    private Control _shortcuts;
    private int _bagIndex, _returnPage, _priorAirSlot, _gearIndex = 2;
    private readonly Button _returnSlot = new() { Name = "Unequip", Text = "Unequip", Visible = false };
    private EquipmentCell _linkSlot;
    private Control _destination, _lastBagTarget;
    private Spare[] _replacements;
    private Spare[] PageItems => _replacements ?? _items;

    private EquipmentCell DefaultSlot() => _slots.GetChild<EquipmentCell>(2);

    private void HighlightSections(Panel bag, Panel rider, Panel inspector)
    {
        var viewport = GetViewport();
        void Focus(Control focus)
        {
            GameUi.HighlightSection(bag,InBag(focus),_placing && !FromRider);
            GameUi.HighlightSection(rider,focus == _rotate || focus == _stats || focus?.GetParent() == _slots,FromRider);
            GameUi.HighlightSection(inspector,InInspector(focus));
            if (!_placing && _chosen != null && _equip.Visible && !_mission) EquipLabel();
        }
        viewport.GuiFocusChanged += Focus;
        TreeExiting += () => viewport.GuiFocusChanged -= Focus;
    }

    private void SetPlacement(bool active)
    {
        if (_placing == active) return;
        _placing = active;
        _lastSwap = null;
        _pinnedView = null;
        _selectedSocket = null;
        _lastBagTarget = _destination = _linkSlot = null;
        _replacements = FromRider ? _items.Where(s => _chosen.Accepts(s.Item) && s.Id != _selected?.InstanceId).ToArray() : null;
        // Limit focus to compatible destinations and the comparison. Never let a
        // second input act on the source while the player is choosing a target.
        _page.FocusBehaviorRecursive = active ? FocusBehaviorRecursiveEnum.Disabled : FocusBehaviorRecursiveEnum.Inherited;
        _page.MouseBehaviorRecursive = active ? MouseBehaviorRecursiveEnum.Disabled : MouseBehaviorRecursiveEnum.Inherited;
        foreach (var panel in new Control[] { _grid, _slots, _returnSlot, _views, _comparison, _info, _sockets })
        {
            panel.FocusBehaviorRecursive = active ? FocusBehaviorRecursiveEnum.Enabled : FocusBehaviorRecursiveEnum.Inherited;
            panel.MouseBehaviorRecursive = active ? MouseBehaviorRecursiveEnum.Enabled : MouseBehaviorRecursiveEnum.Inherited;
        }
        _prev.MouseBehaviorRecursive = _next.MouseBehaviorRecursive = FromRider ?
            MouseBehaviorRecursiveEnum.Enabled : MouseBehaviorRecursiveEnum.Inherited;
        foreach (var control in _page.GetChildren().OfType<Control>())
            if (control != _back && control != _returnSlot && !(FromRider && (control == _prev || control == _next)) && control is BaseButton)
                control.Modulate = active ? new Color(.5f,.55f,.65f) : Colors.White;
        _rotate.Visible = _stats.Visible = !active;
        _sort.Visible = !FromRider;
        _returnSlot.Visible = FromRider && _selected != null;
        _returnSlot.Text = _selected?.IsPracticeSample == true ? "Return sample" : "Unequip";
        _placement.Text = active ? FromRider ? "CHOOSE ITEM" : "CHOOSE SLOT" : "";
        _equip.Visible = _work.Visible = false;
        _hint.Size = new(active ? 920 : 434,44);
        UpdateBindings();
        _shortcuts.QueueRedraw();
    }

    private void BeginPlacement()
    {
        _priorAirSlot = _airSlot;
        _returnPage = _pageIndex;
        SetPlacement(true);
        Button first;
        if (FromRider)
        {
            ShowCounts();
            ShowPage(0);
            first = PageItems.Length > 0 ? _grid.GetChild<Button>(0) : _returnSlot;
        }
        else
        {
            WireCells();
            first = _slots.GetChild<Button>(TargetSlot(_selected));
            if (first.Disabled) first = _slots.GetChildren().OfType<Button>().FirstOrDefault(b => !b.Disabled);
        }
        if (first == null) { CancelPlacement(); SetHint("Already equipped."); return; }
        first.GrabFocus();
    }

    private void CancelPlacement()
    {
        bool returning = FromRider;
        _airSlot = _priorAirSlot;
        SetPlacement(false);
        if (returning) { ShowCounts(); ShowPage(_returnPage); }
        else WireCells();
        _chosen.GrabFocus();
        SetHint(GearHint);
    }

    private void PreviewPlacement(EquipmentCell slot)
    {
        if (slot.Disabled) return;
        _destination = slot;
        if (slot.SlotIndex < 0)
        {
            _lastBagTarget = slot;
            _placement.Text = "CHOOSE ITEM";
            _airSlot = _priorAirSlot;
            Inspect(slot.Item,null,false,_chosen.SlotIndex);
            SetHint(_selected == null ? $"Equip {EquipmentArt.Name(slot.Item)} in slot" :
                $"Replace {EquipmentArt.Name(_selected)} with {EquipmentArt.Name(slot.Item)} in slot",_chosen.SlotIndex);
            return;
        }
        if (FromRider)
        {
            _linkSlot = slot;
            _placement.Text = "LINK TRICK";
        }
        if (slot.SlotIndex is >= 2 and < UltimateSlot) _airSlot = slot.SlotIndex;
        Inspect(_selected,null,false,slot.SlotIndex);
        string action = FromRider ? "Link another key to" : slot.Item == null ? "Equip" : $"Replace {EquipmentArt.Name(slot.Item)} with";
        SetHint($"{action} {EquipmentArt.Name(_selected)} in slot",slot.SlotIndex);
    }

    private void PreviewRemoval()
    {
        if (!FromRider || _selected == null) return;
        _lastBagTarget = _destination = _returnSlot;
        _placement.Text = "UNEQUIP";
        _airSlot = _priorAirSlot;
        Inspect(_selected,null);
        var after = _loadout.WithoutModule(_selected.ModuleType,_chosen.SlotIndex-1);
        if (_selected.Gear != null) _portrait.ApplyGear(after);
        var stats = new RiderStats();
        stats.Resolve(after);
        Compare(_loadout,after,stats,_chosen.SlotIndex,false);
        bool shared = after.GetAllModules().Any(m => m.InstanceId == _selected.InstanceId);
        SetHint(shared ? "Clear this key only. The trick stays on its other keys." :
            $"Return {EquipmentArt.Name(_selected)} to {(_selected.IsPracticeSample ? "the trick library" : "your bag")}.");
    }

    private void WireCells()
    {
        var gear = _slots.GetChildren().Cast<EquipmentCell>().ToArray();
        var bag = _grid.GetChildren().OfType<Button>().ToArray();
        foreach (var cell in gear.Concat(bag.OfType<EquipmentCell>()))
        {
            bool valid = !_placing || (cell.SlotIndex < 0 ? FromRider :
                cell.Accepts(_selected) && cell.Item?.InstanceId != _selected.InstanceId);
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
            if (FromRider)
            {
                _linkSlot = targets.FirstOrDefault();
                _returnSlot.FocusNeighborBottom = _returnSlot.GetPathTo(bag.FirstOrDefault() ?? _returnSlot);
                _returnSlot.FocusNeighborTop = _returnSlot.GetPathTo(_returnSlot);
                for (int i=0; i<bag.Length; i++)
                {
                    var b = bag[i];
                    int cols = _grid.Columns;
                    b.FocusNeighborLeft = b.GetPathTo(i > 0 ? bag[i-1] : b);
                    b.FocusNeighborRight = b.GetPathTo(i+1 < bag.Length ? bag[i+1] : b);
                    b.FocusNeighborTop = b.GetPathTo(i >= cols ? bag[i-cols] : _returnSlot.Visible ? _returnSlot : b);
                    b.FocusNeighborBottom = b.GetPathTo((i/cols+1)*cols < bag.Length ? bag[Math.Min(i+cols,bag.Length-1)] : b);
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
        gear[2].FocusNeighborTop = gear[2].GetPathTo(_stats);
        _stats.FocusNeighborBottom = _stats.GetPathTo(gear[2]);
        GameUi.FocusLine(false,false,_stats,_rotate);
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

    // A stationary cursor must never redirect a controller press after a page change.
    private void FollowPointer(Button button, InputEvent input)
    {
        if (input is InputEventMouseMotion motion && !GameSettings.UsingPad && !motion.Relative.IsZeroApprox() &&
            !GetViewport().GuiIsDragging() && !button.HasFocus()) button.GrabFocus();
    }

    private void CellInput(EquipmentCell cell, InputEvent input)
    {
        if (cell.Disabled) return;
        FollowPointer(cell,input);
        if (_placing) return;
        if (input is InputEventMouseButton { ButtonIndex:MouseButton.Right, Pressed:true } &&
            !_mission && !_augments && cell.SlotIndex < 0)
        {
            if (cell.HasFocus() && _selectedSocket != null) SelectCell(cell);
            else cell.GrabFocus();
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
        int pages = (PageItems.Length+PageSize-1)/PageSize;
        if (pages < 2 || _placing && !FromRider) return;
        var origin = FromRider ? _lastBagTarget : _chosen;
        int position = origin?.GetParent() == _grid ? origin.GetIndex() : 0;
        ShowPage((_pageIndex+step+pages)%pages);
        int last = Math.Min(PageSize,PageItems.Length-_pageIndex*PageSize)-1;
        _grid.GetChild<Button>(Math.Min(position,last)).GrabFocus();
        if (!_placing) SetHint(GearHint);
    }

    private bool InInspector(Control focus) => focus == _comparison || focus == _info ||
        focus?.GetParent() == _views || focus?.GetParent() == _sockets;

    private bool CanQuickEquip(Control focus) =>
        _mission && !_placing && _chosen?.GetParent() == _grid && _equip.IsVisibleInTree() && !_equip.Disabled &&
        (focus == _chosen || focus == _equip || InInspector(focus));

    private bool CanUpgrade(Control focus) => !_placing && _work.IsVisibleInTree() &&
        (focus == _chosen || InInspector(focus) || focus == _work || focus == _equip);

    private bool InBag(Control focus) => focus?.GetParent() == _grid ||
        focus == _sort || focus == _returnSlot || focus == _prev || focus == _next;
    private bool Paging(Control focus) => _next.Visible && InBag(focus);

    private Control ShoulderTabs(Control focus)
    {
        if (focus == null || Paging(focus)) return null;
        if (_placing) return _views.Visible ? _views : null;
        if (focus != _chosen && focus != _equip && !InInspector(focus)) return null;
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
        var focus = GetViewport().GuiGetFocusOwner();
        int step = GameSettings.PageStep(input);
        // Moving through the equipped grid changes the item. Let the rider
        // go straight from a spare's inspector to the turntable instead.
        if (focus?.GetParent() == _views && input.IsActionPressed("ui_accept"))
        {
            GetViewport().SetInputAsHandled();
            (_comparison.Visible ? _comparison : DetailsFocus).GrabFocus();
        }
        else if (!_placing && !_rotate.Disabled && InInspector(focus) && GameSettings.MenuPress(input,"ui_up") &&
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
                if (InInspector(focus)) _destination.GrabFocus();
                else if (_linkSlot != null) (focus == _linkSlot ? _lastBagTarget : _linkSlot).GrabFocus();
            }
            else if (_chosen.SlotIndex < 0 || focus is OptionButton)
                _slots.GetChild<Control>(_gearIndex).GrabFocus();
            else FocusBag();
        }
        else if (GameSettings.InspectItem(input))
        {
            GetViewport().SetInputAsHandled();
            if (InInspector(focus) || focus==_rotate) (_placing ? _destination : _chosen).GrabFocus();
            else FocusInspector();
        }
        else if (step != 0)
        {
            var tabs = ShoulderTabs(focus);
            if (tabs == null && !Paging(focus)) return;
            GetViewport().SetInputAsHandled();
            if (tabs != null) SwitchTab(tabs,step,focus);
            else TurnPage(step);
        }
        else if (GameSettings.ScrapAction(input) && CanScrap(focus))
        {
            GetViewport().SetInputAsHandled();
            ConfirmScrap();
        }
        else if (GameSettings.QuickAction(input) && CanUpgrade(focus))
        {
            GetViewport().SetInputAsHandled();
            UpgradeItem();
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

    private bool CanScrap(Control focus) => !_placing && _scrap.Visible &&
        (focus == _chosen || focus == _scrap || InInspector(focus));

    private string AcceptAction(Control focus)
    {
        if (focus == null || focus is BaseButton { Disabled:true }) return "";
        if (_placing && focus is EquipmentCell c)
            return FromRider && c.SlotIndex >= 0 ? "Link key" : (FromRider ? _selected : c.Item) == null ? "Equip here" : "Swap";
        if (focus == _returnSlot) return _returnSlot.Text;
        if (focus == _chosen)
        {
            if (_loose != null && !_mission) return "Choose socket";
            if (_augments) return _selected?.Trick != null ? "Upgrades" : "Inspect";
            if (_selected == null && !CanFillSlot()) return "Inspect";
            return ItemAction;
        }
        if (focus.GetParent() == _sockets) return _work.Visible ? "Edit socket" : "";
        if (focus.GetParent() == _views) return _trickHeader.Visible ? "Sockets" : "Read";
        if (focus == _info || focus == _comparison) return "";
        if (focus == _equip) return _mission ? _equip.Text : ItemAction;
        if (focus == _sort) return _grid.GetChildCount() > 0 ? "First item" : "";
        return focus == _scrap ? "Scrap" : "Select";
    }

    private (string,string)[] InventoryShortcuts(Control focus)
    {
        var settings = _state.Settings;
        bool socket = focus?.GetParent() == _sockets;
        bool view = focus?.GetParent() == _views;
        string horizontal = _placing && !InInspector(focus) ? "" :
            focus == _sort ? (_library ? "Family" : "Sort") :
            socket ? "Socket" : view ? "View" : "";
        var tabs = ShoulderTabs(focus);
        string shoulders = tabs == _views ? "Tabs" : tabs == _sockets ? "Cycle socket" : Paging(focus) ? "Page" : "";
        string scroll = !InspectorBar.Visible ? "" : focus == _info || focus == _comparison ? "↑ ↓" :
            settings.Pad >= 0 ? "RS" : _placing ? "PgUp / PgDn" : "";
        string quick = focus != _equip && CanQuickEquip(focus) ? Slot(_loadout,_target) == null ? "Equip" : "Replace" : "";
        bool actionsShown = !_mission && !_augments && !_placing && (focus == _chosen || focus == _equip);
        return [(settings.AcceptHint,actionsShown && _equip.Visible ? "" : AcceptAction(focus)),
            (settings.MenuKey(Key.F,JoyButton.X),quick),
            ("↑",FromRider && focus is EquipmentCell { SlotIndex: < 0 } && focus.GetIndex() < _grid.Columns &&
                _returnSlot.Visible ? _returnSlot.Text : ""),
            (settings.SideHint,_placing ? _linkSlot == null || InInspector(focus) ? "" : focus == _linkSlot ? "Bag" : "Link key" :
                _chosen?.SlotIndex < 0 || focus is OptionButton ? "Equipped" : "Bag"),
            (settings.InspectHint,_placing && focus == _destination && _views.Visible ? "Compare" :
                !_placing && focus == _chosen ? "Inspect" : ""),
            ("← →",horizontal),(scroll,"Scroll"),
            (settings.PageHint,shoulders),(settings.BackHint,InInspector(focus) || !_placing && _selectedSocket != null && focus == _chosen
                ? "Back" : _placing ? "Cancel" : "Close")];
    }
}
