using static MineralType;
using static SubmoduleRole;
using static BonusUnit;

public static partial class SubmoduleCatalog
{
    private static void DefinePassives()
    {
        void Add(MineralType mineral, SubmoduleRole category, string id, string stat,
            decimal min, decimal max, BonusUnit unit = Percent, decimal step = 1)
            => PassiveById.Add(id, new(id, mineral, category, stat, min, max, step, unit));

        // Scale the roll step as well as the endpoints: 3/4/5/6 become 4.5/6/7.5/9.
        void Elemental(MineralType mineral, string id)
            => PassiveById.Add(id, new(id, mineral, Offense, $"{mineral} damage",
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
        Add(Solar, Offense, "critical_chance", "Critical chance", 2, 4, PercentagePoints);
        Add(Solar, Offense, "high_speed_damage", "Damage above normal riding speed", 6, 12);
        Add(Solar, Defense, "dodge", "Dodge", 2, 4, PercentagePoints);
        Add(Solar, Defense, "reflection_damage", "Reflected damage", 8, 15);
        Add(Solar, Defense, "grind_damage_taken", "Damage taken while grinding", -12, -6);
        Add(Solar, Movement, "grind_speed", "Grind speed", 5, 10);
        Add(Solar, Movement, "ground_speed", "Maximum ground speed", 4, 8);
        Add(Solar, Movement, "trick_speed", "Trick speed", 4, 8);
        Add(Solar, Utility, "ultimate_charge", "Ultimate charge earned", 5, 10);
        Add(Solar, Utility, "cooldown_time", "Submodule cooldown time", -6, -3);
        Add(Solar, Utility, "boost_duration", "Speed boost duration", 6, 12);

        Elemental(Lumen, "lumen_damage");
        Add(Lumen, Offense, "marked_damage", "Damage against marked enemies", 6, 12);
        Add(Lumen, Offense, "shielded_damage", "Damage while shielded", 6, 12);
        Add(Lumen, Defense, "shield_capacity", "Shield capacity", 8, 15);
        Add(Lumen, Defense, "shield_recharge", "Shield recharge rate", 8, 15);
        Add(Lumen, Defense, "damage_taken", "All damage taken", -6, -3);
        Add(Lumen, Movement, "balance_drift", "Rail balance drift", -12, -6);
        Add(Lumen, Movement, "balance_correction", "Balance correction strength", 6, 12);
        Add(Lumen, Movement, "landing_tolerance", "Safe landing angle tolerance", 5, 10);
        Add(Lumen, Utility, "target_range", "Target acquisition range", 8, 15);
        Add(Lumen, Utility, "mark_duration", "Mark duration", 8, 15);
        Add(Lumen, Utility, "combo_duration", "Combo window duration", 5, 10);

        Elemental(Umbra, "umbra_damage");
        Add(Umbra, Offense, "execution_damage", "Damage against targets below 30% HP", 8, 15);
        Add(Umbra, Offense, "low_life_damage", "Damage dealt below 50% hull HP", 8, 15);
        Add(Umbra, Defense, "life_leech", "Direct trick damage converted to repairs", 1, 3);
        Add(Umbra, Defense, "low_life_damage_taken", "Damage taken below 50% hull HP", -15, -8);
        Add(Umbra, Defense, "invulnerability_duration", "Invulnerability duration after taking damage", 6, 12);
        Add(Umbra, Movement, "dash_distance", "Dash distance", 6, 12);
        Add(Umbra, Movement, "pursuit_acceleration", "Acceleration toward enemies", 6, 12);
        Add(Umbra, Movement, "descent_speed", "Lateral speed while descending", 5, 10);
        Add(Umbra, Utility, "detection_range", "Enemy detection range", -12, -6);
        Add(Umbra, Utility, "curse_duration", "Curse and weaken duration", 8, 15);
        Add(Umbra, Utility, "interrupt_delay", "Enemy attack delay from interrupts", 6, 12);
    }
}
