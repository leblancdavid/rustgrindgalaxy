"""Run the headless offense benchmark or summarize an existing trial CSV."""
import argparse
import csv
import math
import os
import subprocess
from dataclasses import dataclass
from itertools import product
from pathlib import Path
from statistics import mean


ROOT = Path(__file__).resolve().parents[1]
SLOTS = ("Start", "During", "Complete")
UNITS = {"damage": "HP", "priority": "Priority HP", "kills": "Kills", "delay": "Pixels held back"}
COMPETITIVE = 0.85
ORIGINAL_COUNT = 32


def run(godot, center, execution=False, positioning=False):
    frames = 6500000 if positioning else 5000000 if execution else 1000000
    command = [godot, "--headless", "--fixed-fps", "60", "--quit-after", str(frames),
               "--script", "res://tools/OffenseBenchmark.gd", "--", "--mission-smoke", "--campaign"]
    if center:
        command.append("--center")
    if execution:
        command.append("--execution")
    if positioning:
        command.append("--positioning")
    lines = []
    with subprocess.Popen(command, cwd=ROOT, stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                          encoding="utf-8", errors="replace") as process:
        for line in process.stdout:
            print(line, end="", flush=True)
            lines.append(line.strip())
            if "SCRIPT ERROR:" in line:
                # A failed GDScript assertion can leave the tree idling for millions of frames.
                process.terminate()
    errors = ("ERROR:", "Assertion failed", "leaked at exit")
    if (process.returncode or "OFFENSE BENCHMARK PASSED" not in lines or
            any(error in line for line in lines for error in errors)):
        raise SystemExit("Godot benchmark failed. Check the build and the engine log above.")
    return Path(next(line for line in lines if line.endswith(".csv")))


def read_trials(path):
    with path.open(encoding="utf-8-sig", newline="") as source:
        rows = list(csv.DictReader(source))
    if not rows or any(int(row["expected_rows"]) != len(rows) for row in rows):
        raise ValueError("Incomplete sweep")
    return rows


def load(path):
    cases, trials, controls = {}, {}, {}
    rows = read_trials(path)
    for row in rows:
        case = row["case"]
        setup = (row["description"], UNITS[row["goal"]], int(row["frames"]))
        key = (case, row["slot"], int(row["shift"]))
        ability = row["ability"]
        score, control = float(row["score"]), float(row["control"])
        if cases.setdefault(case, setup) != setup or controls.setdefault(key, control) != control:
            raise ValueError(f"Inconsistent setup or control: {key}")
        if not math.isfinite(score) or not math.isfinite(control) or ability in trials.setdefault(key, {}):
            raise ValueError(f"Invalid or duplicate measurement: {key} {ability}")
        trials[key][ability] = score
    shifts = sorted({shift for _, _, shift in trials})
    abilities = list(next(iter(trials.values())))
    if (shifts not in ([0], [-8, 0, 8]) or set(trials) != set(product(cases, SLOTS, shifts))
            or any(set(values) != set(abilities) for values in trials.values())):
        raise ValueError("Every attack must face the same cases, triggers and offsets")
    return cases, abilities, shifts, trials


def name(ability):
    return ability.replace("_", " ").title()


def listing(values):
    return ", ".join(values) or "—"


def table(lines, headers, rows):
    lines.append("| " + " | ".join(headers) + " |")
    lines.append("|" + "---|" * len(headers))
    lines.extend("| " + " | ".join(row) + " |" for row in rows)
    lines.append("")


def cohort_rows(cases, abilities, strong, solo):
    pairs = list(product(SLOTS, abilities))
    for label, group in [("Original", cases[:ORIGINAL_COUNT]), ("Added", cases[ORIGINAL_COUNT:]), ("All", cases)]:
        good, led = [sum(any(metric[c, s, a] for c in group) for s, a in pairs) for metric in (strong, solo)]
        yield [label, str(len(group)), str(good), str(led),
               *(str(sum(any(solo[c, s, a] for c in group) for a in abilities)) for s in SLOTS)]


