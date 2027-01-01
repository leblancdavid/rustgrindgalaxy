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


def equipment(chest):
    # Leave room above the number for the larger shoulder fittings.
    unit, parcel, circuit, socket = (Plate() for _ in range(4))
    badge = [(64, 93), (185, 93), (205, 113), (205, 155),
             (185, 175), (69, 175), (51, 157), (51, 106)]
    unit.cut(badge+[badge[0]], 5)
    unit.fill(badge, (22, 0, 0))
    for x in (86, 137):
        unit.line([(x, 119), (x+9, 110), (x+29, 110), (x+35, 116),
                   (x+35, 147), (x+26, 156), (x+8 if x == 86 else x, 156)], 11, IVORY)
    unit.line([(97, 156), (94, 156), (86, 148), (86, 117)], 11, IVORY)
    unit.line([(137, 116), (137, 132), (169, 132)], 11, IVORY)
    unit.line([(62, 143), (72, 112)], 7, BRASS)
    unit.line([(184, 156), (194, 124)], 7, BRASS)
    number = unit.image.crop((42*S, 88*S, 214*S, 184*S))
    unit.image.paste(BASE, (0, 0, SIZE*S, SIZE*S))
    unit.image.paste(number.resize((156*S, 87*S), Image.Resampling.LANCZOS), (50*S, 111*S))

    # Press the familiar winged parcel into a darker, inset enamel field.
    parcel.image.paste(chest.image)
    crest = [(32, 100), (82, 83), (103, 83), (128, 62), (153, 83), (174, 83),
             (224, 100), (202, 163), (162, 163), (128, 194), (94, 163), (54, 163)]
    parcel.cut(crest+[crest[0]], 5)
    parcel.fill(crest, (34, 0, 0))
    for sign in (-1, 1):
        def wing(points, color):
            parcel.fill([(128+sign*x, y) for x, y in points], color)
        wing([(25, 109), (37, 95), (85, 104), (79, 119), (34, 119)], IVORY)
        wing([(36, 128), (75, 128), (67, 144), (27, 144)], IVORY)
        wing([(0, 77), (25, 125), (0, 176)], (128, 250 if sign == 1 else 210, 0))
        wing([(64, 150), (61, 156), (35, 156), (32, 150)], BRASS)
        wing([(0, 117), (18, 125), (0, 160)], (128, 42, 238))
    parcel.line([(128, 119), (128, 152)], 3, (128, 130, 48))

    # Copper traces follow the corners of the chip carrier. Keep the middle
    # clear for either the removable die or the three individual sockets.
    for sx in (-1, 1):
        for sy in (-1, 1):
            def trace(points):
                return [(128+x*sx, 128+y*sy) for x, y in points]
            circuit.cut(trace([(14, 86), (62, 86), (79, 104), (96, 104)]), 4)
            circuit.rivet(*trace([(98, 81)])[0], 8)
            for i in range(3):
                end = (77+i*14, 36-i*13)
                wire = trace([(28, 56+i*10), (56+i*9, 56+i*10), (end[0], 37+i*5), end])
                circuit.line(wire, 6, INK)
                circuit.line(wire, 3, BRASS)
                circuit.dot(*wire[-1], 5, BRASS)
                circuit.dot(*wire[-1], 2, INK)
            socket.cut(trace([(0, 104), (59, 104), (94, 87), (94, 0)]), 6)
            for x in (17, 51):
                socket.line(trace([(x, 72), (x, 93)]), 16, BRASS)
            socket.line(trace([(78, 26), (78, 63)]), 9, LIP)
    for i in range(4):
        socket.slot(128, 91+i*24, 90, 12)
    return unit, parcel, circuit, socket


