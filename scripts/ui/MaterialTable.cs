using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public static class MaterialTable
{
    public static GridContainer Build(GameState state, World world = null, MissionResultData result = null)
    {
        var data = state.Data;
        bool receipt = result != null;
        bool cargo = world != null || receipt;
        var grid = new GridContainer { Name = "MaterialTable", Columns = receipt ? 7 : cargo ? 5 : 4 };
        grid.AddThemeConstantOverride("v_separation", 2);
        grid.AddThemeConstantOverride("h_separation", 12);
        Color muted = new("97adc4"), gold = new("ffd28a"), green = new("80e6bc");
        void Cell(string text, Color color)
        {
            bool first = grid.GetChildCount() % grid.Columns == 0;
            var label = new Label {
                Text = text, Modulate = color,
                HorizontalAlignment = first ? HorizontalAlignment.Left : HorizontalAlignment.Right,
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
            };
            label.AddThemeFontSizeOverride("font_size", 14);
            grid.AddChild(label);
        }
        void Count(int value, Color color) => Cell(value.ToString(), value == 0 ? muted : color);
        void Row(string name, Color color, string element, int carried, int reward, int drill, int stored, int? plasma = null)
        {
            Cell(name, color);
            if (!receipt) Cell(element, muted);
            if (cargo) Count(carried, gold);
            if (receipt)
            {
                Count(reward, gold);
                Count(drill, gold);
                Count(carried + reward + drill, green);
            }
            Count(stored, Colors.White);
            if (plasma.HasValue) Count(plasma.Value, Colors.White);
            else Cell("—", muted);
        }

        Cell("Material", muted);
        if (!receipt) Cell("Element", muted);
        if (cargo) Cell("Carried", gold);
        if (receipt)
        {
            Cell("Reward", gold);
            Cell("Drill", gold);
            Cell("Gained", green);
        }
        Cell("Stored", muted);
        Cell("Plasma", muted);
        Row("Scrap", gold, "—", world?.ScrapCollected ?? (result?.Scrap - result?.ScrapReward ?? 0),
            result?.ScrapReward ?? 0, 0, data.Scrap);
        Row("Tuners", gold, "—", result?.CarriedTuners ?? state.ActiveMission?.Tuners ?? 0,
            result?.RewardTuners ?? 0, 0, data.Tuners);
        foreach (var type in Enum.GetValues<MineralType>())
        {
            string key = type.ToString();
            int bonus = result?.PrimaryMineral == type ? result.MineralBonus : 0;
            int drill = result?.DrillMineral == type ? result.DrillYield : 0;
            int carried = world?.CollectedMinerals.GetValueOrDefault(type)
                ?? (result?.CollectedMinerals.GetValueOrDefault(key) ?? 0) - bonus;
            Row(key, EquipmentArt.Mineral(type), SubmoduleCatalog.Element(type).ToString(), carried, bonus, drill,
                data.RecoveredMinerals.GetValueOrDefault(key), data.Plasma.GetValueOrDefault(type));
        }
        Row("Minerals", green, "—", world?.GetTotalCollectedMinerals() ?? (result?.TotalCollected - result?.MineralBonus ?? 0),
            result?.MineralBonus ?? 0, result?.DrillYield ?? 0, state.GetTotalRecoveredMinerals(), data.Plasma.Values.Sum());
        return grid;
    }
}