def report(path, in_docs=False):
    with path.open(encoding="utf-8-sig", newline="") as source:
        header = next(csv.reader(source), [])
    if "approach" in header:
        return positioning_report(path, in_docs)
    if "outcome" in header:
        return execution_report(path, in_docs)
    cases, abilities, shifts, trials = load(path)
    strong, solo, weak, cells = {}, {}, {}, {}
    unanswered = []
    for case, slot in product(cases, SLOTS):
        samples = [trials[case, slot, x] for x in shifts]
        best = [max(sample.values()) for sample in samples]
        if min(best) <= 0:
            unanswered.append(f"{case} ({slot})")
        for ability in abilities:
            key = case, slot, ability
            scores = [s[ability] for s in samples]
            close = [top > 0 and value >= top * COMPETITIVE for value, top in zip(scores, best)]
            strong[key] = all(close)
            solo[key] = strong[key] and all(
                s[ability] > value for s in samples for other, value in s.items() if other != ability)
            weak[key] = all(top > 0 and value < top / 2 for value, top in zip(scores, best))
            number = f"{mean(scores):.1f}".removesuffix(".0") if any(scores) else "·"
            mark = "**" if all(close) else "*" if any(close) else ""
            cells[key] = f"{mark}{number}{mark}"

    guide = ("[Method and rerun instructions](SIMULATION.md#situational-benchmark)" if in_docs else
             "See `docs/SIMULATION.md` for the method and rerun instructions")
    positions = "1 position" if len(shifts) == 1 else f"{len(shifts)} positions"
    lines = ["# Offensive ability coverage", "",
             f"{len(abilities)} attacks × {len(cases)} encounters × 3 triggers × {positions} "
             f"= **{len(abilities) * len(trials):,} comparisons** with an empty socket. "
             f"All use one Nose grab at 100 output. {guide}.", ""]
    if in_docs:
        lines += ["Check [how precisely to line up each attack](OFFENSE_POSITIONING.md) and "
                  "[how much time the rider has to land](OFFENSE_EXECUTION.md) before tuning damage. "
                  "The controlled encounters below give the rider extended airtime and protection from hits.", ""]
    lines += ["[Review flags](#review-flags) · [Encounters](#encounters) · "
              "[Start](#start) · [During](#during) · [Complete](#complete)", ""]
    if len(cases) > ORIGINAL_COUNT:
        lines += ["## What the extra encounters change", "",
                  "Counts cover attack and trigger combinations with at least one competitive result or outright "
                  "lead in each set. The last three columns split outright leads by trigger.", ""]
        table(lines, ["Set", "Cases", "Competitive", "Led outright", "Start", "During", "Complete"],
              cohort_rows(list(cases), abilities, strong, solo))
        for s, a in product(SLOTS, abilities):
            wins = [c for c in cases if solo[c, s, a]]
            if wins and wins[0] not in list(cases)[:ORIGINAL_COUNT]:
                lines += [f"First outright lead for **{name(a)} ({s})**: {listing(wins)}.", ""]
    lines += ["## Where each attack competes", "",
              f"Each entry reached at least {COMPETITIVE:.0%} of the best result for that encounter and trigger "
              "at **every** tested position. **Bold names** led outright at every position. "
              f"Weak counts how many of the {len(cases) * len(SLOTS)} encounter/trigger pairs scored below "
              "half the leader at every position. These cases have no campaign frequency weights.", ""]
    if len(shifts) == 1:
        lines.extend(["> Center-only preview. This run cannot measure sensitivity to position.", ""])
    overview, missing, shared, overlaps = [], [], [], []
    coverage = {slot: {} for slot in SLOTS}
    no_win = {slot: [] for slot in SLOTS}
    for ability in abilities:
        row = [name(ability)]
        for slot in SLOTS:
            good = [case for case in cases if strong[case, slot, ability]]
            row.append(listing(f"**{c}**" if solo[c, slot, ability] else c for c in good))
            coverage[slot][name(ability)] = len(good)
            if good and not any(solo[c, slot, ability] for c in good):
                no_win[slot].append(name(ability))
            samples = [trials[c, slot, x] for c, x in product(cases, shifts)]
            rivals = [name(b) for b in abilities if b != ability
                      and all(s[b] >= s[ability] for s in samples)
                      and any(s[b] > s[ability] for s in samples)]
            if rivals:
                overlaps.append([name(ability), slot, listing(rivals)])
        if not any(strong[c, s, ability] for c, s in product(cases, SLOTS)):
            missing.append(name(ability))
        elif not any(solo[c, s, ability] for c, s in product(cases, SLOTS)):
            shared.append(name(ability))
        row.append(str(sum(weak[c, s, ability] for c, s in product(cases, SLOTS))))
        overview.append(row)
    table(lines, ["Attack", *SLOTS, "Weak"], overview)
    competitive = len(abilities) - len(missing)
    pairs = sum(n > 0 for counts in coverage.values() for n in counts.values())
    wins = pairs - sum(len(names) for names in no_win.values())
    lines += ["## Review flags", "",
              f"**{competitive} of {len(abilities)}** attacks were competitive in at least one case. "
              f"**{competitive - len(shared)}** led outright in at least one case at every tested position. "
              f"Across triggers, **{pairs} of {len(abilities) * len(SLOTS)}** attack and trigger combinations "
              f"were competitive and **{wins}** led outright at least once. "
              "The encounters deliberately test specialist setups. Check how often these arise on real rides.", ""]
    if missing:
        lines.append(f"- No competitive encounter on any trigger: {listing(missing)}")
    if shared:
        lines.append(f"- Competitive, but never the sole leader across positions: {listing(shared)}")
    if unanswered:
        lines.append(f"- No positive result at one or more positions: {listing(unanswered)}")
    if missing or shared or unanswered:
        lines.append("")
    breadth = []
    for slot, counts in coverage.items():
        most = max(counts.values())
        leaders = listing(a for a, n in counts.items() if n == most and most > 0)
        breadth.append([slot, leaders, f"{most} / {len(cases)}", listing(a for a, n in counts.items() if n == 0),
                        listing(no_win[slot])])
    table(lines, ["Trigger", "Widest coverage", "Competitive cases", "No competitive case",
                  "Competitive without an outright lead"], breadth)
    if overlaps:
        lines.extend(["The alternatives below matched or beat the listed attack on every individual primary "
                      "score for that trigger and beat it at least once. Check missing situations, setup costs, "
                      "timing and secondary effects before changing damage.", ""])
        table(lines, ["Attack", "Trigger", "Alternatives to compare"], overlaps)
    else:
        lines.extend(["No attack was outperformed by the same alternative across an entire trigger. "
                      "This check allows ties but requires the alternative to win at least once.", ""])
    lines.extend(["## Encounters", "", "Time starts at input. HP counts health removed, capped at remaining "
                  "health. Scores subtract the empty socket, including its follow-up when applicable.", ""])
    table(lines, ["Case", "Seconds", "Goal", "Setup"],
          ([c, f"{frames / 60:.2f}", unit, label] for c, (label, unit, frames) in cases.items()))
    lines += ["## Scores", "", "Mean score across positions, in the units above. **Bold** reached the "
              "competitive threshold at every position, *italics* at some positions. A dot means zero "
              "at every position. Compare attacks within one column and trigger.", ""]
    for slot in SLOTS:
        lines.extend([f"### {slot}", ""])
        for i in range(0, len(cases), 8):
            group = list(cases)[i:i + 8]
            table(lines, ["Attack", *group],
                  ([name(a), *(cells[c, slot, a] for c in group)] for a in abilities))
    return "\n".join(lines)


