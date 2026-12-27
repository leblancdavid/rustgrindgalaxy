using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public static class MaterialTable
{
    public static string Storage(GameState state, bool hangar = false)
    {
        var data = state.Data;
        var scrap = $"{EquipmentArt.Inline("Scrap",21)} {data.Scrap} scrap";
        if (hangar) return $"{scrap}     Mining ship Lv {data.MiningShipLevel}";
        return $"{scrap}     {EquipmentArt.Inline("Minerals",21)} {state.GetTotalRecoveredMinerals()} raw" +
            $"     {EquipmentArt.Inline("Plasma",21)} {data.TotalPlasma} plasma";
    }

    public static GridContainer Build(GameState state, World world = null, MissionResultData result = null)
    {
        var data = state.Data;
        bool receipt = result != null;
        bool cargo = world != null || receipt;
        var grid = new GridContainer { Name = "MaterialTable", Columns = receipt ? 7 : cargo ? 5 : 4 };
        grid.AddThemeConstantOverride("v_separation", 2);
        grid.AddThemeConstantOverride("h_separation", 12);
        Color muted = GameUi.Muted, gold = GameUi.Amber, green = GameUi.Mint;
        // Use the laid-out label bounds so the bands line up in all three table widths.
        grid.Draw += () =>
        {
            int count = grid.GetChildCount();
            for (int i=0;i<count;i+=grid.Columns)
            {
                var cell = grid.GetChild<Label>(i);
                bool total = i+grid.Columns == count;
                var band = new Rect2(-6,cell.Position.Y-1,grid.Size.X+12,cell.Size.Y+2);
                Color fill = total ? new("143744") : GameUi.Band(i/grid.Columns,i==0);
                grid.DrawRect(band,fill);
                if (receipt)
                {
                    var gained = grid.GetChild<Label>(i+4);
                    grid.DrawRect(new(gained.Position.X-5,band.Position.Y,gained.Size.X+10,band.Size.Y),new Color(green,.09f));
                }
                grid.DrawRect(new Rect2(band.Position,new Vector2(2,band.Size.Y)),cell.GetThemeColor("font_color"));
            }
        };
        grid.SortChildren += grid.QueueRedraw;
        void Cell(string text, Color color, string icon = null)
        {
            bool first = grid.GetChildCount() % grid.Columns == 0;
            var label = new Label {
                Text = text, VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = first ? HorizontalAlignment.Left : HorizontalAlignment.Right,
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
            };
            label.AddThemeColorOverride("font_color",color);
            bool title = grid.GetChildCount() < grid.Columns;
            if (title) label.AddThemeFontOverride("font",GameUi.Italic);
            else if (!first) label.AddThemeFontOverride("font",GameUi.Display);
            label.AddThemeFontSizeOverride("font_size",title ? 13 : first && !receipt ? 16 : 14);
            if (icon != null) EquipmentArt.Prefix(label,icon,receipt ? 18 : 21);
            grid.AddChild(label);
        }
        void Count(System.Numerics.BigInteger value, Color color) => Cell(value.ToString(), value == 0 ? muted : color);
        void Row(string name, Color color, string element, int carried, int reward, int drill, int stored, System.Numerics.BigInteger? plasma = null)
        {
            Cell(name,color,name == "Tuners" ? "Tuner" : name);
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
        Row("Tuners", GameUi.Cyan, "—", result?.CarriedTuners ?? state.ActiveMission?.Tuners ?? 0,
            result?.RewardTuners ?? 0, 0, data.Tuners);
        foreach (var type in MineralWheel.Order)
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
            result?.MineralBonus ?? 0, result?.DrillYield ?? 0, state.GetTotalRecoveredMinerals(), data.TotalPlasma);
        return grid;
    }
}
