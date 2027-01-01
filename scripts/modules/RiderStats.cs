using System;
using System.Collections.Generic;
using System.Linq;

public sealed class RiderStats
{
    public record Contribution(ModuleInstance Host, TrickTrigger? Slot, SubmoduleItem? Item, PassiveRoll Roll, decimal Percent)
    {
        public MineralType Mineral => Item?.Mineral ?? Host.Gear?.Mineral ?? Host.CategoryMinerals[0];
    }
    private readonly Dictionary<string, List<Contribution>> _sources = new();
    private readonly Dictionary<string, decimal> _totals = new();
    public IEnumerable<Contribution> Sources(string id) => _sources.TryGetValue(id, out var list) ? list : Array.Empty<Contribution>();
    internal bool Contributes(string hostId) => _sources.Values.Any(list => list.Exists(s => s.Host.InstanceId == hostId));
    public float Raw(string id) => (float)(_totals.GetValueOrDefault(id) / 100);
    public float this[string id]
    {
        get
        {
            float raw = Raw(id);
            if (raw == 0) return 0;
            float cap = Limit(id);
            return Math.Clamp(raw, -cap, cap);
        }
    }
    public float TargetRange => SubmoduleCatalog.TargetRange * (1 + this["target_range"]);
    internal float BurstRadius(float reach) => SubmoduleCatalog.NearbyRange * reach * (1 + this["explosion_radius"]);
    public float ComboSeconds => 2 * (1 + this["combo_duration"]);
    public float BufferSeconds => .2f * (1 + this["trick_buffer"]);
    public float GripBuildSeconds => 1 / (1 + this["grip_buildup"]);
    public float DamageBonus(MineralType? mineral) => this["all_damage"] + ElementBonus(mineral);
    public float ElementBonus(MineralType? mineral) => mineral switch
    {
        MineralType.Cinder => this["cinder_damage"], MineralType.Verdant => this["verdant_damage"],
        MineralType.Azure => this["azure_damage"], MineralType.Solar => this["solar_damage"],
        MineralType.Lumen => this["lumen_damage"], MineralType.Umbra => this["umbra_damage"], _ => 0
    };
    public float FamilyDamage(ModuleType family) => family switch
    {
        ModuleType.Flip => this["flip_damage"], ModuleType.Grab => this["grab_damage"],
        ModuleType.Grind => this["grind_damage"], ModuleType.Ultimate => this["ultimate_damage"], _ => 0
    };
    public float TrickSpeed(ModuleType family) => Math.Min(Limit("trick_speed"), this["trick_speed"] + (family switch
    {
        ModuleType.Flip => this["flip_trick_speed"], ModuleType.Grab => this["grab_trick_speed"],
        ModuleType.Grind => this["grind_trick_speed"], _ => 0
    }));
    public float Reduction(bool grinding, bool airborne, bool bullet, bool contact, bool lowLife,
        bool explosion = false, bool fast = false, bool near = false, bool flyer = false, bool healthy = false,
        bool airFlip = false) =>
        Math.Min(Limit("damage_taken"), -this["damage_taken"] - (grinding ? this["grind_damage_taken"] : airborne ? this["air_damage_taken"] : 0)
            - (bullet ? this["projectile_damage_taken"] : contact ? this["contact_damage_taken"] : 0)
            - (lowLife ? this["low_life_damage_taken"] : healthy ? this["healthy_damage_taken"] : 0)
            - (explosion ? this["blast_damage_taken"] : 0) - (fast ? this["high_speed_damage_taken"] : 0)
            - (near ? this["near_damage_taken"] : 0) - (flyer ? this["flyer_damage_taken"] : 0)
            - (airFlip ? this["air_flip_guard"] : 0));
    public static float Limit(string id) => PassiveCatalog.Get(id).Limit;
    public bool TimedUltimate { get; private set; }
    public void Resolve(PlayerLoadout loadout)
    {
        _totals.Clear();
        _sources.Clear();
        TimedUltimate = loadout.Ultimate?.Trick?.Slots.GetValueOrDefault(TrickTrigger.During)?.Active.TimedAttack == true;
        void Add(Contribution source)
        {
            string id = source.Roll.Id;
            _totals[id] = _totals.GetValueOrDefault(id) + source.Percent;
            if (!_sources.TryGetValue(id, out var list)) _sources[id] = list = new();
            list.Add(source);
        }
        foreach (var host in loadout.GetAllModules())
        {
            if (host.OllieBonus is { } jump)
                Add(new(host, null, null, jump, jump.Value));
            if (host?.Gear is { } gear)
                foreach (var roll in gear.Passives)
                    Add(new(host, null, null, roll, gear.Scaled(roll)));
            if (host?.Trick == null) continue;
            foreach (var (slot, sub) in host.Trick.Slots)
                foreach (var roll in sub.PassivesFor(host.ModuleType))
                {
                    decimal value = sub.FittedValue(roll,host.ModuleType);
                    Add(new(host, slot, sub, roll, value));
                }
        }
    }
}
