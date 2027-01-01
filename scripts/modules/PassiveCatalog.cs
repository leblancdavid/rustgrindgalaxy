using System;
using System.Collections.Generic;
using System.Linq;
using static MineralType;
using static SubmoduleRole;
using static BonusUnit;

public enum BonusUnit { Percent, PercentagePoints }

// Values in saves are signed percentages or percentage points. A stat keeps
// the same ID across all its minerals and every kind of equipment.
public sealed record PassiveRoll(string Id, decimal Value)
{
    // Reserve the end grades for exact minimum and maximum rolls.
    internal int Grade => PassiveCatalog.Get(Id).RollStrength(Value) switch
    {
        <= 0 => 1, <= 1m/3 => 2, < 2m/3 => 3, < 1 => 4, _ => 5
    };

    // Plain-text tooltips and accessibility descriptions can't show the meter.
    internal string Describe(decimal amount, bool loose = false) =>
        $"{PassiveCatalog.Get(Id).Describe(amount,loose)}   ·   Roll {Grade}/5";
}

public sealed record PassiveDefinition(
    string Id, IReadOnlyList<MineralType> Minerals, SubmoduleRole Role, string Stat,
    decimal Minimum, decimal Maximum, decimal Step, BonusUnit Unit,
    DamageType DamageFilter = DamageType.None, float Limit = .85f, bool NeedsUltimate = false)
{
    public ModuleType? Slot => Role switch
    {
        Offense => ModuleType.Visor, Defense => ModuleType.Hull,
        Movement => ModuleType.Board, _ => null
    };

    public bool Accepts(MineralType mineral, decimal value) => Minerals.Contains(mineral) && InRange(value);
    internal bool InRange(decimal value) => value >= Minimum && value <= Maximum && (value - Minimum) % Step == 0;

    // Reductions roll negative values: -12% protection is stronger than -6%.
    internal decimal Weakest => Maximum < 0 ? Maximum : Minimum;
    internal decimal Strongest => Maximum < 0 ? Minimum : Maximum;
    internal decimal RollStrength(decimal value) =>
        Weakest == Strongest ? 1 : (value - Weakest) / (Strongest - Weakest);

    public decimal RollValue(Random random) =>
        Minimum + random.Next((int)((Maximum - Minimum) / Step) + 1) * Step;

    // A loose chip has no host yet. Keep the global speed roll distinct from
    // the speed bonus that follows the trick it is installed in.
    internal string LooseStat => Id switch
    {
        "trick_speed" => "General trick speed",
        "ultimate_charge" => Stat,
        _ when PassiveCatalog.FamilyStat(Id) => Role == Offense ? "Trick damage" : "Trick speed",
        _ => Stat
    };

    // Roll values stay signed in saves and gameplay. In the UI, more
    // protection should read as a larger bonus everywhere, including tooltips.
    internal int BonusSign => Maximum < 0 ? -1 : 1;
    internal string BonusName(bool loose = false) => Id switch
    {
        "damage_taken" => "Damage reduction",
        "landing_recovery" => "Shorter landing recovery",
        "harmful_duration" => "Shorter harmful effects",
        "cooldown_time" => "Shorter chip cooldowns",
        "knockback_received" => "Less knockback",
        "fall_gravity" => "Less gravity while falling",
        _ when Maximum < 0 => "Less " + char.ToLowerInvariant(Stat[0]) + Stat[1..],
        _ => loose ? LooseStat : Stat
    };

    public string Describe(decimal value, bool loose = false) =>
        $"{BonusName(loose)}: {value*BonusSign:0.###}{(Unit == Percent ? "%" : " pp")}";
}

public static class PassiveCatalog
{
    private const decimal GenericDamageMin = 3, GenericDamageMax = 6, MineralScale = 1.5m;
    private static readonly Dictionary<string, PassiveDefinition> ById = new(StringComparer.Ordinal);
    private static readonly Dictionary<(MineralType, bool), IReadOnlyList<PassiveDefinition>> Pools = new();

    public static IReadOnlyCollection<PassiveDefinition> All => ById.Values;
    public static PassiveDefinition Get(string id) => ById[id];
    public static IReadOnlyList<PassiveDefinition> Pool(MineralType mineral, bool ultimatesUnlocked = true) =>
        Pools[(mineral, ultimatesUnlocked)];

