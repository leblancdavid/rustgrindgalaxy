using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// Shared visual language for the action bar and inventory.
internal static class EquipmentArt
{
    public const int UltimateSlot = 2 + PlayerLoadout.TrickCount;
    public const int FirstGearSlot = UltimateSlot + 1;
    public static int GearIndex(ModuleType slot) => FirstGearSlot + (int)slot - (int)ModuleType.Visor;
    public static string SlotLabel(int i) => i < FirstGearSlot ? Keys[i] : RiderGear.Slots[i-FirstGearSlot].ToString();
    public static readonly string[] Keys = new string[UltimateSlot+1] { "Space", "Shift", "1", "2", "3", "4" };
    // Both the Bridge and the first ride teach the starter's Ice Lance.
    internal static string KickflipKey(PlayerLoadout kit)
    {
        for (int key=1;key<=PlayerLoadout.TrickCount;key++)
            if (kit.TrickFor(key)?.InstanceId == "starter-Flip") return Keys[key+1];
        return "";
    }

    // Keep equipment IDs stable while grouping the three air tricks followed by grind on the ride bar.
    public static readonly int[] RideOrder = { 0, 2, 3, 4, 1, UltimateSlot };
    private static readonly Color[] Minerals = { new("ff8965"), new("a5ee6d"), new("68d8ff"), new("ffda4c"), new("fff4ce"), new("cf9bff") };
    private static readonly Dictionary<string,Texture2D> Icons = new();
    public static Color Mineral(MineralType mineral) => Minerals[(int)mineral];
    public static Color RiderColor(PlayerLoadout kit, ModuleType slot) =>
        kit?.GetModule(slot)?.Gear is { } gear ? Mineral(gear.Mineral) : slot switch
        {
            ModuleType.Visor => Colors.Black,
            ModuleType.Hull => new("a8a8a8"),
            ModuleType.Board => Colors.White,
            _ => throw new ArgumentOutOfRangeException(nameof(slot))
        };
    public static string SlotIcon(ModuleType type) => type == ModuleType.Hull ? "RiderHull" : type.ToString();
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

    // Read Start → During → Complete regardless of install order. Repeats share one band.
    private static int IconColors(ModuleInstance item, Span<Color> colors)
    {
        int count = 0;
        if (item.Trick is { } trick)
        {
            for (int i=0;i<3;i++)
            {
                if (!trick.Slots.TryGetValue((TrickTrigger)i,out var part)) continue;
                var tint = Mineral(part.Mineral);
                if (!colors[..count].Contains(tint)) colors[count++] = tint;
            }
        }
        else
        {
            // Non-socketed equipment, including Ollies, uses its resolved mineral category.
            for (int i=0;i<item.CategoryMinerals.Count;i++) colors[count++] = Mineral(item.CategoryMinerals[i]);
        }
        if (count == 0) colors[count++] = GameUi.Paper;
        return count;
    }

