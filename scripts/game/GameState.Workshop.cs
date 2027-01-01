using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

public partial class GameState
{
    private readonly Random _loot = new();
    public GearItem FindGear(string id) => Data.Inventory.Concat(Data.StarterTricks).FirstOrDefault(g => g.Id == id);

    private static void ValidateEquipment(GameData data)
    {
        var ids = new HashSet<string>();
        foreach (var starter in data.CampaignVersion > 0 ? TrickModule.CampaignKit() : TrickModule.Starters())
            if (!data.StarterTricks.Any(g => g.Id == starter.Id)) data.StarterTricks.Add(starter);
        // Keep explicit numbered bindings when migrating the old separate grab slot.
        foreach (var (key, id) in data.FlipKeys)
            if (key is >= 1 and <= PlayerLoadout.TrickCount) data.TrickKeys.TryAdd(key, id);
        data.FlipKeys.Clear();
        if (data.Equipped.Remove(ModuleType.Flip, out var flip)) data.TrickKeys.TryAdd(1, flip);
        if (data.Equipped.Remove(ModuleType.Grab, out var grab))
            for (int key = 2; key <= PlayerLoadout.TrickCount; key++)
                if (data.TrickKeys.TryAdd(key, grab)) break;
        void Validate(SubmoduleItem sub)
        {
            if (string.IsNullOrEmpty(sub.InstanceId) || !ids.Add(sub.InstanceId) || sub.Rank is < 0 or int.MaxValue ||
                sub.Passives.Length != SubmoduleCatalog.PassiveCount(sub.Quality) ||
                sub.Passives.DistinctBy(p => p.Id).Count() != sub.Passives.Length ||
                sub.Passives.Any(p => PassiveCatalog.FamilyStat(p.Id)
                    ? !PassiveCatalog.Get(p.Id).InRange(p.Value) : !PassiveCatalog.Get(p.Id).Accepts(sub.Mineral, p.Value)))
                throw new JsonException("Invalid submodule.");
            _ = sub.Active;
        }
        foreach (var sub in data.Loose) Validate(sub);
        foreach (var gear in data.Inventory.Concat(data.StarterTricks))
        {
            if (string.IsNullOrEmpty(gear.Id) || !ids.Add(gear.Id) || !Enum.IsDefined(gear.Type))
                throw new JsonException("Invalid equipment ID or type.");
            if (gear.OllieBonus is { } jump && (gear.Type != ModuleType.Ollie || !PassiveCatalog.ValidOllie(jump)))
                throw new JsonException("Invalid Ollie bonus.");
            if (RiderGear.Supports(gear.Type) != (gear.Gear != null) ||
                gear.Gear is { } piece && (gear.Trick != null || gear.Rolls.Length != 0 ||
                !piece.ValidFor(gear.Type, gear.Rarity) || gear.Synergy != null && gear.Synergy.Source != piece.Mineral))
                throw new JsonException("Invalid rider gear.");
            if (gear.Synergy != null && !gear.Synergy.ValidFor(gear.Type)) throw new JsonException("Invalid combo synergy.");
            // Pre-socket gear retains its original rolls as intrinsic bonuses.
            if (SubmoduleCatalog.Supports(gear.Type))
            {
                gear.Trick ??= new TrickModule();
                var t = gear.Trick;
                _ = t.Technique(gear.Type);
                if (t.Level < 1 || Math.Abs(t.Tune) > 2 || t.Slots.Keys.Any(k => !Enum.IsDefined(k)))
                    throw new JsonException("Invalid trick.");
                foreach (var sub in t.Slots.Values) Validate(sub);
                // Older builds could have multiple Movement chips. Keep the
                // earliest trigger and return the original upgraded items intact.
                foreach (var (slot, part) in t.Slots.Where(s => s.Value.Active.Role == SubmoduleRole.Movement)
                    .OrderBy(s => s.Key).Skip(1).ToArray())
                {
                    t.Slots.Remove(slot);
                    data.Loose.Add(part);
                }
            }
            gear.Build();
        }
        if (data.PinnedChip==null || data.PinnedChip.Length>0 && PinnedPart(data)==null) data.PinnedChip = "";
    }

