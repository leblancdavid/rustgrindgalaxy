using System.Collections.Generic;

public enum MobAttack
{
    Ram, Pounce, Dive, Pulse, Fan, Fork, Volley, Snipe, Nova, Rain,
    Mortar, Sweep, Mark, Recall, Backflip, Strafe, Stomp, Helix, RushShot, Spiral, Seeker
}
public enum MobBody
{
    Tread, Sentry, Wing, Bloom, Beast, Moth, Ray, Bell, Idol,
    Cannon, Rotor, Fungus, Crab, Serpent, Beetle, Crystal, Mask, SiegeWalker, Carrier
}

public enum MobRole { Standard, Heavy, Runner, Swarm, PackRunner }

public record MobSpecies(string Name, MobBody Body, string Shell, MobAttack Attack,
    float Range, float Windup, float Recovery, float Speed, MobRole Role = MobRole.Standard)
{
    public float Size => Role switch { MobRole.Heavy => 1.6f, MobRole.Runner => .78f, MobRole.Swarm or MobRole.PackRunner => .6f, _ => 1 };
    public float MoveSpeed => Role switch { MobRole.Heavy => 42, MobRole.Runner => 185, MobRole.Swarm => 105, MobRole.PackRunner => 135, _ => 85 };
}

public static class MobRoster
{
    public static readonly MobSpecies SiegeWalker = new("Siege Walker", MobBody.SiegeWalker, "da6939",
        MobAttack.Mortar, 310, .74f, 2.35f, 225, MobRole.Heavy);
    public static readonly MobSpecies Carrier = new("Storm Carrier", MobBody.Carrier, "728ec9",
        MobAttack.Rain, 180, .72f, 2.4f, 175, MobRole.Heavy);

    private static MobSpecies PackRunner(string name, MobBody body, string color) =>
        new(name, body, color, MobAttack.Pounce, 135, .34f, 1.55f, 215, MobRole.PackRunner);

    public static readonly Dictionary<Biome, MobSpecies> GroundPacks = new()
    {
        [Biome.Industrial] = PackRunner("Bolt Mite", MobBody.Tread, "ffad32"),
        [Biome.Station] = PackRunner("Cable Louse", MobBody.Beetle, "d895ff"),
        [Biome.Jungle] = PackRunner("Leaf Cutter", MobBody.Crab, "83ef58"),
        [Biome.Hills] = PackRunner("Briar Kit", MobBody.Beast, "f4df68"),
        [Biome.Desert] = PackRunner("Dust Tick", MobBody.Beetle, "edaa50"),
        [Biome.Mountain] = PackRunner("Snow Pup", MobBody.Beast, "8de1ff"),
        [Biome.Underwater] = PackRunner("Reef Nipper", MobBody.Crab, "ff7d91"),
        [Biome.Caves] = PackRunner("Glow Grub", MobBody.Beetle, "d296ff"),
        [Biome.Ruins] = PackRunner("Urn Spider", MobBody.Crab, "f1c86a"),
        [Biome.City] = PackRunner("Curb Hopper", MobBody.Tread, "48efff")
    };

    private static MobSpecies Heavy(string name, MobBody body, string color, MobAttack attack) =>
        new(name, body, color, attack, 152, .62f, 2.1f, attack == MobAttack.Pulse ? 114 : 175, MobRole.Heavy);

    private static MobSpecies Runner(string name, MobBody body, string color, MobAttack attack) =>
        new(name, body, color, attack, 205, .29f, 1.15f, 410, MobRole.Runner);

    private static MobSpecies Swarm(string name, MobBody body, string color) =>
        new(name, body, color, MobAttack.Dive, 185, .44f, 1.8f, 285, MobRole.Swarm);

