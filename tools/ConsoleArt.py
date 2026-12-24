"""Bake the high-DPI, nine-patch console surround for GameUi. Requires Pillow."""
from pathlib import Path
from random import Random

from PIL import Image, ImageChops, ImageDraw


def console():
    # Work in UI units, supersample the cut edges and export at 4x for 2160p.
    width, height, scale = 224, 128, 8
    size = width * scale, height * scale
    image = Image.new("RGBA", size)
    pen = ImageDraw.Draw(image)
    rng = Random(730)

    def pt(x, y):
        return round(x * scale), round(y * scale)

    def rim(inset, corner, color):
        a, b = inset, inset + corner
        pen.polygon([pt(b, a), pt(width-b, a), pt(width-a, b), pt(width-a, height-b),
                     pt(width-b, height-a), pt(b, height-a), pt(a, height-b), pt(a, b)], color)

    # The bright outer lip rolls down into the steel. A dark gasket separates
    # the metal from the glass. Keep the inset and the long, tiled rails clean.
    for layer in [(0, 12, "#02070d"), (.75, 11.5, "#697a80"), (1.12, 11.3, "#a8b6b6"),
                  (1.62, 11, "#6d7e84"), (2.25, 10.5, "#475b66"), (3.5, 9.8, "#394b55"),
                  (4.75, 9, "#2d3b43"), (5.5, 8.5, "#1e2a32")]:
        rim(*layer)
    # Smooth oxidation blooms under the corner fasteners. Blending continuous
    # fields keeps the patina readable when the entire bevel is only 8 px wide.
    def field(step):
        dims = (int(width/step), int(height/step))
        coarse = Image.frombytes("L", dims, rng.randbytes(dims[0]*dims[1]))
        return coarse.resize(size, Image.Resampling.BICUBIC)

    cloud = Image.blend(field(7), field(2.5), .32)
    oxide = Image.blend(cloud, field(1.2), .12)
    rust = Image.composite(Image.new("RGBA", size, "#c8743e"), Image.new("RGBA", size, "#502f26"), cloud)
    mask = Image.new("L", size)
    shape = ImageDraw.Draw(mask)
    for i in range(50):
        # Keep wear and hardware within the fixed corners of the nine-patch.
        falloff = 1-i/50
        for x in (9, width-9):
            for y in (9, height-9):
                rx, ry = 58*falloff, 16*falloff
                shape.ellipse([pt(x-rx,y-ry), pt(x+rx,y+ry)], 5*i)
                shape.ellipse([pt(x-ry,y-rx*.6), pt(x+ry,y+rx*.6)], 5*i)
    mask = ImageChops.multiply(mask, oxide.point(lambda n: (n-40)*1.8))
    image.paste(rust, mask=ImageChops.multiply(mask, image.getchannel("A")))
    rim(6.25, 8, "#070d13")
    rim(7.5, 7.25, "#40535c")
    rim(8.12, 6.8, "#0e1a21")

    for flip in (False, True):
        def panel(points, color):
            pen.polygon([pt(width-x, height-y) if flip else pt(x, y) for x, y in points], color)

        # Inlaid enamel strip with three paint breaks, opposite a set of vents.
        panel([(17, 1.5), (70, 1.5), (65, 6), (17, 6)], "#1e272a")
        panel([(18, 1.75), (68, 1.75), (64, 5.5), (18, 5.5)], "#a74a29")
        panel([(18, 1.75), (68, 1.75), (66, 3.5), (18, 3.5)], "#d8713e")
        panel([(18, 1.5), (68, 1.5), (67.5, 2), (18, 2)], "#ffb481")
        for x in (40, 46, 52):
            panel([(x, 1.5), (x+3, 1.5), (x, 5.5), (x-3, 5.5)], "#2a2524")
        for x in range(width-52, width-19, 7):
            panel([(x, 2), (x+4, 2), (x+2, 5.8), (x-2, 5.8)], "#77868b")
            panel([(x, 2), (x+3.5, 2), (x+1.5, 5), (x-2, 5)], "#0a151c")

    for x in (8.75, width-8.75):
        for y in (8.75, height-8.75):
            for radius, offset, color in [(5, 0, "#202f37"), (4.25, .4, "#66757b"),
                                          (4, 0, "#070f16"), (3, -.25, "#adb7b7"), (2.8, .25, "#586974")]:
                pen.ellipse([pt(x-radius,y+offset-radius), pt(x+radius,y+offset+radius)], color)
            pen.regular_polygon((*pt(x,y), 1.75*scale), 6, fill="#101c24")

    output = Path(__file__).resolve().parents[1] / "assets" / "ui" / "Console.png"
    image.resize(pt(width/2,height/2), Image.Resampling.LANCZOS).save(output, optimize=True)


if __name__ == "__main__":
    console()
