using System;
using System.Collections.Generic;
using System.Linq;

// Personal records belong to a slot. IDs follow catalog variants, independent
// of the instance, its sockets, name, and the key the rider used.
public sealed class StyleRecords
{
    public Dictionary<int,int> Best { get; set; } = new();
    public HashSet<int> Mastered { get; set; } = new();
    public float AirSeconds { get; set; }
    public int RailPixels { get; set; }
    public int HighScore { get; set; }
    public int Paint { get; set; }
    public int Trail { get; set; }
    internal static readonly string[] Paints = ["Original","Glacier","Solar flare","Wild orchid"];
    internal static readonly string[] Trails = ["Mineral","Mint","Ember","Ultraviolet"];
    internal static readonly int[] Unlock = [0,1,3,6];
    internal int Available => Unlock.Count(n => n<=Mastered.Count);
    internal static int Id(ModuleType type,int variant) => (int)type*100+variant;
    internal static bool Valid(int id) => (ModuleType)(id/100) is ModuleType.Flip or ModuleType.Grab or ModuleType.Grind &&
        id%100 < TrickModule.Count((ModuleType)(id/100));
    internal static string Name(int id) => TrickModule.Technique((ModuleType)(id/100),id%100).Name;
    internal bool IsValid() => Best != null && Mastered != null && Best.All(p => Valid(p.Key) && p.Value>0) &&
        Mastered.All(id => Best.TryGetValue(id,out int best) && ((ModuleType)(id/100)!=ModuleType.Grind || best>=RideStyle.LongGrind)) &&
        float.IsFinite(AirSeconds) && AirSeconds>=0 && RailPixels>=0 && HighScore>=0 &&
        Paint>=0 && Paint<Available && Trail>=0 && Trail<Available;
}

internal sealed class RideStyle
{
    internal const int LongGrind = 300;
    private readonly List<int> _air = new();
    private readonly StyleRecords _ride = new();
    private float _airTime, _rail;
    private bool _hadSupport;
    internal int Score { get; private set; }
    internal int Chain => _air.Count;
    internal string Grade => Score switch { >=1200 => "S", >=700 => "A", >=350 => "B", >=100 => "C", _ => "D" };
    internal string Record { get; private set; } = "";
    internal string Distances => $"{_ride.AirSeconds:0.00}s air   ·   {RideUnits.Distance(_ride.RailPixels)} rail";
    internal string Summary => $"STYLE  {Grade}   /   {Score:N0} pts   ·   {Distances}";
    internal void Clear() => _air.Clear();
    internal void ResetTravel()
    {
        _hadSupport = false;
        _airTime = _rail = 0;
    }
    internal void Tick(PlayerController rider,float dt)
    {
        // A rider can hover indefinitely between a warship's gravity gates.
        if (rider.IsDead || rider.IsRecovering || rider.BoostersActive) { ResetTravel(); return; }
        if (rider.IsOnFloor() || rider.IsGrinding)
        {
            _ride.AirSeconds = Math.Max(_ride.AirSeconds,_airTime);
            _airTime = 0;
            _hadSupport = true;
        }
        // A drop from the shuttle or a respawn beacon isn't a landed jump.
        else if (_hadSupport) _airTime += dt;
    }
    internal string Complete(int id)
    {
        _air.Add(id);
        return string.Join("  +  ",_air.TakeLast(2).Select(StyleRecords.Name)) + (Chain>1 ? $"   ×{Chain}" : "");
    }
    private void Track(int id,int amount,bool master)
    {
        _ride.Best[id] = Math.Max(amount,_ride.Best.GetValueOrDefault(id));
        if (master) _ride.Mastered.Add(id);
    }
    internal void Land(bool perfect)
    {
        foreach (var id in _air) Track(id,Chain,perfect);
        Score += 100*Chain + 50*Math.Max(0,Chain-1) + (perfect ? 75 : 0);
    }
    internal float RailDistance => _rail;
    internal void StartRail() => _rail = 0;
    internal void RailBonus(int points) => Score += points;
    internal bool Grind(float distance)
    {
        float before = _rail;
        _rail += distance;
        return before<LongGrind && _rail>=LongGrind;
    }
    internal int FinishRail(int id)
    {
        int pixels = (int)_rail;
        _rail = 0;
        if (pixels<=0) return 0;
        if (id>=0) Track(id,pixels,pixels>=LongGrind);
        Score += Math.Min(500,pixels/2);
        _ride.RailPixels = Math.Max(_ride.RailPixels,pixels);
        return pixels;
    }
    internal void Bank(StyleRecords saved)
    {
        int previous = saved.Available;
        int count = saved.Mastered.Count;
        saved.Mastered.UnionWith(_ride.Mastered);
        int newBests = 0;
        foreach (var (id,amount) in _ride.Best)
            if (amount>saved.Best.GetValueOrDefault(id)) { saved.Best[id] = amount; newBests++; }
        var improvements = new List<string>();
        for (int i=previous;i<saved.Available;i++) improvements.Add($"Unlocked {StyleRecords.Paints[i]} + {StyleRecords.Trails[i]}");
        if (saved.Mastered.Count>count) improvements.Add($"{saved.Mastered.Count-count} mastered");
        if (newBests>0) improvements.Add($"{newBests} trick PB");
        if (Score>saved.HighScore) improvements.Add("Best style");
        if (_ride.RailPixels>saved.RailPixels) improvements.Add("Best grind");
        if (_ride.AirSeconds>saved.AirSeconds) improvements.Add("Best air");
        Record = string.Join("   /   ",improvements);
        saved.AirSeconds = Math.Max(saved.AirSeconds,_ride.AirSeconds);
        saved.RailPixels = Math.Max(saved.RailPixels,_ride.RailPixels);
        saved.HighScore = Math.Max(saved.HighScore,Score);
    }
}
