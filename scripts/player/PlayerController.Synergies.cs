using Godot;
using System.Collections.Generic;

public partial class PlayerController
{
    private readonly ComboChain _chain = new();
    private TrickBonuses _bonuses;
    private readonly List<(string Text, float Until)> _synergyNotices = new();
    internal bool PracticeFeedback { get; set; }
    private float _firstHit;

    private void ResetSynergies()
    {
        _chain.Clear();
        _bonuses = default;
        _synergyNotices.Clear();
    }

    internal int SynergyRevision => _chain.Revision;
    // Gear bonuses lock on start. A rotation can finish during a trick, so
    // sample its multiplier at dispatch, including each new channel pulse.
    private SocketBonus LiveBonus(TrickTrigger slot) => _bonuses[slot] with { AirFlips = AirFlips };

    internal TrickBonuses SocketBonuses(ModuleInstance item, bool active)
    {
        if (item?.Trick == null || item.ModuleType == ModuleType.Ultimate) return default;
        var bonuses = active ? _bonuses : _chain.Preview(item);
        if (AirFlips == 0) return bonuses;
        SocketBonus For(TrickTrigger slot) => item.Trick.Slots.ContainsKey(slot)
            ? bonuses[slot] with { AirFlips = AirFlips } : default;
        return new(For(TrickTrigger.OnStart), For(TrickTrigger.During), For(TrickTrigger.OnComplete));
    }

    private static bool GrantsGrace(string id) =>
        id is "phase_skin" or "safety_net" or "purge" or "momentum_bank" or "threat_fade";

    // Channels stop before recovery/exit. Grant the tail only after a successful
    // completion, using the same locked bonus and repeat power as the channel.
    private void FinishAssistance(ModuleInstance host)
    {
        var part = host.Trick.Slots[TrickTrigger.During];
        if (!GrantsGrace(part.ActiveId)) return;
        var bonus = LiveBonus(TrickTrigger.During);
        float seconds = bonus.Grace(_sequence.Power);
        float strength = Output(host.ModuleType, part);
        if (host.ModuleType == ModuleType.Grab) strength *= 1 + Mathf.Min(1, _normal.Time);
        bool bank = part.ActiveId == "momentum_bank";
        Store(bank ? "momentum" : part.ActiveId, bank ? Mathf.Min(3, strength) : 1, seconds);
        Notice(part.Active, bonus, $"+{seconds:0.###} s grace");
    }

    private void Notice(SubmoduleActive active, SocketBonus bonus, string change)
    {
        string text = PracticeFeedback ? $"{active.Name}   {change}   ·   {bonus.Sources}"
            : bonus.AirFlips > 0 ? $"{active.Name}   ×{bonus.Factor:0.##} power"
            : $"{active.Name}   +{bonus.Percent}% synergy";
        _synergyNotices.Insert(0, (text, _clock + (PracticeFeedback ? 3 : 1.4f)));
        if (_synergyNotices.Count > (PracticeFeedback ? 3 : 1)) _synergyNotices.RemoveAt(_synergyNotices.Count - 1);
    }

    // Use the first direct hit before HP rounding, including the actual target's
    // modifiers and crit roll. Deferred effects show their stored output instead.
    private void AnnounceSynergy(SubmoduleActive a, float power, bool held, SocketBonus bonus)
    {
        if (held && GrantsGrace(a.Id)) return;
        if (!PracticeFeedback) { Notice(a, bonus, ""); return; }
        string Scale(float value, string unit, float cap = float.PositiveInfinity, float existing = 0)
        {
            float from = Mathf.Min(cap, existing + value), to = Mathf.Min(cap, existing + value * bonus.Factor);
            string limited = existing + value * bonus.Factor > cap ? " (limit)" : "";
            return $"{from:0.##} → {to:0.##}{unit}{limited}";
        }
        string Range(float pixels) => Scale(RideUnits.Meters(pixels), " m");
        string change = a.Id switch
        {
            _ when _firstHit > 0 => Scale(_firstHit / bonus.Factor, " damage"),
            "purge" or "ghost_descent" when !held => $"+{bonus.Grace(_sequence.Power):0.###} s grace",
            "momentum_bank" => Scale(2, " s"),
            "hardlight_shield" => Scale(_capacity * (held ? .15f : .2f) * power * (1 + Stats["shield_capacity"]), " HP"),
            "adaptive_shell" => Scale(_capacity * (held ? .05f * (1 + Stats["shield_recharge"]) : .12f)
                * power * (1 + Stats["shield_capacity"]), held ? " HP/s" : " HP"),
            "heat_screen" => Range((held ? 45 : 80) * power),
            "flash_step" when held => Scale(25 * power, "% dodge", 35, 100 * Stats["dodge"]),
            "flash_step" => Scale(.2f * power, " s", MaxEvadeSeconds),
            "phase_skin" => Scale(.4f * power, " s"),
            "safety_net" => Scale(1.5f * power, " s"),
            "reclaimer" when held => Scale(30 * power, "% chance", 100, 100 * Stats["extra_crate_material"]),
            "cold_snap" when held => Scale(35 * power, "% slow", 85),
            "kiln_plating" => Scale((held ? 35 : 60) * power, "% reduction", 90),
            "sanctuary" => Scale((held ? 20 : 40) * power, "% reduction", 90),
            "dread_field" => Scale((held ? 20 : 30) * power, "% reduction", 80),
            "combo_keeper" when held => Scale(35 * power, "% slower", 90),
            "target_lock" when held => Range(Stats.TargetRange),
            "prospector" when held => Range(260),
            "trajectory_lens" when held => Scale(1.6f, " s"),
            "survey_pulse" when held => Range(320),
            "thermal_scan" when held => Range(250 * power),
            "cryo_lock" when held => Range(65 * power),
            "thermal_scan" or "survey_pulse" or "reclaimer" => Scale(4 * power, " s"),
            "prospector" => Scale(5 * power, " s"),
            "target_lock" or "cryo_lock" => Scale(3 * power, " s"),
            "trajectory_lens" or "threat_fade" => Scale(2 * power, " s"),
            "salvage_magnet" => Range((held ? 25 : 75) * power * (1 + Stats["pickup_radius"])) + " added",
            "breach_charge" => Range((held ? 40 : 80) * power * (1 + Stats["break_radius"])),
            "rail_magnet" => Scale(65 * power, "% extra reach"),
            "softfall" when !held => Scale(35, "% recovery saved"),
            "softfall" => Scale(25 * power, "% reduction", 90),
            "capacitor_guard" => Scale(3, "% charge/HP"),
            _ => Scale(power * 100, " output", a.Role == SubmoduleRole.Movement ? 300 : float.PositiveInfinity)
        };
        Notice(a, bonus, change);
    }
}
