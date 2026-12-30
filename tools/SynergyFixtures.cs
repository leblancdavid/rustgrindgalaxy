using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text.Json;
using static MineralType;
using static ModuleType;
using static SynergyKind;
using static TrickTrigger;

public partial class SynergyFixtures : Node
{
    private static void Check(bool pass, string rule)
    {
        if (!pass) throw new InvalidOperationException(rule);
    }

    private static SubmoduleItem Part(string id, string stat, int rank = 0) =>
        new("test-" + id, ModuleRarity.Common, id, [new(stat, SubmoduleCatalog.Passive(stat).Minimum)]) { Rank = rank };

    private static GearItem Host(ModuleType type, ComboSynergy line)
    {
        var gear = new GearItem(line.Name, type, ModuleRarity.Common, type.ToString(), []) { Synergy = line };
        if (type == Ollie) return gear;
        gear.Trick = new();
        gear.Trick.Slots[OnStart] = Part("chain_lightning", "grind_speed");
        gear.Trick.Slots[During] = Part("purge", "pickup_radius");
        gear.Trick.Slots[OnComplete] = Part("hardlight_shield", "balance_correction");
        return gear;
    }

    private static void Recipes()
    {
        foreach (var main in MineralWheel.Order)
        {
            var total = MineralWheel.Order.ToDictionary(m => m, _ => 0);
            int[] totals = new int[5];
            for (int rank = 1; rank <= 50; rank++)
            {
                var tier = MineralWheel.Tier(rank);
                var recipe = MineralWheel.Recipe(main,rank);
                Check(recipe.Count == new[] {1,3,5,6,6}[(int)tier-1], "Recipe breadth");
                foreach (var (mineral, price) in recipe)
                {
                    Check(MineralWheel.Includes(main,tier,mineral), "Wheel reach");
                    if (rank <= 40) total[mineral] += (int)price;
                    totals[(int)tier - 1] += (int)price;
                }
            }
            Check(totals.SequenceEqual([80,160,350,580,1512]), "Tier costs");
            Check(total.All(p => p.Value == new[] {370,210,150,80}[MineralWheel.Distance(main,p.Key)]), "Travel budget");
            Check(MineralWheel.Opposite(MineralWheel.Opposite(main)) == main, "Opposite");
        }
        var pentad = MineralWheel.Recipe(Cinder,21);
        Check(pentad[Cinder] == 7 && pentad[Solar] == 5 && pentad[Lumen] == 5 && pentad[Verdant] == 4 &&
            pentad[Umbra] == 4 && !pentad.ContainsKey(Azure), "Cinder Pentad");
        Check(MineralWheel.Recipe(Cinder,60)[Solar] == 51 && MineralWheel.Recipe(Cinder,90)[Solar] == 218 &&
            MineralWheel.Recipe(Cinder,540)[Solar] > int.MaxValue, "Unrounded Chromatic growth");
        foreach (var oldSave in new[] {
            """{"Plasma":{"Cinder":55,"Solar":2},"RecoveredMinerals":{"Cinder":5}}""",
            """{"RecoveredMinerals":{"Cinder":5},"Plasma":{"Cinder":55,"Solar":2}}""" })
        {
            var legacy = JsonSerializer.Deserialize<GameData>(oldSave);
            Check(legacy.RecoveredMinerals[Cinder] == 60 && legacy.RecoveredMinerals[Solar] == 2 &&
                legacy.StarterTricks.All(x => x.Synergy == null), "Old slot");
            var merged = JsonSerializer.Serialize(legacy);
            Check(!merged.Contains("Plasma") && JsonSerializer.Deserialize<GameData>(merged).TotalMinerals == 62,
                "Merge legacy balances exactly once");
        }
        var old = Part("kiln_plating","break_radius",10);
        Check(old.Strength == 2 && old.Upgraded(old.Passives[0]) == 1.8m * old.Passives[0].Value &&
            (old with { Rank = 40 }).Strength == 3 && (old with { Rank = 41 }).Strength > 3, "Rank strength");
        Check(MineralWheel.NextRecipe(old with { Rank = int.MaxValue - 1 },0) == null, "Invalid price safety");
        var huge = MineralWheel.Recipe(Cinder,5001)[Cinder];
        Check(MineralWheel.NextRecipe(old with { Rank = 5000 },6 * huge)?[Cinder] == huge, "No price cap");
    }