# The target duration is chosen once for an encounter. A rider cannot pick
# the better hold after seeing the timing error or the enemy's position.
PLANS = {"Start": (3,), "During": (38, 49), "Complete": (3,)}
PRESSES = (1, 5, 9)
HITS = (12, 24)


def variations(shifts, plan):
    holds = (plan,) if plan == 3 else (plan - 4, plan, plan + 4)
    return product(shifts, PRESSES, holds)


@dataclass(frozen=True)
class Attempt:
    score: float
    outcome: str

    @property
    def landed(self):
        return self.score if self.outcome == "landed" else 0


def load_execution(path):
    cases, trials, controls = {}, {}, {}
    for row in read_trials(path):
        case, ability = row["case"], row["ability"]
        setup = (row["description"], UNITS[row["goal"]], int(row["frames"]), int(row["charge"]))
        key = (case, row["slot"], *(int(row[k]) for k in ("shift", "press", "hold", "hit")))
        score, control = float(row["score"]), float(row["control"])
        outcome = row["outcome"]
        if cases.setdefault(case, setup) != setup or controls.setdefault(key, control) != control:
            raise ValueError(f"Inconsistent setup or control: {key}")
        if (not math.isfinite(score) or not math.isfinite(control) or ability in trials.setdefault(key, {})
                or not int(row["press"]) < int(row["touchdown"]) <= int(row["frames"])
                or outcome not in ("landed", "crash", "interrupted") or (outcome == "interrupted" and not key[-1])):
            raise ValueError(f"Invalid or duplicate jump: {key} {ability}")
        trials[key][ability] = Attempt(score, outcome)
    shifts = sorted({key[2] for key in trials})
    abilities = list(next(iter(trials.values())))
    expected = set()
    for case, slot in product(cases, SLOTS):
        for plan in PLANS[slot]:
            expected.update((case, slot, *v, 0) for v in variations(shifts, plan))
            expected.update((case, slot, 0, 5, plan, hit) for hit in HITS)
    if (shifts not in ([0], [-24, 0, 24]) or set(trials) != expected
            or any(set(values) != set(abilities) for values in trials.values())):
        raise ValueError("Every attack needs the full timing grid and matching projectile impacts")
    return cases, abilities, shifts, trials