def guardians():
    # The same die stamps a breakaway drive cover and its medal on the Bridge.
    # Leave a wide band of faction paint around a dark, inset enamel field.
    keeper, fang, spore, sun, hollow, crown, gills, gauge = (Plate() for _ in range(8))
    for plate in (keeper, fang, spore, sun, hollow, crown):
        for r, ink in [(88, LIP), (84, INK), (79, BASE), (73, BRASS), (67, (13, 0, 0))]:
            plate.dot(128, 128, r, ink)
        for s in (-1, 1):
            plate.rivet(128+s*95, 128, 7)
            plate.line([(128, 31), (128+s*42, 40)], 8, IVORY)
            plate.cut([(128+s*82, 164), (128+s*55, 196), (128+s*22, 217)], 4)
            plate.line([(128+s*15, 220), (128+s*4, 220)], 6, BRASS)

    # Striped ram, paired cutting teeth, budding vent, solar coil, eclipse,
    # and the three high points of the diadem. Keep the gaps wide at 32 px.
    keeper.fill([(112, 80), (144, 80), (144, 106), (112, 106)], BRASS)
    keeper.fill([(92, 109), (164, 109), (176, 142), (80, 142)], IVORY)
    for x in (108, 136):
        keeper.line([(x, 109), (x-12, 142)], 9, INK)
    keeper.line([(94, 158), (162, 158)], 12, BRASS)
    for s in (-1, 1):
        fang.fill([(128+s*x, y) for x, y in [(6, 98), (47, 85), (39, 133), (8, 176), (21, 124)]], IVORY)
        spore.fill([(128+s*x, y) for x, y in [(7, 157), (14, 128), (49, 113), (38, 144)]], IVORY)
        crown.fill([(128, 84), (128+s*21, 123), (128+s*49, 100), (128+s*35, 151), (128, 151)], IVORY)
    fang.fill([(128, 88), (141, 110), (128, 133), (115, 110)], BRASS)
    spore.line([(128, 107), (128, 174)], 13, BRASS)
    spore.dot(128, 104, 19, IVORY)
    crown.line([(96, 162), (160, 162)], 9, BRASS)
    crown.fill([(128, 114), (139, 131), (128, 146), (117, 131)], INK)
    for i in range(8):
        a = i*tau/8
        sun.line([(128+r*cos(a), 128+r*sin(a)) for r in (34, 55)], 13, IVORY)
    sun.dot(128, 128, 25, BRASS)
    sun.dot(128, 128, 12, INK)
    hollow.dot(125, 128, 46, IVORY)
    hollow.dot(144, 114, 39, (13, 0, 0))
    hollow.fill([(151, 89), (160, 111), (181, 121), (160, 128),
                 (151, 151), (142, 128), (121, 121), (142, 111)], BRASS)

    # The cap's ribs radiate from the stem. The spots remain legible above
    # the two covers even with the machine banked toward the player.
    for s in (-1, 1):
        for x, y, r in [(18, 72, 12), (46, 91, 9), (61, 68, 5), (80, 116, 10), (11, 108, 5)]:
            gills.dot(128+s*x, y, r+4, (57, 0, 0))
            gills.dot(128+s*x, y, r, (128, 180, 12))
        for j in range(6):
            x = 14+18*j
            gills.cut([(128+s*x, 136-j%2*12), (128+s*x*.7, 170), (128+s*x*.44, 208)], 6)
            gills.line([(128+s*x, 136-j%2*12), (128+s*x*.7, 170)], 3, BRASS)

    # A separate pointer in Hardware.gdshader follows the pressure stroke.
    for r, ink in [(125, INK), (120, BRASS), (114, (45, 0, 0)), (106, IVORY)]:
        gauge.dot(128, 128, r, ink)
    for i in range(17):
        a = tau*(.375+i*.75/16)
        gauge.line([(128+r*cos(a), 128+r*sin(a)) for r in (68 if i%4 == 0 else 83, 101)],
                   9 if i%4 == 0 else 5, INK if i < 13 else BRASS)
    gauge.line([(109, 189), (147, 189)], 8, INK)
    gauge.line([(116, 202), (140, 202)], 4, BRASS)
    return keeper, fang, spore, sun, hollow, crown, gills, gauge


