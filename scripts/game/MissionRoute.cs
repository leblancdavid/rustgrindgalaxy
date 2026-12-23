#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

public enum MissionGoal { Extraction, Timed, Hunt, Miniboss, Boss, Salvage, Recovery, Rush, Bounty, Vault, Siege }
public enum Biome { Industrial, Station, Jungle, Hills, Desert, Mountain, Underwater, Caves, Ruins, City }

public sealed class MissionRoute
{
    public const int Width = 1280;
    public record Region(string Name, string Sky, string Ground, string Accent, string Feature, int[] Heights);
    // Three central elevations, in pixels above the joining deck. The variants mirror
    // the landform and invert it into a basin, keeping the first and last spans level.
    public static readonly Region[] Regions =
    {
        new("Industrial", "202536", "526278", "ffa947", "Foundry", new[]{ 64, 64, 0 }),
        new("Abandoned station", "221e35", "544b66", "ee8392", "Breach", new[]{ -36, -110, -110 }),
        new("Jungle", "103436", "28685b", "a4ee63", "Canopy", new[]{ 100, 26, 84 }),
        new("Rolling hills", "304e63", "538056", "d6f297", "Meadow", new[]{ 48, 82, 38 }),
        new("Desert", "623a36", "b36743", "ffd585", "Dune", new[]{ 40, 118, 12 }),
        new("Snow peaks", "324765", "748db1", "e4fbff", "Glacier", new[]{ 91, 180, 70 }),
        new("Underwater", "082741", "24577c", "44e5d2", "Reef", new[]{ -72, 18, -35 }),
        new("Caves", "17172b", "494267", "ba88ff", "Geode", new[]{ -95, -145, -62 }),
        new("Ancient ruins", "3b303a", "866750", "ffd46e", "Temple", new[]{ 85, 112, 112 }),
        new("Sky city", "202950", "475989", "83edff", "Skyway", new[]{ 0, 100, 68 })
    };
    public record Segment(Biome Zone, string Kind, FloorSegment[] Floor, bool Transition,
        TraversalTile? Traversal = null, bool Downhill = false);
    public readonly List<Segment> Segments = new();
    public readonly Biome[] Zones;
    public readonly int LandscapeSeed;
    public readonly EnvironmentTheme Theme;
    public string Itinerary => Describe(Zones);
    public static string Preview(DiscoveryRecord destination) => Describe(Geography(destination));
    private static string Describe(Biome[] zones) => string.Join(" → ", zones.Select(z => Regions[(int)z].Name));
    public static readonly string[] Goals = { "Extraction", "Time trial", "Hunt", "Miniboss", "Boss", "Salvage",
        "Recovery", "Salvage rush", "Bounty", "Vault", "Siege" };
    public static bool NeedsKills(MissionGoal goal) => goal is MissionGoal.Hunt or MissionGoal.Recovery or MissionGoal.Bounty or MissionGoal.Siege;
    public static bool NeedsCargo(MissionGoal goal) => goal is MissionGoal.Salvage or MissionGoal.Recovery or MissionGoal.Rush or MissionGoal.Vault;
    public static bool Timed(MissionGoal goal) => goal is MissionGoal.Timed or MissionGoal.Rush or MissionGoal.Bounty;
    public static bool Guardian(MissionGoal goal) => goal is MissionGoal.Boss or MissionGoal.Miniboss or MissionGoal.Vault or MissionGoal.Siege;
    public static int TimeLimit(MissionGoal goal,int tier) => Deadline(tier) + (goal == MissionGoal.Bounty ? 120 : goal == MissionGoal.Rush ? 45 : 0);
    // Continuous rides averaged 276–283 px/s. Allow more recovery time on lower tiers.
    public static int Length(int tier) => 92 + tier * 4;
    public static int Deadline(int tier) => (int)Math.Ceiling((Length(tier) * Width / 275f + 85 - tier * 10) / 15) * 15;
    public static int Quota(int tier) => 6 + tier * 2;
    public static int Reward(MissionGoal goal, int tier) => 3 + tier * 2 + (goal switch
    {
        MissionGoal.Extraction => 0, MissionGoal.Salvage => 2, MissionGoal.Boss => 12,
        MissionGoal.Miniboss => 7, MissionGoal.Vault or MissionGoal.Siege => 11,
        MissionGoal.Recovery or MissionGoal.Bounty or MissionGoal.Rush => 8, _ => 4
    });
    public static string Brief(MissionGoal goal, int tier) => goal switch
    {
        MissionGoal.Timed => $"Extract in {Deadline(tier)/60}:{Deadline(tier)%60:00}",
        MissionGoal.Hunt => $"Defeat {Quota(tier)} enemies and extract",
        MissionGoal.Miniboss => "Defeat the Sentinel and extract",
        MissionGoal.Boss => "Defeat the Warden and extract",
        MissionGoal.Salvage => $"Collect {3+tier} minerals and extract",
        MissionGoal.Recovery => $"Collect {3+tier} minerals and defeat {Quota(tier)} enemies",
        MissionGoal.Rush => $"Collect {3+tier} minerals and extract in {TimeLimit(goal,tier)/60}:{TimeLimit(goal,tier)%60:00}",
        MissionGoal.Bounty => $"Defeat {Quota(tier)} enemies and extract in {TimeLimit(goal,tier)/60}:{TimeLimit(goal,tier)%60:00}",
        MissionGoal.Vault => $"Collect {3+tier} minerals and defeat the Sentinel",
        MissionGoal.Siege => $"Defeat {Quota(tier)} enemies including the Sentinel",
        _ => "Reach the extraction gate"
    };

