using System;
using System.Collections.Generic;

internal sealed class EffectTimers
{
    private readonly Dictionary<string, (float Value, float Until)> _buffs = new();
    private readonly Dictionary<string, float> _cooldowns = new();
    public float Clock { get; private set; }
    public IEnumerable<KeyValuePair<string, (float Value, float Until)>> Buffs => _buffs;
    public IEnumerable<KeyValuePair<string, float>> Cooldowns => _cooldowns;
    public float Cooldown(string id) => _cooldowns.GetValueOrDefault(id);
    public void StartCooldown(string id, float seconds) => _cooldowns[id] = seconds;
    public void Advance(float dt) => Clock += dt;

    public void Recharge(float dt, float relay = 0, float shield = 0)
    {
        foreach (var (id, left) in _cooldowns)
        {
            if (left <= 0) continue;
            float speed = 1 + relay + (id == "hardlight_shield" ? shield : 0);
            _cooldowns[id] = Math.Max(0, left - dt * speed);
        }
    }

    public float Value(string id) => _buffs.TryGetValue(id, out var b) && b.Until > Clock ? b.Value : 0;
    public void Store(string id, float value, float duration, bool weakened)
    {
        float until = Clock + duration;
        if (_buffs.TryGetValue(id, out var prior) && prior.Until > Clock)
        {
            if (weakened && value < prior.Value) return;
            value = Math.Max(prior.Value, value);
            until = Math.Max(prior.Until, until);
        }
        _buffs[id] = (value, until);
    }

    public float Consume(string id)
    {
        float value = Value(id);
        _buffs.Remove(id);
        return value;
    }

    public void Clear()
    {
        // Other systems use this clock for absolute deadlines.
        _buffs.Clear();
        _cooldowns.Clear();
    }
}
