enum Strategy { Balanced, ReactorFirst, ArmorFirst, NoDrops, SpendFirst, AllMinerals, CompareTricks, CompareGear }

record SectorResult(int Sector, double Hours, int EntryPower, int BossPower, int Failures, int Finds, int Revisits,
    bool RangedAirTrick);
record Run(int Seed, Strategy Strategy)
{
    public List<SectorResult> Sectors { get; } = new();
    public double ClearSeconds, FailureSeconds, ShipSeconds, FirstClearSeconds, FirstPaidSeconds;
    public double Seconds => ClearSeconds + FailureSeconds + ShipSeconds;
    public int Failures, Timeouts, Clears, Finds, Upgrades, LongestDrySpell, Probes, ProbeScrap;
    public int Revisits, FirstHourClears, GearUpgrades, PurchaseGains, LongestGearGap;
    public int EngineRevisits, RevisitFailures, ScrapLeft, Approaches;
    public double RevisitSeconds;
    public string Status = "complete";
}

static class CampaignSim
{
    // Provisional behavior assumptions. Keep them separate from authored game rules.
    const int AttemptLimit = 12;
    static double CombatSeconds(MissionGoal goal, int tier) => goal switch
    {
        MissionGoal.Timed or MissionGoal.Escape => 0, MissionGoal.Courier => 6, MissionGoal.Rush => 10,
        MissionGoal.Boss => 150, MissionGoal.Miniboss => 90, MissionGoal.Bounty => 15,
        MissionGoal.Hunt or MissionGoal.Recovery => MissionRoute.Quota(tier) * 7,
        MissionGoal.Vault => 100, MissionGoal.Siege => 90 + MissionRoute.Targets(goal,tier) * 7, _ => 40
    };