def patrols():
    moth, ray, petal, bell, carapace, sleeve, turbine, sunstone = (Plate() for _ in range(8))

    # The two wings share one print, root at the bottom. A dark scalloped
    # border and a single large eyespot survive the downsample on swarms.
    moth.fill([(0, 160), (38, 142), (57, 86), (106, 59), (168, 69), (213, 110),
               (234, 163), (256, 178), (256, 0), (0, 0)], (14, 0, 0))
    for x, y, r in [(37, 104, 6), (56, 69, 9), (85, 41, 11), (123, 33, 8),
                    (158, 41, 7), (188, 61, 8), (215, 89, 6)]:
        moth.dot(x, y, r, IVORY)
    for x, y in [(43, 133), (64, 92), (117, 65), (174, 73), (212, 106), (226, 155)]:
        moth.cut([(130, 232), (x*.74+40, y*.65+65), (x, y)], 4)
    for r, c in [(39, INK), (34, BRASS), (28, IVORY), (22, INK), (13, (73, 0, 0))]:
        moth.dot(108, 104, r, c)
    moth.dot(101, 97, 7, IVORY)

    # Nacre striations sweep out from the leading edge of the fin.
    for i in range(3):
        x, y = 75+i*32, 68+i*34
        ray.fill([(x, y), (x+20, y+57), (x+6, y+106), (x+3, y+55)], (40, 0, 0))
        ray.line([(x+5, y+9), (x+22, y+54)], 5, (128, 145, 0))
    for x, y, r in [(100, 64, 9), (136, 88, 7), (166, 116, 10), (195, 151, 6)]:
        ray.dot(x, y, r+4, (63, 0, 0))
        ray.dot(x, y, r, IVORY)

    for s in (-1, 1):
        def flank(points):
            return [(128+s*x, y) for x, y in points]
        petal.fill(flank([(4, 208), (62, 97), (49, 69), (79, 93), (77, 125)]), (49, 0, 0))
        petal.line(flank([(6, 181), (48, 117), (51, 95)]), 5, BRASS)
        petal.fill(flank([(0, 207), (9, 127), (0, 64)]), IVORY)
        for j in range(3):
            x = 19+j*34
            arc = flank([(x*.28, 17+j*10), (x*.77, 65+j*8), (x, 118), (x*.91, 175)])
            bell.cut(arc, 6)
            bell.line([(u+s*5, v) for u, v in arc], 4, (128, 128, 0))
            bell.dot(*arc[-1], 12, (19, 0, 0))
            bell.dot(*arc[-1], 7, IVORY)

        # A fluted jacket around the guns and the carrier's drop tubes.
        sleeve.cut(flank([(87, 40), (71, 54), (30, 54), (19, 43), (0, 43)]), 6)
        sleeve.line(flank([(98, 197), (0, 197)]), 24, INK)
        sleeve.line(flank([(97, 197), (0, 197)]), 11, BRASS)
        sleeve.rivet(128+s*74, 153, 8)
        for x in (22, 53):
            sleeve.line(flank([(x, 80), (x, 146)]), 17, INK)
            sleeve.line(flank([(x-6, 87), (x-6, 130)]), 4, LIP)

        # Carved lintel on the mask and the two faces of the idol.
        sunstone.cut(flank([(113, 93), (85, 45), (35, 45), (0, 12)]), 8)
        sunstone.fill(flank([(0, 34), (70, 125), (0, 221)]), INK)
        sunstone.line(flank([(0, 52), (54, 125), (0, 202)]), 12, BRASS)
        sunstone.fill(flank([(0, 85), (28, 125), (0, 168)]), IVORY)
        sunstone.line(flank([(65, 78), (93, 124), (72, 154), (72, 185)]), 13, BRASS)

    carapace.cut([(26, 140), (51, 97), (95, 70), (139, 66), (174, 75), (214, 113)], 6)
    for x, y, r in [(56, 126, 13), (95, 103, 19), (140, 97, 12), (175, 108, 8)]:
        carapace.dot(x, y, r+5, (17, 0, 0))
        carapace.dot(x, y, r, (128, 179, 0))
        carapace.dot(x+3, y+3, r*.61, (53, 0, 0))
    for r, c in [(111, INK), (105, LIP), (99, BASE), (91, BRASS), (84, INK)]:
        turbine.dot(128, 128, r, c)
    for i in range(12):
        a = i*tau/12
        turbine.fill([(128+r*cos(a+t), 128+r*sin(a+t)) for r, t in
                      [(22, 0), (81, .26), (79, .53), (61, .55), (24, .34)]], LIP)
    for r, c in [(31, INK), (25, BRASS), (16, BASE), (9, INK)]:
        turbine.dot(128, 128, r, c)
    return moth, ray, petal, bell, carapace, sleeve, turbine, sunstone


