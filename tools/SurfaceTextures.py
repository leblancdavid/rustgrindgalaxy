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


def cells(n, m, x=X, y=Y, source=rng):
    """Distance to each cell's seed and its fracture boundary, plus a mineral id."""
    px, py, mineral = source.uniform(.12, .88, (3, m, n))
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
    # Overlapping scalloped scales. Select the lower lip of two offset rows;
    # the highlight follows the arc, leaving a recessed seam underneath.
    sx, sy = X*6+.03*patina, Y*4+.034*dirt
    scallop = np.minimum(border(sy-.83*border(sx)**2),
                         border(sy+.5-.83*border(sx+.5)**2))
    hollow = ramp(.058, .009, scallop)
    lacquer = ramp(.076, .016, np.abs(scallop-.087))
    scale = paint("182334", "d6efec", .49+.12*dirt+.058*grain+.24*lacquer-.39*hollow)
    add(glaze(scale, "d1a877", ramp(.45, .92, patina)*lacquer),
        .21*lacquer-.38*hollow+.061*fleck, .36+.21*hollow-.15*lacquer+.08*patina, 1.28)

    # Canvas webbing with alternating threads and two lines of topstitching.
    yarn = wave(19*X-17*Y)*wave(19*Y+17*X)
    piping = ramp(.059, .024, border(2*Y))
    thread = ramp(.026, .009, np.abs(border(2*Y)-.092))*ramp(.46, .21, border(13*X))
    fabric = paint("233043", "cebab1", .49+.19*yarn+.12*grain+.08*patina-.29*piping)
    add(glaze(fabric, "e7d7ba", thread), .095*yarn-.17*piping+.21*thread+.06*grain,
        .81+.069*grain-.17*thread, 1.16)

    # Stamped armor panels. Offset the seam so small helmet faces keep a
    # clear central field, with the bare metal concentrated around fasteners.
    u, v = X+.19, Y+.16
    joint = np.minimum(border(u), border(v+.19*ramp(.16, .35, border(u))))
    bevel = ramp(.021, .002, np.abs(joint-.032))
    hole = np.hypot(border(u)-.068, border(v)-.073)
    bolt = ramp(.027, .013, hole)
    cut = np.maximum(ramp(.021, .002, joint), ramp(.042, .027, hole)-.75*bolt)
    chip = ramp(.43, .78, .42*patina+.29*fleck+.31*grain+.22*bevel)
    coat = paint("1a1d2d", "ebd6c2", .59+.072*dirt+.046*grain+.093*brush+.23*bevel-.5*cut)
    add(glaze(coat, "98a2af", chip+bolt+.47*score),
        .11*bevel-.39*cut-.17*chip-.15*score+.039*brush, .43+.14*dirt-.22*chip-.14*bolt, 1.3)

    # Incised stone with tarnished metal diamond inlay.
    u, v = border(2*X+.5), border(2*Y+.5)
    channel = np.minimum(np.abs(u+v-.37), np.abs(np.maximum(u,v)-.46))
    channel = np.minimum(channel, np.abs(np.maximum(u,v)-.13))
    groove = ramp(.052, .022, channel)
    metal = ramp(.026, .008, channel)*(1-ramp(.54, .95, dirt+.4*grain))
    tablet = paint("212132", "c8c1ac", .66+.11*dirt+.08*fleck-.41*groove-.18*pits)
    add(glaze(tablet, "f2bb58", metal), .08*fleck-.31*groove+.24*metal-.17*pits,
        .77+.095*patina-.53*metal, 1.46)

    # A canopy of overlapping sprays. Draw leaves across both boundaries
    # in toroidal coordinates so even the painted rims wrap at the edges.
    # Keep this generator separate from the existing sheets and sky.
    garden = np.random.default_rng(2014)
    canopy = .26+.11*dirt
    for i in range(104):
        x, y = garden.random(2)
        a = garden.uniform(-1.2, 1.2)
        c, s = np.cos(a), np.sin(a)
        dx, dy = (X-x+.5) % 1-.5, (Y-y+.5) % 1-.5
        width = garden.uniform(.037, .083)
        u, v = (dx*c-dy*s)/width, (dy*c+dx*s)/(width*1.74)
        u += .16*v*v
        d = np.abs(u)+v*v+.065*fleck
        vein = ramp(.125, .02, np.abs(u))*ramp(.9, .31, np.abs(v))
        rim = ramp(.71, .91, d)*ramp(1., .9, d)*ramp(.6, -.42, v)
        face = garden.uniform(.4, .68)-.15*v-.095*u+.16*vein+.24*rim
        canopy += (face-canopy)*ramp(1.04, .94, d)
    add(paint("102736", "e1ed9a", canopy+.048*grain), canopy*.66+.037*grain,
        .81-.28*canopy+.06*dirt, 1.17)

    # Lichen rosettes with pale scalloped margins in spreading patches.
    radius, edge, mineral = cells(13, 13, wx+.021*patina, wy+.016*fleck, source=garden)
    growth = radius-.16*dirt-.058*grain+.11*mineral
    mat = ramp(.49, .35, growth)
    rim = ramp(.072, .016, np.abs(growth-.39))*ramp(.03, .18, edge)
    lichen = paint("152634", "95af50", .22+.56*mat+.16*mineral+.08*grain)
    add(glaze(lichen, "f6d780", rim*.81), .27*mat+.16*rim-.12*radius+.05*grain,
        .87-.16*rim+.05*fleck, 1.35)

    # Exposed heartwood. The grain splits around two knots and rejoins
    # on the other side. X follows a timber's length.
    flow = Y+.018*dirt+.031*wave(X)
    eye = 0.
    for x, y in ((.23, .72), (.71, .23)):
        dy = (Y-y+.5) % 1-.5
        d = np.hypot(1.28*border(X-x), dy)
        flow += .133*ramp(.31, .08, d)*np.tanh(13*dy)
        eye += ramp(.095, .031, d)+.54*ramp(.012, .003, np.abs(d-.108))
    lines = .27*wave(5*flow)+.19*wave(11*flow)+.12*wave(23*flow+.15*patina)
    grain_cut = ramp(.13, .02, border(11*flow+.21*patina))
    timber = paint("451c25", "ffdf90", .64+lines*.68-.22*grain_cut-.52*eye+.08*brush)
    add(timber, .4*lines-.16*grain_cut-.28*eye+.055*brush, .71+.18*grain_cut+.05*grain, 1.4)

    # Opposing bundles of fibres twist over and under at each crossing.
    u, v = 3*X+2*Y, 3*X-2*Y
    pick = (np.floor(u)+np.floor(v)) % 2 == 0
    cable = np.where(pick, u, v)
    ridge = ramp(0., .39, border(cable))
    fiber = wave(7*cable+.24*patina)
    add(paint("2e2732", "f5dfab", .31+.42*ridge+.11*fiber+.07*dirt+.04*grain),
        .43*ridge+.063*fiber+.03*grain, .86-.18*ridge+.05*dirt, 1.45)

    # Creature finishes. Separate seeds keep changes here out of the sky map.
    shells = np.random.default_rng(427)
    # Lacquered wing cases, pierced with rows of pinprick pits.
    arc = X+.072*wave(Y)+.009*dirt
    seam = ramp(.041, .009, border(2*arc))
    stripe = ramp(.022, .006, border(2*arc-.073))
    rib = wave(11*arc)
    pit = ramp(.23, .11, np.hypot(border(11*arc+.5)*1.42, border(8*Y+.12*rib)))
    case = paint("262043", "cad8cc", .59+.065*rib+.046*grain-.51*seam-.38*pit)
    add(glaze(case, "d8deb7", stripe*.78), .055*rib-.23*seam-.18*pit+.08*stripe,
        .22+.28*seam+.11*pit+.05*brush, 1.12)

    # Long cells between the forked veins in translucent wings and petals.
    radius, edge, tone = cells(6, 3, X+.11*wave(Y)+.014*dirt, Y+.04*wave(2*X), source=shells)
    vein = ramp(.117, .019, edge)
    glint = ramp(.025, .003, np.abs(edge-.128))
    film = paint("30213f", "ffe7cb", .4+.39*tone-.27*vein+.14*glint+.055*grain)
    add(film, .17*vein-.18*radius+.032*grain, .46-.16*glint+.06*patina, 1.32)

    # A mix of small, raised speckles and large, cream-ringed spots.
    radius, _, size = cells(5, 5, X+.01*dirt, Y+.016*patina, source=shells)
    d = radius-.29*size-.044*fleck
    spot = ramp(.039, -.017, d)
    rim = ramp(.035, .003, np.abs(d+.008))
    cap = paint("352136", "eca891", .46+.16*dirt+.054*grain-.19*ramp(.14, .05, d))
    add(glaze(cap, "fff6bd", .72*spot+.33*rim), .18*spot+.06*rim+.04*grain,
        .69-.35*spot+.04*fleck, 1.35)

    # Opalescent layers follow the flow lines in the reef machines.
    flow = Y+.061*wave(2*X-Y)+.023*dirt
    band = wave(4*flow)
    pearl = ramp(.109, .013, border(4*flow+.029*fleck))
    shell = paint("4c4366", "8cbebf", .49+.27*band+.11*wave(10*flow)+.072*grain)
    add(glaze(shell, "fce3bb", pearl*.84), .09*band+.12*pearl+.023*grain,
        .29+.085*band-.073*pearl, 1.34)

    assert len(colors) == len(relief) == 28
    for name, tiles in (("Surfaces", colors), ("Relief", relief)):
        sheet = np.vstack([np.hstack(tiles[i:i+4]) for i in range(0, len(tiles), 4)])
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
