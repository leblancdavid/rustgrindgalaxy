using Godot;
using System;
using System.Linq;
using System.Collections.Generic;

// Smoke-test fixtures exercise the same gear conversion as a saved drop.
public partial class TrickFixtures : Node
{
    public bool PreparePractice(GameState state)
    {
        if (!GameState.Smoke || state.Data.CampaignVersion != 1 || state.ActiveMission != null) return false;
        var data = state.Data;
        data.CompletedMissionCount = 2;
        data.WorkshopUnlocked = true;
        void Add(int key, ModuleType type, int variant, TrickTrigger trigger, string id, string stat, int tune = 0)
        {
            var trick = new TrickModule { Variant = variant, Tune = tune };
            trick.Slots[trigger] = new($"part-{id}",ModuleRarity.Common,id,[new(stat,SubmoduleCatalog.Passive(stat).Minimum)]);
            data.Inventory.Add(new GearItem(id,type,ModuleRarity.Common,trick.Technique(type).Name,[]) { Trick = trick });
            if (key > 0) data.TrickKeys[key] = id;
        }
        // A faster Indy leaves room for the Shove-it on a short, low jump.
        Add(2,ModuleType.Grab,4,TrickTrigger.OnComplete,"frost_nova","chill_duration",-2);
        Add(3,ModuleType.Flip,4,TrickTrigger.During,"shatter","chill_duration");
        Add(0,ModuleType.Grab,2,TrickTrigger.During,"mirror_coil","trick_speed");
        Add(0,ModuleType.Grab,1,TrickTrigger.During,"prism_beam","target_range",1);
        return state.SaveCampaign();
    }

    // A deterministic spare with an overlapping bonus and a new percentage-point roll.
    public void AddComparisonItems(GameState state)
    {
        if (!GameState.Smoke || state.Data.CampaignVersion != 0 || state.ActiveMission != null) return;
        var rng = new Random(413);
        state.Data.WorkshopUnlocked = true;
        state.Data.Installers = 1;
        state.Data.Inventory.Add(GearItem.Roll(ModuleType.Ollie,new Random(57)) with
            { Id = "ui-ollie", OllieBonus = new("ollie_charge",12) });
        for (int i=0;i<9;i++) state.Data.Inventory.Add(TrickModule.Drop((ModuleType)(1+i%4),2,rng));
        state.Data.Loose.Add(new("ui-part",ModuleRarity.Rare,"ice_lance",
            [new("flip_damage",9),new("projectile_damage_taken",-10)]));
        var ultimate = new TrickModule { Variant = 1 };
        foreach (var trigger in new[] { TrickTrigger.During, TrickTrigger.OnComplete })
            ultimate.Slots[trigger] = new($"ui-guard-{trigger}",ModuleRarity.Common,"hardlight_shield",
                [new PassiveRoll("damage_taken",-6)]) { Rank = 10 };
        ultimate.Slots[TrickTrigger.OnStart] = new("ui-guard",ModuleRarity.Legendary,"hardlight_shield",
            [new PassiveRoll("damage_taken",-6),new PassiveRoll("balance_drift",-10),
             new PassiveRoll("mark_duration",12)]) { Rank = 10 };
        state.Data.Inventory.Add(new GearItem("ui-ult",ModuleType.Ultimate,ModuleRarity.Rare,
            "Supernova",[]) { Trick = ultimate });
        var flip = new TrickModule { Level = 3, Variant = 1 };
        // Install backwards with an empty During socket. The icon still reads Cinder then Solar.
        flip.Slots[TrickTrigger.OnComplete] = new("ui-chain",ModuleRarity.Common,"chain_lightning",
            [new PassiveRoll("critical_chance",4)]);
        flip.Slots[TrickTrigger.OnStart] = new("ui-blast",ModuleRarity.Common,"blast_furnace",
            [new PassiveRoll("explosion_radius",14)]);
        state.Data.Inventory.Add(new GearItem("ui-flip",ModuleType.Flip,ModuleRarity.Uncommon,
            "Double flip",[]) { Trick = flip });
    }

    public bool PrepareChipSwap(GameState state)
    {
        if (!GameState.Smoke || !state.FullKit || state.ActiveMission != null) return false;
        var data = state.Data;
        data.Installers = 1;
        data.Extractors = 2;
        data.RecoveredMinerals[MineralType.Solar] = 6;
        state.FindGear("starter-Flip").Trick.Slots[TrickTrigger.OnStart].Rank = 1;
        data.Loose.Add(new("swap-chain",ModuleRarity.Common,"chain_lightning",[new("critical_chance",3)]));
        data.Loose.Add(new("swap-lance",ModuleRarity.Rare,"ice_lance",
            [new("flip_damage",9),new("projectile_damage_taken",-10)]) { Rank = 2 });
        data.Locked.Add("swap-lance");
        return state.SaveCampaign();
    }

    public void CompleteShipTrip(GameState state)
    {
        if (!OS.GetCmdlineUserArgs().Contains("--mission-smoke")) return;
        state.AwardGear(TrickModule.Drop(ModuleType.Flip, 1, new Random(9)));
        state.CompleteActiveMission(new Dictionary<MineralType, int>(), 36);
    }

    // Test the tightest fit in each cabinet, including cargo below the ship.
    // This is an in-memory display fixture, never saved as a campaign.
    public bool FitDeck(GameState state)
    {
        if (!GameState.Smoke || !state.FullKit || state.ActiveMission != null) return false;
        var data = state.Data;
        data.WorkshopUnlocked = true;
        data.HullLevel = data.OllieLevel = data.MiningShipLevel = GameState.MaxLevel;
        data.Armor = data.Reactor = 3;
        data.ExpeditionDestination = "deck-study";
        data.ExpeditionReadyAt = data.CompletedMissionCount;
        data.ExpeditionYield = state.MiningYield;
        return true;
    }