def bake():
    # Row-major PanelPrint order. Top projections face right, side and end
    # projections face up. Leave the outer roll of each panel clear.
    crown, chest, shoulder, vent = (Plate() for _ in range(4))
    raider, fist, engine, pod = (Plate() for _ in range(4))
    bolt, bezel, pack, shell = (Plate() for _ in range(4))
    cheek, fairing, drive, stitch = (Plate() for _ in range(4))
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
        crown.cut([(74, side(88)), (135, side(88)), (144, side(79))], 3)

        # Leave room around the winged parcel at the center of the chest.
        chest.cut([(side(89), 93), (side(69), 60), (side(35), 60), (side(27), 53), (128, 53)])
        chest.rivet(side(59), 74, 4)
        chest.cut([(side(83), 158), (side(71), 181), (side(41), 181), (side(25), 202), (128, 202)], 3)
        chest.line([(side(65), 189), (side(40), 189)], 5, BRASS)
        chest.line([(side(21), 62), (128, 62)], 4, (49, 0, 0))
        chest.cut([(side(85), 106), (side(77), 114), (side(77), 141)], 4)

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
        shell.cut([(46, side(25)), (78, side(66)), (153, side(89)), (193, side(75))], 3)
        for x, y, r in [(68, 48, 11), (113, 78, 14), (166, 57, 8)]:
            shell.dot(x, side(y), r+4, (66, 0, 0))
            shell.dot(x, side(y), r, (128, 105, 0))
            shell.dot(x+1, side(y), r*.55, (76, 0, 0))

        # Long flanks of a patrol hull. Recess the service port away from
        # the optics and leave a broad, painted land between the returns.
        fairing.cut([(35, side(13)), (52, side(62)), (98, side(80)),
                     (168, side(80)), (202, side(53)), (217, side(19))], 5)
        fairing.rivet(65, side(49), 6)
        fairing.rivet(182, side(50), 6)
        fairing.line([(103, side(68)), (139, side(68))], 6, BRASS)
        fairing.fill([(151, side(36)), (184, side(18)), (190, side(6)), (156, side(21))], IVORY)

        # Echo the shoulder chevron on the covers that break away to
        # expose the guardian's drive. Keep the actual axle underneath.
        drive.cut([(side(28), 55), (side(67), 75), (side(85), 116),
                   (side(76), 173), (side(41), 202), (128, 207)], 5)
        drive.fill([(128, 32), (side(53), 55), (side(53), 70), (128, 50)], IVORY)
        drive.rivet(side(67), 117, 7)
        drive.line([(side(62), 161), (side(41), 180), (side(19), 186)], 7, BRASS)

        # A turned hem and spaced waxed stitches on each side of the bag.
        stitch.cut([(side(94), 65), (side(94), 177), (side(73), 199), (128, 199)], 5)
        stitch.cut([(side(79), 57), (128, 57)], 4)
        for i in range(6):
            stitch.line([(side(83), 76+i*16), (side(83), 84+i*16)], 4, (190, 48, 0))
        for i in range(5):
            stitch.line([(side(4+i*15), 187), (side(12+i*15), 187)], 4, (190, 48, 0))

    # Three angled intake slots set in a stamped cheek guard. The pivot
    # and the little brass fixing are still solid parts of the helmet.
    cheek.cut([(22, 167), (53, 205), (187, 205), (215, 175)], 5)
    cheek.cut([(78, 74), (91, 88), (212, 88)], 4)
    cheek.line([(43, 154), (61, 176), (83, 176)], 7, BRASS)
    for i in range(3):
        x = 125+i*34
        for dx, dy, ink in [(2, 3, LIP), (0, 0, INK)]:
            cheek.line([(x+dx-7, 175+dy), (x+dx+7, 116+dy)], 15, ink)
            for u, v in [(-7, 175), (7, 116)]:
                cheek.dot(x+dx+u, v+dy, 7.5, ink)
        fairing.slot(104, 100+i*25, 50-i*5, 10, -3)
    for r, ink in [(48, LIP), (44, INK), (37, BASE), (30, BRASS), (24, INK), (18, BASE)]:
        drive.dot(128, 123, r, ink)
    drive.fill([(128, 110), (141, 123), (128, 136), (115, 123)], IVORY)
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

    plates = (crown, chest, shoulder, vent, raider, fist, engine, pod,
              bolt, bezel, pack, shell, cheek, fairing, drive, stitch,
              *equipment(chest), *guardians(), *patrols())
    sheet = Image.new("RGB", (4*SIZE, len(plates)//4*SIZE))
    for i, plate in enumerate(plates):
        sheet.paste(plate.image.resize((SIZE, SIZE), Image.Resampling.LANCZOS), (i % 4*SIZE, i // 4*SIZE))
    sheet.save(Path(__file__).resolve().parents[1] / "assets/materials/ArmorPrints.png", optimize=True)


if __name__ == "__main__":
    bake()
