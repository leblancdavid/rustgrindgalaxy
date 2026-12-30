"""Build the guide from 16:9 menu, ship, enemy, mission, riding and recovery captures."""
import os
import re
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont


source = Path(os.environ["APPDATA"]) / "Godot/app_userdata/Rust Grind Galaxy"
output = Path(__file__).resolve().parents[1] / "docs/art"
font = ImageFont.truetype("C:/Windows/Fonts/segoeuib.ttf", 23)


def shot(name, folder=source):
    with Image.open(folder / f"smoke-{name}.png") as image:
        return image.convert("RGB").resize((1920, 1080), Image.Resampling.LANCZOS)


def label(sheet, x, y, text):
    ImageDraw.Draw(sheet).text((x, y), text, fill="#e0e9ef", font=font, anchor="mm")


def inventory_gallery():
    """UiSmoke's two swap directions and the choices for an individual module or chip."""
    for name, views in [
        ("InventorySwap", ("swap", "replace-equipped", "swap-parts", "swap-chip")),
        ("TrickSockets", ("mixed", "sockets", "module", "loose-upgrade")),
    ]:
        sheet = Image.new("RGB", (1928, 1088), "#0a1121")
        for i, view in enumerate(views):
            frame = shot("ui-" + view).resize((960, 540), Image.Resampling.LANCZOS)
            sheet.paste(frame, (968 * (i % 2), 548 * (i // 2)))
        sheet.save(output / f"{name}.jpg", quality=95, subsampling=0)


def console_gallery():
    """UiSmoke's full-kit ride and the equipment behind it."""
    inventory_gallery()
    sheet = Image.new("RGB", (1920, 1628), "#0a1121")
    sheet.paste(shot("ui-correction"))
    for i, name in enumerate(["ui-mixed", "ui-overview"]):
        sheet.paste(shot(name).resize((960, 540), Image.Resampling.LANCZOS), (960*i, 1088))
    sheet.save(output / "RiderConsole.jpg", quality=94, subsampling=0)
    strip = Image.new("RGB", (1264, 192), "#0a1121")
    for i, name in enumerate(["ui-hull", "ui-damaged", "ui-correction"]):
        strip.paste(shot(name).crop((250, 888, 666, 1080)), (424*i, 0))
    strip.save(output / "HullIntegrity.png", optimize=True)


ITEM_ICONS = ("library-heelflip", "library-corkscrew", "ui-nose", "library-cannonball",
              "library-darkslide", "gear-ride-part", "gear-inventory")
LEVEL_ICONS = ("campaign-inventory", "inventory-prestige", "synergy-bag", "synergy-chromatic")


def item_icon_gallery():
    """Inventory, inspector, quality key and one chip before and after reaching Chromatic."""
    sheet = Image.new("RGB", (1192, 1104), "#0a1121")
    sheet.paste(shot("inventory-prestige").crop((30, 114, 590, 942)))
    for i, name in enumerate(ITEM_ICONS):
        sheet.paste(shot(name).crop((1246, 136, 1866, 250)), (572, 119*i))
    sheet.paste(shot("campaign-inventory").crop((30, 678, 590, 942)), (0, 840))
    for i, name in enumerate(("synergy-bag", "synergy-chromatic")):
        frame = shot(name)
        socket = frame.crop((1258, 354, 1450, 538))
        details = frame.crop((1246, 636, 1820, 724))
        sheet.paste(socket.resize((134, 128), Image.Resampling.LANCZOS), (572, 840+136*i))
        sheet.paste(details.resize((480, 74), Image.Resampling.LANCZOS), (712, 867+136*i))
    sheet.save(output / "ItemIcons.png", optimize=True)


def icon_catalog():
    """Practice inspector and Foundry previews from Sector and Ship --540p --icon-guide."""
    project = Path(__file__).resolve().parents[1]
    fonts = project / "assets/ui/fonts"
    body = fonts / "barlowsemicondensed/BarlowSemiCondensed-Medium.ttf"
    title = ImageFont.truetype(fonts / "chakrapetch/ChakraPetch-Bold.ttf", 22)
    key = ImageFont.truetype(body, 18)
    sheet = Image.new("RGB", (1848, 1128), "#091022")
    pen = ImageDraw.Draw(sheet)

    def panel(i, name, legend=""):
        x, y = 16 + 916*(i % 2), 12 + 556*(i // 2)
        pen.rectangle((x, y+4, x+4, y+26), fill="#ff5827")
        pen.text((x+16, y+15), name.upper(), fill="#ffcc44", font=title, anchor="lm")
        pen.text((x+880, y+15), legend, fill="#b4c6dc", font=key, anchor="rm")
        with Image.open(source / f"smoke-icons-{name}.png") as image:
            return x, y, image.convert("RGB")

    for i, (family, legend) in enumerate([
        ("Flips", "X roll    /    Y spin    /    Z pitch              I = 180°     II = 360°     IV = 720°"),
        ("Grabs", "Nose to the right    /    Far edge above    /    Near edge below"),
        ("Grinds", "Rail contact    /    Board position    /    Entry turn"),
    ]):
        x, y, screen = panel(i, family, legend)
        seen = set()
        for col in range(0, 900, 300):
            for row in range(0, 480, 60):
                tile = screen.crop((col, row, col+296, row+59))
                seen.add(tile.crop((0, 3, 54, 57)).tobytes())
                # Keep the name and motion line, omitting the repeated Practice tag.
                name, motion = tile.crop((55, 0, 227, 22)), tile.crop((55, 41, 296, 59))
                tile.paste(tile.crop((55, 22, 296, 23)).resize((241, 59)), (55, 0))
                tile.paste(name, (55, 7))
                tile.paste(motion, (55, 32))
                sheet.paste(tile, (x+col, y+42+row))
        assert len(seen) == 24, f"Repeated {family} icon"

    x, y, screen = panel(3, "Chips")
    modules = project / "scripts/modules"
    catalog = (modules / "SubmoduleCatalog.Actives.cs").read_text(encoding="utf-8")
    names = re.findall(r'Add\((\w+), (\w+), "\w+", "([^"]+)"', catalog)
    wheel = (modules / "MineralWheel.cs").read_text(encoding="utf-8").split("});", 1)[0]
    roles = ["Offense", "Defense", "Movement", "Utility"]
    for i, role in enumerate(roles):
        pen.text((x+225*i+(147 if i == 0 else 112), y+15), role.upper(),
                 fill="#6cf9ee", anchor="mm", font=title.font_variant(size=15))
        if i:
            pen.line((x+225*i-1, y+40, x+225*i-1, y+520), fill="#263654")
    seen = set()
    for i, mineral in enumerate(re.findall(r"MineralType\.(\w+)", wheel)):
        effects = [(role, name) for m, role, name in names if m == mineral]
        assert [role for role, _ in effects] == [r for r in roles for _ in range(3)]
        for j, (_, name) in enumerate(effects):
            icon = screen.crop((j*58, i*58, (j+1)*58, (i+1)*58))
            seen.add(icon.tobytes())
            cx, top = x+37+j*75, y+40+82*i
            sheet.paste(icon.resize((47, 47), Image.Resampling.LANCZOS), (cx-23, top))
            face = key.font_variant(size=13)
            while max(map(face.getlength, name.split())) > 72:
                face = face.font_variant(size=face.size-1)
            lines = name.split() if face.getlength(name) > 70 else [name]
            for line, text in enumerate(lines):
                pen.text((cx, top+53+line*14), text, font=face, fill="#f5f6ed", anchor="mm")
    assert len(seen) == 72, "Missing or repeated chip icon"
    sheet.save(output / "TrickAndChipIcons.png", optimize=True)


def gear_gallery():
    """GearSmoke --campaign --1080p: neutral kit, preview and three equipped minerals."""
    sheet = Image.new("RGB", (1824, 1420), "#0a1121")
    for i, (name, caption, slot) in enumerate([
        ("default", "No rider gear", "Visor"),
        ("visor", "Azure Visor preview", "Hull"),
        ("inventory", "Azure Visor · Verdant Hull · Umbra Board", "Board"),
    ]):
        x = 612*i
        label(sheet, x+300, 26, caption)
        sheet.paste(shot("gear-"+name).crop((606, 116, 1206, 944)), (x, 52))
        label(sheet, x+300, 906, slot+" drop")
        sheet.paste(shot("gear-"+slot+"Drop").crop((510, 150, 1110, 638)), (x, 932))
    sheet.save(output / "RiderGear.jpg", quality=94, subsampling=0)


def opening_gallery():
    sheet = Image.new("RGB", (1280, 1146), "#111b2b")
    sheet.paste(shot("menu-title").resize((1280, 720), Image.Resampling.LANCZOS))
    for i, name in enumerate(["prologue", "prologue-raid", "prologue-repair", "prologue-signal"]):
        frame = shot(name).crop((0, 0, 1920, 620))
        sheet.paste(frame.resize((636, 205), Image.Resampling.LANCZOS), (644*(i%2), 728+213*(i//2)))
    sheet.save(output / "Opening.jpg", quality=94)


def menu_gallery():
    """Four views of the same selection from MenuSmoke --menu-preview --1080p."""
    looks = [("original", "Original", "#b1c4cd"), ("overdrive", "A   /   Overdrive  (default)", "#ffcc44"),
             ("orbit", "B   /   Orbit", "#6cf9ee"), ("ticket", "C   /   Ticket", "#ff744c")]
    for page, name in [("continue", "MenuCandidates"), ("slots", "MenuSlots"), ("ride", "MenuPause")]:
        sheet = Image.new("RGB", (1932, 1176), "#121d2b")
        for i, (look, caption, color) in enumerate(looks):
            x, y = i%2*972, i//2*588
            draw = ImageDraw.Draw(sheet)
            draw.rectangle((x+16, y+14, x+20, y+35), fill=color)
            draw.text((x+34, y+24), caption, font=font, fill="#eef5fa", anchor="lm")
            frame = shot(f"look-{page}-{look}").resize((960,540), Image.Resampling.LANCZOS)
            sheet.paste(frame, (x, y+48))
        sheet.save(output / f"{name}.jpg", quality=94, subsampling=0)


OVERDRIVE_FRAMES = ("menu-display", "bridge-empty", "ui-sockets", "preview-install",
                    "ui-correction", "campaign-results")


def panel_gallery(frames, filename):
    rows = (len(frames) + 1) // 2
    sheet = Image.new("RGB", (1932, 552 * rows - 12), "#0a1121")
    for i, name in enumerate(frames):
        frame = shot(name).resize((960, 540), Image.Resampling.LANCZOS)
        sheet.paste(frame, (972*(i%2), 552*(i//2)))
    sheet.save(output / filename, quality=95, subsampling=0)


def overdrive_gallery():
    """Settings, discovery, equipment and the ride from Menu, Campaign and Ui smoke runs."""
    panel_gallery(OVERDRIVE_FRAMES, "Overdrive.jpg")


def mine_gallery():
    """PrologueSmoke --campaign --540p: follow the pipe from the mine to the ship."""
    panel_gallery(("mine-start", "mine-grind", "mine-bays", "mine-yard", "mine-wall",
                   "mine-ledge", "mine-grab", "mine-gate", "mine-transfer", "mine-ship"), "ShaftNine.jpg")


def discovery_gallery():
    """DiscoverySmoke --campaign --1080p: two scans, a landing and the chart after reload."""
    panel_gallery(("first-probe", "first-coordinate", "probe-prices", "second-coordinate",
                   "second-discovery", "known-mission"), "MissionDiscovery.jpg")
    panel_gallery(("charted-landing", "second-coordinate", "second-discovery", "known-mission"), "OrbitalMap.jpg")


def power_gallery():
    """FirstFlightSmoke seed 736 and KeeperSmoke seed 731 with --ranged-flips."""
    panel_gallery(("first-paid-clear", "first-power-gain", "guardian-flip-1", "last-ranged-trick"), "PowerGain.jpg")


def practice_gallery():
    """PracticeSmoke --campaign --540p: timing, tap versus hold, and a chill combo."""
    panel_gallery(("hold-details", "hold-practice", "chill-practice", "shatter-practice"), "PracticeTricks.jpg")


def momentum_gallery():
    """MomentumSmoke --campaign --survey-seed=731 --1080p: Practice and a campaign revisit."""
    panel_gallery(("building-speed", "manual", "full-speed", "dodge", "ride-wall", "sky-rail"), "Momentum.jpg")
    panel_gallery(("landing-Perfect", "landing-Good", "landing-OK", "landing-Bad"), "Landings.jpg")


FEEDBACK_FRAMES = ("manual", "rail-lumen", "ride-wall", "sky-rail", "mastery-signal-4", "strike-guides",
                   "menu-title", "menu-pause", "next-sector", "foundry", "campaign-results", "first-inventory")
STORY_FRAMES = [f"story-{i}" for i in range(6)] + ["epilogue", "family-home"]
STRIKE_PAIRS = [("keeper" if i == 0 else f"strike-{i}", f"impact-{i}") for i in range(6)]


def feedback_gallery():
    """Windowed Sector, Campaign, Menu, Momentum, MineralRail and Mastery smoke captures."""
    panel_gallery(FEEDBACK_FRAMES, "RideFeedback.jpg")
    panel_gallery(STORY_FRAMES, "Homecoming.jpg")
    # Keep the camera, timing edge and player together in both columns.
    sheet = Image.new("RGB", (1932, len(STRIKE_PAIRS)*450-12), "#0a1121")
    for sector, pair in enumerate(STRIKE_PAIRS):
        for column, name in enumerate(pair):
            frame = shot(name).crop((0, 0, 1920, 876)).resize((960, 438), Image.Resampling.LANCZOS)
            sheet.paste(frame, (972*column, 450*sector))
    sheet.save(output / "GuardianStrikes.jpg", quality=94, subsampling=0)


def arena_gallery():
    """RouteSmoke --540p: the same damaged guardian at respawn and on re-entry."""
    panel_gallery(("guardian-respawn", "guardian-4"), "ArenaCheckpoint.jpg")


EVENT_FRAMES = ("dome-wave", "parkour", "grind-line", "damage-rush", "freestyle")


def event_gallery():
    """EventSmoke --campaign --1080p: the dome and the four bonus courses."""
    sheet = Image.new("RGB", (1600, 1816), "#0a1121")
    sheet.paste(shot(EVENT_FRAMES[0]).resize((1600, 900), Image.Resampling.LANCZOS))
    for i, name in enumerate(EVENT_FRAMES[1:]):
        frame = shot(name).resize((796, 448), Image.Resampling.LANCZOS)
        sheet.paste(frame, (804*(i%2), 910+458*(i//2)))
    sheet.save(output / "RouteEvents.jpg", quality=94, subsampling=0)


def ship_gallery():
    sheet = Image.new("RGB", (1488, 916), "#111b2b")
    for i, (name, center, caption) in enumerate([
        ("deck", 216, "Refinery vessels"),
        ("deck", 588, "Augment workbench"),
        ("bridge-chart", 960, "Navigation globe"),
        ("ship-upgraded", 1332, "Hull and ollie: level 1"),
        ("deck", 1704, "Docked"),
        ("ship-away", 1704, "On expedition"),
        ("ship-returned", 1704, "Cargo ready"),
        ("ship-upgraded", 1704, "Mining ship: level 1"),
    ]):
        x, y = (i%4)*372, (i//4)*298
        sheet.paste(shot(name).crop((center-183, 554, center+183, 800)), (x+3, y))
        label(sheet, x+186, y+269, caption)
    sheet.paste(shot("deck").crop((0, 479, 1920, 892)).resize((1488, 320), Image.Resampling.LANCZOS), (0, 596))
    sheet.save(output / "CrewDeck.jpg", quality=96)


def destination_gallery():
    sheet = Image.new("RGB", (1088, 648), "#111b2b")
    for i, site in enumerate([0, 3, 1, 2]):
        sheet.paste(shot(f"destination-{site}").crop((740, 276, 1828, 432)), (0, 164*i))
    sheet.save(output / "Destinations.jpg", quality=95)


def ghost_gallery():
    sheet = Image.new("RGB", (1200, 975), "#111b2b")
    for name, rect, x, caption in [
        ("ghost", (604, 360, 1004, 688), 0, "Riders together"),
        ("ghost-lead", (562, 360, 1354, 688), 408, "P1 pulls ahead"),
    ]:
        sheet.paste(shot(name).crop(rect), (x, 0))
        label(sheet, x+(rect[2]-rect[0])//2, 351, caption)
    flip = shot("ghost-flip").crop((480, 0, 1920, 650))
    sheet.paste(flip.resize((1200, 542), Image.Resampling.LANCZOS), (0, 382))
    label(sheet, 600, 946, "P1 replay during a flip")
    sheet.save(output / "GhostRace.jpg", quality=96)


def signal_gallery():
    sheet = Image.new("RGB", (1448, 1428), "#111b2b")
    for i, (name, caption) in enumerate([
        ("patrol", "Raider, scout, live trap, scrap and mineral"),
        ("suppressed", "Trap suppressed"),
        ("checkpoint-idle", "Checkpoint ahead"),
        ("checkpoint-on", "Respawn point saved"),
        ("beacon-firing", "Signal launching"),
        ("beacon-sky", "Beam at riding distance"),
        ("gate-locked", "Extraction locked"),
        ("gate-ready", "Ready to extract"),
    ]):
        x, y = 728*(i%2), 358*(i//2)
        frame = shot(name).resize((720, 405), Image.Resampling.LANCZOS)
        top = [50, 34, 0, 55][i//2]
        sheet.paste(frame.crop((0, top, 720, top+308)), (x, y))
        label(sheet, x+360, y+330, caption)
    sheet.save(output / "RouteSignals.jpg", quality=96)


def beacon_gallery():
    """DownhillSmoke --all-biomes: keep the top edge visible in every shot."""
    zones = ["Hills", "Desert", "Mountain", "Jungle", "Caves", "Underwater", "Ruins", "City", "Industrial"]
    sheet = Image.new("RGB", (1744, 1104), "#111b2b")
    for i, zone in enumerate(zones):
        x, y = 584*(i%3), 368*(i//3)
        sheet.paste(shot(f"uplink-{zone}").resize((576, 324), Image.Resampling.LANCZOS), (x, y))
        label(sheet, x+288, y+345, zone)
    sheet.save(output / "BeaconViews.jpg", quality=95)


def salvage_gallery():
    variants = (source / "smoke-salvage-types.png").exists()
    sheet = Image.new("RGB", (1448, 1546 if variants else 690), "#111b2b")
    for i, (name, top, caption) in enumerate([
        ("salvage", 108, "Crate, scrap pile and mineral patch"),
        ("fragments", 38, "Debris and collectible drops"),
    ]):
        frame = shot(name).resize((720, 405), Image.Resampling.LANCZOS)
        sheet.paste(frame.crop((0, top, 720, top+292)), (728*i, 0))
        label(sheet, 728*i+360, 316, caption)
    sheet.paste(shot("pads").crop((0, 352, 1920, 730)).resize((1448, 285), Image.Resampling.LANCZOS), (0, 348))
    for i, caption in enumerate(["Boost", "Launch", "Grind boost"]):
        label(sheet, 256+i*468, 660, caption)
    if variants:
        sheet.paste(shot("salvage-types").resize((1448, 815), Image.Resampling.LANCZOS), (0, 690))
        for i, caption in enumerate(["Containers", "Scrap", "Mineral patches"]):
            label(sheet, 298+i*426, 1522, caption)
    sheet.save(output / "Salvage.jpg", quality=96)
    if (source / "smoke-salvage-pull.png").exists():
        shot("salvage-pull").save(output / "SalvageRide.jpg", quality=95, subsampling=0)


def riding_gallery():
    shots = [
        ("edge-jump", 648, 372, "Takeoff"),
        ("touchdown", 810, 560, "Landing"),
        ("rail-contact", 630, 560, "Grind"),
    ]
    recovery = [
        ("hit-protection", 810, 525, "Hit protection"),
        ("fall-90", 874, 733, "Board ejection"),
        ("recover-90", 805, 733, "Leftward remount"),
    ]
    if all((source / f"smoke-{name}.png").exists() for name, *_ in recovery):
        shots.extend(recovery)
    sheet = Image.new("RGB", (1152, 400*(len(shots)//3)), "#111b2b")
    for i, (name, x, y, caption) in enumerate(shots):
        left, top = 384*(i%3), 400*(i//3)
        sheet.paste(shot(name).crop((x-190, y-175, x+190, y+175)), (left+2, top))
        label(sheet, left+192, top+374, caption)
    sheet.save(output / "RidingEffects.jpg", quality=96)

    samples = [
        ("jump-no-contact", 810, 486, "Sun shadow only"),
        ("jump-contact", 810, 486, "Contact shadow enabled"),
        ("passage-2", 658, 458, "Moving lift"),
        ("wet-air", 810, 492, "Above wet metal"),
        ("wet-no-board", 810, 540, "Board reflection off"),
        ("wet-board", 810, 540, "Board reflection on"),
    ]
    if all((source / f"smoke-{name}.png").exists() for name, *_ in samples):
        sheet = Image.new("RGB", (1152, 1008), "#111b2b")
        for i, (name, x, y, caption) in enumerate(samples):
            left, top = 384*(i % 3)+2, 504*(i // 3)
            sheet.paste(shot(name).crop((x-190, y-226, x+190, y+226)), (left, top))
            label(sheet, left+190, top+477, caption)
        sheet.save(output / "TrackLighting.jpg", quality=97)


def biome_trails(motion=False):
    """BiomeTrailSmoke: compare a steady ride and a drop in every region."""
    route = (output.parents[1] / "scripts/game/MissionRoute.cs").read_text(encoding="utf-8")
    names = re.findall(r'new\("([^"]+)", "[0-9a-f]{6}"', route)
    sheet = Image.new("RGB", (1952, 288*((len(names)+1)//2)), "#111b2b")
    for i, name in enumerate(names):
        x, y = 8+976*(i%2), 288*(i//2)
        for col, (phase, left) in enumerate([("ride", 214), ("land", 474)]):
            crop = shot(f"biome-{phase}-{i}").crop((left, 350, left+600, 650))
            sheet.paste(crop.resize((478, 239), Image.Resampling.LANCZOS), (x+482*col, y))
        label(sheet, x+480, y+262, name)
    sheet.save(output / "BiomeTrails.jpg", quality=94, subsampling=0)
    if motion:
        playback("biome", "BiomeTrails", [names[i] for i in (6, 16, 2, 4)], [45]*4)


def lighting_gallery():
    """LightingSmoke: matched pairs, with the simulation paused between exposures."""
    pairs = [
        ("flame-light", "Flamethrower light", (65, 46, 1855, 818)),
        ("rail-light", "Grind light", (454, 266, 1494, 890)),
        ("rail-glow", "Bloom", (588, 556, 1412, 858)),
        ("strike-light", "Impact lights", (26, 210, 1646, 924)),
        ("cast-shadow", "Sun shadows", (144, 230, 1632, 850)),
    ]
    width = 780
    heights = [round((b-t)*width/(r-l)) for _, _, (l,t,r,b) in pairs]
    sheet = Image.new("RGB", (2*width+8, sum(heights)+len(pairs)*50), "#111b2b")
    top = 0
    for (name, title, bounds), height in zip(pairs, heights):
        for col, state in enumerate(["off", "on"]):
            left = col*(width+8)
            frame = shot(f"{name}-{state}").crop(bounds)
            sheet.paste(frame.resize((width, height), Image.Resampling.LANCZOS), (left, top))
            label(sheet, left+width//2, top+height+24, f"{title}  /  {state}")
        top += height+50
    sheet.save(output / "LightAndShadow.jpg", quality=97, subsampling=0)

    sheet = Image.new("RGB", (1536, 904), "#111b2b")
    for i, (stage, text) in enumerate([("hot", "Hot fractures"), ("cold", "Charred paint"),
                                        ("fade", "Fading"), ("clear", "After 5.8 s")]):
        frame = shot("wear-"+stage)
        left = i*384
        label(sheet, left+192, 24, text)
        for y, bounds in [(50, (83, 244, 603, 764)), (435, (1143, 349, 1523, 729))]:
            crop = frame.crop(bounds).resize((380, 380), Image.Resampling.LANCZOS)
            sheet.paste(crop, (left+2, y))
    label(sheet, 768, 858, "Cinder on Ren and a raider   /   Temporary damage fades without restoring hull integrity")
    sheet.save(output / "BattleWear.jpg", quality=97, subsampling=0)


def combat_gallery():
    if (source / "smoke-effect-volley.png").exists():
        shot("effect-volley").save(output / "EffectVolley.jpg", quality=94, subsampling=0)

    if (source / "smoke-elements-fall.png").exists():
        stages = ["strike", "return", "fall"]
        if (source / "smoke-elements-wear.png").exists():
            stages.append("wear")
        sheet = Image.new("RGB", (1536, 48+352*len(stages)), "#111b2b")
        for i, mineral in enumerate(["Cinder", "Verdant", "Azure", "Solar", "Lumen", "Umbra"]):
            label(sheet, round(768+(i-2.5)*94*864/324), 24, mineral)
        for row, stage in enumerate(stages):
            frame = shot(f"elements-{stage}").crop((0, 322, 1920, 754))
            sheet.paste(frame.resize((1536, 346), Image.Resampling.LANCZOS), (0, 48+row*352))
        sheet.save(output / "ElementalHits.jpg", quality=95, subsampling=0)

    if (source / "smoke-gunner-ready.png").exists():
        sheet = Image.new("RGB", (1152, 924), "#111b2b")
        for i, (name, caption) in enumerate([
            ("fuse-start", "Fuse armed"), ("fuse-middle", "Closing in"),
            ("fuse-end", "Final warning"), ("gunner-idle", "Tracking"),
            ("gunner", "Charging"), ("gunner-ready", "Burst ready")
        ]):
            x, y = 384*(i%3), 462*(i//3)
            frame = shot(name).crop((493, 36, 1427, 1044))
            sheet.paste(frame.resize((378, 408), Image.Resampling.LANCZOS), (x+3, y))
            label(sheet, x+192, y+433, caption)
        sheet.save(output / "EnemyWarnings.jpg", quality=96, subsampling=0)
    if (source / "smoke-combat-lit.png").exists():
        pairs = [
            (("combat-ambient", "Ambient and fixture lighting"), ("combat-lit", "Explosion lighting enabled")),
        ]
        if (source / "smoke-wet-no-blast-reflection.png").exists():
            pairs.append((("wet-no-blast-reflection", "Wet deck / blast reflection off"),
                          ("wet-blast", "Wet deck / blast reflection on")))
        lighting = Image.new("RGB", (1128, 354*len(pairs)), "#111b2b")
        for row, pair in enumerate(pairs):
            for i, (name, caption) in enumerate(pair):
                lighting.paste(shot(name).crop((620, 365, 1180, 667)), (568*i, 354*row))
                label(lighting, 568*i+280, 354*row+328, caption)
        lighting.save(output / "CombatLighting.jpg", quality=96, subsampling=0)

    sheet = Image.new("RGB", (1632, 1374), "#111b2b")
    armor = shot("armor")
    sheet.paste(armor.crop((0, 162, 1920, 628)).resize((1632, 396), Image.Resampling.LANCZOS), (0, 0))
    for x, caption in zip([270, 816, 1360], ["100% hull", "60% hull", "20% hull"]):
        label(sheet, x, 425, caption)
    flight = shot("projectile-trails")
    for i, (x, y, caption) in enumerate([
        (248, 750, "Standard"), (604, 837, "Mortar"), (959, 750, "Recall"),
        (1315, 795, "Seeker"), (1671, 688, "Helix")
    ]):
        left = 8+i*325
        sheet.paste(flight.crop((x-158, y-133, x+158, y+133)), (left, 458))
        label(sheet, left+158, 753, caption)
    for i, name in enumerate(["breakup", "debris"]):
        frame = shot(name)
        for j, cx in enumerate([349, 1571]):
            left = 6+408*(2*i+j)
            sheet.paste(frame.crop((cx-276, 28, cx+276, 764)).resize((396, 528), Image.Resampling.LANCZOS),
                        (left, 790))
            label(sheet, left+198, 1344, ("Reduced" if j else "Standard") + (" / debris" if i else " / blast"))
    sheet.save(output / "CombatArt.jpg", quality=95)


def attack_gallery():
    closeup = (540, 149, 1500, 549)
    samples = [
        ("ice-lance", closeup, "Ice Lance"),
        ("velocity-cannon", closeup, "Velocity Cannon"),
        ("lightning", (480, 136, 1536, 576), "Chain Lightning"),
        ("prism", closeup, "Prism Beam"),
        ("flamethrower", (642, 336, 1890, 856), "Flamethrower"),
        ("perfect", (193, 350, 1153, 750), "Perfect landing with Impact Ollie"),
        ("ultimate", (0, 0, 1920, 1080), "Blast Furnace and Halo Blades"),
        ("ultimate-reduced", (0, 0, 1920, 1080), "Reduced motion and flashes"),
    ]
    if not all((source / f"smoke-{name}.png").exists() for name, *_ in samples):
        return
    sheet = Image.new("RGB", (1928, 1940), "#111b2b")
    for i, (name, bounds, caption) in enumerate(samples):
        x, y = (i%2)*968, (i//2)*450
        frame = shot(name).crop(bounds)
        height = round(960 * frame.height / frame.width)
        sheet.paste(frame.resize((960, height), Image.Resampling.LANCZOS), (x, y))
        label(sheet, x+480, y+height+23, caption)
    sheet.save(output / "TrickEffects.jpg", quality=95)


def technique_gallery():
    """TechniqueSmoke: one frame of each equipped form, in save ID order."""
    catalog = (output.parents[1] / "scripts/modules/TrickModule.Forms.cs").read_text(encoding="utf-8")
    for family, factory in [("Flip", "Flip"), ("Grab", "Grab"), ("Grind", "Rail")]:
        titles = re.findall(rf'{factory}\("([^"]+)"', catalog)
        sheet = Image.new("RGB", (6*310, ((len(titles)+5)//6)*346), "#111b2b")
        for i, title in enumerate(titles):
            x, y = i%6*310, i//6*346
            with Image.open(source / f"smoke-pose-{family}-{i:02d}.png") as image:
                sheet.paste(image.convert("RGB").resize((304,304), Image.Resampling.LANCZOS), (x+3,y))
            label(sheet, x+155, y+323, title)
        sheet.save(output / f"{family}Library.jpg", quality=94, subsampling=0)

    if (source / "smoke-trick-library.png").exists():
        shot("trick-library").save(output / "PracticeLibrary.jpg", quality=95, subsampling=0)
    if not all((source / f"smoke-{name}.png").exists() for name in ("jet-ui_right", "ship-flip")):
        return
    sheet = Image.new("RGB", (1240, 1384), "#111b2b")
    rows = [
        [("cork-start", "Corkscrew / lift"), ("pose-Flip-03", "Twist"),
         ("cork-tuck", "Tuck"), ("cork-catch", "Catch")],
        [("crail-reach", "Crail / reach"), ("pose-Grab-10", "Hold and cast"),
         ("crail-turn", "Steer"), ("crail-release", "Release")],
        [("balance-entry", "50-50 / entry"), ("pose-Grind-00", "Centered"),
         ("balance-ui_right", "Right input"), ("balance-ui_left", "Left input")],
        [("jet-ui_left", "Turn left"), ("jet-ui_right", "Turn right")],
    ]
    for row, samples in enumerate(rows):
        for col, (name, caption) in enumerate(samples):
            with Image.open(source / f"smoke-{name}.png") as image:
                frame = image.convert("RGB").resize((304,304), Image.Resampling.LANCZOS)
            sheet.paste(frame, (310*col+3,346*row))
            label(sheet, 310*col+155,346*row+323,caption)
    deck = shot("ship-flip").crop((679,328,1293,632))
    sheet.paste(deck, (623,1038))
    label(sheet,930,1361,"Kickflip and Kiln Plating aboard ship")
    sheet.save(output / "TrickMotion.jpg", quality=95, subsampling=0)


def motion_gallery():
    """TechniqueSmoke --motion at 60 Hz, every other frame played at half speed."""
    playback("motion", "TrickPlayback", ["Corkscrew", "Crail  /  Prism Beam", "Flip to 50-50", "Kickflip  /  Ice Lance"])


def air_flip_playback():
    """TechniqueSmoke --motion: steer through each turn and release near level."""
    playback("air-flip", "AirFlips", ["Front flip", "Backflip"], realtime_counts=[45, 45])


def signal_playback():
    """DownhillSmoke and RespawnSmoke --motion."""
    playback("signal", "SignalPlayback", ["Checkpoint on a descent", "Shock trap  /  rearm and suppress", "Extraction gate"])


def salvage_playback():
    """SalvageSmoke --motion."""
    playback("salvage", "SalvagePlayback", ["Crystal  /  tractor beam and transfer",
                                           "Reinforced case", "Scrap pile", "Mineral patch"])


def impact_gallery():
    """CombatArtSmoke --motion: record the strike, recoil and dissipating plume."""
    playback("impact", "ImpactPlayback", ["Flamethrower", "Acid Spit", "Ice Lance", "Carrier breakup"])


def cast_playback():
    """CombatArtSmoke --motion: one Start chip on a Nose grab."""
    playback("cast", "CastPlayback", ["Ice Lance", "Kiln Plating", "Rocket Kick", "Overcharger", "Cinder Mortar"])


def lighting_playback():
    """LightingSmoke --motion: surface lighting and motion at the point of contact."""
    playback("lighting", "LightingPlayback", ["Landing and patrol stride", "Cinder  /  cooling armor",
                                              "Flamethrower  /  deck lighting", "Grind sparks"])


def flight_playback():
    """MotionSmoke --motion: free jumps, knockdown, flight and burst warnings."""
    playback("flight", "MovementPlayback", ["Ollie  /  board travel", "Raider  /  stagger and recovery",
                                            "Briar Hare  /  pounce", "Pursuit Dart  /  dive"])
    playback("burst", "BurstPlayback", ["Drone  /  burst warning", "Arc Welder  /  volley",
                                         "Pollen Weevil  /  strafe", "Drone  /  reduced motion and flash"])


def turn_gallery():
    """MotionSmoke --motion: sample every 60 Hz frame of both direction changes."""
    names = ["Ren", "Raider", "Briar Hare", "Gunner"]
    samples = [1, 5, 7, 9, 14]
    sheet = Image.new("RGB", (150+294*len(samples), 52+294*len(names)), "#111b2b")
    frames = []
    for tick in range(36):
        panel = Image.new("RGB", (812, 812), "#111b2b")
        for take, name in enumerate(names):
            with Image.open(source / f"smoke-reversal-{take}-{tick:02d}.png") as image:
                tile = image.convert("RGB").crop((120, 0, 520, 360))
            x, y = 412*(take % 2), 406*(take // 2)
            panel.paste(tile, (x, y))
            label(panel, x+200, y+382, name)
            if tick in samples:
                x, y = 150+294*samples.index(tick), 52+294*take
                cell = tile.crop((20, 0, 380, 360)).resize((288, 288), Image.Resampling.LANCZOS)
                sheet.paste(cell, (x, y))
                if take == 0:
                    label(sheet, x+144, 26, f"{round((tick-1)*1000/60)} ms")
                if tick == samples[0]:
                    label(sheet, 75, y+144, name)
        frames.append(panel)
    sheet.save(output / "Turning.jpg", quality=95, subsampling=0)
    frames[0].save(output / "Turning.webp", save_all=True, append_images=frames[1:],
                   duration=[67, 66, 67]*12, loop=0, quality=88, method=5)


def defense_playback():
    """DefenseSmoke --motion: the same grab with four different start sockets."""
    playback("defense", "DefensePlayback", ["Hardlight Shield  /  full block", "Mirror Coil  /  reflection",
                                            "Adaptive Shell  /  12 of 20 blocked", "Kiln Plating  /  60% absorbed"])


def playback(prefix, name, titles, realtime_counts=None):
    frames = []
    for take, title in enumerate(titles):
        for i in range(realtime_counts[take] if realtime_counts else 30):
            with Image.open(source / f"smoke-{prefix}-{take}-{i:02d}.png") as frame:
                panel = Image.new("RGB", (640, 406), "#111b2b")
                panel.paste(frame)
            draw = ImageDraw.Draw(panel)
            draw.text((16, 382), title, font=font, fill="#e0e9ef", anchor="lm")
            draw.text((624, 382), "1×" if realtime_counts else "0.5×", font=font, fill="#86edf2", anchor="rm")
            for j in range(len(titles)):
                x = 557-34*(len(titles)-j)
                draw.polygon([(x, 387), (x+4, 378), (x+32, 378), (x+28, 387)],
                             fill="#ffb34d" if j == take else "#40546a")
            frames.append(panel)
    rhythm = [33, 34, 33] if realtime_counts else [67, 66, 67]
    frames[0].save(output / f"{name}.webp", save_all=True, append_images=frames[1:],
                   duration=(rhythm*((len(frames)+2)//3))[:len(frames)], loop=0, quality=86, method=5)


def ability_gallery():
    """SocketSmoke --all-effects: each row is one mineral, in catalog order."""
    catalog = (output.parents[1] / "scripts/modules/SubmoduleCatalog.Actives.cs").read_text(encoding="utf-8")
    for role in ("Offense", "Defense", "Movement", "Utility"):
        items = re.findall(rf'Add\((\w+), {role}, "(\w+)", "([^"]+)"', catalog)
        sheet = Image.new("RGB", (3*528, ((len(items)+2)//3)*338), "#111b2b")
        for i, (mineral, key, title) in enumerate(items):
            x, y = i%3*528, i//3*338
            with Image.open(source / f"smoke-active-{key}.png") as image:
                sheet.paste(image.convert("RGB").resize((520,293), Image.Resampling.LANCZOS), (x+4,y))
            label(sheet, x+264, y+314, f"{mineral}   /   {title}")
        sheet.save(output / f"{role}Effects.jpg", quality=94, subsampling=0)


def turntable_gallery():
    """Sample the same pose on both flanks, end-on and above and below the model."""
    angles = [(45, "Near side"), (90, "End"), (135, "Far side"), (225, "Reverse"),
              ("top", "Above"), ("base", "Below")]
    # Column count and cell pitch at 1080p, matching ModelTurntable.sheet.
    grids = {"crew": (4, 360), "mobs": (5, 270), "cargo": (4, 360), "signals": (3, 540)}
    rows = [("crew", 0, "Ren", 112), ("crew", 1, "Raider", 108), ("crew", 3, "Gunner", 108),
            ("crew", 5, "Keeper", 174), ("mobs", 2, "Cannon", 113), ("mobs", 4, "Beast", 126),
            ("mobs", 10, "Beetle", 114), ("cargo", 3, "Field pack", 174), ("cargo", 8, "Ore", 174),
            ("signals", 0, "Gate", 261)]
    sheet = Image.new("RGB", (144+262*len(angles), 56+262*len(rows)), "#111b2b")
    for col, (angle, title) in enumerate(angles):
        x = 144+262*col
        label(sheet, x+128, 27, title)
        frames = {key: shot(f"turn-{key}-{angle}") for key in grids}
        for row, (key, index, name, half) in enumerate(rows):
            columns, pitch = grids[key]
            y = 56+262*row
            cx = round(960+(index % columns-(columns-1)/2)*pitch)
            cy = round(540+(index // columns-((1080/pitch)-1)/2)*pitch*.974)
            cell = frames[key].crop((cx-half, cy-half, cx+half, cy+half))
            sheet.paste(cell.resize((256, 256), Image.Resampling.LANCZOS), (x, y))
            if not col:
                label(sheet, 72, y+128, name)
    sheet.save(output / "ModelTurntable.jpg", quality=95, subsampling=0)


def armor_comparison(before):
    """Use matching GearSmoke and ModelTurntable --closeup captures from two builds."""
    width, gutter = 840, 12
    rows = [
        ("gear-title", (1038, 102, 1878, 1014)),
        ("turn-armor-45", (64, 132, 1856, 956)),
        ("turn-guns-45", (64, 158, 1856, 958)),
        ("turn-shells-0", (0, 60, 1920, 880)),
    ]
    heights = [round(width*(b-t)/(r-l)) for _, (l,t,r,b) in rows]
    sheet = Image.new("RGB", (2*width+gutter, 56+sum(heights)+(len(rows)-1)*gutter), "#111b2b")
    for column, (folder, heading) in enumerate([(Path(before), "Before"), (source, "After")]):
        x, y = column*(width+gutter), 56
        label(sheet, x+width//2, 27, heading)
        for (name, bounds), height in zip(rows, heights):
            frame = shot(name, folder).crop(bounds)
            sheet.paste(frame.resize((width, height), Image.Resampling.LANCZOS), (x, y))
            y += height+gutter
    sheet.save(output / "ArmorComparison.jpg", quality=95, subsampling=0)


def mob_gallery():
    roster = shot("mob-gallery")
    bodies = ["Tread", "Sentry", "Cannon", "Rotor", "Beast", "Wing", "Crystal", "Mask",
              "Crab", "Idol", "Beetle", "Bloom", "Moth", "Fungus", "Serpent", "Ray",
              "Bell", "Siege Walker", "Carrier"]
    def body_center(index):
        # The raised barrel projects above the walker toward the moth's wings.
        rise = {"Siege Walker": 29, "Moth": 12}.get(bodies[index], 0)
        return (round(960 + (index % 5 - 2) * 70 * 1080 / 228),
                round(540 + (index // 5 - 1.5) * 57 * 1080 / 228 * .974) - rise)

    sheet = Image.new("RGB", (1720, 1280), "#111b2b")
    for i, body in enumerate(bodies):
        x, y = i % 5 * 344, i // 5 * 320
        if i >= 15:
            x += 172  # Center the four remaining silhouettes.
        cx, cy = body_center(i)
        sheet.paste(roster.crop((cx-166, cy-130, cx+166, cy+130)), (x+6, y+6))
        label(sheet, x+172, y+291, body)
    sheet.save(output / "MobGallery.jpg", quality=95)

    if (source / "smoke-mob-paint.png").exists():
        sheet = Image.new("RGB", (2064, 1140), "#111b2b")
        sheet.paste(shot("mob-paint"), (144, 60))
        for col, name in enumerate(["Tread", "Wing", "Crab", "Beetle", "Fungus", "Bell", "Carrier"]):
            label(sheet, round(1104+(col-3)*61*1080/264), 30, name)
        for row, name in enumerate(["Cinder", "Verdant", "Azure", "Solar", "Lumen", "Umbra"]):
            label(sheet, 72, round(600+(row-2.5)*44*1080/264*.974), name)
        sheet.save(output / "RobotPaint.jpg", quality=96, subsampling=0)

    # Keep fixed crops so the moving parts can be compared against the chassis.
    moving = ["Tread", "Rotor", "Beast", "Moth", "Serpent", "Crab", "Bell", "Carrier"]
    sheet = Image.new("RGB", (1304, 50+264*len(moving)), "#111b2b")
    for i, step in enumerate([0, 6, 12, 18]):
        frame = shot(f"mob-motion-{step}") if step else roster
        label(sheet, 300+i*288, 25, f"{step/60:.1f} s" if step else "Rest")
        for row, body in enumerate(moving):
            cx, cy = body_center(bodies.index(body))
            y = 50+row*264
            if not i:
                label(sheet, 76, y+128, body)
            sheet.paste(frame.crop((cx-140, cy-128, cx+140, cy+128)), (160+i*288, y))
    sheet.save(output / "MobMotion.jpg", quality=95)


def guardian_gallery():
    """SectorSmoke: keep Ren and the entire opened mechanism in frame."""
    bosses = ["Scrap Keeper", "Glass Fang", "Spore Engine", "Sun Eater", "The Hollow", "Crown of Rust"]
    sheet = Image.new("RGB", (1360, 6*524), "#111b2b")
    for i, name in enumerate(bosses):
        y = i*524
        for col, (frame, phase, left, top) in enumerate([
            (f"guardian-intro-{i}", "I", 648, 176),
            ("keeper" if i == 0 else f"guardian-{i}", "III" if i == 5 else "II", 596 if i == 0 else 644, 156),
        ]):
            x = col*688
            label(sheet, x+336, y+26, f"{name}   /   {phase}")
            crop = shot(frame).crop((left, top, left+840, top+590))
            sheet.paste(crop.resize((672, 472), Image.Resampling.LANCZOS), (x, y+52))
    sheet.save(output / "GuardianGallery.jpg", quality=94, subsampling=0)


def visual_rows(sheet, rows, folder, x, y, span):
    """Crop in 1080p coordinates or use the whole capture when no bounds are given."""
    for height, samples in rows:
        width = (span+12)//len(samples)-12
        for i, (name, caption, bounds) in enumerate(samples):
            left = x+i*(width+12)
            if bounds:
                frame = shot(name, folder).crop(bounds)
            else:
                with Image.open(folder / f"smoke-{name}.png") as image:
                    frame = image.convert("RGB")
            sheet.paste(frame.resize((width, height), Image.Resampling.LANCZOS), (left, y))
            label(sheet, left+width//2, y+height+24, caption)
        y += height+52
    return y


def visual_comparison(before):
    """Compare matching actions, gear, materials and guardian phases across two builds."""
    rows = [
        (300, [("gear-inventory", "Rider gear", (611, 118, 1201, 708)),
               ("pose-Flip-03", "Corkscrew", None),
               ("grind-line-5", "Shield on rail entry", (572, 347, 902, 677))]),
        (388, [("lift-wall", "Freight lift   /   Service bays", (545, 299, 1831, 839))]),
        (336, [("grind-line-2", "Station   /   Suspension bridge", (335, 200, 1919, 776))]),
        (300, [("keeper", "Scrap Keeper", (539, 170, 1139, 770)),
               ("guardian-1", "Glass Fang", (652, 130, 1292, 770)),
               ("guardian-2", "Spore Engine", (608, 130, 1248, 770))]),
        (300, [("guardian-3", "Sun Eater", (644, 130, 1284, 770)),
               ("guardian-4", "The Hollow", (644, 130, 1284, 770)),
               ("guardian-5", "Crown of Rust", (632, 130, 1272, 770))]),
    ]
    pigments = [Path(before) / "Surfaces.png", Path(__file__).resolve().parents[1] / "assets/materials/Surfaces.png"]
    material_height = 222+52 if pigments[0].exists() else 0
    sheet = Image.new("RGB", (1872, 60+material_height+sum(h+52 for h, _ in rows)), "#0a1121")
    for col, (folder, title, color) in enumerate([(Path(before), "BEFORE", "#ffc572"), (source, "AFTER", "#74eff4")]):
        x = col*948
        ImageDraw.Draw(sheet).text((x+462, 29), title, font=font, anchor="mm", fill=color)
        y = visual_rows(sheet, rows[:2], folder, x, 60, 924)
        if material_height:
            # FinishMap indices in the 4-column pigment sheet, before scene lighting.
            with Image.open(pigments[col]) as atlas:
                for i, (layer, caption) in enumerate([(1, "Enamel"), (2, "Panel"), (28, "Bulkhead"), (31, "Frieze")]):
                    u, v = layer%4*256, layer//4*256
                    tile = atlas.crop((u, v, u+256, v+256))
                    sheet.paste(tile.resize((222, 222), Image.Resampling.LANCZOS), (x+i*234, y))
                    label(sheet, x+i*234+111, y+246, caption)
        visual_rows(sheet, rows[2:], folder, x, y+material_height, 924)
    sheet.save(output / "VisualComparison.jpg", quality=94, subsampling=0)


def visual_details():
    """Technique, Riding, Gear and Sector captures from the current build."""
    minerals = ["Cinder", "Verdant", "Azure", "Solar", "Lumen", "Umbra"]
    surfaces = ["Girder", "Vine", "IceShelf", "Timber", "Stone", "Geode", "Neon"]
    contacts = [("contact-"+s, "Ice shelf" if s == "IceShelf" else s, None) for s in surfaces]
    rows = [
        (248, [(f"drive-{i}", mineral, None) for i, mineral in enumerate(minerals)]),
        (378, contacts[:4]),
        (378, contacts[4:]+[("perfect-sweep", "Perfect landing", (613, 345, 1009, 741))]),
        (432, [("transfer-in", "Shuttle arrival", (205, 128, 1357, 776)),
               ("transfer-out", "Cargo extraction", (318, 128, 1470, 776))]),
        (406, [("guardian-intro-5", "Crown of Rust   /   I", (719, 249, 1354, 757)),
               ("guardian-shed", "Armor release   /   II", (682, 244, 1317, 752)),
               ("guardian-5", "Raised diadem   /   III", (583, 147, 1333, 747))]),
        (432, [("guardian-intro-1", "Glass Fang   /   Approach", None),
               ("strike-5", "Crown of Rust   /   Strike warning", None)]),
    ]
    sheet = Image.new("RGB", (1548, sum(h+52 for h, _ in rows)), "#0a1121")
    visual_rows(sheet, rows, source, 0, 0, sheet.width)
    sheet.save(output / "VisualDetails.jpg", quality=95, subsampling=0)


def daylight_gallery():
    """WeatherSmoke: clear Hills weather on four seeded planets."""
    frames = [(f"daylight-{i}", title, None) for i, title in enumerate(("Dawn", "Day", "Sunset", "Night"))]
    sheet = Image.new("RGB", (1676, 1040), "#0a1121")
    visual_rows(sheet, [(468, frames[:2]), (468, frames[2:])], source, 0, 0, sheet.width)
    sheet.save(output / "PlanetLight.jpg", quality=94, subsampling=0)


def regional_gallery(motion=False):
    """BiomeSmoke's four passages and WeatherSmoke's four starting hours."""
    rows = [
        (320, [("gravity-pocket", "Asteroid belt   /   Gravity Pocket", (140, 140, 1580, 780)),
               ("reef-jets", "Underwater   /   Reef Jets", (70, 140, 1510, 780))]),
        (320, [("lava-geyser", "Cinder vents   /   Lava Geyser", (70, 150, 1510, 790)),
               ("sand-tailwind", "Lumen dunes   /   Sandstorm", (210, 170, 1650, 810))]),
        (199, [(f"daylight-{i}", title, None) for i, title in enumerate(("Dawn", "Day", "Sunset", "Night"))]),
    ]
    sheet = Image.new("RGB", (1452, sum(height+52 for height, _ in rows)), "#0a1121")
    visual_rows(sheet, rows, source, 0, 0, sheet.width)
    sheet.save(output / "RegionalPassages.jpg", quality=94, subsampling=0)
    if motion:
        playback("field", "RegionalPlayback", ["Gravity Pocket  /  24 m drop", "Reef Jets  /  twin launches",
                                               "Lava Geyser  /  eruption", "Sandstorm  /  tailwind"],
                 realtime_counts=[105, 108, 60, 60])


def mineral_gallery():
    """MineralRailSmoke --campaign: compare strip markings and the live grind cues."""
    rows = [
        (306, [("rail-verdant", "Verdant   /   Repair hull", (170, 267, 1250, 726)),
               ("rail-umbra", "Umbra   /   Automatic balance and traction", (152, 269, 1232, 728))]),
        (306, [("rail-cinder", "Cinder   /   Strike nearby enemies", (276, 295, 1356, 754)),
               ("rail-azure", "Azure   /   Chill enemies ahead", (251, 266, 1331, 725))]),
        (306, [("rail-solar", "Solar   /   Carry speed into a jump", (144, 267, 1224, 726)),
               ("rail-lumen", "Lumen   /   Block one projectile", (352, 267, 1432, 726))]),
        (306, [("rail-steel", "Steel   /   Balance with left and right", (178, 267, 1258, 726)),
               ("rail-parkour", "Umbra Parkour   /   Catch between rings", (411, 145, 1851, 757))]),
    ]
    sheet = Image.new("RGB", (1452, sum(height+52 for height, _ in rows)), "#0a1121")
    visual_rows(sheet, rows, source, 0, 0, sheet.width)
    sheet.save(output / "MineralRails.jpg", quality=94, subsampling=0)


def powered_gallery():
    """TransferSmoke --polish: takeoff, landings and stacked awards in live play."""
    rows = [
        (324, [("course-3-101", "Helix   /   Follow the lit rail", (356, 144, 1796, 792)),
               ("course-4-66", "Breakaway   /   Release over gold", (306, 154, 1746, 802))]),
        (324, [("course-5-101", "High Road   /   Upper branch at 90% charge", (356, 133, 1796, 781)),
               ("course-6-101", "Steam Lift   /   Jump through the plume", (356, 145, 1796, 793))]),
        (324, [("course-7-174", "Cascade   /   Three downhill transfers", (480, 178, 1920, 826)),
               ("course-3-140", "Helix   /   Kickflip into a Perfect Transfer", (0, 398, 920, 812))]),
    ]
    sheet = Image.new("RGB", (1452, sum(height+52 for height, _ in rows)), "#0a1121")
    visual_rows(sheet, rows, source, 0, 0, sheet.width)
    sheet.save(output / "PoweredCrossings.jpg", quality=94, subsampling=0)


def transfer_gallery(motion=False):
    """TransferSmoke's rail crossing and three terrain hazards."""
    rows = [
        (312, [("transfer-74", "Umbra rail   /   Charge before the gold bars", (368, 178, 1748, 776)),
               ("transfer-105", "First jump   /   Ice Carver pulse warning", (368, 178, 1748, 776))]),
        (312, [("transfer-140", "Second rail   /   Charge on the climb", (0, 145, 1440, 769)),
               ("transfer-180", "Peak Harrier   /   Dive warning", (480, 135, 1860, 733))]),
        (262, [(key, title, (170, 122, 1328, 764)) for key, title in
               [("avalanche", "Snow peaks   /   Avalanche"), ("landslide", "Basalt wastes   /   Landslide"),
                ("roots", "Verdant grove   /   Thorn roots")]]),
    ]
    sheet = Image.new("RGB", (1452, sum(height+52 for height, _ in rows)), "#0a1121")
    visual_rows(sheet, rows, source, 0, 0, sheet.width)
    sheet.save(output / "RailTransfers.jpg", quality=94, subsampling=0)
    if motion:
        playback("transfer", "TransferPlayback", ["Umbra rails  /  High Step", "Avalanche", "Landslide", "Thorn roots"],
                 realtime_counts=[132, 70, 70, 70])


def arcade_gallery(folder=source, before=output.parents[1] / "_staging/visual-before"):
    """Windowed Arcade, Gear, Sector, Riding, Route, CombatArt, Weather and Downhill captures."""
    folder, before = Path(folder), Path(before)

    def gallery(name, rows):
        sheet = Image.new("RGB", (1860, sum(h+52 for h, _ in rows)), "#0a1121")
        visual_rows(sheet, rows, folder, 0, 0, sheet.width)
        sheet.save(output / name, quality=94, subsampling=0)

    camera_rows = [
        (520, [("arcade", "Daily sprint   /   Mastery and colors", None),
               ("arcade-results", "First perfect landing   /   Glacier + Mint", None)]),
        (520, [("arcade-daily", "The daily course", None),
               ("arcade-ghost-Trial", "Racing a personal best", None)]),
        (344, [("arcade-model", "Kickflip   /   Ice Lance", None),
               ("arcade-visor", "Legendary visor", None),
               ("arcade-part", "Unique submodule", None)]),
        (520, [("arcade-camera", "Photo mode   /   Salute in ice light", None),
               ("photo", "PNG saved from the camera", None)]),
        (405, [(f"arcade-pose-{pose}", f"{pose}   /   {light}", (426, 165, 1494, 877))
               for pose, light in (("Reach", "Amber"), ("Guard", "Lilac"), ("Live", "Natural"))]),
    ]
    if all((folder / f"smoke-arcade-freeze-{i}.png").exists() for i in (10, 19)):
        camera_rows.append((520, [(f"arcade-freeze-{i}", caption, (368, 207, 1552, 873))
                                 for i, caption in [(10, "Crail   /   Amber"), (19, "Rocket air   /   Lilac")]]))
    gallery("Arcade.jpg", camera_rows)
    gallery("ArcadeRide.jpg", [
        (520, [("arcade-chain", "Kickflip into a grab   /   Perfect landing", None),
               ("arcade-recovery", "Early touchdown   /   Recovery tip", None)]),
        (520, [("arcade-overlook", "Overlook rail", None),
               ("arcade-cache", "Hidden cache   /   Three minerals", None)]),
        (520, [("arcade-convoy", "Relief convoy", (96, 24, 1248, 672)),
               ("arcade-flock", "The flock scatters", (440, 110, 1448, 677))]),
        (520, [("arcade-legendary", "Legendary find", None),
               ("arcade-unique", "Unique find   /   Reduced motion and flashes", None)]),
        (520, [("arcade-reactions", "Mixed mineral impacts", None),
               ("arcade-rail-end", "Rail end warning", None)]),
        (520, [("arcade-finale-hit", "Crown of Rust   /   Final hit", None),
               ("arcade-finale", "Secondary detonations", (502, 140, 1446, 671))]),
        (520, [("arcade-deck", "Unloading after extraction", (1216, 484, 1920, 880)),
               ("arcade-trophy", "Scrap Keeper trophy and maintenance bot", (474, 120, 1178, 516))]),
    ])
    comparisons = [("gear-inventory", "Rider gear"), ("gear-ride-preview", "Comparing a spare"),
                   ("guardian-signal", "Guardian briefing"), ("gear-results", "Extraction rewards")]
    if not all((before / f"smoke-{name}.png").exists() for name, _ in comparisons):
        return
    sheet = Image.new("RGB", (1872, 60+572*len(comparisons)), "#0a1121")
    rows = [(520, [(name, caption, None)]) for name, caption in comparisons]
    for x, directory, title, color in [(0, before, "BEFORE", "#ffc572"), (948, folder, "AFTER", "#74eff4")]:
        ImageDraw.Draw(sheet).text((x+462, 29), title, font=font, anchor="mm", fill=color)
        visual_rows(sheet, rows, directory, x, 60, 924)
    sheet.save(output / "ArcadeComparison.jpg", quality=95, subsampling=0)


def ride_preview():
    """The README's equipped rider, live ride and crew deck."""
    sheet = Image.new("RGB", (1472, 1340), "#111b2b")
    for name, bounds, size, origin in [
        ("gear-inventory", (604, 116, 1208, 942), (510, 694), (0, 0)),
        ("guardian-intro-1", (420, 158, 1761, 724), (950, 401), (522, 0)),
        ("environment-00-1", (0, 245, 1920, 813), (950, 281), (522, 413)),
        ("deck", (0, 86, 1920, 913), (1472, 634), (0, 706)),
    ]:
        sheet.paste(shot(name).crop(bounds).resize(size, Image.Resampling.LANCZOS), origin)
    sheet.save(output / "RidePreview.jpg", quality=94, subsampling=0)


if __name__ == "__main__":
    if (source / "smoke-pose-Grind-23.png").exists():
        technique_gallery()
    if (source / "smoke-active-entropy_tag.png").exists():
        ability_gallery()
    if all((source / f"smoke-ui-{name}.png").exists() for name in ("sockets", "swap-parts", "correction")):
        console_gallery()
    if all((source / f"smoke-{name}.png").exists() for name in (*ITEM_ICONS, *LEVEL_ICONS)):
        item_icon_gallery()
    if all((source / f"smoke-icons-{name}.png").exists() for name in ("Flips", "Grabs", "Grinds", "Chips")):
        icon_catalog()
    if (source / "smoke-prologue-signal.png").exists():
        opening_gallery()
    if (source / "smoke-look-ride-overdrive.png").exists():
        menu_gallery()
    if all((source / f"smoke-{name}.png").exists() for name in OVERDRIVE_FRAMES):
        overdrive_gallery()
    if all((source / f"smoke-{name}.png").exists()
           for group in (FEEDBACK_FRAMES, STORY_FRAMES, *STRIKE_PAIRS) for name in group):
        feedback_gallery()
    if all((source / f"smoke-{name}.png").exists() for name in EVENT_FRAMES):
        event_gallery()
    if (source / "smoke-ship-upgraded.png").exists():
        ship_gallery()
    if (source / "smoke-destination-3.png").exists():
        destination_gallery()
    if (source / "smoke-ghost-flip.png").exists():
        ghost_gallery()
    if all((source / f"smoke-{name}.png").exists() for name in ("gate-ready", "beacon-sky")):
        signal_gallery()
    if (source / "smoke-fragments.png").exists():
        salvage_gallery()
    if (source / "smoke-rail-contact.png").exists():
        riding_gallery()
    if all((source / f"smoke-{name}.png").exists() for name in (
            "building-speed", "manual", "full-speed", "dodge", "ride-wall", "sky-rail",
            "landing-Perfect", "landing-Good", "landing-OK", "landing-Bad")):
        momentum_gallery()
    if (source / "smoke-gear-BoardDrop.png").exists():
        gear_gallery()
    if all((source / f"smoke-{name}.png").exists() for name in (
            "contact-Neon", "perfect-sweep", "transfer-in", "transfer-out", "guardian-shed", "strike-5")):
        visual_details()
    if (source / "smoke-daylight-3.png").exists():
        daylight_gallery()
        if (source / "smoke-sand-tailwind.png").exists():
            regional_gallery()
    if all((source / f"smoke-course-{i}-174.png").exists() for i in range(3, 8)):
        powered_gallery()
    if (source / "smoke-rail-parkour.png").exists():
        mineral_gallery()
    if all((source / f"smoke-{name}-on.png").exists() for name in ("rail-glow", "flame-light")):
        lighting_gallery()
    if (source / "smoke-debris.png").exists():
        combat_gallery()
    if (source / "smoke-turn-signals-base.png").exists():
        turntable_gallery()
    if (source / "smoke-reversal-3-35.png").exists():
        turn_gallery()
    attack_gallery()
    mob_gallery()
    guardian_gallery()
    ride_preview()