    // Finalize wrappers for the unloaded scene while Godot's .NET bindings are still alive.
    public void DrainWrappers()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
    }

    public bool CheckWorkshop(GameState state)
    {
        if (!OS.GetCmdlineUserArgs().Contains("--mission-smoke")) return false;
        static void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException(message);
        }
        var rng = new Random(201);
        var cargo = new Random(731);
        foreach (var type in new[] { ModuleType.Grind, ModuleType.Flip, ModuleType.Grab, ModuleType.Ultimate })
        {
            var seen = new HashSet<int>();
            var singles = new HashSet<TrickTrigger>();
            for (int i = 0; i < 200; i++)
            {
                var t = TrickModule.Drop(type, 3, rng).Trick;
                Check(t.Level is >= 2 and <= 4 && t.Slots.Count is >= 1 and <= 3, "Drop level/slots");
                foreach (var drop in new[] { t, Campaign.Host(500,type,cargo).Trick })
                    Check(drop.Slots.Values.Count(s => s.Active.Role == SubmoduleRole.Movement) <= 1,
                        $"One Movement chip per {type}");
                foreach (var part in t.Slots.Values)
                {
                    Check(PassiveCatalog.FamilyStat(part.Passives[0].Id) &&
                        part.Passives.All(p => PassiveCatalog.Fits(p.Id,type)), "Trick-specific rolls");
                    foreach (var other in Enum.GetValues<ModuleType>().Where(SubmoduleCatalog.Supports))
                    {
                        var fitted = part.PassivesFor(other).ToArray();
                        Check(fitted.DistinctBy(p => p.Id).Count() == part.Passives.Length &&
                            fitted.All(p => PassiveCatalog.Fits(p.Id,other) && PassiveCatalog.Get(p.Id).InRange(p.Value)),
                            "Adapted passives stay distinct and in range");
                    }
                }
                if (t.Slots.Count == 1) singles.Add(t.Slots.Keys.Single());
                seen.Add(t.Slots.Count);
                Check(t.Rating(type, 1) > t.Rating(type) && t.Duration(type, 0, 1) > t.Duration(type) &&
                    (type == ModuleType.Ultimate ? t.Duration(type, .2f) == t.Duration(type) :
                        t.Duration(type, .2f) < t.Duration(type)), "Rating and tuning");
            }
            Check(seen.Count == 3 && singles.Count == 3, "Random slot coverage");
        }
        var data = state.Data;
        var doubleFlip = new TrickModule { Variant = 1 };
        var shatter = SubmoduleCatalog.Active("shatter");
        Check(shatter.FlipTicks(doubleFlip.Duration(ModuleType.Flip)) == 2 &&
            shatter.FlipTicks(doubleFlip.Duration(ModuleType.Flip,.08f)) == 1, "A faster flip can skip the second pulse");
        var nose = Campaign.FirstGrab(new Random(731));
        Check(EquipmentArt.TapGrab(TrickModule.PracticeSample(ModuleType.Grab,0)),
            "The temporary Nose grab in Shaft Nine should show TAP");
        Check(EquipmentArt.TapGrab(nose.Build()) &&
            !EquipmentArt.TapGrab((nose with { Synergy = new(SynergyKind.HoldFast) }).Build()),
            "Hold Fast needs grip time even with an empty During socket");
        foreach (var type in new[] { ModuleType.Flip,ModuleType.Grab,ModuleType.Grind })
        {
            var variants = new HashSet<int>();
            var drops = new Random(731);
            for (int i=0;i<500 && variants.Count<TrickModule.Count(type);i++)
            {
                var host = Campaign.Host(200,type,drops);
                if (variants.Add(host.Trick.Variant) && host.Trick.Variant==TrickModule.Count(type)-1)
                    data.Inventory.Add(host);
            }
            Check(variants.Count==TrickModule.Count(type),$"{type} campaign drop coverage");
        }
        var initial = state.Loadout();
        var numbered = Enumerable.Range(1, PlayerLoadout.TrickCount).Select(initial.TrickFor).ToArray();
        var tail = state.FindGear("starter-Tail").Build();
        Check(numbered.Count(m => m.ModuleType == ModuleType.Grab) == 1 &&
            numbered.Count(m => m.ModuleType == ModuleType.Flip) == 2 &&
            initial.GetAllModules().All(m => m.InstanceId != tail.InstanceId), "Two flips, one grab, Tail in storage");
        var sockets = numbered.Append(tail).SelectMany(m => m.Trick.Slots.Values).ToArray();
        Check(sockets.DistinctBy(s => s.ActiveId).Count() == 12 &&
            sockets.DistinctBy(s => s.Mineral).Count() == 6 &&
            sockets.DistinctBy(s => s.Active.Role).Count() == 4 &&
            sockets.SelectMany(s => s.Passives).DistinctBy(p => SubmoduleCatalog.Passive(p.Id).Role).Count() == 4,
            "Starter effects cover every mineral and role");
        var stats = new RiderStats();
        stats.Resolve(state.Loadout());
        Check(Mathf.IsEqualApprox(stats["target_range"], .2f) &&
            state.Loadout().Ultimate.Trick.Rating(ModuleType.Ultimate) == 300, "Ultimate scaling");
        var ultimate = TrickModule.Drop(ModuleType.Ultimate, 3, rng);
        data.Inventory.Add(ultimate);
        state.Equip(ultimate.Build());
        Check(state.Loadout().Ultimate.InstanceId == ultimate.Id &&
            state.Loadout().TrickFor(1).ModuleType == ModuleType.Flip, "Ultimate slot");
        state.Equip(state.FindGear("starter-Ultimate").Build());
        const string rail = "starter-Grind", grab = "starter-Grab";
        const TrickTrigger slot = TrickTrigger.During;
        string Run(GameState.Work op, string id = rail, string loose = "", bool confirm = false) =>
            state.Modify(op, id, slot, loose, confirm);
        var sub = state.FindGear(rail).Trick.Slots[slot];
        Run(GameState.Work.Unlock);
        Run(GameState.Work.Salvage, confirm: true);
        data.Scrap = 20;
        data.RecoveredMinerals[MineralType.Cinder] = 10;
        Run(GameState.Work.LevelUp);
        Check(state.FindGear(rail).Trick.Level == 1 && data.TotalMinerals == 10, "Module upgrades locked");
        state.CraftPart("flamethrower",ModuleType.Grab);
        state.CraftTool(GameState.Work.BuyExtractor);
        Check(data.Loose.Count == 0 && data.Scrap == 20 && data.Extractors == 0, "Foundry locked");
        Check(!data.WorkshopUnlocked && state.FindGear(rail).Trick.Slots.Count == 3, "Tech lock");
        data.CompletedMissionCount = 1;
        Run(GameState.Work.Unlock);
        // The rail already has a Movement finish. Neither fitting a second
        // chip nor replacing a different socket can spend tools.
        var jets = new SubmoduleItem("test-jets",ModuleRarity.Common,"vector_jets",[new("grab_trick_speed",6)]) { Rank = 4 };
        data.Loose.Add(jets);
        var railTrick = state.FindGear(rail).Trick;
        Check(Run(GameState.Work.Swap,rail,jets.InstanceId).Contains("One Movement") &&
            railTrick.Slots[slot] == sub && data.Extractors == 1 && data.Installers == 2, "Conflicting swap");
        railTrick.Slots.Remove(slot);
        Check(Run(GameState.Work.Install,rail,jets.InstanceId).Contains("One Movement") &&
            !railTrick.Slots.ContainsKey(slot) && data.Installers == 2 && data.Loose.Single() == jets,
            "Conflicting install");
        railTrick.Slots[slot] = sub;
        data.Loose.Remove(jets);
        state.CraftPart("ice_lance",ModuleType.Grab);
        state.CraftPart("flamethrower",ModuleType.Ollie);
        state.CraftPart("flamethrower",ModuleType.Ultimate);
        Check(data.Loose.Count == 0 && data.Scrap == 20 && data.TotalMinerals == 10, "Wrong mineral, unsupported and locked trick");
        Run(GameState.Work.Inject);
        Check(sub.Rank == 0, "Wrong mineral");
        data.RecoveredMinerals[MineralType.Solar] = 1;
        Run(GameState.Work.Inject);
        Check(sub.Rank == 0 && data.RecoveredMinerals[MineralType.Solar] == 1, "Insufficient matching minerals");
        data.RecoveredMinerals[MineralType.Solar] += 5;
        Run(GameState.Work.Inject);
        Check(sub.Rank == 1 && sub.Upgraded(sub.Passives[0]) == 6.48m && sub.Strength > 1 &&
            data.RecoveredMinerals[MineralType.Cinder] == 10 && data.RecoveredMinerals[MineralType.Solar] == 0, "Upgrade");
        Run(GameState.Work.Extract);
        Run(GameState.Work.Install, grab, sub.InstanceId);
        Run(GameState.Work.Swap, grab, sub.InstanceId); // No extractor left.
        Run(GameState.Work.Swap, rail, sub.InstanceId); // An empty socket needs Install.
        Run(GameState.Work.Salvage, grab);
        Check(data.Loose.Single() == sub && data.Installers == 2 && state.FindGear(grab).Trick.Slots.Count == 3, "Occupied slot");
        var protectedId = state.FindGear(grab).Trick.Slots[slot].InstanceId;
        data.Favorites.Add(protectedId);
        Check(Run(GameState.Work.Salvage,grab,confirm:true).Contains("protection") &&
            state.FindGear(grab).Trick.Slots[slot].InstanceId == protectedId, "Favorite chip cannot be salvaged");
        data.Favorites.Remove(protectedId);
        Check(Run(GameState.Work.Salvage,grab,confirm:true).Contains("Unequip") &&
            state.FindGear(grab).Trick.Slots[slot].InstanceId == protectedId, "Equipped chip cannot be scrapped");
        state.Unequip(state.Loadout().TrickFor(2),2);
        Run(GameState.Work.Salvage, grab, confirm: true);
        Run(GameState.Work.Install, grab, sub.InstanceId);
        state.Equip(state.FindGear(grab).Build(),2);
        Check(data.Loose.Count == 0 && data.Installers == 1 && data.Extractors == 0, "Transfer costs");
        Check(sub.PassivesFor(ModuleType.Grab).Single().Id == "grab_trick_speed" &&
            sub.PassivesFor(ModuleType.Grind).Single() == new PassiveRoll("grind_speed",6), "Transfer keeps original roll");
        data.Tuners = 1;
        Run(GameState.Work.Power);
        Run(GameState.Work.Speed);
        Check(state.FindGear(rail).Trick.Tune == 1 && data.Tuners == 0, "Tuner");
        data.RecoveredMinerals[MineralType.Azure] = 4;
        state.CraftPart("flamethrower",ModuleType.Grab);
        state.CraftTool(GameState.Work.BuyTuner);
        Check(data.Scrap == 1 && data.TotalMinerals == 0 && data.Tuners == 1 && data.Loose.Single().Received == 1,
            "Craft matching part and mixed-mineral tuner");
        var module = state.FindGear(rail).Trick;
        var preview = module.Rating(ModuleType.Grind,level:2);
        var time = module.Duration(ModuleType.Grind);
        data.RecoveredMinerals[MineralType.Azure] = 9;
        Run(GameState.Work.LevelUp);
        Check(module.Level == 1 && data.TotalMinerals == 9 && data.Scrap == 1, "No scrap substitution for modules");
        data.RecoveredMinerals[MineralType.Cinder] = 5;
        Run(GameState.Work.LevelUp); // Upgrading is independent of the empty During socket.
        Check(module.Level == 2 && module.Tune == 1 && module.Duration(ModuleType.Grind) == time &&
            module.Rating(ModuleType.Grind) == preview && module.Slots.Values.All(c => c.Rank == 0) &&
            data.RecoveredMinerals[MineralType.Azure] == 0 && data.TotalMinerals == 4, "Main module purchase and preview");
        data.RecoveredMinerals[MineralType.Cinder] = 0;
        data.RecoveredMinerals[MineralType.Lumen] = 16; // Tail grab and its During chip.
        var flip = TrickModule.Drop(ModuleType.Flip, 2, rng);
        flip.Trick.Variant = 2;
        data.Inventory.Add(flip);
        state.Equip(flip.Build(), 2);
        state.Equip(flip.Build(), 3);
        var loadout = state.Loadout();
        Check(loadout.TrickFor(2).InstanceId == flip.Id && loadout.TrickFor(3).InstanceId == flip.Id &&
            loadout.GetAllModules().Count() == 5, "Flip assignment counts each physical item once");
        var old = GearItem.Roll(ModuleType.Grind);
        data.Inventory.Add(old);
        var jump = GearItem.Roll(ModuleType.Ollie,new Random(731)) with { Id = "new-jump" };
        data.Inventory.Add(jump with { Id = "legacy-jump", OllieBonus = null });
        data.Inventory.Add(jump);
        state.Equip(jump.Build());
        // Reverse insertion order in an old save. Trigger order decides which
        // stays installed; the loose chip keeps its rank, ID and protection.
        var oldGrab = Campaign.FirstGrab(new Random(731)) with { Id = "old-grab" };
        oldGrab.Trick.Slots.Clear();
        oldGrab.Trick.Slots[TrickTrigger.OnComplete] = jets;
        oldGrab.Trick.Slots[TrickTrigger.OnStart] = jets with { InstanceId = "test-lift", ActiveId = "blast_lift" };
        data.Locked.Add(jets.InstanceId);
        data.Inventory.Add(oldGrab);
        state.Equip(old.Build());
        return state.SaveError == "";
    }

    public bool CheckReload(GameState state)
    {
        var transferred = state.FindGear("starter-Grab").Trick.Slots[TrickTrigger.During];
        var legacy = state.Loadout().Grind;
        var jump = state.Loadout().Ollie;
        var previous = state.FindGear("legacy-jump").Build();
        return state.SaveError == "" && legacy.Properties.Count > 0 && legacy.Trick != null &&
            jump.InstanceId == "new-jump" && jump.OllieBonus == GearItem.Roll(ModuleType.Ollie,new Random(731)).OllieBonus &&
            previous.OllieBonus == null && previous.Properties.Select(p => (p.PropertyId,p.BaseRollValue,p.RefinementLevel))
                .SequenceEqual(jump.Properties.Select(p => (p.PropertyId,p.BaseRollValue,p.RefinementLevel))) &&
            new[] { ModuleType.Flip,ModuleType.Grab,ModuleType.Grind }.All(type =>
                state.Data.Inventory.Any(g => g.Type==type && g.Trick?.Variant==TrickModule.Count(type)-1
                    && g.Name==g.Trick.Technique(type).Name)) &&
            transferred.Rank == 1 && transferred.InstanceId == "starter-Grind-During" &&
            transferred.PassivesFor(ModuleType.Grab).Single().Id == "grab_trick_speed" &&
            transferred.PassivesFor(ModuleType.Grind).Single() == new PassiveRoll("grind_speed",6) &&
            state.FindGear("old-grab").Trick.Slots.Single().Value.InstanceId == "test-lift" &&
            state.Data.Loose.Single(s => s.InstanceId == "test-jets") is { ActiveId:"vector_jets", Rank:4 } &&
            state.Data.Locked.Contains("test-jets") &&
            state.Data.Loose.Single(s => s.InstanceId != "test-jets").PassivesFor(ModuleType.Flip).Single() == new PassiveRoll("flip_damage",6) &&
            state.Loadout().TrickFor(2).Trick.Variant == 2 && state.FindGear("starter-Grind").Trick is { Tune:1, Level:2 };
    }

    public bool ReplaceMovement(GameState state)
    {
        if (!GameState.Smoke) return false;
        var data = state.Data;
        data.Extractors = data.Installers = 1;
        var slot = TrickTrigger.OnStart;
        state.Modify(GameState.Work.Swap,"old-grab",slot,"test-jets");
        return state.SaveError == "" && data.Extractors == 0 && data.Installers == 0 &&
            state.FindGear("old-grab").Trick.Slots[slot] is { InstanceId:"test-jets", Rank:4 } &&
            data.Loose.Any(p => p.InstanceId == "test-lift") && data.Loose.All(p => p.InstanceId != "test-jets");
    }

    public void EquipSocketTest(PlayerController player)
    {
        var loadout = new GameData().StarterTricks.DistinctBy(g => g.Type).ToDictionary(g => g.Type, g => g.Build());
        var grind = loadout[ModuleType.Grind];
        var flip = loadout[ModuleType.Flip];
        var grab = loadout[ModuleType.Grab];
        SubmoduleItem Item(string id, string stat, int value) => new(id, ModuleRarity.Common, id, new[] { new PassiveRoll(stat, value) });
        grind.Trick.Slots[TrickTrigger.OnComplete] = Item("frost_nova", "rail_snap", 8);
        flip.Trick.Slots[TrickTrigger.OnComplete] = Item("afterburner", "ground_acceleration", 6);
        grab.Trick.Slots[TrickTrigger.OnStart] = Item("chain_lightning", "rail_snap", 8);
        grab.Trick.Slots[TrickTrigger.During] = Item("mirror_coil", "trick_speed", 8);
        player.SetLoadout(new PlayerLoadout(player.Loadout.Ollie, grind, flip, grab, loadout[ModuleType.Ultimate]));
    }

    public void EquipDefenseTest(PlayerController player)
    {
        var gear = ModuleGenerator.CreateStarterLoadout();
        var grab = (TrickModule.Starters().First(g => g.Type == ModuleType.Grab) with { Id = "defense-probe" }).Build();
        var slots = grab.Trick.Slots;
        slots.Clear();
        slots[TrickTrigger.OnStart] = new("repair", ModuleRarity.Common, "repair_nanites",
            new[] { new PassiveRoll("healing_received", 10) });
        slots[TrickTrigger.During] = new("mirror", ModuleRarity.Common, "mirror_coil",
            new[] { new PassiveRoll("cooldown_time", -6) });
        // Key 2 keeps the legacy Shield Hold. It must not intercept key 3's reflection.
        gear.BindTrick(3, grab);
        player.SetLoadout(gear);
    }

    public bool IndependentCooldowns(PlayerController player)
    {
        float repair = player.Cooldown("repair_nanites"), mirror = player.Cooldown("mirror_coil");
        GD.Print($"Cooldowns: repair {repair}, mirror {mirror}, reduction {player.Stats["cooldown_time"]}");
        return repair is > 4 and < 4.7f && mirror is > .55f and <= .706f && player.Cooldown("heat_screen") == 0;
    }

    public string[] OffenseIds() => SubmoduleCatalog.Actives
        .Where(a => a.Role == SubmoduleRole.Offense).Select(a => a.Id).ToArray();

    // Exercise the same preset trims as the menu without writing a test preference.
    public void ListenWith(int preset)
    {
        if (!GameState.Smoke) return;
        var settings = GetNode<GameState>("/root/GameState").Settings;
        settings.Preset = (ListeningPreset)preset;
        settings.ApplyMix();
    }

    public void StyleToggle(PlayerController rider,bool toggle)
    {
        if (GameState.Smoke) rider.GetNode<GameState>("/root/GameState").Settings.ToggleStyle = toggle;
    }

    public void MomentumBoard(PlayerController rider,string stat)
    {
        if (!GameState.Smoke) return;
        var kit = rider.Loadout!.WithoutGear(ModuleType.Board);
        if (stat != "") kit = kit.WithModule(TestGear(stat));
        rider.SwapLoadout(kit);
    }

    private static ModuleInstance TestGear(string stat)
    {
        var def = PassiveCatalog.Get(stat);
        var slot = def.Slot!.Value;
        var item = new GearItem($"test-{slot}",slot,ModuleRarity.Common,$"Test {slot}",[])
        {
            Gear = new RiderGear(def.Minerals[0],1,[new(stat,def.Maximum < 0 ? def.Minimum : def.Maximum)])
        };
        if (!item.Gear.ValidFor(slot,item.Rarity)) throw new InvalidOperationException(stat);
        return item.Build();
    }

    public void AirFlipGear(PlayerController rider)
    {
        if (!GameState.Smoke) return;
        rider.SwapLoadout(rider.Loadout!.WithModule(TestGear("air_flip_damage"))
            .WithModule(TestGear("air_flip_speed")).WithModule(TestGear("air_flip_guard")));
    }

    public void TuneBoard(PlayerController rider)
    {
        if (!GameState.Smoke) return;
        var kit = TrickModule.CampaignKit();
        var flip = kit.Single(g => g.Type == ModuleType.Flip);
        flip.Trick.Slots[TrickTrigger.OnComplete] = new("test-critical",ModuleRarity.Common,"ice_lance",
            [new PassiveRoll("critical_chance",60)]);
        rider.ConfigureRider(rider.Loadout!.WithModule(flip.Build()),
            new GameData { CampaignVersion = 1, HullLevel = 5, OllieLevel = 5 });
    }

    public void FitBoard(PlayerController rider, int level)
    {
        if (!GameState.Smoke) return;
        var kit = rider.Loadout!;
        rider.SetLoadout(level == 0 ? kit.WithoutGear(ModuleType.Board) :
            kit.WithModule(RiderGear.Roll(ModuleType.Board, MineralType.Solar, ModuleRarity.Common, level, new Random(731)).Build()));
    }

    public void EquipGuard(PlayerController player, string id, string held, bool armored) =>
        EquipGrab(player,id,held,"",armored);

    public void EquipGrabPair(PlayerController rider, string first, string second, bool onFinish, int level)
    {
        if (!GameState.Smoke) return;
        var kit = rider.Loadout!;
        for (int key = 1; key <= 2; key++)
        {
            var grab = new TrickModule { Variant = key+1, Level = level };
            var trigger = key == 1 && onFinish ? TrickTrigger.OnComplete : TrickTrigger.OnStart;
            grab.Slots[trigger] = new($"pair-chip-{key}",ModuleRarity.Common,key == 1 ? first : second,[]);
            var host = new GearItem($"pair-{key}",ModuleType.Grab,ModuleRarity.Common,
                grab.Technique(ModuleType.Grab).Name,[]) { Trick = grab };
            kit = kit.WithModule(host.Build(),key);
        }
        rider.SwapLoadout(kit);
    }

    public void EquipLiftUltimate(PlayerController rider)
    {
        if (!GameState.Smoke) return;
        var item = TrickModule.StarterUltimate(fullKit:true);
        item.Trick.Slots[TrickTrigger.OnStart] = new("ult-lift",ModuleRarity.Common,"blast_lift",[]);
        rider.SwapLoadout(rider.Loadout!.WithModule(item.Build()));
    }

    public void EquipEvasiveOllie(PlayerController rider)
    {
        if (!GameState.Smoke) return;
        var lift = ModulePropertyCatalog.GetDefinition(ModuleType.Ollie,MineralType.Solar,ModuleVariantType.Defensive);
        var jump = new ModuleInstance("jump-evade",ModuleType.Ollie,ModuleRarity.Rare,[new(lift.Id,1.4f)],"Solar Ollie");
        rider.SwapLoadout(rider.Loadout!.WithModule(jump));
    }

    public void EquipGrindChannel(PlayerController player, string id)
    {
        if (!GameState.Smoke) return;
        var rail = TrickModule.CampaignKit().Single(g => g.Type == ModuleType.Grind);
        rail.Trick.Slots.Clear();
        rail.Trick.Slots[TrickTrigger.During] = new("rail-test",ModuleRarity.Common,id,[]);
        var kit = player.Loadout!.WithModule(rail.Build());
        // The test Overclock has no bonus to charge earned.
        if (id == "dynamo") kit = kit.WithModule(TrickModule.StarterUltimate(fullKit:true).Build());
        player.SetLoadout(kit);
    }

    public void BoostGrip(PlayerController player)
    {
        if (!GameState.Smoke) return;
        var kit = player.Loadout!;
        kit.TrickFor(2)!.Trick.Slots[TrickTrigger.OnComplete] =
            new("grip-test",ModuleRarity.Common,"relay",[new("grip_buildup",20)]);
        player.SetLoadout(kit);
    }

    public void RebindFirst(PlayerController player,bool grab)
    {
        if (!GameState.Smoke) return;
        var kit = player.Loadout!;
        player.SwapLoadout(kit.WithModule(kit.TrickFor(grab ? 2 : 3)!,1));
    }

    // Base campaign power. Only the contact test adds passive defenses.
    public void EquipGrab(PlayerController player, string id, string held, string complete, bool armored)
    {
        var kit = TrickModule.CampaignKit();
        // Keep the other bindings for replay and defense checks, but neutralize their passives.
        foreach (var host in kit)
            host.Trick.Slots = host.Trick.Slots.ToDictionary(p => p.Key, p => p.Value with { Passives = [] });
        var grab = TrickModule.Starters().First(g => g.Type==ModuleType.Grab);
        grab.Trick.Slots.Clear();
        if (id!="") grab.Trick.Slots[TrickTrigger.OnStart] = new("guard",ModuleRarity.Common,id,[]);
        if (held!="") grab.Trick.Slots[TrickTrigger.During] = new("held",ModuleRarity.Common,held,
            armored ? [new PassiveRoll("contact_damage_taken",-10),new PassiveRoll("knockback_received",-20)] : []);
        if (complete!="") grab.Trick.Slots[TrickTrigger.OnComplete] = new("finish",ModuleRarity.Common,complete,[]);
        var ollie = player.Loadout?.Ollie ?? GetNode<GameState>("/root/GameState").BasicJump();
        player.ConfigureRider(new PlayerLoadout(ollie,
            kit.Single(g => g.Type==ModuleType.Grind).Build(),
            kit.Single(g => g.Type==ModuleType.Flip).Build(),grab.Build()),new GameData { CampaignVersion = 1 });
    }

    public void ShootAt(PlayerController player, EnemyBase shooter, int damage)
    {
        var bullet = GD.Load<PackedScene>("res://scenes/projectiles/BulletProjectile.tscn").Instantiate<BulletProjectile>();
        shooter.GetParent().AddChild(bullet);
        bullet.Shooter = shooter;
        bullet.Initialize(shooter.GlobalPosition,shooter.GlobalPosition.DirectionTo(player.GlobalPosition+Vector2.Up*16),
            285,damage);
    }

    public float Recoil(CombatFeedback feedback, PlayerController player) => feedback.Reaction(player).Length();

    public bool UtilityApplied(Node2D target) => target is ShockHazard { Suppressed: >0 } or EnemyBase { Tagged: >0 };

    public string EquipEffect(PlayerController player, int index)
    {
        var active = SubmoduleCatalog.Actives.ElementAt(index);
        var stat = SubmoduleCatalog.PassivePool(active.Mineral)[0];
        var flip = TrickModule.Starters().First(g => g.Type == ModuleType.Flip);
        foreach (var slot in Enum.GetValues<TrickTrigger>())
            flip.Trick.Slots[slot] = new($"probe-{slot}", ModuleRarity.Common, active.Id,
                new[] { new PassiveRoll(stat.Id, stat.Minimum) });
        var old = player.Loadout;
        player.SetLoadout(new PlayerLoadout(old.Ollie, old.Grind, flip.Build(), old.TrickFor(2), old.Ultimate));
        return active.Id;
    }

    public int Forms(string family) => TrickModule.Count(Enum.Parse<ModuleType>(family));

    public Vector4 ArmAngles(MissionView3D view, PlayerController rider)
    {
        var frame = view.Rider.Record(rider);
        return new(frame.Left.Arm,frame.Right.Arm,frame.Left.Wrist,frame.Right.Wrist);
    }

    public bool CheckJet(MissionView3D view, int turn)
    {
        var rider = view.Rider;
        var pack = rider.Frame.GetNode<Node3D>("Torso/Pack");
        var mesh = view.GetNode<MeshInstance3D>("AttackGeometry").Mesh;
        if (rider.JetPower<=.04f || mesh.GetSurfaceCount()==0) return false;
        var vertices = mesh.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        for (int side=-1;side<=1;side+=2)
        {
            var (start,bend,end) = rider.SteeringJet(side);
            var root = pack.ToLocal(start);
            var control = pack.ToLocal(bend)-root;
            var tip = pack.ToLocal(end)-root;
            // Both tapered tips must be present at the ports' actual depth.
            if (root.DistanceTo(new(-22.5f,-1.5f,side*3.5f))<.01f &&
                control.X<0 && control.X>tip.X && Mathf.Abs(control.Y)<.01f &&
                tip.Y*turn*rider.FacingSide<=.001f && tip.Length()<=13 &&
                vertices.Any(v=>v.DistanceTo(end)<.01f)) continue;
            GD.Print($"Pack jet {side}: root {root}, bend {control}, tip {tip}, thrust {rider.JetPower}");
            return false;
        }
        return true;
    }

    public bool CheckOrigin(MissionView3D view, EnemyBase target)
    {
        var model = view.Rider;
        var camera = view.GetViewport().GetCamera3D();
        var aim = PlayerController.AimPoint(target);
        int hand = model.GripHand>=0 ? 1-model.GripHand : (aim.X-model.Position.X)*model.Facing<0 ? 0 : 1;
        var origin = model.BothHands ? model.SuitEmitter(aim) : model.Palm(hand);
        // The center vertex of the muzzle glow must land on the actual joint.
        var at = camera.UnprojectPosition(origin);
        var mesh = view.GetNode<MeshInstance3D>("AttackGeometry").Mesh;
        var vertices = mesh.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        return vertices.Any(v=>camera.UnprojectPosition(v).DistanceTo(at)<.05f);
    }

    public float EquipForm(PlayerController rider, string family, int variant, bool cast)
    {
        var type = Enum.Parse<ModuleType>(family);
        var kit = TrickModule.Starters().DistinctBy(g => g.Type).ToDictionary(g => g.Type);
        var gear = kit[type];
        gear.Trick.Variant = variant;
        var form = gear.Trick.Technique(type);
        kit[type] = gear with { Name = form.Name };
        string label = EquipmentArt.SlotName(kit[type].Build());
        if (GameUi.Body.GetStringSize(label,fontSize:11).X>60 ||
            GameUi.Body.GetStringSize(label,fontSize:label.Length>10 ? 12 : 14).X>74 ||
            GameUi.Body.GetStringSize(form.Name,fontSize:14).X>138)
            throw new InvalidOperationException($"Technique label overflows its slot: {form.Name}");
        gear.Trick.Slots.Clear();
        if (cast)
            gear.Trick.Slots[TrickTrigger.During] = new("grip-cast",ModuleRarity.Common,"prism_beam",
                new[] { new PassiveRoll("target_range",10) });
        rider.SetLoadout(new PlayerLoadout(rider.Loadout.Ollie,kit[ModuleType.Grind].Build(),
            kit[ModuleType.Flip].Build(),kit[ModuleType.Grab].Build()));
        return gear.Trick.Duration(type,rider.Stats.TrickSpeed(type));
    }

    public bool CheckGrip(MissionView3D view,PlayerController rider) => CheckGripFrom(view,rider,rider.RideFacing);

    public bool CheckGripFrom(MissionView3D view,PlayerController rider,int initialFacing)
    {
        var model = view.Rider;
        var pose = rider.VisualForm(ModuleType.Grab).Grip;
        bool Contact(int hand,float x,float z) =>
            model.Fingertips(hand).DistanceTo(model.GripPoint(x*initialFacing,z))<.05f;
        return rider.Grip==1 && model.GripHand==pose.Hand && Contact(pose.Hand,pose.X,pose.Z)
            && (pose.OtherX is not float x || model.BothHands && Contact(1-pose.Hand,x,pose.OtherZ));
    }

    public bool GrindLightAligned(MissionView3D view,OmniLight3D lamp)
    {
        var camera = view.GetViewport().GetCamera3D();
        var point = camera.UnprojectPosition(view.Rider.GrindContact);
        return camera.UnprojectPosition(lamp.GlobalPosition).DistanceTo(point)<.05f;
    }

    public bool CheckGrind(MissionView3D view,MeshInstance3D cap)
    {
        var vertex = view.GetNode<MeshInstance3D>("EnergyBoard").Mesh.GetFaces();
        // Check against the rendered box in cap space, including its depth and slope.
        var deck = cap.GlobalTransform.AffineInverse()*view.Rider.BoardPose;
        float bottom = float.PositiveInfinity;
        foreach (var v in vertex)
        {
            var p = deck*v;
            if (Mathf.Abs(p.X)<=.5f && Mathf.Abs(p.Z)<=.5f) bottom = Mathf.Min(bottom,p.Y);
        }
        return Mathf.Abs(bottom-.5f)*cap.Scale.Y<.05f;
    }

    public bool CheckSubmodules()
    {
        static void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException(message);
        }

        Check(SubmoduleCatalog.Actives.Count == 72 && PassiveCatalog.All.Count == 116 &&
            PassiveCatalog.All.Sum(p => p.Minerals.Count) == 138, "Shared catalog size");
        CheckRiderGear();
        var random = new Random(42);
        foreach (var active in SubmoduleCatalog.Actives)
        {
            foreach (var trigger in Enum.GetValues<TrickTrigger>())
            {
                Check(!string.IsNullOrWhiteSpace(active.Describe(trigger)), active.Id);
                string range = EquipmentArt.AttackRange(active,trigger,ModuleType.Flip,new RiderStats());
                Check((range.Length > 0) == (active.Role == SubmoduleRole.Offense), $"Attack reach: {active.Id}");
            }
            if (active.Mode == DuringMode.Pulse) Check(active.IntervalSeconds > 0, active.Id);
            if (active.Mode == DuringMode.Distance) Check(active.DistancePixels > 0, active.Id);
            Check((EquipmentArt.AttackTiming(active,ModuleType.Flip,.5f).Length > 0) ==
                (active.Role == SubmoduleRole.Offense), $"Attack timing: {active.Id}");
        }
        string Reach(string id,TrickTrigger slot,ModuleType type = ModuleType.Flip) =>
            EquipmentArt.AttackRange(SubmoduleCatalog.Active(id),slot,type,new RiderStats());
        Check(Reach("gravity_well",TrickTrigger.OnComplete).StartsWith("Ranged") &&
            Reach("gravity_well",TrickTrigger.During).Contains("2.25 m ahead · 3.6 m radius"), "Well placement");
        Check(Reach("halo_blades",TrickTrigger.OnStart).Contains("17.25 m") &&
            Reach("halo_blades",TrickTrigger.During,ModuleType.Ultimate).Contains("4.14 m"), "Blade reach");
        Check(Reach("prism_beam",TrickTrigger.During).Contains("20.7 m") &&
            Reach("frost_nova",TrickTrigger.OnStart).Contains("5 m") &&
            Reach("caustic_wake",TrickTrigger.OnComplete).Contains("4 m wide"), "Offense ranges");
        Check(Reach("void_rupture",TrickTrigger.OnComplete).Contains("4 m") &&
            Reach("void_rupture",TrickTrigger.During).Contains("1.5 m"), "Rupture reach");
        float grabDuration = TrickModule.Technique(ModuleType.Grab,0).Seconds;
        Check(Reach("velocity_cannon",TrickTrigger.During,ModuleType.Grab).StartsWith("Grip") &&
            EquipmentArt.AttackTiming(SubmoduleCatalog.Active("velocity_cannon"),ModuleType.Grab,grabDuration) == "Every 5 m of travel" &&
            !Reach("velocity_cannon",TrickTrigger.OnStart).Contains("Every"), "Cannon charge");
        Check(EquipmentArt.AttackTiming(SubmoduleCatalog.Active("static_discharge"),ModuleType.Grab,grabDuration) ==
            "Once per enemy on contact", "Repeated contact does not count as a timed pulse");
        var lance = SubmoduleCatalog.Active("ice_lance");
        Check(EquipmentArt.AttackTiming(lance,ModuleType.Grab,grabDuration).Contains("0.3s") &&
            EquipmentArt.AttackTiming(lance,ModuleType.Grind,.3f).Contains("0.4s") &&
            lance.TickInterval(ModuleType.Flip) == .75f && lance.PulseStrength(ModuleType.Flip) == .8f &&
            lance.TickInterval(ModuleType.Ultimate) == .75f && lance.PulseStrength(ModuleType.Ultimate) == .8f,
            "Pulse timing and strength by host");
        foreach (var type in new[] { ModuleType.Grab, ModuleType.Grind })
            Check(SubmoduleCatalog.Active("shatter").TickInterval(type) == .65f &&
                SubmoduleCatalog.Active("shatter").PulseStrength(type) == .8f &&
                SubmoduleCatalog.Active("smelter").TickInterval(type) == .75f &&
                SubmoduleCatalog.Active("prism_beam").TickInterval(type) == .15f, "Special channel intervals");
        foreach (var active in SubmoduleCatalog.Actives)
            Check(EquipmentArt.PartIcon(active).GetWidth() > 0,active.Name);
        var names = new HashSet<string>();
        foreach (var type in SubmoduleCatalog.Families)
        for (int i=0;i<TrickModule.Count(type);i++)
        {
            var form = TrickModule.Technique(type,i);
            var icon = EquipmentArt.TechniqueIcon(type,i);
            Check(icon.GetWidth() > 0 && icon == EquipmentArt.TechniqueIcon(type,i),form.Name);
            var item = new ModuleInstance(form.Name,type,ModuleRarity.Common,[],form.Name) { Trick = new() { Variant = i } };
            string caption = EquipmentArt.BagName(item);
            Check(names.Add(caption) && GameUi.Body.GetStringSize(caption,fontSize:11).X <= 53,
                $"Bag caption: {form.Name} ({caption})");
            string motion = item.Trick.MotionLabel(type);
            Check((motion.Length > 0) == (type != ModuleType.Ultimate) && GearItem.Describe(item).Contains(motion) &&
                GameUi.Body.GetStringSize(motion,fontSize:14).X <= 238,$"Inspector: {form.Name}");
        }
        var chip = new SubmoduleItem("chip",ModuleRarity.Epic,"purge",[]);
        for (int level = 0; level <= 40; level++)
        {
            var badge = new EquipmentArt.LevelBadge(chip with { Rank = level });
            Check(badge.Text == level.ToString() && badge.Quality == chip.Quality, $"Cumulative chip level {level}");
        }
        Check(new EquipmentArt.LevelBadge(chip with { Rank = 41 }) is { Quality: ModuleRarity.Epic, Text: "★" } &&
            new EquipmentArt.LevelBadge(chip with { Rank = 540 }) is { Level: 540, Text: "★" } &&
            (chip with { Rank = 540 }).LevelLabel == "Level 540 · Chromatic 500","Chromatic star and exact levels");
        var jump = new ModuleInstance("jump",ModuleType.Ollie,ModuleRarity.Rare,[],"Ollie");
        Check(new EquipmentArt.LevelBadge(jump).Text == "" && EquipmentArt.BagName(jump) == "",
            "Jump has no item level or type caption");
        foreach (var slot in RiderGear.Slots)
            Check(EquipmentArt.BagName(RiderGear.Roll(slot,MineralType.Solar,ModuleRarity.Common,1,new Random(731)).Build()) == "",
                $"Icon only: {slot}");
        var adaptive = chip with { Passives = [new("grab_damage",9),new("grab_trick_speed",9)], Rank = 1 };
        Check(adaptive.Describe().Contains("Trick damage: 9.72%") && adaptive.Describe().Contains("Trick speed: 9.72%") &&
            adaptive.Describe(ModuleType.Grind).Contains("Grind completion speed: 16.2%") &&
            adaptive.Describe(ModuleType.Ultimate).Contains("Ultimate charge earned: 17.28%"), "Loose rolls and fitted bonuses");
        Check(PassiveCatalog.Get("trick_speed").LooseStat == "General trick speed" &&
            PassiveCatalog.Get("ultimate_charge").LooseStat == "Ultimate charge earned", "Distinct speed and charge rolls");
        Check(new EquipmentArt.LevelBadge(ModuleRarity.Common,41).Text == "41" &&
            new EquipmentArt.LevelBadge(ModuleRarity.Common,100).Text == "99+","Only chips reach Chromatic");
        Check(new EquipmentArt.LevelBadge(TrickModule.StarterUltimate().Build()) ==
            new EquipmentArt.LevelBadge(ModuleRarity.Legendary,1),"Level independent of quality");
        foreach (var passive in SubmoduleCatalog.Passives)
        {
            Check(passive.Step > 0 && passive.Maximum >= passive.Minimum &&
                (passive.Maximum - passive.Minimum) % passive.Step == 0, passive.Id);
            if (passive.DamageFilter != DamageType.None)
                Check(passive.Minimum == 4.5m && passive.Maximum == 9m && passive.Step == 1.5m, passive.Id);
        }
        foreach (var mineral in Enum.GetValues<MineralType>())
        foreach (var role in Enum.GetValues<SubmoduleRole>())
        {
            var observed = new HashSet<string>();
            foreach (var quality in Enum.GetValues<ModuleRarity>())
            for (int i = 0; i < 24; i++)
            {
                var item = SubmoduleCatalog.Roll(quality, mineral, role, random);
                Check(item.Mineral == mineral && item.Active.Role == role, item.ActiveId);
                Check(item.Passives.Length == 1 + (int)quality / 2 &&
                    item.Passives.DistinctBy(p => p.Id).Count() == item.Passives.Length, item.ActiveId);
                Check(PassiveCatalog.FamilyStat(item.Passives[0].Id), "Loose drop must adapt to the trick");
                foreach (var roll in item.Passives.Skip(1))
                {
                    var stat = SubmoduleCatalog.Passive(roll.Id);
                    Check(stat.Accepts(mineral,roll.Value), stat.Id);
                }
                foreach (var type in SubmoduleCatalog.Families)
                {
                    var fitted = item.PassivesFor(type).ToArray();
                    Check(fitted.All(p => PassiveCatalog.Fits(p.Id,type)) &&
                        fitted.DistinctBy(p => p.Id).Count() == item.Passives.Length, "Loose part fits every family");
                    observed.Add(fitted[0].Id);
                }
            }
            Check(observed.Count == (role == SubmoduleRole.Offense ? 8 : 4), $"Family coverage for {mineral} {role}");
        }
        var flame = new SubmoduleItem("example1", ModuleRarity.Rare, "flamethrower",
            new PassiveRoll[] { new("all_damage", 5), new("max_life", 8) });
        var coil = new SubmoduleItem("example2", ModuleRarity.Legendary, "mirror_coil",
            new PassiveRoll[] { new("solar_damage", 7.5m), new("dodge", 3), new("grind_speed", 7) });
        Check(flame.Active.Mode == DuringMode.Continuous && coil.Active.Mode == DuringMode.Reactive, "Example modes");
        var installed = flame.Passives.Concat(coil.Passives);
        foreach (var type in Enum.GetValues<DamageType>())
            Check(SubmoduleCatalog.BaseDamageMultiplier(installed, type) ==
                (type == DamageType.Shock ? 1.125m : 1.05m), $"Incorrect {type} multiplier");
        var starters = TrickModule.Starters().DistinctBy(g => g.Type).ToDictionary(g => g.Type, g => g.Build());
        foreach (var host in starters.Values)
            foreach (var slot in Enum.GetValues<TrickTrigger>())
                host.Trick.Slots[slot] = coil with { InstanceId = $"{host.InstanceId}-{slot}", Rank = 10 };
        var stats = new RiderStats();
        stats.Resolve(new PlayerLoadout(ModuleGenerator.CreateStarterLoadout().Ollie, starters[ModuleType.Grind],
            starters[ModuleType.Flip], starters[ModuleType.Grab], starters[ModuleType.Ultimate]));
        Check(stats["dodge"] == .35f, "Aggregate dodge cap");
        Check(stats.Sources("dodge").Count() == 12 && Mathf.IsEqualApprox(stats.Raw("dodge"), .81f), "Uncapped sources");
        var baseGear = ModuleGenerator.CreateStarterLoadout();
        var test = new PlayerLoadout(baseGear.Ollie, baseGear.Grind, starters[ModuleType.Flip], baseGear.GetModule(ModuleType.Grab));
        var hostTrick = test.TrickFor(1).Trick;
        hostTrick.Slots.Clear();
        foreach (var stat in SubmoduleCatalog.Passives)
        {
            var active = SubmoduleCatalog.Actives.First(a => stat.Minerals.Contains(a.Mineral));
            var roll = new PassiveRoll(stat.Id, stat.Minimum);
            hostTrick.Slots[TrickTrigger.OnStart] = new("probe", ModuleRarity.Common, active.Id, new[] { roll }) { Rank = 5 };
            stats.Resolve(test);
            var fitted = hostTrick.Slots[TrickTrigger.OnStart].PassivesFor(ModuleType.Flip).Single();
            var cap = RiderStats.Limit(fitted.Id);
            Check(Mathf.IsEqualApprox(stats[fitted.Id], Mathf.Clamp((float)(fitted.Value * .014m), -cap, cap)) &&
                stats.Sources(fitted.Id).Single().Host == test.TrickFor(1), $"Passive / rank / duplicate: {stat.Id}");
        }
        return true;
    }

    public bool CheckRider(EnemyBase target)
    {
        static void Near(float actual, float expected, string label)
        {
            if (!Mathf.IsEqualApprox(actual, expected)) throw new InvalidOperationException($"{label}: {actual} vs {expected}");
        }
        var rider = GD.Load<PackedScene>("res://scenes/player/Player.tscn").Instantiate<PlayerController>();
        try
        {
            var gear = ModuleGenerator.CreateStarterLoadout();
            var flip = TrickModule.Starters().First(g => g.Type == ModuleType.Flip).Build();
            gear.BindTrick(1, flip);
            gear.BindTrick(3, flip);
            var sockets = flip.Trick.Slots;
            sockets[TrickTrigger.OnStart] = new("life", ModuleRarity.Rare, "kiln_plating",
                new PassiveRoll[] { new("all_damage", 5), new("max_life", 10) });
            sockets[TrickTrigger.During] = new("cold", ModuleRarity.Rare, "ice_lance",
                new PassiveRoll[] { new("azure_damage", 7.5m), new("projectile_damage_taken", -10) });
            sockets[TrickTrigger.OnComplete] = new("loot", ModuleRarity.Rare, "acid_spit",
                new PassiveRoll[] { new("pickup_radius", 20), new("damage_over_time", 10) });
            var data = new GameData { HullLevel = 1, OllieLevel = 1 };
            rider.ConfigureRider(gear, data);
            Near(rider.Capacity, 6.6f, "hull before passive");
            Near(rider.LaunchSpeed, 516, "ollie upgrade");
            Near(rider.AttractionRadius, 115.2f, "pickup radius");
            rider.ReceiveHit(2, null, bullet: true);
            Near(rider.Life, 4.8f, "projectile mitigation");
            rider.ConfigureRider(gear, data);
            Near(rider.Life, 4.8f, "no free heal on recalculation");
            void Hit(MineralType mineral, bool periodic, float expected, ModuleType family = ModuleType.Ollie)
            {
                float hp = target.CurrentHealth - target.DamageRemainder;
                rider.HitMob(target, 8, mineral, periodic, family:family);
                Near(hp - target.CurrentHealth + target.DamageRemainder, expected, mineral.ToString());
            }
            Hit(MineralType.Azure, false, 9);
            Hit(MineralType.Solar, false, 8.4f);
            Hit(MineralType.Verdant, true, 9.2f);
            var visor = new GearItem("visor",ModuleType.Visor,ModuleRarity.Common,"Lumen Visor",[]) {
                Gear = new(MineralType.Lumen,1,[new("flip_damage",10)]) };
            rider.SetLoadout(gear.WithModule(visor.Build()));
            Hit(MineralType.Azure, false, 9.8f, ModuleType.Flip);
            // The Grab tick gets +5% generic and +10% periodic. Only the delayed mark gets +10% Flip.
            target.ApplyJudgment(2, 2, ModuleType.Flip);
            Hit(MineralType.Verdant, true, 11.5f, ModuleType.Grab);
            rider.SetLoadout(gear.WithModule(TrickModule.StarterUltimate(fullKit:true).Build()));
            Hit(MineralType.Verdant, true, 9.2f, ModuleType.Ultimate);
            Near(rider.UltimateCharge, 0, "Delayed Ultimate damage");
            // The grab earns charge for its own nine HP even if it detonates
            // enough stored Ultimate damage to fill the entire meter.
            target.ApplyJudgment(24, 2, ModuleType.Ultimate);
            Hit(MineralType.Azure, false, 9 + 24 * 1.05f, ModuleType.Grab);
            Near(rider.UltimateCharge, .45f, "Grab detonating an Ultimate mark");
            return true;
        }
        finally { rider.Free(); }
    }

    public int CheckCatalog()
    {
        var seen = new HashSet<TrickEffect>();
        foreach (var type in new[] { ModuleType.Ollie, ModuleType.Grind, ModuleType.Flip, ModuleType.Grab })
        {
            foreach (var def in ModulePropertyCatalog.GetDefinitions(type))
            {
                var item = new GearItem("test", type, ModuleRarity.Common, "Test",
                    new[] { new RolledModuleProperty(def.Id, 1f, 2) });
                var module = item.Build();
                var resolved = ModuleEffectResolver.ResolveModule(module);
                if (!seen.Add(def.Effect) || !Mathf.IsEqualApprox(resolved[def.Effect], 1.1f) ||
                    GearItem.Describe(module).Split('\n').Length != 2)
                    throw new InvalidOperationException(def.DisplayName);
            }
            for (var i = 0; i < 128; i++)
            {
                var item = GearItem.Roll(type);
                var defs = item.Rolls.Select(r => ModulePropertyCatalog.GetDefinition(r.PropertyId)).ToList();
                if (defs.Any(d => d.ModuleType != type) || defs.Distinct().Count() != defs.Count ||
                    defs.Count != (int)item.Rarity + 1 || defs.First().Variant != ModuleVariantType.Offensive ||
                    defs.Select(d => d.Variant).Distinct().Count() != Math.Min(3, defs.Count))
                    throw new InvalidOperationException(item.Name);
            }
        }
        return seen.Count;
    }

    public void EquipFamily(PlayerController player, string family)
    {
        var mineral = Enum.Parse<MineralType>(family);
        ModuleInstance Slot(ModuleType type)
        {
            var rolls = ModulePropertyCatalog.GetDefinitions(type).Where(d => d.Mineral == mineral)
                .Select(d => new RolledModuleProperty(d.Id, 1f)).ToArray();
            return new GearItem($"test-{type}", type, ModuleRarity.Rare, family, rolls).Build();
        }
        player.SetLoadout(new PlayerLoadout(Slot(ModuleType.Ollie), Slot(ModuleType.Grind),
            Slot(ModuleType.Flip), Slot(ModuleType.Grab)));
    }
}
