// Index within a discovery is the permanent landing coordinate. Never reroll on a retry.
public sealed class LandingArea
{
    // Goal stays the permanent assignment and Arcade course. Charts made
    // before staged missions go straight to that assignment.
    public MissionGoal Goal { get; set; }
    public MissionGoal[] Approach { get; set; } = [];
    public int StagesCleared { get; set; }
    [System.Text.Json.Serialization.JsonIgnore] public bool OnApproach => StagesCleared < Approach.Length;
    [System.Text.Json.Serialization.JsonIgnore] public MissionGoal CurrentGoal => OnApproach ? Approach[StagesCleared] : Goal;
    internal string StageLabel => Approach.Length == 0 || Clears > 0 ? "" : $"Stage {StagesCleared+1}/{Approach.Length+1}";
    public int Visits { get; set; }
    public int Clears { get; set; }
    public double BestSeconds { get; set; }
    public long? TrialSeed { get; set; }
    public bool TrialOpening { get; set; }
    public bool TrialBiomePassages { get; set; }
    public bool TrialGravityDrop { get; set; }
    public bool TrialExpandedRoute { get; set; }
    public bool TrialNewCrossings { get; set; }
    public bool TrialMineralRails { get; set; }
    public int TrialSignal { get; set; }
    public TrialRecord Trial { get; set; }
}

public sealed class DiscoveryRecord
{
    public LandingArea[] Areas { get; set; }
    public int Sector { get; set; }
    public int MinPower { get; set; }
    public int MaxPower { get; set; }
    public int Clears { get; set; }
    public string Id { get; set; } = string.Empty;

    public long Seed { get; set; }

    public long CreatedAtUnix { get; set; }

    public string DisplayName { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public ProbeTier ProbeTier { get; set; }

    public DestinationType DestinationType { get; set; }

    public EnvironmentTheme EnvironmentTheme { get; set; }

    public int DifficultyTier { get; set; } = 1;

    public MineralType PrimaryMineral { get; set; } = MineralType.Cinder;

    public MineralType SecondaryMineral { get; set; } = MineralType.Solar;

    internal bool IsPlanet => DestinationType is DestinationType.Planet or DestinationType.MineralWorld
        or DestinationType.BarrenPlanet;
    internal int ChartSeed => (int)(Seed ^ (Seed >> 32));

    // Old charts rolled any two minerals. Keep the main deposit and any valid
    // neighbor. Use the chart seed so loading a slot and replaying it agree.
    internal void AlignDeposits()
    {
        if (!IsPlanet) return;
        if (MineralWheel.Distance(PrimaryMineral,SecondaryMineral) != 1)
            SecondaryMineral = MineralWheel.Neighbor(PrimaryMineral,(ChartSeed & 1) == 0);
    }

    internal MineralType? ThirdMineral =>
        DestinationType is DestinationType.Planet or DestinationType.MineralWorld && (ChartSeed & 2) != 0
            ? MineralWheel.Neighbor(PrimaryMineral,SecondaryMineral != MineralWheel.Neighbor(PrimaryMineral,true))
            : null;

    internal string Deposits => $"{PrimaryMineral} / {SecondaryMineral}" +
        (ThirdMineral is { } third ? $" / {third}" : "");

    public int TimesVisited { get; set; }

    public bool IsUnlocked { get; set; } = true;
}
