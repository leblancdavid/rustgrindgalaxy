using System;
using System.Collections.Generic;
using System.Linq;

// Slot, quality and optional synergy belong to the enclosing GearItem. Save
// the base rolls so validation and future level changes use the same catalog.
public sealed record RiderGear(MineralType Mineral, int Level, PassiveRoll[] Passives)
{
    public const int MaxLevel = 21;
    public const int PercentPerLevel = 2;
    public const int AttunementChance = 2;
    public static readonly IReadOnlyList<ModuleType> Slots =
        Array.AsReadOnly(new[] { ModuleType.Visor, ModuleType.Hull, ModuleType.Board });

    public static bool Supports(ModuleType slot) => slot is ModuleType.Visor or ModuleType.Hull or ModuleType.Board;
    public static SubmoduleRole Role(ModuleType slot) => slot switch
    {
        ModuleType.Visor => SubmoduleRole.Offense, ModuleType.Hull => SubmoduleRole.Defense,
        ModuleType.Board => SubmoduleRole.Movement, _ => throw new ArgumentOutOfRangeException(nameof(slot))
    };

    public decimal Scaled(PassiveRoll roll) => roll.Value * (1 + PercentPerLevel * (Level - 1) / 100m);

    public bool ValidFor(ModuleType slot, ModuleRarity quality)
    {
        if (!Supports(slot) || !Enum.IsDefined(Mineral) || !Enum.IsDefined(quality) ||
            Level is < 1 or > MaxLevel || Passives == null) return false;
        var (specific, shared) = PassiveCatalog.GearCount(quality);
        if (Passives.Length != specific + shared || Passives.Any(p => string.IsNullOrEmpty(p?.Id)) ||
            Passives.DistinctBy(p => p.Id).Count() != Passives.Length) return false;
        var pool = PassiveCatalog.GearPool(Mineral, slot).ToDictionary(p => p.Id);
        return Passives.All(p => pool.TryGetValue(p.Id, out var stat) && stat.Accepts(Mineral, p.Value)) &&
            Passives.Count(p => pool[p.Id].Slot == slot) == specific;
    }

    public static GearItem Roll(ModuleType slot, MineralType mineral, ModuleRarity quality, int level,
        Random rng, bool ultimatesUnlocked = true)
    {
        if (level is < 1 or > MaxLevel) throw new ArgumentOutOfRangeException(nameof(level));
        var rolls = PassiveCatalog.RollGear(mineral, slot, quality, rng, ultimatesUnlocked);
        return new GearItem(Guid.NewGuid().ToString("N"), slot, quality, $"{mineral} {slot}", [])
        {
            Gear = new(mineral, level, rolls),
            Synergy = rng.Next(100) < AttunementChance ? new(SynergyKind.Attunement, mineral, Family:slot) : null
        };
    }
}
