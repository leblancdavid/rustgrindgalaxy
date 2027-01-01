using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// Shared visual language for the action bar and inventory.
internal static partial class EquipmentArt
{
    public const int UltimateSlot = 2 + PlayerLoadout.TrickCount;
    public const int FirstGearSlot = UltimateSlot + 1;
    public static int GearIndex(ModuleType slot) => FirstGearSlot + (int)slot - (int)ModuleType.Visor;
    public static string SlotLabel(int i) => i < FirstGearSlot ? Keys[i] : RiderGear.Slots[i-FirstGearSlot].ToString();
    internal static int ModuleSlot(ModuleInstance item, int airSlot) => item?.ModuleType switch
    {
        ModuleType.Ollie => 0, ModuleType.Grind => 1, ModuleType.Ultimate => UltimateSlot,
        ModuleType.Visor or ModuleType.Hull or ModuleType.Board => GearIndex(item.ModuleType),
        ModuleType.Flip or ModuleType.Grab => airSlot,
        _ => -1
    };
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

    private static Texture2D RenderIcon(string name,string artwork)
    {
        using var image = new Image();
        string svg = $"""
            <svg xmlns="http://www.w3.org/2000/svg" width="128" height="128" viewBox="0 0 64 64">
              {artwork}
            </svg>
            """;
        if (image.LoadSvgFromString(svg) != Error.Ok) throw new InvalidOperationException(name);
        image.GenerateMipmaps();
        return ImageTexture.CreateFromImage(image);
    }

    public static void Symbol(CanvasItem canvas, string name, Vector2 center, int size = 20, Color? tint = null) =>
        canvas.DrawTextureRect(Icon(name),new Rect2(center-Vector2.One*(size*.5f),size,size),false,tint);

    // BBCode uses the imported texture, while drawn icons use a mipmapped
    // copy. Keep the original alive as the inspector replaces its text.
    private static string InlinePath(string name)
    {
        string key = "Inline:" + name;
        if (!Icons.TryGetValue(key,out var icon))
            Icons[key] = icon = GD.Load<Texture2D>($"res://assets/ui/icons/{name}.svg");
        return icon.ResourcePath;
    }

    public static string Inline(string name, int size = 18) =>
        $"[img={size}x{size}]{InlinePath(name)}[/img]";

    public static void AddChoice(OptionButton field, Texture2D icon, string text)
    {
        const int size = 23;
        if (field.ItemCount == 0)
        {
            field.ExpandIcon = true;
            field.AddThemeConstantOverride("icon_max_width",size);
        }
        field.AddIconItem(icon,text);
        field.GetPopup().SetItemIconMaxWidth(field.ItemCount-1,size);
    }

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

    public static Color QualityColor(ModuleRarity quality) => quality switch
    {
        ModuleRarity.Common => Colors.White,
        ModuleRarity.Uncommon => new("60ec85"),
        ModuleRarity.Rare => new("60adff"),
        ModuleRarity.Epic => new("cc8aff"),
        ModuleRarity.Legendary => new("ff8a3c"),
        ModuleRarity.Unique => new("ffda38"),
        _ => throw new ArgumentOutOfRangeException(nameof(quality))
    };

    // A chip's rank counts all upgrades, even when a new mineral tier starts.
    // Jump modules have no individual level; their diamond carries only color.
    public readonly record struct LevelBadge(ModuleRarity Quality, int? Level = null, bool Chromatic = false)
    {
        public LevelBadge(ModuleInstance item) : this(item.Rarity,item.Level > 0 ? item.Level : null) { }
        public LevelBadge(SubmoduleItem part) : this(part.Quality,part.Rank,MineralWheel.Tier(part.Rank) == MineralTier.Chromatic) { }

        public int Width => Chromatic ? 24 : Level switch { null => 16, < 10 => 22, < 100 => 26, _ => 32 };
        public string Text => Chromatic ? "★" : Level > 99 ? "99+" : Level.ToString();

        public void Draw(Control canvas, Vector2 center)
        {
            int height = Level.HasValue ? 22 : 16;
            center = center.Round();
            var rect = new Rect2(center.X-Width/2,center.Y-height/2,Width,height);
            canvas.DrawTextureRect(Icon("Quality"),rect,false,QualityColor(Quality));
            if (Level is not int value) return;
            int size = Chromatic ? 15 : value < 10 ? 13 : value < 100 ? 11 : 10;
            canvas.DrawString(GameUi.Display,new(rect.Position.X,center.Y+(Chromatic ? 5 : 4)),Text,
                HorizontalAlignment.Center,Width,size,GameUi.Ink);
        }
    }

