using Godot;
using System.Collections.Generic;

// Shared visual language for the action bar and inventory.
internal static class EquipmentArt
{
    public static readonly string[] Keys = { "Space", "Shift", "1", "2", "3", "4", "Q" };
    private static readonly Color[] Family = { new("59ddff"), new("ff9851"), new("c393ff"), new("56efb4"), new("ffcd5f") };
    private static readonly Color[] Quality = { new("a2b2c2"), new("7cde8c"), new("64baff"), new("c991ff"), new("ffba52"), new("ff788a") };
    private static readonly Color[] Minerals = { new("ff6744"), new("91ec51"), new("55ccff"), new("ffdb44"), new("fff5d0"), new("bc7aff") };
    public static Color Rarity(ModuleRarity rarity) => Quality[(int)rarity];
    public static Color Mineral(MineralType mineral) => Minerals[(int)mineral];
    public static Color Accent(ModuleType type) => Family[(int)type];
    public static ModuleInstance Slot(PlayerLoadout loadout, int i) => i switch
    {
        0 => loadout.Ollie, 1 => loadout.Grind, 6 => loadout.Ultimate,
        _ => loadout.TrickFor(i - 1)
    };

    public static string Name(ModuleInstance module) =>
        module.Trick?.Technique(module.ModuleType).Name ?? module.DisplayName;

    public static void Sockets(Control canvas, TrickModule host, Vector2 center)
    {
        if (host == null) return;
        for (int i = 0; i < 3; i++)
        {
            var gem = host.Slots.GetValueOrDefault((TrickTrigger)i);
            var p = center + new Vector2((i - 1) * 7, 0);
            canvas.DrawRect(new Rect2(p - Vector2.One * 3, 6, 6), new Color("050912"));
            canvas.DrawRect(new Rect2(p - Vector2.One * 2, 4, 4), gem == null ? new Color("323e51") : Mineral(gem.Mineral));
        }
    }

    public static void Glyph(Control canvas, Vector2 center, ModuleInstance module, float scale, bool lit = false)
    {
        var type = module?.ModuleType ?? ModuleType.Ultimate;
        var c = lit ? Colors.White : Accent(type);
        int variant = module?.Trick?.Variant ?? 0;
        canvas.DrawSetTransform(center, 0, Vector2.One * scale);
        void Line(float x, float y, float x2, float y2, float width = 2) =>
            canvas.DrawLine(new(x, y), new(x2, y2), c, width, true);
        void Shape(params Vector2[] pts) => canvas.DrawColoredPolygon(pts, c);
        switch (type)
        {
            case ModuleType.Ollie:
                Shape(new(-10,0), new(0,-11), new(10,0), new(3,-3), new(1,5), new(-2,5), new(-3,-3));
                canvas.DrawPolyline(new Vector2[] { new(-13,7), new(-9,10), new(9,8), new(13,4) }, c, 2, true);
                break;
            case ModuleType.Grind:
                Line(-12,10,13,4,3);
                Line(-8,13,9,9,1);
                Shape(new(0,5), new(-12,-3), new(-3,-1), new(-6,-11), new(1,-3), new(8,-9), new(4,0), new(12,-1));
                break;
            case ModuleType.Flip:
                canvas.DrawArc(Vector2.Zero, 10, -1.3f, 3.8f, 32, c, 2.4f, true);
                Shape(new(-13,-9), new(-4,-10), new(-5,-2));
                var axis = Vector2.FromAngle(variant switch { 2 => .62f, 4 => 0, 5 => 1.57f, _ => -.5f }) * 6;
                if (variant is 1 or 3) Line(-axis.X,-axis.Y-3,axis.X,axis.Y-3);
                Line(-axis.X,-axis.Y,axis.X,axis.Y,3);
                if (variant == 3) Line(-axis.X,axis.Y,axis.X,-axis.Y);
                break;
            case ModuleType.Grab:
                for (int i = 0; i < 4; i++)
                    canvas.DrawRect(new Rect2(-8 + i * 5, -11 + Mathf.Abs(i - 1), 4, 8), c);
                Shape(new(-12,-5), new(-8,-3), new(-5,1), new(-1,-2), new(10,-2), new(6,6), new(-6,6), new(-12,0));
                Line(-9,variant == 1 ? 8 : 12,9,variant == 1 ? 12 : 8);
                break;
            case ModuleType.Ultimate:
                canvas.DrawArc(Vector2.Zero, 13, -1.05f, 1.04f, 20, c, 1.5f, true);
                canvas.DrawArc(Vector2.Zero, 13, 2.1f, 4.18f, 20, c, 1.5f, true);
                Shape(new(1,-12), new(9,-12), new(2,-3), new(10,-3), new(-6,13), new(-2,2), new(-10,2));
                break;
        }
        canvas.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    public static void Crystal(Control canvas, Vector2 center, MineralType mineral)
    {
        var c = Mineral(mineral);
        canvas.DrawSetTransform(center, 0, Vector2.One);
        canvas.DrawColoredPolygon(new Vector2[] { new(0,-12), new(9,-4), new(6,7), new(-1,12), new(-9,4), new(-8,-6) }, c.Darkened(.4f));
        canvas.DrawColoredPolygon(new Vector2[] { new(0,-12), new(9,-4), new(1,5), new(-8,-6) }, c);
        canvas.DrawColoredPolygon(new Vector2[] { new(0,-12), new(1,5), new(-8,-6) }, c.Lightened(.52f));
        canvas.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }
}