@dataclass(frozen=True)
class JumpResult:
    peak: float
    raw_peak: float
    plan: int
    raw: float
    landed: float
    near_peak: int


def jump_result(trials, shifts, case, slot, ability):
    plans = {plan: [trials[(case, slot, *v, 0)][ability] for v in variations(shifts, plan)]
             for plan in PLANS[slot]}
    attempts = [t for group in plans.values() for t in group]
    peak = max(t.landed for t in attempts)
    best = max(plans, key=lambda plan: mean(t.landed for t in plans[plan]))
    group = plans[best]
    return JumpResult(peak, max(t.score for t in attempts), best,
                      mean(t.score for t in group), mean(t.landed for t in group),
                      sum(t.landed >= peak * COMPETITIVE > 0 for t in attempts))


def number(value):
    return f"{value:.1f}".removesuffix(".0")


def release_windows(lines, cases, trials):
    outcomes = {}
    for (case, slot, _, press, hold, hit), attacks in trials.items():
        if slot == "During" and hit == 0:
            charge = cases[case][3]
            outcomes.setdefault((charge, press, hold), set()).update(t.outcome for t in attacks.values())
    holds = sorted({h for _, _, h in outcomes})
    lines += ["## Release windows", "",
              "Each column is a hold duration in frames. **Yes** means every matching grab landed, "
              "including attacks that missed. No projectile hits are included. These are sampled durations.", ""]
    rows = []
    for charge in sorted({q for q, _, _ in outcomes}, reverse=True):
        for press in PRESSES:
            row = [str(charge), str(press)]
            for hold in holds:
                seen = outcomes[charge, press, hold]
                row.append("Yes" if seen == {"landed"} else "No" if "landed" not in seen else "Mixed")
            rows.append(row)
    table(lines, ["Charge", "Press after takeoff", *map(str, holds)], rows)


def impact_rows(cases, abilities, trials):
    for slot in SLOTS:
        for plan in PLANS[slot]:
            for hit in HITS:
                pairs = [(trials[c, slot, 0, 5, plan, 0][a], trials[c, slot, 0, 5, plan, hit][a])
                         for c, a in product(cases, abilities)]
                pairs = [(base.score, shot) for base, shot in pairs if base.landed > 0]
                yield [slot, str(plan), str(hit), str(len(pairs)),
                       str(sum(t.outcome == "interrupted" for _, t in pairs)),
                       str(sum(t.score <= 0 for _, t in pairs)),
                       str(sum(t.score >= COMPETITIVE * score for score, t in pairs))]


