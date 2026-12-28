"""Fast checks for jump and positioning scores without launching Godot."""
import unittest

from OffenseReport import (Attempt, HITS, PLANS, TRACKING, impact_rows, intervals, jump_result,
                           position_leaders, position_result, reward_rows, variations)


class JumpScoring(unittest.TestCase):
    shifts = (-24, 0, 24)

    def score(self, attempt):
        trials = {}
        for plan in PLANS["During"]:
            for x, press, hold in variations(self.shifts, plan):
                trials["Test", "During", x, press, hold, 0] = {"attack": attempt(x, press, hold)}
        return jump_result(trials, self.shifts, "Test", "During", "attack")

    def test_choose_one_duration_before_seeing_position(self):
        def attack(x, press, hold):
            # Short holds cover two approaches. The long one only covers the third.
            matches = (hold <= 42) == (x <= 0)
            return Attempt(30 if matches else 0, "landed")

        result = self.score(attack)
        self.assertEqual((result.peak, result.plan, result.landed), (30, 38, 20))
        self.assertEqual(result.near_peak, 27)

    def test_failed_grabs_stay_in_the_denominator(self):
        def attack(x, press, hold):
            if press + hold > 54:
                return Attempt(150, "crash")
            return Attempt(90 if hold >= 47 else 0, "landed")

        result = self.score(attack)
        self.assertEqual((result.peak, result.raw_peak, result.plan), (90, 150, 49))
        # Of 27 long attempts, nine land the hit, nine crash and nine miss.
        self.assertEqual((result.raw, result.landed, result.near_peak), (80, 30, 9))

    def test_interrupted_attacks_can_still_score(self):
        trials = {}
        for slot, plans in PLANS.items():
            for plan in plans:
                for hit in (0, *HITS):
                    trials["Test", slot, 0, 5, plan, hit] = {
                        "hit": Attempt(85, "interrupted") if hit else Attempt(100, "landed"),
                        "miss": Attempt(0, "landed"),
                    }
        for row in impact_rows(["Test"], ["hit", "miss"], trials):
            self.assertEqual(row[3:], ["1", "1", "0", "1"])


class PositionScoring(unittest.TestCase):
    distances = list(range(0, 91, 15))

    def test_setup_counts_for_reach_only(self):
        paths = {"Coast": [(0, int(x != 45)) for x in self.distances]}
        r = position_result(paths, self.distances)
        self.assertEqual(intervals(r.coast_hits), "0–30, 60–90")
        self.assertEqual((r.reachable, r.strong, r.planned), (6, 0, 0))

    def test_cannot_switch_paths_inside_a_band(self):
        paths = {"Coast": [(10, 1)] * 3 + [(0, 0)] * 4,
                 "Brake": [(0, 0)] * 3 + [(10, 1)] * 4}
        r = position_result(paths, self.distances)
        self.assertEqual((len(r.coast_hits), r.reachable, r.strong), (3, 7, 3))
        self.assertEqual((r.coast_mean, r.planned, r.route, r.center), (30 / 7, 8, "Brake", 60))
        self.assertEqual(r.damage_by_error, {0: 10, 15: 10, 30: 8})

    def test_weak_hits_do_not_count_as_full_damage(self):
        paths = {"Coast": [(17, 1), (16, 1)] + [(1, 1)] * 5, "Low": [(20, 1)] * 7}
        r = position_result(paths, self.distances)
        self.assertEqual((len(r.coast_hits), r.strong, r.route), (7, 1, "Low"))

    def test_reward_must_beat_both_tracking_attacks(self):
        results = {}
        distances = list(range(0, 121, 15))
        for slot, damage in zip(PLANS, [24, 25, 32]):
            for a, hp in zip(TRACKING, [20, 25]):
                results["Deck", slot, a] = position_result({"Coast": [(hp, 1)] * 9}, distances)
            # One exceptional hit can beat the tracking attack but lose the
            # advantage if the rider takes off a little earlier or later.
            paths = {"Coast": [(0, 0)] * 9, "Brake": [(damage, 1)] * 9}
            if slot == "Start":
                paths["Brake"][3] = (29, 1)
            results["Deck", slot, "burst"] = position_result(paths, distances)
        rows = list(reward_rows(results, ["Deck"], [*TRACKING, "burst"], distances))
        self.assertEqual(rows, [["Burst", "Start", "Deck", "**+4**", "**+0.7**", "0", "-0.4"],
                                ["Burst", "Complete", "Deck", *(["**+7**"] * 4)]])
        changes, _ = position_leaders(results, ["Deck"], [*TRACKING, "burst"])
        # Start ties the Coast winner at ±30; During ties at every tolerance.
        self.assertEqual(changes, {0: 2, 15: 2, 30: 1, 60: 1})


if __name__ == "__main__":
    unittest.main()
