#nullable enable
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

// Hull markings, deck trim, patrols and recovered robot cores share one identity.
internal sealed record Faction(string Name, MineralType Mineral, RobotPaint Paint, int Stripes)
{
    internal static readonly Faction IronVow = new("Iron Vow",MineralType.Cinder,
        new(new("d64331"),new("391f30"),new("ffe4bd"),new("ffb052")),1);
    internal static readonly Faction Tidebreak = new("Tidebreak",MineralType.Azure,
        new(new("435be0"),new("17264c"),new("c5edff"),new("42f1cf")),2);
    private static readonly Faction SunGuild = new("Sun Guild",MineralType.Solar,
        new(new("f9b327"),new("503324"),new("fff0ad"),new("ffe448")),3);
    private static readonly Faction Nightfall = new("Nightfall",MineralType.Umbra,
        new(new("8c4ecd"),new("281849"),new("efccff"),new("dc81ff")),1);
    private static readonly Faction BriarPact = new("Briar Pact",MineralType.Verdant,
        new(new("48ac59"),new("103834"),new("e1ffb7"),new("a8ff65")),2);
    private static readonly Faction HaloGuard = new("Halo Guard",MineralType.Lumen,
        new(new("fff0cf"),new("434462"),new("ffce84"),new("fffde1")),3);

    private static Faction For(MineralType mineral) => mineral switch
    {
        MineralType.Cinder => IronVow, MineralType.Azure => Tidebreak, MineralType.Solar => SunGuild,
        MineralType.Umbra => Nightfall, MineralType.Verdant => BriarPact, MineralType.Lumen => HaloGuard,
        _ => throw new System.ArgumentOutOfRangeException(nameof(mineral))
    };

    // Rich seams always attract a rival. The split follows the permanent
    // coordinates, so even a tutorial job swap cannot change control.
    internal static Faction? Rival(DiscoveryRecord site) => site.IsPlanet &&
        (site.DestinationType == DestinationType.MineralWorld || site.ChartSeed % 3 == 0)
        ? For(site.SecondaryMineral) : null;

    internal static Faction? Owner(DiscoveryRecord site, int area = 0)
    {
        if (site.DestinationType is DestinationType.RivalShip or DestinationType.Asteroid)
            return (site.ChartSeed & 1) == 0 ? IronVow : Tidebreak;
        if (!site.IsPlanet) return null;
        if (area is 1 or 3 && Rival(site) is { } rival) return rival;
        return For(site.PrimaryMineral);
    }

    internal static string Control(DiscoveryRecord site) => Rival(site) is { } rival
        ? $"Contested: {Owner(site)!.Name} / {rival.Name}"
        : Owner(site) is { } owner ? $"Controlled by {owner.Name}" : "Unclaimed";
}
