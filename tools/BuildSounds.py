"""Render Rust Grind Galaxy's effects. See docs/SFX_PLAN.md for the two CC0 source packs.

Run from any directory with numpy, scipy, soundfile and FFmpeg. Nothing runs at game startup.
"""
import argparse
from functools import lru_cache
from io import BytesIO
from pathlib import Path
import subprocess
from zipfile import ZipFile

import numpy as np
from scipy import signal
import soundfile as sf

OUT = Path(__file__).resolve().parents[1] / "assets/audio"
RATE = 44100
TAU = 2 * np.pi
BIOMES = ("Industrial", "Station", "Jungle", "Hills", "Desert", "Mountain", "Underwater", "Caves", "Ruins", "City")
AMBIENCE = ("Ship", *BIOMES, "Rain", "Air")
BAYS = ("Foundry", "Augments", "Bridge", "Systems", "Hangar")
rng = np.random.default_rng(731)


def time(seconds):
    return np.arange(round(seconds * RATE)) / RATE


def peak(y):
    return y / np.max(np.abs(y))


def band(y, lo, hi):
    return signal.sosfilt(signal.butter(2, (lo, hi), "bandpass", fs=RATE, output="sos"), y)


def air(seconds, lo, hi):
    return peak(band(rng.standard_normal(round(seconds * RATE)), lo, hi))


def shape(y, attack=.001, decay=0, tail=.012):
    t = np.arange(len(y)) / RATE
    env = np.minimum(1, t / attack) * np.minimum(1, t[::-1] / tail)
    return y * env * np.exp(-t * decay)


def tone(seconds, start, end=None, *, bite=0, bend=1):
    t = time(seconds)
    if end is None:
        phase = TAU * start * t
    else:
        phase = TAU * np.cumsum(end + (start - end) * (1 - t / seconds) ** bend) / RATE
    return np.sin(phase + bite * np.sin(phase * 2.01))


def ping(freq, length=.28, bite=.17):
    return shape(tone(length, freq, bite=bite), .004, 5 / length)


def jet(seconds, lo=160, hi=2600, attack=.02):
    return shape(air(seconds, lo, hi), attack, 3.6 / seconds, seconds * .24)


def put(dst, pos, y, gain=1):
    offset = round(pos * RATE)
    n = min(len(dst) - offset, len(y))
    if n > 0:
        dst[offset:offset+n] += y[:n] * gain


def mix(*parts):
    """Layer mono sounds. A tuple places one sound later in the mix."""
    clips = [v if isinstance(v, tuple) else (0, v) for v in parts]
    result = np.zeros(max(round(t * RATE) + len(y) for t, y in clips))
    for pos, y in clips:
        put(result, pos, y)
    return result


def room(y, size=.25, level=.22):
    # A short diffuse tail behind the dry attack, with two early reflections.
    impulse = shape(air(size, 180, 4500), .018, 6 / size)
    impulse /= np.linalg.norm(impulse)
    impulse[round(.013 * RATE)] += .58
    impulse[round(.027 * RATE)] -= .37
    return mix(y, level * signal.fftconvolve(y, impulse))


@lru_cache(None)
def source(name):
    for folder in ("impact-sounds", "rpg-audio"):
        with ZipFile(OUT / "_staging" / (folder + ".zip")) as z:
            key = f"Audio/{name}.ogg"
            if key in z.namelist():
                y, rate = sf.read(BytesIO(z.read(key)), always_2d=True)
                y = y.mean(axis=1)
                start = max(0, np.argmax(abs(y) > .025) - int(.002 * rate))
                return signal.resample_poly(y[start:], RATE, rate)
    raise ValueError(name)


def foley(name, speed=1, length=1.2, hi=10500):
    y = source(name)
    t = np.arange(0, min(len(y), length * RATE * speed), speed)
    return shape(peak(band(np.interp(t, np.arange(len(y)), y), 55, hi)), .0004, tail=.025)


def impact(material, take=0, speed=1, length=.48):
    return foley(f"impact{material}_{take:03}", speed, length)


def render(name, y, loop=False):
    y = band(np.asarray(y).T, 30, 16400).T
    if not np.isfinite(y).all() or not np.any(y):
        raise ValueError(f"Empty or invalid mix: {name}")
    if loop:
        # Move the seam inside the unbroken recording and overlap the two ends.
        n = min(len(y) // 6, RATE)
        a = np.linspace(0, np.pi / 2, n)
        y[:n] = (y[-n:].T * np.cos(a) + y[:n].T * np.sin(a)).T
        y = y[:-n]
        # Vorbis reconstructs the first and last blocks independently. Put that
        # boundary at a quiet crossing in both channels and taper just 1 ms.
        edge = round(.001 * RATE)
        energy = np.mean(y.reshape(len(y), -1)**2, axis=1)
        power = np.cumsum(np.r_[0, energy])
        start = np.argmin(power[2*edge:] - power[:-2*edge]) + edge
        y = np.roll(y, -start, axis=0)
        fade = np.sin(np.linspace(0, np.pi/2, edge))**2
        y[:edge] = (y[:edge].T*fade).T
        y[-edge:] = (y[-edge:].T*fade[::-1]).T
        level = .146 / np.sqrt(np.mean(y*y))
    else:
        # Match the loudest 60 ms, preserving the dynamics inside longer scenes.
        step = int(.06 * RATE)
        power = np.mean(y.reshape(len(y), -1)**2, axis=1)
        integral = np.cumsum(np.r_[0, power])
        level = .22 / np.sqrt(max(integral[step:] - integral[:-step]) / step)
        y = shape(y, .00035, tail=.009) if y.ndim == 1 else np.column_stack(
            [shape(channel, .00035, tail=.015) for channel in y.T])
    y = .87 * np.tanh(y * level / .87)
    if loop or y.ndim > 1:
        channels = y.shape[1] if y.ndim == 2 else 1
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "f32le", "-ar", str(RATE),
                        "-ac", str(channels), "-i", "-", "-c:a", "libvorbis", "-q:a", "5",
                        "-fflags", "+bitexact", str(OUT / f"{name}.ogg")],
                       input=y.astype("<f4").tobytes(), check=True)
    else:
        sf.write(OUT / f"{name}.wav", y, RATE, subtype="PCM_16")


def punch(freq=65, length=.23):
    return shape(tone(length, freq * 3.6, freq * .74, bend=12, bite=.21), .002, 5 / length)


def steel(freq=338, length=.44):
    # Same inharmonic modes in Iva's knock, the board latch and the press.
    modes = [(1, .46, .68), (1.37, .37, 1), (2.78, .33, .61),
             (4.82, .21, .54), (7.28, .1, .33), (9.5, .05, .23)]
    return mix(*(amp * ping(freq * ratio, length * decay, .03) for ratio, amp, decay in modes))


def arc(seconds):
    t = time(seconds)
    spark = air(seconds, 630, 8700) * np.maximum(0, air(seconds, 50, 230)) ** .55
    buzz = np.sin(TAU * (87*t + 36*t*t) + 1.6*np.sin(TAU*247*t))
    return shape(spark + .12*buzz, .002, 2 / seconds)


def chime(*notes):
    return room(mix(*[(.085*i, ping(f, .48, .06)) for i, f in enumerate(notes)]), .38, .33)


