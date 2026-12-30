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
    static MobRoster()
    {
        foreach (Biome zone in System.Enum.GetValues<Biome>())
        {
            var habitat = MissionRoute.Habitat(zone);
            if (habitat == zone) continue;
            Alternates[zone] = Alternates[habitat];
            GroundPacks[zone] = GroundPacks[habitat];
            Reinforcements[zone] = Reinforcements[habitat];
        }
    }

    public static readonly MobSpecies SiegeWalker = new("Siege Walker", MobBody.SiegeWalker, "da6939",
        MobAttack.Mortar, 310, .74f, 2.35f, 225, MobRole.Heavy);
    public static readonly MobSpecies Carrier = new("Storm Carrier", MobBody.Carrier, "728ec9",
        MobAttack.Rain, 180, .72f, 2.4f, 175, MobRole.Heavy);

    // Light rivals ride the middle line. Interceptors guard the last jump
    // from above, using the local chassis and a separate attack pattern.
    internal static (MobSpecies Rider,MobSpecies Flyer) RailPatrol(Biome zone)
    {
        var (rider,shot,flyer,air) = zone switch
        {
            Biome.Industrial => ("Flux Rat",MobAttack.Pulse,"Spark Cutter",MobAttack.Strafe),
            Biome.Station => ("Seal Runner",MobAttack.Mark,"Hull Needle",MobAttack.Dive),
            Biome.Jungle => ("Vine Skater",MobAttack.Fork,"Canopy Hornet",MobAttack.Rain),
            Biome.Hills => ("Burr Racer",MobAttack.Recall,"Pollen Glider",MobAttack.Dive),
            Biome.Desert => ("Sand Racer",MobAttack.Snipe,"Glasswing",MobAttack.Strafe),
            Biome.Mountain => ("Ice Carver",MobAttack.Pulse,"Peak Harrier",MobAttack.Dive),
            Biome.Underwater => ("Coral Slider",MobAttack.Mark,"Surf Bell",MobAttack.Helix),
            Biome.Caves => ("Crystal Grub",MobAttack.Recall,"Dripstone Kite",MobAttack.Rain),
            Biome.Ruins => ("Relic Skater",MobAttack.Fork,"Temple Watcher",MobAttack.Mark),
            Biome.City => ("Neon Courier",MobAttack.Snipe,"Traffic Hawk",MobAttack.Strafe),
            Biome.Asteroid => ("Orbit Crawler",MobAttack.Pulse,"Comet Shard",MobAttack.Dive),
            Biome.Barrens => ("Fault Runner",MobAttack.Fork,"Cinder Skate",MobAttack.Strafe),
            Biome.Outpost => ("Signal Jack",MobAttack.Mark,"Beacon Seeker",MobAttack.Helix),
            Biome.Hangar => ("Launch Dolly",MobAttack.Recall,"Bay Hornet",MobAttack.Dive),
            Biome.GunDeck => ("Fuse Skater",MobAttack.Snipe,"Flak Spotter",MobAttack.Rain),
            Biome.Reactor => ("Coil Rider",MobAttack.Pulse,"Plasma Eel",MobAttack.Strafe),
            Biome.Caldera => ("Magma Skater",MobAttack.Fork,"Flare Moth",MobAttack.Dive),
            Biome.Dynamo => ("Volt Runner",MobAttack.Recall,"Arc Hunter",MobAttack.Strafe),
            Biome.SunDunes => ("Mirror Beetle",MobAttack.Mark,"Corona Kite",MobAttack.Helix),
            Biome.Abyss => ("Shadow Racer",MobAttack.Snipe,"Chasm Owl",MobAttack.Dive),
            Biome.IceFjord => ("Floe Skater",MobAttack.Recall,"Rime Dart",MobAttack.Rain),
            Biome.Wildwood => ("Bark Rider",MobAttack.Pulse,"Thistle Moth",MobAttack.Helix),
            _ => throw new System.ArgumentOutOfRangeException(nameof(zone))
        };
        var native = Locals[zone];
        float power = shot switch { MobAttack.Pulse => 83, MobAttack.Mark => 45, MobAttack.Snipe => 345, _ => 215 };
        float speed = air switch { MobAttack.Dive => 355, MobAttack.Rain => 186, MobAttack.Mark => 52, _ => 250 };
        return (new(rider,GroundPacks[zone].Body,native.Ground.Shell,shot,
                shot==MobAttack.Pulse ? 146 : 244,.52f,1.75f,power,MobRole.Runner),
            new(flyer,native.Air.Body,MissionRoute.Regions[(int)zone].Accent,air,
                air==MobAttack.Rain ? 175 : 262,.57f,1.88f,speed,MobRole.Runner));
    }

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
        [Biome.City] = PackRunner("Curb Hopper", MobBody.Tread, "48efff"),
        [Biome.Asteroid] = PackRunner("Pit Digger", MobBody.Crab, "94a6cb"),
        [Biome.Barrens] = PackRunner("Flint Mite", MobBody.Beetle, "e39463"),
        [Biome.Outpost] = PackRunner("Survey Bug", MobBody.Tread, "faca58"),
        [Biome.Hangar] = PackRunner("Tow Jack", MobBody.Tread, "75d8ff"),
        [Biome.GunDeck] = PackRunner("Fuse Runner", MobBody.Crab, "ff7c58"),
        [Biome.Reactor] = PackRunner("Heat Sink", MobBody.Beetle, "48fcd2")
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
            Swarm("Traffic Bug", MobBody.Wing, "4ffaff")),
        [Biome.Asteroid] = (
            Heavy("Ore Hauler", MobBody.Tread, "809aad", MobAttack.Ram),
            Runner("Prospector", MobBody.Crab, "d5a954", MobAttack.Pounce),
            Swarm("Core Sample", MobBody.Crystal, "adc9ff")),
        [Biome.Barrens] = (
            Heavy("Fault Breaker", MobBody.Beetle, "9b6152", MobAttack.Stomp),
            Runner("Ridgeback", MobBody.Beast, "edaf88", MobAttack.Ram),
            Swarm("Cinder Kite", MobBody.Wing, "e37a47")),
        [Biome.Outpost] = (
            Heavy("Bunker Guard", MobBody.Tread, "b49262", MobAttack.Pulse),
            Runner("Lookout", MobBody.Tread, "ffc079", MobAttack.RushShot),
            Swarm("Spotter", MobBody.Rotor, "f5dd82")),
        [Biome.Hangar] = (
            Heavy("Deck Tractor", MobBody.Tread, "477fb2", MobAttack.Ram),
            Runner("Launch Hook", MobBody.Crab, "6acdff", MobAttack.Pounce),
            Swarm("Escort", MobBody.Wing, "63b4ff")),
        [Biome.GunDeck] = (
            Heavy("Shell Loader", MobBody.Crab, "ac5439", MobAttack.Stomp),
            Runner("Breach Team", MobBody.Tread, "ff7e63", MobAttack.RushShot),
            Swarm("Tracer", MobBody.Wing, "ffd28f")),
        [Biome.Reactor] = (
            Heavy("Core Keeper", MobBody.Tread, "55abbb", MobAttack.Pulse),
            Runner("Flux Runner", MobBody.Beetle, "6de4bf", MobAttack.Ram),
            Swarm("Arc Spark", MobBody.Rotor, "64ffdc"))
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
            new("Pursuit Dart", MobBody.Wing, "29dffc", MobAttack.Dive, 295, .46f, 1.6f, 460)),
        [Biome.Asteroid] = (
            new("Rock Hopper", MobBody.Crab, "ab94cf", MobAttack.Pounce, 194, .36f, 1.4f, 295),
            new("Drift Shard", MobBody.Crystal, "9fcafa", MobAttack.Recall, 240, .43f, 1.8f, 285)),
        [Biome.Barrens] = (
            new("Stone Ram", MobBody.Beast, "dc986b", MobAttack.Ram, 250, .41f, 1.6f, 390),
            new("Ash Glider", MobBody.Ray, "d9a381", MobAttack.Rain, 182, .48f, 1.75f, 167)),
        [Biome.Outpost] = (
            new("Relay Guard", MobBody.Sentry, "eebc66", MobAttack.Snipe, 320, .61f, 1.8f, 425),
            new("Range Finder", MobBody.Rotor, "d8c49b", MobAttack.Sweep, 277, .44f, 1.65f, 221)),
        [Biome.Hangar] = (
            new("Deck Marshal", MobBody.Tread, "619eff", MobAttack.RushShot, 238, .38f, 1.55f, 270),
            new("Picket Fighter", MobBody.Wing, "99eaff", MobAttack.Strafe, 291, .37f, 1.6f, 280)),
        [Biome.GunDeck] = (
            new("Broadside Gun", MobBody.Cannon, "d56443", MobAttack.Mortar, 307, .53f, 1.9f, 277),
            new("Fire Control", MobBody.Sentry, "fd947c", MobAttack.Volley, 292, .42f, 1.9f, 220)),
        [Biome.Reactor] = (
            new("Arc Coil", MobBody.Sentry, "4bcbb6", MobAttack.Pulse, 148, .42f, 1.6f, 91),
            new("Coolant Wyrm", MobBody.Serpent, "7effed", MobAttack.Helix, 263, .45f, 1.8f, 190)),
        [Biome.Caldera] = (
            new("Lava Lobber", MobBody.Cannon, "ff572b", MobAttack.Mortar, 275, .5f, 1.75f, 272),
            new("Ash Moth", MobBody.Moth, "ffa64b", MobAttack.Rain, 179, .45f, 1.8f, 164)),
        [Biome.Dynamo] = (
            new("Polar Coil", MobBody.Sentry, "ffbd31", MobAttack.Pulse, 148, .4f, 1.75f, 93),
            new("Arc Relay", MobBody.Rotor, "ffe752", MobAttack.Fork, 285, .42f, 1.6f, 240)),
        [Biome.SunDunes] = (
            new("Sun Lens", MobBody.Idol, "ffeca9", MobAttack.Snipe, 310, .6f, 1.9f, 390),
            new("Mirror Kite", MobBody.Ray, "fff7d8", MobAttack.Sweep, 267, .41f, 1.7f, 223)),
        [Biome.Abyss] = (
            new("Deep Lurker", MobBody.Crab, "a883ff", MobAttack.Pounce, 184, .41f, 1.6f, 260),
            new("Night Eye", MobBody.Mask, "ce86ff", MobAttack.Recall, 245, .46f, 1.9f, 304)),
        [Biome.IceFjord] = (
            new("Icebreaker", MobBody.Beetle, "82d6ff", MobAttack.Ram, 247, .46f, 1.75f, 384),
            new("Snow Squall", MobBody.Crystal, "98ecff", MobAttack.Fan, 273, .47f, 1.9f, 185)),
        [Biome.Wildwood] = (
            new("Seed Pod", MobBody.Bloom, "a3ed65", MobAttack.Nova, 221, .49f, 2.1f, 150),
            new("Bramble Fly", MobBody.Moth, "71ef8d", MobAttack.Dive, 247, .35f, 1.4f, 360))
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
            new("Skyline Interceptor", MobBody.Wing, "ff5396", MobAttack.Strafe, 285, .39f, 1.55f, 275)),
        [Biome.Asteroid] = (
            new("Seam Splitter", MobBody.Cannon, "bd996f", MobAttack.Mortar, 303, .5f, 1.8f, 281),
            new("Claim Jumper", MobBody.Rotor, "99abdf", MobAttack.Dive, 253, .34f, 1.4f, 385)),
        [Biome.Barrens] = (
            new("Crag Scarab", MobBody.Beetle, "d67f51", MobAttack.Stomp, 208, .46f, 1.7f, 267),
            new("Dust Devil", MobBody.Serpent, "ffe5ae", MobAttack.Spiral, 238, .46f, 1.8f, 150)),
        [Biome.Outpost] = (
            new("Sentry Cart", MobBody.Tread, "ec9254", MobAttack.Fork, 294, .39f, 1.5f, 255),
            new("Signal Flare", MobBody.Wing, "ffe189", MobAttack.Seeker, 282, .47f, 2.1f, 160)),
        [Biome.Hangar] = (
            new("Dock Rat", MobBody.Crab, "5393e2", MobAttack.Backflip, 193, .37f, 1.49f, 262),
            new("Catapult Dart", MobBody.Wing, "80dbff", MobAttack.Dive, 285, .4f, 1.5f, 410)),
        [Biome.GunDeck] = (
            new("Range Officer", MobBody.Sentry, "ffc28b", MobAttack.Snipe, 318, .6f, 1.8f, 410),
            new("Flak Drone", MobBody.Rotor, "ff9066", MobAttack.Fan, 278, .48f, 1.7f, 188)),
        [Biome.Reactor] = (
            new("Flux Regulator", MobBody.Crystal, "79faca", MobAttack.Mark, 256, .64f, 1.9f, 46),
            new("Plasma Vent", MobBody.Sentry, "82efd9", MobAttack.Nova, 226, .49f, 2.1f, 147))
    };
}
