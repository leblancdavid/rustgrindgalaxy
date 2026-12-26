using Godot;
using System.Collections.Generic;
using System.Linq;

// Shared visual language for the action bar and inventory.
internal static class EquipmentArt
{
    public static readonly string[] Keys = { "Space", "Shift", "1", "2", "3", "4", "Q" };
    private static readonly Color[] Minerals = { new("ff8965"), new("a5ee6d"), new("68d8ff"), new("ffda4c"), new("fff4ce"), new("cf9bff") };
    private static readonly Dictionary<string,Texture2D> Icons = new();
    public static Color Mineral(MineralType mineral) => Minerals[(int)mineral];
    public static Texture2D Icon(string name)
    {
        if (!Icons.TryGetValue(name, out var icon))
            Icons[name] = icon = GameUi.Artwork($"icons/{name}.svg");
        return icon;
    }

    public static void Symbol(CanvasItem canvas, string name, Vector2 center, int size = 20, Color? tint = null) =>
        canvas.DrawTextureRect(Icon(name),new Rect2(center-Vector2.One*(size*.5f),size,size),false,tint);

    public static string Inline(string name, int size = 18) =>
        $"[img={size}x{size}]res://assets/ui/icons/{name}.svg[/img]";

    public static void Prefix(Label label, string name, int size = 20)
    {
        var inset = new StyleBoxEmpty { ContentMarginLeft = size+5 };
        label.AddThemeStyleboxOverride("normal",inset);
        label.CustomMinimumSize = new(label.CustomMinimumSize.X,Mathf.Max(size,label.CustomMinimumSize.Y));
        label.VerticalAlignment = VerticalAlignment.Center;
        label.Draw += () => Symbol(label,name,new(size*.5f,label.Size.Y*.5f),size);
    }

    // A single mineral can tint the whole glyph. Mixed modules show each socket independently.
    public static Color Accent(ModuleInstance item)
    {
        if (item.Trick == null)
            return item.CategoryMinerals.Count == 1 ? Mineral(item.CategoryMinerals[0]) : GameUi.Paper;
        MineralType? only = null;
        foreach (var part in item.Trick.Slots.Values)
        {
            if (only.HasValue && part.Mineral != only) return GameUi.Paper;
            only = part.Mineral;
        }
        return only.HasValue ? Mineral(only.Value) : GameUi.Paper;
    }

    public static string Grade(ModuleRarity quality) => $"{quality}  ({(int)quality+1}/6)";

    // One stamped bolt per item. Its color stays the same across all mineral types and grades.
    public static void QualityBolt(Control canvas, ModuleRarity grade, Vector2 center)
    {
        Symbol(canvas,"Quality",center,18);
        canvas.DrawString(GameUi.Display,center+new Vector2(-9,4),((int)grade+1).ToString(),
            HorizontalAlignment.Center,18,12,new Color("ffd48a"));
    }

    public static string Trigger(TrickTrigger slot) => slot switch
    {
        TrickTrigger.OnStart => "Start", TrickTrigger.During => "During", _ => "Complete"
    };

    public static string Unit(SubmodulePassive stat) => stat.Unit == BonusUnit.Percent ? "%" : " pp";
    public static string SocketSummary(ModuleInstance item) =>
        (item.Synergy == null ? "" : $"Synergy · {item.Synergy.Describe(item.Trick)}\n") + string.Join("\n",
        System.Enum.GetValues<TrickTrigger>().Select(slot => $"{Trigger(slot)}   " +
            (item.Trick.Slots.TryGetValue(slot,out var part) ? $"{part.Mineral} · {part.Active.Name} · {part.UpgradeLabel}" : "Empty")));

    public static void SynergyMark(Control canvas, Vector2 center)
    {
        canvas.DrawColoredPolygon([center+Vector2.Up*6,center+Vector2.Right*5,center+Vector2.Down*6,center+Vector2.Left*5],GameUi.Amber);
        canvas.DrawCircle(center,2,GameUi.Ink);
    }

    // Inventory shows possible matches; the ride bar uses the actual combo snapshot.
    public static IEnumerable<ComboSynergy> PotentialSources(PlayerLoadout loadout, ModuleInstance item)
    {
        if (item.Synergy is { Payoff: true } payoff && payoff.Missing(item.Trick) == "") yield return payoff;
        foreach (var source in loadout.GetAllModules())
            if (source?.Synergy is { Payoff: false } setup && setup.Missing(source.Trick) == "") yield return setup;
    }