def rides():
    for i, suffix in enumerate(("", "2", "3")):
        latch = impact("Metal_light", i, 1.28, .14)
        kick = impact("Soft_heavy", i, .89)
        render("Land"+suffix, room(mix(.58*kick, .44*punch(), (.012, .46*latch),
                                         (.049, .24*impact("Tin_medium", i, .81))), .19))
        render("Hit"+suffix, room(mix(impact("Metal_heavy", i, 1.14), .39*punch(105, .15),
                                       .56*jet(.16, 290, 6700, .001)), .17))
        render("Trick"+suffix, mix(foley("cloth"+str(i+1), 1.27, .22), .35*latch,
                                   (.018, 1.3*jet(.24, 260, 2100, .054)),
                                   (.029, .16*shape(tone(.15, 320, 109, bite=.3), .047, tail=.09))))
        render("Break"+suffix, room(mix(punch(47, .39), 2*jet(.55, 37, 720, .003),
                                         impact("Plate_heavy", i, .71), (.059, impact("Metal_medium", i)),
                                         (.14, .63*foley("handleCoins", .66, .49))), .41, .34))
        render("Loot"+suffix, mix(impact("Tin_medium", i, 1.42, .12), .37*ping(475, .11),
                                   (.035, .7*foley("handleCoins2", 1.45+i*.1, .17))))
        render("Mineral"+suffix, mix(.75*impact("Glass_light", i, 1.27),
                                      .38*ping(881, .19), (.034, .24*ping(1320, .32, .03))))
    render("Jump", mix(.71*punch(93, .15), 1.28*jet(.35, 90, 1950, .007),
                       .56*foley("metalLatch", 1.6, .13),
                       (.02, .32*shape(tone(.28, 157, 638, bend=2, bite=.24), .018, 12))))
    render("Charged", mix(.38*ping(622, .14), foley("metalClick", 1.63, .1)))
    render("Catch", mix(impact("Metal_light", 4, 1.22, .12), .34*punch(118, .097)))
    render("Grab", mix(impact("Soft_medium", 1, 1.15), .62*foley("beltHandle1", 1.45, .19)))
    render("Release", mix(jet(.15), .5*foley("clothBelt", 1.62, .14)))
    render("Grind", room(mix(impact("Metal_medium", 3), .29*steel(), .44*punch(85, .17),
                             (.014, .56*foley("drawKnife2", 1.41, .24))), .25))
    render("Leave", mix(foley("drawKnife1", 1.47, .2), .88*jet(.19, 320, 3400, .018)))
    render("Creak", mix(foley("creak2", 1.47, .37), .29*arc(.21)))
    render("Snap", room(mix(impact("Plank_medium", 3, .81), .54*punch(71),
                            (.04, impact("Plate_heavy", 1, .79)), 1.25*jet(.37, 140, 4800, .004))))
    render("Perfect", mix(.76*foley("metalLatch", 1.23, .19), .36*chime(740, 1108)))
    render("Crash", room(mix(.72*punch(56, .42), impact("Punch_heavy", 2, .85),
                             (.078, impact("Metal_heavy", 3)), (.17, foley("dropLeather", .63, .63)),
                             (.26, .64*impact("Tin_medium", 1, .81)), (.38, .46*impact("Tin_medium", 2, 1.12)),
                             (.11, 1.24*jet(.74, 130, 1350, .07))), .38))
    render("Reform", mix(foley("beltHandle2", 1.36, .22), .75*jet(.36),
                         .32*shape(tone(.32, 78, 320, bite=.51), .028, 7)))
    render("Boost", room(mix(.34*shape(tone(.4, 96, 484, bend=2, bite=.7), .017, 6),
                             1.3*jet(.57, 95, 1550, .05), foley("knifeSlice2", .76, .33))))
    render("Spring", mix(punch(88), 1.65*jet(.53), (.024, .54*shape(tone(.32, 194, 946, bend=2), .02, 9))))


def combat():
    render("Damage", room(mix(.84*punch(52, .33), impact("Plate_heavy", 3, .55),
                              impact("Metal_heavy", 2, .74), (.03, arc(.31)), 1.56*jet(.33, 86, 1700, .003))))
    render("Block", room(mix(steel(512, .26), 1.6*arc(.18), .5*punch(175, .14),
                             .43*shape(tone(.21, 947, 264, bend=3, bite=.34), .004, 17))))
    # Let the initial hull hit pass. The third and fifth harmonics carry the
    # descending double pulse on speakers that roll off below 200 Hz.
    def pulse(f, length):
        return mix(ping(f, length, .7), .6*ping(f*3, length*.76, .21), .26*ping(f*5, length*.5, .16))

    render("LowHull", mix((.085, pulse(110, .38)), (.27, .86*pulse(92, .55))))
    render("Shield", room(mix(.72*jet(.37, 650, 6500), .28*ping(587, .38),
                              .35*shape(tone(.26, 112, 440, bend=3, bite=.49), .012, 10))))
    render("Ice", room(mix(impact("Glass_heavy", 0, 1.3), .94*jet(.41, 940, 7800, .006),
                           .31*shape(tone(.18, 2130, 629, bend=2), .006, 22),
                           *[(.02+i*.014, .43*impact("Glass_light", i, 1.72-i*.18)) for i in range(5)])))
    render("Shock", room(mix(.35*punch(121), 1.7*arc(.26), (.042, .92*arc(.19)),
                             (.088, .83*arc(.23)), .3*shape(tone(.117, 1702, 320, bite=.85), .002, 29))))
    render("Fire", room(mix(punch(59, .39), 2.4*jet(.65, 45, 1250, .006), .63*arc(.24),
                            (.06, jet(.43, 410, 3910))), .34))
    render("Void", room(mix(shape(tone(.42, 465, 49, bend=4, bite=.76), .006, 8),
                            1.47*jet(.45, 54, 1140, .012), (.014, jet(.2, 420, 1800)[::-1]),
                            (.17, punch(44, .38))), .6, .4))
    render("Acid", mix(jet(.45, 1900, 8600), *[(rng.uniform(0, .23),
                       shape(tone(.06, f, f*2.8, bite=.2), .003, 69)) for f in rng.uniform(230, 730, 16)]))
    render("Light", room(mix(.4*ping(880, .39), .36*ping(1320, .35), jet(.31, 330, 7900),
                             .38*shape(tone(.17, 2090, 406, bend=3, bite=.24), .001, 17)), .34))
    render("Shot", mix(impact("Metal_light", 2, 1.67, .11), .91*jet(.18, 90, 2670, .006),
                       .63*shape(tone(.16, 798, 86, bend=4, bite=.73), .002, 19)))
    render("Ready", chime(440, 659, 880))
    render("Ultimate", room(mix(impact("Plate_medium", 1, .7), (.055, punch(58, .51)),
                                1.83*jet(.86, 100, 3300), .8*arc(.38),
                                .48*shape(tone(.67, 81, 548, bite=.89, bend=2), .06, 4)), .58, .47))
    render("Down", mix(.34*shape(tone(.55, 358, 63, bite=.6), .032, 6), jet(.49)))
    render("Alarm", room(mix(impact("Plate_heavy", 3, .54), (.09, .42*shape(
        tone(.64, 128, 214, bite=.94, bend=7), .065, 2, .24)), (.19, .45*ping(286, .62, .65)))))
    render("Tick", mix(impact("Metal_heavy", 1, 1.41, .106), .39*steel(432, .14)))
    render("Press", room(mix(punch(47, .48), impact("Metal_heavy", 1, .53),
                             (.018, impact("Mining", 2, .66)), 1.9*jet(.68, 43, 760, .003)), .48))
    render("Pounce", mix(foley("beltHandle1", 1.06, .19), .36*shape(tone(.22, 102, 454, bite=.56), .035, 6)))
    render("Dive", mix(1.2*jet(.31, 186, 1750, .085), .27*shape(tone(.27, 840, 158), .077, 7)))


