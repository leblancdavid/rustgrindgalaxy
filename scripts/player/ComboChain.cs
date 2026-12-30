using System;
using System.Collections.Generic;
using System.Linq;
using static SynergyKind;

internal readonly record struct SocketBonus(int SynergyPercent, string Setup, int AirFlips = 0)
{
    // Rolled synergies have their own cap. Each full rider turn adds one
    // more copy of that output, before the individual ability's limits.
    public int Percent => (100 + SynergyPercent) * (1 + AirFlips) - 100;
    public string Sources => AirFlips == 0 ? Setup :
        (SynergyPercent == 0 ? "" : Setup + ", ") + $"Air flip ×{1 + AirFlips}";
    public float Factor => 1 + Percent / 100f;
    public float Grace(float repeatPower) => Math.Min(.3f, Percent / 100f) * repeatPower;
}

internal readonly record struct TrickBonuses(SocketBonus Start, SocketBonus During, SocketBonus Complete)
{
    public int Peak => Math.Max(Start.Percent, Math.Max(During.Percent, Complete.Percent));
    public int Mask => (Start.Percent > 0 ? 1 : 0) | (During.Percent > 0 ? 2 : 0) | (Complete.Percent > 0 ? 4 : 0);
    public SocketBonus this[TrickTrigger slot] => slot switch
    {
        TrickTrigger.OnStart => Start, TrickTrigger.During => During, _ => Complete
    };
}

// Shares the lifetime of the landing combo. Repeat power still counts starts
// independently. History refers to physical modules, even across shared bindings.
internal sealed class ComboChain
{
    private readonly List<ModuleInstance> _completed = new();
    private readonly HashSet<string> _granted = new();
    private readonly List<ComboSynergy> _setups = new();
    private int _aerials, _takeoffAerials;
    public int Revision { get; private set; }

    public void Clear()
    {
        _completed.Clear();
        _granted.Clear();
        _setups.Clear();
        _aerials = _takeoffAerials = 0;
        Revision++;
    }

    public void Takeoff(ModuleInstance ollie, bool charged, bool completedGrind)
    {
        if (ollie?.Synergy is not { } s || s.Kind == FullCharge && !charged ||
            s.Kind == RailTransfer && !completedGrind || !_granted.Add(ollie.InstanceId)) return;
        _takeoffAerials = _aerials;
        _setups.Add(s);
        Revision++;
    }

    public void Complete(ModuleInstance item, float gripSeconds = 0, bool balanced = false, PlayerLoadout loadout = null)
    {
        if (item == null || item.ModuleType is ModuleType.Ollie or ModuleType.Ultimate) return;
        _completed.Add(item);
        if (item.ModuleType != ModuleType.Grind) _aerials++;
        Revision++;
        if (loadout != null && item.Trick != null)
            foreach (var piece in loadout.Worn)
                if (piece.Synergy is { } rule && rule.CanAttune(item) && _granted.Add(piece.InstanceId))
                    _setups.Add(rule);
        if (item.Synergy is not { Payoff: false } s || s.Missing(item.Trick) != "" ||
            s.Kind == HoldFast && gripSeconds + .00001f < ComboSynergy.GripSeconds ||
            s.Kind == CleanExit && !balanced || !_granted.Add(item.InstanceId)) return;
        _setups.Add(s);
    }

    private bool Ready(ComboSynergy s) => s.Kind != SecondWind || _aerials > _takeoffAerials;

    public TrickBonuses Start(ModuleInstance item)
    {
        var bonuses = Preview(item);
        if (item == null || item.ModuleType is ModuleType.Ollie or ModuleType.Ultimate) return bonuses;
        // Spend only after all three sockets have seen the same history.
        for (int i = _setups.Count - 1; i >= 0; i--)
        {
            var s = _setups[i];
            if (!s.SingleUse || !Ready(s)) continue;
            // An empty Practice trick still spends a next-trick bonus. Counterattack
            // specifically waits for a trick with an offensive socket.
            if (s.Kind is Counterattack or Attunement)
            {
                var role = s.Kind == Counterattack ? SubmoduleRole.Offense : RiderGear.Role(s.Family.Value);
                if (item.Trick == null || !ComboSynergy.HasRole(item.Trick, role)) continue;
            }
            else if (!s.TargetsFamily(item.ModuleType)) continue;
            _setups.RemoveAt(i);
            Revision++;
        }
        return bonuses;
    }

    private int Stacks(ComboSynergy s, ModuleInstance item) => s.Kind switch
    {
        Stockpile => Math.Min(3, _completed.Count(previous => s.Family.HasValue
            ? previous.ModuleType == s.Family : previous.Trick?.Slots.Values.Any(p => s.Covers(p.Mineral)) == true)),
        Variety => _completed.Select(m => m.ModuleType).Distinct().Count(t => t != item.ModuleType),
        Encore => _completed.Count >= 2 && _completed[^2].InstanceId == item.InstanceId &&
            _completed[^1].InstanceId != item.InstanceId ? 1 : 0,
        Closer => Math.Min(3, _completed.Count),
        _ => 0
    };

    public TrickBonuses Preview(ModuleInstance item)
    {
        if (item?.Trick is not { } trick || item.ModuleType == ModuleType.Ultimate) return default;
        var payoff = item.Synergy;
        int stacks = payoff is { Payoff: true } ? Stacks(payoff, item) : 0;
        if (_setups.Count == 0 && stacks == 0) return default;
        SocketBonus For(TrickTrigger slot)
        {
            if (!trick.Slots.TryGetValue(slot, out var part)) return default;
            int total = 0;
            string sources = "";
            void Add(ComboSynergy s, int count)
            {
                int value = s.Percent * count;
                sources += (total == 0 ? "" : ", ") + $"{s.Name} +{value}%";
                total += value;
            }
            foreach (var s in _setups)
            {
                if (!Ready(s) || !s.Targets(item.ModuleType, slot, part)) continue;
                Add(s, 1);
            }
            if (stacks > 0 && payoff.Targets(item.ModuleType, slot, part)) Add(payoff, stacks);
            if (total > ComboSynergy.Cap) sources += $" · capped at {ComboSynergy.Cap}%";
            return total == 0 ? default : new(Math.Min(total, ComboSynergy.Cap), sources);
        }
        return new(For(TrickTrigger.OnStart), For(TrickTrigger.During), For(TrickTrigger.OnComplete));
    }
}