    private static void Drops()
    {
        var rng = new Random(515);
        var kinds = new HashSet<SynergyKind>();
        var reaches = new HashSet<MineralTier>();
        foreach (var type in new[] { Flip, Grab, Grind, Ollie, Ultimate })
        {
            var host = Host(type,new(HeadStart));
            int count = 0;
            for (int i = 0; i < 12000; i++)
            {
                int power = i < 4000 ? 100 : i < 8000 ? 180 : 350;
                if (ComboSynergy.Roll(type,host.Trick,power,rng) is not { } s) continue;
                count++;
                kinds.Add(s.Kind);
                reaches.Add(s.Reach);
                Check(s.ValidFor(type) && s.Missing(host.Trick) == "", "Invalid drop: " + s.Name);
                Check((power >= 180 || s.Reach < MineralTier.Pentad) &&
                    (power >= 350 || s.Reach < MineralTier.Convergence), "Power gate");
            }
            Check(type switch { Ultimate => count == 0, Ollie => count is > 2750 and < 3250,
                _ => count is > 480 and < 720 }, "Drop frequency: " + type);
            Check(Campaign.Host(400,type,rng,guaranteed:true).Synergy == null, "Guaranteed item");
        }
        Check(kinds.Count == 15 && reaches.Count == 4, "Complete roll pool");
        Check(!new ComboSynergy(HeadStart).ValidFor(Flip) && !new ComboSynergy(Handoff,Family:Flip).ValidFor(Flip) &&
            !new ComboSynergy(Resonance,Cinder,Cinder,MineralTier.Chromatic).ValidFor(Grab) &&
            !new ComboSynergy(Spectrum,Solar,Cinder,MineralTier.Pentad).ValidFor(Grind), "Illegal combinations");
        foreach (var type in new[] { Flip, Grab, Grind, Ollie })
        {
            var gear = Enumerable.Range(0,500).Select(_ => Campaign.Host(350,type,rng)).First(g => g.Synergy != null);
            var copy = JsonSerializer.Deserialize<GearItem>(JsonSerializer.Serialize(gear)).Build();
            Check(copy.Synergy == gear.Synergy && copy.Synergy.Missing(copy.Trick) == "" &&
                GearItem.Describe(copy).Contains(gear.Synergy.Name), "Campaign host round trip");
        }
    }