def terminals():
    render("Click", mix(foley("metalClick", 1.46, .09), .36*ping(710, .094)))
    render("Focus", mix(.65*impact("Generic_light", 1, 1.8, .07), .26*ping(498, .074)))
    render("Equip", mix(foley("metalLatch", 1.17, .28), .43*punch(136, .118),
                        (.059, .3*ping(739, .24)), (.091, .28*ping(1108, .31))))
    render("Vent", mix(foley("metalLatch", .83, .2), (.06, jet(.75, 320, 5300, .064))))
    render("Probe", room(mix(.34*jet(.54, 150, 2700), .28*shape(tone(.32, 210, 1300), .039, 7),
                             (.32, .28*ping(986, .51)), (.53, .14*ping(986, .43))), .69))
    render("Launch", room(mix(foley("doorClose_3", .69), (.065, 2*jet(1.18, 47, 1450, .12)),
                              .47*shape(tone(.93, 67, 371, bite=.66), .14, 2.4, .32)), .51))
    render("Beacon", mix(arc(.094), .32*chime(392, 784)))
    render("Go", mix(jet(.32), .48*ping(986, .44, .41)))
    render("Count", ping(493, .26, .42))
    render("Denied", mix(impact("Metal_heavy", 3, .72), .46*shape(tone(.33, 226, 96, bite=.73), .02, 10)))
    render("Extract", room(mix(foley("metalLatch", .88), jet(.57, 140, 3800),
                               (.075, .44*chime(294, 440, 587, 880)),
                               (.36, .62*impact("Plate_heavy", 2, .81))), .66))
    render("Knock", room(mix(.58*steel(), .86*impact("Metal_medium", 1, .84, .17),
                             .32*impact("Plate_medium", 2, 1.14, .26), .29*punch(143, .12)), .45, .29))
    render("Docks", room(mix(*[(t, gain*foley("doorClose_2", speed)) for t, gain, speed in
                               [(0, 1, .73), (.21, .64, 1.12), (.38, .37, 1.34), (.51, .24, .95)]],
                              (.05, jet(1.4, 53, 986, .1))), .82, .51))


def dialogue():
    # Share an oscillator family between Ren and Iva. Each gesture specifies
    # onset, duration, start and end pitch, and accent; punctuation is silence.
    phrases = {
        "Ren": [(0,.11,274,360,1), (.137,.076,369,331,.81), (.24,.19,311,211,.84)],
        "RenShort": [(0,.09,307,361,.98), (.112,.063,338,315,.73), (.22,.095,285,215,1)],
        "RenQuiet": [(0,.18,264,306,.83), (.24,.22,282,191,1)],
        "Iva": [(0,.143,395,595,1), (.187,.082,528,590,.65), (.331,.196,465,544,.94)],
        "IvaQuick": [(0,.082,367,535,1), (.116,.085,458,579,.9), (.23,.11,581,489,.8), (.38,.13,455,551,1)],
        "IvaDry": [(0,.074,429,556,.85), (.22,.315,538,306,1)],
        "Crew": [(0,.075,184,284,1), (.112,.127,225,182,.9), (.3,.061,262,303,.87), (.38,.07,265,205,.8)],
        "Fleet": [(i*.111,.083,f,f,.94) for i, f in enumerate((392,523,392,294))],
    }
    for actor, notes in phrases.items():
        y = np.zeros(round((notes[-1][0]+notes[-1][1]+.11)*RATE))
        for onset, length, a, b, strength in notes:
            t = time(length)
            u = t/length
            freq = a + (b-a)*(.5-.5*np.cos(u*np.pi)) + 6*np.sin(TAU*8*t)
            ph = TAU*np.cumsum(freq)/RATE
            bright = .25 if actor.startswith("Iva") else .59 if actor.startswith("Ren") else 1.13
            vowel = np.sin(ph + bright*np.sin(2*ph+.49*np.sin(TAU*u)))
            vowel += .24*np.sin(2.005*ph + .81*np.sin(TAU*u))
            vowel += .14*np.sin(3*ph)*(1-u)
            put(y, onset+.024, shape(vowel, .009, 1.1, min(.038, length*.3)), strength)
        if actor == "Crew":
            y = band(np.tanh(y*2.4), 455, 2850)
            y += .3*air(len(y)/RATE, 560, 4550)
        put(y, 0, jet(.07, 600, 5700, .002), .29)
        render(actor, room(y, .126, .11))
    render("Receipt", mix(foley("bookFlip2", 1.5, .32), (.18, impact("Generic_light", 3))))
    render("Radio", mix(jet(.136, 440, 5800, .008), (.08, .23*arc(.29))))


def motor(length):
    t = time(length)
    phase = TAU * (73*t + .047*np.sin(TAU*2*t) + .008*np.sin(TAU*13*t))
    return (.45*np.sin(phase) + .21*np.sin(2*phase) + .12*np.sin(phase*3.012)
            + .041*np.sin(phase*6 + np.sin(phase*2)) + .65*air(length, 79, 362))


def friction(style, length):
    t = time(length)
    grain = air(length, 20, 105)
    y = air(length, 176, 1250) + .45*air(length, 1270, 5350)
    y *= .8 + .48*grain + .11*np.sin(TAU*22*t)
    if style == "Steel":
        y += .32*air(length, 2060, 2190) + .34*air(length, 770, 820)
        y += .57*signal.fftconvolve(y, .007*steel(), mode="full")[:len(t)]
    if style == "Fiber":
        y = band(y, 95, 1080)
    for i, onset in enumerate(np.arange(.01, length, .052 if style == "Chain" else .093)):
        speed = rng.uniform(.84, 1.22)
        if style == "Fiber":
            sample = foley(f"cloth{i%4+1}", speed*1.6, .18)
        elif style == "Stone":
            sample = foley(f"footstep_concrete_{i%5:03}", speed*.71)
        else:
            material = "Tin_medium" if style == "Chain" else "Metal_light"
            sample = impact(material, i%5, speed, .105)
        put(y, onset + rng.uniform(0, .009), sample, rng.uniform(.1, .37) if style == "Steel" else rng.uniform(.21, .61))
    return y


def loops():
    render("Board", motor(4), True)
    for style in ("Steel", "Chain", "Fiber", "Stone"):
        render(style, friction(style, 4.5), True)
    t = time(3)
    render("Charge", tone(3, 195, bite=.48) + .44*tone(3, 393) + .24*air(3, 500, 1300), True)
    render("Beam", tone(3, 327, bite=.68) + .36*tone(3, 659) + 1.7*arc(3) + air(3, 340, 2170), True)
    render("Torch", air(3, 74, 680) + .32*air(3, 740, 3800) + .48*arc(3), True)
    render("Warning", tone(3, 354, bite=.7) + .37*tone(3, 715) + .55*air(3, 530, 1840), True)
    render("Whistle", tone(3, 805) + .5*tone(3, 817) + 2*air(3, 730, 1250), True)
    roots = air(3, 110, 395) + .22*tone(3, 138, bite=.81)*np.sin(TAU*t*4.5) + .25*air(3, 740, 1060)
    for pos in (0, .58, 1.14, 1.72, 2.2):
        put(roots, pos, foley("creak1", 1.26, .54), .51)
    render("Roots", roots, True)
    render("Lens", tone(3, 172, bite=1.8) + .6*tone(3, 349) + .61*arc(3), True)
    render("Hollow", tone(3, 255, bite=.64) + tone(3, 262, bite=.46) + .5*air(3, 300, 500), True)
    render("Wave", air(3, 39, 164) + .37*air(3, 170, 880) + .23*tone(3, 82, bite=1.37), True)


