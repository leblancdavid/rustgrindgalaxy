"""Assemble the windowed EnvironmentSmoke captures with Pillow (Windows)."""
import os
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont


source = Path(os.environ["APPDATA"]) / "Godot/app_userdata/Rust Grind Galaxy"
output = Path(__file__).resolve().parents[1] / "docs/art/EnvironmentGallery.jpg"
zones = "Industrial Station Jungle Hills Desert Mountain Underwater Caves Ruins City".split()
sheet = Image.new("RGB", (2146, 2160), "#111b2b")
draw = ImageDraw.Draw(sheet)
font = ImageFont.truetype("C:/Windows/Fonts/segoeuib.ttf", 21)
for j, title in enumerate(["FLAT DECK", "SHALLOW DESCENT", "45° DESCENT", "45° ASCENT"]):
    draw.text((162 + j * 496, 26), title, font=font, fill="#ffc572")
for i, name in enumerate(zones):
    y = 70 + i * 208
    draw.text((18, y + 82), name, font=font, fill="#d7ebf7")
    for j in range(4):
        with Image.open(source / f"smoke-environment-{i:02}-{j}.png") as image:
            w, h = image.size
            scene = image.crop((0, int(.108 * h), w, int(.83 * h)))
            sheet.paste(scene.resize((486, 198), Image.Resampling.LANCZOS), (162 + j * 496, y))
sheet.save(output, quality=91)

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
                crop = (711,300,1391,746) if name == "kelp" else (190,32,1730,1042)
                motion.paste(frame.crop(crop).resize((680,446),Image.Resampling.LANCZOS), (688*col,y+40))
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
        deck = image.crop((0, int(.22 * h), w, int(.846 * h)))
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

if (source / "smoke-ring-shadow.png").exists():
    planets = Image.new("RGB", (1372, 1072), "#111b2b")
    draw = ImageDraw.Draw(planets)
    for i, (name, caption, left, top) in enumerate([
        ("deck", "CREW DECK", 1000, 100),
        ("ring-shadow", "LOW SUN  /  TEST ONLY", 1000, 100),
        ("environment-06-0", "CRATERED MOON  /  REEF", 0, 98),
        ("environment-08-1", "GAS GIANT  /  RUINS", 450, 96),
    ]):
        x, y = 692*(i%2), 536*(i//2)
        draw.text((x+10, y+8), caption, font=font, fill="#ffc572")
        with Image.open(source / f"smoke-{name}.png") as image:
            frame = image.resize((1920, 1080), Image.Resampling.LANCZOS)
            planets.paste(frame.crop((left, top, left+680, top+480)), (x, y+44))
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
                scene = image.crop((0, int(.1*h), w, int(.68*h)))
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
        panel(name, (800, 468, 1500, 688), (700, 220), 712*col, 836, title)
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
            scene = image.crop((0, int(.1 * h), w, int(.85 * h)))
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