def execution_report(path, in_docs):
    cases, abilities, shifts, trials = load_execution(path)
    results = {(c, s, a): jump_result(trials, shifts, c, s, a) for c, s, a in product(cases, SLOTS, abilities)}
    changes, cells = [], {}
    for c, s in product(cases, SLOTS):
        row = {a: results[c, s, a] for a in abilities}
        peak = max(r.peak for r in row.values())
        landed = max(r.landed for r in row.values())
        precise = [a for a, r in row.items() if r.peak == peak]
        forgiving = [a for a, r in row.items() if r.landed == landed]
        if landed > 0 and set(precise).isdisjoint(forgiving):
            changes.append([c, s, listing(name(a) for a in precise), number(peak),
                            listing(number(row[a].landed) for a in precise),
                            listing(name(a) for a in forgiving), number(landed)])
        for a, r in row.items():
            mark = "**" if r.landed >= COMPETITIVE * landed > 0 else ""
            cells[c, s, a] = f"{number(r.peak)} / {mark}{number(r.landed)}{mark}" if r.peak > 0 else "·"

    lines = ["# Offensive abilities on a jump", "",
             f"**{len(changes)} of {len(cases) * len(SLOTS)}** encounter and trigger pairs had a different "
             "leader when we ranked attacks by average damage with a successful landing instead of peak damage. "
             "A tie that keeps any previous leader counts as unchanged.", "",
             f"{len(abilities)} attacks, {len(cases)} encounters, {len(abilities) * len(trials):,} comparisons and "
             f"{len(trials):,} empty grabs. Each attempt uses normal gravity, a flat deck and a 100-output Nose grab. "
             "The input variations have equal weight. They measure tolerance to mistakes; "
             "player success rates are unknown.", ""]
    if in_docs:
        lines += ["[Method](SIMULATION.md#execution-difficulty) · [Positioning](OFFENSE_POSITIONING.md) · "
                  "[Controlled encounters](OFFENSE_BALANCE.md) · "
                  "[Release windows](#release-windows) · [Hold timing](#hold-timing) · "
                  "[Incoming hits](#incoming-hits) · [All scores](#all-scores)", ""]
    if len(shifts) == 1:
        lines += ["> Center-only preview. This run varies timing without varying position.", ""]
    lines += ["- **Peak** is the highest net HP removed on any successful landing.",
              "- **Landed mean** gives a failed grab zero credit and divides by **all** attempts. "
              "For During, choose the hold with the higher landed mean for that attack and encounter. "
              "Ties favor the shorter hold.",
              "- Press 1, 5 or 9 frames after takeoff. Start and Complete use a three-frame tap. "
              "During aims for 38 or 49 frames, with release four frames early, on time or four frames late. "
              f"Horizontal offsets: {listing(str(x) for x in shifts)} px. Each frame is 1/60 s. "
              "Incoming hits are tested separately.", "",
              "## Changes in the lead", ""]
    if changes:
        table(lines, ["Encounter", "Trigger", "Peak leader", "Peak", "Its landed mean", "Mean leader", "Landed mean"],
              changes)
    else:
        lines += ["Every peak leader group included a leader on landed mean.", ""]

    release_windows(lines, cases, trials)
    crashes = [[case, slot, name(a), number(r.raw_peak)] for (case, slot, a), r in results.items()
               if r.raw_peak > 0 and r.peak == 0]
    if crashes:
        lines += ["These attacks dealt damage only on failed landings in the sampled inputs. "
                  "The game still applies those hits. Check the release window before changing damage.", ""]
        table(lines, ["Encounter", "Trigger", "Attack", "Highest damage on a failed grab"], crashes)
    size = sum(1 for plan in PLANS["During"] for _ in variations(shifts, plan))
    lines += ["## Hold timing", "",
              "For each held attack, the example is its highest peak in this grid. Ties use the first encounter. "
              f"**Near peak** counts successful attempts reaching {COMPETITIVE:.0%} of that attack’s peak across "
              f"all {size} input combinations. **Plan** is the target duration with the higher landed mean. "
              "**Raw mean** uses that same plan and keeps actual damage even when the rider crashes. "
              "The last three columns show actual HP at the center input with no hit or a hit 12 or 24 frames "
              "after pressing.", ""]
    held = []
    for a in abilities:
        case = max(cases, key=lambda c: results[c, "During", a].peak)
        r = results[case, "During", a]
        held.append([name(a), case, number(r.peak), f"{r.near_peak}/{size}", str(r.plan), number(r.raw), number(r.landed),
                     *(number(trials[case, "During", 0, 5, r.plan, hit][a].score) for hit in (0, *HITS))])
    table(lines, ["Attack", "Example", "Peak", "Near peak", "Plan", "Raw mean", "Landed mean", "No hit", "+12", "+24"],
          held)
    lines += ["## Incoming hits", "",
              "Only matched center attempts that scored and landed without a hit enter this table. Each receives "
              "a 10 HP projectile impact through the rider’s damage handler. Cancellation ends the grab. An attack "
              "can still deal damage after cancellation. The last two columns compare actual damage with the "
              "unhit attempt.", ""]
    table(lines, ["Trigger", "Hold", "Hit frame", "Pairs", "Canceled", "Lost all", f"Kept ≥{COMPETITIVE:.0%}"],
          impact_rows(cases, abilities, trials))
    lines += ["## Encounters", "", "Charge is in frames. Time runs from takeoff, including any delay before pressing. "
              "Targets have 200 HP unless specified. The follow-up’s own damage is subtracted.", ""]
    table(lines, ["Encounter", "Charge", "Seconds", "Goal", "Setup"],
          ([c, str(charge), f"{frames / 60:.2f}", unit, label] for c, (label, unit, frames, charge) in cases.items()))
    lines += ["## All scores", "", f"Peak / landed mean, in HP. **Bold** means at least {COMPETITIVE:.0%} "
              "of the best positive landed mean in that column and trigger. A dot means no positive score on a "
              "successful landing. The CSV also records damage on every failed attempt.", ""]
    for slot in SLOTS:
        lines += [f"### {slot}", ""]
        for i in range(0, len(cases), 8):
            group = list(cases)[i:i + 8]
            table(lines, ["Attack", *group], ([name(a), *(cells[c, slot, a] for c in group)] for a in abilities))
    return "\n".join(lines)


