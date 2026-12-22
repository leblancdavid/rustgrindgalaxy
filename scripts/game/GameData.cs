using System.Collections.Generic;

public sealed class GameData
{
    public List<GearItem> Inventory { get; set; } = new();
    public List<GearItem> StarterTricks { get; set; } = TrickModule.Starters();
    public List<SubmoduleItem> Loose { get; set; } = new();
    public Dictionary<MineralType, int> Plasma { get; set; } = new();
    public bool WorkshopUnlocked { get; set; }
    public int Extractors { get; set; }
    public int Installers { get; set; }
    public int Tuners { get; set; }
    public Dictionary<ModuleType, string> Equipped { get; set; } = new();
    public Dictionary<int, string> FlipKeys { get; set; } = new();
    public Dictionary<int, string> TrickKeys { get; set; } = new();
    public List<DiscoveryRecord> Discoveries { get; set; } = new();

    public Dictionary<string, int> RecoveredMinerals { get; set; } = new();

    public int CompletedMissionCount { get; set; }

    public int FailedMissionCount { get; set; }

    public int ProbeLaunchCount { get; set; }

    public int Scrap { get; set; }
    public int HullLevel { get; set; }
    public int OllieLevel { get; set; }
}