    private static void Chains()
    {
        var chain = new ComboChain();
        var source = Host(Flip,new(Catalyst,Lumen,Solar));
        var flip = source.Build();
        var grab = Host(Grab,new(Stockpile,Family:Flip)).Build();
        var grind = Host(Grind,new(Variety)).Build();
        var ult = TrickModule.StarterUltimate().Build();
        Check(chain.Start(flip).Peak == 0, "Setup cannot affect its own first use");
        chain.Complete(flip);
        var first = chain.Start(grab);
        Check(first.Start.Percent == 30 && first.During.Percent == 10 && first.Complete.Percent == 10, "Mixed sockets");
        chain.Complete(grab);
        chain.Complete(source.Build());
        Check(chain.Preview(grab).Start.Percent == 40 && first.Start.Percent == 30, "One setup per ID; immutable snapshot");
        Check(chain.Preview(grind).Complete.Percent == 24, "Two other families");
        var capped = Host(Grab,new(Closer));
        capped.Trick.Slots[OnComplete] = capped.Trick.Slots[OnStart];
        Check(chain.Preview(capped.Build()).Complete.Percent == 50, "Setup plus Closer cap");
        var doubled = chain.Preview(capped.Build()).Complete with { AirFlips = 1 };
        Check(doubled.Factor == 3 && doubled.SynergyPercent == 50 && doubled.Grace(.5f) == .15f &&
            (doubled with { AirFlips = 2 }).Factor == 4.5f, "Air flips multiply capped synergy, preserving grace limits");
        Check(chain.Start(ult).Peak == 0, "Independent Ultimate");
        chain.Clear();
        Check(chain.Preview(grab).Peak == 0, "Combo end");
        var resonance = Host(Flip,new(Resonance,Solar,Solar,MineralTier.Triad));
        var socket = resonance.Trick.Slots[OnStart];
        resonance.Trick.Slots.Remove(OnStart);
        chain.Complete(resonance.Build());
        Check(chain.Preview(flip).Peak == 0, "Missing source");
        resonance.Trick.Slots[OnStart] = socket;
        chain.Complete(resonance.Build());
        Check(chain.Start(resonance.Build()).Start.Percent == 15 && chain.Preview(flip).During.Percent == 0,
            "Reactivated Resonance only affects matching minerals");
        chain.Clear();
        var stock = Host(Flip,new(Stockpile,Center:Cinder,Reach:MineralTier.Triad)).Build();
        var both = Host(Grab,new(Encore));
        both.Trick.Slots[During] = both.Trick.Slots[OnStart];
        chain.Complete(both.Build());
        Check(chain.Preview(stock).Peak == 10, "One count across duplicate and overlapping minerals");
        chain.Complete(both.Build());
        Check(chain.Preview(both.Build()).Peak == 0, "Shared ID cannot bridge Encore");
        chain.Complete(grind);
        Check(chain.Preview(both.Build()).Peak == 30, "Encore return");
        chain.Complete(grind);
        Check(chain.Preview(stock).Peak == 30, "Stockpile cap");
        chain.Clear();
        var closer = Host(Grab,new(Closer)).Build();
        chain.Complete(Host(Flip,new(Handoff,Family:Grab)).Build());
        Check(chain.Preview(Host(Grind,new(CleanExit)).Build()).Peak == 0 && chain.Preview(closer).Start.Percent == 12 &&
            chain.Preview(closer).Complete.Percent == 27, "Handoff and Complete only");
        chain.Clear();
        chain.Complete(Host(Flip,new(Spectrum,Solar,Verdant,MineralTier.Pentad)).Build());
        Check(chain.Preview(closer).Start.Percent == 0 && chain.Preview(closer).During.Percent == 8, "Spectrum exclusion");
        chain.Clear();
        var hold = Host(Grab,new(HoldFast));
        chain.Complete(hold.Build(),.34f);
        Check(chain.Preview(flip).Peak == 0, "Short grip");
        chain.Complete(hold.Build(),.35f);
        Check(chain.Start(grind).Start.Percent == 37 && chain.Start(flip).Peak == 0, "Hold Fast consumed on start");
        chain.Clear();
        var exit = Host(Grind,new(CleanExit)).Build();
        chain.Complete(exit);
        Check(chain.Preview(flip).Peak == 0, "Unbalanced exit");
        chain.Complete(exit,balanced:true);
        chain.Start(grind);
        Check(chain.Start(flip).Peak == 25 && chain.Start(flip).Peak == 0, "Clean Exit waits for aerial");
        chain.Clear();
        var counter = Host(Flip,new(Counterattack));
        chain.Complete(counter.Build());
        var defense = Host(Grab,new(Encore));
        defense.Trick.Slots.Remove(OnStart);
        chain.Start(defense.Build());
        var attack = chain.Start(flip);
        Check(attack.Start.Percent == 20 && attack.During.Percent == 0 && chain.Start(flip).Peak == 0, "Counterattack");
        chain.Clear();
        var jump = Host(Ollie,new(SecondWind)).Build();
        chain.Takeoff(jump,true,false);
        chain.Complete(exit);
        Check(chain.Start(flip).Peak == 0, "Grind is not aerial");
        chain.Complete(flip);
        Check(chain.Start(grab).Complete.Percent == 35, "Second Wind");
        chain.Clear();
        jump = Host(Ollie,new(FullCharge,Center:Solar)).Build();
        chain.Takeoff(jump,false,false);
        Check(chain.Preview(flip).Peak == 0, "Partial charge");
        chain.Takeoff(jump,true,false);
        Check(chain.Start(flip).Start.Percent == 15 && chain.Start(flip).During.Percent == 0, "Full Charge");
        chain.Clear();
        jump = Host(Ollie,new(FullCharge,Reach:MineralTier.Convergence)).Build();
        chain.Takeoff(jump,true,false);
        chain.Takeoff(jump,true,true);
        Check(chain.Start(flip).Mask == 7 && chain.Start(flip).Peak == 15, "One Convergence grant per combo");
        chain.Clear();
        jump = Host(Ollie,new(RailTransfer)).Build();
        chain.Takeoff(jump,true,false);
        Check(chain.Preview(grind).Peak == 0, "Short rail");
        chain.Takeoff(jump,false,true);
        chain.Start(flip);
        Check(chain.Start(grind).Peak == 30 && chain.Start(grind).Peak == 0, "Rail Transfer");
        Check(new SocketBonus(50,"").Grace(.5f) == .15f, "Repeat-adjusted grace cap");
    }

