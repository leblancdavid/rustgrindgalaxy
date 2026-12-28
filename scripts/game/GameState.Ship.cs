using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

public partial class GameState
{
    public int MiningUpgradeCost => 6 + 4 * Data.MiningShipLevel;
    public int MiningYield => 2 + Data.MiningShipLevel;
    public bool ExpeditionReady => Data.ExpeditionDestination.Length > 0 &&
        Data.CompletedMissionCount >= Data.ExpeditionReadyAt;

    public int SalePrice(string id)
    {
        if (Protected(id)) return 0;
        if (Data.Loose.Any(s => s.InstanceId == id)) return 1;
        var item = Data.Inventory.FirstOrDefault(g => g.Id == id);
        if (item == null || Data.Equipped.ContainsValue(id) || Data.TrickKeys.ContainsValue(id) ||
            item.Trick?.Slots.Values.Any(s => Protected(s.InstanceId)) == true) return 0;
        return 1 + (item.Trick?.Slots.Count ?? 0);
    }

    internal bool Protected(string id) => Data.Favorites.Contains(id) || Data.Locked.Contains(id) ||
        Data.Presets.Values.Any(p => p.Equipment.ContainsValue(id) || p.Keys.ContainsValue(id));

    internal string Mark(string id, bool favorite)
    {
        if (FindGear(id) == null && !Data.Loose.Any(s => s.InstanceId == id)) return "Select an item.";
        var set = favorite ? Data.Favorites : Data.Locked;
        return SaveShipChange(() => { if (!set.Remove(id)) set.Add(id); }, "Protection updated.", GameAudio.Cue.Click);
    }

    internal string Preset(int index, string action)
    {
        if (index is < 1 or > 5) return "Invalid preset.";
        if (action == "Store") return SaveShipChange(() =>
            Data.Presets[index] = new() { Equipment = new(Data.Equipped), Keys = new(Data.TrickKeys) }, $"Stored loadout {index}.");
        if (!Data.Presets.TryGetValue(index, out var preset)) return "Empty preset.";
        if (action == "Clear") return SaveShipChange(() => Data.Presets.Remove(index), $"Cleared loadout {index}.");
        if (action != "Use") return "Invalid action.";
        return SaveShipChange(() =>
        {
            Data.Equipped = new(preset.Equipment);
            Data.TrickKeys = new(preset.Keys);
        }, $"Equipped loadout {index}.");
    }

    public string SellItem(string id) => SellItems(new[] { id });

    internal string SellItems(IEnumerable<string> selection)
    {
        var ids = selection.ToHashSet();
        var prices = ids.Select(SalePrice).ToArray();
        if (prices.Length == 0 || prices.Contains(0)) return "Only unprotected, unequipped loot can be scrapped.";
        int price = prices.Sum();
        return SaveShipChange(() =>
        {
            Data.Inventory.RemoveAll(g => ids.Contains(g.Id));
            Data.Loose.RemoveAll(s => ids.Contains(s.InstanceId));
            Data.Scrap += price;
        }, $"Scrapped   ·   +{price} scrap.");
    }

    public string UpgradeMiningShip()
    {
        if (Data.MiningShipLevel >= MaxLevel || Data.Scrap < MiningUpgradeCost)
            return "Mining ship upgrade unavailable.";
        return SaveShipChange(() =>
        {
            Data.Scrap -= MiningUpgradeCost;
            Data.MiningShipLevel++;
        }, "Mining ship upgraded. Future trips bring back one extra mineral.");
    }

    public string DispatchMiningShip(string id)
    {
        var site = GetDiscovery(id);
        if (site == null || Data.ExpeditionDestination.Length > 0) return "Dispatch unavailable.";
        return SaveShipChange(() =>
        {
            Data.ExpeditionDestination = id;
            Data.ExpeditionReadyAt = Data.CompletedMissionCount + 1;
            Data.ExpeditionYield = MiningYield;
        }, $"Mining ship dispatched to {site.DisplayName}.");
    }

    public Dictionary<DiscoveryRecord,string> SiteLabels()
    {
        var labels = new Dictionary<DiscoveryRecord,string>();
        foreach (var group in Data.Discoveries.GroupBy(site => site.DisplayName))
        {
            int number = 0;
            foreach (var site in group)
                labels[site] = group.Count() == 1 ? group.Key : $"{group.Key} #{++number}";
        }
        return labels;
    }

    public string CollectExpedition()
    {
        var site = GetDiscovery(Data.ExpeditionDestination);
        if (site == null || !ExpeditionReady) return "No cargo ready.";
        string key = site.PrimaryMineral.ToString();
        return SaveShipChange(() =>
        {
            Data.RecoveredMinerals[key] = Data.RecoveredMinerals.GetValueOrDefault(key) + Data.ExpeditionYield;
            Data.ExpeditionDestination = "";
            Data.ExpeditionYield = Data.ExpeditionReadyAt = 0;
        }, $"Unloaded {Data.ExpeditionYield} {key}.");
    }

    public string RefineMineral(MineralType mineral, bool all = false)
    {
        string key = mineral.ToString();
        if (!Data.WorkshopUnlocked || Data.RecoveredMinerals.GetValueOrDefault(key) < 1)
            return "Refining unavailable.";
        int amount = all ? Data.RecoveredMinerals[key] : 1;
        return SaveShipChange(() =>
        {
            Data.RecoveredMinerals[key] -= amount;
            Data.Plasma[mineral] = Data.Plasma.GetValueOrDefault(mineral) + amount;
        }, $"Refined {amount} {key} plasma.", GameAudio.Cue.Vent);
    }

    private string SaveShipChange(System.Action change, string message, GameAudio.Cue? sound = GameAudio.Cue.Equip)
    {
        if (_unreadable || ActiveMission != null) return "Ship controls unavailable.";
        string before = JsonSerializer.Serialize(Data);
        change();
        return CommitShipChange(before, message, sound);
    }

    private string CommitShipChange(string before, string message, GameAudio.Cue? sound = GameAudio.Cue.Equip)
    {
        SaveData();
        if (SaveError.Length == 0)
        {
            if (sound.HasValue) Sounds.Play(sound.Value);
            return message;
        }
        Data = JsonSerializer.Deserialize<GameData>(before)!;
        return SaveError = "Could not save. Change canceled.";
    }
}
