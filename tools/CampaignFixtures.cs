using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class CampaignFixtures : Node
{
    public bool CheckOrganizer(GameState state)
    {
        if (!GameState.Smoke || state.Data.CompletedMissionCount != 0) return false;
        var starters = state.Loadout();
        state.Preset(1,"Store");
        state.Unequip(starters.TrickFor(1));
        state.Unequip(starters.Grind);
        state.Unequip(starters.Ollie);
        state.Preset(2,"Store");
        state.Preset(1,"Use");
        state.Call("LoadData");
        Check(state.Loadout().GetAllModules().Count() == 3,"restore inherited starter slots");
        state.Preset(2,"Use");
        state.Call("LoadData");
        Check(!state.Loadout().GetAllModules().Any(),"explicit empty preset after reload");
        state.Preset(1,"Use");
        state.Preset(2,"Clear");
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
        return LaunchNext(state);
    }

    public bool StageRiderGear(GameState state)
    {
        if (!LaunchFirstSector(state,0) || !state.ConfirmLanding()) return false;
        state.CompleteActiveMission(new Dictionary<MineralType,int>(),5);
        var rng = new Random(391);
        var visor = RiderGear.Roll(ModuleType.Visor,MineralType.Azure,ModuleRarity.Legendary,10,rng,false);
        state.Data.Inventory.Add(visor with { Synergy = new(SynergyKind.Attunement,MineralType.Azure,Family:ModuleType.Visor) });
        state.Data.Inventory.Add(RiderGear.Roll(ModuleType.Hull,MineralType.Verdant,ModuleRarity.Epic,8,rng,false));
        state.Data.Inventory.Add(RiderGear.Roll(ModuleType.Board,MineralType.Umbra,ModuleRarity.Rare,5,rng,false));
        state.Data.Inventory.Add(new GearItem("preview-board",ModuleType.Board,ModuleRarity.Common,"Solar Board",[]) {
            Gear = new(MineralType.Solar,1,[new("flip_trick_speed",12)]) });
        return state.SaveCampaign();
    }

    public bool CheckWornGear(GameState state)
    {
        if (!GameState.Smoke || !state.OpenSlot(1,false,0)) return false;
        var kit = state.Loadout();
        if (kit.Worn.Count() != 3 || kit.GetModule(ModuleType.Visor)?.Synergy?.Kind != SynergyKind.Attunement ||
            kit.GetModule(ModuleType.Board)?.Gear?.Mineral != MineralType.Umbra) return false;
        state.Preset(1,"Store");
        state.Unequip(kit.GetModule(ModuleType.Hull));
        if (state.Loadout().Worn.Count() != 2 || state.SalePrice(kit.GetModule(ModuleType.Hull).InstanceId) != 0) return false;
        state.Preset(1,"Use");
        return state.Loadout().Worn.Count() == 3 && state.SaveError == "";
    }

    public bool SettleRiderDrop(GameState state, int clear)
    {
        if (!GameState.Smoke || state.ActiveMission is not { } run) return false;
        var piece = run.Cargo.Single(g => g.Gear != null);
        if (state.FindGear(piece.Id) != null || piece.Type != RiderGear.Slots[clear-2]) return false;
        state.CompleteActiveMission(new Dictionary<MineralType,int>(),0);
        var result = state.LastMissionResult;
        return state.SaveError == "" && result.Gear.Count + result.Parts.Count == run.GearBudget + 1 &&
            state.Data.Inventory.Count(g => g.Id == piece.Id) == 1;
    }

    // Fix only the first cargo roll after the level has been built. Exercise
    // both outcomes of the normal trick/part roll alongside the bonus piece.
    public bool StageRideDrop(GameState state, bool loose)
    {
        if (!GameState.Smoke || state.ActiveMission is not { GearRolled:0 } run) return false;
        state.Data.WorkshopUnlocked = true;
        for (int seed = 731; seed < 831; seed++)
        {
            var rng = Campaign.CargoRandom(seed,0);
            rng.NextDouble();
            if (Campaign.CargoType(state.Data,run.Power,rng) != (loose ? null : ModuleType.Grab)) continue;
            run.RunSeed = seed;
            return true;
        }
        return false;
    }

    private static bool LaunchNext(GameState state)
    {
        var site = state.Data.Discoveries.FirstOrDefault(d => state.NextArea(d) >= 0)
            ?? state.GenerateDiscovery(ProbeTier.Basic);
        return site != null && state.PrepareMission(site.Id,state.NextArea(site));
    }

    // Simulate only the long score and rail requirements for the sector sweep.
    // RouteSmoke also plays both with the rider's actual input.
    public void FinishScoreTasks(GameState state,World world)
    {
        if (GameState.Smoke && state.ActiveMission?.Goal is MissionGoal.RailRush or MissionGoal.Freestyle)
            world.Credit(1000);
    }

    public bool FirstSectorCleared(GameState state) => GameState.Smoke && state.Data.Medals.Contains("Scrap Keeper")
        && state.Data.RideSeconds > 0 && CampaignStory.Archive(state.Data).Count() == 7
        && Campaign.Gate(state.Data) && state.Data.ProbeLaunchCount == 5;

    // Settle five Basic charts per sector. Keep the same two attacks and a
    // fixed upgrade schedule so random cargo can't change the next build.
    public bool StageGuardian(GameState state, int sector, bool upgraded)
    {
        if (!GameState.Smoke || state.FullKit || state.ActiveMission != null || sector is < 0 or > Campaign.Last)
            return false;
        if (sector > 0) state.Travel();
        if (state.Data.Sector != sector || state.Data.Objective != 0 || state.Data.Discoveries.Count != 5*sector)
            return false;
        for (int i=0;i<Campaign.AreaClears;i++)
        {
            Check(LaunchNext(state) && state.ConfirmLanding(),"guardian approach");
            var mineral = state.ActiveMission!.PrimaryMineral;
            state.CompleteActiveMission(new Dictionary<MineralType,int> { [mineral] = 5 },0);
        }
        int level = upgraded ? new[] { 4,6,8,9,10,11 }[sector] : 0;
        if (sector == 0) state.Equip(state.Data.Inventory[0].Build(),2);
        if (upgraded)
        {
            if (sector == 0)
            {
                state.Modify(GameState.Work.Unlock,"starter-Flip",TrickTrigger.OnComplete);
                for (int i=0;i<GameState.MaxLevel;i++) state.Purchase(GameState.Upgrade.Hull);
            }
            foreach (var mineral in Enum.GetValues<MineralType>()) state.RefineMineral(mineral,all:true);
            if (state.SystemLimit < level) state.ImproveSystem("Core");
            for (int i=state.Data.Reactor;i<level;i++)
            {
                state.ImproveSystem("Reactor");
                state.ImproveSystem("Armor");
            }
        }
        state.Call("LoadData");
        var d = state.Data;
        return state.SaveError == "" && d.Objective == Campaign.AreaClears && d.ProbeLaunchCount == 5*(sector+1) &&
            state.Loadout().TrickFor(2)?.DisplayName == "Nose grab" &&
            d.HullLevel == (upgraded ? GameState.MaxLevel : 0) && d.Reactor == level && d.Armor == level;
    }

    // Skip ahead to the travel decision with too little scrap. SectorSmoke plays
    // the full sector and checks normal travel with a funded probe.
    public bool StageTravelShortfall(GameState state)
    {
        if (!GameState.Smoke || state.ActiveMission != null || state.Data.Sector != 0) return false;
        var d = state.Data;
        d.Objective = Campaign.Objectives;
        d.Scrap = Campaign.EngineCost(d) - MissionRoute.Reward(MissionGoal.Extraction,d.Discoveries[0].DifficultyTier);
        return state.SaveCampaign();
    }

    private static void CheckMissionPool()
    {
        for (int sector=0;sector<Campaign.Sectors.Length;sector++)
        {
            var pool = new HashSet<MissionGoal>();
            int sites = Campaign.AreaClears/Campaign.AreasPerSite;
            for (int i=0;i<=sites;i++)
            {
                var chart = Campaign.Chart(new DiscoveryRecord { Sector=sector,Seed=731+i },i);
                var goals = chart.Take(Campaign.AreasPerSite).Select(a => a.Goal).ToHashSet();
                Check(goals.Count == Campaign.AreasPerSite && !goals.Contains(MissionGoal.Boss),"distinct areas");
                Check(chart.Length == Campaign.AreasPerSite + (i == 0 ? 1 : 0) &&
                    (i != 0 || chart[Campaign.Signal].Goal == MissionGoal.Boss),"one guardian signal");
                if (i < sites) pool.UnionWith(goals);
            }
            Check(pool.Count == Enum.GetValues<MissionGoal>().Length-1,"sector covers every ordinary mission");
        }
    }

    public bool CheckDiscovery(GameState state)
    {
        if (!GameState.Smoke || state.FullKit || state.Data.Discoveries.Count != 0) return false;
        CheckMissionPool();
        var first = state.GenerateDiscovery(ProbeTier.DeepScan);
        Check(first?.DestinationType == DestinationType.Planet && state.Data.Scrap == 0,"any first probe free");
        Check(!state.PrepareMission(first.Id,-1) && !state.PrepareMission(first.Id,4),"invalid coordinates");
        Check(state.GenerateDiscovery(ProbeTier.Basic) == null && state.Data.ProbeLaunchCount == 1,"cannot overdraw");
        Check(state.PrepareMission(first.Id,3) && first.Areas[3].Visits == 0,"unvisited while loading");
        state.CancelLaunch();
        Check(state.ActiveMission == null && first.TimesVisited == 0,"canceled arrival");
        Check(state.PrepareMission(first.Id,1) && state.ConfirmLanding(),"first visit");
        state.FailActiveMission();
        state.Call("LoadData");
        first = state.GetDiscovery(first.Id);
        Check(first.Areas[1].Goal == MissionGoal.Extraction && first.Areas[1].Visits == 1 &&
            first.Areas.Count(a => a.Visits > 0) == 1 && !state.PrepareMission(first.Id,0),"tutorial retry");
        void Extract(int index)
        {
            Check(state.PrepareMission(first.Id,index) && state.ConfirmLanding(),"free landing");
            state.CompleteActiveMission(new Dictionary<MineralType,int>(),0);
        }
        Extract(1);
        Check(state.Data.Objective == 1 && state.Data.Scrap == 9,"opening reward");
        var paid = state.GenerateDiscovery(ProbeTier.DeepScan);
        Check(paid != null && state.Data.Scrap == 0,"paid deep probe");
        Extract(1);
        Check(state.Data.Objective == 1 && state.Data.Scrap == 9 && first.Areas[1].Clears == 2,"revisit funds next launch");
        Check(state.GenerateDiscovery(ProbeTier.Survey) != null && state.Data.Scrap == 3,"paid survey");
        Check(state.GenerateDiscovery(ProbeTier.Basic) != null && state.Data.Scrap == 0,"paid basic");
        var goal = first.Areas[2].Goal;
        Check(goal != MissionGoal.Extraction && state.PrepareMission(first.Id,2) && state.ActiveMission.Goal == goal &&
            state.ConfirmLanding(),"assignment comes from chart");
        state.FailActiveMission();
        state.Call("LoadData");
        Check(state.PrepareMission(first.Id,2) && state.ActiveMission.Goal == goal &&
            state.Data.Scrap == 0 && state.Data.ProbeLaunchCount == 4,"stable after reload");
        state.CancelLaunch();
        // Load a pre-chart slot twice. Progress and deterministic assignments survive.
        foreach (var site in state.Data.Discoveries) site.Areas = null;
        Check(state.SaveCampaign(),"migration seed");
        state.Call("LoadData");
        var chart = state.Data.Discoveries.SelectMany(s => s.Areas).Select(a => a.Goal).ToArray();
        state.Call("LoadData");
        Check(chart.SequenceEqual(state.Data.Discoveries.SelectMany(s => s.Areas).Select(a => a.Goal)) &&
            state.Data.Objective == 1 && state.Data.Discoveries[0].Clears == 2 && state.Data.Inventory.Count > 0,
            "migration preserves progress");
        // Unrevealed objectives cannot influence the suggestion, even when an
        // unseen Extraction is available elsewhere on a migrated chart.
        first = state.Data.Discoveries[0];
        (first.Areas[0].Goal,first.Areas[1].Goal) = (MissionGoal.Hunt,MissionGoal.Extraction);
        Check(state.FundingLanding() == (first,0),"blind landing on migrated chart");
        return state.StartNewCampaign();
    }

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
        return site != null && state.PrepareMission(site.Id,Campaign.Signal);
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
        var old = System.Text.Json.JsonSerializer.Deserialize<GameData>(original)!;
        var spare = Campaign.FirstGrab(new Random(731));
        old.Inventory.Add(spare);
        old.TrickKeys[3] = "starter-Flip";
        old.TrickKeys[4] = spare.Id;
        old.Presets[1] = new() { Keys = new(old.TrickKeys) };
        try
        {
            System.IO.File.WriteAllText(path,System.Text.Json.JsonSerializer.Serialize(old));
            Check(state.Preview(1).Time > 0 && state.OpenSlot(1,false,0), "load four-key save");
            Check(state.Data.TrickKeys.Count == 1 && state.Data.TrickKeys[3] == "starter-Flip" &&
                state.Data.Presets[1].Keys.Count == 1 && state.SalePrice(spare.Id) > 0, "retired binding frees the item");
            state.Preset(1,"Use");
            state.Equip(spare.Build(),4);
            Check(!state.Data.TrickKeys.ContainsKey(4) && state.Loadout().TrickFor(4) == null, "no hidden fourth trick");
            state.Equip(spare.Build(),2);
            var restored = state.Loadout().TrickFor(2);
            Check(restored.InstanceId == spare.Id && spare.Trick.Slots.All(p =>
                restored.Trick.Slots[p.Key].InstanceId == p.Value.InstanceId), "retired item keeps its installed parts");
            BlockWrite(() =>
            {
                state.Unequip(restored,2);
                Check(state.Loadout().TrickFor(2)?.InstanceId == spare.Id && state.SaveError.Length > 0,
                    "failed removal keeps the original binding");
            });
            state.Unequip(restored,2);
            string part = spare.Trick.Slots.Values.First().InstanceId;
            state.Data.Locked.Add(part);
            Check(state.SalePrice(spare.Id) == 0,"protected installed part keeps its host safe");
            state.Data.Locked.Remove(part);
            int balance = state.Data.Scrap;
            BlockWrite(() =>
            {
                state.SellItem(spare.Id);
                Check(state.Data.Scrap == balance && state.SalePrice(spare.Id) == 1 + spare.Trick.Slots.Count &&
                    state.SaveError.Length > 0,"failed scrap keeps the host, its parts and the original balance");
            });
        }
        finally
        {
            System.IO.File.WriteAllText(path,original);
            Check(state.OpenSlot(1,false,0), "restore test slot");
        }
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
        RejectInvalid(d => d.Equipped[ModuleType.Visor] = "");
        RejectInvalid(d => d.Inventory.Add(spare with { Id = "" }));
        RejectInvalid(d => d.TrickKeys[4] = "missing");
        RejectInvalid(d => d.TrickKeys[5] = "starter-Flip");
        var visor = new GearItem("invalid",ModuleType.Visor,ModuleRarity.Common,"Azure Visor",[]) {
            Gear = new(MineralType.Azure,1,[new("azure_damage",6)]) };
        RejectInvalid(d => d.Inventory.Add(visor with { Type = ModuleType.Hull }));
        RejectInvalid(d => d.Inventory.Add(visor with { Gear = visor.Gear with { Level = RiderGear.MaxLevel+1 } }));
        RejectInvalid(d => d.Inventory.Add(visor with { Gear = visor.Gear with { Passives = [new("azure_damage",7)] } }));
        RejectInvalid(d => d.Inventory.Add(visor with { Synergy = new(SynergyKind.Attunement,MineralType.Solar,Family:ModuleType.Visor) }));
        RejectInvalid(d => d.Inventory.Add(visor with { Trick = new TrickModule() }));
        RejectInvalid(d => d.Discoveries[0].PrimaryMineral = (MineralType)999);
        RejectInvalid(d => d.Discoveries.Add(d.Discoveries[0]));
        RejectInvalid(d => d.Discoveries[0].Areas[0].Goal = MissionGoal.Boss);
        RejectInvalid(d => d.Discoveries[0].Areas[1].Clears = 1);
        RejectInvalid(d => d.Discoveries[0].Areas = []);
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
            Check(state.GenerateDiscovery(ProbeTier.Basic) == null && state.Data.ProbeLaunchCount == 1 &&
                state.Data.Scrap == 10 && state.Data.Discoveries.Count == 1, "probe rollback");
            Check(state.PrepareMission(site.Id) && !state.ConfirmLanding() && state.ActiveMission == null &&
                state.GetDiscovery(site.Id).TimesVisited == 0 && state.GetDiscovery(site.Id).Areas[0].Visits == 0, "launch rollback");
            Check(System.IO.File.ReadAllText(path) == original, "original save preserved");
        });
        Check(state.PrepareMission(site.Id) && state.ConfirmLanding(), "launch retry");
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
        Check(!state.PrepareMission(site.Id,Campaign.Signal),"guardian lock");
        state.Equip(state.Loadout().TrickFor(1),2);
        Check(state.Power == 100,"duplicate binding");
        state.Purchase(GameState.Upgrade.Hull);
        Check(state.Power > 100 && site.MinPower == 90,"discovery persistence");
        int before = d.Inventory.Count;
        Check(LaunchNext(state) && state.ConfirmLanding(),"discover second mission");
        var failed = state.ActiveMission;
        state.DropEquipment(1);
        Check(failed.Cargo.Single(g => g.Gear != null).Type == ModuleType.Visor,"provisional rider drop");
        state.FailActiveMission();
        Check(d.Objective == 1 && d.Inventory.Count == before && site.Areas[failed.AreaIndex].Visits == 1 &&
            site.Areas[failed.AreaIndex].Clears == 0,"failed cargo and permanent reveal");
        state.Modify(GameState.Work.Unlock,"starter-Flip",TrickTrigger.OnComplete);
        var minerals = new Dictionary<MineralType,int> { [MineralType.Azure] = 8 };
        int total = Campaign.Objectives * Campaign.Sectors.Length;
        for (int i = 1; i < total; i++)
        {
            if (Campaign.Gate(d))
            {
                state.Travel();
                Check(d.Sector == i/Campaign.Objectives && d.Objective == 0,"sector travel");
            }
            Check(LaunchNext(state),"prepare contract");
            if (i == 1) Check(state.ActiveMission.Goal == failed.Goal && state.ActiveMission.AreaIndex == failed.AreaIndex,"retry area");
            Check(state.ActiveMission!.CampaignObjective,"objective flag");
            if (d.Objective+1 is 7 or 14) Check(state.ActiveMission.GearBudget >= 2,"milestone cargo");
            if (i == total - 1) return state.ActiveMission.Finale;
            Check(state.ConfirmLanding(),"chart saved");
            state.CompleteActiveMission(minerals,0);
            Check(CheckStory(state,i%Campaign.Objectives+1),"transmission milestone");
            var result = state.LastMissionResult!;
            if (i <= 3) Check(result.Gear.Single(g => g.Gear != null).Type == RiderGear.Slots[i-1],"no-kill rider drop");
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
        Check(d.ProbeLaunchCount == 30, "five surveys per sector");
        var site = d.Discoveries.First(s => s.Sector == Campaign.Last);
        Check(state.PrepareMission(site.Id,Campaign.Signal) && state.ActiveMission!.Power == 525 &&
            state.ConfirmLanding(),"prestige entry");
        state.CompleteActiveMission(new Dictionary<MineralType,int>(),0);
        Check(d.Prestige == 1 && Campaign.Challenge(d) == 550,"prestige scaling");
        Check(state.LastMissionResult?.Transmission == "" && CampaignStory.Archive(d).Count() == 37,"prestige keeps the ending");
        var random = new Random(271828);
        foreach (int power in new[] {100,250,500,700})
        {
            var counts = Enumerable.Range(0,10000).Select(_ => Campaign.Budget(power,random)).ToArray();
            GD.Print($"P{power}: {counts.Average():0.000} finds/clear in 10,000 rolls");
        }
        return true;
    }
}
