using System.Collections.Generic;

public sealed class GameData
{
    public sealed class Outfit
    {
        public Dictionary<ModuleType,string> Equipment { get; set; } = new();
        public Dictionary<int,string> Keys { get; set; } = new();
    }
    public Dictionary<int,Outfit> Presets { get; set; } = new();
    public HashSet<string> Favorites { get; set; } = new();
    public HashSet<string> Locked { get; set; } = new();
    public int CampaignVersion { get; set; }
    public int Sector { get; set; }
    public int Objective { get; set; }
    public int Prestige { get; set; }
    public int BestPowerCleared { get; set; }
    public int Reactor { get; set; }
    public int Armor { get; set; }
    public int Core { get; set; }
    public int Drills { get; set; }
    public string DrillSite { get; set; } = "";
    public int DrillTrips { get; set; }
    public List<string> Medals { get; set; } = new();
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
    public double RideSeconds { get; set; }

    public int FailedMissionCount { get; set; }

    public int ProbeLaunchCount { get; set; }

    public int Scrap { get; set; }
    public int HullLevel { get; set; }
    public int OllieLevel { get; set; }
    public int MiningShipLevel { get; set; }
    public string ExpeditionDestination { get; set; } = "";
    public int ExpeditionReadyAt { get; set; }
    public int ExpeditionYield { get; set; }
}