    // Text and outlines stay neutral for mixed modules.
    public static Color Accent(ModuleInstance item)
    {
        Span<Color> colors = stackalloc Color[Minerals.Length];
        return IconColors(item,colors) == 1 ? colors[0] : GameUi.Paper;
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

    public static string Unit(PassiveDefinition stat) => stat.Unit == BonusUnit.Percent ? "%" : " pp";

    // A tap runs Start and Complete. A held grip is also useful for Hold Fast,
    // older intrinsic effects and empty practice copies.
    internal static bool TapGrab(ModuleInstance item) => item.ModuleType == ModuleType.Grab &&
        item.Trick is { Slots.Count: > 0 } trick && !trick.Slots.ContainsKey(TrickTrigger.During) &&
        item.Synergy?.Kind != SynergyKind.HoldFast && item.Properties.Count == 0;

    internal static string GrabTiming(ModuleInstance item, RiderStats stats)
    {
        float duration = item.Trick.Duration(ModuleType.Grab,stats.TrickSpeed(ModuleType.Grab));
        return $"{(TapGrab(item) ? "Tap" : "Hold")} · Reach {TrickModule.GrabPhase(duration,false):0.00}s" +
            $" · Release {TrickModule.GrabPhase(duration,true):0.00}s";
    }

    internal static string AttackTiming(SubmoduleActive active, ModuleType type, float duration, RiderStats stats = null)
    {
        if (active.Role != SubmoduleRole.Offense) return "";
        if (active.Mode == DuringMode.PerTarget) return "Once per enemy on contact";
        if (active.Mode == DuringMode.Distance) return $"Every {active.DistancePixels} px of travel";
        if (type == ModuleType.Flip)
        {
            int count = active.FlipTicks(duration);
            return count == 1 ? "One pulse at the start of the flip" : $"{count} pulses · {active.TickSeconds:0.##}s apart";
        }
        float seconds = stats == null ? active.TickSeconds : active.TickInterval(type, stats);
        return (type == ModuleType.Grab ? "At grip, then every " : "Every ") + $"{seconds:0.###}s";
    }

    internal static string AttackRange(SubmoduleActive active, TrickTrigger slot, ModuleType type, RiderStats stats)
    {
        bool during = slot == TrickTrigger.During;
        float reach = type == ModuleType.Ultimate ? SubmoduleCatalog.UltimateReach : 1;
        string range = active.Target(during) switch
        {
            AttackTarget.Ranged => $"Ranged · {stats.TargetRange*active.AimScale:0.#} px",
            AttackTarget.Burst => $"Burst · {stats.BurstRadius(reach*active.BurstScale):0.#} px radius",
            AttackTarget.Contact => $"Contact · {(during ? SubmoduleCatalog.ContactRange : SubmoduleCatalog.DischargeRange)} px",
            AttackTarget.Orbit => $"Orbit · {SubmoduleCatalog.OrbitRadius*reach:0.#} px radius",
            AttackTarget.Trail => $"Trail · {2*SubmoduleCatalog.WakeRadius*reach:0.#} px wide",
            AttackTarget.Ahead => $"{SubmoduleCatalog.WellOffset} px ahead · {SubmoduleCatalog.WellRadius*reach:0.#} px radius",
            _ => ""
        };
        if (range == "") return "";
        if (during && type == ModuleType.Grab) range = "Hold · " + range;
        return range + (active.Id switch
        {
            "shatter" => " · Chill first",
            "judgment_mark" => " · Next hit detonates",
            _ => ""
        });
    }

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
            if (source?.Synergy is { Payoff: false } setup && setup.Missing(source.Trick,loadout:loadout) == "") yield return setup;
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
        0 => loadout.Ollie, 1 => loadout.Grind, UltimateSlot => loadout.Ultimate,
        >= FirstGearSlot => loadout.GetModule(RiderGear.Slots[i-FirstGearSlot]),
        _ => loadout.TrickFor(i - 1)
    };

    public static string Name(ModuleInstance module) =>
        module.Trick?.Technique(module.ModuleType).Name ?? module.DisplayName;

    // The small equipped cells and ride bar share short labels. The inspector,
    // search, tooltips and combo readout keep the catalog names.
    internal static string SlotName(ModuleInstance module) => Name(module) switch
    {
        "Double heelflip" => "2× heel", "Triple heelflip" => "3× heel", "Triple kickflip" => "3× kick",
        "Frontside shove-it" => "FS shove", "Frontside 360 shove" => "FS 360 shove",
        "360 shove-it" => "360 shove", "540 shove-it" => "540 shove",
        "Varial kickflip" => "Varial kick", "Varial heelflip" => "Varial heel",
        "Inward heelflip" => "Inward heel", "360 inward heel" => "360 inward",
        "360 hardflip" => "360 hard", "Double hardflip" => "2× hard",
        "Nightmare flip" => "Nightmare", "Flip to 50-50" => "Flip 50-50",
        "Shove-it slide" => "Shove slide", "Revert 50-50" => "Revert 50",
        "Event Horizon" => "Horizon",
        var name when name.Length>11 && name.EndsWith(" grind") => name[..^6],
        var name => name
    };

