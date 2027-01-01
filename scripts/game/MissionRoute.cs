#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

public enum MissionGoal { Extraction, Timed, Hunt, Miniboss, Boss, Salvage, Recovery, Rush, Bounty, Vault, Siege,
    Courier, Freestyle, RailRush, Escape }
public enum Biome { Industrial, Station, Jungle, Hills, Desert, Mountain, Underwater, Caves, Ruins, City,
    Asteroid, Barrens, Outpost, Hangar, GunDeck, Reactor, Caldera, Dynamo, SunDunes, Abyss, IceFjord, Wildwood }

public sealed class MissionRoute
{
    public const int Width = 1280;
    public record Region(string Name, string Sky, string Ground, string Accent, string Feature, int[] Heights,
        MineralType? Mineral = null);
    // Three central elevations, in pixels above the joining deck. The variants mirror
    // the landform and invert it into a basin, keeping the first and last spans level.
    public static readonly Region[] Regions =
    {
        new("Industrial", "202536", "526278", "ffa947", "Foundry", new[]{ 64, 64, 0 },MineralType.Cinder),
        new("Abandoned station", "221e35", "544b66", "ee8392", "Breach", new[]{ -36, -110, -110 }),
        new("Jungle", "103436", "28685b", "a4ee63", "Canopy", new[]{ 100, 26, 84 },MineralType.Verdant),
        new("Rolling hills", "304e63", "538056", "d6f297", "Meadow", new[]{ 90, 168, 68 },MineralType.Verdant),
        new("Desert", "623a36", "b36743", "ffd585", "Dune", new[]{ 40, 118, 12 },MineralType.Lumen),
        new("Snow peaks", "324765", "748db1", "e4fbff", "Glacier", new[]{ 144, 288, 120 },MineralType.Azure),
        new("Underwater", "082741", "24577c", "44e5d2", "Reef", new[]{ -72, 18, -35 },MineralType.Azure),
        new("Caves", "17172b", "494267", "ba88ff", "Geode", new[]{ -95, -145, -62 },MineralType.Umbra),
        new("Ancient ruins", "3b303a", "866750", "ffd46e", "Temple", new[]{ 85, 112, 112 },MineralType.Lumen),
        new("Sky city", "202950", "475989", "83edff", "Skyway", new[]{ 0, 100, 68 },MineralType.Solar),
        new("Asteroid belt", "090f27", "585773", "a4caff", "Impact", new[]{ 56, -94, 24 }),
        new("Basalt wastes", "482f39", "885f59", "ffd3a0", "Fault", new[]{ -12, 74, -90 }),
        new("Relay base", "192639", "566475", "ffc775", "Bunker", new[]{ 88, 0, -45 }),
        new("Launch bay", "0e1a35", "46557b", "83deff", "Catapult", new[]{ -68, -68, 66 }),
        new("Gun deck", "17142c", "634756", "ffac82", "Battery", new[]{ 95, -55, -55 }),
        new("Drive core", "101d30", "35536a", "69ffe1", "Turbine", new[]{ -64, 99, -38 }),
        new("Cinder vents", "511928", "624043", "ff7738", "Caldera", [94,-85,94],MineralType.Cinder),
        new("Solar storm", "202243", "474d70", "ffda4c", "Polarity", [-72,86,-72],MineralType.Solar),
        new("Lumen dunes", "437fac", "ce925c", "fff4ce", "Sunbank", [57,157,85],MineralType.Lumen),
        new("Umbra depths", "0d071c", "43305b", "c286ff", "Chasm", [-77,-183,-32],MineralType.Umbra),
        new("Azure fjord", "154367", "5585ad", "76eeff", "Floe", [118,31,-88],MineralType.Azure),
        new("Verdant grove", "113637", "38634a", "b3ff67", "Taproot", [36,126,-44],MineralType.Verdant)
    };
    public record Segment(Biome Zone, string Kind, FloorSegment[] Floor, bool Transition,
        TraversalTile? Traversal = null, bool Downhill = false, bool Trail = false, bool Wall = false);
    public readonly List<Segment> Segments = new();
    public readonly Biome[] Zones;
    public readonly int LandscapeSeed;
    internal readonly bool Expanded;
    internal readonly bool NewCrossings;
    internal readonly bool MineralRails;
    public readonly EnvironmentTheme Theme;
    internal readonly Faction? Owner;
    internal readonly bool Boarding;
    internal readonly bool Planet;
    internal static bool ShipDeck(Biome zone) => zone is Biome.Hangar or Biome.GunDeck or Biome.Reactor;
    internal bool InOrbit => Boarding || Zones.Contains(Biome.Asteroid);
    public string Itinerary => Describe(Zones);
    public static string Preview(DiscoveryRecord destination, int area = 0, bool approach = false)
    {
        var zones = Geography(destination,area);
        return Describe(approach ? [..Geography(destination,area^2),..zones] : zones);
    }
    // Only the six rich variants have exposed seams and guaranteed extra pickups.
    internal static MineralType? Deposit(Biome zone) => zone >= Biome.Caldera ? Regions[(int)zone].Mineral : null;
    private static readonly Dictionary<MineralType,Biome[]> Terrain = Enum.GetValues<Biome>()
        .Where(z => z < Biome.Caldera && Regions[(int)z].Mineral.HasValue)
        .GroupBy(z => Regions[(int)z].Mineral!.Value).ToDictionary(g => g.Key,g => g.ToArray());
    // Shared wildlife, distant terrain and sound recordings for the mineral variants.
    internal static Biome Habitat(Biome zone) => zone switch
    {
        Biome.Caldera => Biome.Caves, Biome.Dynamo => Biome.Industrial,
        Biome.SunDunes => Biome.Desert, Biome.Abyss => Biome.Caves,
        Biome.IceFjord => Biome.Mountain, Biome.Wildwood => Biome.Jungle,
        _ => zone
    };
    private static Biome MineralZone(MineralType mineral) =>
        (Biome)Array.FindIndex(Regions,(int)Biome.Caldera,r => r.Mineral == mineral);
    // Boarding passes can meet on the same deck without crossing a biome boundary.
    private static string Describe(Biome[] zones) => string.Join(" → ", zones
        .Where((z,i) => i == 0 || zones[i-1] != z).Select(z => Regions[(int)z].Name));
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
    public static int StageLength(int tier,bool approach) => Length(tier) * (approach ? 2 : 1);
    public static int Deadline(int tier) => (int)Math.Ceiling((Length(tier) * Width / 275f + 45 - tier * 4) / 5) * 5;
    public static int Quota(int tier) => 3 + tier / 2;
    internal bool CanPlaceTarget(int index) => index > 0 && index < Segments.Count-1 &&
        Segments[index] is { Traversal: null, Downhill: false, Transition: false };
    public static int Materials(int tier,bool approach) => (3+tier) * (approach ? 2 : 1);
    public static int Targets(MissionGoal goal,int tier,bool approach = false) => goal switch
    {
        MissionGoal.Bounty => 1, MissionGoal.Siege => 2, MissionGoal.Vault => 2,
        MissionGoal.Freestyle => (4 + tier) * (approach ? 2 : 1),
        MissionGoal.RailRush => (400 + 80*tier) * (approach ? 2 : 1),
        _ => Quota(tier) * (approach ? 2 : 1)
    };
    public static int Reward(MissionGoal goal, int tier) => 3 + tier * 2 + (goal switch
    {
        MissionGoal.Extraction => 0, MissionGoal.Salvage => 2, MissionGoal.Boss => 12,
        MissionGoal.Miniboss => 7, MissionGoal.Vault or MissionGoal.Siege => 11,
        MissionGoal.Recovery or MissionGoal.Bounty or MissionGoal.Rush => 8, _ => 4
    });
    public static string Brief(MissionGoal goal, int tier, bool approach = false) => goal switch
    {
        MissionGoal.Timed => $"Extract in {Deadline(tier)/60}:{Deadline(tier)%60:00}",
        MissionGoal.Hunt => $"Defeat {Targets(goal,tier,approach)} marked targets and extract",
        MissionGoal.Miniboss => "Defeat the Sentinel and extract",
        MissionGoal.Boss => "Defeat the Warden and extract",
        MissionGoal.Salvage => $"Collect {Materials(tier,approach)} minerals and extract",
        MissionGoal.Recovery => $"Collect {Materials(tier,approach)} minerals and defeat {Targets(goal,tier,approach)} enemies",
        MissionGoal.Rush => $"Collect {3+tier} minerals and extract in {TimeLimit(goal,tier)/60}:{TimeLimit(goal,tier)%60:00}",
        MissionGoal.Bounty => $"Catch the marked elite and extract in {TimeLimit(goal,tier)/60}:{TimeLimit(goal,tier)%60:00}",
        MissionGoal.Vault => "Collect both marked keys and defeat the Sentinel",
        MissionGoal.Siege => "Destroy both marked turrets and defeat the Sentinel",
        MissionGoal.Courier => $"Deliver the case in {TimeLimit(goal,tier)/60}:{TimeLimit(goal,tier)%60:00} · Avoid hits for up to +5 scrap",
        MissionGoal.Freestyle => $"Score {Targets(goal,tier,approach)} · {RideStyle.FreestyleHint} · Perfect +1",
        MissionGoal.RailRush => $"Grind {RideUnits.Distance(Targets(goal,tier,approach))} in total",
        MissionGoal.Escape => "Outrun each region’s hazard to the extraction gate",
        _ => "Reach the extraction gate"
    };

