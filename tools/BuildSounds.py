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
    # Share an oscillator family between the sisters. Each gesture specifies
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
    for kind in ("Ship", "Industrial", "Station", "Jungle", "Hills", "Desert", "Mountain",
                 "Underwater", "Caves", "Ruins", "City", "Rain", "Air"):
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


def check_clips():
    """Measure decoded assets, including any changes introduced by Vorbis."""
    clips = [*OUT.glob("*.wav"), *OUT.glob("*.ogg")]
    if not clips:
        raise ValueError(f"No clips in {OUT}")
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
        elif np.max(abs(y[0]-y[-1])) > 4*np.std(np.diff(y, axis=0)):
            raise ValueError(f"Large step at loop seam: {path}")
    print(f"Checked {len(clips)} clips at {RATE} Hz.")


def preview(folder):
    """Keep the relative levels of all four AudioSmoke master-bus captures."""
    parts = []
    for name, tail in (("radio", .06), ("opening", .1), ("ride", .32), ("keeper", .33)):
        path = folder / f"smoke-sound-{name}.wav"
        y, rate = sf.read(path, always_2d=True)
        if y.shape[1] != 2 or len(y) < rate or not .03 < np.max(abs(y)) < .999:
            raise ValueError(f"Expected a clean stereo take: {path}")
        if rate != RATE:
            y = signal.resample_poly(y, RATE, rate, axis=0)
        print(f"{sum(map(len, parts))/RATE:5.2f}s  {name}")
        ramp, fade = round(.004*RATE), round(tail*RATE)
        y[:ramp] *= np.linspace(0, 1, ramp)[:, None]
        y[-fade:] *= np.cos(np.linspace(0, np.pi/2, fade))[:, None]**2
        parts.extend([y, np.zeros((round(.23*RATE), 2))])
    target = OUT.parents[1] / "docs/audio/SoundCheck.mp3"
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "f32le", "-ar", str(RATE), "-ac", "2",
                    "-i", "-", "-c:a", "libmp3lame", "-q:a", "0",
                    "-metadata", "title=Rust Grind Galaxy | Sound check",
                    "-metadata", "album=Rust Grind Galaxy",
                    "-metadata", "comment=Radio / Ore Rail / Extraction / Scrap Keeper. Recorded from Godot. Foley includes CC0 sounds by Kenney.",
                    str(target)], input=np.vstack(parts).astype("<f4").tobytes(), check=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--check", action="store_true", help="Validate existing sounds without rerendering")
    mode.add_argument("--preview", type=Path, metavar="DIR", help="Build the MP3 from AudioSmoke recordings")
    args = parser.parse_args()
    if args.preview:
        preview(args.preview)
    else:
        if not args.check:
            rides()
            combat()
            terminals()
            dialogue()
            loops()
            ambience()
            opening()
            machinery()
        check_clips()