APPROACHES = ("Coast", "Wait", "Brake", "Low")
TRACKING = ("flamethrower", "chain_lightning")
STEP_PX = 15
ERRORS_PX = (0, 15, 30, 60)


def approach_name(route):
    return "Short hop" if route == "Low" else route


def load_positions(path):
    cases, profiles, trials = {}, {}, {}
    for r in read_trials(path):
        c, s, x, a, route = r["case"], r["slot"], int(r["shift"]), r["ability"], r["approach"]
        setup = r["description"], int(r["targets"]), int(r["frames"])
        profile = tuple(int(r[k]) for k in ("charge", "press", "hold", "touchdown", "landing_x"))
        damage, affected = int(r["damage"]), int(r["affected"])
        key = c, s, route, x
        if cases.setdefault(c, setup) != setup or profiles.setdefault((s, route), profile) != profile:
            raise ValueError(f"Changed target setup or rider path: {key}")
        if (a in trials.setdefault(key, {}) or r["outcome"] != "landed" or float(r["control"]) != 0
                or r["goal"] != "damage" or damage != float(r["score"]) or not 0 <= int(r["damage_300ms"]) <= damage
                or not 0 <= int(r["targets_hit"]) <= affected <= setup[1]
                or (damage > 0) != (int(r["targets_hit"]) > 0)):
            raise ValueError(f"Invalid or duplicate positioning trial: {key} {a}")
        trials[key][a] = damage, affected
    distances = sorted({x for _, _, _, x in trials})
    abilities = list(next(iter(trials.values())))
    if (distances not in ([150], list(range(0, 301, STEP_PX))) or not set(TRACKING).issubset(abilities)
            or set(trials) != set(product(cases, SLOTS, APPROACHES, distances))
            or any(set(group) != set(abilities) for group in trials.values())):
        raise ValueError("Every attack needs matching approaches and takeoff distances")
    return cases, profiles, abilities, distances, trials


def intervals(values):
    """Preserve separate hit windows, such as takeoff and descent contacts."""
    spans = []
    for x in values:
        if spans and spans[-1][1] + STEP_PX == x:
            spans[-1][1] = x
        else:
            spans.append([x, x])
    return listing(str(lo) if lo == hi else f"{lo}–{hi}" for lo, hi in spans)


@dataclass(frozen=True)
class PositionResult:
    coast_hits: list
    reachable: int
    strong: int
    coast_mean: float
    damage_by_error: dict
    route: str
    center: int

    @property
    def planned(self):
        # The center-only preview has just one takeoff distance.
        return self.damage_by_error.get(30, self.damage_by_error[0])