    public bool Prepare(GameState state)
    {
        if (!GameState.Smoke || state.Data.CampaignVersion != 1) return false;
        Recipes();
        Drops();
        Chains();
        var data = state.Data;
        data.CompletedMissionCount = 1;
        data.WorkshopUnlocked = true;
        data.Extractors = data.Installers = 2;
        var flip = Host(Flip,new(Catalyst,Cinder,Solar));
        flip.Trick.Slots.Clear();
        flip.Trick.Slots[OnStart] = Part("kiln_plating","break_radius",10);
        flip.Trick.Slots[OnComplete] = Part("trajectory_lens","chill_duration");
        var grab = Host(Grab,new(Stockpile,Family:Flip));
        var jump = Host(Ollie,new(HeadStart));
        data.Inventory.AddRange([flip,grab,jump]);
        data.TrickKeys[1] = flip.Id;
        data.TrickKeys[2] = grab.Id;
        data.Equipped[Ollie] = jump.Id;
        var part = flip.Trick.Slots[OnStart];
        data.RecoveredMinerals[Cinder] = 6;
        data.RecoveredMinerals[Solar] = 2;
        void Upgrade() => state.Modify(GameState.Work.Inject,flip.Id,OnStart);
        Upgrade();
        Check(data.TotalMinerals == 8 && part.Rank == 10, "No partial multi-mineral payment");
        data.RecoveredMinerals[Lumen] = 2;
        Upgrade();
        Check(data.TotalMinerals == 0 && part.Rank == 11, "Triad promotion");
        part.Rank = 539;
        data.RecoveredMinerals = MineralWheel.Recipe(Cinder,540);
        Upgrade();
        Check(data.TotalMinerals == 0 && part.Rank == 540, "Large Chromatic transaction");
        part.Rank = 40;
        data.RecoveredMinerals = MineralWheel.Recipe(Cinder,41);
        state.Modify(GameState.Work.Extract,flip.Id,OnStart);
        Check(flip.Synergy.Missing(flip.Trick) != "" && data.Loose.Single().Rank == 40, "Dormant after extraction");
        state.Modify(GameState.Work.Install,flip.Id,OnStart,part.InstanceId);
        Check(flip.Synergy.Missing(flip.Trick) == "" && part.Rank == 40, "Restored after installation");
        var large = BigInteger.Pow(10,40);
        var json = JsonSerializer.Serialize(new GameData { RecoveredMinerals = { [Solar] = large } });
        Check(JsonSerializer.Deserialize<GameData>(json).TotalMinerals == large, "Mineral precision");
        return state.SaveCampaign();
    }

    public bool CheckPurchase(GameState state) => state.Loadout().TrickFor(1).Trick.Slots[OnStart].Rank == 41 &&
        state.Data.TotalMinerals == 0 && state.Loadout().Ollie.Synergy?.Kind == HeadStart && state.SaveError == "";

    public int Bonus(PlayerController player, int key, int trigger) =>
        player.SocketBonuses(player.Loadout.TrickFor(key), player.ActiveTrickKey == key)[(TrickTrigger)trigger].Percent;

    public string Effects(PlayerController player) => string.Join("\n",player.CurrentEffects());

    public void EquipRail(PlayerController rider)
    {
        var jump = Host(Ollie,new(RailTransfer));
        var rail = Host(Grind,new(CleanExit));
        var flip = Host(Flip,new(Stockpile,Family:Grind));
        var ultimate = TrickModule.StarterUltimate();
        ultimate.Trick.Slots.Clear();
        ultimate.Trick.Slots[During] = Part("purge","pickup_radius");
        rider.SetLoadout(new(jump.Build(),rail.Build(),flip.Build(),null,ultimate.Build()));
    }

    public int RailBonus(PlayerController rider) => rider.SocketBonuses(rider.Loadout.Grind,rider.IsGrinding).Peak;

    public void EquipInterruption(PlayerController rider)
    {
        var rail = Host(Grind,new(Stockpile,Family:Flip));
        var flip = Host(Flip,new(Handoff,Family:Grind));
        flip.Trick.Slots.Remove(OnStart);
        var grab = Host(Grab,new(HoldFast));
        grab.Trick.Slots.Clear();
        rider.SetLoadout(new(rider.Loadout.Ollie,rail.Build(),flip.Build(),grab.Build()));
    }

    public string EquipBoostedEffect(PlayerController rider, int index)
    {
        var active = SubmoduleCatalog.Actives.ElementAt(index);
        var flip = Host(Flip,new(Stockpile,Family:Grab));
        foreach (var slot in Enum.GetValues<TrickTrigger>())
            flip.Trick.Slots[slot] = new(slot.ToString(),ModuleRarity.Common,active.Id,[]);
        var grab = Host(Grab,new(Handoff,Family:Flip));
        grab.Trick.Slots.Clear();
        var gear = rider.Loadout;
        rider.SetLoadout(new(gear.Ollie,gear.Grind,flip.Build(),grab.Build()));
        return active.Id;
    }
}
