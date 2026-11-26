---
name: game-economy-balance
description: Designs and checks game balance, economies and progression with math and measurement — cost curves, matchup matrices and meta equilibrium, when-to-nerf frameworks, first-move compensation, combat math (DPS, TTK, EHP, armor formulas, Lanchester), hypergeometric deck and pool odds, pity timers and PRD, feedback loops and DDA, sources and sinks, inflation, XP curves, idle and gacha math, Elo/Glicko/TrueSkill, with sourced benchmarks, target bands, bot simulations and before/after significance tests. Use when balancing weapons, units, cards, characters or decks, designing a loot table, currency, shop or XP curve, writing combat or crafting formulas, running a balance check on data files, deciding whether to nerf, sizing a playtest or simulation sample, or when one option dominates, the first player wins too often, matches snowball, a difficulty spike appears, players hoard currency or progression feels like grind. Not for documenting the design (game-design-doc) or running playtests with people (playtesting).
---

# Game economy and balance

Balance is measured, not argued. The order that works: **model** on paper (cost curve, payoff
matrix, TTK table, golden path), **simulate** with bots, **playtest** with people for what bots
cannot feel. Bots measure win rates, match length, option spread, difficulty curves and economies;
they do not measure boredom, clarity or fun — confirm feel hypotheses with the `playtesting` skill
and hand the human a list of what to check and what to watch. This skill is engine-neutral; the
scripts are Python 3.10+ standard library only.

## When to use

- Designing a system's numbers: economy, loot, progression, combat or crafting formulas, status
  interactions → read `reference/designing-systems.md` (collaboration protocol, mandatory formula
  format, reward-table format, registry rule).
- Checking an existing system or data file → `reference/balance-check.md` (NOT ASSESSED rule, domain
  checks, report, verdict order, fix cycle, symptom table).
- Any math, benchmark or band → `reference/systems-balance.md` (read only the section you need; the
  table of contents is at the top).
- A balance loop with numbers before and after a change → § Measured balance loop below.

**Not this skill:** writing the GDD or feature spec (`game-design-doc`), level layout and pacing
(`level-design`), juice and controller feel (`game-feel`), playtest sessions and surveys
(`playtesting`), genre conventions (`game-genres`), engine code (the `unity-*` skills).

## Decisions first

| Question | Answer | Read |
| --- | --- | --- |
| Better should cost more? | Transitive: cost curve, `cost_curve.py` | systems-balance.md §2.1 |
| Every option needs a counter? | Intransitive: matchup matrix, `meta_equilibrium.py` | §2.2 |
| Is this option too strong? | Win rate with play rate, by segment, against a band; check n | §2.4 |
| Which armor formula? | Immunity to weak hits → subtraction; stacking → division | §3.2 |
| Will they draw it in time? | Hypergeometric, `deck_odds.py` | §5.1 |
| Streaks feel unfair? | PRD, shuffle bag, pity timer | §5.2 |
| Matches decided early? | Loops, catch-up, inertia | §6.1 |
| Currency piling up? | Sources/sinks by power, golden path | §7.1–7.2 |
| How many matches/players? | `sample_size.py` | §10 |
| Which rating system? | Elo / Glicko-2 / TrueSkill / OpenSkill table | §8 |

## Measured balance loop

Short mode for one change: hypothesis card → change → measure before and after → log. Full mode for a
new system:

1. **Model.** Spreadsheet or formula first; it catches gross errors before code.
2. **Targets.** Write `targets.json` bands from the pillars and references. Start from
   `assets/targets/` (`pvp-duel`, `team-pvp`, `roguelike-runs`, `levels`, `economy-progression`,
   `card-duel`; see its README). Mark assumptions: almost no primary source sets a norm like "50 ± 3%".
3. **Rig.** A simulator or telemetry export that writes JSONL. Fit the rig to the game: turn-based,
   systemic and economic games gain most from bot simulation; in action, racing and open worlds an
   honest bot is expensive, so the rig measures individual systems (combat, economy, generation) and
   difficulty and feel come from telemetry and playtests.
4. **Baseline.** Fixed seeds and `--meta` conditions, enough matches (`sample_size.py`). Record it in
   the design log (`assets/design-log.md`).
5. **Hypothesis card.** Symptom → fix from `reference/balance-check.md` § 7, with its source and risks.
   Smallest change first: data, then a rule, then a new mechanic.
6. **Change** the data (not the code) where possible.
7. **Re-measure** with the same seeds and conditions; `metrics_compare.py` with the targets.
8. **Decide and log.** Accept only if the target metric moved significantly toward its band and no
   metric got worse (exit code 0). Log merged and rejected ideas so rejected ones are not re-tested.

**JSONL row schema.** One line = one outcome unit; fields are yours, named consistently:

| Game type | One row | Typical fields |
| --- | --- | --- |
| Duel / team PvP | one player in one match (so each match has 2+ rows) | `match`, `seed`, `pick`, `opp_pick`, `side` or `went_first`, `bot`, `win`, `draw`, `comeback`, `turns` or `duration_min` |
| Runs | one run | `run`, `seed`, `character`, `bot`, `win`, `floor_reached`, `run_minutes`, `build` |
| Levels | one player on one level | `level`, `completed`, `attempts`, `quit_on_level`, `time_s` |
| Economy | one simulated player per day or session | `day`, `gold`, `level`, `sink_ratio`, `stuck`, `minutes_to_next_unlock` |

