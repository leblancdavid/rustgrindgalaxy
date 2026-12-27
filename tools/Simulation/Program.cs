using System.Globalization;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
int count = 2500, start = 731;
if (args.Length > 3 || (args.Length > 0 && !int.TryParse(args[0], out count)) ||
    (args.Length > 1 && !int.TryParse(args[1], out start)) || count < 1 || start < 0 ||
    (long)start + count > int.MaxValue)
{
    Console.Error.WriteLine("Usage: dotnet run --project tools/Simulation -- [runs-per-strategy] [first-seed] [new.csv]");
    return 2;
}
PowerBench.Run();
var strategies = Enum.GetValues<Strategy>();
Console.WriteLine($"\n{count * (long)strategies.Length:N0} modeled campaigns, seeds {start}–{start+count-1}. Times in active hours.");
using var output = args.Length == 3 ? new StreamWriter(File.Open(args[2], FileMode.CreateNew, FileAccess.Write)) : null;
output?.WriteLine("strategy,seed,status,clears,hours,failures,timeouts,finds,power_gain_clears,longest_dry_spell,probes,probe_scrap," +
    string.Join(",", Campaign.Sectors.Select((_,i) => $"s{i+1}_hours,s{i+1}_entry_power,s{i+1}_boss_build_power,s{i+1}_failures,s{i+1}_finds")));
foreach (var strategy in strategies)
{
    var runs = Enumerable.Range(start, count).Select(seed => CampaignSim.Play(seed, strategy)).ToArray();
    foreach (var run in runs)
    {
        if (run.Status == "complete" && (run.Clears != Campaign.Objectives * Campaign.Sectors.Length ||
            run.Sectors.Count != Campaign.Sectors.Length || run.Sectors.Sum(s => s.Finds) != run.Finds ||
            run.Sectors.Sum(s => s.Failures) != run.Failures ||
            run.Probes != Campaign.Sectors.Length * Campaign.AreaClears / Campaign.AreasPerSite))
            throw new InvalidOperationException($"Settlement mismatch: {strategy} seed {run.Seed}");
        output?.WriteLine(Row(run));
    }
    if (Row(runs[0]) != Row(CampaignSim.Play(start, strategy)))
        throw new InvalidOperationException($"Non-repeatable run: {strategy} seed {start}");
    var finished = runs.Where(r => r.Status == "complete").ToArray();
    Console.WriteLine($"\n{strategy}: {finished.Length}/{count} finished. Finish hours p10/50/90: {Range(finished.Select(r => r.Seconds / 3600))} (median target 28–34)");
    Console.WriteLine($"All runs p10/50/90: failures {Range(runs.Select(r => (double)r.Failures))}, clears gaining Power {Range(runs.Select(r => (double)r.Upgrades))}, longest dry spell {Range(runs.Select(r => (double)r.LongestDrySpell))}");
    Console.WriteLine($"Finishers' probe spending p10/50/90: {Range(finished.Select(r => (double)r.ProbeScrap))} scrap");
    foreach (var group in runs.Where(r => r.Status != "complete").GroupBy(r => r.Status).OrderByDescending(g => g.Count()).Take(5))
        Console.WriteLine($"  {group.Key}: {group.Count()} stalls (example seed {group.First().Seed})");
    Console.WriteLine("Sector            cleared    hours p10/50/90      mean Power in→boss   fails/sector   finds/clear");
    for (int i = 0; i < Campaign.Sectors.Length; i++)
    {
        var rows = runs.Where(r => r.Sectors.Count > i).Select(r => r.Sectors[i]).ToArray();
        if (rows.Length == 0) break;
        Console.WriteLine($"{Campaign.Sectors[i],-17} {rows.Length,6} {Range(rows.Select(s => s.Hours)),22}   " +
            $"{rows.Average(s => s.EntryPower),5:F0}→{rows.Average(s => s.BossPower),4:F0} (vs {Campaign.BossPower[i],3})" +
            $" {rows.Average(s => s.Failures),10:F1} {rows.Average(s => s.Finds)/Campaign.Objectives,13:F2}");
    }
}
return 0;

static string Range(IEnumerable<double> values)
{
    var sorted = values.Order().ToArray();
    if (sorted.Length == 0) return "n/a";
    return string.Join(" / ", new[] { .1, .5, .9 }.Select(q => sorted[(int)Math.Ceiling(sorted.Length*q)-1].ToString("F1")));
}

static string Row(Run r) =>
    $"{r.Strategy},{r.Seed},{r.Status},{r.Clears},{r.Seconds/3600:R},{r.Failures},{r.Timeouts},{r.Finds},{r.Upgrades},{r.LongestDrySpell},{r.Probes},{r.ProbeScrap}," +
    string.Join(",", Campaign.Sectors.Select((_, i) => r.Sectors.ElementAtOrDefault(i) is { } s
        ? $"{s.Hours:R},{s.EntryPower},{s.BossPower},{s.Failures},{s.Finds}" : ",,,,"));
