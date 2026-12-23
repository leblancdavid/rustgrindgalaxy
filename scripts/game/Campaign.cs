using System;
using System.Linq;

public static class Campaign
{
    public static readonly string[] Sectors = { "Rust Belt", "Glass Reach", "Verdant Rift", "Solar Foundry", "Hollow Crown", "Last Orbit" };
    public static readonly string[] Guardians = { "Scrap Keeper", "Glass Fang", "Spore Engine", "Sun Eater", "The Hollow", "Crown of Rust" };
    public static readonly int[] BossPower = { 130, 180, 245, 315, 400, 500 };
    public static readonly string[] Briefings =
    {
        "Raiders stripped the jump drive. Recover the parts and break the Scrap Keeper's blockade.",
        "A distress signal echoes under the ice. Follow it through the mines and disable Glass Fang.",
        "The mining fleet is stranded. Clear the overgrowth and shut down the Spore Engine.",
        "The foundry is building a solar weapon. Steal its fuel and intercept the Sun Eater.",
        "A decoy fleet guards the orbital relay. Hunt its pilots and silence the Hollow.",
        "The relay points to the Crown of Rust. Breach the final orbit and free the mining colonies."
    };
    public static readonly string[] Conditions =
    {
        "Salvage yards · extra mineral seams", "Ice fields · reduced gravity", "Overgrowth · more raiders",
        "Foundries · more shock traps", "Relay interference · unstable rails", "Orbital siege · more combat drones"
    };
    public const int Objectives = 21;
    public const int Last = 5;
    public static bool Finished(GameData d) => d.Sector == Last && d.Objective == Objectives;
    public static bool Gate(GameData d) => d.Objective == Objectives && !Finished(d);
    public static int EngineCost(GameData d) => 20 + 15 * d.Sector;
    public static int Challenge(GameData d) => 525 + 25 * d.Prestige;
    // Three legs of seven missions; the final objective is the sector guardian.
    private static readonly string[] Contracts =
    {
        "ESHERTM" + "SHUTESV" + "MHKTSGB",
        "ETHSEUM" + "TRSEHTV" + "MSKTHGB",
        "EHSRHTM" + "UESTHSV" + "MTHKSGB",
        "ESTHUTM" + "HSRTHEV" + "MSKHTGB",
        "EHTRESM" + "THSUHTV" + "MSTKHGB",
        "ESTHRTM" + "HUTSHSV" + "MTHKSGB"
    };

    public static MissionGoal Goal(GameData d)
    {
        if (d.Objective == Objectives) return Finished(d) ? MissionGoal.Boss : MissionGoal.Extraction;
        return Contracts[d.Sector][d.Objective] switch
        {
            'H' => MissionGoal.Hunt, 'S' => MissionGoal.Salvage, 'T' => MissionGoal.Timed,
            'M' => MissionGoal.Miniboss, 'B' => MissionGoal.Boss, 'E' => MissionGoal.Extraction,
            'R' => MissionGoal.Recovery, 'U' => MissionGoal.Rush, 'K' => MissionGoal.Bounty,
            'V' => MissionGoal.Vault, 'G' => MissionGoal.Siege,
            _ => throw new InvalidOperationException("Unknown campaign objective.")
        };
    }

    public static string Title(GameData d) => Finished(d) ? $"Prestige {d.Prestige}  ·  Next Crown P{Challenge(d)}" :
        Gate(d) ? $"Engine ready  ·  Travel to {Sectors[d.Sector + 1]}" :
        $"{Sectors[d.Sector]}  {d.Objective + 1}/{Objectives}  ·  {MissionRoute.Goals[(int)Goal(d)]}";