    private static SubmoduleItem PinnedPart(GameData data) => data.PinnedChip.Length==0 ? null :
        data.Loose.Concat(data.Inventory.Concat(data.StarterTricks).Where(g=>g.Trick!=null)
            .SelectMany(g=>g.Trick.Slots.Values)).FirstOrDefault(p=>p.InstanceId==data.PinnedChip);

    internal string PinRecipe(SubmoduleItem part)
    {
        if (!Data.WorkshopUnlocked) return "Unlock Augments first.";
        string id = part==null || Data.PinnedChip==part.InstanceId ? "" : part.InstanceId;
        return SaveShipChange(()=>Data.PinnedChip=id,id=="" ? "Recipe unpinned." : "Recipe pinned. See Materials and the Bridge.");
    }

    internal (string Text, MineralType[] Shortages) RecipeProgress(Dictionary<MineralType,int> carried = null)
    {
        if (PinnedPart(Data) is not { } part) return ("",[]);
        var price = MineralWheel.NextRecipe(part,Data.TotalMinerals);
        string title = $"{part.Active.Name} Lv {part.Rank+1}";
        if (price==null) return ($"{title} · Insufficient stock for this level",[]);
        var missing = price.Select(p=>(Mineral:p.Key,Need:p.Value-Data.RecoveredMinerals.GetValueOrDefault(p.Key)
            -(carried?.GetValueOrDefault(p.Key) ?? 0))).Where(p=>p.Need>0).OrderByDescending(p=>p.Need).ToArray();
        string progress = missing.Length==0 ? "Ready to upgrade" :
            "Need "+string.Join(", ",missing.Select(p=>$"{p.Need} {p.Mineral}"));
        return ($"{title} · {progress}",missing.Select(p=>p.Mineral).ToArray());
    }

    public string DropEquipment(int tier)
    {
        if (ActiveMission?.Practice == true) return "";
        if (ActiveMission == null) return "";
        if (Data.CampaignVersion > 0) return RollCargo(ActiveMission);
        bool first = GearFound == 0;
        var rewards = new List<string>();
        if (first || _loot.NextDouble() < .35)
        {
            var type = _loot.NextDouble() < .1 ? ModuleType.Ultimate : (ModuleType)_loot.Next(4);
            var item = type == ModuleType.Ollie ? GearItem.Roll(type, _loot) : TrickModule.Drop(type, tier, _loot);
            if (!first) item = item with { Synergy = ComboSynergy.Roll(type, item.Trick, 100 * tier, _loot) };
            Data.Inventory.Add(item);
            GearFound++;
            rewards.Add(item.Trick == null ? item.Name : $"{item.Name} Lv {item.Trick.Level}");
            if (item.Synergy != null) rewards.Add($"Synergy: {item.Synergy.Name}");
        }
        if (first || _loot.NextDouble() < .3)
        {
            var sub = SubmoduleCatalog.Roll(TrickModule.Quality(_loot), _loot);
            Data.Loose.Add(sub);
            rewards.Add(sub.Active.Name);
        }
        if (_loot.NextDouble() < .05)
        {
            Data.Tuners++;
            rewards.Add("Tuner");
        }
        if (rewards.Count == 0) return "";
        SaveData();
        return SaveError.Length > 0 ? SaveError : "Recovered: " + string.Join(" · ", rewards);
    }

    public enum Work { Unlock, BuyTuner, BuyExtractor, BuyInstaller, Extract, Install, Salvage, Inject, Power, Speed, Swap, LevelUp }

    internal string RemovalBlock(TrickModule trick, SubmoduleItem part, bool replacing = false)
    {
        if (Data.CampaignVersion > 0 && part.InstanceId is "basic-Flip" or "basic-Grind")
            return $"{part.Active.Name} is a permanent starter chip.";
        return !replacing && trick.Slots.Count == 1 ? "Keep one chip installed. Swap it or fill another socket first." : "";
    }

