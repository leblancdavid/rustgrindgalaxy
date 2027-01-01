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
    internal static readonly string[] Paints = ["Original","Glacier","Solar flare","Wild orchid","Verdigris","Cherry","Midnight","Starlight"];
    internal static readonly string[] Trails = ["Mineral","Mint","Ember","Ultraviolet","Lime","Rose","Ion blue","Gold"];
    internal static readonly int[] Unlock = [0,1,3,6,12,24,48,72];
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
    internal const int MovingJump = 80;
    internal static string FreestyleHint => $"Land tricks after {RideUnits.Distance(MovingJump)}";
    private readonly List<int> _air = new();
    private readonly StyleRecords _ride = new();
    private float _airTime, _rail;
    private float? _takeoff;
    private bool _hit;
    private int _shortJumps, _rails, _linePoints;
    private int _manualPoints, _manualTricks;
    private string _manualLine = "";
    internal int LinkedTricks { get; private set; }
    internal float RailDistance => _rail;
    private string _railName = "";
    internal int BestPoints { get; private set; }
    internal string BestLine { get; private set; } = "";
    internal string LastAward { get; private set; } = "";
    internal int Score { get; private set; }
    internal int Chain => _air.Count;
    internal string ChainText => string.Join("  +  ",_air.TakeLast(2).Select(StyleRecords.Name)) + (Chain>1 ? $"   ×{Chain}" : "");
    internal string Grade => Score switch { >=1200 => "S", >=700 => "A", >=350 => "B", >=100 => "C", _ => "D" };
    internal string Record { get; private set; } = "";
    internal string Distances => $"{_ride.AirSeconds:0.00}s air   ·   {RideUnits.Distance(_ride.RailPixels)} rail";
    internal string Summary => $"STYLE  {Grade}   /   {Score:N0} pts   ·   {Distances}";
    internal void Clear()
    {
        _air.Clear();
        _linePoints = _rails = 0;
        _railName = "";
        _hit = false;
    }
    internal void ResetTravel()
    {
        BreakManual();
        _takeoff = null;
        _airTime = _rail = 0;
        _hit = false;
        _rails = _linePoints = 0;
        _railName = "";
    }
    internal void Hit() => _hit = true;
    internal void BreakManual()
    {
        _manualPoints = _manualTricks = 0;
        _manualLine = "";
    }
    internal float Travel(float x) => Math.Abs(x - (_takeoff ?? x));
    internal void Tick(PlayerController rider,float dt)
    {
        // A rider can hover indefinitely between a warship's gravity gates.
        if (rider.IsDead || rider.IsRecovering || rider.BoostersActive) { ResetTravel(); return; }
        if (rider.IsOnFloor() || rider.IsGrinding)
        {
            _ride.AirSeconds = Math.Max(_ride.AirSeconds,_airTime);
            _airTime = 0;
            _takeoff = rider.Position.X;
            if (!rider.IsGrinding && Chain==0) Clear();
        }
        // Only count the rider's jumps. Ignore arrival and respawn drops.
        else if (_takeoff.HasValue) _airTime += dt;
    }
    internal string Complete(int id)
    {
        _air.Add(id);
        return ChainText;
    }
    private void Track(int id,int amount,bool master)
    {
        _ride.Best[id] = Math.Max(amount,_ride.Best.GetValueOrDefault(id));
        if (master) _ride.Mastered.Add(id);
    }
    private void Award(int points, string combo)
    {
        Score += points;
        _linePoints += points;
        if (_linePoints <= BestPoints) return;
        BestPoints = _linePoints;
        BestLine = combo;
    }
    // Movement is measured from the last supporting surface, not accumulated
    // velocity. A fall, teleport or changing keys cannot refresh repeat credit.
    internal bool Land(bool perfect, float travel, float speed, bool manual = false)
    {
        if (Chain==0) return false;
        foreach (var id in _air) Track(id,Chain,perfect);
        int points = 100*Chain + 50*(Chain-1) + (perfect ? 75 : 0);
        bool moving = travel>=MovingJump;
        string moves = string.Join(" → ",_air.Select(StyleRecords.Name));
        if (!moving) BreakManual();
        LinkedTricks = _manualTricks + Chain;
        if (moving)
        {
            _shortJumps = 0;
            int steps = (_air.Exists(id => id!=_air[0]) ? 1 : 0) + (_rails>0 ? 2 : 0) +
                (_hit ? 1 : 0) + (Math.Abs(speed)>=225 ? 1 : 0) + (_manualTricks>0 ? 1 : 0);
            points = points*(4+steps)/4;
            LastAward = steps>0 ? $"×{1+steps*.25f:0.##}   +{points}" : $"+{points}";
            if (_hit) moves += " + hit";
        }
        else
        {
            points = _shortJumps>=3 ? 0 : Math.Min(225,points) >> _shortJumps;
            _shortJumps = Math.Min(3,_shortJumps+1);
            LastAward = _shortJumps==1 ? $"+{points}" : $"+{points}   ·   Ride farther";
        }
        // Only the new jump scores. The previous jump joins the best-line
        // comparison without repeating mastery, damage or objective credit.
        if (_railName.Length>0) moves = $"{_railName} → {moves}";
        if (_manualTricks>0)
        {
            _linePoints += _manualPoints;
            moves = $"{_manualLine} → Manual → {moves}";
        }
        Award(points,moves);
        if (moving && manual)
        {
            _manualPoints = _linePoints;
            _manualTricks = LinkedTricks;
            _manualLine = moves.Length <= 60 ? moves : $"{LinkedTricks} tricks";
        }
        else BreakManual();
        return moving;
    }
    internal void StartRail() => _rail = 0;
    internal void RailBonus(int points,string name) => Award(points,name);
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
        int points = Math.Min(500,pixels/2);
        if (pixels>=MovingJump)
        {
            _rails++;
            if (_rails>1) points += 100;
            _railName = _rails>1 ? $"{_rails} rails" : id<0 ? "Grind" : StyleRecords.Name(id);
        }
        Award(points,_railName.Length>0 ? _railName : "Grind");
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
