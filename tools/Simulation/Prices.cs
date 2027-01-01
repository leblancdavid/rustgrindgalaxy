// Hypothetical multipliers for purchases made by the simulated pilots only.
// Always take the base price (including the free first survey) from the game.
sealed record Prices(string Name, int Upgrades = 1, int Engines = 1, int Probes = 1,
    int IntroLevels = 0, bool SkipUpgrades = false, int CarriedScrap = 0)
{
    public static readonly Prices Current = new("Current");
    public int Probe(GameData data, ProbeTier tier) => Probes * Campaign.ProbeCost(data,tier);
    public int Engine(GameData data) => Engines * Campaign.EngineCost(data);
    int UpgradeFactor(int level) => level < IntroLevels ? 1 : Upgrades;
    public int Upgrade(int level) => UpgradeFactor(level) * Campaign.UpgradeCost(level);
    public int SystemCost(int level) => UpgradeFactor(level) * Campaign.SystemCost(level);

    public static IEnumerable<Prices> Comparisons()
    {
        Prices[] cases = [Current, new("Levels 3+ x2", Upgrades:2, IntroLevels:2),
            new("Upgrades x2", Upgrades:2), new("Skip upgrades", SkipUpgrades:true),
            new("Probes x2", Probes:2), new("Engine x2", Engines:2),
            new("All x2",2,2,2), new("All x3",3,3,3), new("All x4",4,4,4)];
        foreach (int cargo in new[] { 0, 5 })
            foreach (var prices in cases)
                yield return prices with { CarriedScrap = cargo };
    }

    public static void Header(Strategy strategy, int count)
    {
        Console.WriteLine($"\n{strategy}, {count} per case. Finisher medians except mean Power at the Crown.");
        Console.WriteLine("Prices          Cargo    Done   Hours Repeats  Engine Repeat h Job fails  Buy +P  Power  Scrap");
    }

    public void Report(Run[] finished)
    {
        if (finished.Length == 0)
        {
            Console.WriteLine($"{Name,-15} {CarriedScrap,5}       0");
            return;
        }
        double Median(Func<Run,double> select) => finished.Select(select).Order().ElementAt((finished.Length-1)/2);
        Console.WriteLine($"{Name,-15} {CarriedScrap,5} {finished.Length,7} {Median(r => r.Seconds/3600),7:F2} " +
            $"{Median(r => r.Revisits),7} {Median(r => r.EngineRevisits),7} {Median(r => r.RevisitSeconds/3600),8:F2} " +
            $"{Median(r => r.Failures-r.RevisitFailures),9} {Median(r => r.PurchaseGains),7} " +
            $"{finished.Average(r => r.Sectors[^1].BossPower),6:F0} {Median(r => r.ScrapLeft),6}");
    }
}