    public static int Rating(GameData d, PlayerLoadout loadout)
    {
        var stats = new RiderStats();
        stats.Resolve(loadout);
        double attack = 0, defense = 0, special = 0;
        foreach (var host in loadout.GetAllModules())
        {
            if (host.Trick is not { } trick) continue;
            double output = trick.Rating(host.ModuleType) / 100d;
            double damage = 0;
            foreach (var part in trick.Slots.Values)
            {
                double strength = output * part.Strength;
                if (part.Active.Role == SubmoduleRole.Offense)
                    damage += strength * (1 + stats.DamageBonus(part.Mineral));
                if (part.Active.Role == SubmoduleRole.Defense)
                    defense += strength * (1 + stats["shield_capacity"]);
            }
            if (host.ModuleType == ModuleType.Ultimate) special += damage * .12;
            else if (host.ModuleType == ModuleType.Grind) special += damage * .25;
            else attack = Math.Max(attack, damage);
        }
        // Only one aerial trick can run at once. Treat rail and charged attacks as intermittent.
        double offense = (Math.Max(.5, attack) + special) * (1 + .08 * d.Reactor) *
            (1 + stats["critical_chance"] * .5) * (1 + stats["trick_speed"] * .5);
        double survival = Hull(d) / 100d * (1 + stats["max_life"]) *
            (1 + Math.Min(1, defense * .1)) / 1.1 /
            Math.Max(.25, (1 - stats["dodge"]) * (1 - stats.Reduction(false,false,false,false,false)));
        return Math.Max(1, (int)Math.Round(100 * Math.Pow(offense,.6) * Math.Pow(survival,.4)));
    }

    public static int Hull(GameData d) => 100 + 10 * d.HullLevel + 15 * d.Armor;
    public static float AttackScale(GameData d) => 10 * (1 + d.Reactor * .08f);
    public static int SystemLimit(GameData d) => 3 + 3 * d.Core;
    public static int SystemCost(int level) => 3 + level * 2;
    public static int UpgradeCost(int level) => 4 + level * 3;

    public static void Survey(GameData d, DiscoveryRecord site, int power)
    {
        site.Sector = d.Sector;
        int low = d.Sector == 0 ? 90 : BossPower[d.Sector - 1] - 15;
        int high = Finished(d) ? Challenge(d) : BossPower[d.Sector];
        int center = Math.Clamp(power, low, high);
        site.MinPower = Math.Max(low, (int)Math.Round(center * .9));
        site.MaxPower = Math.Min(high, (int)Math.Round(center * 1.1));
        site.DifficultyTier = Math.Clamp(1 + d.Sector / 2 + (int)site.ProbeTier, 1, 5);
    }

    public static int MissionPower(DiscoveryRecord site, MissionGoal goal) => goal switch
    {
        MissionGoal.Extraction => site.MinPower,
        MissionGoal.Boss => Math.Max(site.MaxPower, BossPower[site.Sector]),
        MissionGoal.Miniboss or MissionGoal.Hunt or MissionGoal.Vault or MissionGoal.Siege or MissionGoal.Bounty => site.MaxPower,
        _ => (site.MinPower + site.MaxPower) / 2
    };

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

    public static GearItem Host(int power, ModuleType type, Random rng)
    {
        int level = power < 120 ? 1 : Math.Max(1, 1 + (power - 100) / 20 + rng.Next(-1,2));
        var trick = TrickModule.RollTechnique(type,level,rng);
        double p = Math.Clamp((power - 100) / 400d, 0, 1.2);
        double roll = rng.NextDouble();
        int count = roll < .2 * p * p ? 3 : roll < .75 * p ? 2 : 1;
        foreach (var slot in Enum.GetValues<TrickTrigger>().OrderBy(_ => rng.Next()).Take(count))
        {
            var quality = Quality(power, rng);
            var part = trick.Slots.Count == 0 && type is ModuleType.Flip or ModuleType.Grab
                ? SubmoduleCatalog.Roll(quality,(MineralType)rng.Next(6),SubmoduleRole.Offense,rng)
                : SubmoduleCatalog.Roll(quality, rng);
            trick.Slots.Add(slot, part);
        }
        return new GearItem(Guid.NewGuid().ToString("N"),type,(ModuleRarity)(count - 1),
            trick.Technique(type).Name,Array.Empty<RolledModuleProperty>()) { Trick = trick };
    }
}
