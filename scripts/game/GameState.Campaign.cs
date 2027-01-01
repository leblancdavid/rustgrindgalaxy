using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class GameState
{
    private static bool LegacyFixture => Smoke && OS.IsDebugBuild()
        && !OS.GetCmdlineUserArgs().Contains("--campaign");
    internal bool FullKit => Data.CampaignVersion == 0 && LegacyFixture;
    private static GameData FreshCampaign(bool prologue = false) => new()
    {
        CampaignVersion = 1, StarterTricks = TrickModule.CampaignKit(), ProloguePending = prologue
    };

    // The mine uses the same unbanked rules as Practice. It has no chart
    // coordinate and never consumes a probe, survey seed or first extraction.
    internal void StartPrologue()
    {
        ActiveMission = new MissionRunData
        {
            Practice = true, Prologue = true, MissionTitle = "Rill  /  Shaft Nine",
            Power = Power, RunSeed = 9, Route = MissionRoute.Mine(),
            RobotColors = Faction.IronVow.Paint, SecondaryMineral = MineralType.Umbra
        };
    }

    internal bool FinishPrologue()
    {
        Data.ProloguePending = false;
        SaveData();
        if (SaveError.Length > 0)
        {
            Data.ProloguePending = true;
            return false;
        }
        EndPractice();
        return true;
    }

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
        Data = FreshCampaign(prologue:true);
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
    private static void ValidateCharts(GameData data)
    {
        var counts = new int[Campaign.Sectors.Length];
        foreach (var site in data.Discoveries)
        {
            site.AlignDeposits();
            int ordinal = counts[site.Sector]++;
            // Older slots have aggregate visit counts but no record of individual landings.
            // Keep their campaign milestones and unlock the new chart without charging again.
            site.Areas ??= Campaign.Chart(site,ordinal,staged:false);
            if (site.Areas.Length != Campaign.AreasPerSite + (ordinal == 0 ? 1 : 0))
                throw new System.Text.Json.JsonException("Invalid landing chart.");
            for (int i=0;i<site.Areas.Length;i++)
            {
                var area = site.Areas[i];
                if (area == null || !Enum.IsDefined(area.Goal) || (area.Goal == MissionGoal.Boss) != (i == Campaign.Signal)
                    || area.Clears < 0 || area.Visits < area.Clears || area.BestSeconds < 0 || !Campaign.ValidStages(area,site.Sector) ||
                    area.TrialSignal is not (0 or 2 or 3) || area.TrialSignal!=0 && (area.Clears==0 || area.TrialOpening) ||
                    area.TrialBiomePassages && (area.Clears==0 || area.TrialSeed==null) ||
                    area.TrialGravityDrop && !area.TrialBiomePassages ||
                    area.TrialExpandedRoute && (!area.TrialBiomePassages || area.TrialOpening) ||
                    area.TrialNewCrossings && !area.TrialExpandedRoute ||
                    area.TrialMineralRails && !area.TrialNewCrossings ||
                    area.Trial is { } trial && (!trial.Valid || trial.Day!=0 || area.Clears==0))
                    throw new System.Text.Json.JsonException("Invalid landing area.");
            }
        }
    }

    internal bool CanLand(DiscoveryRecord site, int index)
    {
        if (FullKit) return Enum.IsDefined((MissionGoal)index);
        if (Data.CampaignVersion != 1 || !site.IsUnlocked || site.Sector > Data.Sector ||
            index < 0 || index >= Campaign.VisibleAreas(Data,site)) return false;
        // A failed tutorial keeps the same landing area until the first extraction.
        return Data.CompletedMissionCount > 0 || site.Areas[index].Visits > 0 ||
            !Data.Discoveries.Any(d => d.Areas.Any(a => a.Visits > 0));
    }

    internal int NextArea(DiscoveryRecord site)
    {
        if (FullKit || site.Sector != Data.Sector) return -1;
        return Enumerable.Range(0,Campaign.VisibleAreas(Data,site))
            .Where(i => CanLand(site,i) && Campaign.CountsForCampaign(Data,site,i))
            .OrderByDescending(i => site.Areas[i].StagesCleared)
            .ThenByDescending(i => site.Areas[i].Visits > 0).FirstOrDefault(-1);
    }

    // Even after travel the player can return to the opening Extraction. Older
    // charts may have no recorded clears; never rank unseen areas by their job.
    internal (DiscoveryRecord Site, int Index)? FundingLanding()
    {
        if (FullKit) return null;
        var landings = from site in Data.Discoveries
                       from i in Enumerable.Range(0,Campaign.AreasPerSite)
                       where CanLand(site,i)
                       let area = site.Areas[i]
                       orderby area.Clears > 0 descending, area.Visits > 0 descending,
                           area.Visits > 0 && !area.OnApproach && area.Goal == MissionGoal.Extraction descending, site.MinPower
                       select (site,i);
        var best = landings.FirstOrDefault();
        return best.site == null ? null : best;
    }

    // Commit when World actually loads. A failed scene change or disk write leaves no intel.
    internal bool ConfirmLanding()
    {
        if (ActiveMission is not { ArrivalPending:true } run) return true;
        var site = GetDiscovery(run.DiscoveryId)!;
        string before = System.Text.Json.JsonSerializer.Serialize(Data);
        site.TimesVisited++;
        if (run.AreaIndex >= 0)
        {
            var area = site.Areas[run.AreaIndex];
            run.FirstVisit = area.Visits++ == 0;
            if (run.Opening && run.FirstVisit)
            {
                // Any first coordinate can be the safe arrival. Only swap unseen jobs.
                var arrival = site.Areas.FirstOrDefault(a => a.Goal == MissionGoal.Extraction);
                if (arrival != null) arrival.Goal = area.Goal;
                area.Goal = MissionGoal.Extraction;
            }
        }
        CommitShipChange(before,"Landed.", null);
        if (SaveError.Length > 0) { CancelLaunch(); return false; }
        run.ArrivalPending = false;
        return true;
    }

    public int ContractPower(DiscoveryRecord site, MissionGoal goal) =>
        Campaign.Finished(Data) && site.Sector == Data.Sector && goal == MissionGoal.Boss
            ? Campaign.Challenge(Data) : Campaign.MissionPower(site,goal);

    private void BeginContract(DiscoveryRecord site, MissionRunData run)
    {
        run.Power = ContractPower(site, run.Goal);
        run.Sector = site.Sector;
        run.PatrolRank = Campaign.PatrolRank(Data,site);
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
        if (run.AreaIndex >= 0)
        {
            var area = site.Areas[run.AreaIndex];
            run.OnApproach = area.OnApproach;
            run.StageLabel = area.StageLabel;
            run.MaterialTarget = MissionRoute.Materials(run.DifficultyTier,run.OnApproach);
            run.CampaignObjective = !run.OnApproach && Campaign.CountsForCampaign(Data,site,run.AreaIndex);
            run.ExplorationReward = !run.OnApproach && Campaign.ExplorationReward(Data,site);
            run.SignalSteps = run.CampaignObjective && Data.Objective is 6 or 13
                ? (Data.Objective==6 ? 2 : 3) : area.TrialSignal;
            run.MissionTitle += $"  /  Area {run.AreaIndex+1:00}";
            if (run.StageLabel.Length > 0) run.MissionTitle += $"  /  {run.StageLabel}";
        }
        run.Finale = site.Sector == Campaign.Last && run.Goal == MissionGoal.Boss;
        run.Opening = Data.CompletedMissionCount == 0 && run.Goal == MissionGoal.Extraction;
        run.GearBudget = run.OnApproach ? 1 : Campaign.GearBudget(run.Power,run.RunSeed,run.CampaignObjective ? Data.Objective+1 : 0);
        if (run.Opening)
        {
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
        // The first enemy defeat reveals the same bonus as a no-kill extraction.
        var piece = run.GearRolled == 0 && !run.OnApproach ? Campaign.RiderDrop(Data.CompletedMissionCount, run.Power, run.RunSeed,
            run.Goal == MissionGoal.Boss, Data.Sector >= 2) : null;
        if (piece != null) run.Cargo.Add(piece);
        string extra = piece == null ? "" : $" + {piece.Rarity} {piece.Name}";
        var rng = Campaign.CargoRandom(run.RunSeed,run.GearRolled++);
        bool first = Data.CompletedMissionCount == 0 && run.GearRolled == 1;
        if (rng.NextDouble() < .12) run.Tuners++;
        var type = first ? ModuleType.Grab : Campaign.CargoType(Data, run.Power, rng);
        if (type == null)
        {
            var part = SubmoduleCatalog.Roll(Campaign.Quality(run.Power,rng),rng,Data.Sector >= 2);
            run.Parts.Add(part);
            return $"Cargo: {part.Active.Name}{extra} · Extract to keep";
        }
        var item = first ? Campaign.FirstGrab(rng) : Campaign.Host(run.Power,type.Value,rng,ultimatesUnlocked:Data.Sector >= 2);
        run.Cargo.Add(item);
        string bonus = item.Synergy is { } synergy ? $" · Synergy: {synergy.Name}" : "";
        return $"Cargo: {item.Name}{bonus}{extra} · Extract to keep";
    }

    private void SettleContract(MissionRunData run, MissionResultData result)
    {
        run.Style.Bank(Data.Style);
        result.CarriedTuners = run.Tuners;
        while (run.GearRolled < run.GearBudget) RollCargo(run,true);
        // Each sector guardian funds one guaranteed tuning opportunity on first clear.
        if (run.CampaignObjective && run.Goal == MissionGoal.Boss && !Campaign.Finished(Data)) run.Tuners++;
        // Keep bag order and the most recent haul across station changes and reloads.
        foreach (var gear in run.Cargo) gear.Received = Data.CompletedMissionCount+1;
        foreach (var part in run.Parts) part.Received = Data.CompletedMissionCount+1;
        Data.Inventory.AddRange(run.Cargo);
        Data.Loose.AddRange(run.Parts);
        Data.Tuners += run.Tuners;
        GearFound = run.Cargo.Count + run.Parts.Count;
        result.Gear = run.Cargo.ToArray();
        result.Parts = run.Parts.ToArray();
        result.RewardTuners = run.Tuners - result.CarriedTuners;
        var site = GetDiscovery(run.DiscoveryId)!;
        if (run.ExplorationReward)
        {
            Data.Extractors++;
            Data.Installers++;
            result.ExplorationReward = true;
        }
        if (!run.OnApproach) site.Clears++;
        result.Opening = run.Opening;
        if (run.OnApproach)
        {
            var area = site.Areas[run.AreaIndex];
            area.StagesCleared++;
            result.NextStage = $"{area.StageLabel}   ·   {MissionRoute.Goals[(int)area.CurrentGoal]}";
            result.RideSummary = $"{run.StageLabel}   /   {MissionRoute.Goals[(int)run.Goal]}   ·   {run.RideSeconds:0.0}s" +
                $"   ·   Next: {result.NextStage}";
        }
        else if (run.AreaIndex >= 0)
        {
            var area = site.Areas[run.AreaIndex];
            // Freeze the first cleared route for races only. Normal revisits
            // still generate fresh geometry and cargo.
            if (area.Clears==0)
            {
                area.TrialSeed = run.RunSeed;
                area.TrialOpening = run.Opening;
                area.TrialBiomePassages = true;
                area.TrialGravityDrop = run.Route.Segments.Any(s => s.Traversal?.Passage==Passage.LowGravity);
                area.TrialExpandedRoute = run.Route.Expanded;
                area.TrialNewCrossings = run.Route.NewCrossings;
                area.TrialMineralRails = run.Route.MineralRails;
                area.TrialSignal = run.SignalSteps;
            }
            area.Clears++;
            bool best = run.RideSeconds > 0 && (area.BestSeconds == 0 || run.RideSeconds < area.BestSeconds);
            if (best) area.BestSeconds = run.RideSeconds;
            string location = run.Goal == MissionGoal.Boss ? Campaign.Guardians[run.Sector] :
                $"{MissionRoute.Goals[(int)run.Goal]}  ·  Area {run.AreaIndex+1:00}";
            if (run.StageLabel.Length > 0) location += $"  ·  {run.StageLabel}";
            result.RideSummary = $"{location}   /   " +
                $"{run.RideSeconds:0.0}s{(best ? "  Best" : "")}   ·   Longest combo ×{run.LongestCombo}   ·   {run.PerfectCount} perfect";
        }
        Data.BestPowerCleared = Math.Max(Data.BestPowerCleared,run.Power);
        if (Data.DrillTrips > 0 && GetDiscovery(Data.DrillSite) is { } mine)
        {
            Data.RecoveredMinerals[mine.SecondaryMineral] += Data.Drills;
            Data.DrillTrips--;
            result.DrillMineral = mine.SecondaryMineral;
            result.DrillYield = Data.Drills;
        }
        void Medal(string name)
        {
            if (Data.Medals.Contains(name)) return;
            Data.Medals.Add(name);
            result.NewMedals.Add(name);
        }
        if (Data.CompletedMissionCount == 0) Medal("First landing");
        if (run.PerfectCount >= 3) Medal("Triple precision");
        if (run.LongestCombo >= 3) Medal("Air show");
        if (run.BossPerfect) Medal("Untouchable guardian");
        if (run.SignalAnswered) Medal($"{CampaignStory.Signals[run.Sector]} ×{run.SignalSteps}");
        if (run.ExplorationReward) Medal($"{Campaign.Sectors[run.Sector]} explorer");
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
                Data.StarterTricks.Add(TrickModule.StarterUltimate());
        }, Data.Scrap - Campaign.EngineCost(Data) < Campaign.ProbeCost(Data,ProbeTier.Basic)
            ? "Sector reached. Previous destinations are still open."
            : "Sector reached. Launch a probe to begin.", null);
    }

    public int SystemLimit => Campaign.SystemLimit(Data);
    public int SystemCost(int level) => Campaign.SystemCost(level);
    public string ImproveSystem(string system)
    {
        int level = system switch { "Reactor" => Data.Reactor, "Armor" => Data.Armor, "Core" => Data.Core, _ => -1 };
        if (level < 0 || (system == "Core" ? level >= Data.Sector + 1 + Data.Prestige : level >= SystemLimit))
            return "System at capacity.";
        int cost = SystemCost(level);
        if (Data.TotalMinerals < cost) return $"Need {cost} minerals.";
        return SaveShipChange(() =>
        {
            SpendMinerals(cost);
            if (system == "Reactor") Data.Reactor++;
            else if (system == "Armor") Data.Armor++;
            else Data.Core++;
        }, $"{system} upgraded.");
    }

    public string DeployDrill(string id)
    {
        if (GetDiscovery(id) is not { Clears: > 0 } || Data.DrillTrips > 0 || Data.Scrap < Campaign.DrillCost) return "Drill unavailable.";
        return SaveShipChange(() =>
        {
            Data.Scrap -= Campaign.DrillCost;
            Data.Drills = 2 + Data.Sector;
            Data.DrillSite = id;
            Data.DrillTrips = 5;
        }, "Drill online for five extractions.");
    }
}
