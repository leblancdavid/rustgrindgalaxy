using System;
using System.Collections.Generic;
using System.Linq;

public sealed class RiderStats
{
    private readonly Dictionary<string, float> _values = new();
    public float this[string id] => _values.GetValueOrDefault(id);
    public static float Limit(string id) => id switch
    {
        "dodge" => .35f, "critical_chance" => .60f, "trick_speed" => .50f, "life_leech" => .15f,
        "cooldown_time" or "damage_taken" => .50f, _ => .85f
    };
    public void Resolve(PlayerLoadout loadout)
    {
        _values.Clear();
        foreach (var host in loadout.GetAllModules().Where(m => m.Trick != null))
            foreach (var sub in host.Trick.Slots.Values)
                foreach (var roll in sub.Passives)
                    _values[roll.Id] = Math.Clamp(this[roll.Id] + (float)(sub.Upgraded(roll) *
                        (host.ModuleType == ModuleType.Ultimate ? TrickModule.UltimatePassive : 1)) / 100,
                        -Limit(roll.Id), Limit(roll.Id));
    }
}
