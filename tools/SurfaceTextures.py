"""Bake the 3D game's original seamless materials. Requires NumPy and Pillow."""
from pathlib import Path

import numpy as np
from PIL import Image


OUTPUT = Path(__file__).resolve().parents[1] / "assets" / "materials"
SIZE = 256
Y, X = np.indices((SIZE, SIZE), dtype=np.float32) / SIZE
TAU = np.pi * 2
rng = np.random.default_rng(731)


def ramp(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t*t*(3-2*t)


def noise(nx, ny=None, x=X, y=Y):
    """A periodic lattice, including when the sample coordinates are warped."""
    ny = ny or nx
    grid = rng.uniform(-1, 1, (ny, nx)).astype("f")
    u, v = x*nx, y*ny
    i, j = np.floor(u).astype(int), np.floor(v).astype(int)
    a, b = ramp(0, 1, u-i), ramp(0, 1, v-j)
    lo = grid[j % ny, i % nx]*(1-a) + grid[j % ny, (i+1) % nx]*a
    hi = grid[(j+1) % ny, i % nx]*(1-a) + grid[(j+1) % ny, (i+1) % nx]*a
    return lo*(1-b)+hi*b


def fbm(nx, ny=None, x=X, y=Y, layers=5):
    return sum(noise(nx << k, (ny or nx) << k, x, y) * .54**k for k in range(layers))


def cells(n, m, x=X, y=Y):
    """Distance to each cell's seed and its fracture boundary, plus a mineral id."""
    px, py, mineral = rng.uniform(.12, .88, (3, m, n))
    u, v = x*n, y*m
    i, j = np.floor(u).astype(int), np.floor(v).astype(int)
    d1 = d2 = np.full_like(x, 99.)
    value = 0.
    for dy in (-1, 0, 1):
        for dx in (-1, 0, 1):
            lookup = ((j+dy) % m, (i+dx) % n)
            d = (i+dx+px[lookup]-u)**2 + (j+dy+py[lookup]-v)**2
            value = np.where(d < d1, mineral[lookup], value)
            d2 = np.minimum(d2, np.maximum(d, d1))
            d1 = np.minimum(d1, d)
    return np.sqrt(d1), np.sqrt(d2)-np.sqrt(d1), value


def color(hexcode):
    return np.array(list(bytes.fromhex(hexcode)), dtype="f") / 255


def paint(dark, light, t):
    return color(dark) + (color(light)-color(dark))*np.clip(t, 0, 1)[..., None]


def glaze(base, ink, alpha):
    return base + (color(ink)-base)*np.clip(alpha, 0, 1)[..., None]


def pixels(data):
    return np.rint(np.clip(data, 0, 1)*255).astype("uint8")


def wave(x):
    return np.cos(TAU*x)


def border(x):
    return np.abs((x+.5) % 1-.5)


def bake():
    # Row order matches FinishMap. Godot splits sheets into wrapping layers.
    colors, relief = [], []
    grain = noise(163)
    dirt = fbm(7)
    patina = fbm(4, 9)
    fleck = noise(81, 53)
    scratches = noise(5, 200, X, Y+.035*wave(X))*.65 + noise(17, 157)*.35

    def add(pigment, height, roughness, depth):
        slopes = [(np.roll(height, 1, axis)-np.roll(height, -1, axis))*depth
                  for axis in (1, 0)]
        norm = np.sqrt(1+slopes[0]**2+slopes[1]**2)
        colors.append(pixels(pigment))
        relief.append(pixels(np.stack((.5+.5*slopes[0]/norm, .5+.5*slopes[1]/norm,
                                        np.clip(roughness, .12, .98)), axis=-1)))

    # Brushed alloy, painted armor, access panels and perforated deck.
    brush = .58*noise(7, 211)+.25*noise(28, 118)+.17*grain
    score = ramp(.38, .67, scratches)*ramp(-.1, .42, patina)
    add(paint("36455c", "efeee3", .51+.33*brush+.10*dirt+.28*score),
        brush*.14-score*.25, .43+.16*brush-.25*score, .95)
    chips = ramp(.79, 1.05, .55*patina+.48*grain+.66*fleck)
    coat = paint("453641", "e3b9a1", .62+.085*grain+.12*dirt+.23*score)
    add(glaze(coat, "434754", chips), .035*grain-.34*chips-score*.14, .46+.12*dirt-.21*chips, 1.1)
    u, v = X*2, Y*3
    dx, dy = border(u), border(v)
    seam = np.minimum(np.minimum(dx, dy*.67), (dx+dy*.67-.056)*.71)
    plate = ramp(.004, .034, seam)
    lip = ramp(.009, .026, seam)*ramp(.053, .03, seam)
    bolt = np.hypot(dx-.086, (dy-.12)*.67)
    screw = ramp(.029, .016, bolt)
    vent = ramp(.14, .17, dx)*ramp(.32, .34, dy)*ramp(.18, .125, border(u*11))
    vent *= (np.floor(u)+np.floor(v)) % 2
    value = .1+.48*plate+.18*lip+.08*patina+.05*brush-.36*vent-.42*screw
    panel = paint("121925", "becfda", value)
    panel = glaze(panel, "d79d55", ramp(.1, .085, dy)*ramp(.26, .29, dx)*plate*.7)
    add(panel, plate-.52*vent-.46*screw+lip*.14, .73-.24*plate+.08*dirt, 1.4)
    slot = np.hypot(np.maximum(border(6*X+.5*np.floor(12*Y))-.24, 0), (12*Y % 1-.5)*.5)
    cut = ramp(.12, .18, slot)
    rim = ramp(.12, .17, slot)*ramp(.22, .18, slot)
    add(paint("0a111e", "cfdbe0", .04+.57*cut+.22*rim+.08*grain+.09*dirt),
        cut+rim*.18, .85-.27*cut+.1*dirt, 1.35)

    # Burnished rail, carbon weave, oxidized copper and basalt.
    groove = ramp(.44, .5, border(4*Y))
    add(paint("3b3845", "f9e2b3", .62+.12*wave(3*Y)+.28*brush-.45*groove+.18*score),
        .08*brush-.53*groove, .31+.14*brush+.29*groove, 1.2)
    u, v = 11*(X+Y), 11*(X-Y)
    weave = np.where((np.floor(u)+np.floor(v)) % 2 == 0, wave(u), wave(v))
    add(paint("141926", "79869a", .43+.29*weave+.11*grain), weave*.25, .53-.1*weave, .74)
    rust = ramp(-.32, .28, patina+.28*grain)
    oxide = paint("452e2a", "c47c47", .45+.38*dirt+.17*fleck)
    add(glaze(oxide, "5a9f92", rust*.87), .36*rust+.11*grain+.13*fleck, .7+.15*patina, 1.2)
    wx, wy = X+.024*fbm(6), Y+.019*fbm(8)
    radius, edge, mineral = cells(6, 9, wx, wy)
    slab = ramp(.002, .14, edge)
    add(paint("19182b", "abbbce", .22+.38*mineral+.23*slab-.16*radius+.091*dirt+.055*grain),
        .43*slab-.33*radius+.1*dirt+.04*grain, .75+.12*dirt, 1.6)

    # Sandstone beds, dressed stone, fractured ice and moss.
    bed = Y+.041*fbm(2, 3)+.016*wave(X)+.009*noise(10, 8)
    strata = .31*wave(7*bed)+.17*wave(15*bed)+.1*wave(35*bed)
    chalk = ramp(.82, .99, wave(12*bed+.13*dirt))
    add(paint("712d2e", "ffd99a", .47+.58*strata+.09*dirt+.085*grain+.27*chalk),
        strata*.41+.16*chalk+.062*grain, .77-.08*strata+.05*grain, 1.25)
    pits = ramp(.46, .87, noise(102)+.27*dirt)
    cracks = ramp(.028, .003, edge)*ramp(.04, .6, patina)
    add(paint("42383d", "e1c9a0", .6+.12*dirt+.11*grain-.26*pits-.44*cracks),
        .16*dirt+.06*grain-.32*pits-.45*cracks, .72+.09*grain+.15*pits, 1.1)
    radius, edge, mineral = cells(4, 5, X+.007*patina, Y+.004*dirt)
    frost = ramp(.035, .002, edge)
    ice = paint("175382", "a2dff3", .16+.58*mineral+.26*dirt+.23*radius)
    add(glaze(ice, "f5ffff", frost+.4*ramp(.68, .86, fleck)),
        .24*mineral-.3*frost+.04*dirt, .25+.28*frost+.07*grain, 1.1)
    tufts = ramp(-.28, .41, dirt+.23*grain+.27*fleck)
    moss = paint("182d2c", "90be56", .15+.61*tufts+.22*fleck+.09*grain)
    add(glaze(moss, "d4cf63", ramp(.68, .98, patina+.36*grain)*.56),
        .37*tufts+.13*fleck+.09*grain, .73+.12*tufts+.08*fleck, 1.05)

    # Porous reef, leaf veins, bark and crystal facets.
    radius, edge, mineral = cells(17, 15, wx, wy)
    coral = ramp(.39, .17, radius)
    pore = ramp(.23, .11, radius)
    reef = paint("0b3348", "73d6bd", .46+.16*dirt+.14*grain+.31*coral-.32*pore)
    add(glaze(reef, "ed8e74", (coral-pore)*ramp(.5,.75,mineral)),
        .24*coral-.48*pore+.13*dirt+.08*grain, .62+.16*pore+.1*grain, 1.12)
    stem = border(X)
    veins = border(10*(Y+.42*stem+.014*wave(2*X)+.005*dirt))
    vein = ramp(.095, .002, veins)*.62+ramp(.024, .003, stem)
    add(paint("113b38", "acce57", .3+.29*vein+.2*stem+.13*patina+.075*grain),
        .12*vein+.026*grain, .44+.11*dirt, 1.5)
    bark = X+.023*fbm(4, 2)+.004*noise(47, 9)
    furrow = ramp(.11, .01, border(11*bark))
    fibers = noise(59, 6, bark, Y)
    add(paint("201c2b", "b17947", .49+.12*patina+.18*fibers+.09*fleck-.35*furrow),
        -.48*furrow+.17*fibers+.06*grain, .81+.12*furrow+.06*grain, 1.25)
    radius, edge, mineral = cells(7, 4, X+Y, Y)
    glint = ramp(.043, .001, edge)
    add(paint("301d67", "e9d9ff", .09+.59*mineral+.21*radius+.38*glint+.06*dirt),
        mineral*.45-radius*.42-.12*glint, .23+.16*mineral, 1.6)
    assert len(colors) == len(relief) == 16
    for name, tiles in (("Surfaces", colors), ("Relief", relief)):
        sheet = np.vstack([np.hstack(tiles[i:i+4]) for i in range(0, 16, 4)])
        Image.fromarray(sheet).save(OUTPUT / f"{name}.png", optimize=True)


def nebula():
    # Horizontally continuous sky, sampled behind the planets and through ship windows.
    y, x = np.indices((512, 1536), dtype="f")
    y /= 512
    x /= 1536
    u = x+.042*fbm(5, 3, x, y)
    v = y+.081*fbm(6, 4, x, y)+.13*wave(x)
    dust = fbm(6, 4, u, v, 7)
    fine = fbm(22, 14, u, v)
    band = np.exp(-17*(v-.46)**2)
    cloud = np.clip((.66+.39*dust+.19*fine)*band, 0, 1)
    light = ramp(.4, .98, cloud+.08*fine)
    gas = paint("070921", "395697", cloud)
    gas = glaze(gas, "af518c", ramp(-.6,.8,noise(6,4,u,v))*cloud)
    filament = ramp(.17, .01, np.abs(dust+.21*fine)) * band
    gas = glaze(gas, "f6c6b5", .65*light+.23*filament)
    gas *= (1-.52*band*ramp(.38, .96, fine-.48*dust))[..., None]
    stars = rng.random(x.shape)
    gas += (ramp(.994,1.,stars)**2*.69)[..., None]
    Image.fromarray(pixels(gas)).save(OUTPUT / "Nebula.png", optimize=True)


if __name__ == "__main__":
    OUTPUT.mkdir(parents=True, exist_ok=True)
    bake()
    nebula()
