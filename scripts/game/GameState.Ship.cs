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
        if (Data.Loose.Any(s => s.InstanceId == id)) return 1;
        var item = Data.Inventory.FirstOrDefault(g => g.Id == id);
        if (item == null || Data.Equipped.ContainsValue(id) || Data.TrickKeys.ContainsValue(id)) return 0;
        return 1 + (item.Trick?.Slots.Count ?? 0);
    }

    public string SellItem(string id)
    {
        int price = SalePrice(id);
        if (price == 0) return "Only unequipped loot can be sold.";
        return SaveShipChange(() =>
        {
            Data.Inventory.RemoveAll(g => g.Id == id);
            Data.Loose.RemoveAll(s => s.InstanceId == id);
            Data.Scrap += price;
        }, $"Sold for {price} scrap.");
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
        }, $"Refined {amount} {key} plasma.");
    }

    private string SaveShipChange(System.Action change, string message)
    {
        if (_unreadable || ActiveMission != null) return "Ship controls unavailable.";
        string before = JsonSerializer.Serialize(Data);
        change();
        SaveData();
        if (SaveError.Length == 0) return message;
        Data = JsonSerializer.Deserialize<GameData>(before)!;
        return "Could not save. Change canceled.";
    }
}
