# Example target bands

Starting `targets.json` files for different game types, in the
[metrics_compare.py](../../scripts/metrics_compare.py) format. They are the starting point of step 2
of the measured balance loop (SKILL.md), not an industry standard. Almost every number is an
assumption to replace with your own: from the design pillars, reference games and the benchmarks in
[systems-balance.md](../../reference/systems-balance.md) (sections 9 and 10) and the `game-genres`
skill.

The key is a metric-name pattern; the first match wins. A numeric metric can take several bands as a
list: `[{"max": 8, "stat": "median"}, {"max": 25, "stat": "p90"}]`. The field names in the keys are
examples: name them as you like, but exactly as your simulator or telemetry writes them.

| File | Game type | One JSONL row | Key fields |
| --- | --- | --- | --- |
| [pvp-duel.json](pvp-duel.json) | 1v1 duel: fighting, card, RTS, board, chess-like | a player in a match | `pick`, `opp_pick` (character, deck, faction, build), `went_first`, `bot`, `win`, `comeback`, `turns` |
| [team-pvp.json](team-pvp.json) | Team PvP: MOBA, shooter, sports | a player in a match | `side`, `pick` (hero), `mmr_gap`, `win`, `comeback`, `abandon`, `duration_min` |
| [roguelike-runs.json](roguelike-runs.json) | Roguelike, roguelite, action-RPG run | a run | `character`, `win`, `floor_reached`, `died_on_floor_1`, `run_minutes`, `distinct_builds` |
| [levels.json](levels.json) | Levels: platformer, puzzle, action, campaign | a player on a level | `level`, `completed`, `attempts`, `quit_on_level`, `time_s` |
| [economy-progression.json](economy-progression.json) | Economy and progression: RPG, F2P, idle, city builder | a simulated player per day or session | `day`, `gold`, `level`, `sink_ratio`, `stuck`, `minutes_to_next_unlock` |
| [card-duel.json](card-duel.json) | Special case of a duel: card game with the resource in the deck | a player in a match | `pick`, `opp_pick` (decks), `went_first`, `mana_screw` |

Match-level fields (duration, number of lead changes) repeat in every player's row. Read them through
a slice with one row per match, for example `@went_first=true` or `@side=blue`, otherwise n doubles
(SKILL.md § Measured balance loop, row schema).

Metrics that `design_metrics.py` does not compute directly — pick rate, meta entropy, curves over
time — are computed separately and written into the JSONL as a ready number or field.
