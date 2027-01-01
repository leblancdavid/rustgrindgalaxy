using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;

public sealed class GameData : IJsonOnDeserialized
{
    public StyleRecords Style { get; set; } = new();
    public TrialRecord Daily { get; set; }
    public sealed class Outfit
    {
        public Dictionary<ModuleType,string> Equipment { get; set; } = new();
        public Dictionary<int,string> Keys { get; set; } = new();
    }
    public Dictionary<int,Outfit> Presets { get; set; } = new();
    public HashSet<string> Favorites { get; set; } = new();
    public HashSet<string> Locked { get; set; } = new();
    public string PinnedChip { get; set; } = "";
    public int CampaignVersion { get; set; }
    // Missing in older slots, which already start aboard ship.
    public bool ProloguePending { get; set; }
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
    [JsonConverter(typeof(MineralConverter))]
    public Dictionary<MineralType, BigInteger> RecoveredMinerals { get; set; } = new();
    [JsonIgnore] public BigInteger TotalMinerals => RecoveredMinerals.Values.Aggregate(BigInteger.Zero, (sum, value) => sum + value);

    // Old saves may list these balances in either order. Merge once, after both
    // have loaded, and omit the retired currency from saves and rollback snapshots.
    [JsonPropertyName("Plasma"), JsonConverter(typeof(MineralConverter))]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Dictionary<MineralType, BigInteger>? LegacyPlasma { get; set; }

    void IJsonOnDeserialized.OnDeserialized()
    {
        if (RecoveredMinerals == null) throw new JsonException("Missing mineral stock.");
        if (LegacyPlasma == null) return;
        foreach (var (mineral, amount) in LegacyPlasma)
            RecoveredMinerals[mineral] = RecoveredMinerals.GetValueOrDefault(mineral) + amount;
        LegacyPlasma = null;
    }

    // Keep the existing integer JSON format for old slots, replays and transaction snapshots.
    private sealed class MineralConverter : JsonConverter<Dictionary<MineralType, BigInteger>>
    {
        public override Dictionary<MineralType, BigInteger> Read(ref Utf8JsonReader reader, System.Type type, JsonSerializerOptions options)
        {
            var values = JsonSerializer.Deserialize<Dictionary<MineralType, JsonElement>>(ref reader, options);
            var result = new Dictionary<MineralType, BigInteger>();
            foreach (var (mineral, value) in values)
            {
                if (!System.Enum.IsDefined(mineral) || !BigInteger.TryParse(value.GetRawText(),
                    NumberStyles.None, CultureInfo.InvariantCulture, out var amount)) throw new JsonException("Invalid mineral stock.");
                result.Add(mineral, amount);
            }
            return result;
        }

        public override void Write(Utf8JsonWriter writer, Dictionary<MineralType, BigInteger> values, JsonSerializerOptions options)
        {
            writer.WriteStartObject();
            foreach (var (mineral, amount) in values)
            {
                writer.WritePropertyName(mineral.ToString());
                writer.WriteRawValue(amount.ToString(CultureInfo.InvariantCulture));
            }
            writer.WriteEndObject();
        }
    }
    public bool WorkshopUnlocked { get; set; }
    public int Extractors { get; set; }
    public int Installers { get; set; }
    public int Tuners { get; set; }
    public Dictionary<ModuleType, string> Equipped { get; set; } = new();
    public Dictionary<int, string> FlipKeys { get; set; } = new();
    public Dictionary<int, string> TrickKeys { get; set; } = new();
    public List<DiscoveryRecord> Discoveries { get; set; } = new();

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