    internal string ChipScrapBlock(GearItem gear, SubmoduleItem part, PlayerLoadout kit)
    {
        if (Protected(part.InstanceId) || Data.Locked.Contains(gear.Id)) return "Remove protection before scrapping.";
        if (kit.GetAllModules().Any(m => m.InstanceId == gear.Id)) return "Unequip the trick before scrapping a chip.";
        return RemovalBlock(gear.Trick,part);
    }

    internal static string PlacementBlock(TrickModule trick, TrickTrigger slot, SubmoduleItem part) =>
        part?.Active.Role == SubmoduleRole.Movement && trick.MovementSlot is { } occupied && occupied != slot
            ? $"One Movement chip per trick. Swap out {trick.Slots[occupied].Active.Name} first." : "";

    public string CraftTool(Work tool)
    {
        if (!Data.WorkshopUnlocked) return "Unlock crafting at Augments.";
        var cost = tool switch
        {
            Work.BuyExtractor => Campaign.ExtractorCost,
            Work.BuyInstaller => Campaign.InstallerCost,
            Work.BuyTuner => Campaign.TunerCost,
            _ => default
        };
        if (cost.Scrap == 0 || Data.Scrap < cost.Scrap || Data.TotalMinerals < cost.Minerals)
            return "Missing scrap or minerals.";
        return SaveShipChange(() =>
        {
            Data.Scrap -= cost.Scrap;
            SpendMinerals(cost.Minerals);
            if (tool == Work.BuyExtractor) Data.Extractors++;
            else if (tool == Work.BuyTuner) Data.Tuners++;
            else Data.Installers++;
        }, $"{tool.ToString()[3..]} crafted. See Inventory → Materials.");
    }

    internal string CraftPart(string activeId, ModuleType type)
    {
        var active = SubmoduleCatalog.Actives.FirstOrDefault(a => a.Id == activeId);
        if (!Data.WorkshopUnlocked || active == null || !SubmoduleCatalog.Supports(type) ||
            type == ModuleType.Ultimate && Data.Sector < 2) return "Crafting unavailable.";
        var cost = Campaign.PartCost;
        if (Data.Scrap < cost.Scrap || Data.RecoveredMinerals.GetValueOrDefault(active.Mineral) < cost.Minerals)
            return $"Need {cost.Scrap} scrap and {cost.Minerals} {active.Mineral}.";
        var bonus = PassiveCatalog.FamilyBonus(type,active.Role != SubmoduleRole.Offense);
        return SaveShipChange(() =>
        {
            Data.Scrap -= cost.Scrap;
            Data.RecoveredMinerals[active.Mineral] -= cost.Minerals;
            Data.Loose.Add(new(Guid.NewGuid().ToString("N"),ModuleRarity.Common,active.Id,
                [new(bonus.Id,bonus.Minimum)]) { Received = Data.CompletedMissionCount });
        }, $"{active.Name} crafted. Install it in Inventory.");
    }

    internal string UpgradeLooseChip(string id)
    {
        if (!Data.WorkshopUnlocked || ActiveMission != null || _unreadable) return "Workshop unavailable.";
        var chip = Data.Loose.FirstOrDefault(p => p.InstanceId == id);
        return chip == null ? "Choose a loose chip." : UpgradeChip(chip);
    }

    private string UpgradeChip(SubmoduleItem chip)
    {
        var recipe = MineralWheel.NextRecipe(chip,Data.TotalMinerals);
        if (recipe == null) return "Insufficient minerals for this Chromatic level.";
        foreach (var (mineral, amount) in recipe)
            if (Data.RecoveredMinerals.GetValueOrDefault(mineral) < amount)
                return $"Need {amount} {mineral}.";
        return SaveShipChange(() =>
        {
            foreach (var (mineral, amount) in recipe) Data.RecoveredMinerals[mineral] -= amount;
            if (Data.PinnedChip == chip.InstanceId) Data.PinnedChip = "";
            chip.Rank++;
        }, $"{chip.Active.Name} upgraded to {MineralWheel.Label(chip.Rank+1)}.");
    }

