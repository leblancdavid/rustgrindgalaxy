using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

public sealed partial class TrickModule
{
    public int Level { get; set; } = 1;
    public int Variant { get; set; }
    public int Tune { get; set; }
    public Dictionary<TrickTrigger, SubmoduleItem> Slots { get; set; } = new();

    internal TrickTrigger? MovementSlot
    {
        get
        {
            foreach (var (slot, part) in Slots)
                if (part.Active.Role == SubmoduleRole.Movement) return slot;
            return null;
        }
    }

    internal bool HasAttack(bool ranged)
    {
        foreach (var (slot,part) in Slots)
        {
            var target = part.Active.Target(slot == TrickTrigger.During);
            if (target != AttackTarget.None && (target == AttackTarget.Ranged) == ranged) return true;
        }
        return false;
    }

    public sealed record Form(string Name, float Seconds, float Difficulty,
        int X = 0, int Y = 0, int Z = 0, float Tilt = 0)
    {
        internal FlipPose Flip { get; init; }
        internal GripPose Grip { get; init; }
        internal GrindPose Grind { get; init; }
    }
    public const float UltimatePower = 3f;
    public const decimal UltimatePassive = 2m;
    private static readonly Form[] Ultimates =
    {
        new("Overclock", 4, 1), new("Supernova", 3, 1.25f), new("Event Horizon", 5, 1)
    };
    public static GearItem StarterUltimate(bool fullKit = false)
    {
        var trick = new TrickModule();
        void Put(TrickTrigger trigger, string active, string stat, decimal roll) =>
            trick.Slots[trigger] = new($"starter-Ultimate-{trigger}", ModuleRarity.Common, active, new[] { new PassiveRoll(stat, roll) });
        Put(TrickTrigger.OnStart, "blast_furnace", "explosion_radius", 10);
        // Orbiting blades have a fixed radius. Keep the ranged setup for the full-kit tests.
        if (fullKit) Put(TrickTrigger.During, "halo_blades", "target_range", 10);
        else Put(TrickTrigger.During, "halo_blades", "ultimate_charge", 5);
        Put(TrickTrigger.OnComplete, "frost_nova", "chill_duration", 10);
        return new("starter-Ultimate", ModuleType.Ultimate, ModuleRarity.Legendary, "Overclock",
            Array.Empty<RolledModuleProperty>()) { Trick = trick };
    }
    private static Form[] Forms(ModuleType type) => type switch
    {
        ModuleType.Flip => Flips, ModuleType.Grab => Grabs, ModuleType.Grind => Grinds,
        ModuleType.Ultimate => Ultimates,
        _ => throw new ArgumentOutOfRangeException(nameof(type))
    };
    public Form Technique(ModuleType type) => Forms(type)[Variant];
    internal static int Count(ModuleType type) => Forms(type).Length;
    internal static Form Technique(ModuleType type,int variant) => Forms(type)[variant];
    private static float PowerAt(int level) => 100 + 10f * (level - 1);
    [JsonIgnore] public float BasePower => PowerAt(Level);
    public float Rating(ModuleType type, int? tune = null, int? level = null)
    {
        var form = Technique(type);
        return PowerAt(level ?? Level) * form.Difficulty * form.Seconds / Forms(type)[0].Seconds * (1 + .15f * (tune ?? Tune))
            * (type == ModuleType.Ultimate ? UltimatePower : 1);
    }
    public float Duration(ModuleType type, float speed = 0, int? tune = null)
        => Technique(type).Seconds * (1 + .15f * (tune ?? Tune)) / (type == ModuleType.Ultimate ? 1 : 1 + speed);

    // Scale all three phases together. The base Nose grab is 0.10 + 0.22 + 0.12 s.
    internal static (float Reach, float Grip, float Release) GrabPhases(float duration) =>
        (duration * 10 / 44, duration * .5f, duration * 12 / 44);

    public static TrickModule RollTechnique(ModuleType type, int level, Random rng) =>
        new() { Level = level, Variant = rng.Next(Forms(type).Length) };

    public static GearItem Drop(ModuleType type, int tier, Random rng)
    {
        var trick = RollTechnique(type,Math.Max(1, tier + rng.Next(-1, 2)),rng);
        var triggers = Enum.GetValues<TrickTrigger>();
        rng.Shuffle(triggers);
        int count = rng.Next(1, 4);
        foreach (var slot in triggers.Take(count))
            trick.Slots.Add(slot, SubmoduleCatalog.Roll(Quality(rng), rng,host:type,allowMovement:trick.MovementSlot == null));
        return new GearItem(Guid.NewGuid().ToString("N"), type, (ModuleRarity)count,
            trick.Technique(type).Name, Array.Empty<RolledModuleProperty>()) { Trick = trick };
    }