    public static DamageType Element(MineralType mineral) => mineral switch
    {
        Cinder => DamageType.Fire, Verdant => DamageType.Acid, Azure => DamageType.Cold,
        Solar => DamageType.Shock, Lumen => DamageType.Radiant, Umbra => DamageType.Void,
        _ => throw new ArgumentOutOfRangeException(nameof(mineral))
    };

    static PassiveCatalog()
    {
        DefinePassives();
        foreach (var mineral in Enum.GetValues<MineralType>())
        {
            var stats = All.Where(p => p.Minerals.Contains(mineral)).ToArray();
            if (stats.Count(p => p.DamageFilter == Element(mineral)) != 1)
                throw new InvalidOperationException($"Expected one {mineral} damage bonus.");
            Pools.Add((mineral, true), Array.AsReadOnly(stats));
            Pools.Add((mineral, false), Array.AsReadOnly(stats.Where(p => !p.NeedsUltimate).ToArray()));
        }
    }

    public static IEnumerable<PassiveDefinition> GearPool(MineralType mineral, ModuleType slot, bool ultimatesUnlocked = true) =>
        Pool(mineral, ultimatesUnlocked).Where(p => p.Slot == null || p.Slot == slot);

    // Ollies use built-in launch and landing effects instead of trigger sockets.
    private static readonly string[] OllieStats = ["ollie_charge", "edge_grace", "launch_height"];
    internal static PassiveRoll RollOllie(Random random)
    {
        var stat = Get(OllieStats[random.Next(OllieStats.Length)]);
        return new(stat.Id,stat.RollValue(random));
    }

    internal static bool ValidOllie(PassiveRoll roll) => OllieStats.Contains(roll.Id) && Get(roll.Id).InRange(roll.Value);

    // Rider gear keeps its mineral restrictions. Socket bonuses can follow the
    // fitted trick, even on a mineral that normally lacks that family's stat.
    internal static bool FamilyStat(string id) => id is "flip_damage" or "flip_trick_speed" or
        "grab_damage" or "grab_trick_speed" or "grind_damage" or "grind_trick_speed" or
        "ultimate_damage" or "ultimate_trick_speed" or "ultimate_charge";

    internal static bool Fits(string id, ModuleType type) => id switch
    {
        "grab_damage" or "grab_trick_speed" or "grip_buildup" => type == ModuleType.Grab,
        "flip_damage" or "flip_trick_speed" => type == ModuleType.Flip,
        "grind_damage" or "grind_trick_speed" or "grinding_damage" or "grind_damage_taken" or
        "grind_speed" or "rail_snap" or "rail_retention" or "rail_angle" or "rail_durability" or
        "balance_drift" or "balance_correction" or "joint_shift" => type == ModuleType.Grind,
        "ultimate_damage" or "ultimate_trick_speed" or "ultimate_charge" or "perfect_charge" => type == ModuleType.Ultimate,
        "ollie_charge" or "edge_grace" or "launch_height" => type == ModuleType.Ollie,
        "strike_radius" => type is ModuleType.Flip or ModuleType.Grind,
        "air_flip_damage" or "air_flip_guard" => type is ModuleType.Flip or ModuleType.Grab or ModuleType.Grind,
        "air_flip_speed" => type is ModuleType.Flip or ModuleType.Grab,
        "airborne_damage" or "air_damage_taken" or "rotation_acceleration" or "air_acceleration" or
        "landing_tolerance" or "landing_recovery" or "landing_retention" or "perfect_angle" or
        "perfect_speed" or "fall_gravity" or "descent_speed" => type is ModuleType.Grab or ModuleType.Flip,
        "trick_speed" => type != ModuleType.Ultimate,
        _ => true
    };

    // Charge works on every Ultimate, including ones without a timed attack.
    internal static PassiveDefinition FamilyBonus(ModuleType type, bool speed) => Get(type switch
    {
        ModuleType.Flip => speed ? "flip_trick_speed" : "flip_damage",
        ModuleType.Grab => speed ? "grab_trick_speed" : "grab_damage",
        ModuleType.Grind => speed ? "grind_trick_speed" : "grind_damage",
        ModuleType.Ultimate => speed ? "ultimate_charge" : "ultimate_damage",
        _ => throw new ArgumentOutOfRangeException(nameof(type))
    });

