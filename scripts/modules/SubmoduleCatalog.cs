using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

public enum SubmoduleRole { Offense, Defense, Movement, Utility }
public enum TrickTrigger { OnStart, During, OnComplete }
public enum DuringMode { Continuous, Pulse, Distance, PerTarget, Reactive }
public enum BonusUnit { Percent, PercentagePoints }
internal enum AttackTarget { None, Ranged, Burst, Contact, Orbit, Trail, Ahead }

public sealed record SubmoduleActive(
    string Id, MineralType Mineral, SubmoduleRole Role, string Name,
    string OneShot, string During, DuringMode Mode,
    float IntervalSeconds = 0, float DistancePixels = 0)
{
    public string Describe(TrickTrigger trigger) => trigger switch
    {
        TrickTrigger.OnStart or TrickTrigger.OnComplete => OneShot,
        TrickTrigger.During => During,
        _ => throw new ArgumentOutOfRangeException(nameof(trigger))
    };

    internal float TickSeconds => IntervalSeconds > 0 ? IntervalSeconds : .15f;
    internal int FlipTicks(float duration) => Math.Max(1,(int)MathF.Ceiling(duration / TickSeconds - .0001f));
    internal float AimScale => Id == "prism_beam" ? 1.2f : 1;
    internal float BurstScale => Id == "frost_nova" ? 1.25f : 1;

    // The same part can aim at a distant enemy on release and stay near the
    // rider while held. Use its actual socket in combat and in the inventory.
    internal AttackTarget Target(bool during) => Id switch
    {
        "blast_furnace" or "frost_nova" or "shatter" => AttackTarget.Burst,
        "void_rupture" => during ? AttackTarget.Contact : AttackTarget.Burst,
        "static_discharge" => AttackTarget.Contact,
        "halo_blades" when during => AttackTarget.Orbit,
        "caustic_wake" => AttackTarget.Trail,
        "gravity_well" when during => AttackTarget.Ahead,
        _ => Role == SubmoduleRole.Offense ? AttackTarget.Ranged : AttackTarget.None
    };
}

// Values are signed percentages or percentage points, e.g. -10 means a 10% reduction.
public sealed record SubmodulePassive(
    string Id, MineralType Mineral, SubmoduleRole Role, string Stat,
    decimal Minimum, decimal Maximum, decimal Step, BonusUnit Unit,
    DamageType DamageFilter = DamageType.None)
{
    public decimal RollValue(Random random)
    {
        int count = (int)((Maximum - Minimum) / Step) + 1;
        return Minimum + random.Next(count) * Step;
    }
}

public sealed record PassiveRoll(string Id, decimal Value);

// Placement belongs to the trick. Moving this item to another trigger preserves its rolls.
public sealed record SubmoduleItem(
    string InstanceId, ModuleRarity Quality, string ActiveId, PassiveRoll[] Passives)
{
    public int Rank { get; set; }
    [JsonIgnore] public float Strength => 1 + .10f * (float)MineralWheel.EffectiveRanks(Rank);
    [JsonIgnore] public string UpgradeLabel => MineralWheel.Label(Rank);
    public decimal Upgraded(PassiveRoll roll) => roll.Value * (1 + .08m * MineralWheel.EffectiveRanks(Rank));
    public string Describe() => $"{Mineral} · {Quality} · {Active.Name} · {UpgradeLabel}\n" +
        string.Join("\n", Passives.Select(p => $"{SubmoduleCatalog.Passive(p.Id).Stat}: {Upgraded(p):+0.##;-0.##;0}" +
            (SubmoduleCatalog.Passive(p.Id).Unit == BonusUnit.Percent ? "%" : " pp")));
    [JsonIgnore] public SubmoduleActive Active => SubmoduleCatalog.Active(ActiveId);
    [JsonIgnore] public MineralType Mineral => Active.Mineral;
}

public static partial class SubmoduleCatalog
{
    public const float DefaultPulseSeconds = 0.75f;
    public const float DefaultBuffSeconds = 1.5f;
    public const float TargetRange = 345;
    public const float NearbyRange = 80;
    public const float LanceDamage = 2.5f;
    internal const float UltimateReach = 1.8f, OrbitRadius = 46, WakeRadius = 40, WellRadius = 72, WellOffset = 45;
    internal const float ContactRange = 30, DischargeRange = 32;
    internal const float MortarFlight = .25f, MortarLifetime = .55f;
    private const decimal GenericDamageMin = 3, GenericDamageMax = 6, MineralScale = 1.5m;
    private static readonly Dictionary<string, SubmoduleActive> ActiveById = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, SubmodulePassive> PassiveById = new(StringComparer.Ordinal);
    private static readonly Dictionary<(MineralType, SubmoduleRole), IReadOnlyList<SubmoduleActive>> ActivePools = new();
    private static readonly Dictionary<MineralType, IReadOnlyList<SubmodulePassive>> PassivePools = new();