    // A destination keeps its geography on repeat visits. Only the ride through it changes.
    private static Biome[] Geography(DiscoveryRecord d)
    {
        var rng = new Random((int)(d.Seed ^ (d.Seed >> 32)));
        Biome[][] paths = d.DestinationType != DestinationType.Planet
            ? new[] { new[]{ Biome.Station, Biome.Industrial }, new[]{ Biome.Industrial, Biome.Station } }
            : d.EnvironmentTheme switch
            {
                EnvironmentTheme.Frozen => new[] { new[]{ Biome.Mountain, Biome.Caves, Biome.Underwater }, new[]{ Biome.Mountain, Biome.Hills, Biome.Jungle } },
                EnvironmentTheme.Industrial => new[] { new[]{ Biome.City, Biome.Industrial, Biome.Desert }, new[]{ Biome.Industrial, Biome.City, Biome.Hills } },
                EnvironmentTheme.Derelict => new[] { new[]{ Biome.Ruins, Biome.Jungle, Biome.Caves }, new[]{ Biome.Underwater, Biome.Caves, Biome.Ruins } },
                _ => new[] { new[]{ Biome.Hills, Biome.Jungle, Biome.Ruins }, new[]{ Biome.Desert, Biome.Ruins, Biome.Caves },
                    new[]{ Biome.Jungle, Biome.Caves, Biome.Underwater }, new[]{ Biome.Caves, Biome.Mountain, Biome.Hills } }
            };
        var path = paths[rng.Next(paths.Length)];
        return path.Take(rng.Next(1, path.Length+1)).ToArray();
    }