    public string Modify(Work action, string gearId, TrickTrigger slot, string looseId = "", bool confirmed = false)
    {
        if (ActiveMission != null || _unreadable) return "Workshop unavailable.";
        if (!Enum.IsDefined(slot)) return "Invalid slot.";
        var gear = FindGear(gearId);
        if (gear?.Trick is not { } trick) return "Choose a trick.";
        if (!Data.WorkshopUnlocked && action != Work.Unlock) return "Unlock workshop technology first.";
        var sub = trick.Slots.GetValueOrDefault(slot);
        if (action == Work.Salvage && sub != null && ChipScrapBlock(gear,sub,Loadout()) is { Length: > 0 } blocked)
            return blocked;
        if (action == Work.Inject && sub != null) return UpgradeChip(sub);
        if (sub != null && action is Work.Extract or Work.Swap &&
            RemovalBlock(trick,sub,action == Work.Swap) is { Length: > 0 } reason) return reason;
        var loose = Data.Loose.FirstOrDefault(s => s.InstanceId == looseId);
        if (action is Work.Install or Work.Swap && PlacementBlock(trick,slot,loose) is { Length: > 0 } block) return block;
        var before = JsonSerializer.Serialize(Data);
        string failure = "Missing required item or resources.";
        switch (action)
        {
            case Work.Unlock when !Data.WorkshopUnlocked && Data.CompletedMissionCount >= 1:
                Data.WorkshopUnlocked = true;
                Data.Installers += 2;
                Data.Extractors++;
                if (Data.CampaignVersion > 0)
                    Data.Loose.Add(new(Guid.NewGuid().ToString("N"),ModuleRarity.Common,
                        "rocket_kick",[new PassiveRoll("forward_burst",5)]) { Received = Data.CompletedMissionCount });
                break;
            case Work.Unlock: return "Complete one mission to unlock.";
            case Work.BuyExtractor or Work.BuyInstaller or Work.BuyTuner: return CraftTool(action);
            case Work.Salvage when sub != null && confirmed:
                trick.Slots.Remove(slot);
                Data.Scrap++;
                return CommitShipChange(before, $"Scrapped {sub.Active.Name} for 1 scrap.");
            case Work.Extract when sub != null && Data.Extractors > 0:
            case Work.Install when sub == null && loose != null && Data.Installers > 0:
            case Work.Swap when sub != null && loose != null && Data.Extractors > 0 && Data.Installers > 0:
                // A swap pays for both moves in the same save, including rollback on a failed write.
                if (sub != null)
                {
                    Data.Extractors--;
                    sub.Received = Data.CompletedMissionCount;
                    Data.Loose.Add(sub);
                }
                if (action == Work.Extract)
                {
                    trick.Slots.Remove(slot);
                    return CommitShipChange(before, $"{sub.Active.Name} returned to your bag with all upgrades.");
                }
                Data.Installers--;
                Data.Loose.Remove(loose);
                trick.Slots[slot] = loose;
                return CommitShipChange(before, $"Installed {loose.Active.Name} on {trick.Technique(gear.Type).Name}." +
                    (sub == null ? "" : $" {sub.Active.Name} returned to your bag."));
            case Work.LevelUp:
                if (trick.Level == int.MaxValue) return "Module level limit reached.";
                long cost = Campaign.ModuleCost(trick.Level);
                if (Data.TotalMinerals < cost) return $"Need {cost-Data.TotalMinerals} more minerals.";
                SpendMinerals(cost);
                trick.Level++;
                return CommitShipChange(before, $"{trick.Technique(gear.Type).Name} upgraded to module level {trick.Level}.");
            case Work.Power or Work.Speed when Data.Tuners > 0:
                int next = trick.Tune + (action == Work.Power ? 1 : -1);
                if (Math.Abs(next) > 2) return "Tuning limit reached.";
                Data.Tuners--;
                trick.Tune = next;
                break;
            default: return failure;
        }
        return CommitShipChange(before, $"{action} complete.");
    }
}
