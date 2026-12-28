using Godot;
using System;
using System.Linq;
using System.Text.Json;
using static ModuleType;
using static MineralType;
using static ModuleRarity;

public partial class TrickFixtures
{
    private static void CheckRiderGear()
    {
        static void Check(bool ok, string label)
        {
            if (!ok) throw new InvalidOperationException("Rider gear: " + label);
        }
        var rng = new Random(3103);
        foreach (var mineral in MineralWheel.Order)
        foreach (bool unlocked in new[] { false, true })
        {
            int families = !unlocked && mineral is Cinder or Solar or Umbra ? 1 : 2;
            var pool = PassiveCatalog.Pool(mineral,unlocked);
            Check(pool.Count == 17 + 2*families && pool.Count(p => p.Slot == null) == 5, $"{mineral} eligibility");
            foreach (var slot in RiderGear.Slots)
            {
                var eligible = PassiveCatalog.GearPool(mineral,slot,unlocked).ToArray();
                Check(eligible.Length == (slot == Hull ? 9 : 9 + families) &&
                    eligible.All(p => ReferenceEquals(p,PassiveCatalog.Get(p.Id)) &&
                        (p.Role == SubmoduleRole.Utility || p.Role == RiderGear.Role(slot))), $"{mineral} {slot}");
                foreach (var quality in Enum.GetValues<ModuleRarity>())
                for (int i = 0; i < 16; i++)
                {
                    var item = RiderGear.Roll(slot,mineral,quality,12,rng,unlocked);
                    var gear = item.Gear;
                    Check(item.Trick == null && item.Rolls.Length == 0 && gear.ValidFor(slot,quality) &&
                        gear.Passives.Length == Math.Min(5,1+(int)quality) &&
                        gear.Passives.Count(p => PassiveCatalog.Get(p.Id).Slot == null) == new[] {0,1,1,1,2,2}[(int)quality] &&
                        gear.Passives.All(p => eligible.Contains(PassiveCatalog.Get(p.Id))) &&
                        item.Build().CategoryMinerals.Single() == mineral, $"Roll {quality} {slot} {mineral}");
                }
            }
            for (int i=0;i<80;i++)
            {
                var part = SubmoduleCatalog.Roll(Legendary,mineral,SubmoduleRole.Utility,rng,unlocked);
                Check(part.Passives.All(p => pool.Contains(PassiveCatalog.Get(p.Id))), "submodule unlock");
            }
        }

        Check(Campaign.RiderDrop(0,100,41,false,false) == null, "opener");
        for (int i=0;i<3;i++)
            Check(Campaign.RiderDrop(i+1,100,41,false,false)?.Type == RiderGear.Slots[i], "introductory piece");
        int normal = 0, guardian = 0, attuned = 0;
        for (int seed=0;seed<10000;seed++)
        {
            if (Campaign.RiderDrop(4,100,seed,false,false) is { } early)
            {
                normal++;
                Check(early.Gear.Level == 1 && early.Rarity <= Uncommon, "opening progression");
            }
            if (Campaign.RiderDrop(4,700,seed,true,true) is { } late)
            {
                guardian++;
                if (late.Synergy != null) attuned++;
                Check(late.Gear.Level == 21 && late.Gear.ValidFor(late.Type,late.Rarity), "late progression");
            }
        }
        Check(normal is > 3400 and < 3600 && guardian is > 7400 and < 7600 && attuned is > 100 and < 200, "drop rates");
        var visor = new GearItem("visor",Visor,Common,"Azure Visor",[])
        {
            Gear = new(Azure,11,[new("flip_damage",10)]), Synergy = new(SynergyKind.Attunement,Azure,Family:Visor)
        };
        var copy = JsonSerializer.Deserialize<GearItem>(JsonSerializer.Serialize(visor));
        Check(copy.Gear.ValidFor(Visor,Common) && copy.Synergy.ValidFor(Visor) &&
            !copy.Gear.ValidFor(Hull,Common) && !copy.Gear.ValidFor(Visor,Rare) &&
            !(copy.Gear with { Mineral = Cinder }).ValidFor(Visor,Common), "round trip and slot validation");
        var kit = ModuleGenerator.CreateStarterLoadout().WithModule(copy.Build());
        var ultimate = TrickModule.StarterUltimate().Build();
        var grab = Campaign.FirstGrab(rng).Build();
        var preview = kit.WithModule(ultimate).WithModule(grab,2);
        Check(copy.Synergy.Describe(null,preview).Contains("Inactive · needs Azure") &&
            EquipmentArt.PotentialBonuses(preview,grab) == 0, "Ultimate cannot set up Attunement");
        var grind = TrickModule.CampaignKit().Single(g => g.Type == Grind).Build();
        grind.Trick.Slots[TrickTrigger.OnStart] = new("ice",Common,"ice_aegis",[new("rail_snap",10)]);
        Check(copy.Synergy.Describe(null,kit.WithModule(grind).WithModule(ultimate)).Contains("Inactive · needs Offense"),
            "Ultimate cannot receive Attunement");
        preview = preview.WithModule(grind);
        Check(EquipmentArt.PotentialBonuses(preview,grab) == 1 && EquipmentArt.PotentialBonuses(preview,grind) == 0,
            "Attunement preview across different tricks");
        var chain = new ComboChain();
        chain.Complete(grind,loadout:preview);
        Check(chain.Start(grind).Peak == 0 && chain.Start(grab).Start.Percent == 10 && chain.Start(grab).Peak == 0,
            "Attunement waits for the next matching role");
        chain.Clear();
        var flip = TrickModule.CampaignKit().First(g => g.Type == Flip).Build();
        flip.Trick.Slots[TrickTrigger.OnStart] = new("solar",Legendary,"mirror_coil",
            [new("flip_damage",8),new("flip_trick_speed",12),new("trick_speed",8)]);
        kit = kit.WithModule(flip,1).WithModule(flip,3);
        var stats = new RiderStats();
        stats.Resolve(kit);
        Check(Mathf.IsEqualApprox(stats.FamilyDamage(Flip),.20f) && stats.FamilyDamage(Grab) == 0 &&
            stats.Sources("flip_damage").Count() == 2 && Mathf.IsEqualApprox(stats.TrickSpeed(Flip),.2f) &&
            Mathf.IsEqualApprox(stats.TrickSpeed(Grind),.08f), "shared sources, level scaling and timing");
        chain.Complete(flip,loadout:kit);
        Check(chain.Start(ultimate).Peak == 0 &&
            chain.Start(flip).Complete.Percent == 10, "gear boost");
        chain.Complete(flip,loadout:kit);
        Check(chain.Preview(flip).Peak == 0, "once per combo");
        chain.Clear();
        chain.Complete(flip,loadout:kit);
        Check(chain.Preview(flip).Peak == 10, "reset");
        Check(kit.WithoutGear(Visor).GetModule(Visor) == null && kit.GetModule(Visor) != null, "independent preview");
        var during = TrickTrigger.During;
        var blades = SubmoduleCatalog.Active("halo_blades");
        var board = new GearItem("board",Board,Common,"Solar Board",[]) {
            Gear = new(Solar,1,[new("ultimate_trick_speed",10)]) };
        kit = kit.WithModule(board.Build()).WithModule(ultimate);
        ultimate.Trick.Slots[during] = new("halo",Common,blades.Id,[new("flip_trick_speed",12)]);
        stats.Resolve(kit);
        Check(stats.TimedUltimate && Mathf.IsEqualApprox(blades.TickInterval(Ultimate,stats),.15f/1.1f) &&
            blades.TickInterval(Flip,stats) == .15f && ultimate.Trick.Duration(Ultimate,stats.TrickSpeed(Ultimate)) == 4 &&
            Mathf.IsEqualApprox(stats.TrickSpeed(Flip),.44f), "Ultimate cadence, duration and doubled part");
        ultimate.Trick.Slots[during] = new("contact",Common,"static_discharge",[new("trick_speed",8)]);
        stats.Resolve(kit);
        Check(!stats.TimedUltimate && stats["ultimate_trick_speed"] == .1f, "non-timed Ultimate");
        flip.Trick.Slots[TrickTrigger.OnStart].Rank = 40;
        stats.Resolve(kit);
        Check(stats.TrickSpeed(Flip) == .5f && stats.TrickSpeed(Grind) < .5f, "combined family speed limit");
    }
}
