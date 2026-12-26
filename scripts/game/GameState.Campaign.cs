using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class GameState
{
    private static bool LegacyFixture => OS.GetCmdlineUserArgs().Contains("--mission-smoke")
        && !OS.GetCmdlineUserArgs().Contains("--campaign");
    private static GameData FreshCampaign() => new() { CampaignVersion = 1, StarterTricks = TrickModule.CampaignKit() };

    public bool StartNewCampaign()
    {
        if (_unreadable || ActiveMission != null || SaveError.Length != 0) return false;
        var path = ProjectSettings.GlobalizePath(SavePath);
        try
        {
            System.IO.File.Copy(path, $"{path}.{DateTime.UtcNow:yyyyMMdd-HHmmss-fff}.bak");
        }
        catch (Exception error)
        {
            GD.PushWarning($"Campaign backup failed: {error.Message}");
            return false;
        }
        var previous = Data;
        Data = FreshCampaign();
        SaveData();
        if (SaveError.Length == 0)
        {
            GearFound = 0;
            LastMissionResult = null;
            return true;
        }
        Data = previous;
        return false;
    }
    public int Power => Campaign.Rating(Data, Loadout());
    public bool IsObjective(DiscoveryRecord site, MissionGoal goal) =>
        !Campaign.Gate(Data) && site.Sector == Data.Sector && goal == Campaign.Goal(Data);

    public bool CanLaunch(DiscoveryRecord site, MissionGoal goal) =>
        Data.CampaignVersion == 0 || (Data.CompletedMissionCount > 0 || goal == MissionGoal.Extraction)
        && (goal != MissionGoal.Boss || site.Sector < Data.Sector || Data.Objective >= Campaign.Objectives - 1);

    public int ContractPower(DiscoveryRecord site, MissionGoal goal) =>
        Campaign.Finished(Data) && IsObjective(site, goal) ? Campaign.Challenge(Data) : Campaign.MissionPower(site,goal);

    private void BeginContract(DiscoveryRecord site, MissionRunData run)
    {
        run.Power = ContractPower(site, run.Goal);
        run.Sector = site.Sector;
        switch (run.Sector)
        {
            case 0:
                if (!run.Modifiers.Contains(MissionModifierType.RichVeins)) run.Modifiers.Add(MissionModifierType.RichVeins);
                break;
            case 1: run.GravityScale *= .85f; break;
            case 2: run.EnemyDensity *= 1.4f; break;
            case 3: run.HazardDensity = Math.Max(.8f,run.HazardDensity); break;
            case 4:
                if (!run.Modifiers.Contains(MissionModifierType.UnstableRails)) run.Modifiers.Add(MissionModifierType.UnstableRails);
                break;
        }
        run.CampaignObjective = IsObjective(site,run.Goal);
        run.Finale = site.Sector == Campaign.Last && run.Goal == MissionGoal.Boss;
        run.Opening = Data.CompletedMissionCount == 0 && run.Goal == MissionGoal.Extraction;
        run.GearBudget = Campaign.Budget(run.Power, new Random((int)run.RunSeed));
        if (run.Opening)
        {
            run.Route = new MissionRoute(site,run.RunSeed,true);
            run.Modifiers.Clear();
            run.GravityScale = 1;
        }
        if (run.Goal == MissionGoal.Boss)
            run.MissionTitle = $"{Campaign.Guardians[site.Sector]} · {site.DisplayName}";
    }

    private string RollCargo(MissionRunData run, bool extracting = false)
    {
        if (run.GearRolled >= run.GearBudget) return "";
        if (!extracting && run.GearRolled > 0 && _loot.NextDouble() > .08) return "";
        var rng = new Random(unchecked((int)run.RunSeed + 7919 * run.GearRolled++));
        bool first = Data.CompletedMissionCount == 0 && run.GearRolled == 1;
        if (rng.NextDouble() < .12) run.Tuners++;
        var type = first ? ModuleType.Grab : Campaign.CargoType(Data, run.Power, rng);
        if (type == null)
        {
            var part = SubmoduleCatalog.Roll(Campaign.Quality(run.Power,rng),rng);
            run.Parts.Add(part);
            return $"Cargo: {part.Active.Name} · Extract to keep";
        }
        GearItem item;
        if (first)
        {
            item = Campaign.Host(100,ModuleType.Grab,rng, guaranteed: true);
            item.Trick.Variant = 0;
            item.Trick.Slots.Clear();
            item.Trick.Slots[TrickTrigger.OnStart] = new(Guid.NewGuid().ToString("N"),ModuleRarity.Common,
                "chain_lightning",new[] { new PassiveRoll("grind_speed",5) });
            item = item with { Name = "Nose grab" };
        }
        else
        {
            item = Campaign.Host(run.Power,type.Value,rng);
        }
        run.Cargo.Add(item);
        string bonus = item.Synergy is { } synergy ? $" · Synergy: {synergy.Name}" : "";
        return $"Cargo: {item.Name}{bonus} · Extract to keep";
    }

    private void SettleContract(MissionRunData run, MissionResultData result)
    {
        result.CarriedTuners = run.Tuners;
        while (run.GearRolled < run.GearBudget) RollCargo(run,true);
        // Each sector guardian funds one guaranteed tuning opportunity on first clear.
        if (run.CampaignObjective && run.Goal == MissionGoal.Boss && !Campaign.Finished(Data)) run.Tuners++;
        Data.Inventory.AddRange(run.Cargo);
        Data.Loose.AddRange(run.Parts);
        Data.Tuners += run.Tuners;
        GearFound = run.GearRolled;
        result.Gear = run.Cargo.ToArray();
        result.Parts = run.Parts.ToArray();
        result.RewardTuners = run.Tuners - result.CarriedTuners;
        var site = GetDiscovery(run.DiscoveryId)!;
        site.Clears++;
        Data.BestPowerCleared = Math.Max(Data.BestPowerCleared,run.Power);
        if (Data.DrillTrips > 0 && GetDiscovery(Data.DrillSite) is { } mine)
        {
            Data.RecoveredMinerals[mine.SecondaryMineral.ToString()] += Data.Drills;
            Data.DrillTrips--;
            result.DrillMineral = mine.SecondaryMineral;
            result.DrillYield = Data.Drills;
        }
        void Medal(string name)
        {
            if (!Data.Medals.Contains(name)) Data.Medals.Add(name);
        }
        if (Data.CompletedMissionCount == 0) Medal("First landing");
        if (run.PerfectCount >= 3) Medal("Triple precision");
        if (run.LongestCombo >= 3) Medal("Air show");
        if (run.BossPerfect) Medal("Untouchable guardian");
        if (run.CampaignObjective)
        {
            if (Campaign.Finished(Data))
            {
                if (run.Undamaged) Medal("Untouched");
                if (Power < run.Power * .8f) Medal("Underdog");
                Data.Prestige++;
                if (Data.Prestige == 1) Medal("Beyond the crown");
                if (Data.Prestige == 10) Medal("Ten orbits");
                if (Data.Prestige == 25) Medal("Deep space");
            }
            else
            {
                Data.Objective++;
                result.Transmission = CampaignStory.At(Data.Sector,Data.Objective);
                if (run.Goal == MissionGoal.Boss) Medal(Campaign.Guardians[Data.Sector]);
            }
        }
        result.Progress = run.Finale && run.CampaignObjective && Data.Prestige == 0 ? "Campaign complete · Crown destroyed! Prestige unlocked." :
            Campaign.Title(Data);
    }

    public string Travel()
    {
        if (!Campaign.Gate(Data) || Data.Scrap < Campaign.EngineCost(Data)) return "Defeat the sector guardian and fund the engine.";
        return SaveShipChange(() =>
        {
            Data.Scrap -= Campaign.EngineCost(Data);
            Data.Objective = 0;
            Data.Sector++;
            if (Data.Sector == 2 && !Data.StarterTricks.Any(g => g.Type == ModuleType.Ultimate))
                Data.StarterTricks.Add(TrickModule.Starters().First(g => g.Type == ModuleType.Ultimate));
        }, "Sector reached. Launch a probe to begin.");
    }

    public int SystemLimit => Campaign.SystemLimit(Data);
    public int SystemCost(int level) => Campaign.SystemCost(level);
    public string ImproveSystem(string system)
    {
        int level = system switch { "Reactor" => Data.Reactor, "Armor" => Data.Armor, "Core" => Data.Core, _ => -1 };
        if (level < 0 || (system == "Core" ? level >= Data.Sector + 1 + Data.Prestige : level >= SystemLimit))
            return "System at capacity.";
        int cost = SystemCost(level);
        if (Data.TotalPlasma < cost) return "Refine minerals at the Foundry first.";
        return SaveShipChange(() =>
        {
            foreach (var key in Data.Plasma.Keys.OrderByDescending(k => Data.Plasma[k]).ToArray())
            {
                int spent = (int)System.Numerics.BigInteger.Min(cost,Data.Plasma[key]);
                Data.Plasma[key] -= spent;
                cost -= spent;
            }
            if (system == "Reactor") Data.Reactor++;
            else if (system == "Armor") Data.Armor++;
            else Data.Core++;
        }, $"{system} upgraded.");
    }

    public string DeployDrill(string id)
    {
        if (GetDiscovery(id) is not { Clears: > 0 } || Data.DrillTrips > 0 || Data.Scrap < 4) return "Drill unavailable.";
        return SaveShipChange(() =>
        {
            Data.Scrap -= 4;
            Data.Drills = 2 + Data.Sector;
            Data.DrillSite = id;
            Data.DrillTrips = 5;
        }, "Drill online for five mission clears.");
    }
}
