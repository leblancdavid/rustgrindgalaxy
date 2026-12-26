"""Bake the wrapping flow texture and the local impact stamp for armor."""
from PIL import Image
import numpy as np

from SurfaceTextures import OUTPUT, X, Y, cells, fbm, pixels, ramp


def bake():
    # Bend the lattice first so its broad scallops also break into small curls.
    u = X + .053 * fbm(4) + .012 * fbm(11)
    v = Y + .053 * fbm(4) + .012 * fbm(11)
    d, _, _ = cells(6, 6, u, v)
    fine = fbm(23, 23, u, v, 3)
    cloud = .74 - .66 * d + .15 * fbm(9, 9, u, v) + .052 * fine

    # A second, independent flow field gives long ribbons a torn, brushy edge.
    w = Y + .092 * fbm(3, 5) + .017 * fine
    eddies = fbm(6, 9, X, w)
    curl = .49 + .28 * eddies + .17 * np.cos(7 * eddies) + .04 * fine

    # Keep the fractures straighter than the smoke. The bright seams survive
    # minification; flat regions between them carry a per-facet value.
    _, edge, facet = cells(7, 7, X + .009 * fine, Y + .011 * fbm(15))
    crystal = .08 + .46 * facet + .56 * ramp(.12, .015, edge)
    data = pixels(np.stack((cloud, curl, crystal), axis=-1))
    OUTPUT.mkdir(parents=True, exist_ok=True)
    Image.fromarray(data).save(OUTPUT / "EffectFlow.png", optimize=True)

    # One non-repeating stamp in impact space. +X points into the target.
    # Char, fractured paint and scraped metal cool at different rates.
    cloud = fbm(6, 8)
    grit = fbm(34, 47, layers=3)
    u, v = (X-.5)*2, (Y-.5)*2
    rad = np.hypot(u, v*1.18)
    # Pull a few flakes in the direction of travel. Keep a broad carbon
    # deposit around the cut, broken up by small patches of surviving paint.
    drag = fbm(4, 19, X, Y+.043*cloud, 3)
    scar = rad + .18*cloud + .105*grit - .18*drag*ramp(-.6, .57, u)
    edge = 1-ramp(.77, .985, rad)
    char = (1-ramp(.4, .9, scar))*edge
    _, seam, flake = cells(8, 9, X+.019*cloud, Y+.016*grit)
    cracks = ramp(.128, .014, seam)*(.47+.53*flake)
    fissure = cracks*ramp(.94, .37, scar)
    grooves = np.abs(v + .09*np.sin(5*u) + .028*grit)
    cut = ramp(.074, .017, grooves) + .73*ramp(.046, .01, np.abs(grooves-.17))
    bare = np.maximum(cut*ramp(.94, .22, rad), ramp(.52, .9, grit)*char)
    data = pixels(np.stack((char, fissure*edge, bare*edge), axis=-1))
    Image.fromarray(data).save(OUTPUT / "ImpactWear.png", optimize=True)


if __name__ == "__main__":
    bake()
