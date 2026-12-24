"""Build the guide from 16:9 menu, ship, enemy, mission, riding and recovery captures."""
import os
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont


source = Path(os.environ["APPDATA"]) / "Godot/app_userdata/Rust Grind Galaxy"
output = Path(__file__).resolve().parents[1] / "docs/art"
font = ImageFont.truetype("C:/Windows/Fonts/segoeuib.ttf", 23)


def shot(name):
    with Image.open(source / f"smoke-{name}.png") as image:
        return image.convert("RGB").resize((1920, 1080), Image.Resampling.LANCZOS)


def label(sheet, x, y, text):
    ImageDraw.Draw(sheet).text((x, y), text, fill="#e0e9ef", font=font, anchor="mm")


def console_gallery():
    """UiSmoke's full-kit ride and the equipment behind it."""
    shot("ui-swap-parts").save(output / "InventorySwap.jpg", quality=95, subsampling=0)
    shot("ui-sockets").save(output / "TrickSockets.jpg", quality=95, subsampling=0)
    sheet = Image.new("RGB", (1920, 1628), "#0e1a21")
    sheet.paste(shot("ui-correction"))
    for i, name in enumerate(["ui-mixed", "ui-overview"]):
        sheet.paste(shot(name).resize((960, 540), Image.Resampling.LANCZOS), (960*i, 1088))
    sheet.save(output / "RiderConsole.jpg", quality=94, subsampling=0)
    strip = Image.new("RGB", (1168, 192), "#0e1a21")
    for i, name in enumerate(["ui-hull", "ui-damaged", "ui-correction"]):
        strip.paste(shot(name).crop((192, 888, 576, 1080)), (392*i, 0))
    strip.save(output / "HullIntegrity.png", optimize=True)


