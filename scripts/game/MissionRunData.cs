using System.Collections.Generic;

public sealed class MissionRunData
{
    // Optional visual override for the entire patrol, including reinforcements.
    internal RobotPaint? RobotColors { get; set; }
    public bool Practice { get; set; }
    internal bool Prologue { get; init; }
    internal bool TrainingDeck => Practice && !Prologue && Race == null;
    internal GhostRace? Race;
    internal readonly RideStyle Style = new();
    internal int SignalSteps;
    internal bool SignalAnswered;
    internal double RideSeconds;
    public int PerfectCount, LongestCombo;
    public bool BossPerfect;
    public MissionGoal Goal { get; set; }
    public int Power { get; set; }
    public int Sector { get; set; }
    public int MineralBonus => Power == 0 ? 0 : (int)System.Math.Sqrt(Power / 100d);
    public bool CampaignObjective { get; set; }
    internal bool OnApproach, ExplorationReward;
    internal string StageLabel = "";
    internal int Target => MissionRoute.Targets(Goal,DifficultyTier,OnApproach);
    internal string Brief => MissionRoute.Brief(Goal,DifficultyTier,OnApproach);
    public bool Finale { get; set; }
    public bool Undamaged { get; set; }
    public bool Opening { get; set; }
    public int AreaIndex { get; set; } = -1;
    internal bool ArrivalPending;
    public bool FirstVisit { get; set; }
    public int GearBudget { get; set; }
    public int GearRolled { get; set; }
    public List<GearItem> Cargo { get; } = new();
    public List<SubmoduleItem> Parts { get; } = new();
    // Bindings may point at unbanked cargo. Only extraction commits them.
    internal readonly Dictionary<int,string> TrickChanges = new();
    internal readonly Dictionary<ModuleType,string?> EquipmentChanges = new();
    public int Tuners { get; set; }
    public MissionRoute Route { get; set; } = null!;
    internal const int FullTip = 5;
    public int CourierTip { get; set; } = FullTip;
    internal int BasePay => OnApproach ? 0 : MissionRoute.Reward(Goal, DifficultyTier);
    public int Reward => BasePay + (Goal == MissionGoal.Courier && !OnApproach ? CourierTip : 0);
    public bool HasBoss => MissionRoute.Guardian(Goal);
    public string DiscoveryId { get; set; } = string.Empty;

    public long RunSeed { get; set; }

    public string MissionTitle { get; set; } = "Industrial Test Run";

    public string ThemeLabel { get; set; } = "Industrial";

    public string PaletteKey { get; set; } = "industrial";

    public float GravityScale { get; set; } = 1.0f;

    public float EnemyDensity { get; set; } = 1.0f;
    internal int PatrolRank { get; set; }

    public float PickupDensity { get; set; } = 1.0f;

    public float HazardDensity { get; set; } = 0.5f;

    public int MaterialTarget { get; set; } = 4;

    public MineralType PrimaryMineral { get; set; } = MineralType.Cinder;

    public MineralType SecondaryMineral { get; set; } = MineralType.Solar;

    // A relay refines the barren world's second seam. Industrial salvage on a
    // wreck or station still comes from the cargo manifest.
    internal MineralType? LocalMineral(Biome zone) => !Route.Planet ? null : zone switch
    {
        Biome.Barrens => PrimaryMineral,
        Biome.Outpost => SecondaryMineral,
        _ => MissionRoute.Regions[(int)zone].Mineral
    };

    public int DifficultyTier { get; set; } = 1;

    public string LevelTemplateId { get; set; } = "industrial_01";

    public List<MissionModifierType> Modifiers { get; set; } = new();

    public string GetModifierSummary()
    {
        return Modifiers.Count > 0 ? string.Join(", ", Modifiers) : "None";
    }

    public static MissionRunData CreateFallback()
    {
        return new MissionRunData { Route = new MissionRoute(new DiscoveryRecord(), 0) };
    }
}
