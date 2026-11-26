"""Tests for the balance scripts. Run: python -m unittest discover -s tests (from the skill folder)."""

import json
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SCRIPTS = ROOT / "scripts"
TARGETS = ROOT / "assets" / "targets"
sys.path.insert(0, str(SCRIPTS))

import cost_curve  # noqa: E402
import deck_odds  # noqa: E402
import meta_equilibrium  # noqa: E402
import sample_size  # noqa: E402


def run(script, *args, stdout=None):
    return subprocess.run([sys.executable, str(SCRIPTS / script), *map(str, args)],
                          capture_output=stdout is None, stdout=stdout, text=True, encoding="utf-8")


class SampleSize(unittest.TestCase):
    def test_margins_match_reference_table(self):
        for margin, n in ((0.05, 385), (0.03, 1068), (0.02, 2401), (0.01, 9604)):
            self.assertEqual(sample_size.n_margin(margin, 0.5, 0.95), n)

    def test_vs_and_diff(self):
        self.assertEqual(sample_size.n_vs(0.50, 0.52, 0.05, 0.8), 4904)
        self.assertEqual(sample_size.n_vs(0.50, 0.52, 0.10, 0.8), 3863)
        self.assertEqual(sample_size.n_diff(0.50, 0.52, 0.05, 0.8), 9806)

    def test_equal_rates_rejected(self):
        self.assertNotEqual(run("sample_size.py", "diff", 0.5, 0.5).returncode, 0)


class DeckOdds(unittest.TestCase):
    def test_reference_numbers(self):
        cases = [((40, 17, 9, 3), 0.845), ((40, 17, 10, 3), 0.904), ((40, 17, 10, 4), 0.707),
                 ((40, 8, 9, 1), 0.897), ((40, 8, 10, 2), 0.659), ((30, 2, 7, 1), 0.418),
                 ((30, 1, 7, 1), 0.233), ((12, 1, 9, 1), 0.75)]
        for (deck, copies, seen, need), expected in cases:
            self.assertAlmostEqual(deck_odds.p_at_least(deck, copies, seen, need), expected, places=3)

    def test_opening_hand_range(self):
        p = deck_odds.p_at_least(40, 17, 7, 2) - deck_odds.p_at_least(40, 17, 7, 6)
        self.assertAlmostEqual(p, 0.878, places=3)

    def test_unreachable_target_exit_1(self):
        result = run("deck_odds.py", "min-copies", "--deck", 40, "--need", 5, "--seen", 3, "--target", 0.9)
        self.assertEqual(result.returncode, 1)

    def test_copies_above_deck_is_input_error(self):
        self.assertEqual(run("deck_odds.py", "at-least", "--deck", 10, "--copies", 11, "--seen", 3).returncode, 2)


class CostCurve(unittest.TestCase):
    def test_fit_recovers_known_prices(self):
        xs = [[a, h] for a in range(1, 6) for h in range(1, 6)]
        ys = [0.5 * a + 0.5 * h for a, h in xs]
        coef = cost_curve.fit(xs, ys)
        self.assertAlmostEqual(coef[0], 0.0, places=6)
        self.assertAlmostEqual(coef[1], 0.5, places=6)
        self.assertAlmostEqual(coef[2], 0.5, places=6)

    def test_collinear_returns_none(self):
        self.assertIsNone(cost_curve.fit([[1, 2], [2, 4], [3, 6], [4, 8]], [1, 2, 3, 4]))

    def test_outlier_flagged_and_json_written(self):
        with tempfile.TemporaryDirectory() as tmp:
            csv_path = Path(tmp) / "cards.csv"
            rows = ["name;cost;attack;health"]
            for a in range(1, 6):
                for h in range(1, 6):
                    rows.append(f"c{a}{h};{(a + h) / 2};{a};{h}".replace(".", ","))
            rows.append("broken;1;5;5")
            csv_path.write_text("\n".join(rows), encoding="utf-8")
            out = Path(tmp) / "curve.json"
            result = run("cost_curve.py", csv_path, "--json", out)
            self.assertEqual(result.returncode, 0, result.stderr)
            self.assertIn("broken", result.stdout)
            self.assertIn("gives more than it costs", result.stdout)
            data = json.loads(out.read_text(encoding="utf-8"))
            self.assertAlmostEqual(data["coefficients"]["attack"], 0.5, places=3)

    def test_missing_cost_column_is_input_error(self):
        with tempfile.TemporaryDirectory() as tmp:
            path = Path(tmp) / "x.csv"
            path.write_text("name,price\na,1\n", encoding="utf-8")
            self.assertEqual(run("cost_curve.py", path).returncode, 2)


