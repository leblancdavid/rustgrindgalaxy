// Controlled comparisons: change one thing on the campaign kit at a time.
static class PowerBench
{
    public static PlayerLoadout Kit(bool ultimate = false)
    {
        var items = TrickModule.CampaignKit();
        return new PlayerLoadout(new ModuleInstance("starter-Ollie", ModuleType.Ollie,
            ModuleRarity.Common, Array.Empty<RolledModuleProperty>(), "Ollie"),
            items.Single(i => i.Type == ModuleType.Grind).Build(),
            items.Single(i => i.Type == ModuleType.Flip).Build(), null,
            ultimate ? TrickModule.StarterUltimate().Build() : null);
    }

    record Reading(int Power, double Dps, double EffectiveHp, double CycleDps, int Completions);

    static Reading Measure(GameData data, PlayerLoadout kit, double airtime)
    {
        var stats = new RiderStats();
        stats.Resolve(kit);
        var flip = kit.TrickFor(1).Trick;
        var lance = flip.Slots.GetValueOrDefault(TrickTrigger.OnComplete);
        var grind = kit.Grind.Trick;
        var shield = grind.Slots[TrickTrigger.OnStart];
        if ((lance != null && lance.ActiveId != "ice_lance") || shield.ActiveId != "hardlight_shield")
            throw new InvalidOperationException("Update the benchmark for the new campaign kit.");

        double duration = flip.Duration(ModuleType.Flip, stats.TrickSpeed(ModuleType.Flip));
        double hit = lance == null ? 0 : SubmoduleCatalog.LanceDamage * Campaign.AttackScale(data) * lance.Strength * flip.Rating(ModuleType.Flip) / 100
            * (1 + stats.DamageBonus(lance.Mineral) + stats.FamilyDamage(ModuleType.Flip));
        double hp = Campaign.Hull(data) * (1 + stats["max_life"]);
        double taken = 0, barrier = 0;
        int completions = 0;
        for (int second = 0; second < 20; second++)
        {
            // One jump every two seconds, landing on a rail after jumps 1 and 6.
            bool jump = second % 2 == 0;
            if (jump && duration <= airtime) completions++;
            bool rail = second % 10 == 1;
            if (rail) barrier = hp * .2 * shield.Strength * grind.Rating(ModuleType.Grind) / 100
                * (1 + stats["shield_capacity"]);
            double damage = hp * .2 * (1 - stats.Reduction(rail, jump, jump, !jump, false));
            double absorbed = Math.Min(damage, barrier);
            taken += damage - absorbed;
            barrier -= absorbed;
            if (!rail) barrier = 0;
        }
        return new(Campaign.Rating(data, kit), hit * completions / 20,
            hp / Math.Max(.25, taken / (4 * hp)), hit / duration, completions);
    }

