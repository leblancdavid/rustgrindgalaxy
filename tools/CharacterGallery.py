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


def console_gallery():
    """UiSmoke's full-kit ride and the equipment behind it."""
    shot("ui-swap-parts").save(output / "InventorySwap.jpg", quality=95, subsampling=0)
    shot("ui-sockets").save(output / "TrickSockets.jpg", quality=95, subsampling=0)
    sheet = Image.new("RGB", (1920, 1628), "#0a1121")
    sheet.paste(shot("ui-correction"))
    for i, name in enumerate(["ui-mixed", "ui-overview"]):
        sheet.paste(shot(name).resize((960, 540), Image.Resampling.LANCZOS), (960*i, 1088))
    sheet.save(output / "RiderConsole.jpg", quality=94, subsampling=0)
    strip = Image.new("RGB", (1264, 192), "#0a1121")
    for i, name in enumerate(["ui-hull", "ui-damaged", "ui-correction"]):
        strip.paste(shot(name).crop((168, 888, 584, 1080)), (424*i, 0))
    strip.save(output / "HullIntegrity.png", optimize=True)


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
    for i, name in enumerate(["prologue", "prologue-convoy", "prologue-hull", "prologue-signal"]):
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


OVERDRIVE_FRAMES = ("menu-controls", "bridge-empty", "ui-sockets", "preview-install",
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


def discovery_gallery():
    """DiscoverySmoke --campaign --1080p: two scans, a landing and the chart after reload."""
    panel_gallery(("first-probe", "first-coordinate", "probe-prices", "second-coordinate",
                   "second-discovery", "known-mission"), "MissionDiscovery.jpg")


def power_gallery():
    """FirstFlightSmoke seed 736 and KeeperSmoke seed 731 with --ranged-flips."""
    panel_gallery(("first-paid-clear", "first-power-gain", "guardian-flip-1", "last-ranged-trick"), "PowerGain.jpg")


def practice_gallery():
    """PracticeSmoke --campaign --540p: timing, tap versus hold, and a chill combo."""
    panel_gallery(("hold-details", "hold-practice", "chill-practice", "shatter-practice"), "PracticeTricks.jpg")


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
        ("passage-2", 810, 458, "Moving lift"),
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
        ("lightning", closeup, "Chain Lightning"),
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


def playback(prefix, name, titles):
    frames = []
    for take, title in enumerate(titles):
        for i in range(30):
            with Image.open(source / f"smoke-{prefix}-{take}-{i:02d}.png") as frame:
                panel = Image.new("RGB", (640, 406), "#111b2b")
                panel.paste(frame)
            draw = ImageDraw.Draw(panel)
            draw.text((16, 382), title, font=font, fill="#e0e9ef", anchor="lm")
            draw.text((624, 382), "0.5×", font=font, fill="#86edf2", anchor="rm")
            for j in range(len(titles)):
                x = 421+34*j
                draw.polygon([(x, 387), (x+4, 378), (x+32, 378), (x+28, 387)],
                             fill="#ffb34d" if j == take else "#40546a")
            frames.append(panel)
    frames[0].save(output / f"{name}.webp", save_all=True, append_images=frames[1:],
                   duration=[67, 66, 67]*(len(frames)//3), loop=0, quality=86, method=5)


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
    bosses = ["Scrap Keeper", "Glass Fang", "Spore Engine", "Sun Eater", "The Hollow", "Crown of Rust"]
    sheet = Image.new("RGB", (1432, 1272), "#111b2b")
    for i, name in enumerate(bosses):
        x, y = i % 2 * 716, i // 2 * 424
        boss = shot("keeper" if i == 0 else f"guardian-{i}")
        # Keep the Keeper's press warning and clear the objective panel in the other arenas.
        bounds = (472, 252, 1176, 620) if i == 0 else (622, 106, 1278, 449)
        sheet.paste(boss.crop(bounds).resize((704, 368), Image.Resampling.LANCZOS), (x+6, y))
        label(sheet, x+358, y+394, name)
    sheet.save(output / "GuardianGallery.jpg", quality=94)


def ride_preview():
    """The README's equipped rider, live ride and crew deck."""
    sheet = Image.new("RGB", (1472, 1340), "#111b2b")
    for name, bounds, size, origin in [
        ("inventory", (604, 116, 1208, 942), (510, 694), (0, 0)),
        ("packs", (630, 178, 1765, 657), (950, 401), (522, 0)),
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
    if (source / "smoke-prologue-signal.png").exists():
        opening_gallery()
    if (source / "smoke-look-ride-overdrive.png").exists():
        menu_gallery()
    if all((source / f"smoke-{name}.png").exists() for name in OVERDRIVE_FRAMES):
        overdrive_gallery()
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