    internal static PassiveRoll[] RollPart(SubmoduleActive active, ModuleType type, int count, Random random)
    {
        var first = FamilyBonus(type,active.Role != Offense || random.Next(2) == 0);
        var pool = Pool(active.Mineral).Where(p => !FamilyStat(p.Id) && Fits(p.Id,type));
        return [new(first.Id,first.RollValue(random)), .. Draw(pool,count-1,random)];
    }

    // Resolve from the original rolls each time. Moving a part back restores
    // its exact bonuses; incompatible old rolls keep their relative strength.
    internal static IEnumerable<PassiveRoll> Fit(PassiveRoll[] rolls, ModuleType type)
    {
        if (rolls.All(p => Fits(p.Id,type))) return rolls;
        var used = rolls.Where(p => Fits(p.Id,type)).Select(p => p.Id).ToHashSet();
        return rolls.Select(roll =>
        {
            if (Fits(roll.Id,type)) return roll;
            var source = Get(roll.Id);
            bool speed = source.Role != Offense;
            var target = FamilyBonus(type,speed);
            if (!used.Add(target.Id))
            {
                target = FamilyBonus(type,!speed);
                // At most three rolls. If both family stats are already taken,
                // preserve a third incompatible roll as a handling bonus.
                if (!used.Add(target.Id)) target = Get(type switch
                {
                    ModuleType.Flip => "rotation_acceleration",
                    ModuleType.Grab => "grip_buildup",
                    ModuleType.Grind => "balance_correction",
                    ModuleType.Ultimate => "perfect_charge",
                    _ => throw new ArgumentOutOfRangeException(nameof(type))
                });
            }
            decimal fraction = source.RollStrength(roll.Value);
            if (target.Maximum < 0) fraction = 1-fraction;
            var steps = Math.Round(fraction*(target.Maximum-target.Minimum)/target.Step,MidpointRounding.AwayFromZero);
            return new PassiveRoll(target.Id,target.Minimum+steps*target.Step);
        }).ToArray();
    }

    public static (int Specific, int Shared) GearCount(ModuleRarity quality) => quality switch
    {
        ModuleRarity.Common => (1, 0), ModuleRarity.Uncommon => (1, 1),
        ModuleRarity.Rare => (2, 1), ModuleRarity.Epic => (3, 1),
        ModuleRarity.Legendary or ModuleRarity.Unique => (3, 2),
        _ => throw new ArgumentOutOfRangeException(nameof(quality))
    };

    public static PassiveRoll[] RollGear(MineralType mineral, ModuleType slot, ModuleRarity quality,
        Random random, bool ultimatesUnlocked = true)
    {
        if (!RiderGear.Supports(slot)) throw new ArgumentOutOfRangeException(nameof(slot));
        var (specific, shared) = GearCount(quality);
        var pool = GearPool(mineral, slot, ultimatesUnlocked);
        bool best = quality == ModuleRarity.Unique;
        return [.. Draw(pool.Where(p => p.Slot == slot), specific, random, best),
                .. Draw(pool.Where(p => p.Slot == null), shared, random, best)];
    }

    internal static PassiveRoll[] Draw(IEnumerable<PassiveDefinition> pool, int count, Random random, bool best = false)
    {
        var choices = pool.ToList();
        var rolls = new PassiveRoll[count];
        for (int i = 0; i < count; i++)
        {
            int index = random.Next(choices.Count);
            var stat = choices[index];
            choices.RemoveAt(index);
            var value = stat.RollValue(random);
            if (best)
            {
                var second = stat.RollValue(random);
                if (Math.Abs(second) > Math.Abs(value)) value = second;
            }
            rolls[i] = new(stat.Id, value);
        }
        return rolls;
    }

