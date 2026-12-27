using System;
using System.Collections.Generic;
using System.Linq;

public sealed class RiderStats
{
    public record Contribution(ModuleInstance Host, TrickTrigger Slot, SubmoduleItem Item, decimal Percent);
    private readonly Dictionary<string, List<Contribution>> _sources = new();
    private readonly Dictionary<string, decimal> _totals = new();
    public IEnumerable<Contribution> Sources(string id) => _sources.TryGetValue(id, out var list) ? list : Array.Empty<Contribution>();
    public float Raw(string id) => (float)(_totals.GetValueOrDefault(id) / 100);
    public float this[string id] => Math.Clamp(Raw(id), -Limit(id), Limit(id));
    public float TargetRange => SubmoduleCatalog.TargetRange * (1 + this["target_range"]);
    internal float BurstRadius(float reach) => SubmoduleCatalog.NearbyRange * reach * (1 + this["explosion_radius"]);
    public float ComboSeconds => 2 * (1 + this["combo_duration"]);
    public float BufferSeconds => .2f * (1 + this["trick_buffer"]);
    public float DamageBonus(MineralType? mineral) => this["all_damage"] + ElementBonus(mineral);
    public float ElementBonus(MineralType? mineral) => mineral switch
    {
        MineralType.Cinder => this["cinder_damage"], MineralType.Verdant => this["verdant_damage"],
        MineralType.Azure => this["azure_damage"], MineralType.Solar => this["solar_damage"],
        MineralType.Lumen => this["lumen_damage"], MineralType.Umbra => this["umbra_damage"], _ => 0
    };
    public float Reduction(bool grinding, bool airborne, bool bullet, bool contact, bool lowLife) =>
        Math.Min(.5f, -this["damage_taken"] - (grinding ? this["grind_damage_taken"] : airborne ? this["air_damage_taken"] : 0)
            - (bullet ? this["projectile_damage_taken"] : contact ? this["contact_damage_taken"] : 0)
            - (lowLife ? this["low_life_damage_taken"] : 0));
    public static float Limit(string id) => id switch
    {
        "dodge" => .35f, "critical_chance" => .60f, "trick_speed" => .50f, "life_leech" => .15f,
        "cooldown_time" or "damage_taken" => .50f, _ => .85f
    };
    public void Resolve(PlayerLoadout loadout)
    {
        _totals.Clear();
        _sources.Clear();
        foreach (var host in loadout.GetAllModules().Where(m => m.Trick != null))
            foreach (var (slot, sub) in host.Trick.Slots)
                foreach (var roll in sub.Passives)
                {
                    decimal value = sub.Upgraded(roll) * (host.ModuleType == ModuleType.Ultimate ? TrickModule.UltimatePassive : 1);
                    _totals[roll.Id] = _totals.GetValueOrDefault(roll.Id) + value;
                    if (!_sources.TryGetValue(roll.Id, out var list)) _sources[roll.Id] = list = new();
                    list.Add(new(host, slot, sub, value));
                }
    }
}