Match-level fields repeat on every player row: read them through a slice with one row per match
(`@went_first=true`, `@side=blue`), or n doubles. Include a `bot=random` control: if a random bot
often beats a smart one, decisions matter little. Metrics the tools do not compute (pick rate, meta
entropy, curves over time) are written as ready fields.

## Scripts

Run from the skill folder; `python` on Windows (or `py`), `python3` where `python` is not Python 3.

| Script | Does | Exit codes |
| --- | --- | --- |
| `scripts/design_metrics.py` | JSONL → rates with Wilson 95% intervals, medians/quantiles, slices (`--by pick,opp_pick` = matchup matrix), spread, `low_n` flags | 0 ok, 2 input |
| `scripts/metrics_compare.py` | baseline vs re-measure vs bands: `better`/`worse`/`shifted`/`changed`/`same`/`untested`, z-test or Mann–Whitney, `--holm` | 0 no worse, 1 a worse, 2 input |
| `scripts/sample_size.py` | `margin`, `vs`, `diff` sample sizes | 0, 2 |
| `scripts/meta_equilibrium.py` | equilibrium shares, viable/beaten, dominated options, exploitability | 0, 2 |
| `scripts/cost_curve.py` | regression cost ← stats, price per stat, R², off-curve objects (with a refit without outliers) | 0, 2 |
| `scripts/deck_odds.py` | `at-least`, `by-turn`, `min-copies`, `hand` | 0, 1 unreachable, 2 |
| `scripts/example_sim.py` | teaching rig: toy dueling CCG, skewed on purpose; `--coin`, `--decks-file` | 0, 2 |
| `scripts/example_runs_sim.py` | teaching rig: toy roguelike runs; `--config`, `--dump-config` | 0, 2 |

Tests: `python -m unittest discover -s tests` (21 tests: reference numbers, exit codes, the worked
example end to end). PowerShell 5 `>` writes UTF-16, which the tools reject as an input error — use
`Out-File -Encoding utf8` or run from cmd/bash.

## Worked example (measured on this repo's copy, seeds 1–4000)

```bash
python scripts/example_sim.py --games 4000 --seed-from 1 > runs/before.jsonl
python scripts/example_sim.py --games 4000 --seed-from 1 --coin > runs/after.jsonl
python scripts/design_metrics.py runs/before.jsonl --rate win --rate comeback --num turns \
    --by went_first --by pick --by pick,opp_pick --by bot --meta sim=example --out metrics/before.json
# same for after.jsonl -> metrics/after.json
python scripts/metrics_compare.py metrics/before.json metrics/after.json \
    --targets assets/targets/pvp-duel.json --only "rate:win@*"
```

Result: `rate:win@went_first=true` 72.5% → 57.9% (**better**, still out of the 48–52% band), but
aggro 43.6% → 38.4% and two aggro/midrange matchups got **worse**; exit code 1. Decision: reject the
coin as-is and log why; `meta_equilibrium.py metrics/before.json` already showed only control viable
(aggro weakly dominated), so the next hypothesis is a data change to aggro, measured the same way.

## Rules for using the library

- **Cite the source** from the reference when recommending a fix, so the user can check it.
- **Respect the tags:** `[outdated]` has a replacement next to it; `[unverified]` was not confirmed
  against a primary source — say so in the hypothesis and re-check before building on it; `[calc]` is
  reproducible.
- **Do not port fixes across genres blindly**; check the genre and measure.
- **Benchmarks are not standards.** The designer sets bands from pillars, references and benchmarks
  and marks assumptions.
- **Name gaps.** If the reference has no answer, say so, then look in primary sources; never pass a
  guess off as library material.
- **Follow the project.** Existing pillars, rules, documents and decision logs win; the final word on
  pillars and on whether it is fun belongs to a human.

## Gotchas

- A matchmaker hides imbalance: raw 50% under skill matchmaking proves nothing (§2.4).
- 200 games ≈ ±7 pp: too early for "OP". Sort small samples by the Wilson lower bound.
- A damage change that does not cross an STK breakpoint barely changes TTK (§3.1).
- Uncapped percentage reduction or DPS ≤ HPS creates immortality (§3.1–3.2).
- Correlation is not causation: the item in most winning decks may be granted late (§2.4, §4.10).
- Sink capacity runs out (a finite catalog): an economy balanced in week 1 can inflate in week 6.
- Comparing versions needs ~9,800 matches each for a 2 pp difference; a slice needs n per group.
- Unchanged seeds and `--meta` between runs, or `metrics_compare.py` warns and the comparison lies.

## Related skills

`game-design-doc` (where the numbers are documented; design frameworks), `playtesting` (people,
telemetry, surveys), `rapid-prototyping` (paper prototypes before code), `game-genres` (genre
balance conventions), `level-design` (pacing in space), `procedural-generation` (generator
evaluation), `game-ai` (bots for the rig), `tabletop-game-master` (tabletop encounter math).
