using Godot;
using System;
using System.Linq;
using System.Text.Json;
using static ModuleType;
using static MineralType;
using static ModuleRarity;

public partial class TrickFixtures
{
    // Use actual rolled parts, including the high kicktails and the larger
    // shoulder fittings, without adding them to the campaign inventory.
    public void DressRider(PlayerController player,int mineral,int rarity)
    {
        if (!GameState.Smoke) return;
        var kit = player.Loadout;
        var random = new Random(816);
        foreach (var slot in RiderGear.Slots)
            kit = kit.WithModule(RiderGear.Roll(slot,(MineralType)mineral,(ModuleRarity)rarity,3,random).Build());
        player.SetLoadout(kit);
    }

    // The same rolled pieces on the inspection stand and on the rider.
    // Parent the samples to the test scene without changing the save or kit.
    public void DisplayGear(Node3D stand,int index,int grade)
    {
        if (!GameState.Smoke) return;
        var parts = new PlaceholderModels();
        var rng = new Random(816);
        var kit = ModuleGenerator.CreateStarterLoadout();
        foreach (var slot in RiderGear.Slots)
        {
            var item = RiderGear.Roll(slot,(MineralType)index,(ModuleRarity)grade,3,rng);
            kit.Wear(item.Build());
            stand.AddChild(parts.GearDrop(item));
        }
        var dressed = new Node3D { Name = "Outfit" };
        stand.AddChild(dressed);
        RiderModel.Display(dressed,parts,kit);
        var module = index switch
        {
            0 => TrickModule.PracticeSample(Flip,0),
            1 => TrickModule.CampaignKit()[0].Build(),
            _ => TrickModule.Starters()[1].Build()
        };
        stand.AddChild(index<3 ? parts.ModuleCase(module,null) :
            parts.ModuleCase(null,module.Trick.Slots[(TrickTrigger)(index-3)]));
    }

    public GrindRail ContactRail(World world,string profile)
    {
        var tile = new LevelTile { Zone = profile switch {
            "Timber" or "Vine" => Biome.Jungle, "Stone" => Biome.Ruins,
            "IceShelf" => Biome.Mountain, "Geode" => Biome.Caves, "Neon" => Biome.City,
            _ => Biome.Industrial } };
        var line = GrindRail.Create();
        line.Width = 400;
        line.Position = new(450,-610);
        line.Rotation = -.09f;
        line.Finish = Enum.Parse<GrindRail.Surface>(profile);
        tile.AddChild(line);
        world.AddChild(tile);
        if (line.RenderedFinish!=line.Finish) throw new InvalidOperationException(profile);
        return line;
    }

