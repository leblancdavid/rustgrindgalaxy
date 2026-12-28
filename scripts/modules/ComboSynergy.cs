using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using static SynergyKind;
using static MineralTier;

// Persistent IDs. Append new patterns; a roll belongs to the physical host.
public enum SynergyKind
{
    Resonance, Catalyst, Spectrum, Handoff, Counterattack, HoldFast, CleanExit,
    Stockpile, Variety, Encore, Closer, HeadStart, FullCharge, SecondWind, RailTransfer, Attunement
}

public sealed record ComboSynergy(SynergyKind Kind, MineralType? Source = null, MineralType? Center = null,
    MineralTier Reach = Focus, ModuleType? Family = null)
{
    public const int Cap = 50;
    public const float GripSeconds = .35f;
    private const int TrickChance = 5, OllieChance = 25;
    private const int PentadPower = 180, ConvergencePower = 350;
    private static readonly ModuleType[] Families = [ModuleType.Flip, ModuleType.Grab, ModuleType.Grind];
    private static readonly SynergyKind[] Launches = [HeadStart, FullCharge, SecondWind, RailTransfer];

    [JsonIgnore] public string Name => Kind switch
    {
        HoldFast => "Hold Fast", CleanExit => "Clean Exit", HeadStart => "Head Start",
        FullCharge => "Full Charge", SecondWind => "Second Wind", RailTransfer => "Rail Transfer",
        Attunement => $"{Family} attunement",
        _ => Kind.ToString()
    };
    [JsonIgnore] public int Percent => Kind switch
    {
        Resonance or FullCharge or Closer => 15, Catalyst or Counterattack => 20, Spectrum => 8,
        Handoff or Variety or HeadStart => 12, Stockpile or Attunement => 10, Encore or RailTransfer => 30,
        HoldFast or CleanExit or SecondWind => 25, _ => throw new ArgumentOutOfRangeException()
    };
    [JsonIgnore] internal bool Payoff => Kind is Stockpile or Variety or Encore or Closer;
    [JsonIgnore] internal bool SingleUse => Kind is Counterattack or HoldFast or CleanExit or HeadStart or SecondWind or RailTransfer or Attunement;

    public bool Covers(MineralType mineral) => Reach == Convergence ||
        Center is { } center && MineralWheel.Includes(center, Reach, mineral);

    internal bool TargetsFamily(ModuleType type)
    {
        if (type is ModuleType.Ollie or ModuleType.Ultimate) return false;
        return Kind switch
        {
            Handoff => type == Family,
            HeadStart or CleanExit or SecondWind => type != ModuleType.Grind,
            RailTransfer => type == ModuleType.Grind,
            _ => true
        };
    }

    internal bool Targets(ModuleType type, TrickTrigger slot, SubmoduleItem part) => TargetsFamily(type) && Kind switch
    {
        Resonance or Catalyst or Spectrum or FullCharge => Covers(part.Mineral),
        Counterattack => part.Active.Role == SubmoduleRole.Offense,
        Attunement => part.Active.Role == RiderGear.Role(Family.Value),
        Closer => slot == TrickTrigger.OnComplete,
        _ => true
    };

    public bool ValidFor(ModuleType type)
    {
        if (Kind == Attunement)
            return RiderGear.Supports(type) && Family == type && Source.HasValue && Enum.IsDefined(Source.Value) &&
                !Center.HasValue && Reach == Focus;
        if (!Enum.IsDefined(Kind) || Reach is < Focus or > Convergence ||
            Source.HasValue && !Enum.IsDefined(Source.Value) || Center.HasValue && !Enum.IsDefined(Center.Value) ||
            Family.HasValue && !Families.Contains(Family.Value)) return false;
        if (type != ModuleType.Ollie && !Families.Contains(type) || Launches.Contains(Kind) != (type == ModuleType.Ollie))
            return false;
        if ((Kind is Resonance or Catalyst or Spectrum) != Source.HasValue ||
            (Kind is not (Handoff or Stockpile) && Family.HasValue)) return false;
        return Kind switch
        {
            Resonance => Center == Source,
            Catalyst => Center.HasValue && Center != Source && Reach == Focus,
            Spectrum => Center == MineralWheel.Opposite(Source.Value) && Reach == Pentad,
            Handoff => Family.HasValue && Family != type && !Center.HasValue && Reach == Focus,
            Stockpile when Family.HasValue => !Center.HasValue && Reach == Focus,
            Stockpile or FullCharge => Center.HasValue == (Reach != Convergence),
            _ => !Center.HasValue && Reach == Focus && (Kind != HoldFast || type == ModuleType.Grab)
                && (Kind != CleanExit || type == ModuleType.Grind)
        };
    }

    public static bool HasRole(TrickModule trick, SubmoduleRole role) =>
        trick.Slots.Values.Any(s => s.Active.Role == role);

    internal bool CanAttune(ModuleInstance item) => Kind == Attunement && item?.Trick != null &&
        TargetsFamily(item.ModuleType) && item.Trick.Slots.Values.Any(p => p.Mineral == Source);

    // Re-check removable requirements every time the item is inspected or used.
    public string Missing(TrickModule trick, TrickTrigger? removing = null, PlayerLoadout loadout = null)
    {
        if (Kind == Attunement)
        {
            if (loadout == null) return "";
            var kit = loadout.GetAllModules();
            if (!kit.Any(CanAttune)) return $"{Source} socket on a flip, grab or grind";
            var role = RiderGear.Role(Family.Value);
            return kit.Any(m => m?.Trick != null && TargetsFamily(m.ModuleType) && HasRole(m.Trick,role))
                ? "" : $"{role} socket on a flip, grab or grind";
        }
        if (Source.HasValue && !trick.Slots.Any(s => s.Key != removing && s.Value.Mineral == Source)) return $"{Source} socket";
        if (Kind == Counterattack && !trick.Slots.Any(s => s.Key != removing && s.Value.Active.Role == SubmoduleRole.Defense))
            return "Defense socket";
        if (Kind == Closer && (removing == TrickTrigger.OnComplete || !trick.Slots.ContainsKey(TrickTrigger.OnComplete)))
            return "Complete socket";
        return "";
    }

    private string Group => Reach == Convergence ? "Convergence (all minerals)" :
        $"{Center} {Reach}" + (Reach == Focus ? "" : $" ({string.Join(", ", MineralWheel.Order.Where(Covers))})");

    public string Describe(TrickModule trick, PlayerLoadout loadout = null)
    {
        string rule = Kind switch
        {
            Resonance or Catalyst => $"Finish this {Source} trick → later {Group} effects",
            Spectrum => $"Finish this {Source} trick → {Center} Pentad (all except {Source})",
            Handoff => $"Finish this trick → later {Family} tricks",
            Counterattack => "Finish with Defense installed → Offense effects on the next trick with Offense",
            HoldFast => $"Grip for {GripSeconds:0.##} s and finish → next trick",
            CleanExit => "Finish this grind in the green → next flip or grab",
            Stockpile => $"Per earlier {Family?.ToString() ?? Group} trick → this trick (max 3)",
            Variety => "Per other family completed → this trick (max 2)",
            Encore => "Finish this, then one different trick → return to this trick",
            Closer => "Per earlier trick → Complete socket (max 3)",
            HeadStart => "Take off → first flip or grab",
            FullCharge => $"Fully charge an ollie → later {Group} effects",
            SecondWind => "After takeoff → second aerial trick",
            RailTransfer => "Ollie out of a completed grind → next grind",
            Attunement => $"Finish a trick with {Source} → next trick with {RiderGear.Role(Family.Value)} boosts those sockets once per combo",
            _ => throw new ArgumentOutOfRangeException()
        };
        string missing = Missing(trick,loadout:loadout);
        return $"{Name}  +{Percent}%  ·  {rule}" + (missing == "" ? "" : $"\nInactive · needs {missing}");
    }

    public static ComboSynergy? Roll(ModuleType type, TrickModule trick, int power, Random rng)
    {
        if (type != ModuleType.Ollie && (!Families.Contains(type) || trick is not { Slots.Count: > 0 })) return null;
        if (rng.Next(100) >= (type == ModuleType.Ollie ? OllieChance : TrickChance)) return null;
        MineralTier RollReach()
        {
            int roll = rng.Next(100);
            if (power >= ConvergencePower)
                return roll < 5 ? Convergence : roll < 25 ? Pentad : roll < 60 ? Triad : Focus;
            if (power >= PentadPower)
                return roll < 10 ? Pentad : roll < 40 ? Triad : Focus;
            return roll < 25 ? Triad : Focus;
        }
        ComboSynergy GroupRoll(SynergyKind kind)
        {
            var reach = RollReach();
            return new(kind, Center: reach == Convergence ? null : MineralWheel.Order[rng.Next(6)], Reach: reach);
        }
        if (type == ModuleType.Ollie)
        {
            var launch = Launches[rng.Next(Launches.Length)];
            return launch == FullCharge ? GroupRoll(launch) : new(launch);
        }
        var options = new List<SynergyKind> { Resonance, Catalyst, Handoff, Stockpile, Variety, Encore };
        if (power >= PentadPower) options.Add(Spectrum);
        if (type == ModuleType.Grab) options.Add(HoldFast);
        if (type == ModuleType.Grind) options.Add(CleanExit);
        if (HasRole(trick, SubmoduleRole.Defense)) options.Add(Counterattack);
        if (trick.Slots.ContainsKey(TrickTrigger.OnComplete)) options.Add(Closer);
        var kind = options[rng.Next(options.Count)];
        var minerals = trick.Slots.Values.Select(s => s.Mineral).Distinct().ToArray();
        var source = minerals[rng.Next(minerals.Length)];
        return kind switch
        {
            Resonance => new(kind, source, source, RollReach()),
            Catalyst => new(kind, source, MineralWheel.Order.Where(m => m != source).ElementAt(rng.Next(5))),
            Spectrum => new(kind, source, MineralWheel.Opposite(source), Pentad),
            Handoff => new(kind, Family: Families.Where(f => f != type).ElementAt(rng.Next(2))),
            Stockpile => rng.Next(2) == 0 ? new(kind, Family: Families[rng.Next(3)]) : GroupRoll(kind),
            _ => new(kind)
        };
    }
}