    public static void Run()
    {
        var data = new GameData { CampaignVersion = 1 };
        var kit = Kit();
        var baseline = Measure(data, kit, 1);
        double Chain(bool alternate)
        {
            var sequence = new TrickSequence();
            double total = 0;
            for (int i = 0; i < 10; i++)
            {
                sequence.Start(alternate ? 1 + i % 2 : 1, alternate && i%2 == 1 ? "grab" : "flip");
                total += sequence.Power;
            }
            return total;
        }
        Console.WriteLine($"10 consecutive starts, full-strength hit equivalents: old decay {2*(1-Math.Pow(.5,10)):F3}, " +
            $"repeat {Chain(false):F3}, alternating {Chain(true):F3}");
        void Check(bool pass, string label)
        {
            if (!pass) throw new InvalidOperationException($"Power regression: {label}");
        }
        Check(baseline.Power == 100 && baseline.Dps == 12.5 && Math.Abs(baseline.EffectiveHp - 100/.9) < .001, "starter");
        var grab = Campaign.FirstGrab(new Random(731)).Build();
        var swap = Campaign.BestSwap(data,kit,grab);
        Check(swap == (2,102) && kit.TrickFor(2) == null, "grab speed preview prefers a free key and leaves bindings intact");
        var rotation = kit.WithModule(grab,swap.Key).WithModule(TrickModule.StarterUltimate().Build());
        Check(rotation.TrickFor(2) == grab && rotation.TrickFor(3) == null && kit.Ultimate == null, "travel preserves keys");
        Check(Campaign.BestSwap(data,kit.WithModule(grab,swap.Key),rotation.Ultimate) == (0,Campaign.Rating(data,rotation)), "dedicated slot");
        kit.BindTrick(2, kit.TrickFor(1));
        Check(Measure(data, kit, 1) == baseline, "duplicate binding");
        Console.WriteLine("Build             Power   DPS   EHP   ideal flip DPS   short jumps (0.6s)");
        Reading Test(string name, GameData d, PlayerLoadout build)
        {
            var r = Measure(d, build, 1);
            var tight = Measure(d, build, .6);
            Console.WriteLine($"{name,-17} {r.Power,5} {r.Dps,5:F1} {r.EffectiveHp,5:F1} {r.CycleDps,12:F1} {tight.Completions,12}/10");
            return r;
        }
        Test("Starter", data, kit);
        var offense = Test("Reactor +3", new() { Reactor = 3 }, kit);
        var defense = Test("Armor +3", new() { Armor = 3 }, kit);
        Check(offense.Power > 100 && offense.Dps > baseline.Dps && offense.EffectiveHp == baseline.EffectiveHp, "reactor");
        Check(defense.Power > 100 && defense.Dps == baseline.Dps && defense.EffectiveHp > baseline.EffectiveHp, "armor");
        static ModuleInstance Piece(ModuleType slot, MineralType mineral, string stat, int value, int level = 1) =>
            new GearItem($"test-{slot}",slot,ModuleRarity.Common,$"{mineral} {slot}",[])
                { Gear = new(mineral,level,[new(stat,value)]) }.Build();
        var worn = kit.WithModule(Piece(ModuleType.Visor,MineralType.Azure,"flip_damage",10,11))
            .WithModule(Piece(ModuleType.Hull,MineralType.Cinder,"max_life",10))
            .WithModule(Piece(ModuleType.Board,MineralType.Solar,"flip_trick_speed",12));
        var rider = Test("Rider gear", data, worn);
        Check(rider.Power > baseline.Power && Math.Abs(rider.Dps - 14) < .001 &&
            Math.Abs(rider.EffectiveHp - baseline.EffectiveHp * 1.1) < .001 &&
            Math.Abs(rider.CycleDps - 62.72) < .001, "three passive slots and level scaling");
        foreach (int tune in new[] { -2, 2 })
        {
            var tuned = Kit();
            tuned.TrickFor(1).Trick.Tune = tune;
            var r = Test($"Flip tune {tune:+0;-0}", data, tuned);
            Check(r.Power == baseline.Power && Math.Abs(r.CycleDps - baseline.CycleDps) < .001, "tuning throughput");
            Check(Measure(data, tuned, .6).Completions == (tune < 0 ? 10 : 0), "airtime");
        }
        var extra = new SubmoduleItem("second", ModuleRarity.Common, "ice_lance", [new PassiveRoll("chill_duration",10)]);
        var paired = Kit();
        paired.TrickFor(1).Trick.Slots[TrickTrigger.OnStart] = extra;
        var shared = paired.WithModule(grab,2).WithModule(grab,3);
        var spare = (TrickModule.CampaignKit().First() with { Id = "spare" }).Build();
        Check(Campaign.BestSwap(data,shared,spare).Key == 2 && shared.TrickFor(2) == grab,
            "replace a shared binding before losing the strongest attack");
        var close = Campaign.FirstGrab(new Random(732)).Build();
        close.Trick.Slots[TrickTrigger.OnStart] = extra with { ActiveId = "blast_furnace" };
        var full = Kit(true).WithModule(close,2).WithModule(close,3);
        spare.Trick.Slots[TrickTrigger.OnComplete] = extra with { ActiveId = "frost_nova" };
        Check(Campaign.Rating(data,full.WithModule(spare,1)) == Campaign.Rating(data,full.WithModule(spare,2)) &&
            Campaign.BestSwap(data,full,spare).Key == 2, "tie keeps the last ranged flip even with an Ultimate");
        spare.Trick.Slots[TrickTrigger.OnComplete] = extra;
        Check(Campaign.BestSwap(data,full,spare).Key == 1, "ranged replacement preserves the normal key order");
        var rail = Kit();
        rail.Grind.Trick.Slots[TrickTrigger.OnComplete] = extra;
        int pairedPower = Campaign.Rating(data, paired);
        int railPower = Campaign.Rating(data, rail);
        int ultimatePower = Campaign.Rating(data, Kit(true));
        Check(pairedPower == (int)Math.Round(100*Math.Pow(1.5,.6)), "secondary socket contribution");
        Check(railPower > baseline.Power && railPower < pairedPower &&
            ultimatePower > baseline.Power && ultimatePower < pairedPower, "intermittent attacks");
        var empty = Kit();
        empty.TrickFor(1).Trick.Slots.Clear();
        var unarmed = Test("No attack", data, empty);
        Check(unarmed.Dps == 0 && unarmed.Power == 0, "empty attack slot");
    }
}