    public static IReadOnlyCollection<SubmoduleActive> Actives => ActiveById.Values;
    public static IReadOnlyCollection<SubmodulePassive> Passives => PassiveById.Values;
    public static SubmoduleActive Active(string id) => ActiveById[id];
    public static SubmodulePassive Passive(string id) => PassiveById[id];
    public static IReadOnlyList<SubmoduleActive> ActivePool(MineralType mineral, SubmoduleRole role) => ActivePools[(mineral, role)];
    public static IReadOnlyList<SubmodulePassive> PassivePool(MineralType mineral) => PassivePools[mineral];
    public static bool Supports(ModuleType trick) => trick is ModuleType.Flip or ModuleType.Grab or ModuleType.Grind or ModuleType.Ultimate;

    public static DamageType Element(MineralType mineral) => mineral switch
    {
        MineralType.Cinder => DamageType.Fire,
        MineralType.Verdant => DamageType.Acid,
        MineralType.Azure => DamageType.Cold,
        MineralType.Solar => DamageType.Shock,
        MineralType.Lumen => DamageType.Radiant,
        MineralType.Umbra => DamageType.Void,
        _ => throw new ArgumentOutOfRangeException(nameof(mineral))
    };

    public static int PassiveCount(ModuleRarity quality) => quality switch
    {
        ModuleRarity.Common or ModuleRarity.Uncommon => 1,
        ModuleRarity.Rare or ModuleRarity.Epic => 2,
        ModuleRarity.Legendary or ModuleRarity.Unique => 3,
        _ => throw new ArgumentOutOfRangeException(nameof(quality))
    };

    static SubmoduleCatalog()
    {
        DefineActives();
        DefinePassives();
        foreach (var mineral in Enum.GetValues<MineralType>())
        {
            var stats = Passives.Where(p => p.Mineral == mineral).ToArray();
            PassivePools.Add(mineral, Array.AsReadOnly(stats));
            if (stats.Count(p => p.DamageFilter == Element(mineral)) != 1)
                throw new InvalidOperationException($"Expected one {mineral} damage bonus.");
            foreach (var role in Enum.GetValues<SubmoduleRole>())
            {
                var choices = Actives.Where(a => a.Mineral == mineral && a.Role == role).ToArray();
                if (choices.Length != 3 || stats.Count(p => p.Role == role) != 3)
                    throw new InvalidOperationException($"Incomplete {mineral} {role} pool.");
                ActivePools.Add((mineral, role), Array.AsReadOnly(choices));
            }
        }
    }

    public static SubmoduleItem Roll(ModuleRarity quality, Random random)
    {
        var minerals = Enum.GetValues<MineralType>();
        var roles = Enum.GetValues<SubmoduleRole>();
        return Roll(quality, minerals[random.Next(minerals.Length)], roles[random.Next(roles.Length)], random);
    }

    public static SubmoduleItem Roll(ModuleRarity quality, MineralType mineral, SubmoduleRole role, Random random)
    {
        var pool = ActivePool(mineral, role);
        var active = pool[random.Next(pool.Count)];
        var available = PassivePool(mineral).ToList();
        var rolls = new PassiveRoll[PassiveCount(quality)];
        for (int i = 0; i < rolls.Length; i++)
        {
            int index = random.Next(available.Count);
            var stat = available[index];
            available.RemoveAt(index);
            rolls[i] = new PassiveRoll(stat.Id, stat.RollValue(random));
        }
        return new SubmoduleItem(Guid.NewGuid().ToString("N"), quality, active.Id, rolls);
    }

    // Apply separately to each damage component. Conditional bonuses need combat context.
    public static decimal BaseDamageMultiplier(IEnumerable<PassiveRoll> installed, DamageType component)
    {
        decimal percent = 0;
        foreach (var roll in installed)
        {
            var stat = Passive(roll.Id);
            if (stat.Id == "all_damage" || (component != DamageType.None && stat.DamageFilter == component))
                percent += roll.Value;
        }
        return 1 + percent / 100;
    }
}
