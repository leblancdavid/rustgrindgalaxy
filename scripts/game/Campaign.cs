using System;
using System.Linq;

public static class Campaign
{
    public static readonly string[] Sectors = { "Rust Belt", "Glass Reach", "Verdant Rift", "Solar Foundry", "Hollow Crown", "Last Orbit" };
    internal static readonly MineralType[] SectorMinerals = [MineralType.Cinder, MineralType.Azure,
        MineralType.Verdant, MineralType.Solar, MineralType.Umbra, MineralType.Lumen];
    public static readonly string[] Guardians = { "Scrap Keeper", "Glass Fang", "Spore Engine", "Sun Eater", "The Hollow", "Crown of Rust" };
    public static readonly int[] BossPower = { 130, 180, 245, 315, 400, 500 };
    public static readonly string[] OrbitColors = { "ff9661", "7ee0ff", "83e8ab", "ffca52", "b79bff", "ff6878" };
    public static readonly string[] Conditions =
    {
        "Salvage yards · extra mineral seams", "Ice fields · reduced gravity", "Overgrowth · more raiders",
        "Foundries · more shock traps", "Relay interference · unstable rails", "Orbital siege · more combat drones"
    };
    public const int Objectives = 21;
    public const int AreaClears = Objectives - 1;
    public const int Last = 5;
    public static bool Finished(GameData d) => d.Sector == Last && d.Objective == Objectives;
    public static bool Gate(GameData d) => d.Objective == Objectives && !Finished(d);
    public static int Challenge(GameData d) => 525 + 25 * d.Prestige;
    public const int AreasPerSite = 4;
    public const int Signal = AreasPerSite;

    // One Basic Extraction must fund another Basic probe even with no carried scrap.
    public static int PaidProbeCost(ProbeTier tier) => 5 + 10 * (int)tier;
    public static int ProbeCost(GameData data, ProbeTier tier) =>
        data.CampaignVersion == 0 || data.ProbeLaunchCount == 0 && data.Discoveries.Count == 0 ? 0 : PaidProbeCost(tier);
    public static int EngineCost(GameData d) => 60 + 30 * d.Sector;

    // Prices use the current level. Hull and ollie accept both scrap and raw minerals.
    // Add half the base price per rank above two, capped at triple. Round up to five.
    private static int Price(int level, int basis) => (basis * (2 + Math.Clamp(level-1,0,4)) + 9) / 10 * 5;
    public static int UpgradeCost(int level) => Price(level,25 + 20 * level + 5 * level * level);
    public static long ModuleCost(int level) => 10L * level;
    public static int SystemCost(int level) => Price(level,20 + 15 * level);
    public static int MiningUpgradeCost(int level) => Price(level,30 + 15 * level);
    public const int DrillCost = 15;
    public static readonly (int Scrap, int Minerals) ExtractorCost = (9,3);
    public static readonly (int Scrap, int Minerals) InstallerCost = (6,2);
    public static readonly (int Scrap, int Minerals) TunerCost = (12,6);
    public static readonly (int Scrap, int Minerals) PartCost = (8,8);

    // The first five surveys cover the whole pool, even with only Basic probes.
    // Store the shuffled assignments: future balance changes mustn't move a known job.
    private static readonly MissionGoal[][] Surveys =
    [
        [MissionGoal.Extraction, MissionGoal.Salvage, MissionGoal.Hunt, MissionGoal.Freestyle],
        [MissionGoal.Timed, MissionGoal.Recovery, MissionGoal.Courier, MissionGoal.Miniboss],
        [MissionGoal.Hunt, MissionGoal.Rush, MissionGoal.RailRush, MissionGoal.Vault],
        [MissionGoal.Salvage, MissionGoal.Freestyle, MissionGoal.Bounty, MissionGoal.Escape],
        [MissionGoal.Miniboss, MissionGoal.Siege, MissionGoal.Timed, MissionGoal.RailRush]
    ];

    private static int SurveyGroup(int ordinal, int sector) =>
        ordinal == 0 ? 0 : 1 + (ordinal - 1 + sector) % (Surveys.Length - 1);