    // A destination keeps its geography on repeat visits. Only the ride through it changes.
    private static Biome[] Geography(DiscoveryRecord d, int area)
    {
        if (d.DestinationType is DestinationType.Planet or DestinationType.MineralWorld)
        {
            bool rich = d.DestinationType == DestinationType.MineralWorld;
            var random = new Random(d.ChartSeed ^ (area/2 * 7919));
            Biome Surface(MineralType mineral) => Terrain[mineral][random.Next(Terrain[mineral].Length)];
            Biome Zone(MineralType mineral) => rich ? MineralZone(mineral) : Surface(mineral);
            var main = Zone(d.PrimaryMineral);
            var other = Zone(d.SecondaryMineral);
            bool reverse = area%2 == 1;
            if (area < 2) return reverse ? [other,main] : [main,other];
            // The far side exposes the second neighbor, or a different habitat
            // of the main mineral. Reversing the approach keeps the same pass.
            var pass = d.ThirdMineral is { } third ? Zone(third) :
                rich ? Surface(d.PrimaryMineral) : MineralZone(d.PrimaryMineral);
            return reverse ? [other,pass,main] : [main,pass,other];
        }
        // Four boarding points: a fighter bay or gun battery, approached
        // from the outside or through the drive core.
        if (d.DestinationType == DestinationType.RivalShip)
        {
            var deck = area % 2 == 0 ? Biome.Hangar : Biome.GunDeck;
            return area < 2 ? [deck,Biome.Reactor] : [Biome.Reactor,deck];
        }
        if (d.DestinationType is DestinationType.Asteroid or DestinationType.BarrenPlanet)
        {
            var rock = d.DestinationType == DestinationType.Asteroid ? Biome.Asteroid : Biome.Barrens;
            return area % 2 == 0 ? [rock,Biome.Outpost] : [Biome.Outpost,rock];
        }
        return new Random(d.ChartSeed).Next(2) == area%2
            ? [Biome.Station,Biome.Industrial] : [Biome.Industrial,Biome.Station];
    }

