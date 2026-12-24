using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class CampaignFixtures : Node
{
    public bool CheckOrganizer(GameState state)
    {
        if (!GameState.Smoke || state.Data.CompletedMissionCount != 0) return false;
        var items = Enumerable.Range(1,4).Select(i => Campaign.Host(105,ModuleType.Grab,new Random(i))).ToArray();
        state.Data.Inventory.AddRange(items);
        state.Equip(items[0].Build(),2);
        state.Preset(1,"Store");
        state.Equip(items[1].Build(),2);
        state.Mark(items[1].Id,true);
        state.Mark(items[2].Id,false);
        state.Call("LoadData");
        Check(state.SalePrice(items[0].Id) == 0 && state.SalePrice(items[2].Id) == 0,"protected");
        state.Preset(1,"Use");
        Check(state.Loadout().TrickFor(2)?.InstanceId == items[0].Id && state.SalePrice(items[1].Id) == 0,"restore");
        state.SellItems(items.Select(i => i.Id));
        Check(state.Data.Inventory.Count == 4,"atomic sale");
        state.Mark(items[1].Id,true);
        int before = state.Data.Scrap;
        int price = state.SalePrice(items[1].Id)+state.SalePrice(items[3].Id);
        state.SellItems(new[]{items[1].Id,items[3].Id});
        state.Call("LoadData");
        return state.Data.Inventory.Count == 2 && state.Data.Scrap == before + price && price > 0;
    }

    public bool LaunchFirstSector(GameState state, int index)
    {
        if (!GameState.Smoke || state.Data.Sector != 0 || state.Data.Objective != index) return false;
        var site = state.Data.Discoveries.FirstOrDefault() ?? state.GenerateDiscovery(ProbeTier.Basic);
        return state.PrepareMission(site.Id,Campaign.Goal(state.Data));
    }

    public bool FinishFirstSector(GameState state) => GameState.Smoke && state.Data.Medals.Contains("Scrap Keeper")
        && state.Data.RideSeconds > 0 && CampaignStory.Archive(state.Data).Count() == 7
        && Campaign.Gate(state.Data) && state.Travel().StartsWith("Sector reached") && state.Data.Sector == 1;

    public bool CheckStory(GameState state, int cleared)
    {
        bool milestone = cleared is 1 or 7 or 14 or 20 or 21;
        var transmission = state.LastMissionResult?.Transmission;
        return state.Data.Objective == cleared && transmission != null && (transmission.Length > 0) == milestone &&
            (!milestone || CampaignStory.Archive(state.Data).First().Text == transmission);
    }

    public bool LaunchGuardian(GameState state, int sector)
    {
        if (!GameState.Smoke || state.ActiveMission != null || sector is < 1 or > Campaign.Last) return false;
        state.Data.Sector = sector;
        state.Data.Objective = Campaign.Objectives-1;
        var site = state.GenerateDiscovery(ProbeTier.Basic);
        return state.PrepareMission(site.Id,MissionGoal.Boss);
    }

    // End-of-test catalog for the Bridge and Hangar. Leave the saved campaign untouched.
    public void StageDestinations(GameState state)
    {
        if (!GameState.Smoke || state.ActiveMission != null) return;
        var sites = state.Data.Discoveries;
        sites.Clear();
        void Add(DestinationType kind, string name, EnvironmentTheme theme, int visits)
        {
            var site = new DiscoveryRecord { Id = name, DisplayName = name, DestinationType = kind,
                EnvironmentTheme = theme, PrimaryMineral = EnvironmentCatalog.GetProfile(theme).PrimaryMineral,
                SecondaryMineral = theme == EnvironmentTheme.Rocky ? MineralType.Umbra : MineralType.Solar,
                Seed = 731+visits, TimesVisited = visits, Clears = visits/2 };
            Campaign.Survey(state.Data,site,state.Power);
            sites.Add(site);
        }
        Add(DestinationType.Planet,"Frostwake World",EnvironmentTheme.Frozen,0);
        Add(DestinationType.AbandonedShip,"Kestrel Freighter",EnvironmentTheme.Derelict,3);
        Add(DestinationType.AbandonedStation,"Ashfall Station",EnvironmentTheme.Industrial,6);
        Add(DestinationType.Planet,"Halo Moon",EnvironmentTheme.Rocky,2);
    }

    private static void Check(bool ok,string reason)
    {
        if (!ok) throw new InvalidOperationException(reason);
    }

    public bool CheckSaveFailures(GameState state)
    {
        if (!GameState.Smoke || state.Slot != 1 || state.Data.CompletedMissionCount != 0) return false;
        var site = state.GenerateDiscovery(ProbeTier.Basic);
        state.Data.Scrap = 10;
        Check(state.SaveCampaign(), "seed save");
        string path = ProjectSettings.GlobalizePath("user://mission-smoke.json");
        string original = System.IO.File.ReadAllText(path);
        void RejectInvalid(Action<GameData> corrupt)
        {
            var copy = System.Text.Json.JsonSerializer.Deserialize<GameData>(original)!;
            corrupt(copy);
            try
            {
                System.IO.File.WriteAllText(path,System.Text.Json.JsonSerializer.Serialize(copy));
                Check(state.Preview(1).Time == -1,"corrupt slot protected");
            }
            finally { System.IO.File.WriteAllText(path,original); }
        }
        RejectInvalid(d => d.TrickKeys[2] = "missing");
        RejectInvalid(d => d.Discoveries[0].PrimaryMineral = (MineralType)999);
        RejectInvalid(d => d.Discoveries.Add(d.Discoveries[0]));
        void BlockWrite(Action action)
        {
            // Occupy only the smoke save's staging path. Always release it, even on assertion failure.
            System.IO.Directory.CreateDirectory(path + ".tmp");
            try { action(); }
            finally { System.IO.Directory.Delete(path + ".tmp"); }
        }
        BlockWrite(() =>
        {
            state.Purchase(GameState.Upgrade.Hull);
            Check(state.Data.HullLevel == 0 && state.Data.Scrap == 10 && state.SaveError.Length > 0, "purchase rollback");
            state.Equip(state.Loadout().TrickFor(1), 2);
            Check(state.Loadout().TrickFor(2) == null, "equipment rollback");
            Check(state.GenerateDiscovery(ProbeTier.Basic) == null && state.Data.ProbeLaunchCount == 1, "probe rollback");
            Check(!state.PrepareMission(site.Id) && state.ActiveMission == null && state.GetDiscovery(site.Id).TimesVisited == 0, "launch rollback");
            Check(System.IO.File.ReadAllText(path) == original, "original save preserved");
        });
        Check(state.PrepareMission(site.Id), "launch retry");
        BlockWrite(() => state.CompleteActiveMission(new Dictionary<MineralType,int>(), 4));
        Check(state.SaveError.Length > 0 && state.Data.CompletedMissionCount == 1, "retain earned rewards");
        return true;
    }

    public bool ReachFinale(GameState state)
    {
        if (!OS.GetCmdlineUserArgs().Contains("--mission-smoke")) return false;
        var d = state.Data;
        Check(d.Objective == 1 && d.Inventory[0].Type == ModuleType.Grab && state.Power == 100,"starter and opening");
        Check(state.Loadout().TrickFor(2) == null && state.Loadout().Ultimate == null,"empty slots");
        var site = d.Discoveries.First();
        Check(site.MinPower == 90 && site.MaxPower == 110,"discovery range");
        Check(!state.PrepareMission(site.Id,MissionGoal.Boss),"guardian lock");
        state.Equip(state.Loadout().TrickFor(1),2);
        Check(state.Power == 100,"duplicate binding");
        state.Purchase(GameState.Upgrade.Hull);
        Check(state.Power > 100 && site.MinPower == 90,"discovery persistence");
        int before = d.Inventory.Count;
        state.PrepareMission(site.Id,Campaign.Goal(d));
        state.DropEquipment(1);
        state.FailActiveMission();
        Check(d.Objective == 1 && d.Inventory.Count == before,"failed cargo");
        state.Modify(GameState.Work.Unlock,"starter-Flip",TrickTrigger.OnComplete);
        var minerals = new Dictionary<MineralType,int> { [MineralType.Azure] = 8 };
        int total = Campaign.Objectives * Campaign.Sectors.Length;
        for (int i = 1; i < total; i++)
        {
            if (Campaign.Gate(d))
            {
                state.Travel();
                Check(d.Sector == i/Campaign.Objectives && d.Objective == 0,"sector travel");
                site = state.GenerateDiscovery(ProbeTier.Basic);
            }
            Check(state.PrepareMission(site.Id,Campaign.Goal(d)),"prepare contract");
            Check(state.ActiveMission!.CampaignObjective,"objective flag");
            if (i == total - 1) return state.ActiveMission.Finale;
            state.CompleteActiveMission(minerals,0);
            Check(CheckStory(state,i%Campaign.Objectives+1),"transmission milestone");
            var result = state.LastMissionResult!;
            Check(result.TotalCollected == 8 + result.MineralBonus && result.Scrap == result.ScrapReward, "extraction rewards");
            if (i is >= 2 and <= 6)
                Check(result.DrillYield == 2 && result.DrillMineral == site.SecondaryMineral, "drill receipt");
            if (i == 1)
            {
                for (int n=0;n<3;n++) state.RefineMineral(MineralType.Azure);
                state.ImproveSystem("Reactor");
                Check(d.Reactor == 1,"plasma");
                state.DeployDrill(site.Id);
                Check(d.DrillTrips == 5,"drill");
            }
            if (i == 6) Check(d.DrillTrips == 0,"depletion");
            Check(d.CompletedMissionCount == i+1,"settle once");
        }
        return false;
    }

    public bool BeatFinale(GameState state, World world)
    {
        if (!OS.GetCmdlineUserArgs().Contains("--mission-smoke")) return false;
        var boss = world.ActiveLevel.Boss!;
        Check(boss.MaxHealth == 2300,"boss power");
        boss.TakeDamage(10000,world.Player);
        return true;
    }

    public bool CheckPrestige(GameState state)
    {
        if (!OS.GetCmdlineUserArgs().Contains("--mission-smoke")) return false;
        var d = state.Data;
        Check(state.SaveError == "" && Campaign.Finished(d) && d.CompletedMissionCount == Campaign.Objectives * Campaign.Sectors.Length,"reload finale");
        var site = state.GenerateDiscovery(ProbeTier.DeepScan);
        Check(state.PrepareMission(site.Id,MissionGoal.Boss) && state.ActiveMission!.Power == 525,"prestige entry");
        state.CompleteActiveMission(new Dictionary<MineralType,int>(),0);
        Check(d.Prestige == 1 && Campaign.Challenge(d) == 550,"prestige scaling");
        Check(state.LastMissionResult?.Transmission == "" && CampaignStory.Archive(d).Count() == 37,"prestige keeps the ending");
        var random = new Random(271828);
        foreach (int power in new[] {100,250,500,700})
        {
            var counts = Enumerable.Range(0,10000).Select(_ => Campaign.Budget(power,random)).ToArray();
            GD.Print($"P{power}: {counts.Average():0.000} finds/clear in 10,000 rolls");
        }
        Forecast();
        return true;
    }

    // Sensitivity estimate only: traversal speeds and retry rates need live telemetry.
    private static void Forecast()
    {
        var random = new Random(731);
        var hours = new double[10000];
        int shortfalls = 0, missions = 0;
        double missionSeconds = 0;
        var d = new GameData();
        for (int i = 0; i < hours.Length; i++)
        {
            double seconds = 0, clearChance = .68 + random.NextDouble() * .24;
            double speed = 215 + random.NextDouble() * 80;
            int scrap = 0;
            for (d.Sector = 0; d.Sector <= Campaign.Last; d.Sector++)
            {
                for (d.Objective = 0; d.Objective < Campaign.Objectives; d.Objective++)
                {
                    var goal = Campaign.Goal(d);
                    int tier = Math.Min(5,1 + d.Sector / 2 + random.Next(3));
                    int length = d.Sector + d.Objective == 0 ? 12 : MissionRoute.Length(tier);
                    double ride = length * MissionRoute.Width / speed;
                    double fight = goal switch
                    {
                        MissionGoal.Timed => 0, MissionGoal.Boss => 150, MissionGoal.Miniboss => 90,
                        MissionGoal.Hunt or MissionGoal.Recovery or MissionGoal.Bounty => MissionRoute.Quota(tier) * 7,
                        MissionGoal.Vault => 100, MissionGoal.Siege => 90 + MissionRoute.Quota(tier) * 7, _ => 40
                    };
                    missionSeconds += ride + fight;
                    missions++;
                    double chance = clearChance - (goal == MissionGoal.Boss ? .15 : 0);
                    while (random.NextDouble() > chance) seconds += (ride + fight) * (.35 + random.NextDouble() * .6) + 45;
                    seconds += ride + fight + 60 + random.NextDouble() * 180;
                    scrap += MissionRoute.Reward(goal,tier);
                }
                if (d.Sector < Campaign.Last)
                {
                    scrap -= Campaign.EngineCost(d);
                    if (scrap < 0) shortfalls++;
                }
            }
            hours[i] = seconds / 3600;
        }
        Array.Sort(hours);
        GD.Print($"Mean modeled mission (travel + combat): {missionSeconds/missions:0.0} seconds");
        GD.Print($"Pacing model: p10 {hours[1000]:0.0} / median {hours[5000]:0.0} / p90 {hours[9000]:0.0} hours; engine shortfalls before optional spending: {shortfalls}");
    }
}
