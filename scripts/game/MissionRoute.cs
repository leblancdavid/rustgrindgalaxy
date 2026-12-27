#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

public enum MissionGoal { Extraction, Timed, Hunt, Miniboss, Boss, Salvage, Recovery, Rush, Bounty, Vault, Siege,
    Courier, Freestyle, RailRush, Escape }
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
        new("Rolling hills", "304e63", "538056", "d6f297", "Meadow", new[]{ 90, 168, 68 }),
        new("Desert", "623a36", "b36743", "ffd585", "Dune", new[]{ 40, 118, 12 }),
        new("Snow peaks", "324765", "748db1", "e4fbff", "Glacier", new[]{ 144, 288, 120 }),
        new("Underwater", "082741", "24577c", "44e5d2", "Reef", new[]{ -72, 18, -35 }),
        new("Caves", "17172b", "494267", "ba88ff", "Geode", new[]{ -95, -145, -62 }),
        new("Ancient ruins", "3b303a", "866750", "ffd46e", "Temple", new[]{ 85, 112, 112 }),
        new("Sky city", "202950", "475989", "83edff", "Skyway", new[]{ 0, 100, 68 })
    };
    public record Segment(Biome Zone, string Kind, FloorSegment[] Floor, bool Transition,
        TraversalTile? Traversal = null, bool Downhill = false, bool Trail = false);
    public readonly List<Segment> Segments = new();
    public readonly Biome[] Zones;
    public readonly int LandscapeSeed;
    public readonly EnvironmentTheme Theme;
    public string Itinerary => Describe(Zones);
    public static string Preview(DiscoveryRecord destination, int area = 0) => Describe(Geography(destination,area));
    private static string Describe(Biome[] zones) => string.Join(" → ", zones.Select(z => Regions[(int)z].Name));
    public static readonly string[] Goals = { "Extraction", "Time trial", "Hunt", "Miniboss", "Boss", "Salvage",
        "Recovery", "Salvage rush", "Bounty", "Vault", "Siege", "Courier", "Freestyle", "Rail rush", "Escape" };
    public static bool NeedsKills(MissionGoal goal) => goal is MissionGoal.Hunt or MissionGoal.Recovery or MissionGoal.Bounty or MissionGoal.Siege;
    public static bool NeedsCargo(MissionGoal goal) => goal is MissionGoal.Salvage or MissionGoal.Recovery or MissionGoal.Rush;
    public static bool Timed(MissionGoal goal) => goal is MissionGoal.Timed or MissionGoal.Rush or MissionGoal.Bounty or MissionGoal.Courier or MissionGoal.Escape;
    public static bool Guardian(MissionGoal goal) => goal is MissionGoal.Boss or MissionGoal.Miniboss or MissionGoal.Vault or MissionGoal.Siege;
    public static int TimeLimit(MissionGoal goal,int tier) => Deadline(tier) + (goal == MissionGoal.Bounty ? 45 :
        goal is MissionGoal.Rush or MissionGoal.Courier ? 20 : goal == MissionGoal.Escape ? 10 : 0);
    // At 275 px/s, 84–102 seconds of travel leaves room for combat in a 2:30 ride.
    public static int Length(int tier) => 17 + tier;
    public static int Deadline(int tier) => (int)Math.Ceiling((Length(tier) * Width / 275f + 45 - tier * 4) / 5) * 5;
    public static int Quota(int tier) => 3 + tier / 2;
    internal bool CanPlaceTarget(int index) => index > 0 && index < Segments.Count-1 &&
        Segments[index] is { Traversal: null, Downhill: false, Transition: false };
    public static int Targets(MissionGoal goal,int tier) => goal switch
    {
        MissionGoal.Bounty => 1, MissionGoal.Siege => 2, MissionGoal.Vault => 2,
        MissionGoal.Freestyle => 4 + tier, MissionGoal.RailRush => 400 + 80*tier,
        _ => Quota(tier)
    };
    public static int Reward(MissionGoal goal, int tier) => 3 + tier * 2 + (goal switch
    {
        MissionGoal.Extraction => 0, MissionGoal.Salvage => 2, MissionGoal.Boss => 12,
        MissionGoal.Miniboss => 7, MissionGoal.Vault or MissionGoal.Siege => 11,
        MissionGoal.Recovery or MissionGoal.Bounty or MissionGoal.Rush => 8, _ => 4
    });
    public static string Brief(MissionGoal goal, int tier) => goal switch
    {
        MissionGoal.Timed => $"Extract in {Deadline(tier)/60}:{Deadline(tier)%60:00}",
        MissionGoal.Hunt => $"Defeat {Quota(tier)} marked targets and extract",
        MissionGoal.Miniboss => "Defeat the Sentinel and extract",
        MissionGoal.Boss => "Defeat the Warden and extract",
        MissionGoal.Salvage => $"Collect {3+tier} minerals and extract",
        MissionGoal.Recovery => $"Collect {3+tier} minerals and defeat {Quota(tier)} enemies",
        MissionGoal.Rush => $"Collect {3+tier} minerals and extract in {TimeLimit(goal,tier)/60}:{TimeLimit(goal,tier)%60:00}",
        MissionGoal.Bounty => $"Catch the marked elite and extract in {TimeLimit(goal,tier)/60}:{TimeLimit(goal,tier)%60:00}",
        MissionGoal.Vault => "Collect both marked keys and defeat the Sentinel",
        MissionGoal.Siege => "Destroy both marked turrets and defeat the Sentinel",
        MissionGoal.Courier => $"Deliver the case in {TimeLimit(goal,tier)/60}:{TimeLimit(goal,tier)%60:00} · Avoid hits for up to +5 scrap",
        MissionGoal.Freestyle => $"Score {Targets(goal,tier)} points · Land tricks, +1 for perfect landings",
        MissionGoal.RailRush => $"Grind {Targets(goal,tier)} px across any number of rails",
        MissionGoal.Escape => "Outrun the shockwave to the extraction gate",
        _ => "Reach the extraction gate"
    };

    // A destination keeps its geography on repeat visits. Only the ride through it changes.
    private static Biome[] Geography(DiscoveryRecord d, int area)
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
        // Keep the itinerary stable for return visits. Most planets have two changes of scenery.
        int length = path.Length == 3 && rng.Next(4) == 0 ? 2 : path.Length;
        return Enumerable.Range(0,length).Select(i => path[(i+area)%length]).ToArray();
    }

    public MissionRoute(DiscoveryRecord destination, long seed, bool opening = false,
        MissionGoal goal = MissionGoal.Extraction, int area = 0)
    {
        Zones = Geography(destination,area);
        LandscapeSeed = (int)(destination.Seed ^ (destination.Seed >> 32)) ^ (area * 7919);
        Theme = destination.EnvironmentTheme;
        var rng = new Random((int)(seed ^ (seed >> 32)));
        int count = opening ? 12 : Length(destination.DifficultyTier);
        int elevation = 0;
        var recent = new Queue<string>();
        var line = TraversalTile.Lines[rng.Next(TraversalTile.Lines.Length)];
        var crossing = TraversalTile.Crossings[rng.Next(TraversalTile.Crossings.Length)];
        // Keep a normal approach after a biome change and a recovery tile after the gap.
        int gap = rng.Next(8,10);
        while ((gap-2)*Zones.Length/count != gap*Zones.Length/count) gap++;
        var bonuses = TraversalTile.BonusEvents;
        var bonus = goal switch
        {
            MissionGoal.RailRush => TraversalTile.Grind, MissionGoal.Freestyle => TraversalTile.Freestyle,
            MissionGoal.Salvage or MissionGoal.Rush => TraversalTile.CrystalRun,
            MissionGoal.Escape or MissionGoal.Courier or MissionGoal.Timed => TraversalTile.Relay,
            _ => bonuses[rng.Next(bonuses.Length)]
        };
        bool arena = goal == MissionGoal.Siege ||
            goal is MissionGoal.Recovery or MissionGoal.Hunt or MissionGoal.Miniboss or MissionGoal.Vault && rng.Next(2) == 0;
        var other = arena ? TraversalTile.Lockdown : bonuses[rng.Next(bonuses.Length)];
        if (other == bonus) other = bonuses[(Array.IndexOf(bonuses,bonus)+1)%bonuses.Length];
        if (rng.Next(2) == 0) (bonus,other) = (other,bonus);
        bool needsProfile = true;
        bool placedGrindLine = false;
        for (int i = 0; i < count; i++)
        {
            Biome zone = Zones[i * Zones.Length / count];
            bool change = i > 0 && zone != Segments[^1].Zone;
            if (change) needsProfile = true;
            var region = Regions[(int)zone];
            if (!opening && i == 2 && destination.DestinationType == DestinationType.Planet)
            {
                Segments.AddRange(DownhillRun.Create(zone,rng));
                i += DownhillRun.Tiles-1;
                elevation = 0;
                continue;
            }
            TraversalTile? challenge = opening ? i switch
            {
                2 => TraversalTile.Ravine, 5 => TraversalTile.Crossings[0],
                9 => TraversalTile.Lockdown, _ => null
            } : i switch
            {
                5 => other,
                _ when i == gap => crossing,
                _ when i == count-5 => bonus,
                _ => null
            };
            if (challenge != null)
            {
                Segments.Add(new(zone,challenge.Name,challenge.Floor,false,challenge));
                continue;
            }
            // Use a spare terrain slot after the region's profile, or the late
            // traversal slot on compact routes. Keep the approach to the gap clear.
            if (!opening && !placedGrindLine && (i == count-3 ||
                (!needsProfile && i < count-5 && Math.Abs(i-gap) > 1 && rng.Next(2) == 0)))
            {
                var grind = TraversalTile.PickGrindLine(zone,rng);
                Segments.Add(new(zone,grind.Name,grind.Floor,false,grind));
                elevation += (int)(grind.Floor[^1].EndY-grind.Floor[0].StartY);
                placedGrindLine = true;
                continue;
            }
            if (!opening && i == count-3)
            {
                foreach (var tile in line)
                    Segments.Add(new(zone,tile.Name,tile.Floor,false,tile));
                i += line.Length-1;
                continue;
            }
            string kind;
            FloorSegment[] floor;
            if (i == 0 || i == count-1 || change) kind = "FlatRun";
            else if (opening && i == 1) kind = "TrainingHill";
            else if (needsProfile)
            {
                kind = region.Feature + (rng.Next(2) == 0 ? " ridge" : " return");
                needsProfile = false;
            }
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
                kind = choices[rng.Next(choices.Count)];
            }
            // Keep authored challenges and connectors intact. Snow peaks favor open slopes
            // even in the spare slots that normally select an industrial ramp.
            bool trail = !opening && kind != "FlatRun" && (zone == Biome.Mountain ||
                (zone is Biome.Hills or Biome.Desert or Biome.Jungle or Biome.Caves &&
                 kind.StartsWith(region.Feature + " ", StringComparison.Ordinal)));
            if (trail && zone == Biome.Mountain && !kind.StartsWith("Glacier ", StringComparison.Ordinal))
                kind = i % 2 == 0 ? "Glacier basin" : "Glacier return";
            floor = trail ? DownhillRun.Trail(zone,kind,LandscapeSeed+i) :
                LevelTile.GetDefaultFloorSegments(kind) ??
                Profile(kind == "TrainingHill" ? new[] { 72, 144, 60 } : region.Heights, kind);
            elevation += (int)(floor[^1].EndY - floor[0].StartY);
            recent.Enqueue(kind);
            if (recent.Count > 4) recent.Dequeue();
            Segments.Add(new(zone,kind,floor,change,Trail:trail));
        }
        if (!opening) AddPassages(rng);
    }

    private void AddPassages(Random rng)
    {
        // Preserve the tutorial approach, continuous descents, events and rail transfers.
        var slots = Enumerable.Range(2,Segments.Count-5).Where(i =>
            Segments[i] is { Traversal: null, Downhill: false, Transition: false }).ToList();
        var chosen = new List<int>();
        Passage last = Passage.None;
        while (chosen.Count < 2 && slots.Count > 0)
        {
            int index = slots.OrderBy(i => chosen.Any(j => Segments[j].Zone == Segments[i].Zone))
                .ThenBy(i => Segments[i].Trail).ThenBy(_ => rng.Next()).First();
            var zone = Segments[index].Zone;
            var line = PassageTile.Pick(zone,last,rng);
            Segments[index] = new(zone,line.Name,line.Floor,false,line);
            last = line.Passage;
            chosen.Add(index);
            slots.RemoveAll(i => Math.Abs(i-index) < 3);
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