class MetaEquilibrium(unittest.TestCase):
    def solve(self, csv_text):
        cells, _ = meta_equilibrium.from_csv(csv_text)
        names, payoff = meta_equilibrium.build_matrix(cells)
        return names, meta_equilibrium.fictitious_play(payoff, 50000)

    def test_rock_paper_scissors_is_uniform(self):
        names, mix = self.solve("x,rock,paper,scissors\nrock,0.5,0,1\npaper,1,0.5,0\nscissors,0,1,0.5\n")
        for share in mix:
            self.assertAlmostEqual(share, 1 / 3, places=2)

    def test_dominated_option_gets_zero(self):
        names, mix = self.solve("x,a,b\na,0.5,0.7\nb,0.3,0.5\n")
        self.assertAlmostEqual(mix[names.index("b")], 0.0, places=2)

    def test_cli_on_csv(self):
        with tempfile.TemporaryDirectory() as tmp:
            path = Path(tmp) / "m.csv"
            path.write_text("x;a;b\na;0,5;0,7\nb;;0,5\n", encoding="utf-8")
            result = run("meta_equilibrium.py", path)
            self.assertEqual(result.returncode, 0, result.stderr)
            self.assertIn("b <= a", result.stdout)


class Pipeline(unittest.TestCase):
    """The worked example: duel baseline vs the coin hypothesis, end to end."""

    @classmethod
    def setUpClass(cls):
        cls.tmp = tempfile.TemporaryDirectory()
        tmp = Path(cls.tmp.name)
        cls.files = {}
        for label, extra in (("before", []), ("after", ["--coin"])):
            runs = tmp / f"{label}.jsonl"
            with open(runs, "w", encoding="utf-8") as stream:
                result = run("example_sim.py", "--games", 800, "--seed-from", 1, *extra, stdout=stream)
            assert result.returncode == 0
            metrics = tmp / f"{label}.json"
            result = run("design_metrics.py", runs, "--rate", "win", "--rate", "comeback", "--num", "turns",
                         "--by", "went_first", "--by", "pick", "--by", "pick,opp_pick",
                         "--meta", "sim=example", "--out", metrics)
            assert result.returncode == 0, result.stderr
            cls.files[label] = metrics

    @classmethod
    def tearDownClass(cls):
        cls.tmp.cleanup()

    def test_baseline_first_player_skew(self):
        data = json.loads(self.files["before"].read_text(encoding="utf-8"))
        metrics = data.get("metrics", data)
        win_first = metrics["rate:win@went_first=true"]
        self.assertGreater(win_first["value"], 0.6)

    def test_compare_flags_regressions_with_exit_1(self):
        result = run("metrics_compare.py", self.files["before"], self.files["after"],
                     "--targets", TARGETS / "pvp-duel.json", "--only", "rate:win@*")
        self.assertEqual(result.returncode, 1, result.stderr)
        line = next(l for l in result.stdout.splitlines() if l.startswith("rate:win@went_first=true"))
        self.assertIn("better", line)

    def test_compare_same_file_is_clean(self):
        result = run("metrics_compare.py", self.files["before"], self.files["before"],
                     "--targets", TARGETS / "pvp-duel.json")
        self.assertEqual(result.returncode, 0, result.stderr)

    def test_sim_is_deterministic(self):
        first = run("example_sim.py", "--games", 20, "--seed-from", 7).stdout
        second = run("example_sim.py", "--games", 20, "--seed-from", 7).stdout
        self.assertEqual(first, second)


class RunsSim(unittest.TestCase):
    def test_rows_have_target_fields_and_config_round_trips(self):
        with tempfile.TemporaryDirectory() as tmp:
            cfg = Path(tmp) / "config.json"
            with open(cfg, "w", encoding="utf-8") as stream:
                self.assertEqual(run("example_runs_sim.py", "--dump-config", stdout=stream).returncode, 0)
            result = run("example_runs_sim.py", "--runs", 30, "--config", cfg)
            self.assertEqual(result.returncode, 0, result.stderr)
            row = json.loads(result.stdout.splitlines()[0])
            for field in ("character", "win", "floor_reached", "died_on_floor_1", "run_minutes", "build"):
                self.assertIn(field, row)

    def test_invalid_config_is_input_error(self):
        with tempfile.TemporaryDirectory() as tmp:
            cfg = Path(tmp) / "bad.json"
            cfg.write_text('{"enemy_scale": -1}', encoding="utf-8")
            self.assertEqual(run("example_runs_sim.py", "--config", cfg).returncode, 2)


class Targets(unittest.TestCase):
    def test_all_target_files_load(self):
        for path in TARGETS.glob("*.json"):
            data = json.loads(path.read_text(encoding="utf-8"))
            self.assertIsInstance(data, dict, path.name)


if __name__ == "__main__":
    unittest.main()
