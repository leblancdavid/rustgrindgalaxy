using static MineralType;
using static SubmoduleRole;
using static DuringMode;

public static partial class SubmoduleCatalog
{
    // IDs are persistent keys. The name and the two trigger descriptions are display text.
    private static void DefineActives()
    {
        void Add(MineralType mineral, SubmoduleRole role, string id, string name, DuringMode mode,
            string once, string during, float interval = 0, float distance = 0)
        {
            if (mode == Pulse && interval == 0) interval = DefaultPulseSeconds;
            ActiveById.Add(id, new(id, mineral, role, name, once, during, mode, interval, distance));
        }

        Add(Cinder, Offense, "flamethrower", "Flamethrower", Continuous,
            "Spray fire toward the nearest enemy for 0.4 s.", "Sustain a cone of fire that tracks the nearest enemy.");
        Add(Cinder, Offense, "blast_furnace", "Blast Furnace", Pulse,
            "Detonate a fire ring that knocks nearby enemies outward.", "Pulse smaller fire rings around the rider.");
        Add(Cinder, Offense, "cinder_mortar", "Cinder Mortar", Pulse,
            "Lob an explosive ember at the nearest enemy's predicted position.", "Lob a smaller ember each pulse.");
        Add(Cinder, Defense, "kiln_plating", "Kiln Plating", Continuous,
            "Reduce the next incoming hit by 60%.", "Reduce contact damage by 35%.");
        Add(Cinder, Defense, "backdraft", "Backdraft", Reactive,
            "Absorb one hit and explode.", "Absorb a hit and explode. The shell reforms in 2 s.", interval: 2);
        Add(Cinder, Defense, "heat_screen", "Heat Screen", Reactive,
            "Vaporize nearby hostile bullets.", "Burn one bullet within 45 px every 0.4 s.", interval: 0.4f);
        Add(Cinder, Movement, "rocket_kick", "Rocket Kick", Continuous,
            "Burst forward without changing vertical speed.", "Thrust forward up to the speed cap.");
        Add(Cinder, Movement, "blast_lift", "Blast Lift", Continuous,
            "Fire a downward jet for an upward impulse.", "Apply upward thrust while falling.");
        Add(Cinder, Movement, "afterburner", "Afterburner", Continuous,
            "Raise top speed by 25% for 1.5 s.", "Build up to 35% extra top speed over 2 s of uninterrupted travel.");
        Add(Cinder, Utility, "breach_charge", "Breach Charge", PerTarget,
            "Break nearby crates and weak barricades, releasing their contents.", "Break destructible props within 40 px.");
        Add(Cinder, Utility, "smelter", "Smelter", Pulse,
            "Tag the nearest enemy for one extra scrap if defeated within 4 s.", "Tag one untagged nearby enemy per pulse. One bonus per enemy.");
        Add(Cinder, Utility, "thermal_scan", "Thermal Scan", Continuous,
            "Reveal nearby hazards and destructibles for 4 s.", "Highlight hazards and breakable objects ahead.");

        Add(Verdant, Offense, "acid_spit", "Acid Spit", Pulse,
            "Corrode the nearest enemy for 3 s.", "Spit acid at the nearest enemy each pulse, refreshing corrosion.");
        Add(Verdant, Offense, "spore_bloom", "Spore Bloom", Pulse,
            "Infect a target. Its defeat spreads infection to nearby enemies once.", "Infect a new target each pulse. Secondary infections cannot spread.");
        Add(Verdant, Offense, "caustic_wake", "Caustic Wake", Continuous,
            "Leave an acid pool for 2 s.", "Leave a short damaging trail along the travel path.");
        Add(Verdant, Defense, "repair_nanites", "Repair Nanites", Continuous,
            "Repair 8% of max hull HP over 2 s. Cooldown: 5 s.", "Repair 3% of max hull HP per second while moving.");
        Add(Verdant, Defense, "adaptive_shell", "Adaptive Shell", Continuous,
            "Gain a shield worth 12% of max hull HP for 3 s.", "Grow a shield by 5% of max hull HP per second, up to 20%.");
        Add(Verdant, Defense, "purge", "Purge", Continuous,
            "Remove corrosion, burn and slows.", "Suppress corrosion, burn and slows.");
        Add(Verdant, Movement, "spring_tendon", "Spring Tendon", Continuous,
            "Increase the next launch impulse by 25%.", "Build up to 35% extra impulse over 1 s for the next launch.");
        Add(Verdant, Movement, "lubricant_burst", "Lubricant Burst", Continuous,
            "Cut coasting friction by 60% for 1.5 s.", "Reduce ground and rail friction by 45%.");
        Add(Verdant, Movement, "rebound", "Rebound", Continuous,
            "Hold jump at the next clean landing to bounce.", "Build bounce strength while traveling. Release jump before landing to decline.");
        Add(Verdant, Utility, "salvage_magnet", "Salvage Magnet", Continuous,
            "Pull loose scrap and crystals within 150 px toward the rider.", "Attract loose pickups within 100 px.");
        Add(Verdant, Utility, "prospector", "Prospector", Continuous,
            "Highlight the nearest mineral patch and its type for 5 s.", "Highlight visible patches and point to the nearest uncollected one.");
        Add(Verdant, Utility, "reclaimer", "Reclaimer", PerTarget,
            "Gain one bonus material from the next crate opened within 4 s.", "Roll a 30% bonus material chance once per opened crate.");

        Add(Azure, Offense, "ice_lance", "Ice Lance", Pulse,
            "Fire a shard through the nearest enemy and targets behind it.", "Fire smaller piercing shards each pulse.");
        Add(Azure, Offense, "frost_nova", "Frost Nova", Pulse,
            "Damage nearby enemies and slow them by 40% for 2 s.", "Pulse a smaller damaging chill field.");
        Add(Azure, Offense, "shatter", "Shatter", Pulse,
            "Chill nearby enemies. On chilled targets, consume chill to deal double damage instead.",
            "Each pulse chills nearby enemies or consumes existing chill for double damage.");
        Add(Azure, Defense, "ice_aegis", "Ice Aegis", Reactive,
            "Block one projectile and freeze its shooter for 0.5 s.", "Block one projectile per second and chill its shooter.", interval: 1);
        Add(Azure, Defense, "cold_snap", "Cold Snap", Continuous,
            "Freeze nearby melee attackers for 0.6 s.", "Slow nearby attack windups by 35%.");
        Add(Azure, Defense, "softfall", "Softfall", Continuous,
            "Prevent the next failed landing's damage and halve recovery time.", "Limit descent speed and reduce collision damage while falling.");
        Add(Azure, Movement, "updraft", "Updraft", Continuous,
            "Lift the rider without resetting trick progress.", "Reduce falling gravity by 40%.");
        Add(Azure, Movement, "vector_jets", "Vector Jets", Continuous,
            "Push horizontally in the held direction, preserving vertical speed.", "Double air acceleration and improve direction changes.");
        Add(Azure, Movement, "air_brake", "Air Brake", Continuous,
            "Remove 40% of horizontal speed.", "Brake gradually when steering against travel.");
        Add(Azure, Utility, "rail_magnet", "Rail Magnet", Continuous,
            "Widen the next rail capture window for 2 s.", "Increase rail snap range and highlight compatible rails.");
        Add(Azure, Utility, "trajectory_lens", "Trajectory Lens", Continuous,
            "Show the predicted landing point for 2 s.", "Update the landing projection and flag unsafe ground.");
        Add(Azure, Utility, "cryo_lock", "Cryo Lock", Continuous,
            "Disable the nearest electrical hazard for 3 s.", "Suppress electrical hazards within 65 px until the rider passes.");

        Add(Solar, Offense, "chain_lightning", "Chain Lightning", Pulse,
            "Strike the nearest enemy and arc to two more.", "Pulse lightning to the nearest enemy and one neighbor.");
        Add(Solar, Offense, "velocity_cannon", "Velocity Cannon", Distance,
            "Fire a bolt with damage based on travel speed.", "Build charge from travel and fire every 100 px.", distance: 100);
        Add(Solar, Offense, "static_discharge", "Static Discharge", PerTarget,
            "Release a shock burst on the next enemy touched.", "Discharge once per enemy touched per trick.");
        Add(Solar, Defense, "mirror_coil", "Mirror Coil", Reactive,
            "For 1.5 s, block and reflect the next direct hit.", "Shield and reflect one direct hit every 0.75 s. Environmental damage bypasses it.", interval: 0.75f);
        Add(Solar, Defense, "flash_step", "Flash Step", Continuous,
            "Evade direct hits for 0.2 s.", "Gain 25 percentage points of dodge above normal riding speed.");
        Add(Solar, Defense, "capacitor_guard", "Capacitor Guard", Reactive,
            "Absorb the next hit and gain 3% Ultimate charge per point absorbed.", "Prevent 25% damage and convert it to charge, up to 10% per trick.");
        Add(Solar, Movement, "rail_accelerator", "Rail Accelerator", Continuous,
            "Boost speed along travel, doubling the impulse on rails.", "Accelerate toward the speed cap with stronger rail thrust.");
        Add(Solar, Movement, "momentum_bank", "Momentum Bank", Continuous,
            "Store speed for 2 s and restore lost speed at the next surface transition.", "Preserve peak speed through rail joints and clean transitions.");
        Add(Solar, Movement, "quickshift", "Quickshift", Continuous,
            "Reverse horizontal travel if the opposite direction is held.", "Reduce reversal time by 60% while steering against momentum.");
        Add(Solar, Utility, "overcharger", "Overcharger", Continuous,
            "Increase Ultimate charge earned by 30% for 2 s.", "Increase charge from hits and rail travel by 20%.");
        Add(Solar, Utility, "dynamo", "Dynamo", Distance,
            "Earn 5% Ultimate charge for the next 120 px of uninterrupted travel.", "Earn 2% charge per 100 px, capped at 12% per trick.", distance: 100);
        Add(Solar, Utility, "relay", "Relay", Continuous,
            "Shorten other non-Relay submodule cooldowns by 0.5 s.", "Other non-Relay submodule cooldowns recover 25% faster.");

        Add(Lumen, Offense, "prism_beam", "Prism Beam", Continuous,
            "Fire a piercing beam at the nearest enemy.", "Sweep a sustained beam toward the nearest enemy.");
        Add(Lumen, Offense, "judgment_mark", "Judgment Mark", Pulse,
            "Mark the nearest enemy for 3 s. The next trick hit detonates it.", "Mark one unmarked target each pulse. Each mark detonates once.");
        Add(Lumen, Offense, "halo_blades", "Halo Blades", Continuous,
            "Fan three blades toward the nearest enemy.", "Orbit with blades that strike each target at most twice per second.", interval: 0.5f);
        Add(Lumen, Defense, "hardlight_shield", "Hardlight Shield", Reactive,
            "Gain a shield worth 20% of max hull HP for 2 s.", "Maintain a shield worth 15% of max hull HP. It reforms after 2 s without damage.", interval: 2);
        Add(Lumen, Defense, "safety_net", "Safety Net", Continuous,
            "Prevent the next nonlethal hit from interrupting the trick. Damage still applies.", "Resist knockback and hit interruption.");
        Add(Lumen, Defense, "sanctuary", "Sanctuary", Continuous,
            "Leave a 2 s field that reduces incoming damage inside by 40%.", "Carry a smaller field that reduces incoming damage by 20%.");
        Add(Lumen, Movement, "gyroscope", "Gyroscope", Continuous,
            "Align the board partway toward the next surface.", "Dampen over-rotation near a safe landing angle while preserving steering.");
        Add(Lumen, Movement, "balance_servo", "Balance Servo", Continuous,
            "Halve balance offset now or on the next rail entry.", "Center balance while grinding and reduce air spin drift.");
        Add(Lumen, Movement, "guide_rails", "Guide Rails", Continuous,
            "Nudge travel toward the next reachable surface tangent.", "Smooth speed and direction changes across connected surfaces.");
        Add(Lumen, Utility, "target_lock", "Target Lock", Continuous,
            "Prioritize the nearest enemy for aimed attacks for 3 s.", "Maintain a visible target lock and reacquire when lost.");
        Add(Lumen, Utility, "survey_pulse", "Survey Pulse", Continuous,
            "Show the closest safe route to the next beacon or gate for 4 s.", "Highlight reachable rails, safe landing surfaces and the next objective.");
        Add(Lumen, Utility, "combo_keeper", "Combo Keeper", Continuous,
            "Extend the combo window by 0.5 s once per chain.", "Slow combo expiration by 35%. Failed landings still break the combo.");

        Add(Umbra, Offense, "executioner", "Executioner", Pulse,
            "Strike the visible enemy in range with the lowest HP percentage. Deal double damage below 30% HP.", "Pulse weaker strikes at enemies with the lowest HP percentage.");
        Add(Umbra, Offense, "gravity_well", "Gravity Well", Continuous,
            "Open a damaging vortex at the nearest enemy, pulling nearby mobs inward.", "Maintain a smaller damaging vortex just ahead.");
        Add(Umbra, Offense, "void_rupture", "Void Rupture", PerTarget,
            "Burst at close range. Damage rises as hull HP falls.", "Pulse on each new enemy contact. Damage rises as hull HP falls.");
        Add(Umbra, Defense, "siphon_veil", "Siphon Veil", Reactive,
            "Repair hull HP equal to 20% of the damage dealt by the next trick hit.", "Convert 8% of trick damage into repairs, up to 10% of max hull HP per second.");
        Add(Umbra, Defense, "phase_skin", "Phase Skin", Continuous,
            "Ignore enemy body contact for 0.4 s. Terrain and bullets stay solid.", "Pass through enemies while retaining contact attacks.");
        Add(Umbra, Defense, "dread_field", "Dread Field", Continuous,
            "Lower nearby enemies' outgoing damage by 30% for 2 s.", "Nearby enemies deal 20% less damage inside the field.");
        Add(Umbra, Movement, "shadow_dash", "Shadow Dash", PerTarget,
            "Dash up to 60 px, stopping at terrain or rail ends.", "Burst forward on passing each new enemy.");
        Add(Umbra, Movement, "slipstream", "Slipstream", Continuous,
            "Pull toward the nearest enemy ahead, stopping short of contact.", "Accelerate when closing on a visible enemy ahead.");
        Add(Umbra, Movement, "ghost_descent", "Ghost Descent", Continuous,
            "Cancel downward speed once, then fall normally.", "Slow descent and improve lateral repositioning while descending.");
        Add(Umbra, Utility, "threat_fade", "Threat Fade", Continuous,
            "Break enemy locks and reduce detection range for 2 s.", "Reduce enemy detection range and aim accuracy.");
        Add(Umbra, Utility, "null_signal", "Null Signal", PerTarget,
            "Interrupt the nearest enemy's telegraphed attack.", "Delay each nearby enemy's next attack once per trick.");
        Add(Umbra, Utility, "entropy_tag", "Entropy Tag", Continuous,
            "Curse the nearest enemy for 3 s to take 20% more damage from other effects.", "Nearby enemies take 12% more damage from other effects. Identical curses refresh.");
    }
}
