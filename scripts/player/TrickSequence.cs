using System;
using System.Collections.Generic;
using System.Linq;

// Repeat power follows consecutive starts until touchdown. Combo scoring times completed tricks.
internal sealed class TrickSequence
{
    private int _key;
    private string _instance;
    private float _comboTime;
    private bool _extended;
    private float _turn;
    private int _turnFacing;
    private readonly List<string> _names = new();
    public IReadOnlyList<string> Names => _names;
    public string Summary { get; private set; } = "";
    public int AirTricks { get; private set; }
    public int AirFlips { get; private set; }
    public float LandingCharge => .15f * AirTricks + .025f * AirTricks * (AirTricks - 1);
    public float Power { get; private set; } = 1;
    // At 20 starter damage an uncapped geometric decay never reaches 40 HP.
    public float NextPower => _instance == null ? 1 : Math.Max(.25f,Power * .5f);
    public int RepeatSlot => _instance == null ? -1 : _key == -1 ? 1 : _key + 1;

    public void Start(int key, string instance)
    {
        Power = instance == _instance ? NextPower : 1;
        _instance = instance;
        _key = key;
    }

    public void ResetRepeat()
    {
        _instance = null;
        Power = 1;
    }

    // Only steering contributes. Keep the unwrapped sweep through ±π and
    // remember which way the rider faced before countersteering changed travel.
    public string Turn(float radians, int facing)
    {
        if (radians == 0) return "";
        if (_turn == 0 || _turn * radians < 0)
        {
            _turn = 0;
            _turnFacing = facing;
        }
        _turn += radians;
        if (Math.Abs(_turn) < MathF.Tau - .00001f) return "";
        string name = _turn * _turnFacing > 0 ? "Front flip" : "Backflip";
        _turn = MathF.CopySign(Math.Max(0, Math.Abs(_turn) - MathF.Tau), _turn);
        _turnFacing = facing;
        return name;
    }

    // An assist can unwind part of the sweep, but cannot earn a turn.
    public void CorrectTurn(float radians)
    {
        if (_turn * radians < 0)
            _turn = MathF.CopySign(Math.Max(0, Math.Abs(_turn) - Math.Abs(radians)), _turn);
    }

    public void CompleteAirFlip(string name, float seconds)
    {
        AirFlips++;
        // A rider rotation renews the combo without spending a trick slot,
        // changing repeat power or adding a second mastery/landing reward.
        Complete(name, seconds, false);
    }

    public void ResetTurn() => _turn = 0;

    public void ResetAirFlips()
    {
        ResetTurn();
        AirFlips = 0;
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
        // The timer can expire halfway through a turn. Contact and
        // interruptions reset that physical sweep separately.
        AirFlips = 0;
        AirTricks = 0;
        _extended = false;
        _comboTime = 0;
        _names.Clear();
        Summary = "";
    }
}