def scenery(kind, length):
    t = time(length)
    gust = .65 + .22*np.sin(1.46*t) + .32*air(length, .35, 1.2)
    y = air(length, 66, 314)*gust + .14*air(length, 400, 1600)
    if kind in ("Industrial", "Station", "Ship"):
        y += .18*motor(length) + .2*air(length, 95, 185)
        if kind == "Industrial":
            for i, pos in enumerate(np.arange(.2, length, .83)):
                put(y, pos, impact("Plate_medium", i%5, .62), rng.uniform(.09, .28))
        elif kind == "Station":
            put(y, 4, room(foley("creak3", .46), 1.23, .65), .28)
            put(y, 10, jet(1.8, 314, 2200), .33)
        else:
            y += .067*tone(length, 123) + .084*air(length, 680, 1900)
            put(y, 5, jet(2.9, 98, 760, .78), .35)
    elif kind in ("Air", "Hills", "Desert", "Mountain"):
        y += gust*(.44*air(length, 340, 1100) + .32*air(length, 1200, 5300))
        if kind == "Hills":
            for i in range(28):
                put(y, rng.uniform(0, length), foley(f"footstep_grass_{i%5:03}", .63), .15)
        if kind == "Mountain":
            y += air(length, 501, 528)*gust**2
        if kind == "Desert":
            y += .51*air(length, 2310, 6380)*gust
    elif kind == "Rain":
        y += air(length, 980, 6900)
        for _ in range(450):
            put(y, rng.uniform(0, length), jet(.04, 480, 3760, .0008), rng.uniform(.16, .94))
    elif kind in ("Underwater", "Caves"):
        y = band(y, 52, 390)
        for _ in range(82 if kind == "Underwater" else 10):
            f = rng.uniform(161, 665)
            drop = shape(tone(.076, f, 1.84*f), .002, 58)
            put(y, rng.uniform(0, length), drop if kind == "Underwater" else room(drop, .9, .96), rng.uniform(.054, .3))
    elif kind == "Jungle":
        y += .18*air(length, 2130, 2480)*np.sin(TAU*13*t)*gust
        for i in range(9):
            pos = rng.uniform(0, length)
            for j in range(3):
                put(y, pos+j*.081, shape(tone(.059, 1740+i*65, 2190+i*65), .014, tail=.026), .051)
    elif kind == "City":
        for pos in (.5, 5, 9):
            put(y, pos, shape(.088*tone(3, 280, 132, bite=.57)+air(3, 170, 911), 1.5, tail=1.5))
    elif kind == "Ruins":
        for i in range(7):
            put(y, rng.uniform(0, length), room(impact("Mining", i%5, .47), .98, .53), .29)
    return y


def ambience():
    for kind in AMBIENCE:
        left = scenery(kind, 14)
        right = scenery(kind, 14)
        render(kind, np.column_stack((left+.4*right, right+.4*left)), True)


def opening():
    # Eight seconds per shot. Centre channel stays open for the switchable radio.
    for shot in ("OreRail", "Raid", "Wreck"):
        stereo = np.zeros((8*RATE, 2))

        def add(pos, sound, gain, pan=0):
            for c, width in enumerate((-1, 1)):
                put(stereo[:, c], pos, sound, gain * (1 + width*pan))

        for c in range(2):
            stereo[:, c] += .38*air(8, 48, 272)
        if shot == "OreRail":
            add(0, motor(8), .33)
            add(.07, impact("Metal_medium", 1), .77)
            add(.07, steel(), .32)
            add(.1, shape(friction("Steel", 7.9), .24, tail=1.7), .59)
            add(1.68, shape(tone(5, 146, 65, bite=.49), 2, tail=2.5), .29, -.31)
            add(2.3, shape(air(5, 43, 1040), 2, tail=2.6), .78, .32)
            for i in range(9):
                add(1.1+i*.68, impact("Metal_light", i%5, 1.28), .22, .23)
        elif shot == "Raid":
            for i in range(6):
                add(.21+i*.308, chime(440, 660), .18-i*.015, (-1)**i*.53)
            add(1.4, shape(tone(6.6, 121, 43, bite=.76), 2, tail=1.1), .48)
            add(2, shape(air(6, 36, 520), 2.4, tail=1.1), 1.1)
            for i, pos in enumerate((2.51, 3.23, 4.51, 4.88, 6.16)):
                add(pos, room(mix(punch(52, .6), impact("Plate_heavy", i, .59),
                                  1.6*jet(1.24, 36, 1120, .018)), .86, .5), .73, rng.uniform(-.42, .42))
            add(4.22, foley("creak3", .51, 1.92), .52)
        else:
            # The starter relay tries twice to catch the drive as it spins down.
            t = time(4.28)
            power = .8 - .55*np.exp(-((t-1.05)/.11)**2) - .66*np.exp(-((t-2.49)/.18)**2)
            add(0, shape(power*tone(4.28, 192, 31, bite=.68), .035, tail=1.25), .36)
            add(.07, shape(air(4, 185, 1720), .03, tail=3.4), .85)
            for i, pos in enumerate((.28, 1.09, 1.21, 2.54, 3.34)):
                add(pos, arc(.23), .74-i*.07, -.45)
            add(3.36, impact("Plate_heavy", 2, .54), .84)
            add(4.67, room(foley("drawKnife2", .65), .76, .44), .43, .38)
            add(5.16, steel(222, .75), .17, .39)
            stereo[5*RATE:] *= np.linspace(1, 0, 3*RATE)[:, None]**2
        stereo[-RATE:] *= np.linspace(1, 0, RATE)[:, None]
        render(shot, stereo)


def machinery():
    # Keep the smaller mechanical accents clear of the rising pitch of a jump.
    render("Tread", room(mix(impact("Plate_medium", 3, .69, .31), .63*foley("drawKnife1", .54, .41),
                             (.12, .79*impact("Metal_medium", 2, .72)), (.29, .61*punch(69))), .24))
    render("Fuse", mix(.4*ping(834, .097, .35), .24*ping(408, .09), .5*impact("Tin_medium", 3, 1.8, .08)))
    render("Blast", room(mix(punch(52, .59), 2.9*jet(.95, 48, 790, .003),
                             1.47*jet(.48, 520, 6200, .001), (.09, impact("Plate_heavy", 1, .59)),
                             (.24, .62*impact("Mining", 3, .57))), .72, .47))
    render("PulseHit", room(mix(punch(78, .48), 1.46*arc(.23), .89*jet(.42, 330, 2900),
                                .48*shape(tone(.36, 560, 51, bend=6, bite=.43), .004, 11)), .31, .38))
    render("Crate", mix(impact("Plank_medium", 2, 1.2), .53*punch(122, .17),
                        (.024, .53*impact("Tin_medium", 4, 1.62)), (.053, .39*impact("Metal_light", 0))))
    render("Quartz", mix(impact("Mining", 1, 1.44), (.034, .6*impact("Glass_light", 0, .97)),
                         (.075, .38*impact("Mining", 3, 1.72))))
    render("Spill", mix(*[(i*.039, (.98-i*.068)*foley("handleCoins2", 1.32-i*.065, .16)) for i in range(11)],
                        (.048, impact("Tin_medium", 3, .77)), (.21, .67*impact("Metal_light", 1, .74))))
    render("Salvage", room(mix(foley("metalLatch", 1.6, .13), (.058, .3*chime(831, 1245, 1661))), .32))
    t = time(4)
    spin = TAU*(62*t + .06*np.sin(TAU*7*t))
    render("Overdrive", np.sin(spin + .61*np.sin(3*spin)) + .43*np.sin(spin*2.033)
           + .84*air(4, 180, 785)*(.79 + .21*np.sin(TAU*7*t)), True)
    # The Hollow repeats a piece of Ren's actual transmission, down to the cutout.
    ren, _ = sf.read(OUT / "Ren.wav")
    echo = band(ren, 360, 3400)
    echo[round(.30*RATE):round(.34*RATE)] = 0
    render("Decoy", mix(ren, (.54, .55*echo), (1.08, .24*echo)))


