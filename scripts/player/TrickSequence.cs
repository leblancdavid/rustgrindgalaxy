using System;
using System.Collections.Generic;
using System.Linq;

// Repeat power counts starts. A landing combo counts completions, with a separate expiry.
internal sealed class TrickSequence
{
    private int _key;
    private string _instance;
    private float _repeatTime, _comboTime;
    private bool _extended;
    private readonly List<string> _names = new();
    public IReadOnlyList<string> Names => _names;
    public string Summary { get; private set; } = "";
    public int AirTricks { get; private set; }
    public float LandingCharge => .15f * AirTricks + .025f * AirTricks * (AirTricks - 1);
    public float Power { get; private set; } = 1;
    // At 20 starter damage an uncapped geometric decay never reaches 40 HP.
    public float NextPower => _repeatTime > 0 ? Math.Max(.25f,Power * .5f) : 1;
    public int RepeatSlot => _repeatTime <= 0 ? -1 : _key == -1 ? 1 : _key + 1;

    public void Start(int key, float seconds, string instance)
    {
        Power = instance == _instance ? NextPower : 1;
        _instance = instance;
        _key = key;
        _repeatTime = seconds;
    }

    public void TickRepeat(float dt)
    {
        if (_repeatTime > 0) _repeatTime -= dt;
    }

    public void ResetRepeat()
    {
        _repeatTime = 0;
        Power = 1;
    }

    public void Complete(string name, float seconds, bool aerial)
    {
        if (string.IsNullOrWhiteSpace(name)) return;
        if (aerial) AirTricks++;
        _names.Add(name);
        _comboTime = Math.Max(_comboTime, seconds);
        Summary = string.Join(", ", _names.GroupBy(n => n)
            .Select(group => group.Count() == 1 ? group.Key : $"{group.Key} x{group.Count()}"));
    }

    public bool Expired(float dt, float keeper) =>
        _comboTime > 0 && (_comboTime -= dt * Math.Max(.1f, 1 - keeper)) <= 0;

    public void Extend(float seconds)
    {
        if (_extended) return;
        _extended = true;
        _comboTime += seconds;
    }

    public void ClearCombo()
    {
        AirTricks = 0;
        _extended = false;
        _comboTime = 0;
        _names.Clear();
        Summary = "";
    }
}
