using System.Globalization;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
bool comparePrices = args.FirstOrDefault() == "--prices";
if (comparePrices) args = args[1..];
int count = 2500, start = 731;
if (args.Length > 3 || (args.Length > 0 && !int.TryParse(args[0], out count)) ||
    (args.Length > 1 && !int.TryParse(args[1], out start)) || count < 1 || start < 0 ||
    (long)start + count > int.MaxValue)
{
    Console.Error.WriteLine("Usage: dotnet run --project tools/Simulation -- [--prices] [runs-per-strategy] [first-seed] [new.csv]");
    return 2;
}
if (!comparePrices) PowerBench.Run();
Strategy[] strategies = comparePrices ? [Strategy.Balanced, Strategy.AllMinerals, Strategy.CompareGear] : Enum.GetValues<Strategy>();
Prices[] scenarios = comparePrices ? Prices.Comparisons().ToArray() : [Prices.Current];
int approaches = Enumerable.Range(0,Campaign.Sectors.Length).Sum(Campaign.ApproachCount) * Campaign.AreaClears;
Console.WriteLine($"\n{count * (long)strategies.Length * scenarios.Length:N0} modeled campaigns, seeds {start}–{start+count-1}. Times in active hours.");
Console.WriteLine($"{approaches} approach stages before {Campaign.Objectives * Campaign.Sectors.Length} area and guardian clears. Direct continuation: 15 s.");
using var output = args.Length == 3 ? new StreamWriter(File.Open(args[2], FileMode.CreateNew, FileAccess.Write)) : null;
if (comparePrices) output?.Write("prices,carried_scrap,engine_revisits,revisit_failures,revisit_seconds,scrap_left,");
output?.WriteLine("strategy,seed,status,clears,hours,failures,timeouts,finds,power_gain_clears,longest_dry_spell,probes,probe_scrap," +
    "revisits,first_clear_seconds,first_paid_probe_seconds,first_hour_clears,clear_seconds,failure_seconds,ship_seconds,gear_gain_clears,purchase_gain_clears,longest_gear_gap," +
    string.Join(",", Campaign.Sectors.Select((_,i) => $"s{i+1}_hours,s{i+1}_entry_power,s{i+1}_boss_build_power,s{i+1}_failures,s{i+1}_finds,s{i+1}_revisits,s{i+1}_ranged_air_trick")));