def patrols():
    # A planted boot has weight, a little grit and a loose latch. Small feet
    # get a much shorter pair of clicks so a running pack doesn't sound heavy.
    for i, suffix in enumerate(("", "2", "3")):
        sole = foley(f"footstep_concrete_{i:03}", .91, .19, 4200)
        render("Step"+suffix, mix(.76*sole, .53*punch(109, .14),
                                  (.013, .51*impact("Plate_light", i, .88, .12)),
                                  (.051, .21*impact("Metal_light", 4-i, 1.17, .071)),
                                  (.032, .14*jet(.134, 386, 1840))))
        render("Skitter"+suffix, mix(.62*foley(f"footstep0{i}", 1.55, .093),
                                     .48*impact("Tin_medium", i, 1.76, .06),
                                     (.028+i*.004, .34*impact("Generic_light", 4-i, 1.44, .053)),
                                     .15*shape(tone(.066, 791, 318, bite=.45), .002, 49)))

    length = 5
    t = time(length)
    # Offset the two fans and vary the load slowly. Keep the carrier below
    # drone charge tones, and leave air between the blades.
    blades = 18*t + .08*np.sin(TAU*1.6*t) + .16*np.sin(TAU*.6*t)
    rotor = 0
    for phase in (blades, 1.043*blades+.38):
        rotor += (.67+.32*np.sin(TAU*phase)) * (
            .23*np.sin(TAU*phase*6) + .095*np.sin(TAU*phase*12) + .054*np.sin(TAU*phase*31)
            + .94*air(length, 220, 1210) + .31*air(length, 1430, 4350))
    render("Rotor", rotor, True)

    wings = .13*air(length, 180, 1200)
    for i, pos in enumerate(np.arange(.024, length-.23, .316)):
        pos += rng.uniform(-.026, .026)
        put(wings, pos, jet(.215, 219, 1880, .028), .96)
        put(wings, pos+.063, jet(.121, 1160, 3940, .017), .46)
        put(wings, pos+.011, foley(f"cloth{i%4+1}", 1.85, .148), .21)
    render("Flutter", wings, True)

    wheels = (.45+.11*np.sin(TAU*8*t)) * (air(length, 110, 710) + .22*air(length, 810, 2660))
    wheels += .073*np.sin(TAU*149*t + .57*np.sin(TAU*7.8*t))
    for i, pos in enumerate(np.arange(.024, length-.1, .083)):
        put(wheels, pos, impact("Metal_light", i%5, 1.18, .073), .15 if i%4 else .27)
    render("Roll", wheels, True)

    # Bolted-down sentries swivel in short, irregular strokes.
    servo = .069*air(length, 123, 480)
    for i, pos in enumerate((.07, .41, 1.51, 2.3, 2.75, 4.07, 4.52)):
        n = .18 + .043*(i%3)
        stroke = tone(n, 263+i*8, 182 if i%2 else 413, bite=.68) + .49*air(n, 215, 1720)
        put(servo, pos, shape(stroke, .025, 3, .052), .22)
        put(servo, pos+n-.017, impact("Generic_light", i%5, .89, .091), .27)
    render("Servo", servo, True)


def board_contact():
    # Retain the board's suspension and a tiny latch inside every surface.
    # Replace the steel deck impact rather than doubling its transient.
    for i, suffix in enumerate(("", "2", "3")):
        body = mix(.52*impact("Soft_heavy", i, .89), .41*punch(),
                   (.012, .19*impact("Metal_light", i, 1.28, .1)))
        grit = mix(*[(t, impact("Mining", (i+j)%5, 1.38+.16*j, .14)*(.33-.067*j))
                     for j, t in enumerate((.018, .047, .097, .165))])
        render("LandRock"+suffix, mix(body, grit, foley(f"footstep_concrete_{i:03}", .72),
                                      .28*impact("Mining", i, .74)))
        render("LandSand"+suffix, mix(body, .62*grit, .86*jet(.45, 390, 6700, .012),
                                      (.018, .68*foley(f"footstep_grass_{i:03}", .73, .27, 2900))))
        render("LandSnow"+suffix, mix(body, 1.1*foley(f"footstep_snow_{i:03}", .74),
                                      (.055, .62*foley(f"footstep_snow_{4-i:03}", 1.38)),
                                      .4*jet(.29, 1800, 5200, .038)))
        render("LandLeaf"+suffix, mix(.83*body, foley(f"footstep_grass_{i:03}", .78),
                                      (.024, .65*foley(f"footstep_grass_{4-i:03}", 1.39)),
                                      (.036, .35*foley(f"cloth{i+1}", 1.3, .24))))
        bubbles = [(.021+j*.039, .13*shape(tone(.084, f, 1.92*f), .004, 45))
                   for j, f in enumerate(rng.uniform(180, 710, 5))]
        render("LandReef"+suffix, mix(band(body, 55, 1400), .75*jet(.33, 64, 671, .022), *bubbles))
        render("Whiz"+suffix, mix(1.2*jet(.19, 480, 6600, .032), .55*jet(.22, 180, 870, .047),
                                  (.007, .19*shape(tone(.141, 2080-i*220, 410, bend=2), .021, 14))))
        if i < 2:
            render("Joint"+suffix, mix(impact("Plate_light", i, 1.28, .107), .29*steel(307, .14),
                                       (.021, .52*impact("Metal_light", i+2, 1.6, .094))))
            render("JointSoft"+suffix, mix(impact("Wood_light", i, .83, .107), .25*punch(139, .1),
                                           (.024, .49*foley(f"cloth{i+2}", 1.76, .124))))
            render("Pass"+suffix, mix(shape(air(.35, 90, 570), .127, 1, .22),
                                      (.04, .44*shape(air(.23, 505, 2300+i*900), .073, 0, .15))))

    # A shared low gust with finer uncorrelated eddies over each shoulder.
    t = time(7)
    low = air(7, 68, 234)*(.71+.35*air(7, .9, 3.4))
    def shoulder():
        flutter = .55 + .34*air(7, 4, 12) + .13*np.sin(TAU*15*t)
        return low + flutter*(air(7, 223, 1210) + .45*air(7, 1270, 5100))
    render("Turbulence", np.column_stack((shoulder(), shoulder())), True)


def landmarks():
    # Mono, placed by the mission's 3D listener. Give each site two possible
    # events with different rhythms, separated at run time by several seconds.
    def pair(zone, a, b):
        render("Local"+zone, a)
        render("Local"+zone+"2", b)

    pair("Industrial", mix(impact("Plate_medium", 1, .69), (.068, 1.6*jet(.88, 420, 4520, .041)),
                           (.39, .59*foley("metalLatch", .7))),
         mix(foley("creak3", 1.4, .39), (.19, jet(.47, 102, 610)), (.37, impact("Metal_heavy", 2, .73))))
    pair("Station", room(mix(foley("doorClose_2", .75), (.16, jet(1.02, 189, 2090, .16))), .52),
         mix(arc(.089), (.12, .34*shape(air(.62, 420, 3100), .04, 2)),
             (.16, .11*shape(tone(.29, 810, 690, bite=1.4), .04, 9)), (.58, .76*arc(.091))))

    def call(length, base, rise):
        t = time(length)
        freq = base + rise*np.sin(np.pi*t/length) + 28*np.sin(49*t)
        phase = TAU*np.cumsum(freq)/RATE
        return shape(np.sin(phase)+.22*np.sin(phase*2.012), length*.23, .45, length*.61)
    grass = [foley(f"footstep_grass_{i:03}", s) for i, s in enumerate((.56, .94, 1.17, .81))]
    pair("Jungle", room(mix(call(.34, 728, 440), (.24, .65*call(.48, 560, 334))), .58, .46),
         mix(grass[0], (.14, grass[1]), (.23, grass[2]), (.33, .42*call(.26, 905, 390))))
    pair("Hills", mix(call(.18, 1408, 420), (.34, .75*call(.115, 1550, 210)),
                      (.49, .54*call(.19, 1259, 355))),
         mix(shape(air(1.21, 300, 2960), .37, .67, .82), (.15, grass[3]), (.37, .61*grass[0])))
    pair("Desert", mix(shape(air(1.38, 780, 6590), .45, .63, .9), .58*jet(.89, 140, 630, .32)),
         mix(*[(.014*i**1.55, impact("Tin_medium", i%5, 1.43, .12)*(.8-.064*i)) for i in range(11)]))

    fall = mix(*[(pos, impact("Mining", i, .63+i*.14)*(.98-i*.19))
                 for i, pos in enumerate((0, .12, .28, .53, .63))])
    pair("Mountain", room(mix(impact("Glass_medium", 1, .7), (.11, foley("creak1", 1.4, .49)),
                              (.24, .62*impact("Glass_light", 2, .82))), .81, .44), room(fall, .94, .51))
    pair("Underwater", room(mix(ping(663, 1.08, .02), (.48, .38*ping(660, .81, .02))), .62, .38),
         room(mix(call(1.62, 142, 92), .27*call(1.62, 287, 188)), .88, .67))
    pair("Caves", room(mix(shape(tone(.16, 493, 1120, bend=4), .002, 24),
                           (.34, .62*shape(tone(.19, 380, 870, bend=4), .003, 23))), 1.14, .89),
         room(mix(.78*fall, 1.4*jet(1.31, 55, 350, .075)), 1.22, .74))
    pair("Ruins", mix(arc(.19), (.25, .79*arc(.06)), (.4, arc(.38)), (.58, .77*impact("Plate_light", 2))),
         room(mix(foley("creak3", .66, .85), (.51, impact("Plate_heavy", 3, .63))), .67, .43))
    pair("City", shape(air(1.32, 145, 1060)+.28*tone(1.32, 346, 139, bite=.6), .59, 0, .73),
         mix(shape(air(1.52, 90, 660), .76, 0, .76), (.39, .17*call(.45, 370, -13)),
             (.39, .12*call(.43, 462, -17))))