def best_band(paths, distances, width):
    # One approach for the entire band. Optimizing independently at each
    # point would give the rider perfect information about the placement error.
    bands = ((mean(damage for damage, _ in samples[i:i + width]), route, distances[i + width // 2])
             for route, samples in paths.items() for i in range(len(distances) - width + 1))
    return max(bands, key=lambda band: band[0])


def position_result(paths, distances):
    plans = {}
    for error in ERRORS_PX:
        width = 2 * (error // STEP_PX) + 1
        if width <= len(distances):
            plans[error] = best_band(paths, distances, width)
    _, route, center = plans.get(30, plans[0])
    peak = plans[0][0]
    coast = paths["Coast"]
    return PositionResult(
        [x for x, (_, affected) in zip(distances, coast) if affected],
        sum(any(affected for _, affected in column) for column in zip(*paths.values())),
        sum(damage >= COMPETITIVE * peak > 0 for damage, _ in coast),
        mean(damage for damage, _ in coast), {e: plan[0] for e, plan in plans.items()}, route, center)


def reward_rows(results, cases, abilities, distances):
    # Require a real miss on the default line. Give the two tracking attacks
    # their own best approaches before comparing against a closer alternative.
    for a, s, c in product(abilities, SLOTS, cases):
        r = results[c, s, a]
        if len(r.coast_hits) == len(distances):
            continue
        gains = [hp - max(results[c, s, b].damage_by_error[e] for b in TRACKING)
                 for e, hp in r.damage_by_error.items()]
        if max(gains) > 0:
            yield [name(a), s, c, *(f"**+{number(g)}**" if g > 0 else number(g) for g in gains)]


def position_leaders(results, cases, abilities):
    def best(scores):
        top = max(scores.values())
        winners = [a for a, score in scores.items() if score == top]
        return winners, f"{listing(name(a) for a in winners)} {number(top)}"

    changes = dict.fromkeys(ERRORS_PX, 0)
    rows = []
    for c, s in product(cases, SLOTS):
        group = {a: results[c, s, a] for a in abilities}
        coast, label = best({a: r.coast_mean for a, r in group.items()})
        for error in ERRORS_PX:
            winners, _ = best({a: r.damage_by_error[error] for a, r in group.items()})
            if set(coast).isdisjoint(winners):
                changes[error] += 1
        planned = best({a: r.planned for a, r in group.items()})[1]
        reference = best({a: group[a].planned for a in TRACKING})[1]
        rows.append([c, s, label, planned, reference])
    return changes, rows


def positioning_report(path, in_docs):
    cases, profiles, abilities, distances, trials = load_positions(path)
    results = {}
    for case, slot, a in product(cases, SLOTS, abilities):
        paths = {route: [trials[case, slot, route, x][a] for x in distances] for route in APPROACHES}
        results[case, slot, a] = position_result(paths, distances)
    total = len(cases) * len(distances)
    preview = len(distances) == 1
    distance_label = "1 takeoff distance" if preview else f"{len(distances)} takeoff distances"
    lines = ["# How positioning affects offensive abilities", "",
             f"{len(abilities)} attacks × {len(SLOTS)} triggers × {len(cases)} target setups × "
             f"{distance_label} × {len(APPROACHES)} approaches = "
             f"**{len(abilities) * len(trials):,} comparisons** plus {len(trials):,} empty grabs. "
             "All use a 100-output Nose grab and land successfully.", ""]
    if not preview:
        changes, leaders = position_leaders(results, cases, abilities)
        lines += [f"Choosing the approach and takeoff distance changed the highest-damage attack in "
                  f"**{changes[30]} of {len(leaders)}** setup and trigger pairs with ±30 px of takeoff error, "
                  f"and **{changes[60]} of {len(leaders)}** with ±60 px. The comparison is against a full jump "
                  "with an early grab across all distances. A tie retaining any previous leader counts as unchanged.", "",
                  "[What lining up earns](#what-lining-up-earns) · [Leaders by setup](#leaders-by-setup)", ""]
    if in_docs:
        lines += ["[Method](SIMULATION.md#positioning-difficulty) · [Timing and interruptions](OFFENSE_EXECUTION.md) · "
                  "[Controlled encounters](OFFENSE_BALANCE.md) · "
                  "[Start](#start) · [During](#during) · [Complete](#complete)", ""]
    if preview:
        lines += ["> Preview at 150 px only. It cannot measure the width of the positioning window.", ""]
    lines += ["## How often the effect connects", "",
              f"Each trigger has **{total}** starting situations. The first number counts how many connect on a "
              "full jump with no steering and an early grab. The arrow shows the total reachable if the rider can "
              "choose any tested approach for each situation. A single number means no additional reach.", "",
              "A connection means at least one target lost HP or received chill or Judgment. The last three columns "
              f"count unsteered early grabs dealing at least {COMPETITIVE:.0%} of the attack’s own best damage for "
              "that setup and trigger across all approaches. An easy first hit can still be hard to maximize. "
              "Setup-only attacks earn connections but no damage credit.", ""]
    summary = []
    for a in abilities:
        contacts, strong = [], []
        for slot in SLOTS:
            group = [results[c, slot, a] for c in cases]
            coast = sum(len(r.coast_hits) for r in group)
            reachable = sum(r.reachable for r in group)
            contacts.append(str(coast) if coast == reachable else f"{coast} → {reachable}")
            strong.append(str(sum(r.strong for r in group)) if any(r.planned for r in group) else "—")
        summary.append([name(a), *contacts, *strong])
    table(lines, ["Attack", *SLOTS, *("Strong " + s for s in SLOTS)], summary)

    lines += ["## Approaches", "",
              "The rider takes off moving right at 225 px/s. Wait delays the press. Brake holds left for 15 frames "
              "after takeoff and right for 15 frames before landing. The short hop trades airtime for proximity to the deck. "
              "Durations are in 60 Hz frames. Start and Complete use a three-frame tap.", ""]
    table(lines, ["Approach", "Charge", "Press", "During hold", "Touchdown", "Travel (px)"],
          ([approach_name(route), *map(str, profiles["During", route])] for route in APPROACHES))
    table(lines, ["Setup", "Target at takeoff"], ([c, spec[0]] for c, spec in cases.items()))
    lines += ["Distances measure how far ahead the target or group center is at takeoff. The same rider jumps "
              "past fresh 200 HP targets. No follow-up, prior chill or incoming hit is supplied. "
              "These samples have equal weight; actual encounter frequencies are unknown.", ""]

    if not preview:
        lines += ["## What lining up earns", "",
                  "**Coast** averages all starting distances without steering. **Planned** takes the best mean "
                  "over five neighboring launch positions using one fixed approach. This leaves room for a "
                  "30 px error either way. The tracking reference is the higher planned score of Flamethrower "
                  "and Chain Lightning. Each attack gets the same choice of approaches.", "",
                  "The table shows **extra HP removed over the better tracking attack** at four levels of "
                  "takeoff precision. Each column chooses a fresh plan for every attack, including both references. "
                  "Exact uses the best single attempt. The other columns average 3, 5 or 9 neighboring distances, "
                  "including misses. A positive value that turns negative shows where accuracy changes the choice.", "",
                  "Rows require at least one miss on Coast and a damage advantage in at least one column. "
                  "Control, preparation and follow-up effects still matter for attacks outside this table.", ""]
        table(lines, ["Attack", "Trigger", "Setup", "Exact", *(f"±{e} px" for e in ERRORS_PX[1:])],
              reward_rows(results, cases, abilities, distances))
        lines += ["## Leaders by setup", "", "These scores are HP removed. Planned uses ±30 px of takeoff error.", ""]
        table(lines, ["Setup", "Trigger", "Coast leader (HP)", "Planned leader (HP)", "Tracking reference (HP)"], leaders)

    lines += ["## Takeoff distances by attack", "",
              "The first table for each trigger shows **where Coast connects** in pixels. A gap between ranges "
              "means the attack missed there. A dash means no effect. The grid samples every 15 px.", "",
              "The second shows **Coast → planned damage in HP**, the chosen approach and the distance to aim for. "
              + ("The preview compares Coast to the best approach at 150 px. " if preview else
                 "Coast includes misses across all distances. Planned damage averages the full ±30 px band. ")
              + "Ties use the first listed approach, then the shortest distance. "
              "**Bold** beats both tracking attacks on planned damage. A dash means no damage.", ""]
    for s in SLOTS:
        lines += [f"### {s}", ""]
        table(lines, ["Coast (px)", *cases],
              ([name(a), *(intervals(results[c, s, a].coast_hits) for c in cases)] for a in abilities))
        rows = []
        for a in abilities:
            row = [name(a)]
            for c in cases:
                r = results[c, s, a]
                mark = "**" if all(r.planned > results[c, s, b].planned for b in TRACKING) else ""
                cue = f"{approach_name(r.route)} {r.center}"
                scores = f"{number(r.coast_mean)} → {mark}{number(r.planned)}{mark}"
                row.append(f"{scores} · {cue}" if r.planned else "—")
            rows.append(row)
        table(lines, ["Coast → planned HP · approach and px", *cases], rows)
    return "\n".join(lines)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    source = parser.add_mutually_exclusive_group()
    source.add_argument("--godot", default=os.environ.get("GODOT", "godot"), help="Godot 4.6 .NET console executable")
    source.add_argument("--csv", type=Path, help="Read an existing CSV instead of running Godot")
    parser.add_argument("--center", action="store_true", help="Run only the middle position")
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--execution", action="store_true", help="Run normal-gravity jump and interruption trials")
    mode.add_argument("--positioning", action="store_true", help="Sweep takeoff distances, heights and approaches")
    parser.add_argument("-o", "--output", type=Path, help="Markdown destination (default: beside the CSV)")
    args = parser.parse_args()
    if args.csv and (args.center or args.execution or args.positioning):
        parser.error("Run options apply only to new runs; saved CSVs identify the test")
    csv_path = args.csv or run(args.godot, args.center, args.execution, args.positioning)
    destination = args.output or csv_path.with_suffix(".md")
    if destination.resolve() == csv_path.resolve():
        parser.error("The report would overwrite the trial data")
    destination.write_text(report(csv_path, destination.resolve().parent == ROOT / "docs"),
                           encoding="utf-8", newline="\n")
    print(f"Report: {destination}")