    // Use the same strip in rich descriptions and numeric table cells.
    internal readonly struct RollBadge
    {
        private const int Width = 25, Height = 12, Scale = 4;
        private readonly int Bars;
        internal readonly string Hint;
        private int Top => (Bars-1)*Height*Scale;

        internal RollBadge(PassiveRoll roll)
        {
            var stat = PassiveCatalog.Get(roll.Id);
            Bars = roll.Grade;
            string Amount(decimal value) => $"{value*stat.BonusSign:0.###}{Unit(stat)}";
            Hint = $"Base roll: {Amount(roll.Value)}   ·   Low: {Amount(stat.Weakest)}   ·   Best: {Amount(stat.Strongest)}";
        }

        internal string Inline(string line) =>
            $"[hint={Hint}][img width={Width} height={Height} region=0,{Top},{Width*Scale},{Height*Scale} alt=\"Roll {Bars} of 5\"]" +
            $"{InlinePath("PassiveRoll")}[/img]  {line}[/hint]";

        internal void Attach(Label cell)
        {
            cell.MouseFilter = Control.MouseFilterEnum.Pass;
            cell.AccessibilityDescription = cell.TooltipText = Hint;
            cell.AddThemeStyleboxOverride("normal",new StyleBoxEmpty { ContentMarginLeft = Width+5 });
            var region = new Rect2(0,Top,Width*Scale,Height*Scale);
            cell.Draw += () => cell.DrawTextureRectRegion(Icon("PassiveRoll"),
                new(0,Mathf.Floor((cell.Size.Y-Height)/2),Width,Height),region);
        }
    }

    public static string LevelLabel(ModuleInstance item) =>
        item.IsPracticeSample ? "Practice" :
        item.Trick != null ? $"{item.Rarity}   ·   Module level {item.Trick.Level}" :
        item.Level > 0 ? $"{item.Rarity}   ·   Level {item.Level}" : item.Rarity.ToString();

    public static string Trigger(TrickTrigger slot) => slot switch
    {
        TrickTrigger.OnStart => "Start", TrickTrigger.During => "During", _ => "Complete"
    };

    // The lit segment shows where in a trick this chip fires.
    public static void DrawTrigger(CanvasItem canvas,Vector2 start,TrickTrigger slot,Color tint)
    {
        for (int i=0;i<3;i++)
            GameUi.Slab(canvas,new(start+Vector2.Right*(i*6),6,9),i==(int)slot ? tint : new Color(tint,.28f),2);
    }

    public static string When(ModuleType type,TrickTrigger slot) => (type,slot) switch
    {
        (ModuleType.Grind,TrickTrigger.OnStart) => "When you catch the rail",
        (ModuleType.Grind,TrickTrigger.During) => "While grinding",
        (ModuleType.Grind,_) => "On exit after the minimum grind time",
        (ModuleType.Grab,TrickTrigger.During) => "At full grip, even on a tap",
        (ModuleType.Grab,TrickTrigger.OnComplete) => "After the full grip and release",
        (ModuleType.Ultimate,TrickTrigger.OnStart) => "When you activate the Ultimate",
        (ModuleType.Ultimate,TrickTrigger.During) => "While the Ultimate is active",
        (ModuleType.Ultimate,_) => "When the Ultimate ends",
        (_,TrickTrigger.OnStart) => "When you start the trick",
        (_,TrickTrigger.During) => "While the board rotates",
        _ => "When you finish the trick"
    };