    public static ModuleRarity Quality(Random rng) => rng.Next(100) switch
    {
        < 20 => ModuleRarity.Common, < 45 => ModuleRarity.Uncommon, < 73 => ModuleRarity.Rare,
        < 90 => ModuleRarity.Epic, < 98 => ModuleRarity.Legendary, _ => ModuleRarity.Unique
    };

    internal static ModuleInstance PracticeSample(ModuleType family, int index) =>
        new($"practice-{family}-{index}",family,ModuleRarity.Common,Array.Empty<RolledModuleProperty>(),
            Technique(family,index).Name) { IsPracticeSample = true, Trick = new() { Variant = index } };

    public static List<GearItem> CampaignKit()
    {
        GearItem Make(ModuleType type, TrickTrigger slot, string active, string stat, int value)
        {
            var trick = new TrickModule();
            trick.Slots[slot] = new($"basic-{type}", ModuleRarity.Common, active, new[] { new PassiveRoll(stat,value) });
            return new($"starter-{type}",type,ModuleRarity.Common,trick.Technique(type).Name,
                Array.Empty<RolledModuleProperty>()) { Trick = trick };
        }
        return new()
        {
            Make(ModuleType.Flip, TrickTrigger.OnComplete, "ice_lance", "landing_recovery", -10),
            Make(ModuleType.Grind, TrickTrigger.OnStart, "hardlight_shield", "balance_correction", 6)
        };
    }

    public static List<GearItem> Starters()
    {
        GearItem Make(ModuleType type, string start, string during, string end)
        {
            var trick = new TrickModule();
            void Put(TrickTrigger slot, string id, string stat, decimal value) =>
                trick.Slots.Add(slot, new SubmoduleItem($"starter-{type}-{slot}", ModuleRarity.Common,
                    id, new[] { new PassiveRoll(stat, value) }));
            Put(TrickTrigger.OnStart, start, type == ModuleType.Grind ? "balance_correction" : "break_radius", 9);
            if (type == ModuleType.Flip) Put(TrickTrigger.During, during, "explosion_radius", 10);
            else if (type == ModuleType.Grab) Put(TrickTrigger.During, during, "grab_trick_speed", 6);
            else Put(TrickTrigger.During, during, "grind_speed", 6);
            Put(TrickTrigger.OnComplete, end, type switch
            {
                ModuleType.Grab => "chill_duration", ModuleType.Flip => "forward_burst", _ => "boost_duration"
            }, 10);
            return new GearItem($"starter-{type}", type, ModuleRarity.Rare, trick.Technique(type).Name,
                Array.Empty<RolledModuleProperty>()) { Trick = trick };
        }
        GearItem Extra(string id, ModuleType type, int variant, params (string active, string stat, decimal value)[] effects)
        {
            var trick = new TrickModule { Variant = variant };
            foreach (var slot in Enum.GetValues<TrickTrigger>())
            {
                var (active, stat, value) = effects[(int)slot];
                trick.Slots[slot] = new($"{id}-{slot}", ModuleRarity.Common, active,
                    new[] { new PassiveRoll(stat, value) });
            }
            return new(id, type, ModuleRarity.Rare, trick.Technique(type).Name,
                Array.Empty<RolledModuleProperty>()) { Trick = trick };
        }
        return new()
        {
            Make(ModuleType.Flip, "kiln_plating", "flamethrower", "rocket_kick"),
            Make(ModuleType.Grab, "heat_screen", "mirror_coil", "frost_nova"),
            Make(ModuleType.Grind, "hardlight_shield", "static_discharge", "rail_accelerator"),
            StarterUltimate(fullKit:true),
            Extra("starter-Varial", ModuleType.Flip, 2,
                ("ice_lance", "azure_damage", 6), ("salvage_magnet", "pickup_radius", 15),
                ("chain_lightning", "solar_damage", 6)),
            Extra("starter-Tail", ModuleType.Grab, 1,
                ("entropy_tag", "invulnerability_duration", 10), ("prism_beam", "landing_tolerance", 8),
                ("acid_spit", "damage_over_time", 12))
        };
    }
}
