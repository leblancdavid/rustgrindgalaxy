using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

public enum SubmoduleRole { Offense, Defense, Movement, Utility }
public enum TrickTrigger { OnStart, During, OnComplete }
public enum DuringMode { Continuous, Pulse, Distance, PerTarget, Reactive }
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
    internal bool TimedAttack => Role == SubmoduleRole.Offense && Mode is DuringMode.Continuous or DuringMode.Pulse;
    // Keep Shatter's chill/detonate rhythm, utility timers and reactive cooldowns independent.
    internal bool HoldPulses(ModuleType type) => type is ModuleType.Grab or ModuleType.Grind &&
        Role == SubmoduleRole.Offense && Mode == DuringMode.Pulse && Id != "shatter";
    internal float TickInterval(ModuleType type, RiderStats stats = null)
    {
        if (HoldPulses(type)) return type == ModuleType.Grab ? .30f : .40f;
        return type == ModuleType.Ultimate && TimedAttack && stats != null
            ? TickSeconds / (1 + stats["ultimate_trick_speed"]) : TickSeconds;
    }
    internal float PulseStrength(ModuleType type) => HoldPulses(type) ? .35f : .8f;
    // These effects provide coverage for the entire hold, with no magnitude to ramp.
    internal bool BuildsPower => Id is not ("purge" or "phase_skin" or "safety_net" or "threat_fade");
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

// Placement belongs to the trick. Moving this item to another trigger preserves its rolls.
public sealed record SubmoduleItem(
    string InstanceId, ModuleRarity Quality, string ActiveId, PassiveRoll[] Passives)
{
    public int Rank { get; set; }
    public int Received { get; set; }
    public IEnumerable<PassiveRoll> PassivesFor(ModuleType type) => PassiveCatalog.Fit(Passives,type);
    public decimal FittedValue(PassiveRoll roll, ModuleType type) =>
        Upgraded(roll) * (type == ModuleType.Ultimate ? TrickModule.UltimatePassive : 1);
    [JsonIgnore] public float Strength => 1 + .10f * (float)MineralWheel.EffectiveRanks(Rank);
    [JsonIgnore] public string UpgradeLabel => MineralWheel.Label(Rank);
    [JsonIgnore] public string LevelLabel => MineralWheel.TotalLabel(Rank);
    public decimal Upgraded(PassiveRoll roll) => roll.Value * (1 + .08m * MineralWheel.EffectiveRanks(Rank));
    public string Describe(ModuleType? type = null, Func<PassiveRoll,decimal,string>? formatBonus = null)
    {
        string Bonus(PassiveRoll roll)
        {
            var amount = type.HasValue ? FittedValue(roll,type.Value) : Upgraded(roll);
            return formatBonus?.Invoke(roll,amount) ?? roll.Describe(amount,loose:!type.HasValue);
        }
        return $"{Mineral} · {Quality} · {Active.Name} · {LevelLabel}\n" +
            string.Join("\n",(type.HasValue ? PassivesFor(type.Value) : Passives).Select(Bonus)) +
            (type.HasValue ? "" : "\nTrick bonuses adapt on installation.");
    }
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
    private static readonly Dictionary<string, SubmoduleActive> ActiveById = new(StringComparer.Ordinal);
    private static readonly Dictionary<(MineralType, SubmoduleRole), IReadOnlyList<SubmoduleActive>> ActivePools = new();
    internal static readonly ModuleType[] Families = [ModuleType.Flip, ModuleType.Grab, ModuleType.Grind, ModuleType.Ultimate];

    public static IReadOnlyCollection<SubmoduleActive> Actives => ActiveById.Values;
    public static IReadOnlyCollection<PassiveDefinition> Passives => PassiveCatalog.All;
    public static SubmoduleActive Active(string id) => ActiveById[id];
    public static PassiveDefinition Passive(string id) => PassiveCatalog.Get(id);
    public static IReadOnlyList<SubmoduleActive> ActivePool(MineralType mineral, SubmoduleRole role) => ActivePools[(mineral, role)];
    public static IReadOnlyList<PassiveDefinition> PassivePool(MineralType mineral) => PassiveCatalog.Pool(mineral);
    public static bool Supports(ModuleType trick) => trick is ModuleType.Flip or ModuleType.Grab or ModuleType.Grind or ModuleType.Ultimate;

    public static DamageType Element(MineralType mineral) => PassiveCatalog.Element(mineral);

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
        foreach (var mineral in Enum.GetValues<MineralType>())
        foreach (var role in Enum.GetValues<SubmoduleRole>())
        {
            var choices = Actives.Where(a => a.Mineral == mineral && a.Role == role).ToArray();
            if (choices.Length != 3) throw new InvalidOperationException($"Incomplete {mineral} {role} pool.");
            ActivePools.Add((mineral, role), Array.AsReadOnly(choices));
        }
    }

    private static readonly SubmoduleRole[] NonMovementRoles = [SubmoduleRole.Offense, SubmoduleRole.Defense, SubmoduleRole.Utility];

    public static SubmoduleItem Roll(ModuleRarity quality, Random random, bool ultimatesUnlocked = true, ModuleType? host = null,
        bool allowMovement = true)
    {
        var minerals = Enum.GetValues<MineralType>();
        var roles = allowMovement ? Enum.GetValues<SubmoduleRole>() : NonMovementRoles;
        return Roll(quality, minerals[random.Next(minerals.Length)], roles[random.Next(roles.Length)], random, ultimatesUnlocked,host);
    }

    public static SubmoduleItem Roll(ModuleRarity quality, MineralType mineral, SubmoduleRole role, Random random,
        bool ultimatesUnlocked = true, ModuleType? host = null)
    {
        var pool = ActivePool(mineral, role);
        var active = pool[random.Next(pool.Count)];
        // Loose drops keep their original roll and adapt on installation, just like extracted parts.
        var family = host ?? Families[random.Next(ultimatesUnlocked ? Families.Length : Families.Length-1)];
        var rolls = PassiveCatalog.RollPart(active,family,PassiveCount(quality),random);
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