    public static readonly Dictionary<Biome, (MobSpecies Heavy, MobSpecies Runner, MobSpecies Swarm)> Reinforcements = new()
    {
        [Biome.Industrial] = (
            Heavy("Foundry Plow", MobBody.Tread, "be5229", MobAttack.Ram),
            Runner("Spark Rat", MobBody.Beast, "ffb435", MobAttack.Pounce),
            Swarm("Weld Flea", MobBody.Rotor, "ffe158")),
        [Biome.Station] = (
            Heavy("Bulkhead Warden", MobBody.Tread, "985ccf", MobAttack.Pulse),
            Runner("Breach Claw", MobBody.Crab, "ff638f", MobAttack.RushShot),
            Swarm("Scan Bit", MobBody.Idol, "dc96ff")),
        [Biome.Jungle] = (
            Heavy("Canopy Ox", MobBody.Beast, "449c62", MobAttack.Stomp),
            Runner("Thorn Scarab", MobBody.Beetle, "c1ec39", MobAttack.Ram),
            Swarm("Nectar Gnat", MobBody.Moth, "ff8360")),
        [Biome.Hills] = (
            Heavy("Mossback", MobBody.Beetle, "7da347", MobAttack.Ram),
            Runner("Burr Fox", MobBody.Beast, "f38455", MobAttack.RushShot),
            Swarm("Clover Midge", MobBody.Moth, "e0ff74")),
        [Biome.Desert] = (
            Heavy("Mesa Crusher", MobBody.Crab, "c36939", MobAttack.Stomp),
            Runner("Flint Jackal", MobBody.Beast, "ffce76", MobAttack.Pounce),
            Swarm("Sand Needle", MobBody.Wing, "ff9554")),
        [Biome.Mountain] = (
            Heavy("Avalanche Ram", MobBody.Beast, "729ed1", MobAttack.Ram),
            Runner("Ice Skipper", MobBody.Crab, "adfffa", MobAttack.Pounce),
            Swarm("Sleet Sprite", MobBody.Crystal, "90e5ff")),
        [Biome.Underwater] = (
            Heavy("Trench King", MobBody.Crab, "467fb7", MobAttack.Pulse),
            Runner("Jet Shrimp", MobBody.Crab, "ff946b", MobAttack.Ram),
            Swarm("Flash Fry", MobBody.Ray, "74ffcc")),
        [Biome.Caves] = (
            Heavy("Geode Shell", MobBody.Beetle, "7c569d", MobAttack.Pulse),
            Runner("Cinder Tick", MobBody.Beetle, "fc798b", MobAttack.Pounce),
            Swarm("Gloom Pup", MobBody.Ray, "c797ff")),
        [Biome.Ruins] = (
            Heavy("Temple Scarab", MobBody.Beetle, "b78348", MobAttack.Stomp),
            Runner("Gilt Hound", MobBody.Beast, "ffde71", MobAttack.Ram),
            Swarm("Rune Chip", MobBody.Mask, "ffbc55")),
        [Biome.City] = (
            Heavy("Riot Crawler", MobBody.Tread, "4966c5", MobAttack.Pulse),
            Runner("Lane Cutter", MobBody.Tread, "ff469b", MobAttack.RushShot),
            Swarm("Traffic Bug", MobBody.Wing, "4ffaff"))
    };

    public static readonly MobSpecies CommonGround = new("Scrap Springer", MobBody.Tread, "e96938", MobAttack.Pounce, 170, .38f, 1.4f, 235);
    public static readonly MobSpecies CommonAir = new("Relay Skiff", MobBody.Wing, "92a7c5", MobAttack.Fork, 290, .44f, 1.6f, 245);
    public static readonly MobSpecies CommonRunner = new("Salvage Hound", MobBody.Crab, "f27640", MobAttack.RushShot, 240, .4f, 1.55f, 285);
    public static readonly MobSpecies CommonFlyer = new("Tracker Gyro", MobBody.Rotor, "b0c7d8", MobAttack.Seeker, 290, .52f, 2.1f, 168);

    public static readonly Dictionary<Biome, (MobSpecies Ground, MobSpecies Air)> Locals = new()
    {
        [Biome.Industrial] = (
            new("Slag Roller", MobBody.Tread, "ff932e", MobAttack.Ram, 235, .43f, 1.6f, 340),
            new("Arc Welder", MobBody.Sentry, "ffb727", MobAttack.Volley, 280, .42f, 1.9f, 215)),
        [Biome.Station] = (
            new("Lockdown Coil", MobBody.Sentry, "e65a87", MobAttack.Pulse, 132, .38f, 1.7f, 84),
            new("Breach Probe", MobBody.Wing, "bb83ff", MobAttack.Snipe, 320, .62f, 1.8f, 435)),
        [Biome.Jungle] = (
            new("Barb Orchid", MobBody.Bloom, "fe4974", MobAttack.Fan, 290, .39f, 1.8f, 180),
            new("Lance Wasp", MobBody.Moth, "f8c93b", MobAttack.Dive, 255, .32f, 1.35f, 390)),
        [Biome.Hills] = (
            new("Briar Hare", MobBody.Beast, "a4cb49", MobAttack.Pounce, 215, .3f, 1.1f, 300),
            new("Seed Sail", MobBody.Moth, "ffa7cd", MobAttack.Rain, 170, .36f, 1.45f, 155)),
        [Biome.Desert] = (
            new("Glass Cactus", MobBody.Bloom, "6fc27c", MobAttack.Nova, 210, .46f, 2.1f, 166),
            new("Dune Skate", MobBody.Ray, "ffad51", MobAttack.Fork, 275, .34f, 1.5f, 205)),
        [Biome.Mountain] = (
            new("Frost Tusk", MobBody.Beast, "99deff", MobAttack.Ram, 280, .48f, 1.8f, 415),
            new("Rime Kite", MobBody.Wing, "deedff", MobAttack.Rain, 195, .42f, 1.75f, 265)),
        [Biome.Underwater] = (
            new("Shock Anemone", MobBody.Bloom, "ff78b8", MobAttack.Pulse, 150, .45f, 1.6f, 102),
            new("Lantern Jelly", MobBody.Bell, "49eccd", MobAttack.Nova, 245, .52f, 2.2f, 130)),
        [Biome.Caves] = (
            new("Shard Maw", MobBody.Beast, "b17cec", MobAttack.Volley, 260, .4f, 1.75f, 195),
            new("Echo Bat", MobBody.Ray, "9865de", MobAttack.Dive, 220, .29f, 1.05f, 325)),
        [Biome.Ruins] = (
            new("Sun Idol", MobBody.Idol, "e8a140", MobAttack.Snipe, 315, .58f, 2, 385),
            new("Glyph Wisp", MobBody.Idol, "ffde79", MobAttack.Fan, 285, .48f, 1.75f, 195)),
        [Biome.City] = (
            new("Patrol Jack", MobBody.Tread, "538bec", MobAttack.Fork, 300, .36f, 1.4f, 270),
            new("Pursuit Dart", MobBody.Wing, "29dffc", MobAttack.Dive, 295, .46f, 1.6f, 460))
    };

