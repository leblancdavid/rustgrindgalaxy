"""Bake the seamless wildlife materials with NumPy and Pillow."""
import numpy as np
from PIL import Image

from SurfaceTextures import OUTPUT, SIZE, X, Y, border, cells, fbm, noise, pixels, ramp, wave


def coat(long):
    """Overlapping curved locks, each splitting into finer pointed hairs."""
    rng = np.random.default_rng(214 if long else 913)
    fur = np.zeros_like(X)
    # Paint across both edges so a lock can wrap around a tail or flank.
    for _ in range(150 if long else 260):
        x, y = rng.integers(SIZE, size=2)
        length = rng.uniform(.22, .46) if long else rng.uniform(.11, .27)
        width = rng.uniform(.018, .045)
        fall = rng.uniform(-.04, .04) if long else rng.uniform(.015, .105)
        bend = rng.uniform(-.037, .037)
        u = np.arange(round(length*SIZE))
        v = np.arange(-round(.13*SIZE), round(.19*SIZE))
        rect = np.ix_((y+v) % SIZE, (x+u) % SIZE)
        t = u/(SIZE*length)
        across = (v[:, None]/SIZE-fall*t-bend*4*t*(1-t))/width
        # Soft root, raised middle and a thin, lighter tip.
        strand = wave(across*3.1+.31*t)
        d = np.abs(across)/(.11+(1-t)**.74)
        fade = ramp(0, .34, t)*ramp(1.23, .45, d+.11*strand)
        light = rng.uniform(-.32, .31)+.46*t-.25-.36*across+.18*strand
        fur[rect] += (light-fur[rect])*fade
    flow = Y+.026*wave(X+.13*wave(2*Y))+.009*noise(3, 6)
    nap = noise(6 if long else 12, 113, X, flow)
    return fur+.21*nap+.18*noise(4, 13, X, flow)


def bake():
    # Row-major order matches AnimalSurface. RG = signed relief, B = value
    # around the animal's own color, A = roughness. No transparency.
    tiles = []

    def add(tone, height, roughness, depth):
        slopes = [(np.roll(height, 1, axis)-np.roll(height, -1, axis))*depth for axis in (1, 0)]
        norm = np.sqrt(1+slopes[0]**2+slopes[1]**2)
        tiles.append(pixels(np.stack((.5+.5*slopes[0]/norm, .5+.5*slopes[1]/norm,
                                      .5+tone-tone.mean(), np.clip(roughness, .19, .97)), axis=-1)))

    grain = noise(136)
    cloud = fbm(4)
    fleck = noise(47)
    for long in (False, True):
        hairs = coat(long)
        add(.93*hairs+.058*grain, hairs, .83-.24*hairs, 1.55)

    # Staggered rows of overlapping feathers. The shaft ends just inside
    # the rounded tip, with paired vanes sweeping down on either side.
    x, y = 5*X+.105*cloud, 4*Y+.067*cloud
    row = np.floor(y)
    u = border(x+.5*row)
    row += (y-row > 1.-2.45*u*u)
    u = border(x+.5*row)
    v = y-row
    tip = v+2.45*u*u
    shaft = ramp(.046, .006, u)*ramp(.93, .35, v)
    barb = wave(10*(v-.91*u+.012*cloud))
    fringe = ramp(.71, .94, tip)
    edge = ramp(.92, 1., tip)
    feather = .32*tip+.2*fringe+.19*shaft+.065*barb-.52*edge
    add(feather+.061*cloud, feather-.34*u, .72-.21*feather, 1.16)

    # Compare both offset rows along the shared edge of each hexagon.
    def plates(count):
        u = border(count*(X+.012*cloud))
        v = border(count*.5*(Y+.011*cloud))*2
        diagonal = .5*u+.75*v
        return np.minimum(np.maximum(u, diagonal), np.maximum(.5-u, 1-diagonal))

    d = plates(12)
    scale = .35-.74*d+.19*ramp(.12, .02, np.abs(d-.32))-.29*ramp(.414, .5, d)
    add(scale+.14*cloud+.065*grain, scale+.077*fleck, .5-.34*scale, 1.21)

    # Much larger shell plates with concentric growth rings.
    d = plates(4)
    ridge = wave(8*d+.12*cloud)*ramp(.025, .19, d)
    lip = ramp(.087, .01, np.abs(d-.41))
    plate = .13*ridge+.29*lip-.46*ramp(.443, .49, d)-.36*d
    add(plate+.10*cloud, plate, .48-.28*plate+.05*grain, 1.35)

    # Granulated crab shells and beetle cases, then softer wet skin.
    radius, _, seed = cells(24, 22)
    pearl = ramp(.33, .12, radius)*ramp(.31, .73, seed)
    shell = .36*pearl+.19*cloud+.13*fleck+.09*grain
    add(shell, shell, .4-.28*shell, 1.57)
    radius, _, seed = cells(11, 10, X+.028*cloud, Y+.012*fleck)
    spot = ramp(.23, .09, radius)*ramp(.23, .81, seed)
    skin = .35*spot+.22*cloud+.081*fleck+.039*grain
    add(skin, .18*spot+.065*fleck+.031*grain, .33-.23*skin, 1.2)

    # Veins in the flight membrane, with a narrow highlight on the lip.
    _, edge, panel = cells(6, 11, X+.03*cloud, Y+.08*wave(X))
    vein = ramp(.102, .016, edge)
    glint = ramp(.076, .008, np.abs(edge-.129))
    silk = .17*glint-.39*vein+.21*panel+.05*wave(61*Y+.23*cloud)
    add(silk+.065*grain, .33*vein+.067*glint, .4-.17*panel+.34*vein, 1.55)

    sheet = np.vstack((np.hstack(tiles[:4]), np.hstack(tiles[4:])))
    Image.fromarray(sheet).save(OUTPUT / "Wildlife.png", optimize=True)


if __name__ == "__main__":
    bake()