    public static string Unit(PassiveDefinition stat) => stat.Unit == BonusUnit.Percent ? "%" : " pp";

    // The cue recommends a longer hold when it can add value. Every tap grips.
    internal static bool TapGrab(ModuleInstance item) => item.ModuleType == ModuleType.Grab &&
        item.Trick is { } trick && !trick.Slots.ContainsKey(TrickTrigger.During) &&
        item.Synergy?.Kind != SynergyKind.HoldFast && item.Properties.Count == 0;

    internal static string GrabTiming(ModuleInstance item, RiderStats stats)
    {
        var phases = TrickModule.GrabPhases(item.Trick.Duration(ModuleType.Grab,stats.TrickSpeed(ModuleType.Grab)));
        return $"Reach {phases.Reach:0.00}s · Grip {phases.Grip:0.00}s · Release {phases.Release:0.00}s";
    }

    internal static string AttackTiming(SubmoduleActive active, ModuleType type, float duration, RiderStats stats = null)
    {
        if (active.Role != SubmoduleRole.Offense) return "";
        if (active.Mode == DuringMode.PerTarget) return "Once per enemy on contact";
        if (active.Mode == DuringMode.Distance) return $"Every {RideUnits.Distance(active.DistancePixels)} of travel";
        if (type == ModuleType.Flip)
        {
            int count = active.FlipTicks(duration);
            return count == 1 ? "One pulse at the start of the flip" : $"{count} pulses · {active.TickSeconds:0.##}s apart";
        }
        string start = type switch
        {
            ModuleType.Grab => "At grip, then every ",
            ModuleType.Grind => "On rail entry, then every ",
            _ => "Every "
        };
        return start + $"{active.TickInterval(type,stats):0.###}s" +
            (active.HoldPulses(type) ? $" · {active.PulseStrength(type):0%} per pulse before buildup" : "");
    }

    internal static string HoldTiming(SubmoduleActive active, ModuleType type, RiderStats stats)
    {
        if (!active.BuildsPower || type is not (ModuleType.Grab or ModuleType.Grind)) return "";
        string buildup = type switch
        {
            ModuleType.Grab when stats == null => "Build to ×2 in 1s of grip before bonuses.",
            ModuleType.Grab => $"Build to ×2 in {stats.GripBuildSeconds:0.##}s of grip.",
            _ => $"Build to ×{1+PlayerController.GrindMaxBonus:0.##} over {PlayerController.GrindBuildSeconds:0.#}s moving in green. Amber holds, red drains."
        };
        return buildup + (active.Id switch
        {
            "spore_bloom" => " Repeated hits build spread damage up to one full dose.",
            "judgment_mark" => " Repeat marks build up to one full detonation.",
            _ => ""
        });
    }

    internal static string AttackRange(SubmoduleActive active, TrickTrigger slot, ModuleType type, RiderStats stats)
    {
        bool during = slot == TrickTrigger.During;
        float reach = type == ModuleType.Ultimate ? SubmoduleCatalog.UltimateReach : 1;
        string range = active.Target(during) switch
        {
            AttackTarget.Ranged => $"Ranged · {RideUnits.Distance(stats.TargetRange*active.AimScale)}",
            AttackTarget.Burst => $"Burst · {RideUnits.Distance(stats.BurstRadius(reach*active.BurstScale))} radius",
            AttackTarget.Contact => $"Contact · {RideUnits.Distance(during ? SubmoduleCatalog.ContactRange : SubmoduleCatalog.DischargeRange)}",
            AttackTarget.Orbit => $"Orbit · {RideUnits.Distance(SubmoduleCatalog.OrbitRadius*reach)} radius",
            AttackTarget.Trail => $"Trail · {RideUnits.Distance(2*SubmoduleCatalog.WakeRadius*reach)} wide",
            AttackTarget.Ahead => $"{RideUnits.Distance(SubmoduleCatalog.WellOffset)} ahead · {RideUnits.Distance(SubmoduleCatalog.WellRadius*reach)} radius",
            _ => ""
        };
        if (range == "") return "";
        if (during && type == ModuleType.Grab) range = "Grip · " + range;
        return range + (active.Id switch
        {
            "shatter" => " · Chill first",
            "judgment_mark" => " · Next hit detonates",
            _ => ""
        });
    }