def opening_gallery():
    sheet = Image.new("RGB", (1280, 1146), "#111b2b")
    sheet.paste(shot("menu-title").resize((1280, 720), Image.Resampling.LANCZOS))
    for i, name in enumerate(["prologue", "prologue-convoy", "prologue-hull", "prologue-signal"]):
        frame = shot(name).crop((0, 0, 1920, 620))
        sheet.paste(frame.resize((636, 205), Image.Resampling.LANCZOS), (644*(i%2), 728+213*(i//2)))
    sheet.save(output / "Opening.jpg", quality=94)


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
    sheet = Image.new("RGB", (1028, 648), "#111b2b")
    for i, site in enumerate([0, 3, 1, 2]):
        sheet.paste(shot(f"destination-{site}").crop((800, 248, 1828, 404)), (0, 164*i))
    sheet.save(output / "Destinations.jpg", quality=95)


def ghost_gallery():
    sheet = Image.new("RGB", (1200, 975), "#111b2b")
    for name, rect, x, caption in [
        ("ghost", (604, 360, 1004, 688), 0, "Riders together"),
        ("ghost-lead", (562, 360, 1354, 688), 408, "P1 pulls ahead"),
    ]:
        sheet.paste(shot(name).crop(rect), (x, 0))
        label(sheet, x+(rect[2]-rect[0])//2, 351, caption)
    sheet.paste(shot("ghost-flip").crop((533, 112, 1733, 654)), (0, 382))
    label(sheet, 600, 946, "P1 replay during a flip")
    sheet.save(output / "GhostRace.jpg", quality=96)


def signal_gallery():
    sheet = Image.new("RGB", (1448, 1070), "#111b2b")
    for i, (name, caption) in enumerate([
        ("patrol", "Raider, scout, live trap, scrap and mineral"),
        ("suppressed", "Trap suppressed"),
        ("checkpoint-idle", "Checkpoint ahead"),
        ("checkpoint-on", "Respawn point saved"),
        ("gate-locked", "Extraction locked"),
        ("gate-ready", "Ready to extract"),
    ]):
        x, y = 728*(i%2), 358*(i//2)
        frame = shot(name).resize((720, 405), Image.Resampling.LANCZOS)
        top = [50, 34, 55][i//2]
        sheet.paste(frame.crop((0, top, 720, top+308)), (x, y))
        label(sheet, x+360, y+330, caption)
    sheet.save(output / "RouteSignals.jpg", quality=96)

    sheet = Image.new("RGB", (1448, 690), "#111b2b")
    for i, (name, top, caption) in enumerate([
        ("salvage", 108, "Crate, scrap pile and mineral patch"),
        ("fragments", 0, "Debris and collectible drops"),
    ]):
        frame = shot(name).resize((720, 405), Image.Resampling.LANCZOS)
        sheet.paste(frame.crop((0, top, 720, top+292)), (728*i, 0))
        label(sheet, 728*i+360, 316, caption)
    sheet.paste(shot("pads").crop((0, 352, 1920, 730)).resize((1448, 285), Image.Resampling.LANCZOS), (0, 348))
    for i, caption in enumerate(["Boost", "Launch", "Grind boost"]):
        label(sheet, 256+i*468, 660, caption)
    sheet.save(output / "Salvage.jpg", quality=96)


def riding_gallery():
    shots = [
        ("edge-jump", 635, 410, "Takeoff"),
        ("touchdown", 810, 560, "Landing"),
        ("rail-contact", 630, 560, "Grind"),
    ]
    recovery = [
        ("hit-protection", 810, 525, "Hit protection"),
        ("fall-90", 874, 733, "Board ejection"),
        ("recover-90", 810, 733, "Leftward remount"),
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


def combat_gallery():
    if (source / "smoke-fuse-end.png").exists():
        sheet = Image.new("RGB", (1536, 462), "#111b2b")
        for i, (name, caption) in enumerate([
            ("fuse-start", "Fuse armed"), ("fuse-middle", "Closing in"),
            ("fuse-end", "Final warning"), ("gunner", "Burst warning")
        ]):
            frame = shot(name).crop((493, 36, 1427, 1044))
            sheet.paste(frame.resize((378, 408), Image.Resampling.LANCZOS), (384*i+3, 0))
            label(sheet, 384*i+192, 433, caption)
        sheet.save(output / "EnemyWarnings.jpg", quality=96)
    if (source / "smoke-combat-lit.png").exists():
        lighting = Image.new("RGB", (1128, 354), "#111b2b")
        for i, (name, caption) in enumerate([
            ("combat-ambient", "Ambient and fixture lighting"),
            ("combat-lit", "Explosion lighting enabled"),
        ]):
            lighting.paste(shot(name).crop((620, 365, 1180, 667)), (568*i, 0))
            label(lighting, 568*i+280, 328, caption)
        lighting.save(output / "CombatLighting.jpg", quality=96)

    sheet = Image.new("RGB", (1632, 1374), "#111b2b")
    armor = shot("armor")
    sheet.paste(armor.crop((0, 162, 1920, 628)).resize((1632, 396), Image.Resampling.LANCZOS), (0, 0))
    for x, caption in zip([270, 816, 1360], ["100% hull", "60% hull", "20% hull"]):
        label(sheet, x, 425, caption)
    for i, (x, y, caption) in enumerate([
        (263, 818, "Standard"), (619, 837, "Mortar"), (974, 818, "Recall"),
        (1330, 835, "Seeker"), (1686, 714, "Helix")
    ]):
        left = 8+i*325
        sheet.paste(armor.crop((x-168, y-133, x+148, y+133)), (left, 458))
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


if __name__ == "__main__":
    if all((source / f"smoke-ui-{name}.png").exists() for name in ("sockets", "swap-parts", "correction")):
        console_gallery()
    if (source / "smoke-prologue-signal.png").exists():
        opening_gallery()
    if (source / "smoke-ship-upgraded.png").exists():
        ship_gallery()
    if (source / "smoke-destination-3.png").exists():
        destination_gallery()
    if (source / "smoke-ghost-flip.png").exists():
        ghost_gallery()
    if (source / "smoke-gate-ready.png").exists():
        signal_gallery()
    if (source / "smoke-rail-contact.png").exists():
        riding_gallery()
    if (source / "smoke-debris.png").exists():
        combat_gallery()
    attack_gallery()
    roster = shot("mob-gallery")
    bodies = ["Tread", "Sentry", "Cannon", "Rotor", "Beast", "Wing", "Crystal", "Mask",
              "Crab", "Idol", "Beetle", "Bloom", "Moth", "Fungus", "Serpent", "Ray",
              "Bell", "Siege Walker", "Carrier"]
    sheet = Image.new("RGB", (1720, 1280), "#111b2b")
    for i, body in enumerate(bodies):
        x, y = i % 5 * 344, i // 5 * 320
        cx = round(960 + (i % 5 - 2) * 61 * 1080 / 196)
        cy = round(540 + (i // 5 - 1.5) * 49 * 1080 / 196 * .974)
        if body == "Siege Walker":
            cy -= 30
        elif body == "Moth":
            cy -= 13
        sheet.paste(roster.crop((cx-166, cy-136, cx+166, cy+124)), (x+6, y+6))
        label(sheet, x+172, y+291, body)
    sheet.save(output / "MobGallery.jpg", quality=95)

    # Keep fixed crops so the moving parts can be compared against the chassis.
    sheet = Image.new("RGB", (1304, 992), "#111b2b")
    for i, step in enumerate([0, 6, 12, 18]):
        frame = shot(f"mob-motion-{step}") if step else roster
        label(sheet, 300+i*288, 25, f"{step/60:.1f} s" if step else "Rest")
        for row, (body, cx, cy) in enumerate([
            ("Rotor", 1296, 144), ("Beast", 1632, 144), ("Moth", 960, 664), ("Serpent", 1632, 672)
        ]):
            y = 50+row*236
            if not i:
                label(sheet, 76, y+114, body)
            sheet.paste(frame.crop((cx-140, cy-114, cx+140, cy+114)), (160+i*288, y))
    sheet.save(output / "MobMotion.jpg", quality=95)

    bosses = ["Scrap Keeper", "Glass Fang", "Spore Engine", "Sun Eater", "The Hollow", "Crown of Rust"]
    sheet = Image.new("RGB", (1432, 1272), "#111b2b")
    for i, name in enumerate(bosses):
        x, y = i % 2 * 716, i // 2 * 424
        boss = shot("keeper" if i == 0 else f"guardian-{i}")
        cx, cy = (824, 436) if i == 0 else (1000, 289)
        sheet.paste(boss.crop((cx-352, cy-184, cx+352, cy+184)), (x+6, y))
        label(sheet, x+358, y+394, name)
    sheet.save(output / "GuardianGallery.jpg", quality=94)

    sheet = Image.new("RGB", (1472, 1340), "#111b2b")
    for name, bounds, size, origin in [
        ("inventory", (604, 118, 1208, 940), (510, 694), (0, 0)),
        ("packs", (630, 178, 1765, 657), (950, 401), (522, 0)),
        ("environment-00-1", (0, 245, 1920, 813), (950, 281), (522, 413)),
        ("deck", (0, 86, 1920, 913), (1472, 634), (0, 706)),
    ]:
        sheet.paste(shot(name).crop(bounds).resize(size, Image.Resampling.LANCZOS), origin)
    sheet.save(output / "RidePreview.jpg", quality=94)
