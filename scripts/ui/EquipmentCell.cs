using Godot;
using System;

internal partial class EquipmentCell : Button
{
    public ModuleInstance Item;
    public SubmoduleItem Part;
    public int SlotIndex = -1;
    public bool Editable;
    public Action<ModuleInstance,int> Equip;
    public Action<ModuleInstance,int> PreviewDrop;
    public Action<ModuleInstance,SubmoduleItem> Augment;

    public bool Accepts(EquipmentCell source) => Editable && source.Editable && source != this &&
        (source.Part != null ? SlotIndex >= 0 && Item?.Trick != null : Accepts(source.Item));

    public bool Accepts(ModuleInstance item) => Editable && item != null && SlotIndex switch
    {
        0 => item.ModuleType == ModuleType.Ollie,
        1 => item.ModuleType == ModuleType.Grind,
        >= 2 and <= 5 => item.ModuleType is ModuleType.Flip or ModuleType.Grab,
        6 => item.ModuleType == ModuleType.Ultimate,
        _ => false
    };

    public override Variant _GetDragData(Vector2 position)
    {
        if (!Editable || SlotIndex >= 0 && Item?.ModuleType is not (ModuleType.Flip or ModuleType.Grab)) return default;
        var preview = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
        preview.AddChild(new Label { Text = Part == null ? EquipmentArt.Name(Item) : $"{Part.Active.Name}   /   Preview",
            Modulate = Part == null ? EquipmentArt.Accent(Item) : EquipmentArt.Mineral(Part.Mineral) });
        SetDragPreview(preview);
        return this;
    }

    public override bool _CanDropData(Vector2 position, Variant data)
    {
        if (data.VariantType != Variant.Type.Object || data.AsGodotObject() is not EquipmentCell source ||
            !Accepts(source)) return false;
        if (source.Item != null && GetViewport().GuiIsDragging()) PreviewDrop?.Invoke(source.Item,SlotIndex);
        return true;
    }

    public override void _DropData(Vector2 position, Variant data)
    {
        if (!_CanDropData(position,data)) return;
        var source = data.As<EquipmentCell>();
        if (source.Part != null) Augment(Item,source.Part);
        else Equip(source.Item, SlotIndex);
    }

    public override void _Notification(int what)
    {
        if (what == NotificationDragBegin || what == NotificationDragEnd) QueueRedraw();
    }
}