    public static Run Play(int seed, Strategy strategy, Prices prices)
    {
        var result = new Run(seed, strategy);
        var d = new GameData { CampaignVersion = 1 };
        var kit = PowerBench.Kit();
        int minerals = 0, dry = 0, gearGap = 0;
        var player = new Random(seed);
        double skill = .68 + .24 * player.NextDouble();
        double speed = 245 + 50 * player.NextDouble();
        int power = Campaign.Rating(d, kit);
        Random funding = null;
        while (!Campaign.Finished(d))
        {
            if (d.Sector == 2)
            {
                kit = kit.WithModule(TrickModule.StarterUltimate().Build());
                power = Campaign.Rating(d, kit);
            }
            int entry = power, failures = result.Failures, finds = result.Finds, revisits = result.Revisits;
            var boss = (Hours:0d, Power:0, Ranged:false);
            // Travel can take several free Extraction runs. Keep their costs and
            // drops in the departing sector, but snapshot the guardian before loot.
            while (d.Objective < Campaign.Objectives || Campaign.Gate(d) && d.Scrap < prices.Engine(d))
            {
                bool needsEngine = Campaign.Gate(d);
                bool needsSite = d.Objective < Campaign.AreaClears &&
                    d.Discoveries.Count(s => s.Sector == d.Sector) <= d.Objective / Campaign.AreasPerSite;
                bool revisit = needsEngine || needsSite && d.Scrap < prices.Probe(d,ProbeTier.Basic);
                if (needsSite && !revisit)
                {
                    var probe = (ProbeTier)player.Next(3);
                    if (d.Scrap < prices.Probe(d,probe)) probe = ProbeTier.Basic;
                    int price = prices.Probe(d,probe);
                    d.Scrap -= price;
                    result.ProbeScrap += price;
                    result.Probes = ++d.ProbeLaunchCount;
                    var found = new DiscoveryRecord { ProbeTier = probe, Seed = player.NextInt64() };
                    Campaign.Survey(d,found,power);
                    d.Discoveries.Add(found);
                    result.ShipSeconds += 15;
                    if (result.Probes == 2) result.FirstPaidSeconds = result.Seconds;
                }
                bool signal = d.Objective == Campaign.AreaClears;
                // Area 1 of the first planet is this pilot's known Extraction.
                var site = revisit ? d.Discoveries[0] : signal ? d.Discoveries.First(s => s.Sector == d.Sector) : d.Discoveries[^1];
                int tier = site.DifficultyTier;
                var area = site.Areas[revisit ? 0 : signal ? Campaign.Signal : d.Objective % Campaign.AreasPerSite];
                if (revisit && (area.Goal != MissionGoal.Extraction || area.Clears == 0))
                    throw new InvalidOperationException("No known extraction for a free revisit");
                if (result.Clears == 0)
                {
                    var tutorial = site.Areas.Single(a => a.Goal == MissionGoal.Extraction);
                    (tutorial.Goal,area.Goal) = (area.Goal,tutorial.Goal);
                }
                bool approach = area.OnApproach;
                var goal = area.CurrentGoal;
                int mission = Campaign.MissionPower(site, goal);
                // Continue the funding stream across repeats at the same clear
                // without shifting the random rolls for later campaign objectives.
                var rng = revisit ? funding ??= new Random(unchecked(seed * 1009 + ~result.Clears))
                    : new Random(unchecked(seed * 1009 + result.Clears + (approach ? 200*(1+area.StagesCleared) : 0)));
                double start = result.Seconds;
                double ratio = (double)power / mission;
                double chance = Math.Clamp(skill + .25 * Math.Log2(ratio) - (goal == MissionGoal.Boss ? .15 : 0), .05, .98);
                double length = (result.Clears == 0 ? 12 : MissionRoute.StageLength(tier,approach)) * MissionRoute.Width;
                // At the model's central speed, 7 s for the lesson, jumps and
                // dome puts the first ride near the 63 s FirstFlight median.
                double fight = result.Clears == 0 ? 7 : CombatSeconds(goal, tier) / Math.Clamp(ratio, .5, 2);
                if (approach && goal is MissionGoal.Hunt or MissionGoal.Recovery) fight *= 2;
                int runSeed;
                for (int attempt = 1; ; attempt++)
                {
                    area.Visits++;
                    runSeed = rng.Next();
                    double elapsed = length / (speed * (.9 + .25 * rng.NextDouble())) + fight;
                    bool timedOut = MissionRoute.Timed(goal) && elapsed > MissionRoute.TimeLimit(goal, tier);
                    if (rng.NextDouble() < chance && !timedOut)
                    {
                        result.ClearSeconds += elapsed;
                        if (result.Clears == 0) result.FirstClearSeconds = result.Seconds;
                        if (!revisit && !approach && result.Seconds <= 3600) result.FirstHourClears++;
                        // Take the direct continuation from stage results.
                        result.ShipSeconds += approach ? 15 : 60 + 180 * rng.NextDouble();
                        break;
                    }
                    if (timedOut) result.Timeouts++;
                    result.Failures++;
                    if (revisit) result.RevisitFailures++;
                    result.FailureSeconds += timedOut ? MissionRoute.TimeLimit(goal, tier) : elapsed * (.35 + .6 * rng.NextDouble());
                    result.ShipSeconds += 45;
                    if (attempt == AttemptLimit)
                    {
                        if (revisit) result.RevisitSeconds += result.Seconds - start;
                        string job = needsEngine ? "engine" : revisit ? "probe" : $"{d.Objective+1} {goal}";
                        return result with { Status = $"attempt limit S{d.Sector+1}.{job}", ScrapLeft = d.Scrap };
                    }
                }

                int before = power;
                int budget = approach ? 1 : Campaign.GearBudget(mission,runSeed,revisit ? 0 : d.Objective+1);
                var piece = approach ? null : Campaign.RiderDrop(result.Clears + result.Revisits + result.Approaches,
                    mission, runSeed, goal == MissionGoal.Boss, d.Sector >= 2);
                result.Finds += budget + (piece == null ? 0 : 1);
                if (signal) boss = (result.Seconds / 3600, power, kit.HasRangedAirTrick);
                if (strategy != Strategy.NoDrops)
                {
                    // CompareTricks makes the same host choices, leaving the three passive slots empty.
                    bool compare = strategy is Strategy.CompareTricks or Strategy.CompareGear;
                    if (strategy == Strategy.CompareGear && piece != null)
                    {
                        var candidate = kit.WithModule(piece.Build());
                        int rating = Campaign.Rating(d,candidate);
                        if (rating >= power) (kit,power) = (candidate,rating);
                    }
                    for (int i = 0; i < budget; i++)
                    {
                        var loot = Campaign.CargoRandom(runSeed,i);
                        loot.NextDouble(); // Tuner roll precedes the cargo type.
                        bool first = result.Clears == 0 && i == 0;
                        var type = first ? ModuleType.Grab : Campaign.CargoType(d, mission, loot);
                        if (type == null || !compare && type != ModuleType.Flip) continue;
                        var item = (first ? Campaign.FirstGrab(loot) : Campaign.Host(mission,type.Value,loot,ultimatesUnlocked:d.Sector >= 2)).Build();
                        var (key,rating) = compare ? Campaign.BestSwap(d,kit,item) :
                            (1,Campaign.Rating(d,kit.WithModule(item)));
                        // Equip the opening Nose grab, then keep only Power gains.
                        if (first || rating > power) (kit, power) = (kit.WithModule(item,key), rating);
                    }
                }
                if (power > before) { result.GearUpgrades++; gearGap = 0; }
                else result.LongestGearGap = Math.Max(result.LongestGearGap, ++gearGap);
                d.Scrap += (approach ? 0 : MissionRoute.Reward(goal, tier)) + prices.CarriedScrap;
                d.WorkshopUnlocked = true;
                // Stress a player who spends a larger haul entirely on systems.
                for (int pass=0;pass<(approach ? 2 : 1);pass++)
                    minerals += strategy == Strategy.AllMinerals ? rng.Next(15,26) : rng.Next(3,8);
                if (!approach && !prices.SkipUpgrades) Spend(d, strategy, ref minerals, revisit, prices);
                int afterGear = power;
                power = Campaign.Rating(d, kit);
                if (power > afterGear) result.PurchaseGains++;
                if (power > before) { result.Upgrades++; dry = 0; }
                else result.LongestDrySpell = Math.Max(result.LongestDrySpell, ++dry);
                if (Campaign.CountsForCampaign(d,site,Array.IndexOf(site.Areas,area)) == revisit)
                    throw new InvalidOperationException("Duplicate or ineligible landing");
                if (approach)
                {
                    area.StagesCleared++;
                    result.Approaches++;
                    continue;
                }
                area.Clears++;
                if (revisit)
                {
                    result.Revisits++;
                    if (needsEngine) result.EngineRevisits++;
                    result.RevisitSeconds += result.Seconds - start;
                    continue;
                }
                funding = null;
                result.Clears++;
                d.Objective++;
            }
            result.Sectors.Add(new(d.Sector, boss.Hours, entry, boss.Power,
                result.Failures - failures, result.Finds - finds, result.Revisits - revisits, boss.Ranged));
            if (Campaign.Gate(d))
            {
                d.Scrap -= prices.Engine(d);
                d.Sector++;
                d.Objective = 0;
            }
        }
        result.ScrapLeft = d.Scrap;
        return result;
    }

