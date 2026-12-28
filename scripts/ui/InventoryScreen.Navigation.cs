using Godot;

public partial class InventoryScreen
{
    private bool InInspector(Control focus) => focus == _comparison || focus == _info ||
        focus?.GetParent() == _views || focus?.GetParent() == _sockets;

    // A pointer preview may be showing a different spare for the same slot.
    private bool CanQuickEquip(Control focus) =>
        _comparingSelection && _chosen?.GetParent() == _grid && _equip.IsVisibleInTree() && !_equip.Disabled &&
        (focus == _chosen || focus == _key || focus == _equip || InInspector(focus));

    private void HandleShortcut(InputEvent input)
    {
        if (GameSettings.QuickAction(input) && CanQuickEquip(GetViewport().GuiGetFocusOwner()))
        {
            GetViewport().SetInputAsHandled();
            Equip(_selected,_target);
        }
    }
}
