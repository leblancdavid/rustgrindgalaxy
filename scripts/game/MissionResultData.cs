using System.Collections.Generic;
using System.Linq;

public sealed class MissionResultData
{
    internal RideStyle Style;
    internal string DiscoveryId;
    internal int AreaIndex;
    internal string Failure = "";
    internal string StageLabel = "";
    internal string NextStage = "";
    internal bool ExplorationReward;
    internal readonly List<string> NewMedals = new();
    public string Progress { get; set; } = "";
    public string Transmission { get; set; } = "";
    public string RideSummary { get; set; } = "";
    public bool Opening { get; set; }
    public IReadOnlyList<GearItem> Gear { get; set; } = System.Array.Empty<GearItem>();
    public IReadOnlyList<SubmoduleItem> Parts { get; set; } = System.Array.Empty<SubmoduleItem>();
    public bool Succeeded { get; set; }

    public string MissionTitle { get; set; } = string.Empty;

    public string ThemeLabel { get; set; } = string.Empty;

    public int DifficultyTier { get; set; }

    public int MaterialTarget { get; set; }
    public int Scrap { get; set; }
    public int ScrapReward { get; set; }
    public MineralType PrimaryMineral { get; set; }
    public int MineralBonus { get; set; }
    public MineralType DrillMineral { get; set; }
    public int DrillYield { get; set; }
    public int CarriedTuners { get; set; }
    public int RewardTuners { get; set; }

    public int TotalCollected { get; set; }

    public List<MissionModifierType> Modifiers { get; set; } = new();

    public Dictionary<string, int> CollectedMinerals { get; set; } = new();

    public string SummaryText
    {
        get
        {
            var parts = CollectedMinerals
                .Where(entry => entry.Value > 0)
                .Select(entry => $"{entry.Key}:{entry.Value}")
                .ToList();

            return parts.Count > 0 ? string.Join(" ", parts) : "None";
        }
    }

    public string ModifierSummary => Modifiers.Count > 0 ? string.Join(", ", Modifiers) : "None";
}
