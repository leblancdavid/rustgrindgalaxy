using Godot;
using System;

internal partial class EquipmentCell : Button
{
    public ModuleInstance Item;
    public SubmoduleItem Part;
    public int SlotIndex = -1;
    public bool Editable;
    public bool DragEnabled = true;
    public Action<ModuleInstance,int> Equip;
    public Action<ModuleInstance,int> PreviewDrop;
    public Action<ModuleInstance,SubmoduleItem> Augment;

    public bool Accepts(EquipmentCell source) => Editable && source.Editable && source != this &&
        (source.Part != null ? SlotIndex >= 0 && Item?.Trick != null : Accepts(source.Item));

    public bool Accepts(ModuleInstance item) => Accepts(item?.ModuleType);
    public bool Accepts(ModuleType? type) => Editable && SlotIndex switch
    {
        0 => type == ModuleType.Ollie,
        1 => type == ModuleType.Grind,
        >= 2 and < EquipmentArt.UltimateSlot => type is ModuleType.Flip or ModuleType.Grab,
        EquipmentArt.UltimateSlot => type == ModuleType.Ultimate,
        >= EquipmentArt.FirstGearSlot => type is { } slot && RiderGear.Supports(slot) && SlotIndex == EquipmentArt.GearIndex(slot),
        _ => false
    };

    public override Variant _GetDragData(Vector2 position)
    {
        if (!DragEnabled || Disabled || !Editable || SlotIndex >= 0 && Item?.ModuleType is not (ModuleType.Flip or ModuleType.Grab)) return default;
        var preview = new Control { MouseFilter = MouseFilterEnum.Ignore };
        var tag = new Label { Name = "DragLabel", MouseFilter = MouseFilterEnum.Ignore,
            Text = Part == null ? EquipmentArt.Name(Item) : $"{Part.Active.Name}   /   Preview" };
        tag.AddThemeStyleboxOverride("normal",GetThemeStylebox("panel","TooltipPanel"));
        tag.AddThemeColorOverride("font_color",Part == null ? EquipmentArt.Accent(Item) : EquipmentArt.Mineral(Part.Mineral));
        preview.AddChild(tag);
        // Leave a whole equipped cell clear. Near the bag's left edge, put the name on the right.
        void PlaceTag()
        {
            if (!preview.IsInsideTree()) return;
            var cursor = preview.GlobalPosition;
            float left = tag.Size.X + 68;
            float y = Mathf.Clamp(cursor.Y-tag.Size.Y/2,4,preview.GetViewportRect().Size.Y-tag.Size.Y-4);
            tag.Position = new(cursor.X >= left+4 ? -left : 18,Mathf.Round(y)-cursor.Y);
        }
        preview.ItemRectChanged += PlaceTag;
        tag.Resized += PlaceTag;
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