    public static void Glyph(Control canvas, Vector2 center, ModuleInstance module, float scale, bool lit = false)
    {
        var type = module.ModuleType;
        var icon = Icon(SlotIcon(type));
        var size = icon.GetSize();
        Span<Color> colors = stackalloc Color[Minerals.Length];
        int count = IconColors(module,colors);
        canvas.DrawSetTransform(center, 0, Vector2.One * scale);
        for (int i=0;i<count;i++)
        {
            // Sample adjoining slices of the original artwork, including its shading and alpha.
            float left = 28f*i/count-14, right = 28f*(i+1)/count-14;
            var source = new Rect2(size.X*i/count,0,size.X/count,size.Y);
            var tint = lit ? colors[i].Lightened(.18f) : colors[i];
            canvas.DrawTextureRectRegion(icon,new(left,-14,right-left,28),source,tint,clipUV:false);
            TechniqueLines(canvas,type,module.Trick?.Variant ?? 0,tint,left,right);
        }
        canvas.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    private static void TechniqueLines(Control canvas, ModuleType type, int variant, Color tint, float left, float right)
    {
        // Clip the board and motion marks to the same band as the underlying symbol.
        void Line(float x, float y, float x2, float y2, float width = 2)
        {
            if (Mathf.IsZeroApprox(x2-x))
            {
                float a = Mathf.Max(left,x-width/2), b = Mathf.Min(right,x+width/2);
                if (b > a) canvas.DrawLine(new((a+b)/2,y),new((a+b)/2,y2),tint,b-a,true);
                return;
            }
            float start = Mathf.Max(x,left), end = Mathf.Min(x2,right);
            if (end <= start) return;
            float slope = (y2-y)/(x2-x);
            canvas.DrawLine(new(start,y+(start-x)*slope),new(end,y+(end-x)*slope),tint,width,true);
        }
        switch (type)
        {
            case ModuleType.Grind:
                var rail = TrickModule.Technique(type,variant).Grind;
                float slope = Mathf.Clamp(rail.Pitch*20,-5,5);
                float span = 7+5*Mathf.Abs(Mathf.Cos(rail.Yaw));
                Line(-span,7+slope,span,7-slope,3);
                if (rail.Roll>0) Line(-span,11+slope,span,11-slope);
                break;
            case ModuleType.Flip:
                var flip = TrickModule.Technique(type,variant);
                float angle = flip.Z!=0 ? Mathf.Pi*.5f : flip.X==0 ? 0 : -.58f*Mathf.Sign(flip.X);
                var axis = Vector2.FromAngle(angle)*6;
                for (int i=1;i<Mathf.Abs(flip.X)/2;i++)
                    Line(-axis.X,-axis.Y-3*i,axis.X,axis.Y-3*i);
                Line(-axis.X,-axis.Y,axis.X,axis.Y,3);
                if (flip.Y!=0) Line(-6,flip.Y*2,6,-flip.Y*2);
                break;
            case ModuleType.Grab:
                var grab = TrickModule.Technique(type,variant);
                float tilt = Mathf.Clamp(grab.Tilt*.13f,-4,4);
                Line(-10,10+tilt,10,10-tilt);
                void Mark(float x)
                {
                    float y = 10-tilt*x/18;
                    Line(x*.55f,y-3,x*.55f,y+2,3);
                }
                Mark(grab.Grip.X);
                if (grab.Grip.OtherX is float x) Mark(x);
                break;
        }
    }

    public static void Crystal(Control canvas, Vector2 center, MineralType mineral) =>
        Symbol(canvas,mineral.ToString(),center,27);
}