    public const int ExplorationMinerals = 6;
    internal static bool ExtraSurvey(GameData data, DiscoveryRecord site = null) =>
        data.Discoveries.TakeWhile(s => s != site).Count(s => s.Sector == (site?.Sector ?? data.Sector)) >= Surveys.Length;
    internal static bool ExplorationReward(GameData data, DiscoveryRecord site) =>
        site.Clears == 0 && ExtraSurvey(data,site);

    // Each approach mixes different skills. Keep clocks, Escape hazards, the
    // guardian and the original assignment on the short final route.
    public static int ApproachCount(int sector) => sector == 0 ? 0 : 1 + sector / 2;
    private static readonly MissionGoal[][] StagePools =
    [
        [MissionGoal.RailRush, MissionGoal.Freestyle],
        [MissionGoal.Salvage, MissionGoal.Recovery],
        [MissionGoal.Hunt, MissionGoal.Vault, MissionGoal.Siege]
    ];
    internal static bool ValidStages(LandingArea area, int sector)
    {
        if (area.Approach == null || area.StagesCleared < 0 || area.StagesCleared > area.Approach.Length ||
            area.StagesCleared > area.Visits-area.Clears || area.Clears > 0 && area.OnApproach) return false;
        if (area.Approach.Length == 0) return true;
        return area.Goal != MissionGoal.Boss && area.Approach.Length == ApproachCount(sector) &&
            (area.Clears > 0 || area.TrialSeed == null) &&
            (!MissionRoute.Guardian(area.Goal) || !area.Approach.Any(MissionRoute.Guardian)) &&
            !area.Approach.Contains(area.Goal) &&
            StagePools.Count(pool => area.Approach.Any(pool.Contains)) == area.Approach.Length;
    }

    // Rotate the discoveries with their mission pools. The raid always has
    // a Siege landing. Never reassign a site when loading an older chart.
    internal static (DestinationType? Destination, int Pair) NextDestination(GameData data)
    {
        if (data.CampaignVersion == 0) return (null,0);
        int ordinal = data.Discoveries.Count(s => s.Sector == data.Sector);
        if (ordinal == 0) return (DestinationType.Planet,0);
        // Repeat every new destination even on an older, fully charted sector.
        // Alternate with the original planet, wreck and station pool.
        if (ordinal >= Surveys.Length)
            return ((ordinal-Surveys.Length)%12) switch
            {
                0 => (DestinationType.MineralWorld,(data.Sector+1)%3),
                2 => (DestinationType.MineralWorld,(data.Sector+2)%3),
                4 => (DestinationType.RivalShip,0),
                6 => (DestinationType.Asteroid,0),
                8 => (DestinationType.MineralWorld,data.Sector%3),
                10 => (DestinationType.BarrenPlanet,0),
                _ => (null,0)
            };
        return SurveyGroup(ordinal,data.Sector) switch
        {
            1 => (DestinationType.MineralWorld,data.Sector%3),
            2 => (DestinationType.Asteroid,0),
            3 => (DestinationType.BarrenPlanet,0),
            4 => (DestinationType.RivalShip,0),
            _ => (null,0)
        };
    }

    public static LandingArea[] Chart(DiscoveryRecord site, int ordinal, bool staged = true)
    {
        var rng = new Random((int)(site.Seed ^ (site.Seed >> 32)) ^ 0x41524541);
        int group = SurveyGroup(ordinal,site.Sector);
        var pool = ordinal < Surveys.Length ? Surveys[group].ToArray() :
            Enum.GetValues<MissionGoal>().Where(g => g != MissionGoal.Boss).ToArray();
        rng.Shuffle(pool);
        if (site.DestinationType == DestinationType.RivalShip && !pool.Take(AreasPerSite).Contains(MissionGoal.Siege))
            pool[0] = MissionGoal.Siege;
        var areas = pool.Take(AreasPerSite).Select(goal => new LandingArea { Goal = goal }).ToArray();
        if (staged && site.Sector > 0)
            foreach (var area in areas)
            {
                var stages = StagePools.Select(group =>
                {
                    var choices = group.Where(g => g != area.Goal &&
                        (!MissionRoute.Guardian(area.Goal) || !MissionRoute.Guardian(g))).ToArray();
                    return choices[rng.Next(choices.Length)];
                }).ToArray();
                rng.Shuffle(stages);
                area.Approach = stages[..ApproachCount(site.Sector)];
            }
        // The sector's first destination also hosts the signal that appears after 20 clears.
        return ordinal == 0 ? [.. areas, new() { Goal = MissionGoal.Boss }] : areas;
    }