    private static void DefinePassives()
    {
        void Add(MineralType mineral, SubmoduleRole category, string id, string stat,
            decimal min, decimal max, BonusUnit unit = Percent, decimal step = 1, float limit = .85f)
            => ById.Add(id, new(id, Array.AsReadOnly(new[] { mineral }), category, stat, min, max, step, unit, Limit: limit));

        // Scale the roll step as well as the endpoints: 3/4/5/6 become 4.5/6/7.5/9.
        void Elemental(MineralType mineral, string id)
            => ById.Add(id, new(id, Array.AsReadOnly(new[] { mineral }), Offense, $"{mineral} damage",
                GenericDamageMin * MineralScale, GenericDamageMax * MineralScale, MineralScale, Percent, Element(mineral)));

        Add(Cinder, Offense, "all_damage", "All damage dealt", GenericDamageMin, GenericDamageMax);
        Elemental(Cinder, "cinder_damage");
        Add(Cinder, Offense, "critical_damage", "Critical hit damage", 10, 20);
        Add(Cinder, Defense, "max_life", "Maximum hull HP", 5, 10);
        Add(Cinder, Defense, "contact_damage_taken", "Contact damage taken", -12, -6);
        Add(Cinder, Defense, "knockback_received", "Knockback received", -20, -10);
        Add(Cinder, Movement, "ground_acceleration", "Ground acceleration", 6, 12);
        Add(Cinder, Movement, "forward_burst", "Forward burst strength", 5, 10);
        Add(Cinder, Movement, "uphill_retention", "Uphill speed retention", 6, 12);
        Add(Cinder, Utility, "break_radius", "Destructible object break radius", 8, 15);
        Add(Cinder, Utility, "extra_scrap", "Extra scrap chance on enemy defeat", 5, 10, PercentagePoints);
        Add(Cinder, Utility, "explosion_radius", "Explosion radius", 8, 15);

        Elemental(Verdant, "verdant_damage");
        Add(Verdant, Offense, "damage_over_time", "Damage over time", 8, 15);
        Add(Verdant, Offense, "corroded_damage", "Damage against corroded enemies", 6, 12);
        Add(Verdant, Defense, "healing_received", "Hull repairs received", 6, 12);
        Add(Verdant, Defense, "life_regen", "Max hull HP repaired per second", 0.3m, 0.6m, step: 0.1m);
        Add(Verdant, Defense, "harmful_duration", "Harmful status duration", -20, -10);
        Add(Verdant, Movement, "coasting_friction", "Coasting friction", -10, -5);
        Add(Verdant, Movement, "landing_retention", "Landing speed retention", 5, 10);
        Add(Verdant, Movement, "rebound_height", "Rebound height", 6, 12);
        Add(Verdant, Utility, "pickup_radius", "Pickup attraction radius", 10, 20);
        Add(Verdant, Utility, "pickup_speed", "Pickup travel speed", 10, 20);
        Add(Verdant, Utility, "extra_crate_material", "Extra material chance from crates", 5, 10, PercentagePoints);

        Elemental(Azure, "azure_damage");
        Add(Azure, Offense, "chilled_damage", "Damage against chilled enemies", 8, 15);
        Add(Azure, Offense, "air_target_damage", "Damage against airborne enemies", 8, 15);
        Add(Azure, Defense, "air_damage_taken", "Damage taken while airborne", -12, -6);
        Add(Azure, Defense, "landing_recovery", "Failed landing recovery time", -20, -10);
        Add(Azure, Defense, "projectile_damage_taken", "Projectile damage taken", -16, -8);
        Add(Azure, Movement, "launch_height", "Launch height", 4, 8);
        Add(Azure, Movement, "air_acceleration", "Air acceleration", 8, 15);
        Add(Azure, Movement, "fall_gravity", "Falling gravity", -8, -4);
        Add(Azure, Utility, "rail_snap", "Rail snap distance", 8, 15);
        Add(Azure, Utility, "chill_duration", "Chill and freeze duration", 10, 20);
        Add(Azure, Utility, "trick_buffer", "Trick input buffer duration", 6, 12);

        Elemental(Solar, "solar_damage");
        Add(Solar, Offense, "critical_chance", "Critical chance", 2, 4, PercentagePoints, limit: .60f);
        Add(Solar, Offense, "high_speed_damage", "Damage above normal riding speed", 6, 12);
        Add(Solar, Defense, "dodge", "Dodge", 2, 4, PercentagePoints, limit: .35f);
        Add(Solar, Defense, "reflection_damage", "Reflected damage", 8, 15);
        Add(Solar, Defense, "grind_damage_taken", "Damage taken while grinding", -12, -6);
        Add(Solar, Movement, "grind_speed", "Grind speed", 5, 10);
        Add(Solar, Movement, "ground_speed", "Maximum ground speed", 4, 8);
        Add(Solar, Movement, "trick_speed", "Trick speed", 4, 8, limit: .50f);
        Add(Solar, Utility, "ultimate_charge", "Ultimate charge earned", 5, 10);
        Add(Solar, Utility, "cooldown_time", "Submodule cooldown time", -6, -3, limit: .50f);
        Add(Solar, Utility, "boost_duration", "Speed boost duration", 6, 12);

        Elemental(Lumen, "lumen_damage");
        Add(Lumen, Offense, "marked_damage", "Damage against marked enemies", 6, 12);
        Add(Lumen, Offense, "shielded_damage", "Damage while shielded", 6, 12);
        Add(Lumen, Defense, "shield_capacity", "Shield capacity", 8, 15);
        Add(Lumen, Defense, "shield_recharge", "Shield recharge rate", 8, 15);
        Add(Lumen, Defense, "damage_taken", "All damage taken", -6, -3, limit: .50f);
        Add(Lumen, Movement, "balance_drift", "Rail balance drift", -12, -6);
        Add(Lumen, Movement, "balance_correction", "Balance correction strength", 6, 12);
        Add(Lumen, Movement, "landing_tolerance", "Safe landing angle tolerance", 5, 10);
        Add(Lumen, Utility, "target_range", "Target acquisition range", 8, 15);
        Add(Lumen, Utility, "mark_duration", "Mark duration", 8, 15);
        Add(Lumen, Utility, "combo_duration", "Combo window duration", 5, 10);

        Elemental(Umbra, "umbra_damage");
        Add(Umbra, Offense, "execution_damage", "Damage against targets below 30% HP", 8, 15);
        Add(Umbra, Offense, "low_life_damage", "Damage dealt below 50% hull HP", 8, 15);
        Add(Umbra, Defense, "life_leech", "Direct trick damage converted to repairs", 1, 3, limit: .15f);
        Add(Umbra, Defense, "low_life_damage_taken", "Damage taken below 50% hull HP", -15, -8);
        Add(Umbra, Defense, "invulnerability_duration", "Invulnerability duration after taking damage", 6, 12);
        Add(Umbra, Movement, "dash_distance", "Dash distance", 6, 12);
        Add(Umbra, Movement, "pursuit_acceleration", "Acceleration toward enemies", 6, 12);
        Add(Umbra, Movement, "descent_speed", "Lateral speed while descending", 5, 10);
        Add(Umbra, Utility, "detection_range", "Enemy detection range", -12, -6);
        Add(Umbra, Utility, "curse_duration", "Curse and weaken duration", 8, 15);
        Add(Umbra, Utility, "interrupt_delay", "Enemy attack delay from interrupts", 6, 12);

        Add(Cinder, Offense, "close_damage", $"Direct damage within {RideUnits.Distance(80)}", 8, 15);
        Add(Cinder, Defense, "blast_damage_taken", "Explosion damage taken", -20, -10);
        Add(Cinder, Movement, "downhill_acceleration", "Downhill acceleration", 6, 12);
        Add(Cinder, Utility, "strike_radius", "Flip and grind contact radius", 8, 15);
        Add(Cinder, Utility, "stagger_duration", "Direct hit stagger duration", 10, 20, limit: .20f);

        Add(Solar, Offense, "grinding_damage", "Direct damage while grinding", 8, 15);
        Add(Solar, Defense, "high_speed_damage_taken", "Damage taken above normal riding speed", -12, -6);
        Add(Solar, Movement, "rail_retention", "Rail entry speed retention", 6, 12);
        Add(Solar, Utility, "grip_buildup", "Held grab power buildup", 10, 20);
        Add(Solar, Utility, "perfect_speed", "Perfect landing speed boost", 15, 30);

        Add(Umbra, Offense, "isolated_damage", "Direct damage to isolated enemies", 8, 15);
        Add(Umbra, Defense, "near_damage_taken", $"Damage from attackers within {RideUnits.Distance(80)}", -15, -8);
        Add(Umbra, Movement, "reversal_acceleration", "Reversal acceleration", 10, 20);
        Add(Umbra, Utility, "enemy_windup", "Enemy attack warning time", 6, 12, limit: .20f);
        Add(Umbra, Utility, "bullet_speed", "Enemy straight bullet speed", -8, -4, limit: .15f);

        Add(Azure, Offense, "airborne_damage", "Direct damage while airborne", 6, 12);
        Add(Azure, Defense, "flyer_damage_taken", "Damage from airborne enemies", -15, -8);
        Add(Azure, Movement, "ollie_charge", "Ollie charge rate", 10, 20);
        Add(Azure, Utility, "rotation_acceleration", "Air rotation acceleration", 10, 20);
        Add(Azure, Utility, "rail_angle", "Rail entry angle tolerance", 5, 10);

        Add(Verdant, Offense, "group_damage", "Direct damage to grouped enemies", 8, 15);
        Add(Verdant, Defense, "healthy_damage_taken", "Damage taken at 80% hull HP or more", -12, -6);
        Add(Verdant, Movement, "edge_grace", "Ollie release time past an edge", 20, 40);
        Add(Verdant, Utility, "rail_durability", "Worn rail contact time", 10, 20);
        Add(Verdant, Utility, "mineral_retention", "Minerals retained on destruction", 5, 10, PercentagePoints, limit: .20f);

        Add(Lumen, Offense, "distant_damage", $"Direct damage at {RideUnits.Distance(200)} or farther", 8, 15);
        Add(Lumen, Defense, "shield_duration", "Timed barrier duration", 10, 20);
        Add(Lumen, Movement, "perfect_angle", "Perfect landing angle tolerance", 10, 20);
        Add(Lumen, Utility, "joint_shift", "Balance shift at rail joints", -25, -15);
        Add(Lumen, Utility, "perfect_charge", "Perfect landing Ultimate charge", 1, 2, PercentagePoints, limit: .04f);

        void Family(string id, string name, MineralType[] minerals, decimal minSpeed, decimal maxSpeed,
            string speedName, bool ultimate = false)
        {
            var eligible = Array.AsReadOnly(minerals);
            ById.Add(id + "_damage", new(id + "_damage", eligible, Offense, name + " damage",
                ultimate ? 8 : 6, ultimate ? 15 : 12, 1, Percent, NeedsUltimate: ultimate));
            ById.Add(id + "_trick_speed", new(id + "_trick_speed", eligible, Movement, speedName,
                minSpeed, maxSpeed, 1, Percent, Limit: .50f, NeedsUltimate: ultimate));
        }
        Family("flip", "Flip", [Solar, Azure, Lumen], 6, 12, "Flip speed");
        Family("grab", "Grab", [Umbra, Azure, Verdant], 6, 12, "Grab speed");
        Family("grind", "Grind", [Cinder, Verdant, Lumen], 10, 20, "Grind completion speed");
        Family("ultimate", "Ultimate", [Cinder, Solar, Umbra], 5, 10, "Ultimate attack speed", ultimate: true);

        // Each mineral gets one momentum roll and one rider rotation roll.
        void Pair(SubmoduleRole role,string id,string label,MineralType a,MineralType b,decimal min,decimal max,float cap) =>
            ById.Add(id,new(id,Array.AsReadOnly(new[]{a,b}),role,label,min,max,1,Percent,Limit:cap));
        Pair(Movement,"max_momentum","Maximum momentum",Cinder,Verdant,6,12,.5f);
        Pair(Movement,"momentum_gain","Momentum gain",Azure,Lumen,8,16,.5f);
        Pair(Movement,"momentum_speed","Momentum speed bonus",Solar,Umbra,5,10,.4f);
        Pair(Offense,"air_flip_damage","Direct trick damage after an air flip",Cinder,Umbra,6,12,.4f);
        Pair(Movement,"air_flip_speed","Speed boost per air flip",Solar,Azure,4,8,.2f);
        Pair(Defense,"air_flip_guard","Damage taken after an air flip",Verdant,Lumen,-15,-8,.3f);
    }
}