    public static int PotentialBonuses(PlayerLoadout loadout, ModuleInstance item)
    {
        if (item?.Trick == null || item.ModuleType == ModuleType.Ultimate) return 0;
        int mask = 0;
        foreach (var source in PotentialSources(loadout,item))
            foreach (var (slot, part) in item.Trick.Slots)
                if (source.Targets(item.ModuleType,slot,part)) mask |= 1 << (int)slot;
        return mask;
    }

    public static Color HullColor(float integrity) =>
        integrity <= .25f ? new("ff735e") : integrity <= .5f ? GameUi.Amber : GameUi.Mint;

    public static ModuleInstance Slot(PlayerLoadout loadout, int i) => i switch
    {
        0 => loadout.Ollie, 1 => loadout.Grind, 6 => loadout.Ultimate,
        _ => loadout.TrickFor(i - 1)
    };

    public static string Name(ModuleInstance module) =>
        module.Trick?.Technique(module.ModuleType).Name ?? module.DisplayName;

    public static void Sockets(Control canvas, TrickModule host, Vector2 center, float spacing = 12, int highlights = 0)
    {
        if (host == null) return;
        for (int i = 0; i < 3; i++)
        {
            var gem = host.Slots.GetValueOrDefault((TrickTrigger)i);
            var p = center + new Vector2((i - 1) * spacing, 0);
            canvas.DrawRect(new Rect2(p-new Vector2(5,4),10,8), GameUi.Ink);
            if (gem == null)
            {
                canvas.DrawRect(new Rect2(p-new Vector2(3.5f,2.5f),7,5),new Color("657681"),false,1);
                continue;
            }
            var color = Mineral(gem.Mineral);
            canvas.DrawRect(new Rect2(p-new Vector2(4,3),8,6),color);
            canvas.DrawRect(new Rect2(p-new Vector2(4,3),8,1),color.Lightened(.6f));
            canvas.DrawRect(new Rect2(p+new Vector2(-4,1),8,2),color.Darkened(.35f));
            if ((highlights & (1 << i)) != 0)
                canvas.DrawRect(new Rect2(p-new Vector2(5,5),10,10),GameUi.Amber,false,1);
        }
    }

    public static void Glyph(Control canvas, Vector2 center, ModuleInstance module, float scale, bool lit = false)
    {
        var type = module.ModuleType;
        var c = Accent(module);
        if (lit) c = c.Lightened(.18f);
        int variant = module.Trick?.Variant ?? 0;
        canvas.DrawSetTransform(center, 0, Vector2.One * scale);
        canvas.DrawTextureRect(Icon(type.ToString()),new Rect2(-14,-14,28,28),false,c);
        // Keep the silhouette stable; only the board angle and motion lines vary.
        void Line(float x, float y, float x2, float y2, float width = 2) =>
            canvas.DrawLine(new(x, y), new(x2, y2), c, width, true);
        switch (type)
        {
            case ModuleType.Grind:
                int slope = variant switch { 1 => 5, 2 => -4, 3 => 0, _ => 3 };
                Line(-12,7+slope,13,7-slope,3);
                break;
            case ModuleType.Flip:
                var axis = Vector2.FromAngle(variant switch { 2 => .62f, 4 => 0, 5 => 1.57f, _ => -.5f }) * 6;
                if (variant is 1 or 3) Line(-axis.X,-axis.Y-3,axis.X,axis.Y-3);
                Line(-axis.X,-axis.Y,axis.X,axis.Y,3);
                if (variant == 3) Line(-axis.X,axis.Y,axis.X,-axis.Y);
                break;
            case ModuleType.Grab:
                Line(-10,variant == 1 ? 8 : 12,10,variant == 1 ? 12 : 8);
                if (variant >= 2) Line(variant == 2 ? -10 : 10,7,variant == 2 ? -10 : 10,13);
                break;
        }
        canvas.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    public static void Crystal(Control canvas, Vector2 center, MineralType mineral) =>
        Symbol(canvas,mineral.ToString(),center,27);
}