    public static int VisibleAreas(GameData data, DiscoveryRecord site) =>
        site.Sector < data.Sector || data.Objective >= AreaClears ? site.Areas.Length : AreasPerSite;

    public static bool CountsForCampaign(GameData data, DiscoveryRecord site, int index) =>
        data.Sector == site.Sector && !Gate(data) && index >= 0 && index < site.Areas.Length && (data.Objective >= AreaClears
            ? index == Signal : index != Signal && site.Areas[index].Clears == 0);

    public static string Title(GameData d) => Finished(d) ? $"Prestige {d.Prestige}  ·  Next Crown P{Challenge(d)}" :
        Gate(d) ? d.Scrap < EngineCost(d) ? $"Sector clear  ·  Need {EngineCost(d)-d.Scrap} more scrap for travel" :
            $"Engine ready  ·  Travel to {Sectors[d.Sector + 1]}" :
        d.Objective == AreaClears ? $"{Sectors[d.Sector]}  ·  Signal located" :
        $"{Sectors[d.Sector]}  ·  {d.Objective}/{AreaClears} areas cleared";

    public static string Progress(GameData d) => d.Objective == Objectives ? "Sector clear" :
        d.Objective == AreaClears ? "Signal located" : $"{d.Objective}/{AreaClears} areas";

    // On equal Power, prefer an empty key, then keep a ranged flip or grab
    // available. Grinding and a charged Ultimate aren't always an option.
    public static (int Key, int Power) BestSwap(GameData data, PlayerLoadout kit, ModuleInstance item)
    {
        if (item.ModuleType is not (ModuleType.Flip or ModuleType.Grab))
            return (0,Rating(data,kit.WithModule(item)));
        int key = 1, best = -1, priority = -1;
        for (int i=1;i<=PlayerLoadout.TrickCount;i++)
        {
            var preview = kit.WithModule(item,i);
            int power = Rating(data,preview);
            int tie = kit.TrickFor(i) == null ? 2 : preview.HasRangedAirTrick ? 1 : 0;
            if (power > best || power == best && tie > priority)
                (key,best,priority) = (i,power,tie);
        }
        return (key,best);
    }

    public static int Rating(GameData d, PlayerLoadout loadout)
    {
        var stats = new RiderStats();
        stats.Resolve(loadout);
        double attack = 0, defense = 0, special = 0;
        foreach (var host in loadout.GetAllModules())
        {
            if (host.Trick is not { } trick) continue;
            double output = trick.Rating(host.ModuleType) / 100d;
            double damage = 0, strongest = 0;
            foreach (var (slot, part) in trick.Slots)
            {
                double strength = output * part.Strength;
                if (part.Active.Role == SubmoduleRole.Offense)
                {
                    double hit = strength * (1 + stats.DamageBonus(part.Mineral) + stats.FamilyDamage(host.ModuleType));
                    if (host.ModuleType == ModuleType.Ultimate && slot == TrickTrigger.During && part.Active.TimedAttack)
                        hit *= 1 + stats["ultimate_trick_speed"];
                    damage += hit;
                    strongest = Math.Max(strongest,hit);
                }
                if (part.Active.Role == SubmoduleRole.Defense)
                    defense += strength * (1 + stats["shield_capacity"]);
            }
            // A socket may need a different trigger or target. Discount secondary hits.
            damage = strongest + .5*(damage-strongest);
            if (host.ModuleType == ModuleType.Ultimate) special += damage * .06;
            else if (host.ModuleType == ModuleType.Grind) special += damage * .2;
            else
            {
                // Compare equal airtime. Longer moves and stronger tuning already
                // multiply per-hit output by the corresponding increase in duration.
                double reference = TrickModule.Technique(host.ModuleType,0).Seconds;
                attack = Math.Max(attack, damage * reference / trick.Duration(host.ModuleType) *
                    (1 + stats.TrickSpeed(host.ModuleType) * .5));
            }
        }
        // Only one aerial trick can run at once. Treat rail and charged attacks as intermittent.
        if (attack + special == 0) return 0;
        double offense = (attack + special) * (1 + .08 * d.Reactor) * (1 + stats["critical_chance"] * .5);
        double survival = Hull(d) / 100d * (1 + stats["max_life"]) *
            (1 + Math.Min(1, defense * .1)) / 1.1 /
            Math.Max(.25, (1 - stats["dodge"]) * (1 - stats.Reduction(false,false,false,false,false)));
        return Math.Max(1, (int)Math.Round(100 * Math.Pow(offense,.6) * Math.Pow(survival,.4)));
    }

