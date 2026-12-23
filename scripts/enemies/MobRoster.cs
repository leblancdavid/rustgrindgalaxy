using System.Collections.Generic;

public enum MobAttack
{
    Ram, Pounce, Dive, Pulse, Fan, Fork, Volley, Snipe, Nova, Rain,
    Mortar, Sweep, Mark, Recall, Backflip, Strafe, Stomp, Helix, RushShot, Spiral, Seeker
}
public enum MobBody
{
    Tread, Sentry, Wing, Bloom, Beast, Moth, Ray, Bell, Idol,
    Cannon, Rotor, Fungus, Crab, Serpent, Beetle, Crystal, Mask
}

public record MobSpecies(string Name, MobBody Body, string Shell, MobAttack Attack,
    float Range, float Windup, float Recovery, float Speed);

public static class MobRoster
{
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