    public static string SocketSummary(ModuleInstance item)
    {
        string motion = item.Trick.MotionLabel(item.ModuleType);
        return (motion.Length == 0 ? "" : motion+"\n") +
            (item.Synergy == null ? "" : $"Synergy · {item.Synergy.Describe(item.Trick)}\n") +
            string.Join("\n",Enum.GetValues<TrickTrigger>().Select(slot => $"{Trigger(slot)}   " +
                (item.Trick.Slots.TryGetValue(slot,out var part) ? $"{part.Mineral} · {part.Active.Name} · {part.LevelLabel}" : "Empty")));
    }

    public static void SynergyMark(Control canvas, Vector2 center)
    {
        canvas.DrawCircle(center+Vector2.Left*2.5f,3.2f,GameUi.Amber,false,1.8f,true);
        canvas.DrawCircle(center+Vector2.Right*2.5f,3.2f,GameUi.Amber,false,1.8f,true);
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

    // Use the full technique name when it fits the bag. Longer names share
    // the equipped slot and ride bar abbreviations. The inspector always has room.
    internal static string BagName(ModuleInstance module)
    {
        if (module.Trick == null) return "";
        string name = Name(module);
        return GameUi.Body.GetStringSize(name,fontSize:11).X <= 53 ? name : SlotName(module);
    }

    internal static string SlotName(ModuleInstance module) => Name(module) switch
    {
        "Double heelflip" => "2× heel", "Triple heelflip" => "3× heel", "Triple kickflip" => "3× kick",
        "Frontside shove-it" => "FS shove", "Frontside 360 shove" => "FS 360",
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

    public static string ItemKind(ModuleInstance item) => item switch
    {
        null => "Submodule",
        { Gear: not null } => "Rider gear",
        { ModuleType: ModuleType.Ollie } => "Jump module",
        _ => "Trick module"
    };

    // The empty gear slots retain the outline of the wearable without its paint.
    public static void GearGlyph(Control canvas, Vector2 center, ModuleType type, int size, Color? paint)
    {
        string name = SlotIcon(type);
        Symbol(canvas,name,center,size,paint.HasValue ? Colors.White : new Color(GameUi.Muted,.56f));
        if (paint.HasValue) Symbol(canvas,name+"Paint",center,size,paint);
    }

    public static void Glyph(Control canvas, Vector2 center, ModuleInstance module, int pixels, bool lit = false)
    {
        var type = module.ModuleType;
        if (module.Gear is { } gear)
        {
            GearGlyph(canvas,center,type,pixels,Mineral(gear.Mineral));
            return;
        }
        var icon = module.Trick != null ? TechniqueIcon(type,module.Trick.Variant) : Icon(SlotIcon(type));
        var size = icon.GetSize();
        Span<Color> colors = stackalloc Color[Minerals.Length];
        int count = IconColors(module,colors);
        var corner = center - Vector2.One*(pixels*.5f);
        float width = (float)pixels/count;
        for (int i=0;i<count;i++)
        {
            // Sample adjoining slices of the original artwork, including its shading and alpha.
            var source = new Rect2(size.X*i/count,0,size.X/count,size.Y);
            var tint = lit ? colors[i].Lightened(.18f) : colors[i];
            canvas.DrawTextureRectRegion(icon,new(corner.X+i*width,corner.Y,width,pixels),source,tint,clipUV:false);
        }
    }
}
