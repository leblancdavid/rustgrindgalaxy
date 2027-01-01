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
            $"Track enemies with a fire cone for 0.4 s. Hotter within {RideUnits.Distance(120)}.",
            $"Track with a fire cone. Heat falls by half from {RideUnits.Distance(120)} to {RideUnits.Distance(280)}.");
        Add(Cinder, Offense, "blast_furnace", "Blast Furnace", Pulse,
            "Blast nearby enemies outward. +50% damage in the inner half.", "Pulse fire rings. +50% damage in the inner half.");
        Add(Cinder, Offense, "cinder_mortar", "Cinder Mortar", Pulse,
            "Lead the nearest enemy. The shell explodes after 0.25 s.", "Lob shells every pulse. Enemies can dodge the delayed blast.");
        Add(Cinder, Defense, "kiln_plating", "Kiln Plating", Continuous,
            "Reduce the next incoming hit by 60%.", "Reduce contact damage by 35%.");
        Add(Cinder, Defense, "backdraft", "Backdraft", Reactive,
            "Absorb one hit and explode.", "Absorb a hit and explode. The shell reforms in 2 s.", interval: 2);
        Add(Cinder, Defense, "heat_screen", "Heat Screen", Reactive,
            "Vaporize nearby hostile bullets.", $"Burn one bullet within {RideUnits.Distance(45)} every 0.4 s.", interval: 0.4f);
        Add(Cinder, Movement, "rocket_kick", "Rocket Kick", Continuous,
            "Burst forward without changing vertical speed.", "Thrust forward up to the speed cap.");
        Add(Cinder, Movement, "blast_lift", "Blast Lift", Continuous,
            "Boost upward. Shares one air lift per jump with Updraft and Ghost Descent.", "Slow your fall with a downward jet.");
        Add(Cinder, Movement, "afterburner", "Afterburner", Continuous,
            "Raise top speed by 25% for 1.5 s.", "Build up to 35% extra top speed over 2 s of uninterrupted travel.");
        Add(Cinder, Utility, "breach_charge", "Breach Charge", PerTarget,
            "Break nearby crates and weak barricades, releasing their contents.", $"Break destructible props within {RideUnits.Distance(40)}.");
        Add(Cinder, Utility, "smelter", "Smelter", Pulse,
            "Tag the nearest enemy for one extra scrap if defeated within 4 s.", "Tag one nearby enemy immediately, then another every 0.75 s. One bonus per enemy.");
        Add(Cinder, Utility, "thermal_scan", "Thermal Scan", Continuous,
            "Reveal nearby hazards and destructibles for 4 s.", "Highlight hazards and breakable objects ahead.");

        Add(Verdant, Offense, "acid_spit", "Acid Spit", Pulse,
            "Light hit, then 3 s of corrosion. Reapplying refreshes it.", "Refresh corrosion on the nearest enemy. Doses don't stack.");
        Add(Verdant, Offense, "spore_bloom", "Spore Bloom", Pulse,
            $"Infect for 3 s. A kill spreads 2 s of acid within {RideUnits.Distance(105)}.", "Infect nearby targets. Kill within 3 s to spread acid once.");
        Add(Verdant, Offense, "caustic_wake", "Caustic Wake", Continuous,
            "Drop acid three times. Hits on the way down and coats the ground for 2 s.",
            "Rain acid below the board. The trail burns for 1.5 s. Overlaps don't stack.");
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
            $"Extend the tractor beam by {RideUnits.Distance(75)} and pull loose scrap.",
            $"Extend the tractor beam by {RideUnits.Distance(25)} and pull loose scrap.");
        Add(Verdant, Utility, "prospector", "Prospector", Continuous,
            "Highlight the nearest mineral patch and its type for 5 s.", "Highlight visible patches and point to the nearest uncollected one.");
        Add(Verdant, Utility, "reclaimer", "Reclaimer", PerTarget,
            "Gain one bonus material from the next crate opened within 4 s.", "Roll a 30% bonus material chance once per opened crate.");

        Add(Azure, Offense, "ice_lance", "Ice Lance", Pulse,
            "Hit the nearest enemy hard. Others in line take 40% damage.", "Pulse piercing shards. The first target takes the heavy hit.");
        Add(Azure, Offense, "frost_nova", "Frost Nova", Pulse,
            "Hit a wide circle and slow by 40% for 2 s. Sets up Shatter.", "Pulse a wide chill field. Slows enemies by 40% for 2 s.");
        Add(Azure, Offense, "shatter", "Shatter", Pulse,
            "Chill nearby enemies. Only chilled targets take damage, consuming chill.",
            "Alternate chill and detonation every 0.65 s. Only the detonation deals damage.", interval: .65f);
        Add(Azure, Defense, "ice_aegis", "Ice Aegis", Reactive,
            "Block one projectile and freeze its shooter for 0.5 s.", "Block one projectile per second and chill its shooter.", interval: 1);
        Add(Azure, Defense, "cold_snap", "Cold Snap", Continuous,
            "Freeze nearby melee attackers for 0.6 s.", "Slow nearby attack windups by 35%.");
        Add(Azure, Defense, "softfall", "Softfall", Continuous,
            "Prevent the next failed landing's damage and halve recovery time.", "Limit descent speed and reduce collision damage while falling.");
        Add(Azure, Movement, "updraft", "Updraft", Continuous,
            "Lift slightly. Shares one air lift per jump with Blast Lift and Ghost Descent.", "Reduce falling gravity by 40%.");
        Add(Azure, Movement, "vector_jets", "Vector Jets", Continuous,
            "Push in the held direction up to the speed cap.", "Double air acceleration and improve direction changes.");
        Add(Azure, Movement, "air_brake", "Air Brake", Continuous,
            "Remove 40% of horizontal speed.", "Brake gradually when steering against travel.");
        Add(Azure, Utility, "rail_magnet", "Rail Magnet", Continuous,
            "Widen the next rail capture window for 2 s.", "Increase rail snap range and highlight compatible rails.");
        Add(Azure, Utility, "trajectory_lens", "Trajectory Lens", Continuous,
            "Show the predicted landing point for 2 s.", "Update the landing projection and flag unsafe ground.");
        Add(Azure, Utility, "cryo_lock", "Cryo Lock", Continuous,
            "Disable the nearest electrical hazard for 3 s.", $"Suppress electrical hazards within {RideUnits.Distance(65)} until the rider passes.");

        Add(Solar, Offense, "chain_lightning", "Chain Lightning", Pulse,
            "Light hit on the nearest enemy. Jump twice, losing 25% per jump.", "Each pulse jumps up to twice, losing 25% damage per jump.");
        Add(Solar, Offense, "velocity_cannon", "Velocity Cannon", Distance,
            "Fire one bolt. Faster riding or grinding increases damage.", $"Fire every {RideUnits.Distance(100)}. Faster riding or grinding hits harder.", distance: 100);
        Add(Solar, Offense, "static_discharge", "Static Discharge", PerTarget,
            "Touch an enemy within 1.5 s to shock it and nearby enemies.", "Deliver one heavy shock per enemy touched each trick.");
        Add(Solar, Defense, "mirror_coil", "Mirror Coil", Reactive,
            "For 1.5 s, block and reflect the next direct hit.", "Shield and reflect one direct hit every 0.75 s. Environmental damage bypasses it.", interval: 0.75f);
        Add(Solar, Defense, "flash_step", "Flash Step", Continuous,
            "Evade for 0.2 s (max 0.6 s). All guaranteed evades share 0.3 s recovery.", "Gain 25 percentage points of dodge above normal riding speed.");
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
            $"Earn 5% Ultimate charge for the next {RideUnits.Distance(120)} of uninterrupted travel.",
            $"Earn 2% charge per {RideUnits.Distance(100)}, capped at 12% per trick.", distance: 100);
        Add(Solar, Utility, "relay", "Relay", Continuous,
            "Shorten other non-Relay submodule cooldowns by 0.5 s.", "Other non-Relay submodule cooldowns recover 25% faster.");

        Add(Lumen, Offense, "prism_beam", "Prism Beam", Continuous,
            "Pierce a line of enemies at full damage with 20% extra range.", "Track the nearest enemy. The beam pierces at full damage.");
        Add(Lumen, Offense, "judgment_mark", "Judgment Mark", Pulse,
            "Mark the nearest enemy for 3 s. Hit it again to detonate.", "Favor unmarked targets. Hit within 3 s to detonate.");
        Add(Lumen, Offense, "halo_blades", "Halo Blades", Continuous,
            "Fan blades at up to three enemies. Strong against airborne targets.", "Orbit close to the rider. Keep enemies inside for repeated cuts.");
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
            "Hunt the lowest HP percentage. Deal 2.5× damage below 30% HP.", "Pulse at the most wounded enemy. Deal 2.5× damage below 30% HP.");
        Add(Umbra, Offense, "gravity_well", "Gravity Well", Continuous,
            "Pull enemies together for 1 s. Deal up to five hits while they stay inside.", "Pull and damage enemies just ahead of the board.");
        Add(Umbra, Offense, "void_rupture", "Void Rupture", PerTarget,
            "Burst at close range. Damage rises as hull HP falls.", "Pulse on each new enemy contact. Damage rises as hull HP falls.");
        Add(Umbra, Defense, "siphon_veil", "Siphon Veil", Reactive,
            "Repair hull HP equal to 20% of the damage dealt by the next trick hit.", "Convert 8% of trick damage into repairs, up to 10% of max hull HP per second.");
        Add(Umbra, Defense, "phase_skin", "Phase Skin", Continuous,
            "Ignore enemy body contact for 0.4 s. Terrain and bullets stay solid.", "Pass through enemies while retaining contact attacks.");
        Add(Umbra, Defense, "dread_field", "Dread Field", Continuous,
            "Lower nearby enemies' outgoing damage by 30% for 2 s.", "Nearby enemies deal 20% less damage inside the field.");
        Add(Umbra, Movement, "shadow_dash", "Shadow Dash", PerTarget,
            $"Dash up to {RideUnits.Distance(60)}, stopping at terrain or rail ends.", "Burst forward on passing each new enemy.");
        Add(Umbra, Movement, "slipstream", "Slipstream", Continuous,
            "Pull toward the nearest enemy ahead, stopping short of contact.", "Accelerate when closing on a visible enemy ahead.");
        Add(Umbra, Movement, "ghost_descent", "Ghost Descent", Continuous,
            "Cancel falling speed. Shares one air lift per jump with Updraft and Blast Lift.", "Slow descent and improve lateral repositioning while descending.");
        Add(Umbra, Utility, "threat_fade", "Threat Fade", Continuous,
            "Break enemy locks and reduce detection range for 2 s.", "Reduce enemy detection range and aim accuracy.");
        Add(Umbra, Utility, "null_signal", "Null Signal", PerTarget,
            "Interrupt the nearest enemy's telegraphed attack.", "Delay each nearby enemy's next attack once per trick.");
        Add(Umbra, Utility, "entropy_tag", "Entropy Tag", Continuous,
            "Curse the nearest enemy for 3 s to take 20% more damage from other effects.", "Nearby enemies take 12% more damage from other effects. Identical curses refresh.");
    }
}
