using System;
using System.Linq;
using System.Collections.Generic;
using Godot;

public sealed record GearItem(string Id, ModuleType Type, ModuleRarity Rarity, string Name, RolledModuleProperty[] Rolls)
{
    public TrickModule Trick { get; set; }
    public int Received { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public PassiveRoll? OllieBonus { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public RiderGear? Gear { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public ComboSynergy? Synergy { get; init; }

    public ModuleInstance Build()
    {
        var module = new ModuleInstance(Id, Type, Rarity, Rolls, Name)
            { Trick = Trick, Synergy = Synergy, Gear = Gear, OllieBonus = OllieBonus };
        ModuleCategoryResolver.UpdateCategory(module);
        return module;
    }

    public static GearItem Roll(ModuleType type, Random? rng = null)
    {
        if (RiderGear.Supports(type))
        {
            rng ??= Random.Shared;
            return RiderGear.Roll(type, (MineralType)rng.Next(6), Campaign.Quality(100,rng), 1, rng);
        }
        if (type == ModuleType.Ultimate) return TrickModule.Drop(type, 1, rng ?? Random.Shared);
        var chance = rng?.NextSingle() ?? GD.Randf();
        var rarity = chance < 0.4f ? ModuleRarity.Uncommon : chance < 0.85f ? ModuleRarity.Rare : ModuleRarity.Epic;
        var pool = ModulePropertyCatalog.GetDefinitions(type).ToList();
        // Guarantee an attack, then a different role. Rare and Epic cover all three.
        var rolls = new RolledModuleProperty[(int)rarity + 1];
        var second = (rng?.NextSingle() ?? GD.Randf()) < 0.5f ? ModuleVariantType.Defensive : ModuleVariantType.Utility;
        for (int i = 0; i < rolls.Length; i++)
        {
            var choices = i switch
            {
                0 => pool.Where(p => p.Variant == ModuleVariantType.Offensive).ToList(),
                1 => pool.Where(p => p.Variant == second).ToList(),
                2 => pool.Where(p => p.Variant != second && p.Variant != ModuleVariantType.Offensive).ToList(),
                _ => pool
            };
            var chosen = choices[rng?.Next(choices.Count) ?? GD.RandRange(0, choices.Count - 1)];
            pool.Remove(chosen);
            var power = (rng == null ? (float)GD.RandRange(0.55, 1.25) : .55f + rng.NextSingle() * .7f) + 0.1f * (int)rarity;
            rolls[i] = new RolledModuleProperty(chosen.Id, Mathf.Snapped(power, 0.01f));
        }
        var prefix = ModulePropertyCatalog.GetDefinition(rolls[0].PropertyId).Mineral;
        return new GearItem(Guid.NewGuid().ToString("N"), type, rarity, $"{prefix} {type}", rolls)
            { OllieBonus = type == ModuleType.Ollie ? PassiveCatalog.RollOllie(rng ?? Random.Shared) : null };
    }

    public static string Describe(ModuleInstance module, Func<PassiveRoll,decimal,string>? formatBonus = null)
    {
        string Bonus(PassiveRoll roll, decimal value) =>
            formatBonus?.Invoke(roll,value) ?? roll.Describe(value);
        string synergy = module.Synergy is { } line ? $"\nSynergy · {line.Describe(module.Trick)}" : "";
        if (module.Gear is { } gear)
            return $"{module.DisplayName} · Lv {gear.Level} · {module.Rarity}{synergy}\n" +
                string.Join("\n", gear.Passives.Select(p => Bonus(p,gear.Scaled(p))));
        if (module.Trick is { } trick)
        {
            var type = module.ModuleType;
            var form = trick.Technique(type);
            var motion = trick.MotionLabel(type);
            string special = type == ModuleType.Ultimate ? (trick.Variant == 0 ? " · Immune" : " · 2× passives") : "";
            string grade = module.IsPracticeSample ? "Practice" : $"Lv {trick.Level} · {module.Rarity}";
            return $"{form.Name} · {grade}{special}{synergy}\n" + (motion.Length == 0 ? "" : motion+"\n") +
                $"{trick.Rating(type):0} power   {trick.Duration(type):0.00}s" +
                string.Concat(Enum.GetValues<TrickTrigger>().Select(slot =>
                    $"\n{slot}: " + (trick.Slots.TryGetValue(slot,out var part) ? $"{part.Active.Name} · {part.LevelLabel}" : "Empty")));
        }
        var effects = ModuleEffectResolver.ResolveModule(module);
        var lines = new List<string>();
        if (module.OllieBonus is { } jump) lines.Add(Bonus(jump,jump.Value));
        if (effects.LandingDamage > 0) lines.Add($"Landing burst: {Mathf.RoundToInt(effects.LandingDamage)} damage");
        if (effects.LandingArmorSeconds > 0) lines.Add($"Landing armor: {effects.LandingArmorSeconds:0.00}s");
        if (effects.LaunchHeightBonus > 0) lines.Add($"Launch: +{RideUnits.Speed(effects.LaunchHeightBonus)}");
        if (effects.BurstTakeoffSpeedBonus > 0) lines.Add($"Takeoff: +{RideUnits.Speed(effects.BurstTakeoffSpeedBonus)}");
        if (effects.GrindContactDamage > 0) lines.Add($"Rail strike: {Mathf.RoundToInt(effects.GrindContactDamage)} damage");
        if (effects.RailEntryArmorSeconds > 0) lines.Add($"Rail armor: {effects.RailEntryArmorSeconds:0.00}s");
        if (effects.RailSpeedBonus > 0) lines.Add($"Rail entry: +{RideUnits.Speed(effects.RailSpeedBonus)}");
        if (effects.BalanceDifficultyRate < 1) lines.Add($"Balance ramp: {effects.BalanceDifficultyRate:0%}");
        if (effects.FlipDamage > 0) lines.Add($"Flip strike: {Mathf.RoundToInt(effects.FlipDamage)} damage");
        if (effects.FlipGuardSeconds > 0) lines.Add($"Flip armor: {effects.FlipGuardSeconds:0.00}s");
        if (effects.FlipSpeedBonus > 0) lines.Add($"After flip: +{RideUnits.Speed(effects.FlipSpeedBonus)}");
        if (effects.GrabReleaseDamage > 0) lines.Add($"Grab burst: {Mathf.RoundToInt(effects.GrabReleaseDamage)} damage");
        if (effects.GrabShield > 0) lines.Add($"Grab armor: {Mathf.RoundToInt(effects.GrabShield)}");
        if (effects.HangTimeGravityMultiplier < 1) lines.Add($"Grab gravity: {effects.HangTimeGravityMultiplier:0%}");
        foreach (var roll in module.Properties.DistinctBy(p => p.PropertyId))
        {
            var def = ModulePropertyCatalog.GetDefinition(roll.PropertyId);
            if (def.Effect is TrickEffect.LandingShockwave or TrickEffect.HeatShieldLanding or TrickEffect.LaunchHeight
                or TrickEffect.BurstTakeoff or TrickEffect.SparkTrail or TrickEffect.ArmorOnRailEntry or TrickEffect.RailSpeed
                or TrickEffect.MagLockStability or TrickEffect.FlipImpact or TrickEffect.EmberGuardFrame or TrickEffect.SpeedLoop
                or TrickEffect.AcidVentRelease or TrickEffect.ShieldHold or TrickEffect.HangTime) continue;
            lines.Add($"{def.DisplayName}: {effects[def.Effect]:0%}");
        }
        return $"{module.DisplayName}  /  {module.Rarity}{synergy}\n" + string.Join("\n", lines);
    }

    public static string Details(ModuleInstance module) => (module.Trick == null ? "" :
        string.Join("\n", module.Trick.Slots.Select(s => $"{s.Key}: {s.Value.Active.Describe(s.Key)}")) + "\n") +
        IntrinsicDetails(module);

    public static string IntrinsicDetails(ModuleInstance module) =>
        string.Join("\n", module.Properties
        .Select(p => ModulePropertyCatalog.GetDefinition(p.PropertyId))
        .Select(d => $"{d.DisplayName} ({d.Mineral})\n{d.Description}"));
}