def reactions():
    for i, suffix in enumerate(("", "2")):
        render("Spot"+suffix, mix(impact("Generic_light", i, 1.48, .081),
                                  .38*shape(tone(.084, 508+i*118, 720, bite=.66), .013, 16),
                                  (.094, .26*shape(tone(.115, 790, 1170-i*204, bite=.53), .009, 19))))
        t = time(.286)
        jaw = tone(.286, 213+i*43, 68, bend=1.6, bite=1.13) + .63*air(.286, 192, 1250)
        render("Snarl"+suffix, mix(shape(jaw*(.68+.31*np.sin(TAU*(26*t-29*t*t))), .022, 8, .08),
                                   (.024, .53*foley("creak1", 2.14, .21))))
        render("Sputter"+suffix, mix(*[(pos, mix(.52*arc(.071), .21*impact("Metal_light", j, 1.35, .094),
                                                 .24*shape(tone(.12, 171, 61, bite=1.37), .002, 22)))
                                         for j, pos in enumerate((0, .074+i*.043, .236-i*.032))]))
        render("BreakLight"+suffix, mix(.56*punch(121, .17), .73*arc(.148),
                                        impact("Tin_medium", i, 1.36, .23), (.043, foley("handleCoins", 1.46, .28))))
        render("BreakHeavy"+suffix, mix(.9*punch(49, .5), impact("Metal_heavy", i, .57),
                                        (.086, impact("Plate_heavy", i+2, .61)),
                                        (.21, .54*impact("Mining", i, .65)), 1.5*jet(.85, 48, 820, .06)))
        render("BreakCrystal"+suffix, mix(.62*punch(72, .31), impact("Glass_heavy", i, .75),
                                          (.052, .58*impact("Mining", i, 1.38)),
                                          (.12, .29*steel(628+i*44, .56))))

    # Short mechanical signatures beneath the arena alarm. Keep clear of the
    # first charge and never use Iva's knock pattern or a warning tick.
    render("KeeperDrive", mix(foley("metalLatch", .58), (.12, impact("Metal_heavy", 1, .48)),
                              (.16, 1.2*jet(.64, 80, 870))))
    render("FangDrive", mix(impact("Glass_light", 3, .57), .52*steel(381, .7),
                            .25*shape(tone(.56, 1380, 378, bite=.13), .052, 5)))
    render("SporeDrive", mix(foley("creak1", .73, .6), (.17, .67*foley("creak3", .9, .62)),
                             .46*shape(tone(.72, 76, 126, bite=1), .19, 2, .34)))
    render("SunDrive", mix(arc(.36), .49*shape(tone(.69, 86, 196, bite=1.68), .09, 2.5, .31),
                           (.26, .78*jet(.48, 160, 1700))))
    render("HollowDrive", shape(tone(.76, 189, 82, bite=.64)+tone(.76, 197, 91, bite=.74), .086, 2, .3))
    render("CrownDrive", mix(.59*steel(186, .73), impact("Plate_heavy", 1, .62),
                             (.14, .39*steel(278, .61)), (.21, .74*arc(.46)), (.28, .31*steel(374, .49))))


def shells():
    for i, suffix in enumerate(("", "2", "3")):
        # A common short impulse, then different resonances in the shell.
        thud = punch(108+i*8, .16)
        render("HitPlate"+suffix, mix(.81*thud, impact("Plate_heavy", i, .76, .17),
                                      .37*steel(185+i*13, .24), (.023, .53*impact("Metal_medium", i, .84))))
        render("HitCrystal"+suffix, mix(.51*thud, impact("Glass_light", i, 1.08, .16),
                                        .31*ping(1084+i*65, .26), (.017, .26*ping(1615+i*82, .19))))
        render("HitBloom"+suffix, mix(.57*thud, impact("Punch_medium", i, .94),
                                      (.009, .67*foley("cloth"+str(i+1), 1.37, .18)),
                                      (.028, .6*jet(.2, 350, 2100, .013))))
        if i < 2:
            chips = [(.095+.026*j**1.48+rng.uniform(0, .028),
                      (.64-.041*j)*impact(("Tin_medium", "Mining", "Plate_light")[j%3],
                                          (j+i)%5, rng.uniform(.71, 1.58), .135)) for j in range(10)]
            render("Debris"+suffix, room(mix(punch(48+i*5, .58), 1.27*jet(.72, 46, 470, .039),
                                              .25*ping(144, .31, .48), *chips), .32, .19))
    render("Crack", mix(.62*punch(69, .32), impact("Plate_heavy", 1, .63),
                        (.024, impact("Plank_medium", 4, .82)), (.052, .73*impact("Mining", 2, 1.07)),
                        (.139, .42*impact("Metal_light", 4, .71))))
    # A split transient with a short rising overtone reads on small speakers.
    render("Critical", mix(punch(94, .24), (.023, .85*foley("drawKnife2", 1.67, .16)),
                           (.041, .38*shape(tone(.14, 490, 984, bite=.35), .012, 18)),
                           (.058, .23*ping(1480, .19, .07))))