    private static void CheckRiderGear()
    {
        static void Check(bool ok, string label)
        {
            if (!ok) throw new InvalidOperationException("Rider gear: " + label);
        }
        var rng = new Random(3103);
        foreach (var stat in PassiveCatalog.All)
        {
            Check(Math.Abs(stat.Weakest) < Math.Abs(stat.Strongest) && stat.RollStrength(stat.Weakest) == 0 &&
                stat.RollStrength(stat.Strongest) == 1, $"{stat.Id} roll direction");
            int previous = 0;
            int steps = (int)((stat.Maximum-stat.Minimum)/stat.Step);
            for (int i=0;i<=steps;i++)
            {
                var value = stat.Weakest + Math.Sign(stat.Strongest)*i*stat.Step;
                int bars = new PassiveRoll(stat.Id,value).Grade;
                Check(bars >= previous && (bars == 1) == (i == 0) && (bars == 5) == (i == steps),
                    $"{stat.Id} meter at {value}");
                previous = bars;
            }
        }
        Check(new PassiveRoll("critical_chance",3).Grade == 3 &&
            new PassiveRoll("life_regen",.4m).Grade == 2 &&
            new PassiveRoll("azure_damage",7.5m).Grade == 4, "intermediate roll grades");
        foreach (var mineral in MineralWheel.Order)
        foreach (bool unlocked in new[] { false, true })
        {
            int families = !unlocked && mineral is Cinder or Solar or Umbra ? 1 : 2;
            var pool = PassiveCatalog.Pool(mineral,unlocked);
            Check(pool.Count == 19 + 2*families && pool.Count(p => p.Slot == null) == 5, $"{mineral} eligibility");
            var flipSlot = mineral switch { Cinder or Umbra => Visor, Solar or Azure => Board, _ => Hull };
            Check(pool.Single(p => p.Id.StartsWith("air_flip_")).Slot == flipSlot, $"{mineral} air flip bonus");
            foreach (var slot in RiderGear.Slots)
            {
                var eligible = PassiveCatalog.GearPool(mineral,slot,unlocked).ToArray();
                Check(eligible.Length == (slot == Hull ? 9 : (slot == Board ? 10 : 9) + families) + (slot == flipSlot ? 1 : 0) &&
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
                Check(PassiveCatalog.FamilyStat(part.Passives[0].Id) &&
                    (unlocked || !part.Passives[0].Id.StartsWith("ultimate_")) &&
                    part.Passives.Skip(1).All(p => pool.Contains(PassiveCatalog.Get(p.Id))), "submodule unlock");
            }
        }

        Check(Campaign.RiderDrop(0,100,41,false,false) == null, "opener");
        var jumps = new System.Collections.Generic.HashSet<string>();
        var jumpStats = new RiderStats();
        for (int i = 0; i < 50; i++)
        {
            var drop = Campaign.Host(180,Ollie,new Random(i));
            var jump = JsonSerializer.Deserialize<GearItem>(JsonSerializer.Serialize(drop)).Build();
            Check(jump.OllieBonus != null && jump.OllieBonus == drop.OllieBonus &&
                PassiveCatalog.ValidOllie(jump.OllieBonus) && jump.Properties.Count == drop.Rolls.Length, "saved Ollie bonus");
            var bonus = jump.OllieBonus;
            jumps.Add(bonus.Id);
            var loadout = new PlayerLoadout(jump,null,null,null);
            jumpStats.Resolve(loadout);
            Check(Mathf.IsEqualApprox(jumpStats[bonus.Id],(float)bonus.Value/100) &&
                jumpStats.Sources(bonus.Id).Single().Mineral == jump.CategoryMinerals[0], "equipped jump");
            jumpStats.Resolve(loadout.WithoutModule(Ollie,0));
            Check(jumpStats[bonus.Id] == 0, "unequipped jump");
        }
        Check(jumps.SetEquals(["ollie_charge","edge_grace","launch_height"]), "jump-specific passive pool");
        var railPart = new SubmoduleItem("old-rail",Legendary,"rail_accelerator",
            [new("grinding_damage",15), new("grind_damage_taken",-12), new("grind_speed",5)]);
        Check(railPart.PassivesFor(Grab).SequenceEqual([new PassiveRoll("grab_damage",12),
                new("grab_trick_speed",12),new("grip_buildup",10)]) &&
            railPart.PassivesFor(Grind).SequenceEqual(railPart.Passives), "three rail bonuses adapt and restore");
        var airPart = new SubmoduleItem("old-air",Legendary,"ice_lance",
            [new("airborne_damage",12), new("air_damage_taken",-12), new("air_acceleration",8)]);
        foreach (var family in SubmoduleCatalog.Families)
        {
            var part = family == Grind ? airPart : railPart;
            var fitted = part.PassivesFor(family).ToArray();
            Check(fitted.DistinctBy(p => p.Id).Count() == 3 &&
                fitted.All(p => PassiveCatalog.Fits(p.Id,family) && PassiveCatalog.Get(p.Id).InRange(p.Value)) &&
                part.PassivesFor(part == airPart ? Flip : Grind).SequenceEqual(part.Passives),
                $"restore three incompatible rolls after fitting to {family}");
        }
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
        Check(stats.Sources("flip_damage").Single(s => s.Host.Gear != null) is { Roll.Value:10, Percent:12 },
            "level-scaled visor retains its base roll");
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
            Mathf.IsEqualApprox(stats["ultimate_charge"],.2f) && Mathf.IsEqualApprox(stats.TrickSpeed(Flip),.2f),
            "Ultimate cadence, duration and doubled adapted part");
        ultimate.Trick.Slots[during] = new("contact",Common,"static_discharge",[new("trick_speed",8)]);
        stats.Resolve(kit);
        Check(!stats.TimedUltimate && stats["ultimate_trick_speed"] == .1f && stats["ultimate_charge"] == .2f, "non-timed Ultimate");
        flip.Trick.Slots[TrickTrigger.OnStart].Rank = 40;
        stats.Resolve(kit);
        Check(stats.TrickSpeed(Flip) == .5f && stats.TrickSpeed(Grind) < .5f, "combined family speed limit");
    }
}