    public static int Hull(GameData d) => 100 + 10 * d.HullLevel + 15 * d.Armor;
    public static float AttackScale(GameData d) => 10 * (1 + d.Reactor * .08f);
    public static int SystemLimit(GameData d) => 3 + 3 * d.Core;

    internal static int SurveyTier(GameData d, ProbeTier probe) => Math.Clamp(1 + d.Sector / 2 + (int)probe, 1, 5);

    // Use chart order, so buying another probe or upgrading equipment never
    // strengthens an earlier patrol. The first extraction keeps its lesson.
    internal const int MaxPatrolRank = 6;
    internal static int PatrolRank(GameData data, DiscoveryRecord site)
    {
        if (data.CompletedMissionCount == 0) return 0;
        int earlier = data.Discoveries.TakeWhile(s => s != site).Count(s => s.Sector == site.Sector);
        return Math.Min(MaxPatrolRank,site.DifficultyTier + site.Sector + Math.Min(3,earlier));
    }

    public static void Survey(GameData d, DiscoveryRecord site, int power)
    {
        site.Sector = d.Sector;
        site.AlignDeposits();
        int low = d.Sector == 0 ? 90 : BossPower[d.Sector - 1] - 15;
        int high = Finished(d) ? Challenge(d) : BossPower[d.Sector];
        int center = Math.Clamp(power, low, high);
        site.MinPower = Math.Max(low, (int)Math.Round(center * .9));
        site.MaxPower = Math.Min(high, (int)Math.Round(center * 1.1));
        site.DifficultyTier = SurveyTier(d,site.ProbeTier);
        site.Areas ??= Chart(site,d.Discoveries.Count(other => other.Sector == site.Sector && other != site));
    }

    public static int MissionPower(DiscoveryRecord site, MissionGoal goal) => goal switch
    {
        MissionGoal.Extraction => site.MinPower,
        MissionGoal.Boss => Math.Max(site.MaxPower, BossPower[site.Sector]),
        MissionGoal.Miniboss or MissionGoal.Hunt or MissionGoal.Vault or MissionGoal.Siege or MissionGoal.Bounty => site.MaxPower,
        _ => (site.MinPower + site.MaxPower) / 2
    };

    public static int GearBudget(int power, long seed, int clear)
    {
        int rolled = Budget(power,new Random((int)seed ^ 0x47454152));
        return clear is 7 or 14 ? Math.Max(2,rolled) : rolled;
    }

    public static Random CargoRandom(long seed, int roll) => new(unchecked((int)seed + 7919 * roll));

    // Independent of normal cargo: revisiting a seed cannot displace a trick or part.
    public static GearItem? RiderDrop(int clears, int power, long seed, bool guardian, bool ultimatesUnlocked)
    {
        if (clears == 0) return null; // Keep the first Nose grab lesson focused.
        var rng = new Random(unchecked((int)seed ^ 0x52494445));
        bool introductory = clears <= RiderGear.Slots.Count;
        if (!introductory && rng.NextDouble() >= (guardian ? .75 : .35)) return null;
        var slot = RiderGear.Slots[introductory ? clears - 1 : rng.Next(RiderGear.Slots.Count)];
        return Host(power, slot, rng, ultimatesUnlocked:ultimatesUnlocked);
    }