def weapons():
    # The original six mineral launches remain on their signature attacks.
    # Short directional tails answer them from the far end of each stroke.
    def sweep(length, start, end, high):
        return mix(shape(air(length, 193, high), length*.24, 1, length*.62),
                   .26*shape(tone(length, start, end, bite=.28), .015, 5, length*.39))

    render("Ignite", mix(foley("metalClick", 1.31, .13), (.015, jet(.28, 90, 1250, .04)), .47*arc(.11)))
    render("Mortar", mix(impact("Metal_heavy", 4, .66, .22), .87*punch(73, .26),
                         (.025, jet(.31, 260, 2400, .01))))
    render("MortarAir", sweep(.25, 620, 192, 2170))
    render("MortarBurst", room(mix(punch(57, .49), 1.87*jet(.61, 52, 1020, .004),
                                   (.021, impact("Mining", 0, .72)), (.064, .72*arc(.35))), .34))
    render("Spores", mix(foley("clothBelt", .96, .2), jet(.26, 320, 2190, .041),
                         .21*shape(tone(.21, 162, 334), .007, 17)))
    render("BloomPop", mix(sweep(.17, 261, 630, 2800), (.111, .38*impact("Punch_medium", 2, 1.46)),
                           (.129, .31*foley("footstep_grass_001", 1.52, .16))))
    render("AcidSplash", mix(sweep(.15, 683, 170, 1730), (.084, .8*jet(.31, 980, 4700, .008)),
                             *[(.09+i*.024, .16*ping(335+137*i, .078)) for i in range(5)]))
    render("Wake", mix(jet(.33, 680, 4200, .025), .49*sweep(.25, 433, 129, 1670)))
    render("WakeDrop", mix(jet(.23, 330, 3300, .004), .16*shape(tone(.094, 260, 740), .003, 35)))
    render("IceTrail", mix(sweep(.15, 1430, 586, 4030), (.067, .47*impact("Glass_light", 4, 1.33, .155)),
                           (.092, .16*ping(1280, .22, .04))))
    render("Nova", room(mix(punch(90, .27), sweep(.46, 320, 980, 4390), (.04, .35*steel(325, .58)),
                           (.083, .53*impact("Glass_medium", 3, .83))), .33))
    render("Shatter", mix(impact("Glass_heavy", 1, .84), .53*punch(81, .19),
                          *[(i*.019, (.49-i*.047)*impact("Glass_light", i%5, .86+.11*i, .18)) for i in range(9)]))
    render("ChainArc", mix(arc(.14), (.052, .76*arc(.114)), (.087, .29*steel(371, .142))))
    render("Cannon", mix(impact("Plate_medium", 3, .95, .16), .76*punch(77, .24), .55*arc(.19)))
    render("BoltTrail", mix(sweep(.127, 1730, 281, 5260), (.069, .61*impact("Tin_medium", 1, .89, .104))))
    render("Discharge", mix(.62*punch(146, .21), arc(.115), (.036, .84*arc(.2)),
                            (.055, .29*shape(tone(.134, 718, 83, bite=1.4), .003, 19))))
    render("RayTrail", mix(sweep(.16, 1250, 632, 3490), (.052, .27*ping(1320, .28, .04))))
    render("Mark", mix(foley("metalClick", 1.26, .11), .32*ping(554, .28), (.064, .28*ping(830, .41))))
    render("Blades", mix(foley("knifeSlice2", 1.35, .25), .19*steel(581, .24), .77*jet(.24, 193, 2010)))
    render("BladeSweep", mix(sweep(.22, 907, 339, 4180), (.078, .43*foley("drawKnife1", 1.46, .17))))
    render("Sever", mix(foley("knifeSlice", .71, .24), .62*punch(66, .23), .29*ping(174, .38, .73)))
    render("VoidSlice", mix(sweep(.16, 700, 123, 1660), (.081, .72*impact("Punch_heavy", 1, .93))))
    render("Well", room(mix(jet(.18, 72, 841)[::-1], (.138, .79*punch(52, .46)),
                            .31*shape(tone(.59, 122, 83, bite=.91), .038, 4, .22)), .42))


def drive():
    t = time(4)
    whine = np.sin(TAU*156*t+.61*np.sin(TAU*41*t))
    render("Strain", (air(4, 77, 430)+.32*whine)*(.69+.19*np.sin(TAU*17*t)), True)
    render("Coils", .37*tone(4, 221, bite=.23)+.28*tone(4, 224)+air(4, 215, 1090), True)
    render("Unsteady", (air(4, 465, 3200)+.21*whine)*np.maximum(0, np.sin(TAU*13*t)+.53*air(4, 6, 31)), True)
    loose = air(4, 120, 470)*.08
    for j, pos in enumerate(np.arange(0, 3.9, .12)):
        put(loose, pos+rng.uniform(0, .061), impact("Tin_medium", j%5, rng.uniform(.7, 1.37), .092),
            rng.uniform(.11, .46))
    render("Rattle", loose, True)
    render("Combo", mix(.49*foley("metalLatch", 1.32, .15), (.035, .33*ping(440, .35, .08)),
                        (.118, .29*ping(659, .51, .04)), (.162, .19*ping(880, .34, .03))))


def ship_deck():
    # Keep the bays in mono. The listener rides past their fixed positions.
    t = time(7)
    pump = .69+.26*np.sin(TAU*1.4*t+.38*np.sin(TAU*.37*t))
    foundry = (air(7, 56, 245)+.21*tone(7, 94, bite=.54))*pump
    for i in range(12):
        put(foundry, rng.uniform(.05, 6.8), jet(.18, 630, 2090), .18)
    render("BayFoundry", foundry, True)
    render("BayAugments", .19*tone(7, 188, bite=.71)+air(7, 143, 710)*pump+.21*air(7, 940, 2430), True)
    render("BayBridge", .16*tone(7, 123)+.12*tone(7, 185)+air(7, 185, 645)+.12*air(7, 668, 1230), True)
    render("BaySystems", air(7, 64, 560)+.19*tone(7, 122, bite=.83)+.17*tone(7, 126)+.36*arc(7), True)
    render("BayHangar", air(7, 53, 253)+.33*air(7, 305, 1100)*pump+.11*tone(7, 205, bite=.51), True)
    render("Ratchet", room(mix(*[(.072*i, .63*impact("Metal_medium", i%5, 1.2, .084))
                                 for i in (0, 1, 2, 3, 7, 8)], (.69, foley("metalLatch", .67))), .49, .38))
    render("Welder", room(mix(arc(.35), (.43, .64*arc(.11)), (.68, .82*arc(.34)),
                              (.11, .31*jet(.82, 146, 970))), .41, .48))
    render("DockBot", room(mix(foley("creak3", 1.54, .42), (.064, .37*shape(tone(.49, 101, 363, bite=.7), .09, 1, .24)),
                               (.61, .33*ping(693, .14)), (.78, .26*ping(522, .23))), .43, .31))
    render("HullCreak", room(mix(foley("creak1", .43, 1.43, 1220), (.24, .62*foley("creak2", .57, 1.17, 1030)),
                                 .32*shape(tone(1.7, 78, 54, bite=.55), .28, .92, .77)), .86, .63))
    render("Hydraulic", mix(foley("metalLatch", .86), (.045, jet(.64, 270, 2350, .051)),
                            (.076, .58*foley("doorOpen_2", 1.33, .5, 1780)), (.39, .39*impact("Plate_medium", 4, .67))))
    render("Seal", mix(jet(.37, 460, 2710, .043), (.085, .79*foley("doorClose_3", .92, .32, 1620)),
                       (.24, .43*foley("metalClick", .71))))


def contact_accents():
    """Short layers for the physical contact, independent of the surface take."""
    # Use an independent noise stream so these can also be built in isolation.
    noise = np.random.default_rng(416)

    def hiss(seconds, lo, hi):
        return peak(band(noise.standard_normal(len(time(seconds))), lo, hi))

    # The shield releases in three falling intervals as its panels separate.
    drain = shape(tone(.29, 1130, 127, bend=2.3, bite=.37), .003, 11)
    render("ShieldBreak", mix(.29*drain, .44*steel(470, .17),
           (.032, .67*shape(hiss(.18, 2100, 8100), .002, 22)),
           (.055, .39*steel(312, .19)), (.095, .44*steel(182, .25)), (.077, .53*punch(88, .18))))
    # Suspension bottoms out, then the two stops return at slightly different times.
    render("Suspension", mix(punch(56, .31), .55*shape(hiss(.27, 61, 470), .002, 17),
           (.048, .26*steel(153, .15)), (.09, .19*steel(232, .13))))
    # A short, dry impact underneath the material-specific hit.
    render("Hammer", mix(.68*punch(94, .155), .56*shape(hiss(.125, 370, 3500), .0008, 45),
           (.008, .35*steel(207, .145))))


