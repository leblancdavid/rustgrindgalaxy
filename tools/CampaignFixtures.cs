using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class CampaignFixtures : Node
{
    public bool StageExploration(GameState state)
    {
        if (!GameState.Smoke || state.FullKit || state.ActiveMission!=null) return false;
        var data = state.Data;
        Check(Enumerable.Range(0,5).Select(Campaign.UpgradeCost).SequenceEqual([25,50,130,260,465]) &&
            Enumerable.Range(0,5).Select(Campaign.MiningUpgradeCost).SequenceEqual([30,45,90,150,225]) &&
            Enumerable.Range(0,7).Select(Campaign.SystemCost).SequenceEqual([20,35,75,130,200,285,330]),"upgrade curve");
        data.HullLevel = data.Reactor = data.MiningShipLevel = 2;
        data.Scrap = 89;
        data.RecoveredMinerals[MineralType.Azure] = 40;
        state.Purchase(GameState.Upgrade.Hull);
        state.UpgradeMiningShip();
        state.ImproveSystem("Reactor");
        Check(data.HullLevel==2 && data.MiningShipLevel==2 && data.Reactor==2 && data.Scrap==89 && data.TotalMinerals==40,
            "third levels reject short payments");
        data.Scrap++;
        state.Purchase(GameState.Upgrade.Hull);
        Check(data.HullLevel==3 && data.Scrap==0 && data.TotalMinerals==0,"mixed third level");
        data.Scrap = 90;
        data.RecoveredMinerals[MineralType.Azure] = 75;
        state.UpgradeMiningShip();
        state.ImproveSystem("Reactor");
        Check(data.Reactor==3 && data.MiningShipLevel==3 && data.Scrap==0 && data.TotalMinerals==0,"exact third levels");

        // Choose a known sequence to exercise movement, marks, clocks and
        // late failure without depending on the random survey order.
        data.Sector = Campaign.Last;
        data.Objective = 6;
        data.CompletedMissionCount = 111;
        data.Scrap = 100;
        data.Core = 5;
        data.Armor = data.Reactor = 12;
        data.WorkshopUnlocked = true;
        state.PinRecipe(state.FindGear("starter-Flip").Trick.Slots[TrickTrigger.OnComplete]);
        for (int i=0;i<5;i++)
            Check(!Campaign.ExplorationReward(data,state.GenerateDiscovery(ProbeTier.Basic)),"no early exploration grant");
        var site = state.GenerateDiscovery(ProbeTier.Basic);
        // Same-second discoveries put the new destination at the bottom of the list.
        foreach (var discovery in data.Discoveries) discovery.CreatedAtUnix = site.CreatedAtUnix;
        var area = site.Areas[0];
        area.Approach = [MissionGoal.Salvage,MissionGoal.Hunt,MissionGoal.RailRush];
        area.Goal = MissionGoal.Timed;
        Check(Campaign.ExplorationReward(data,site) && Campaign.ValidStages(area,site.Sector),"sixth destination");
        return state.SaveCampaign() && state.OpenSlot(1,false,0);
    }

    public bool CheckStageTrial(GameState state)
    {
        if (!GameState.Smoke || !state.OpenSlot(1,false,0)) return false;
        var site = state.Data.Discoveries[5];
        var area = site.Areas[0];
        if (!state.StartTrial(site,0)) return false;
        var trial = state.ActiveMission!;
        Check(area.TrialBiomePassages && area.TrialExpandedRoute && area.TrialNewCrossings && area.TrialMineralRails &&
            trial.Route.MineralRails && trial.Route.NewCrossings && trial.Route.Expanded && trial.RunSeed==area.TrialSeed &&
            trial.Route.Segments.Count==MissionRoute.Length(site.DifficultyTier) &&
            trial.Route.Segments.Any(s=>s.Traversal?.Event==RideEvent.Signal),"only the final stage enters Arcade");
        state.EndPractice();
        int tools = state.Data.Extractors;
        Check(state.PrepareMission(site.Id) && state.ActiveMission is { Goal:MissionGoal.Timed, OnApproach:false,
            ExplorationReward:false, CampaignObjective:false } && state.ConfirmLanding(),"direct final revisit");
        state.CompleteActiveMission(new Dictionary<MineralType,int>(),0);
        Check(state.Data.Extractors==tools && state.Data.Installers==tools && state.Data.Objective==7 &&
            area.Clears==2 && area.TrialSeed==trial.RunSeed,"no repeat exploration bonus");

        Check(state.PrepareMission(site.Id,1) && state.ConfirmLanding(),"launch second area");
        var run = state.ActiveMission!;
        Check(run.OnApproach && run.Goal!=site.Areas[1].Goal,"capture approach");
        state.CaptureLaunch(run);
        state.FailActiveMission();
        Check(state.PrepareReplay(true,"",true) && state.ActiveMission!.Goal==run.Goal &&
            state.ActiveMission.Route.Segments.Select(s=>s.Kind).SequenceEqual(run.Route.Segments.Select(s=>s.Kind)),
            "replay saved stage on the same terrain");
        state.FailActiveMission();

        // Finishing a different area here must not pay again. A seventh
        // discovery pays its own bonus, with just one medal for the sector.
        var next = state.GenerateDiscovery(ProbeTier.Basic);
        foreach (var destination in new[] { state.GetDiscovery(site.Id), next })
        {
            bool extra = destination == next;
            var stock = state.Data.RecoveredMinerals[destination.PrimaryMineral];
            Check(state.PrepareMission(destination.Id,1) && FinishApproaches(state)==3 &&
                state.ActiveMission!.ExplorationReward==extra && state.ConfirmLanding(),"pending site bonus");
            state.CompleteActiveMission(new Dictionary<MineralType,int>(),0);
            if (extra) tools++;
            Check(state.Data.RecoveredMinerals[destination.PrimaryMineral]==stock+(extra ? Campaign.ExplorationMinerals : 0) &&
                state.Data.Extractors==tools && state.Data.Installers==tools,"one bonus per additional destination");
        }
        state.DeployDrill(site.Id);
        state.DispatchMiningShip(site.Id);
        Check(state.PrepareMission(site.Id,2) && state.ConfirmLanding(),"industry approach");
        state.FailActiveMission();
        Check(!state.ExpeditionReady && state.Data.DrillTrips==5 && state.PrepareMission(site.Id,2) &&
            state.ConfirmLanding() && state.ActiveMission!.OnApproach,"failed stage leaves industry unchanged");
        var stockBefore = state.Data.RecoveredMinerals[site.SecondaryMineral];
        state.CompleteActiveMission(new Dictionary<MineralType,int>(),0);
        Check(state.ExpeditionReady && state.Data.DrillTrips==4 && state.LastMissionResult!.DrillYield==7 &&
            state.Data.RecoveredMinerals[site.SecondaryMineral]==stockBefore+7,"stage extraction advances both mining operations");
        return state.SaveError=="" && state.OpenSlot(1,false,0) && state.Data.Objective==9 &&
            state.Data.Medals.Count(m=>m=="Last Orbit explorer")==1 && state.Data.Installers==2 && state.Data.Extractors==2;
    }

    public bool StageOrganizer(GameState state)
    {
        if (!GameState.Smoke || state.FullKit) return false;
        var first = state.GenerateDiscovery(ProbeTier.Basic);
        if (!state.PrepareMission(first.Id) || !state.ConfirmLanding()) return false;
        state.CompleteActiveMission(new Dictionary<MineralType,int>(),70);
        state.ClearLastMissionResult();
        state.Modify(GameState.Work.Unlock,"starter-Flip",TrickTrigger.OnComplete);
        var data = state.Data;
        var sample = data.Loose.Single();
        for (int i=0;i<24;i++) data.Loose.Add(sample with { InstanceId=$"test-{i}" });
        data.Favorites.Add("test-1");
        data.Locked.Add("test-2");
        return state.SaveCampaign();
    }

    public bool StageSignal(GameState state,int sector,int steps)
    {
        if (!GameState.Smoke || state.FullKit || state.ActiveMission!=null) return false;
        state.Data.Sector = sector;
        state.Data.Objective = steps==2 ? 6 : 13;
        var site = sector==0 ? state.Data.Discoveries[steps==2 ? 1 : 0] : state.GenerateDiscovery(ProbeTier.Basic);
        MissionGoal goal = sector>0 ? MissionGoal.Extraction : steps==2 ? MissionGoal.Timed : MissionGoal.Freestyle;
        if (!state.PrepareMission(site.Id,Array.FindIndex(site.Areas,a=>a.Goal==goal))) return false;
        FinishApproaches(state);
        var run = state.ActiveMission!;
        return run.SignalSteps==steps && run.Route.Segments.Count(s=>s.Traversal?.Event==RideEvent.Signal)==1 &&
            (goal!=MissionGoal.Freestyle || run.Route.Segments.Any(s=>s.Traversal==TraversalTile.Freestyle));
    }

    public bool CheckSignalTrial(GameState state)
    {
        if (!GameState.Smoke || state.LastMissionResult is not { Succeeded:true } result) return false;
        var site = state.GetDiscovery(result.DiscoveryId);
        state.ClearLastMissionResult();
        if (!state.StartTrial(site,result.AreaIndex)) return false;
        var trial = state.ActiveMission!;
        var signal = trial.Route.Segments.SingleOrDefault(s=>s.Traversal?.Event==RideEvent.Signal);
        bool valid = trial.RunSeed==site.Areas[result.AreaIndex].TrialSeed &&
            signal?.Traversal.Platforms.SequenceEqual(TraversalTile.Signal(site.Sector).Platforms)==true;
        state.EndPractice();
        return valid;
    }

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

    private static int FinishApproaches(GameState state, int minerals = 0)
    {
        int count = 0;
        while (state.ActiveMission is { OnApproach:true } run)
        {
            var site = state.GetDiscovery(run.DiscoveryId);
            var area = site.Areas[run.AreaIndex];
            int stage = area.StagesCleared, objective = state.Data.Objective;
            Check(run.Goal == area.CurrentGoal && !run.CampaignObjective && run.SignalSteps==0 && run.Reward==0 &&
                run.Route.Segments.Count==MissionRoute.StageLength(run.DifficultyTier,true) && state.ConfirmLanding(),"stage launch");
            state.CompleteActiveMission(new Dictionary<MineralType,int> { [run.PrimaryMineral] = minerals },0);
            Check(area.StagesCleared==stage+1 && state.Data.Objective==objective && area.Clears==0 && area.TrialSeed==null &&
                state.LastMissionResult is { NextStage.Length:>0, Transmission:"", ExplorationReward:false, ScrapReward:0 } &&
                state.GearFound==1 && !state.StartTrial(site,run.AreaIndex) &&
                state.SaveError=="" && state.PrepareMission(site.Id,run.AreaIndex),"bank stage without clearing area");
            count++;
        }
        return count;
    }

    // Simulate only the long score and rail requirements for the sector sweep.
    // RouteSmoke also plays both with the rider's actual input.
    public void FinishScoreTasks(GameState state,World world)
    {
        if (GameState.Smoke && state.ActiveMission?.Goal is MissionGoal.RailRush or MissionGoal.Freestyle)
            world.Credit(state.ActiveMission.Target);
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
            Check(LaunchNext(state) && FinishApproaches(state,30)==Campaign.ApproachCount(sector) &&
                state.ConfirmLanding(),"guardian approach");
            var mineral = state.ActiveMission!.PrimaryMineral;
            // Fund the fixed reference build independently of real player income.
            state.CompleteActiveMission(new Dictionary<MineralType,int> { [mineral] = 30 },45);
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

    // The guardian comparison chooses from earned spares without depending on bag layout.
    public string GuardianSpare(GameState state, string mode)
    {
        if (!GameState.Smoke || state.ActiveMission != null) return "";
        var kit = state.Loadout();
        var worn = kit.GetAllModules().Select(m => m.InstanceId).ToHashSet();
        return state.Data.Inventory.AsEnumerable().Reverse()
            .Where(item => !worn.Contains(item.Id) && (mode.EndsWith("-grabs")
                ? item.Type == ModuleType.Grab && item.Trick.Slots.GetValueOrDefault(TrickTrigger.During)?.Active.Role == SubmoduleRole.Offense
                : item.Type == ModuleType.Flip && (mode == "--compare-flips" || item.Trick.HasAttack(mode == "--ranged-flips"))))
            .Select(item => (item.Id, Power:Campaign.Rating(state.Data,kit.WithModule(item.Build(),3))))
            .OrderByDescending(item => item.Power).FirstOrDefault(item => item.Power > state.Power).Id ?? "";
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
                Check(chart.All(a=>Campaign.ValidStages(a,sector) &&
                    a.Approach.Length==(a.Goal==MissionGoal.Boss ? 0 : Campaign.ApproachCount(sector))),"distinct untimed stages");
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
        void Extract(int index, int carried)
        {
            Check(state.PrepareMission(first.Id,index) && state.ConfirmLanding(),"free landing");
            state.CompleteActiveMission(new Dictionary<MineralType,int>(),carried);
        }
        Extract(1,16);
        Check(state.Data.Objective == 1 && state.LastMissionResult.ScrapReward == 9 && state.Data.Scrap == 25,"opening reward");
        var paid = state.GenerateDiscovery(ProbeTier.DeepScan);
        Check(paid != null && state.Data.Scrap == 0,"paid deep probe");
        Extract(1,11);
        Check(state.Data.Objective == 1 && state.Data.Scrap == 20 && first.Areas[1].Clears == 2,"revisit funds next launch");
        Check(state.GenerateDiscovery(ProbeTier.Survey) != null && state.Data.Scrap == 5,"paid survey");
        Check(state.GenerateDiscovery(ProbeTier.Basic) != null && state.Data.Scrap == 0,"paid basic");
        var goal = first.Areas[2].Goal;
        Check(goal != MissionGoal.Extraction && state.PrepareMission(first.Id,2) && state.ActiveMission.Goal == goal &&
            state.ConfirmLanding(),"assignment comes from chart");
        state.FailActiveMission();
        state.Call("LoadData");
        Check(state.PrepareMission(first.Id,2) && state.ActiveMission.Goal == goal &&
            state.Data.Scrap == 0 && state.Data.ProbeLaunchCount == 4,"stable after reload");
        state.CancelLaunch();
        // Updating an old planet's deposits must keep the known jobs in place.
        state.Data.Discoveries[0].SecondaryMineral = MineralWheel.Opposite(state.Data.Discoveries[0].PrimaryMineral);
        state.Data.Discoveries[1].PrimaryMineral = MineralType.Lumen;
        state.Data.Discoveries[1].SecondaryMineral = MineralType.Umbra;
        Check(state.SaveCampaign(),"old deposits");
        state.Call("LoadData");
        first = state.Data.Discoveries[0];
        Check(first.Areas[1].Clears == 2 && first.Areas[2].Visits == 1 && first.Areas[2].Goal == goal,"landing history");
        var minerals = state.Data.Discoveries.Take(2).Select(s => s.Deposits).ToArray();
        // Load a pre-chart slot twice, including a planet with an invalid pair.
        first.SecondaryMineral = MineralWheel.Opposite(first.PrimaryMineral);
        foreach (var site in state.Data.Discoveries) site.Areas = null;
        Check(state.SaveCampaign(),"migration seed");
        state.Call("LoadData");
        var chart = state.Data.Discoveries.SelectMany(s => s.Areas).Select(a => a.Goal).ToArray();
        state.Call("LoadData");
        Check(state.Data.Discoveries.Take(2).All(s => MineralWheel.Distance(s.PrimaryMineral,s.SecondaryMineral)==1) &&
            minerals.SequenceEqual(state.Data.Discoveries.Take(2).Select(s => s.Deposits)),"old chart deposits");
        Check(chart.SequenceEqual(state.Data.Discoveries.SelectMany(s => s.Areas).Select(a => a.Goal)) &&
            state.Data.Objective == 1 && state.Data.Discoveries[0].Clears == 2 && state.Data.Inventory.Count > 0,
            "migration preserves progress");
        // Unrevealed objectives cannot influence the suggestion, even when an
        // unseen Extraction is available elsewhere on a migrated chart.
        first = state.Data.Discoveries[0];
        (first.Areas[0].Goal,first.Areas[1].Goal) = (MissionGoal.Hunt,MissionGoal.Extraction);
        Check(state.FundingLanding() == (first,0),"blind landing on migrated chart");
        return state.StartNewCampaign() && state.FinishPrologue();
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
        state.Data.RecoveredMinerals[MineralType.Azure] = 15;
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
            var legacy = System.Text.Json.JsonSerializer.SerializeToNode(old)!.AsObject();
            legacy.Remove("Style");
            legacy.Remove("Daily");
            legacy.Remove("PinnedChip");
            // An older late-sector chart must not acquire approaches on load.
            legacy["Sector"] = Campaign.Last;
            legacy["Discoveries"]![0]!["Sector"] = Campaign.Last;
            foreach (var landing in legacy["Discoveries"]![0]!["Areas"]!.AsArray())
                foreach (string key in new[] { "TrialSeed", "TrialOpening", "TrialSignal", "TrialBiomePassages", "TrialGravityDrop", "TrialExpandedRoute", "TrialNewCrossings", "TrialMineralRails", "Trial", "Approach", "StagesCleared" })
                    landing!.AsObject().Remove(key);
            System.IO.File.WriteAllText(path,legacy.ToJsonString());
            Check(state.Preview(1).Time > 0 && state.OpenSlot(1,false,0), "load four-key save");
            Check(state.Data.Style.Available==1 && state.Data.Daily==null && !state.StartTrial(site),
                "older slot starts with original colors and no uncleared race");
            Check(state.Data.Discoveries[0].Areas.All(a=>!a.TrialBiomePassages && !a.TrialGravityDrop && !a.TrialExpandedRoute &&
                !a.TrialNewCrossings && !a.TrialMineralRails && !a.OnApproach && a.StageLabel=="") &&
                state.Data.Discoveries[0].Areas.Select(a=>a.CurrentGoal).SequenceEqual(site.Areas.Select(a=>a.Goal)),
                "older slot keeps its single-stage assignments");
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
            state.Data.WorkshopUnlocked = true;
            state.PinRecipe(spare.Trick.Slots.Values.First());
            Check(state.SalePrice(spare.Id)==0,"pin protects the host");
            state.SellItems([spare.Id]);
            Check(state.FindGear(spare.Id)!=null,"cannot bulk scrap a pinned chip");
            state.PinRecipe(null);
            var starter = state.FindGear("starter-Flip").Trick.Slots[TrickTrigger.OnComplete];
            state.PinRecipe(starter);
            state.Modify(GameState.Work.Inject,"starter-Flip",TrickTrigger.OnComplete);
            Check(starter.Rank==1 && state.Data.PinnedChip=="" && state.RecipeProgress().Text=="","upgrade clears pin");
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
        RejectInvalid(d => d.Style.Paint = 1);
        RejectInvalid(d => d.Discoveries[0].Areas[0].TrialSignal = 1);
        RejectInvalid(d => d.Discoveries[0].Areas[0].TrialGravityDrop = true);
        RejectInvalid(d => d.Discoveries[0].Areas[0].TrialExpandedRoute = true);
        RejectInvalid(d => d.Discoveries[0].Areas[0].TrialNewCrossings = true);
        RejectInvalid(d => d.Discoveries[0].Areas[0].TrialMineralRails = true);
        RejectInvalid(d => d.Discoveries[0].Areas[0].Approach = null);
        RejectInvalid(d => d.Discoveries[0].Areas[0].StagesCleared = 1);
        RejectInvalid(d => d.Discoveries[0].Areas[0].Approach = [MissionGoal.Boss]);
        RejectInvalid(d =>
        {
            d.Sector = d.Discoveries[0].Sector = Campaign.Last;
            d.Discoveries[0].Areas[0].Approach = [MissionGoal.Hunt,MissionGoal.Hunt,MissionGoal.RailRush];
        });
        RejectInvalid(d =>
        {
            d.Sector = d.Discoveries[0].Sector = 1;
            d.Discoveries[0].Areas[0] = new() { Goal = MissionGoal.Siege, Approach = [MissionGoal.Vault] };
        });
        RejectInvalid(d =>
        {
            d.Sector = d.Discoveries[0].Sector = 1;
            d.Discoveries[0].Areas[0] = new() { Goal = MissionGoal.Extraction, Approach = [MissionGoal.Hunt],
                StagesCleared = 1, Visits = 1, TrialSeed = 731 };
        });
        RejectInvalid(d => d.Daily = new() { Day = 1, Ticks = 1, TickRate = 0, Recording = Guid.NewGuid() });
        RejectInvalid(d => d.Style.Mastered.Add(200));
        RejectInvalid(d => { d.Style.Best[100] = 299; d.Style.Mastered.Add(100); });
        RejectInvalid(d => d.Daily = new() { Day = GameState.Today, Ticks = TrialRecord.MaxTicks+1, Recording = Guid.NewGuid() });
        RejectInvalid(d => d.Daily = new() { Ticks = 100, Recording = Guid.NewGuid() });
        RejectInvalid(d => d.Discoveries[0].Areas[0].Trial = new() { Ticks = 10, Recording = Guid.NewGuid() });
        var visor = new GearItem("invalid",ModuleType.Visor,ModuleRarity.Common,"Azure Visor",[]) {
            Gear = new(MineralType.Azure,1,[new("azure_damage",6)]) };
        RejectInvalid(d => d.Inventory.Add(visor with { Type = ModuleType.Hull }));
        RejectInvalid(d => d.Inventory.Add(visor with { Gear = visor.Gear with { Level = RiderGear.MaxLevel+1 } }));
        RejectInvalid(d => d.Inventory.Add(visor with { Gear = visor.Gear with { Passives = [new("azure_damage",7)] } }));
        RejectInvalid(d => d.Inventory.Add(visor with { Synergy = new(SynergyKind.Attunement,MineralType.Solar,Family:ModuleType.Visor) }));
        RejectInvalid(d => d.Inventory.Add(visor with { Trick = new TrickModule() }));
        RejectInvalid(d => d.Inventory.Add(visor with { OllieBonus = new("ollie_charge",10) }));
        var jump = GearItem.Roll(ModuleType.Ollie,new Random(55));
        RejectInvalid(d => d.Inventory.Add(jump with { OllieBonus = new("grind_speed",8) }));
        RejectInvalid(d => d.Inventory.Add(jump with { OllieBonus = new("ollie_charge",21) }));
        RejectInvalid(d => d.Discoveries[0].PrimaryMineral = (MineralType)999);
        RejectInvalid(d => d.Discoveries.Add(d.Discoveries[0]));
        RejectInvalid(d => d.Discoveries[0].Areas[0].Goal = MissionGoal.Boss);
        RejectInvalid(d => d.Discoveries[0].Areas[1].Clears = 1);
        RejectInvalid(d => d.Discoveries[0].Areas = []);
        void BlockWrite(Action action,string suffix = "")
        {
            // Occupy only the smoke save's staging path. Always release it, even on assertion failure.
            string staging = path + suffix + ".tmp";
            System.IO.Directory.CreateDirectory(staging);
            try { action(); }
            finally { System.IO.Directory.Delete(staging); }
        }
        // Yesterday's faster daily should have no bearing on today's run.
        state.Data.Daily = new() { Day = GameState.Today-1, Ticks = 1, Recording = Guid.NewGuid() };
        Check(state.StartTrial(),"start next daily");
        var race = state.ActiveMission!.Race!;
        Check(race.PersonalBest==null && race.Previous.Count==0,"reset daily target");
        race.Trace.AddRange(new RiderModel.RacePose[3]);
        BlockWrite(() =>
        {
            Check(state.FinishTrial(race,2)=="Record save failed" && state.Data.Daily.Ticks==1 &&
                System.IO.File.ReadAllText(path)==original, "record rollback");
        });
        BlockWrite(() =>
        {
            Check(state.FinishTrial(race,2).Contains("Ghost unavailable") && state.Data.Daily.Ticks==2,
                "a blocked ghost write must keep the time");
        }, ".daily.ghost");
        state.EndPractice();
        Check(state.OpenSlot(1,false,0) && state.Data.Daily.Ticks==2 && state.StartTrial() &&
            state.ActiveMission!.Race is { PersonalBest.Ticks:2, Previous.Count:0 }, "reload time without ghost");
        state.EndPractice();
        System.IO.File.WriteAllText(path,original);
        Check(state.OpenSlot(1,false,0), "restore slot after daily");
        state.Data.WorkshopUnlocked = true;
        BlockWrite(() =>
        {
            Check(state.CraftTool(GameState.Work.BuyExtractor).Contains("Change canceled") &&
                state.Data.Scrap == 10 && state.Data.TotalMinerals == 15 && state.Data.Extractors == 0, "tool rollback");
            Check(state.CraftPart("ice_lance",ModuleType.Flip).Contains("Change canceled") &&
                state.Data.Scrap == 10 && state.Data.TotalMinerals == 15 && state.Data.Loose.Count == 0, "socket part rollback");
            Check(state.Modify(GameState.Work.LevelUp,"starter-Flip",TrickTrigger.OnStart).Contains("Change canceled") &&
                state.FindGear("starter-Flip").Trick.Level == 1 && state.Data.RecoveredMinerals[MineralType.Azure] == 15,
                "failed module upgrade restores the level and minerals");
            state.Data.Inventory.Add(spare);
            var only = spare.Trick.Slots.Single();
            state.Data.Installers = state.Data.Extractors = 1;
            state.Data.Loose.Add(new("incoming",ModuleRarity.Common,"rocket_kick",[new("forward_burst",5)]));
            Check(state.Modify(GameState.Work.Swap,"starter-Flip",TrickTrigger.OnComplete,"incoming").Contains("permanent"),
                "cannot replace a permanent starter chip");
            Check(state.Modify(GameState.Work.Extract,spare.Id,only.Key).Contains("Keep one") &&
                state.Modify(GameState.Work.Salvage,spare.Id,only.Key,confirmed:true).Contains("Keep one"),
                "cannot empty a trick");
            Check(state.Modify(GameState.Work.Swap,spare.Id,only.Key,"incoming").Contains("Change canceled") &&
                state.Data.Installers == 1 && state.Data.Extractors == 1 && state.Data.Loose.Single().InstanceId == "incoming" &&
                state.FindGear(spare.Id).Trick.Slots.Single().Value.InstanceId == only.Value.InstanceId, "single chip swap rollback");
        });
        Check(state.OpenSlot(1,false,0), "restore slot after blocked crafting");
        BlockWrite(() =>
        {
            state.Purchase(GameState.Upgrade.Hull);
            Check(state.Data.HullLevel == 0 && state.Data.Scrap == 10 && state.Data.RecoveredMinerals[MineralType.Azure] == 15 &&
                state.SaveError.Length > 0, "mixed purchase rollback");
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
        var stats = new RiderStats();
        stats.Resolve(state.Loadout());
        Check(stats["landing_recovery"] == -.1f && stats["rotation_acceleration"] == 0,"starter flip recovery");
        var site = d.Discoveries.First();
        Check(site.MinPower == 90 && site.MaxPower == 110,"discovery range");
        Check(!state.PrepareMission(site.Id,Campaign.Signal),"guardian lock");
        state.Equip(state.Loadout().TrickFor(1),2);
        Check(state.Power == 100,"duplicate binding");
        Check(state.CanUpgrade(GameState.Upgrade.Hull),"opening haul can fund a first upgrade");
        int before = d.Inventory.Count;
        Check(LaunchNext(state) && state.ConfirmLanding(),"discover second mission");
        var failed = state.ActiveMission;
        state.DropEquipment(1);
        Check(failed.Cargo.Single(g => g.Gear != null).Type == ModuleType.Visor,"provisional rider drop");
        state.FailActiveMission();
        Check(d.Objective == 1 && d.Inventory.Count == before && site.Areas[failed.AreaIndex].Visits == 1 &&
            site.Areas[failed.AreaIndex].Clears == 0,"failed cargo and permanent reveal");
        state.Modify(GameState.Work.Unlock,"starter-Flip",TrickTrigger.OnComplete);
        int total = Campaign.Objectives * Campaign.Sectors.Length;
        int stages = 0;
        for (int i = 1; i < total; i++)
        {
            if (Campaign.Gate(d))
            {
                state.Travel();
                Check(d.Sector == i/Campaign.Objectives && d.Objective == 0,"sector travel");
                if (d.Sector == 2)
                {
                    stats.Resolve(state.Loadout());
                    Check(stats["ultimate_charge"] == .1f,"Overclock doubles its charge bonus");
                }
            }
            Check(LaunchNext(state),"prepare contract");
            stages += FinishApproaches(state);
            if (i == 1) Check(state.ActiveMission.Goal == failed.Goal && state.ActiveMission.AreaIndex == failed.AreaIndex,"retry area");
            Check(state.ActiveMission!.CampaignObjective,"objective flag");
            if (d.Objective+1 is 7 or 14) Check(state.ActiveMission.GearBudget >= 2,"milestone cargo");
            if (i == total - 1) return state.ActiveMission.Finale;
            Check(state.ConfirmLanding(),"chart saved");
            // Reproduce the three-clear playtest balance: 16/10 from the opener,
            // then 32 scrap and 20 minerals per clear including mission rewards.
            int minerals = i <= 2 ? 19 : 8;
            int scrap = i <= 2 ? 32 - state.ActiveMission.Reward : 0;
            state.CompleteActiveMission(new Dictionary<MineralType,int> { [MineralType.Azure] = minerals },scrap);
            Check(CheckStory(state,i%Campaign.Objectives+1),"transmission milestone");
            var result = state.LastMissionResult!;
            if (i <= 3) Check(result.Gear.Single(g => g.Gear != null).Type == RiderGear.Slots[i-1],"no-kill rider drop");
            Check(result.TotalCollected == minerals + result.MineralBonus && result.Scrap == scrap + result.ScrapReward, "extraction rewards");
            if (i is >= 5 and <= 9)
                Check(result.DrillYield == 2 && result.DrillMineral == site.SecondaryMineral, "drill receipt");
            if (i == 2)
            {
                Check(d.Scrap == 80 && state.GetTotalRecoveredMinerals() == 50,"three-clear haul");
                state.Purchase(GameState.Upgrade.Hull);
                state.Purchase(GameState.Upgrade.Hull);
                Check(d.HullLevel == 2 && d.Scrap == 5 && !state.CanUpgrade(GameState.Upgrade.Hull) &&
                    state.CanUpgrade(GameState.Upgrade.Ollie),"two hull levels or split the budget");
                Check(state.Power > 100 && site.MinPower == 90,"discovery persistence");
                state.DeployDrill(site.Id);
                Check(d.DrillTrips == 0 && d.Scrap == 5,"save the Basic probe budget on a rejected drill");
                state.ImproveSystem("Reactor");
                Check(d.Reactor == 1 && d.TotalMinerals == 30,"first reactor level");
                state.ImproveSystem("Reactor");
                state.ImproveSystem("Armor");
                Check(d.Reactor == 1 && d.Armor == 1 && d.TotalMinerals == 10,"first system levels and rejected second purchase");
            }
            if (i == 4)
            {
                int balance = d.Scrap;
                state.DeployDrill(site.Id);
                Check(d.DrillTrips == 5 && d.Scrap == balance - 15,"drill");
            }
            if (i == 9) Check(d.DrillTrips == 0,"depletion");
            Check(d.CompletedMissionCount == i+1+stages,"settle once");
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
        Check(state.SaveError == "" && Campaign.Finished(d) && d.CompletedMissionCount == 346 &&
            d.Discoveries.Sum(s=>s.Areas.Sum(a=>a.Clears))==126,"reload finale");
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
