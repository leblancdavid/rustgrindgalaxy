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

    public static Run Play(int seed, Strategy strategy)
    {
        var result = new Run(seed, strategy);
        var d = new GameData { CampaignVersion = 1 };
        var kit = PowerBench.Kit();
        int minerals = 0, dry = 0, gearGap = 0;
        var player = new Random(seed);
        double skill = .68 + .24 * player.NextDouble();
        double speed = 245 + 50 * player.NextDouble();
        int power = Campaign.Rating(d, kit);
        while (!Campaign.Finished(d))
        {
            if (d.Sector == 2)
            {
                kit = kit.WithModule(TrickModule.StarterUltimate().Build());
                power = Campaign.Rating(d, kit);
            }
            int entry = power, failures = result.Failures, finds = result.Finds, revisits = result.Revisits;
            while (d.Objective < Campaign.Objectives)
            {
                bool needsSite = d.Objective < Campaign.AreaClears && d.Objective % Campaign.AreasPerSite == 0;
                bool revisit = needsSite && d.Scrap < Campaign.ProbeCost(d,ProbeTier.Basic);
                if (needsSite && !revisit)
                {
                    var probe = (ProbeTier)player.Next(3);
                    if (d.Scrap < Campaign.ProbeCost(d,probe)) probe = ProbeTier.Basic;
                    int price = Campaign.ProbeCost(d,probe);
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
                var area = site.Areas[signal ? Campaign.Signal : d.Objective % Campaign.AreasPerSite];
                if (revisit && (area.Goal != MissionGoal.Extraction || area.Clears == 0))
                    throw new InvalidOperationException("No known extraction for a free revisit");
                if (result.Clears == 0)
                {
                    var tutorial = site.Areas.Single(a => a.Goal == MissionGoal.Extraction);
                    (tutorial.Goal,area.Goal) = (area.Goal,tutorial.Goal);
                }
                var goal = area.Goal;
                int mission = Campaign.MissionPower(site, goal);
                // Independent streams keep later objectives paired across spending strategies.
                var rng = new Random(unchecked(seed * 1009 + (revisit ? ~result.Clears : result.Clears)));
                double ratio = (double)power / mission;
                double chance = Math.Clamp(skill + .25 * Math.Log2(ratio) - (goal == MissionGoal.Boss ? .15 : 0), .05, .98);
                double length = (result.Clears == 0 ? 12 : MissionRoute.Length(tier)) * MissionRoute.Width;
                // At the model's central speed, 7 s for the lesson, jumps and
                // dome puts the first ride near the 63 s FirstFlight median.
                double fight = result.Clears == 0 ? 7 : CombatSeconds(goal, tier) / Math.Clamp(ratio, .5, 2);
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
                        if (!revisit && result.Seconds <= 3600) result.FirstHourClears++;
                        result.ShipSeconds += 60 + 180 * rng.NextDouble();
                        break;
                    }
                    if (timedOut) result.Timeouts++;
                    result.Failures++;
                    result.FailureSeconds += timedOut ? MissionRoute.TimeLimit(goal, tier) : elapsed * (.35 + .6 * rng.NextDouble());
                    result.ShipSeconds += 45;
                    if (attempt == AttemptLimit)
                        return result with { Status = $"attempt limit S{d.Sector+1}.{d.Objective+1} {goal}" };
                }

                int before = power;
                int budget = Campaign.GearBudget(mission,runSeed,revisit ? 0 : d.Objective+1);
                var piece = Campaign.RiderDrop(result.Clears + result.Revisits, mission, runSeed, goal == MissionGoal.Boss, d.Sector >= 2);
                result.Finds += budget + (piece == null ? 0 : 1);
                if (goal == MissionGoal.Boss)
                    result.Sectors.Add(new(d.Sector, result.Seconds / 3600, entry, power,
                        result.Failures - failures, result.Finds - finds, result.Revisits - revisits, kit.HasRangedAirTrick));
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
                d.Scrap += MissionRoute.Reward(goal, tier);
                d.WorkshopUnlocked = true;
                // Stress a player who spends a larger haul entirely on systems.
                minerals += strategy == Strategy.AllMinerals ? rng.Next(15,26) : rng.Next(3,8);
                Spend(d, strategy, ref minerals, revisit);
                int afterGear = power;
                power = Campaign.Rating(d, kit);
                if (power > afterGear) result.PurchaseGains++;
                if (power > before) { result.Upgrades++; dry = 0; }
                else result.LongestDrySpell = Math.Max(result.LongestDrySpell, ++dry);
                if (Campaign.CountsForCampaign(d,site,Array.IndexOf(site.Areas,area)) == revisit)
                    throw new InvalidOperationException("Duplicate or ineligible landing");
                area.Clears++;
                if (revisit)
                {
                    result.Revisits++;
                    if (d.Scrap < Campaign.ProbeCost(d,ProbeTier.Basic))
                        return result with { Status = $"probe S{d.Sector+1}" };
                    continue;
                }
                result.Clears++;
                d.Objective++;
            }
            if (Campaign.Gate(d))
            {
                if (d.Scrap < Campaign.EngineCost(d)) return result with { Status = $"engine S{d.Sector+1}" };
                d.Scrap -= Campaign.EngineCost(d);
                d.Sector++;
                d.Objective = 0;
            }
        }
        return result;
    }

    static void Spend(GameData d, Strategy strategy, ref int minerals, bool revisit)
    {
        // Budget the engine over the sector's clears. SpendFirst still risks
        // running out of probe scrap; a recovery ride goes straight to the probe.
        int reserve = strategy == Strategy.SpendFirst ? 0 : Campaign.ProbeCost(d,ProbeTier.Basic);
        if (d.Sector < Campaign.Last)
            reserve += Campaign.EngineCost(d) * (d.Objective + 1) / Campaign.Objectives;
        while (!revisit && d.HullLevel < GameState.MaxLevel && d.Scrap >= Campaign.UpgradeCost(d.HullLevel)+reserve)
            d.Scrap -= Campaign.UpgradeCost(d.HullLevel++);
        while (!revisit && strategy == Strategy.SpendFirst && d.OllieLevel < GameState.MaxLevel &&
            d.Scrap >= Campaign.UpgradeCost(d.OllieLevel)+reserve)
            d.Scrap -= Campaign.UpgradeCost(d.OllieLevel++);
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
            int cost = Campaign.SystemCost(core ? d.Core : level);
            if (minerals < cost) break;
            minerals -= cost;
            if (core) d.Core++;
            else if (reactor) d.Reactor++;
            else d.Armor++;
        }
    }
}