def check_clips():
    """Measure decoded assets, including any changes introduced by Vorbis."""
    clips = [*OUT.glob("*.wav"), *OUT.glob("*.ogg")]
    # A stereo patrol loop loses positional information. Keep ambience wide
    # and check both events per biome, even if a recording only plays one.
    required = {name + ".ogg" for name in (*AMBIENCE, "Turbulence", "Rotor", "Flutter", "Roll", "Servo")}
    required.update(f"Local{zone}{take}.wav" for zone in BIOMES for take in ("", "2"))
    required.update(f"Bay{bay}.ogg" for bay in BAYS)
    required.update(f"{name}.ogg" for name in ("Strain", "Coils", "Unsteady", "Rattle"))
    required.update(f"{name}.wav" for name in ("Ratchet", "Welder", "DockBot", "HullCreak", "Hydraulic", "Seal"))
    required.update(f"{name}.wav" for name in ("ShieldBreak", "Suspension", "Hammer"))
    required.update(f"Hit{material}{take}.wav" for material in ("Bloom", "Crystal", "Plate") for take in ("", "2", "3"))
    required.update(name + ".wav" for name in (
        "Crack", "Critical", "Debris", "Debris2", "Combo", "Ignite", "Mortar", "MortarAir", "MortarBurst",
        "Spores", "BloomPop", "AcidSplash", "Wake", "WakeDrop", "IceTrail", "Nova", "Shatter", "ChainArc",
        "Cannon", "BoltTrail", "Discharge", "RayTrail", "Mark", "Blades", "BladeSweep", "Sever", "VoidSlice", "Well"))
    missing = required.difference(path.name for path in clips)
    if missing:
        raise ValueError(f"Missing audio: {sorted(missing)}")
    for path in clips:
        y, rate = sf.read(path, always_2d=True)
        if rate != RATE or len(y) < .06*RATE or not np.isfinite(y).all() or not .1 < np.max(abs(y)) < 1:
            raise ValueError(f"Check sample rate, duration or level: {path}")
        if path.suffix == ".wav":
            if y.shape[1] != 1 or np.max(abs(y[[0, -1]])) > .001:
                raise ValueError(f"Expected a mono effect with silent ends: {path}")
        elif path.stem in ("OreRail", "Raid", "Wreck"):
            if y.shape != (8*RATE, 2):
                raise ValueError(f"Opening shots need eight seconds of stereo: {path}")
        elif y.shape[1] != (2 if path.stem in (*AMBIENCE, "Turbulence") else 1):
            raise ValueError(f"Wrong channel count for loop: {path}")
        elif np.max(abs(y[0]-y[-1])) > 4*np.std(np.diff(y, axis=0)):
            raise ValueError(f"Large step at loop seam: {path}")
    print(f"Checked {len(clips)} clips at {RATE} Hz.")


def preview(title, filename, takes):
    """Keep the relative levels of the Godot master-bus captures."""
    parts = []
    for folder, name, tail in takes:
        path = folder / f"smoke-sound-{name}.wav"
        y, rate = sf.read(path, always_2d=True)
        if y.shape[1] != 2 or len(y) < rate or not .03 < np.max(abs(y)) < .999:
            raise ValueError(f"Expected a clean stereo take: {path}")
        if rate != RATE:
            y = signal.resample_poly(y, RATE, rate, axis=0)
        if name.startswith("site-"):
            # The test waits for the next event, then records another 140 ticks.
            # Keep the event and a little of the preceding background.
            y = y[-round(2.85*RATE):]
        if name.startswith("preset-"):
            # First two of ten passes: Industrial to the right, Station to
            # the left. Use the recorded clock, including on the dummy driver.
            y = y[:round(len(y)/5)]
        print(f"{sum(map(len, parts))/RATE:5.2f}s  {name}")
        ramp, fade = round((.08 if name.startswith(("site-", "preset-", "cover")) else .004)*RATE), round(tail*RATE)
        y[:ramp] *= np.linspace(0, 1, ramp)[:, None]
        y[-fade:] *= np.cos(np.linspace(0, np.pi/2, fade))[:, None]**2
        parts.extend([y, np.zeros((round(.23*RATE), 2))])
    target = OUT.parents[1] / f"docs/audio/{filename}.mp3"
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "f32le", "-ar", str(RATE), "-ac", "2",
                    "-i", "-", "-c:a", "libmp3lame", "-q:a", "0",
                    "-metadata", f"title=Rust Grind Galaxy | {title}",
                    "-metadata", "album=Rust Grind Galaxy",
                    "-metadata", "comment=Recorded from Godot. Foley includes CC0 sounds by Kenney.",
                    str(target)], input=np.vstack(parts).astype("<f4").tobytes(), check=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--check", action="store_true", help="Validate existing sounds without rerendering")
    mode.add_argument("--contacts", action="store_true", help="Build only the three synthesized contact layers")
    mode.add_argument("--contact-preview", type=Path, metavar="DIR", help="Encode the MixSmoke --contacts recording")
    mode.add_argument("--preview", type=Path, metavar="DIR", help="Build the MP3 from AudioSmoke recordings")
    mode.add_argument("--space", type=Path, metavar="DIR", help="Build the MP3 from AcousticsSmoke recordings")
    mode.add_argument("--field", type=Path, nargs=2, metavar=("BEFORE", "AFTER"), help="Build a FieldAudioSmoke comparison")
    mode.add_argument("--mix", type=Path, nargs=2, metavar=("BEFORE", "AFTER"), help="Build the MixSmoke comparison")
    mode.add_argument("--presets", type=Path, metavar="DIR", help="Compare MixSmoke --long-mix listening presets")
    mode.add_argument("--compare", type=Path, nargs=2, metavar=("BEFORE", "AFTER"), help="Compare two AudioSmoke rides")
    args = parser.parse_args()
    if args.contact_preview:
        preview("Landing, strikes, shield and hull", "Contacts", [(args.contact_preview, "contacts", .14)])
    elif args.preview:
        preview("Sound check", "SoundCheck", [(args.preview, name, fade) for name, fade in
                (("radio", .06), ("opening", .1), ("ride", .32), ("keeper", .33))])
    elif args.space:
        preview("Patrols, reflections and cover", "SpaceCheck", [(args.space, name, .16) for name in
                ("rotor", "wings", "Step", "Skitter", "Desert", "Station", "Mountain", "Underwater", "Caves", "cover")])
    elif args.field:
        before, after = args.field
        preview("On the mountain: before and after, then individual sounds", "FieldCheck",
                [(before, "encounter", .19), (after, "encounter", .19)] +
                [(after, name, .18) for name in ("surfaces", "joints", "pass", "breaks", "guardians",
                                               "site-Station", "site-Jungle", "site-Underwater", "site-Caves")])
    elif args.mix:
        before, after = args.mix
        preview("Weapons and ship: before and after, then individual sounds", "DeckCheck",
                [(folder, name, .15) for name in ("duel", "bays") for folder in (before, after)] +
                [(after, name, .15) for name in ("armor", "climb", "weapons")])
    elif args.presets:
        preview("Listening presets: Balanced, Immersive, Headphones, Night mode, Combat focus", "PresetCheck",
                [(args.presets, f"preset-{i}", .16) for i in range(5)])
    elif args.compare:
        preview("Starter ride: before and after", "MixComparison", [(folder, "ride", .32) for folder in args.compare])
    else:
        if args.contacts:
            contact_accents()
        elif not args.check:
            rides()
            combat()
            terminals()
            dialogue()
            loops()
            ambience()
            opening()
            machinery()
            patrols()
            board_contact()
            landmarks()
            reactions()
            shells()
            weapons()
            drive()
            ship_deck()
            contact_accents()
        check_clips()
