using Godot;

// Paint is independent of the chassis, attack and level lighting. An unclaimed
// route keeps each species' own colors. A faction can supply any four swatches.
internal readonly record struct RobotPaint(Color Primary, Color Secondary, Color Trim, Color Accent)
{
    internal static RobotPaint Native(MobSpecies species)
    {
        var shell = new Color(species.Shell);
        var secondary = species.Body==MobBody.Bloom ? new Color("52bd75") : shell.Darkened(.44f);
        return new(shell,secondary,shell.Lerp(Colors.White,.58f),shell.Lerp(Colors.White,.78f));
    }

    internal static RobotPaint FromMineral(MineralType mineral)
    {
        var colors = LevelColorPalette.FromMinerals(mineral,mineral);
        return new(colors.PrimaryLight.Lerp(colors.PrimaryMedium,.26f),
            colors.PrimaryDark.Lerp(new Color("172337"),.31f),
            colors.PrimaryLight.Lerp(Colors.White,.69f),colors.PrimaryLight);
    }

    internal Color Resolve(MobCoat slot) => slot switch
    {
        MobCoat.Primary => Primary, MobCoat.Secondary => Secondary, MobCoat.Trim => Trim,
        MobCoat.Accent => Accent, MobCoat.Seal => new("182034"),
        MobCoat.Optic or MobCoat.Thruster => new("ff4356"),
        _ => throw new System.ArgumentOutOfRangeException(nameof(slot))
    };
}

internal enum MobCoat { Primary, Secondary, Trim, Accent, Seal, Optic, Thruster }
