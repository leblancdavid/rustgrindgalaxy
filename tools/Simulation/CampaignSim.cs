enum Strategy { Balanced, ReactorFirst, ArmorFirst, NoDrops }

record SectorResult(int Sector, double Hours, int EntryPower, int BossPower, int Failures, int Finds);
record Run(int Seed, Strategy Strategy)
{
    public List<SectorResult> Sectors { get; } = new();
    public double Seconds;
    public int Failures, Timeouts, Clears, Finds, Upgrades, LongestDrySpell, Probes, ProbeScrap;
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
        int plasma = 0, dry = 0;
        var player = new Random(seed);
        double skill = .68 + .24 * player.NextDouble();
        double speed = 245 + 50 * player.NextDouble();
        int power = Campaign.Rating(d, kit);
        while (!Campaign.Finished(d))
        {
            if (d.Sector == 2)
            {
                kit = new(kit.Ollie, kit.Grind, kit.TrickFor(1), null, TrickModule.StarterUltimate().Build());
                power = Campaign.Rating(d, kit);
            }
            int entry = power, failures = result.Failures, finds = result.Finds;
            while (d.Objective < Campaign.Objectives)
            {
                if (d.Objective < Campaign.AreaClears && d.Objective % Campaign.AreasPerSite == 0)
                {
                    var probe = (ProbeTier)player.Next(3);
                    if (d.Scrap < Campaign.ProbeCost(d,probe)) probe = ProbeTier.Basic;
                    int price = Campaign.ProbeCost(d,probe);
                    if (d.Scrap < price) return result with { Status = $"probe S{d.Sector+1}" };
                    d.Scrap -= price;
                    result.ProbeScrap += price;
                    result.Probes = ++d.ProbeLaunchCount;
                    var found = new DiscoveryRecord { ProbeTier = probe, Seed = player.NextInt64() };
                    Campaign.Survey(d,found,power);
                    d.Discoveries.Add(found);
                    result.Seconds += 15;
                }
                bool signal = d.Objective == Campaign.AreaClears;
                var site = signal ? d.Discoveries.First(s => s.Sector == d.Sector) : d.Discoveries[^1];
                int tier = site.DifficultyTier;
                var area = site.Areas[signal ? Campaign.Signal : d.Objective % Campaign.AreasPerSite];
                if (result.Clears == 0)
                {
                    var tutorial = site.Areas.Single(a => a.Goal == MissionGoal.Extraction);
                    (tutorial.Goal,area.Goal) = (area.Goal,tutorial.Goal);
                }
                var goal = area.Goal;
                int mission = Campaign.MissionPower(site, goal);
                // Independent streams keep later objectives paired across spending strategies.
                var rng = new Random(unchecked(seed * 1009 + result.Clears));
                double ratio = (double)power / mission;
                double chance = Math.Clamp(skill + .25 * Math.Log2(ratio) - (goal == MissionGoal.Boss ? .15 : 0), .05, .98);
                double length = (result.Clears == 0 ? 12 : MissionRoute.Length(tier)) * MissionRoute.Width;
                double fight = CombatSeconds(goal, tier) / Math.Clamp(ratio, .5, 2);
                int runSeed;
                for (int attempt = 1; ; attempt++)
                {
                    area.Visits++;
                    runSeed = rng.Next();
                    double elapsed = length / (speed * (.9 + .25 * rng.NextDouble())) + fight;
                    bool timedOut = MissionRoute.Timed(goal) && elapsed > MissionRoute.TimeLimit(goal, tier);
                    if (rng.NextDouble() < chance && !timedOut)
                    {
                        result.Seconds += elapsed + 60 + 180 * rng.NextDouble();
                        break;
                    }
                    if (timedOut) result.Timeouts++;
                    result.Failures++;
                    result.Seconds += 45 + (timedOut ? MissionRoute.TimeLimit(goal, tier) : elapsed * (.35 + .6 * rng.NextDouble()));
                    if (attempt == AttemptLimit)
                        return result with { Status = $"attempt limit S{d.Sector+1}.{d.Objective+1} {goal}" };
                }

                int before = power;
                int budget = Campaign.GearBudget(mission,runSeed,d.Objective+1);
                result.Finds += budget;
                if (goal == MissionGoal.Boss)
                    result.Sectors.Add(new(d.Sector, result.Seconds / 3600, entry, power,
                        result.Failures - failures, result.Finds - finds));
                if (strategy != Strategy.NoDrops)
                {
                    for (int i = result.Clears == 0 ? 1 : 0; i < budget; i++)
                    {
                        var loot = Campaign.CargoRandom(runSeed,i);
                        loot.NextDouble(); // Tuner roll precedes the cargo type.
                        if (Campaign.CargoType(d, mission, loot) != ModuleType.Flip) continue;
                        var flip = Campaign.Host(mission, ModuleType.Flip, loot).Build();
                        var candidate = new PlayerLoadout(kit.Ollie, kit.Grind, flip, null, kit.Ultimate);
                        int rating = Campaign.Rating(d, candidate);
                        if (rating > power) (kit, power) = (candidate, rating);
                    }
                }
                d.Scrap += MissionRoute.Reward(goal, tier);
                d.WorkshopUnlocked = true;
                plasma += rng.Next(3, 8);
                Spend(d, strategy, ref plasma);
                power = Campaign.Rating(d, kit);
                if (power > before) { result.Upgrades++; dry = 0; }
                else result.LongestDrySpell = Math.Max(result.LongestDrySpell, ++dry);
                result.Clears++;
                if (!Campaign.CountsForCampaign(d,site,Array.IndexOf(site.Areas,area)))
                    throw new InvalidOperationException("Duplicate or ineligible landing");
                area.Clears++;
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

    static void Spend(GameData d, Strategy strategy, ref int plasma)
    {
        while (d.HullLevel < GameState.MaxLevel &&
            d.Scrap >= Campaign.UpgradeCost(d.HullLevel)+Campaign.ProbeCost(d,ProbeTier.Basic))
            d.Scrap -= Campaign.UpgradeCost(d.HullLevel++);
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
            if (plasma < cost) break;
            plasma -= cost;
            if (core) d.Core++;
            else if (reactor) d.Reactor++;
            else d.Armor++;
        }
    }
}