    public static readonly Dictionary<Biome, (MobSpecies Ground, MobSpecies Air)> Alternates = new()
    {
        [Biome.Industrial] = (
            new("Kiln Lobber", MobBody.Cannon, "ff592f", MobAttack.Mortar, 300, .48f, 1.7f, 285),
            new("Rivet Rotor", MobBody.Rotor, "ffbd38", MobAttack.Sweep, 270, .36f, 1.65f, 224)),
        [Biome.Station] = (
            new("Quarantine Pylon", MobBody.Crystal, "f464aa", MobAttack.Mark, 245, .68f, 1.95f, 48),
            new("Orbit Reclaimer", MobBody.Mask, "ac9eff", MobAttack.Recall, 240, .41f, 2, 315)),
        [Biome.Jungle] = (
            new("Spore Chimney", MobBody.Fungus, "e5ff48", MobAttack.Mortar, 250, .38f, 1.6f, 340),
            new("Vine Viper", MobBody.Serpent, "4ed97f", MobAttack.Helix, 265, .4f, 1.7f, 188)),
        [Biome.Hills] = (
            new("Thistle Imp", MobBody.Crab, "ffbc66", MobAttack.Backflip, 175, .31f, 1.45f, 212),
            new("Pollen Weevil", MobBody.Beetle, "c7f051", MobAttack.Strafe, 220, .35f, 1.6f, 180)),
        [Biome.Desert] = (
            new("Dune Pincer", MobBody.Crab, "ed934b", MobAttack.RushShot, 255, .33f, 1.65f, 325),
            new("Mirage Coil", MobBody.Serpent, "ffe386", MobAttack.Spiral, 225, .44f, 1.8f, 149)),
        [Biome.Mountain] = (
            new("Glacier Scarab", MobBody.Beetle, "77caff", MobAttack.Stomp, 195, .4f, 1.7f, 250),
            new("Hail Prism", MobBody.Crystal, "cdefff", MobAttack.Mark, 275, .58f, 1.7f, 37)),
        [Biome.Underwater] = (
            new("Reef Snapper", MobBody.Crab, "ff6b74", MobAttack.Sweep, 230, .32f, 1.55f, 172),
            new("Current Eel", MobBody.Serpent, "32f3eb", MobAttack.Seeker, 290, .45f, 2.15f, 145)),
        [Biome.Caves] = (
            new("Basalt Toad", MobBody.Beast, "925fa9", MobAttack.Stomp, 235, .43f, 1.8f, 315),
            new("Echo Shard", MobBody.Crystal, "db8bff", MobAttack.Recall, 210, .34f, 1.85f, 268)),
        [Biome.Ruins] = (
            new("Twin Reliquary", MobBody.Mask, "d09c52", MobAttack.Helix, 295, .5f, 1.75f, 232),
            new("Orrery Keeper", MobBody.Rotor, "ffdf89", MobAttack.Spiral, 260, .51f, 2, 190)),
        [Biome.City] = (
            new("Rooftop Courier", MobBody.Tread, "46b4ff", MobAttack.Backflip, 210, .33f, 1.4f, 292),
            new("Skyline Interceptor", MobBody.Wing, "ff5396", MobAttack.Strafe, 285, .39f, 1.55f, 275))
    };
}
