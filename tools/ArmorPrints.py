"""Bake the local markings for Enamel and Hardware. Requires Pillow."""
from math import cos, sin, tau
from pathlib import Path

from PIL import Image, ImageDraw


# Red: relief shading around 128. Green: ivory paint. Blue: exposed brass.
# Keep the base color out of the sheet so mineral swaps retain every marking.
BASE = (128, 0, 0)
INK = (5, 0, 0)
LIP = (201, 0, 0)
IVORY = (128, 225, 0)
BRASS = (128, 0, 236)
SIZE = 256
S = 4


class Plate:
    def __init__(self):
        self.image = Image.new("RGB", (SIZE*S, SIZE*S), BASE)
        self.draw = ImageDraw.Draw(self.image)

    def line(self, points, width=2, color=INK):
        self.draw.line([(round(x*S), round(y*S)) for x, y in points], color, round(width*S), joint="curve")

    def cut(self, points, width=2):
        self.line([(x, y+width*.75) for x, y in points], width+1, LIP)
        self.line(points, width, (33, 0, 0))

    def fill(self, points, color):
        self.draw.polygon([(round(x*S), round(y*S)) for x, y in points], color)

    def dot(self, x, y, r, color):
        self.draw.ellipse(((x-r)*S, (y-r)*S, (x+r)*S, (y+r)*S), color)

    def rivet(self, x, y, r=5):
        self.dot(x, y+1, r+1, LIP)
        self.dot(x, y, r, INK)
        self.dot(x, y, r*.68, (157, 0, 0))
        self.dot(x, y, r*.34, INK)

    def slot(self, x, y, length, width=7, tilt=0):
        for dy, color in [(2, LIP), (0, INK)]:
            points = [(x-length/2, y+dy-tilt), (x+length/2, y+dy+tilt)]
            self.line(points, width, color)
            for px, py in points:
                self.dot(px, py, width/2, color)


