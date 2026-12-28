"""Assemble windowed environment, passage, ship and weather captures with Pillow (Windows)."""
import os
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont


source = Path(os.environ["APPDATA"]) / "Godot/app_userdata/Rust Grind Galaxy"
output = Path(__file__).resolve().parents[1] / "docs/art/EnvironmentGallery.jpg"
zones = "Industrial Station Jungle Hills Desert Mountain Underwater Caves Ruins City".split()
font = ImageFont.truetype("C:/Windows/Fonts/segoeuib.ttf", 21)


def world_comparison(before):
    """Match crops from the same fixed test cameras in two windowed builds."""
    rows = [
        [("Cargo hoist", "works-00", (432, 42, 1500, 816)),
         ("Solar array", "works-01", (470, 0, 1538, 774))],
        [("Jungle", "grove-02", (48, 84, 1290, 984)),
         ("Hills", "grove-03", (630, 40, 1872, 940))],
        [("Sandstone", "grove-04", (615, 165, 1857, 1065)),
         ("Snow peaks", "grove-05", (92, 44, 1334, 944))],
        [("Reef", "grove-06", (65, 142, 1307, 1042)),
         ("Caves", "grove-07", (150, 120, 1392, 1020))],
        [("Ruins", "works-08", (50, 0, 1292, 900)),
         ("City", "works-09", (678, 125, 1920, 1025))],
        [("Cargo tug", "traffic-00", (0, 82, 1920, 998)),
         ("Station ferry", "traffic-01", (0, 82, 1920, 998)),
         ("City skimmer", "traffic-09", (0, 82, 1920, 998))],
        [("Truss", "pier-00", (669, 0, 1251, 1080)),
         ("Hydraulic ram", "pier-01", (669, 0, 1251, 1080)),
         ("Plated pier", "pier-09", (669, 0, 1251, 1080)),
         ("Carved stone", "pier-08", (669, 0, 1251, 1080))],
        [("Hills skyline and forest canopy", "parallax-2", (0, 0, 1920, 1080))],
        [("Mountain descent", "environment-05-2", (0, 134, 1920, 890))],
        [("Industrial descent", "environment-00-2", (0, 134, 1920, 890))],
        [("Salvage", "salvage-types", (270, 42, 1650, 393))],
        [("Crew deck", "deck", (0, 103, 1920, 898))],
    ]
    width, gap, header = 920, 16, 54
    sizes = []
    for row in rows:
        _, _, (x, y, right, bottom) = row[0]
        w = (width-8*(len(row)-1))//len(row)
        sizes.append((w, round(w*(bottom-y)/(right-x))))
    grid = Image.new("RGB", (2*width+gap, header+sum(h+42 for _, h in sizes)), "#111b2b")
    pen = ImageDraw.Draw(grid)
    for column, (folder, title, color) in enumerate([
        (Path(before), "BEFORE", "#ffc572"), (source, "AFTER", "#74eff4")
    ]):
        x, y = column*(width+gap), header
        pen.text((x+width//2, header//2), title, anchor="mm", fill=color, font=font)
        for row, (w, h) in zip(rows, sizes):
            for i, (label, name, crop) in enumerate(row):
                left = x+i*(w+8)
                with Image.open(folder / f"smoke-{name}.png") as image:
                    frame = image.resize((1920, 1080), Image.Resampling.LANCZOS)
                    grid.paste(frame.crop(crop).resize((w, h), Image.Resampling.LANCZOS), (left, y))
                pen.text((left+w//2, y+h+19), label, anchor="mm", font=font, fill="#d7ebf7")
            y += h+42
    grid.save(output.with_name("WorldComparison.jpg"), quality=95, subsampling=0)


if "--world-before" in sys.argv:
    world_comparison(sys.argv[sys.argv.index("--world-before")+1])
    sys.exit(0)

sheet = Image.new("RGB", (2146, 2160), "#111b2b")
draw = ImageDraw.Draw(sheet)
for j, title in enumerate(["FLAT DECK", "SHALLOW DESCENT", "45° DESCENT", "45° ASCENT"]):
    draw.text((162 + j * 496, 26), title, font=font, fill="#ffc572")
for i, name in enumerate(zones):
    y = 70 + i * 208
    draw.text((18, y + 82), name, font=font, fill="#d7ebf7")
    for j in range(4):
        with Image.open(source / f"smoke-environment-{i:02}-{j}.png") as image:
            w, h = image.size
            scene = image.crop((0, int(.128 * h), w, int(.82 * h)))
            sheet.paste(scene.resize((486, 189), Image.Resampling.LANCZOS), (162 + j * 496, y))
sheet.save(output, quality=91)

if "--biomes-only" in sys.argv:
    sys.exit(0)

if (source / "smoke-parallax-3.png").exists():
    motion = Image.new("RGB", (1612, 990), "#111b2b")
    draw = ImageDraw.Draw(motion)
    for i, title in enumerate(["START", "155 PX RIGHT", "100 PX UP", "BACK AT START"]):
        x, y = i%2*812, i//2*500
        draw.text((x+8, y+5), title, font=font, fill="#ffc572")
        with Image.open(source / f"smoke-parallax-{i}.png") as image:
            motion.paste(image.resize((800, 450), Image.Resampling.LANCZOS), (x, y+40))
    motion.save(output.with_name("Parallax.jpg"), quality=96)

if all((source / f"smoke-{name}.png").exists()
       for name in ("surfaces-0", "surfaces-1", "rail-contact", "worn-rail")):
    # Same physical span, projection and lighting for every surface.
    profiles = ["Girder", "Pipe", "Cable", "Stone", "Neon", "Wall", "Ledge", "Vine",
                "Ice shelf", "Rope", "Truss", "Timber", "Geode", "Spine", "Chain", "Induction"]
    rails = Image.new("RGB", (1804, 8*282+356), "#111b2b")
    draw = ImageDraw.Draw(rails)
    for page in range(2):
        with Image.open(source / f"smoke-surfaces-{page}.png") as image:
            frame = image.resize((1920, 1080), Image.Resampling.LANCZOS)
            for i in range(8):
                col, row = i%2, i//2
                x, y = col*908, (page*4+row)*282
                cx = round(960+(col*2-1)*103*1080/236)
                line = round(540-(104-row*58)*.974*1080/236)
                draw.text((x+10, y+4), profiles[page*8+i].upper(), font=font, fill="#ffc572")
                rails.paste(frame.crop((cx-448, line-24, cx+448, line+216)), (x, y+36))
    for col, (sample, title) in enumerate([("rail-contact", "BOARD CONTACT"), ("worn-rail", "WORN CROSSING")]):
        x, y = col*908, 8*282
        draw.text((x+10, y+4), title, font=font, fill="#ffc572")
        with Image.open(source / f"smoke-{sample}.png") as image:
            frame = image.resize((1920, 1080), Image.Resampling.LANCZOS)
            # Show the sparks at the lip up close and the stripes across the full dip.
            crop = (52, 397, 1117, 769) if col == 0 else (0, 296, 1680, 883)
            rails.paste(frame.crop(crop).resize((896, 313), Image.Resampling.LANCZOS), (x, y+36))
    rails.save(output.with_name("GrindSurfaces.jpg"), quality=96)

# CrossingSmoke rides the eight layouts, then repeats two suspended
# crossings in different biomes. Keep the lower route in the frame and
# stop above the reward banner that can appear under the City transfer.
lines = [
    "RUINS  /  WALL RUN", "CITY  /  LEDGE TRANSFER",
    "STATION  /  SUSPENSION BRIDGE", "DESERT  /  CRUMBLING CROSSING",
    "MOUNTAIN  /  FROZEN DESCENT", "JUNGLE  /  CANOPY RUN",
    "CAVES  /  SPLIT PATH", "FOUNDRY  /  COLLAPSED VIADUCT",
    "REEF  /  CANOPY RUN", "HILLS  /  SUSPENSION BRIDGE",
]
if all((source / f"smoke-grind-line-{i}.png").exists() for i in range(len(lines))):
    riding = Image.new("RGB", (1612, 358*(len(lines)//2)), "#111b2b")
    draw = ImageDraw.Draw(riding)
    for i, title in enumerate(lines):
        x, y = i%2*812, i//2*358
        draw.text((x+10, y+5), title, font=font, fill="#ffc572")
        with Image.open(source / f"smoke-grind-line-{i}.png") as image:
            frame = image.resize((1920, 1080), Image.Resampling.LANCZOS)
            riding.paste(frame.crop((320, 170, 1920, 790)).resize((800, 310), Image.Resampling.LANCZOS), (x, y+40))
    riding.save(output.with_name("GrindLines.jpg"), quality=96)

# The same point on the second rolling tile in each planetary starting region.
trails = ["Hills", "Jungle", "Desert", "Mountain", "Caves", "Underwater", "Ruins", "Industrial", "City"]
if all((source / f"smoke-{name}.png").exists() for name in trails):
    descents = Image.new("RGB", (1936, 916), "#111b2b")
    draw = ImageDraw.Draw(descents)
    for i, name in enumerate(trails):
        x, y = i%3*648, i//3*308
        draw.text((x+10, y+4), name.upper(), font=font, fill="#ffc572")
        with Image.open(source / f"smoke-{name}.png") as image:
            frame = image.resize((1920, 1080), Image.Resampling.LANCZOS)
            descents.paste(frame.crop((0, 133, 1920, 889)).resize((640, 252), Image.Resampling.LANCZOS), (x, y+40))
    descents.save(output.with_name("Trails.jpg"), quality=95)

terrain_samples = [
    ("Hills", "HILLS  /  ROOTS AND MOSS"),
    ("Jungle", "JUNGLE  /  PALMS AND BROADLEAVES"),
    ("Desert", "DESERT  /  SANDSTONE"),
    ("Mountain", "MOUNTAIN  /  SNOW AND ICE"),
    ("rock-gap", "RAVINE  /  TRACK EDGE"),
    ("rock-fall", "RAVINE  /  BELOW THE TRACK"),
    ("rock-bridge", "JUNGLE  /  LOWER ROUTE"),
    ("rock-transition", "JUNGLE TO RUINS  /  CLIFF FOOT"),
    ("rock-entry", "STATION TO JUNGLE  /  CLIFF FACE"),
    ("rock-join", "REEF TO CAVES  /  ROCK STRATA"),
    ("environment-00-2", "FOUNDRY  /  PLATED PIER"),
    ("environment-08-0", "RUINS  /  CARVED PIERS"),
]
if all((source / f"smoke-{name}.png").exists() for name, _ in terrain_samples):
    terrain = Image.new("RGB", (1612, 358*(len(terrain_samples)//2)), "#111b2b")
    draw = ImageDraw.Draw(terrain)
    for i, (name, title) in enumerate(terrain_samples):
        x, y = (i % 2)*812, (i // 2)*358
        draw.text((x+10, y+5), title, font=font, fill="#ffc572")
        with Image.open(source / f"smoke-{name}.png") as image:
            frame = image.resize((1920, 1080), Image.Resampling.LANCZOS)
            top = 177 if name.startswith("rock-") else 140
            scene = frame.crop((0, top, 1920, top+744))
            terrain.paste(scene.resize((800, 310), Image.Resampling.LANCZOS), (x, y+40))
    terrain.save(output.with_name("Terrain.jpg"), quality=96)

piers = [(0, "OPEN TRUSS"), (1, "HYDRAULIC RAM"), (9, "PLATED PIER"), (8, "CARVED STONE")]
if all((source / f"smoke-pier-{zone:02}.png").exists() for zone, _ in piers):
    detail = Image.new("RGB", (1464, 640), "#111b2b")
    draw = ImageDraw.Draw(detail)
    for i, (zone, title) in enumerate(piers):
        x = i*368
        draw.text((x+12, 7), title, font=font, fill="#ffc572")
        with Image.open(source / f"smoke-pier-{zone:02}.png") as image:
            frame = image.resize((1920, 1080), Image.Resampling.LANCZOS)
            crop = frame.crop((636, 0, 1284, 1080))
            detail.paste(crop.resize((360, 600), Image.Resampling.LANCZOS), (x, 40))
    detail.save(output.with_name("Piers.jpg"), quality=96)

def ridge_gallery(filename, prefix, views):
    if not all((source / f"smoke-{prefix}-{zone:02}.png").exists() for zone, _ in views):
        return
    detail = Image.new("RGB", (1612, 500*(len(views)//2)-10), "#111b2b")
    draw = ImageDraw.Draw(detail)
    for i, (zone, title) in enumerate(views):
        x, y = i%2*812, i//2*500
        draw.text((x+10, y+4), title, font=font, fill="#ffc572")
        with Image.open(source / f"smoke-{prefix}-{zone:02}.png") as image:
            detail.paste(image.resize((800, 450), Image.Resampling.LANCZOS), (x, y+40))
    detail.save(output.with_name(filename), quality=96)


ridge_gallery("Groves.jpg", "grove", [
    (2, "JUNGLE  /  PALMS"), (3, "HILLS  /  BROADLEAVES"), (4, "DESERT  /  SANDSTONE AND CACTI"),
    (5, "MOUNTAIN  /  FIR AND PINE"), (6, "REEF  /  TUBE SPONGES"), (7, "CAVES  /  CRYSTALS")])
ridge_gallery("Structures.jpg", "works", [
    (0, "FOUNDRY  /  CARGO HOIST"), (1, "STATION  /  DOCKING RINGS"),
    (8, "RUINS  /  SOLAR GATE"), (9, "CITY  /  ROOFTOPS")])

if (source / "smoke-traffic-09.png").exists():
    traffic = Image.new("RGB", (1356, 1152), "#111b2b")
    draw = ImageDraw.Draw(traffic)
    for i, (zone, title) in enumerate([
        (0, "INDUSTRIAL  /  CARGO TUG"), (1, "STATION  /  FERRY"),
        (2, "JUNGLE  /  FLOCK"), (6, "REEF  /  SCHOOL"),
        (7, "CAVES  /  BATS"), (9, "CITY  /  SKIMMER"),
    ]):
        x, y = (i % 2)*684, (i // 2)*384
        draw.text((x+12, y+5), title, font=font, fill="#ffc572")
        with Image.open(source / f"smoke-traffic-{zone:02}.png") as image:
            frame = image.resize((672, 378), Image.Resampling.LANCZOS)
            traffic.paste(frame.crop((0, 20, 672, 360)), (x, y+40))
    traffic.save(output.with_name("Traffic.jpg"), quality=96)

if (source / "smoke-hollow-exit.png").exists():
    passages = Image.new("RGB", (1448, 964), "#111b2b")
    draw = ImageDraw.Draw(passages)
    for i, name in enumerate(["CASCADE", "FREIGHT LIFT", "GRAVITY INVERTER", "PHASE GATE",
                              "CRYSTAL HOLLOW  /  TRAPDOOR", "CRYSTAL HOLLOW  /  EXIT"]):
        x, y = 728*(i % 2), 324*(i // 2)
        draw.text((x+10, y+6), name, font=font, fill="#ffc572")
        sample = f"passage-{i+1}" if i < 5 else "hollow-exit"
        with Image.open(source / f"smoke-{sample}.png") as image:
            frame = image.resize((1920, 1080), Image.Resampling.LANCZOS)
            crop = frame.crop((0, 158, 1920, 894))
            passages.paste(crop.resize((720, 276), Image.Resampling.LANCZOS), (x, y+40))
    passages.save(output.with_name("Passages.jpg"), quality=95)

if (source / "smoke-kelp-current.png").exists():
    motion = Image.new("RGB", (1368, 1980), "#111b2b")
    draw = ImageDraw.Draw(motion)
    for row, (name, title) in enumerate([
        ("Hoist", "INDUSTRIAL  /  CARGO HOIST"),
        ("DockRing", "STATION  /  DOCKING RING"),
        ("Turbine", "HILLS  /  WIND TURBINE"),
        ("kelp", "REEF  /  STILL AND WITH CURRENT"),
    ]):
        y = row * 495
        draw.text((10, y+7), title, font=font, fill="#ffc572")
        for col, state in enumerate(("still","current") if name == "kelp" else ("rest","move")):
            with Image.open(source / f"smoke-{name}-{state}.png") as image:
                frame = image.resize((1920,1080), Image.Resampling.LANCZOS)
                motion.paste(frame.crop((190,32,1730,1042)).resize((680,446),Image.Resampling.LANCZOS), (688*col,y+40))
    motion.save(output.with_name("LandmarkMotion.jpg"),quality=96)

if (source / "smoke-fixture-Lantern.png").exists():
    fixtures = Image.new("RGB", (1452, 1200), "#111b2b")
    draw = ImageDraw.Draw(fixtures)
    for i, name in enumerate(["Streetlamp", "Beacon", "DeckStrip", "Bloom", "Lantern", "Crystal"]):
        x, y = 486*(i%3), 600*(i//3)
        with Image.open(source / f"smoke-fixture-{name}.png") as image:
            frame = image.resize((1920, 1080), Image.Resampling.LANCZOS)
            tile = frame.crop((490, 0, 1430, 1080))
            fixtures.paste(tile.resize((480, 551), Image.Resampling.LANCZOS), (x, y))
        draw.text((x+240, y+573), "Deck strip" if name == "DeckStrip" else name,
                  anchor="mm", font=font, fill="#ffc572")
    fixtures.save(output.with_name("Fixtures.jpg"), quality=96)

# Show the underside and the front edge at a larger scale than the biome index.
detail = Image.new("RGB", (1612, 576), "#111b2b")
for i, sample in enumerate(["00-0", "00-2", "02-1", "07-3"]):
    with Image.open(source / f"smoke-environment-{sample}.png") as image:
        w, h = image.size
        deck = image.crop((0, int(.194 * h), w, int(.82 * h)))
        detail.paste(deck.resize((800, 282), Image.Resampling.LANCZOS), (i % 2 * 812, i // 2 * 294))
detail.save(output.with_name("DeckDetails.jpg"), quality=94)

lighting = Image.new("RGB", (1412, 590), "#111b2b")
draw = ImageDraw.Draw(lighting)
for column, title in enumerate(["PLANET LIGHT ONLY", "PLANET + LOCAL LIGHTS"]):
    draw.text((column * 712 + 14, 10), title, font=font, fill="#ffc572")
    for row, zone in enumerate(["00", "07"]):
        label = f"environment-{zone}-0" if column else f"ambient-{zone}"
        with Image.open(source / f"smoke-{label}.png") as image:
            w, h = image.size
            scene = image.crop((0, int(.16 * h), w, int(.83 * h)))
            lighting.paste(scene.resize((700, 264), Image.Resampling.LANCZOS), (column * 712, 48 + row * 276))
lighting.save(output.with_name("LightingComparison.jpg"), quality=95)

if (source / "smoke-ring-shadow.png").exists() and (source / "smoke-parallax-2.png").exists():
    planets = Image.new("RGB", (1372, 1072), "#111b2b")
    draw = ImageDraw.Draw(planets)
    for i, (name, caption, left, top) in enumerate([
        ("deck", "CREW DECK", 1000, 100),
        ("ring-shadow", "LOW SUN  /  TEST ONLY", 1000, 100),
        ("environment-00-2", "CRATERED MOON  /  FOUNDRY", 600, 4),
        ("parallax-2", "GAS GIANT  /  HILLS", 868, 8),
    ]):
        x, y = 692*(i%2), 536*(i//2)
        draw.text((x+10, y+8), caption, font=font, fill="#ffc572")
        with Image.open(source / f"smoke-{name}.png") as image:
            frame = image.resize((1920, 1080), Image.Resampling.LANCZOS)
            w, h = (612, 432) if name == "environment-00-2" else (680, 480)
            planets.paste(frame.crop((left, top, left+w, top+h)).resize((680, 480), Image.Resampling.LANCZOS), (x, y+44))
    planets.save(output.with_name("Planets.jpg"), quality=96)

if (source / "smoke-vapor-36.png").exists():
    skyline = Image.new("RGB", (1612, 1318), "#111b2b")
    draw = ImageDraw.Draw(skyline)
    for col, mode in enumerate(["off", "on"]):
        x = col*812
        draw.text((x+10, 8), "SKYLINE LIGHTS " + mode.upper(), font=font, fill="#ffc572")
        for row, zone in enumerate(["00", "01", "09"]):
            with Image.open(source / f"smoke-skyline-{mode}-{zone}.png") as image:
                w, h = image.size
                scene = image.crop((0, int(.128*h), w, int(.708*h)))
                skyline.paste(scene.resize((800, 261), Image.Resampling.LANCZOS), (x, 46+row*273))
    draw.text((10, 868), "INDUSTRIAL VENT  /  RISING STEAM", font=font, fill="#ffc572")
    for i, name in enumerate(["environment-00-0", "vapor-18", "vapor-36"]):
        with Image.open(source / f"smoke-{name}.png") as image:
            frame = image.resize((1920, 1080), Image.Resampling.LANCZOS)
            skyline.paste(frame.crop((0, 246, 528, 650)), (i*542, 906))
    skyline.save(output.with_name("Skyline.jpg"), quality=96)

if all((source / f"smoke-{name}.png").exists() for name in ("deck", "dry-metal", "weather-rain")):
    ambience = Image.new("RGB", (1412, 1104), "#111b2b")
    draw = ImageDraw.Draw(ambience)
    def panel(name, box, size, x, y, title):
        with Image.open(source / f"smoke-{name}.png") as image:
            scene = image.convert("RGB").resize((1920, 1080), Image.Resampling.LANCZOS)
            ambience.paste(scene.crop(box).resize(size, Image.Resampling.LANCZOS), (x, y+40))
        draw.text((x+12, y+6), title, font=font, fill="#ffc572")

    panel("deck", (0, 110, 1920, 908), (1092, 454), 160, 0, "CREW DECK  /  BRIDGE ACTIVE")
    for col, (zone, title) in enumerate([("06", "REEF"), ("07", "CAVES")]):
        panel(f"environment-{zone}-0", (0, 132, 1920, 900), (700, 280), 712*col, 504, title)
    for col, (name, title) in enumerate([("dry-metal", "DRY FINISH"), ("weather-rain", "RAIN ON METAL")]):
        panel(name, (660, 438, 1360, 658), (700, 220), 712*col, 836, title)
    ambience.save(output.with_name("Ambience.jpg"), quality=95)

fronts = ["overcast", "mist", "rain", "sun", "sand", "snow"]
if all((source / f"smoke-weather-{name}.png").exists() for name in fronts):
    weather = Image.new("RGB", (1424, 1044), "#111b2b")
    draw = ImageDraw.Draw(weather)
    for i, name in enumerate(fronts):
        x, y = (i % 2) * 724, (i // 2) * 348
        draw.text((x + 8, y + 6), f"{zones[i]}  /  {name}".upper(), font=font, fill="#ffc572")
        with Image.open(source / f"smoke-weather-{name}.png") as image:
            w, h = image.size
            scene = image.crop((int(.038*w), int(.128*h), int(.962*w), int(.82*h)))
            weather.paste(scene.resize((700, 295), Image.Resampling.LANCZOS), (x, y + 40))
    weather.save(output.with_name("WeatherGallery.jpg"), quality=94)

layers = ["rain", "snow", "sand", "mist"]
if all((source / f"smoke-distant-{name}.png").exists() for name in layers):
    comparison = Image.new("RGB", (1412, 952), "#111b2b")
    draw = ImageDraw.Draw(comparison)
    for col, label in enumerate(["BACKGROUND ONLY", "BACKGROUND + FOREGROUND"]):
        draw.text((col * 712 + 10, 8), label, font=font, fill="#ffc572")
        prefix = "weather" if col else "distant"
        for row, name in enumerate(layers):
            with Image.open(source / f"smoke-{prefix}-{name}.png") as image:
                w, h = image.size
                scene = image.crop((0, int(.28 * h), w, int(.83 * h)))
                comparison.paste(scene.resize((700, 216), Image.Resampling.LANCZOS), (col * 712, 46 + row * 228))
    comparison.save(output.with_name("WeatherDepth.jpg"), quality=96)

if "--compare" in sys.argv:
    from io import BytesIO
    from subprocess import check_output

    # Compare the same fixed layouts. The combat preview rolls a new planet
    # on launch, so it cannot show a matched pair of landscapes.
    def biome_panel(zone, slope):
        x, y = 162 + slope * 496, 70 + zone * 208
        return ("EnvironmentGallery", (x, y, x+486, y+189), 311)

    panels = [
        ("RidePreview", (0, 706, 1472, 1340), 344),
        ("DeckDetails", (0, 0, 800, 282), 282),
        biome_panel(3, 0),  # Hills: trunks, crowns and the continuous foundation.
        ("DeckDetails", (0, 294, 800, 576), 282),
        biome_panel(5, 2),  # Mountain: exposed ridge behind the descent.
        ("DeckDetails", (812, 294, 1612, 576), 282),
    ]
    comparison = Image.new("RGB", (1612, 40+sum(h+12 for _, _, h in panels)), "#111b2b")
    draw = ImageDraw.Draw(comparison)
    for col, (title, tint) in enumerate([("BEFORE  /  000da79", "#ffc572"), ("AFTER", "#74eff4")]):
        draw.text((14+812*col, 10), title, font=font, fill=tint)
        y = 52
        for name, bounds, height in panels:
            file = output.with_name(name+".jpg")
            src = file if col else BytesIO(check_output(["git", "show", f"000da79:docs/art/{file.name}"], cwd=output.parent))
            with Image.open(src) as image:
                frame = image.crop(bounds).resize((800, height), Image.Resampling.LANCZOS)
                comparison.paste(frame, (812*col, y))
            y += height+12
    comparison.save(output.with_name("BeforeAfter.jpg"), quality=96)