    public MissionRoute(DiscoveryRecord destination, long seed, bool opening = false)
    {
        Zones = Geography(destination);
        LandscapeSeed = (int)(destination.Seed ^ (destination.Seed >> 32));
        Theme = destination.EnvironmentTheme;
        var rng = new Random((int)(seed ^ (seed >> 32)));
        int count = opening ? 12 : Length(destination.DifficultyTier);
        int elevation = 0, lastGap = -6, nextGap = rng.Next(5,9);
        var crossings = new Queue<TraversalTile>(TraversalTile.Crossings);
        var recent = new Queue<string>();
        var unused = new List<string>();
        var lines = new Queue<TraversalTile[]>();
        int nextLine = rng.Next(3,6);
        int nextSlope = int.MaxValue;
        for (int i = 0; i < count; i++)
        {
            Biome zone = Zones[i * Zones.Length / count];
            bool change = i > 0 && zone != Segments[^1].Zone;
            var region = Regions[(int)zone];
            if (i == 0 || change)
            {
                unused = new() { region.Feature+" ridge", region.Feature+" return", region.Feature+" basin" };
                nextSlope = zone is Biome.Hills or Biome.Desert or Biome.Mountain
                    ? i + rng.Next(5,10) : int.MaxValue;
            }
            int zoneEnd = ((i * Zones.Length / count + 1) * count + Zones.Length - 1) / Zones.Length;
            if (i >= nextGap && !change && i < zoneEnd-4 && Segments[^1] is
                { Transition: false, Downhill: false, Traversal: null })
            {
                if (crossings.Count == 0)
                    crossings = new Queue<TraversalTile>(TraversalTile.Crossings.OrderBy(_ => rng.Next()));
                var crossing = crossings.Dequeue();
                Segments.Add(new(zone,crossing.Name,crossing.Floor,false,crossing));
                lastGap = i;
                nextGap = i + rng.Next(9,14);
                continue;
            }
            if (i >= nextSlope && i < zoneEnd-7 && i-lastGap > 1)
            {
                Segments.AddRange(DownhillRun.Create(zone,rng));
                i += DownhillRun.Tiles-1;
                nextSlope = i + rng.Next(10,15);
                nextLine = Math.Max(nextLine,i+2);
                // Subsequent terrain varies around the new valley elevation.
                elevation = 0;
                continue;
            }
            if (i >= nextLine && !change && i < zoneEnd-4 && i-lastGap > 1)
            {
                if (lines.Count == 0)
                    lines = new Queue<TraversalTile[]>(TraversalTile.Lines.OrderBy(_ => rng.Next()));
                var line = lines.Dequeue();
                foreach (var tile in line)
                    Segments.Add(new(zone,tile.Name,tile.Floor,false,tile));
                i += line.Length-1;
                nextLine = i + rng.Next(3,6);
                continue;
            }
            string kind;
            FloorSegment[] floor;
            if (i == 0 || i == count-1 || change) kind = "FlatRun";
            else
            {
                var choices = new List<string> { "HalfPipe", "MultiLevel", "GentleRise", "GentleRiseDesc",
                    "RampSection", "RampSectionDesc", "MidRise", "MidRiseDesc",
                    region.Feature+" ridge", region.Feature+" return", region.Feature+" basin" };
                if (!opening && elevation <= 0) choices.Add("SteepRampDesc45");
                if (!opening && elevation >= 0) choices.Add("SteepRampAsc45");
                choices.RemoveAll(name => recent.Contains(name) ||
                    elevation > 180 && name.EndsWith("Desc") ||
                    elevation < -180 && (name.EndsWith("Rise") || name == "RampSection"));
                // Give each regional profile a turn even on the shortest three-biome route.
                if (unused.Count > 0 && (zoneEnd-i <= unused.Count*4 || rng.Next(5) == 0))
                    kind = unused[rng.Next(unused.Count)];
                else
                    kind = choices[rng.Next(choices.Count)];
                unused.Remove(kind);
            }
            floor = LevelTile.GetDefaultFloorSegments(kind) ?? Profile(region.Heights, kind);
            elevation += (int)(floor[^1].EndY - floor[0].StartY);
            recent.Enqueue(kind);
            if (recent.Count > 4) recent.Dequeue();
            Segments.Add(new(zone,kind,floor,change));
        }
    }

    private static FloorSegment[] Profile(int[] h, string kind)
    {
        int sign = kind.EndsWith("basin") ? -1 : 1;
        bool reverse = kind.EndsWith("return");
        int[] y = { 164, 164, 164-sign*h[reverse?2:0], 164-sign*h[1], 164-sign*h[reverse?0:2], 164, 164 };
        int[] x = { 0,160,400,640,880,1120,1280 };
        return Enumerable.Range(0,6).Select(i => new FloorSegment(x[i],x[i+1],y[i],y[i+1])).ToArray();
    }
}
