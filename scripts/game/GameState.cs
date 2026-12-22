using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

public partial class GameState : Node
{
    private static readonly string SavePath = OS.GetCmdlineUserArgs().Contains("--mission-smoke")
        ? "user://mission-smoke.json" : "user://savegame.json";

    private readonly DiscoveryGenerator _generator = new();
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        WriteIndented = true,
    };

    public GameData Data { get; private set; } = new();

    public MissionRunData? ActiveMission { get; private set; }

    public MissionResultData? LastMissionResult { get; private set; }

    public override void _Ready()
    {
        LoadData();
        EnsureRecoveredMineralKeys();
    }

    public IReadOnlyList<DiscoveryRecord> GetDiscoveries()
    {
        return Data.Discoveries
            .OrderByDescending(discovery => discovery.CreatedAtUnix)
            .ToList();
    }

    public DiscoveryRecord GenerateDiscovery(ProbeTier probeTier)
    {
        var discovery = _generator.GenerateDiscovery(probeTier);
        Data.Discoveries.Add(discovery);
        Data.ProbeLaunchCount += 1;
        SaveData();
        return discovery;
    }

    public DiscoveryRecord? GetDiscovery(string discoveryId)
    {
        return Data.Discoveries.FirstOrDefault(discovery => discovery.Id == discoveryId);
    }

    public bool PrepareMission(string discoveryId)
    {
        var discovery = GetDiscovery(discoveryId);
        if (discovery == null)
        {
            return false;
        }

        discovery.TimesVisited += 1;
        ActiveMission = _generator.CreateMissionRun(discovery);
        SaveData();
        return true;
    }

    public enum Upgrade { Hull, Ollie }
    public const int MaxLevel = 5;
    public int Level(Upgrade upgrade) => upgrade == Upgrade.Hull ? Data.HullLevel : Data.OllieLevel;
    public int Cost(Upgrade upgrade) => 4 + Level(upgrade) * 3;
    public bool CanUpgrade(Upgrade upgrade) => ActiveMission == null && Level(upgrade) < MaxLevel
        && Data.Scrap + GetTotalRecoveredMinerals() >= Cost(upgrade);

    public void Purchase(Upgrade upgrade)
    {
        if (!CanUpgrade(upgrade)) return;
        var spent = Math.Min(Cost(upgrade), Data.Scrap);
        Data.Scrap -= spent;
        var remaining = Cost(upgrade) - spent;
        foreach (var key in Data.RecoveredMinerals.Keys.OrderByDescending(k => Data.RecoveredMinerals[k]).ToArray())
        {
            var amount = Math.Min(remaining, Data.RecoveredMinerals[key]);
            Data.RecoveredMinerals[key] -= amount;
            remaining -= amount;
            if (remaining == 0) break;
        }
        if (upgrade == Upgrade.Hull) Data.HullLevel++;
        else Data.OllieLevel++;
        SaveData();
    }

    public void CompleteActiveMission(IReadOnlyDictionary<MineralType, int> collectedMinerals, int scrap)
    {
        if (ActiveMission == null)
        {
            return;
        }

        LastMissionResult = CreateMissionResult(true, collectedMinerals);
        LastMissionResult.Scrap = scrap;
        Data.Scrap += scrap;

        foreach (var entry in collectedMinerals)
        {
            var key = entry.Key.ToString();
            Data.RecoveredMinerals[key] = Data.RecoveredMinerals.GetValueOrDefault(key) + entry.Value;
        }

        Data.CompletedMissionCount += 1;
        ActiveMission = null;
        SaveData();
    }

    public void FailActiveMission()
    {
        if (ActiveMission == null)
        {
            return;
        }

        LastMissionResult = CreateMissionResult(false, new Dictionary<MineralType, int>());

        Data.FailedMissionCount += 1;
        ActiveMission = null;
        SaveData();
    }

    public void ClearLastMissionResult()
    {
        LastMissionResult = null;
    }

    public int GetTotalRecoveredMinerals()
    {
        EnsureRecoveredMineralKeys();
        return Data.RecoveredMinerals.Values.Sum();
    }

    public string GetRecoveredMineralSummary()
    {
        EnsureRecoveredMineralKeys();

        var parts = Data.RecoveredMinerals
            .Where(entry => entry.Value > 0)
            .Select(entry => $"{entry.Key}:{entry.Value}")
            .ToList();

        return parts.Count > 0 ? string.Join(" ", parts) : "None";
    }

    private void LoadData()
    {
        if (FileAccess.FileExists(SavePath) == false)
        {
            Data = new GameData();
            SaveData();
            return;
        }

        try
        {
            using var file = FileAccess.Open(SavePath, FileAccess.ModeFlags.Read);
            var json = file.GetAsText();
            Data = JsonSerializer.Deserialize<GameData>(json, _jsonOptions) ?? new GameData();
        }
        catch (Exception exception)
        {
            GD.PushWarning($"Failed to load save data: {exception.Message}");
            Data = new GameData();
        }
    }

    private void SaveData()
    {
        EnsureRecoveredMineralKeys();

        try
        {
            var json = JsonSerializer.Serialize(Data, _jsonOptions);
            using var file = FileAccess.Open(SavePath, FileAccess.ModeFlags.Write);
            file.StoreString(json);
        }
        catch (Exception exception)
        {
            GD.PushWarning($"Failed to save data: {exception.Message}");
        }
    }

    private void EnsureRecoveredMineralKeys()
    {
        foreach (var mineral in Enum.GetValues<MineralType>())
        {
            var key = mineral.ToString();
            if (Data.RecoveredMinerals.ContainsKey(key) == false)
            {
                Data.RecoveredMinerals[key] = 0;
            }
        }
    }

    private MissionResultData CreateMissionResult(bool succeeded, IReadOnlyDictionary<MineralType, int> collectedMinerals)
    {
        var mission = ActiveMission ?? MissionRunData.CreateFallback();
        var dictionary = collectedMinerals.ToDictionary(entry => entry.Key.ToString(), entry => entry.Value);

        return new MissionResultData
        {
            Succeeded = succeeded,
            MissionTitle = mission.MissionTitle,
            ThemeLabel = mission.ThemeLabel,
            DifficultyTier = mission.DifficultyTier,
            MaterialTarget = mission.MaterialTarget,
            TotalCollected = collectedMinerals.Values.Sum(),
            Modifiers = new List<MissionModifierType>(mission.Modifiers),
            CollectedMinerals = dictionary,
        };
    }
}
