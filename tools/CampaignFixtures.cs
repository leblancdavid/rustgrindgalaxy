using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class CampaignFixtures : Node
{
    private static void Check(bool ok,string reason)
    {
        if (!ok) throw new InvalidOperationException(reason);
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