def bake():
    # Row-major PanelPrint order. Top projections face right, side and end
    # projections face up. Leave the outer roll of each panel clear.
    crown, chest, shoulder, vent = (Plate() for _ in range(4))
    raider, fist, engine, pod = (Plate() for _ in range(4))
    bolt, bezel, pack, shell = (Plate() for _ in range(4))
    for sign in (-1, 1):
        def side(x):
            return 128+sign*x

        # A pair of swept vents flanks the uninterrupted racing stripes.
        crown.cut([(36, side(54)), (53, side(71)), (65, side(71)), (70, side(65))])
        crown.rivet(52, side(49), 4)
        crown.cut([(152, side(89)), (152, side(51)), (167, side(36)), (205, side(36))])
        crown.slot(178, side(57), 29, 8, -sign*3)
        crown.slot(174, side(72), 16, 6, -sign*2)
        crown.line([(156, side(27)), (184, side(27))], 5, BRASS)

        # Leave room around the winged parcel at the center of the chest.
        chest.cut([(side(89), 93), (side(69), 60), (side(35), 60), (side(27), 53), (128, 53)])
        chest.rivet(side(59), 74, 4)
        chest.cut([(side(83), 158), (side(71), 181), (side(41), 181), (side(25), 202), (128, 202)], 3)
        chest.line([(side(65), 189), (side(40), 189)], 5, BRASS)
        chest.line([(side(21), 62), (128, 62)], 4, (49, 0, 0))

        # A clipped border around the shoulder joint. The central boss covers
        # the middle of this plate; the small chevrons sit above it.
        shoulder.rivet(side(74), 147, 6)
        shoulder.cut([(side(85), 114), (side(85), 158), (side(55), 188), (side(23), 188)])
        shoulder.line([(side(64), 165), (side(52), 177), (side(29), 177)], 5, BRASS)
        shoulder.fill([(128, 40), (side(50), 60), (side(50), 75), (128, 57)], IVORY)
        shoulder.line([(128, 68), (side(40), 82)], 5, IVORY)
        vent.rivet(side(67), 130, 6)
        vent.cut([(side(80), 102), (side(57), 76), (side(34), 76), (side(27), 84), (128, 84)], 3)
        vent.cut([(side(76), 160), (side(54), 177), (128, 177)], 3)

        # Broken arrow on the raider helmet, repeated on the punching hand.
        raider.fill([(68, side(51)), (128, side(51)), (183, 128), (123, 128)], (47, 0, 0))
        raider.fill([(103, side(46)), (124, side(46)), (174, 128), (153, 128)], IVORY)
        raider.line([(74, side(43)), (121, 128)], 5, BRASS)
        raider.cut([(41, side(34)), (70, side(69)), (138, side(69)), (161, side(88))], 3)
        raider.rivet(81, side(81))
        raider.slot(169, side(55), 22, 8, -sign*6)
        fist.line([(94, side(43)), (136, 128)], 17, IVORY)
        fist.line([(130, side(43)), (172, 128)], 9, BRASS)
        fist.cut([(62, side(41)), (83, side(62)), (143, side(62)), (180, side(23))], 4)
        fist.rivet(81, side(31), 6)

        # Fan covers, pod access doors and the rear panel of the dispatch pack.
        engine.cut([(41, side(40)), (62, side(67)), (187, side(67)), (213, side(41))], 4)
        engine.rivet(74, side(50))
        engine.rivet(181, side(50))
        engine.line([(96, side(80)), (148, side(80)), (160, side(90))], 6, IVORY)
        pod.cut([(side(64), 71), (side(79), 137), (side(61), 196), (side(28), 210), (128, 210)], 4)
        pod.rivet(side(53), 146, 7)
        pod.line([(side(55), 169), (side(45), 187), (128, 187)], 7, IVORY)
        pack.cut([(side(81), 86), (side(81), 170), (side(56), 196), (128, 196)], 3)
        pack.rivet(side(68), 75)
        pack.rivet(side(68), 166)
        pack.line([(side(45), 82), (side(28), 64), (128, 64)], 6, BRASS)

        # Wing cases meet along a dark dorsal seam.
        shell.cut([(43, 128), (78, side(9)), (177, side(9)), (208, 128)], 4)
        for x, y, r in [(68, 48, 11), (113, 78, 14), (166, 57, 8)]:
            shell.dot(x, side(y), r+4, (66, 0, 0))
            shell.dot(x, side(y), r, (128, 105, 0))
            shell.dot(x+1, side(y), r*.55, (76, 0, 0))
    for i in range(3):
        vent.slot(128, 108+i*21, 78-10*i, 10)
        pod.slot(128, 71+i*18, 85-8*i, 9)
    for i in range(5):
        engine.slot(128, 84+i*22, 75 if i in (0, 4) else 109, 12)
    for i in range(4):
        pack.slot(128, 103+i*17, 79, 8)

    # Concentric lathe cuts and a hex socket. The ring and inner cap are
    # separate UV islands on one joint, also used around the sensor glass.
    for r, ink in [(100, LIP), (94, INK), (79, BASE), (65, BRASS), (54, INK), (49, LIP)]:
        bolt.dot(128, 128, r, ink)
    bolt.fill([(128+36*cos(i*tau/6), 128+36*sin(i*tau/6)) for i in range(6)], INK)
    for i in range(12):
        a = i*tau/12
        if i % 3:
            bezel.line([(128+r*cos(a), 128+r*sin(a)) for r in (95, 113)], 6, (56, 0, 0))
        else:
            bezel.rivet(128+103*cos(a), 128+103*sin(a), 9)

    sheet = Image.new("RGB", (4*SIZE, 3*SIZE))
    for i, plate in enumerate((crown, chest, shoulder, vent, raider, fist, engine, pod, bolt, bezel, pack, shell)):
        sheet.paste(plate.image.resize((SIZE, SIZE), Image.Resampling.LANCZOS), (i % 4*SIZE, i // 4*SIZE))
    sheet.save(Path(__file__).resolve().parents[1] / "assets/materials/ArmorPrints.png", optimize=True)


if __name__ == "__main__":
    bake()