    // Authored stretches keep the starting mine clear of random launches,
    // hazards and drops. Every optional upper line has a continuous floor.
    private MissionRoute()
    {
        Planet = true;
        LandscapeSeed = 9;
        Owner = Faction.IronVow;
        Zones = [Biome.Caves, Biome.Industrial];
        var straight = new TraversalTile("MineDeck", [new(0,Width,164,164)], default, [], []);
        void Add(Biome zone, TraversalTile line, bool wall = false) =>
            Segments.Add(new(zone,line.Name,line.Floor,Segments.Count > 0 && Segments[^1].Zone != zone,line,Wall:wall));

        Add(Biome.Caves,straight);
        Add(Biome.Caves,straight);
        Add(Biome.Caves,TraversalTile.Grind with { Event = RideEvent.None });
        Add(Biome.Industrial,straight);
        Add(Biome.Industrial,straight,wall:true);
        Add(Biome.Industrial,TraversalTile.WallRun);
        Add(Biome.Industrial,straight with { LaunchX = 560 });
        Add(Biome.Industrial,straight with { BoostX = 390 });
    }

    internal static MissionRoute Mine() => new();

    public MissionRoute(DiscoveryRecord destination, long seed, bool opening = false,
        MissionGoal goal = MissionGoal.Extraction, int area = 0, int signalSteps = 0, bool approach = false,
        bool biomePassages = true, bool gravityDrop = true, bool expanded = true, bool newCrossings = true,
        bool mineralRails = true)
    {
        Expanded = !opening && biomePassages && expanded;
        NewCrossings = Expanded && newCrossings;
        MineralRails = NewCrossings && mineralRails;
        var variety = new Random((int)(seed ^ (seed >> 32)) ^ 0x53544943);
        Zones = Geography(destination,area);
        Owner = Faction.Owner(destination,area);
        Planet = destination.IsPlanet;
        Boarding = destination.DestinationType == DestinationType.RivalShip;
        LandscapeSeed = destination.ChartSeed ^ (area * 7919);
        Theme = destination.EnvironmentTheme;
        var rng = new Random((int)(seed ^ (seed >> 32)));
        int count = opening ? 12 : Length(destination.DifficultyTier);
        int elevation = 0;
        var recent = new Queue<string>();
        var line = TraversalTile.Lines[rng.Next(TraversalTile.Lines.Length)];
        bool regional = TraversalTile.RegionalLines.TryGetValue(Zones[^1],out var local);
        if (regional) line = [local!];
        var crossing = TraversalTile.Crossings[rng.Next(TraversalTile.Crossings.Length)];
        // Keep a normal approach after a biome change and a recovery tile after the gap.
        int gap = rng.Next(8,10);
        while ((gap-2)*Zones.Length/count != gap*Zones.Length/count) gap++;
        var gapZone = Zones[gap*Zones.Length/count];
        if (Expanded && variety.Next(3)==0)
            crossing = RailCourse.Design(gapZone,variety.Next(NewCrossings ? RailCourse.Count : 3));
        else if (MineralRails && Regions[(int)gapZone].Mineral==MineralType.Umbra)
            // Give Umbra its signature crossing without changing the passage rolls.
            crossing = RailCourse.Design(gapZone,new Random((int)(seed ^ (seed>>32)) ^ 0x554d4252).Next(RailCourse.Count));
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
        // Replace only the spare challenge. Keep Lockdown and any rail or
        // launch pad required by a mission, including on a saved trial course.
        if (signalSteps>0 && !opening)
        {
            var signal = TraversalTile.Signal(destination.Sector);
            if (arena) bonus = signal;
            else other = signal;
        }
        if (rng.Next(2) == 0) (bonus,other) = (other,bonus);
        bool needsProfile = true;
        bool placedGrindLine = false;
        for (int i = 0; i < count; i++)
        {
            Biome zone = Zones[i * Zones.Length / count];
            bool change = i > 0 && zone != Segments[^1].Zone;
            if (change) needsProfile = true;
            var region = Regions[(int)zone];
            if (!opening && i == 2 && (destination.DestinationType == DestinationType.Planet ||
                zone is Biome.Barrens or Biome.SunDunes or Biome.IceFjord))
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
                if (MineralRails && challenge.Event==RideEvent.Parkour && region.Mineral==MineralType.Umbra)
                    challenge = TraversalTile.UmbraParkour;
                Segments.Add(new(zone,challenge.Name,challenge.Floor,false,challenge));
                continue;
            }
            // Use a spare terrain slot after the region's profile, or the late
            // traversal slot on compact routes. Keep the approach to the gap clear.
            if (!opening && !placedGrindLine && (i == count-3 ||
                (i < count-5 && Math.Abs(i-gap)>1 && !change &&
                 (regional && i>=6 || !needsProfile && rng.Next(2)==0))))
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
            Segments.Add(new(zone,kind,floor,change,Trail:trail,Wall:change && !opening));
        }
        if (!opening) AddPassages(rng,gap,biomePassages,gravityDrop,variety);
        if (approach)
        {
            // Approach from the other side of the same patrol. Plan each pass
            // separately so both have a full event, passage and crossing layout.
            var first = new MissionRoute(destination,seed ^ 0x50415353,goal:Guardian(goal) ? MissionGoal.Hunt : goal,
                area:area^2,biomePassages:biomePassages,gravityDrop:gravityDrop,expanded:expanded,newCrossings:newCrossings,
                mineralRails:mineralRails);
            if (first.Zones[^1] != Zones[0]) Segments[0] = Segments[0] with { Transition = true, Wall = !opening };
            Segments.InsertRange(0,first.Segments);
            Zones = [..first.Zones,..Zones];
        }
    }

    private void AddPassages(Random rng,int gap,bool biomePassages,bool gravityDrop,Random variety)
    {
        // Preserve the tutorial approach, continuous descents, events and rail transfers.
        var slots = Enumerable.Range(2,Segments.Count-5).Where(i =>
            Segments[i] is { Traversal: null, Downhill: false, Transition: false }).ToList();
        var chosen = new List<int>();
        Passage last = Passage.None;
        bool NearChallenge(int i) => Math.Abs(i-gap)<=1 || i==4 || i==Segments.Count-6;
        bool Local(int i)
        {
            var field = PassageTile.LocalField(Segments[i].Zone,Expanded);
            return biomePassages && field!=Passage.None && field!=last && !NearChallenge(i);
        }
        while (chosen.Count < 2 && slots.Count > 0)
        {
            bool outage = Boarding && chosen.Count == 0;
            // Leave room to touch down before a crossing or timed challenge.
            int index = slots.OrderBy(i => outage && NearChallenge(i))
                .ThenBy(i => chosen.Any(j => Segments[j].Zone == Segments[i].Zone))
                .ThenByDescending(Local)
                .ThenBy(i => Segments[i].Trail).ThenBy(_ => rng.Next()).First();
            var zone = Segments[index].Zone;
            // Keep some alternate routes through vents and reefs. Asteroids
            // always offer a low-gravity stretch when there's a safe slot.
            var line = outage ? PassageTile.Design(Passage.ZeroG,zone) :
                Local(index) && (zone==Biome.Asteroid || rng.Next(4)!=0)
                    ? PassageTile.Design(PassageTile.LocalField(zone,Expanded),zone,gravityDrop,Expanded ? variety.Next(3) : 0)
                    : PassageTile.Pick(zone,last,rng);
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