    static void Spend(GameData d, Strategy strategy, ref int minerals, bool revisit, Prices prices)
    {
        // Budget the engine over the sector's clears. SpendFirst still risks
        // running out of probe scrap. Save all revisit scrap for travel or probes.
        int reserve = strategy == Strategy.SpendFirst ? 0 : prices.Probe(d,ProbeTier.Basic);
        if (d.Sector < Campaign.Last)
            reserve += prices.Engine(d) * (d.Objective + 1) / Campaign.Objectives;
        while (!revisit && d.HullLevel < GameState.MaxLevel && d.Scrap >= prices.Upgrade(d.HullLevel)+reserve)
            d.Scrap -= prices.Upgrade(d.HullLevel++);
        while (!revisit && strategy == Strategy.SpendFirst && d.OllieLevel < GameState.MaxLevel &&
            d.Scrap >= prices.Upgrade(d.OllieLevel)+reserve)
            d.Scrap -= prices.Upgrade(d.OllieLevel++);
        while (true)
        {
            int limit = Campaign.SystemLimit(d);
            bool reactor = strategy switch
            {
                Strategy.ReactorFirst => d.Reactor < limit,
                Strategy.ArmorFirst => d.Armor == limit,
                _ => d.Reactor <= d.Armor
            };
            int level = reactor ? d.Reactor : d.Armor;
            bool core = level == limit;
            if (core && d.Core >= d.Sector + 1) break;
            int cost = prices.SystemCost(core ? d.Core : level);
            if (minerals < cost) break;
            minerals -= cost;
            if (core) d.Core++;
            else if (reactor) d.Reactor++;
            else d.Armor++;
        }
    }
}