foreach (var strategy in strategies)
foreach (var prices in scenarios)
{
    // Each pilot owns its state and random streams. Preserve seed order for CSV comparisons.
    var runs = Enumerable.Range(start,count).AsParallel().AsOrdered()
        .WithDegreeOfParallelism(Math.Min(8,Environment.ProcessorCount))
        .Select(seed => CampaignSim.Play(seed,strategy,prices)).ToArray();
    foreach (var run in runs)
    {
        if (run.Status == "complete" && (run.Clears != Campaign.Objectives * Campaign.Sectors.Length ||
            run.Sectors.Count != Campaign.Sectors.Length || run.Sectors.Sum(s => s.Finds) != run.Finds ||
            run.Sectors.Sum(s => s.Failures) != run.Failures ||
            run.Approaches != approaches || run.Sectors.Sum(s => s.Revisits) != run.Revisits ||
            run.Finds < run.Clears + run.Revisits + approaches ||
            run.ScrapLeft < 0 || run.EngineRevisits > run.Revisits || run.RevisitFailures > run.Failures ||
            (run.RevisitSeconds > 0) != (run.Revisits > 0) || run.RevisitSeconds >= run.Seconds ||
            prices.SkipUpgrades && run.PurchaseGains != 0 ||
            run.FirstClearSeconds <= 0 || run.FirstPaidSeconds <= run.FirstClearSeconds ||
            run.FirstHourClears > run.Clears || Math.Max(run.GearUpgrades,run.PurchaseGains) > run.Upgrades ||
            run.GearUpgrades + run.PurchaseGains < run.Upgrades || run.Upgrades > run.Clears + run.Revisits + approaches ||
            run.Probes != Campaign.Sectors.Length * Campaign.AreaClears / Campaign.AreasPerSite))
            throw new InvalidOperationException($"Settlement mismatch: {strategy} {prices} seed {run.Seed}");
        if (comparePrices) output?.Write($"{prices.Name},{prices.CarriedScrap},{Funding(run)},");
        output?.WriteLine(Row(run));
    }
    var repeat = CampaignSim.Play(start, strategy, prices);
    if (Row(runs[0]) != Row(repeat) || Funding(runs[0]) != Funding(repeat))
        throw new InvalidOperationException($"Non-repeatable run: {strategy} {prices} seed {start}");
    var finished = runs.Where(r => r.Status == "complete").ToArray();
    if (comparePrices)
    {
        if (prices == scenarios[0]) Prices.Header(strategy,count);
        prices.Report(finished);
        continue;
    }
    Console.WriteLine($"\n{strategy}: {finished.Length}/{count} finished. Finish hours p10/50/90: {Range(finished.Select(r => r.Seconds / 3600))} (median target 28–34)");
    Console.WriteLine($"Finishers' hours p10/50/90: successful rides {Range(finished.Select(r => r.ClearSeconds/3600))}, failed rides {Range(finished.Select(r => r.FailureSeconds/3600))}, ship {Range(finished.Select(r => r.ShipSeconds/3600))}");
    Console.WriteLine($"Finishers' first clear (min) {Range(finished.Select(r => r.FirstClearSeconds/60))}, first paid probe (min) {Range(finished.Select(r => r.FirstPaidSeconds/60))}, first hour campaign clears {Range(finished.Select(r => (double)r.FirstHourClears))}");
    Console.WriteLine($"All runs p10/50/90: failures {Range(runs.Select(r => (double)r.Failures))}, extractions gaining Power {Range(runs.Select(r => (double)r.Upgrades))}, longest dry spell {Range(runs.Select(r => (double)r.LongestDrySpell))}");
    Console.WriteLine($"Power gain by source (can overlap): purchases {Range(runs.Select(r => (double)r.PurchaseGains))}, gear {Range(runs.Select(r => (double)r.GearUpgrades))}, longest gear gap {Range(runs.Select(r => (double)r.LongestGearGap))}");
    Console.WriteLine($"Finishers' probe spending p10/50/90: {Range(finished.Select(r => (double)r.ProbeScrap))} scrap");
    Console.WriteLine($"Free revisits for scrap: {runs.Sum(r => r.Revisits)} clears in {runs.Count(r => r.Revisits > 0)} campaigns.");
    foreach (var group in runs.Where(r => r.Status != "complete").GroupBy(r => r.Status).OrderByDescending(g => g.Count()).Take(5))
        Console.WriteLine($"  {group.Key}: {group.Count()} stalls (example seed {group.First().Seed})");
    Console.WriteLine("Sector            cleared    hours p10/50/90      mean Power in→boss   fails/sector    finds/ride   ranged flip/grab");
    for (int i = 0; i < Campaign.Sectors.Length; i++)
    {
        var rows = runs.Where(r => r.Sectors.Count > i).Select(r => r.Sectors[i]).ToArray();
        if (rows.Length == 0) break;
        Console.WriteLine($"{Campaign.Sectors[i],-17} {rows.Length,6} {Range(rows.Select(s => s.Hours)),22}   " +
            $"{rows.Average(s => s.EntryPower),5:F0}→{rows.Average(s => s.BossPower),4:F0} (vs {Campaign.BossPower[i],3})" +
            $" {rows.Average(s => s.Failures),10:F1} {(double)rows.Sum(s => s.Finds)/rows.Sum(s => Campaign.Objectives+s.Revisits+Campaign.AreaClears*Campaign.ApproachCount(s.Sector)),13:F2}" +
            $" {rows.Count(s => s.RangedAirTrick),12}");
    }
}
return 0;

static string Range(IEnumerable<double> values)
{
    var sorted = values.Order().ToArray();
    if (sorted.Length == 0) return "n/a";
    return string.Join(" / ", new[] { .1, .5, .9 }.Select(q => sorted[(int)Math.Ceiling(sorted.Length*q)-1].ToString("F1")));
}

static string Funding(Run r) => $"{r.EngineRevisits},{r.RevisitFailures},{r.RevisitSeconds:R},{r.ScrapLeft}";

static string Row(Run r) =>
    $"{r.Strategy},{r.Seed},{r.Status},{r.Clears},{r.Seconds/3600:R},{r.Failures},{r.Timeouts},{r.Finds},{r.Upgrades},{r.LongestDrySpell},{r.Probes},{r.ProbeScrap}," +
    $"{r.Revisits},{r.FirstClearSeconds:R},{r.FirstPaidSeconds:R},{r.FirstHourClears},{r.ClearSeconds:R},{r.FailureSeconds:R},{r.ShipSeconds:R},{r.GearUpgrades},{r.PurchaseGains},{r.LongestGearGap}," +
    string.Join(",", Campaign.Sectors.Select((_, i) => r.Sectors.ElementAtOrDefault(i) is { } s
        ? $"{s.Hours:R},{s.EntryPower},{s.BossPower},{s.Failures},{s.Finds},{s.Revisits},{s.RangedAirTrick}" : ",,,,,,"));