    public static GearItem FirstGrab(Random rng)
    {
        var item = Host(100,ModuleType.Grab,rng,guaranteed:true);
        item.Trick.Variant = 0;
        item.Trick.Slots.Clear();
        item.Trick.Slots[TrickTrigger.OnStart] = new(Guid.NewGuid().ToString("N"),ModuleRarity.Common,
            "chain_lightning",new[] { new PassiveRoll("grab_trick_speed",6) });
        return item with { Name = "Nose grab" };
    }

    public static int Budget(int power, Random rng)
    {
        double p = Math.Clamp((power - 100) / 400d, 0, 1);
        double late = Math.Clamp((power - 350) / 150d, 0, 1);
        double prestige = Math.Clamp((power - 500) / 200d, 0, 1);
        return 1 + (rng.NextDouble() < .2 + .7 * p + .1 * prestige ? 1 : 0)
            + (rng.NextDouble() < .25 * (late + prestige) ? 1 : 0);
    }

    public static ModuleRarity Quality(int power, Random rng)
    {
        double p = Math.Clamp((power - 100) / 400d, 0, 1.2);
        double roll = rng.NextDouble();
        if (roll < .95 - .7 * p) return ModuleRarity.Common;
        if (roll < 1 - .3 * p * p) return ModuleRarity.Uncommon;
        if (roll < 1 - .1 * p * p) return ModuleRarity.Rare;
        if (roll < 1 - .03 * p * p) return ModuleRarity.Epic;
        return power >= 500 && roll > .995 ? ModuleRarity.Unique : ModuleRarity.Legendary;
    }

    // A null host type means a loose part.
    public static ModuleType? CargoType(GameData d, int power, Random rng)
    {
        if (d.WorkshopUnlocked && rng.NextDouble() < .25) return null;
        var type = d.Sector >= 2 && rng.NextDouble() < .1 ? ModuleType.Ultimate : (ModuleType)rng.Next(1,4);
        return power >= 180 && rng.NextDouble() < .08 ? ModuleType.Ollie : type;
    }

    public static GearItem Host(int power, ModuleType type, Random rng, bool guaranteed = false, bool ultimatesUnlocked = true)
    {
        if (type == ModuleType.Ollie)
            return GearItem.Roll(type, rng) with { Synergy = guaranteed ? null : ComboSynergy.Roll(type, null, power, rng) };
        int level = power < 120 ? 1 : Math.Max(1, 1 + (power - 100) / 20 + rng.Next(-1,2));
        if (RiderGear.Supports(type))
        {
            var piece = RiderGear.Roll(type, (MineralType)rng.Next(6), Quality(power,rng),
                Math.Min(level, RiderGear.MaxLevel), rng, ultimatesUnlocked);
            return guaranteed ? piece with { Synergy = null } : piece;
        }
        var trick = TrickModule.RollTechnique(type,level,rng);
        double p = Math.Clamp((power - 100) / 400d, 0, 1.2);
        double roll = rng.NextDouble();
        int count = roll < .2 * p * p ? 3 : roll < .75 * p ? 2 : 1;
        foreach (var slot in Enum.GetValues<TrickTrigger>().OrderBy(_ => rng.Next()).Take(count))
        {
            var quality = Quality(power, rng);
            var part = trick.Slots.Count == 0 && type is ModuleType.Flip or ModuleType.Grab
                ? SubmoduleCatalog.Roll(quality,(MineralType)rng.Next(6),SubmoduleRole.Offense,rng,ultimatesUnlocked,type)
                : SubmoduleCatalog.Roll(quality, rng,ultimatesUnlocked,type,allowMovement:trick.MovementSlot == null);
            trick.Slots.Add(slot, part);
        }
        return new GearItem(Guid.NewGuid().ToString("N"),type,(ModuleRarity)(count - 1),
            trick.Technique(type).Name,Array.Empty<RolledModuleProperty>()) { Trick = trick,
                Synergy = guaranteed ? null : ComboSynergy.Roll(type, trick, power, rng) };
    }
}
