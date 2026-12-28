using System;
using System.Collections.Generic;
using System.Numerics;

public enum MineralTier { Focus = 1, Triad, Pentad, Convergence, Chromatic }

public static class MineralWheel
{
    // MineralType's numeric values are save IDs, independent of wheel order.
    public static readonly IReadOnlyList<MineralType> Order = Array.AsReadOnly(new[] {
        MineralType.Cinder, MineralType.Solar, MineralType.Umbra,
        MineralType.Azure, MineralType.Verdant, MineralType.Lumen
    });
    public const int Levels = 10;
    private const int CostStepLevels = 2, ChromaticBase = 20, GrowthPercent = 5;
    private static readonly int[][] StartingCosts = [[6], [6,2], [7,5,4], [10,8,7,6]];

    public static int Distance(MineralType from, MineralType to)
    {
        int gap = Math.Abs(Position(from) - Position(to));
        return Math.Min(gap, Order.Count - gap);
    }

    private static int Position(MineralType mineral)
    {
        for (int i = 0; i < Order.Count; i++)
            if (Order[i] == mineral) return i;
        throw new ArgumentOutOfRangeException(nameof(mineral));
    }

    public static MineralType Neighbor(MineralType mineral, bool clockwise) =>
        Order[(Position(mineral) + (clockwise ? 1 : Order.Count - 1)) % Order.Count];
    public static MineralType Opposite(MineralType mineral) => Order[(Position(mineral) + 3) % 6];
    public static bool Includes(MineralType center, MineralTier tier, MineralType mineral) =>
        Distance(center, mineral) < (int)tier;

    public static MineralTier Tier(int rank) =>
        (MineralTier)(1 + Math.Min(4, Math.Max(0, rank - 1) / Levels));
    public static int Level(int rank) => rank - ((int)Tier(rank) - 1) * Levels;
    public static string Label(int rank) =>
        $"{Tier(rank)} {Level(rank)}" + (Tier(rank) == MineralTier.Chromatic ? "" : $"/{Levels}");

    public static string TotalLabel(int rank)
    {
        var tier = Tier(rank);
        return $"Level {rank} · {tier}" + (tier == MineralTier.Chromatic ? $" {Level(rank)}" : "");
    }

    // Preserve the original ten ranks exactly. Later levels add smaller, linear
    // gains to the original roll; the price curve never multiplies combat power.
    public static decimal EffectiveRanks(int rank) =>
        Math.Min(rank, Levels) + .5m * Math.Clamp(rank - Levels, 0, Levels) +
        .3m * Math.Clamp(rank - 2 * Levels, 0, Levels) + .2m * Math.Clamp(rank - 3 * Levels, 0, Levels) +
        .1m * Math.Max(0, rank - 4 * Levels);

    public static Dictionary<MineralType, BigInteger>? NextRecipe(SubmoduleItem part, BigInteger stock)
    {
        int rank = checked(part.Rank + 1);
        // A damaged slot can claim billions of levels. Skip constructing enormous
        // prices only if even the player's entire balance cannot cover one mineral.
        if (Tier(rank) == MineralTier.Chromatic &&
            (Level(rank) - 1) * Math.Log2(1 + GrowthPercent / 100d) > Math.Max(256, stock.GetBitLength() + 1))
            return null;
        return Recipe(part.Mineral, rank);
    }

    // rank is the purchase being quoted, starting at 1.
    public static Dictionary<MineralType, BigInteger> Recipe(MineralType main, int rank)
    {
        if (rank < 1) throw new ArgumentOutOfRangeException(nameof(rank));
        var recipe = new Dictionary<MineralType, BigInteger>();
        int level = Level(rank);
        var tier = Tier(rank);
        if (tier == MineralTier.Chromatic)
        {
            // Round the exact compounded price just once, even beyond Int32.
            var divisor = BigInteger.Pow(100, level - 1);
            var price = (ChromaticBase * BigInteger.Pow(100 + GrowthPercent, level - 1) + divisor / 2) / divisor;
            foreach (var mineral in Order) recipe.Add(mineral, price);
        }
        else
        {
            var costs = StartingCosts[(int)tier - 1];
            foreach (var mineral in Order)
            {
                int distance = Distance(main, mineral);
                if (distance < costs.Length)
                    recipe.Add(mineral, costs[distance] + (level - 1) / CostStepLevels);
            }
        }
        return recipe;
    }
}
