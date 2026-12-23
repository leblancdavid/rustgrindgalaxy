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
