# Balance check: procedure, report and symptom table

Read this when the user asks to "check the balance" of a system or a data file, or when a metric is
out of band and you need a fix. The procedure finds outliers, broken progressions, degenerate
strategies and economy imbalances in formulas and data; the symptom table maps what you find to the
smallest fix worth trying.

## 0. Insufficient input — check before producing any report

If the inputs do not exist, the answer is "could not run", not a filled-in report.

1. List the inputs the check reads: data files, prior reports, simulation or telemetry output,
   registries, GDD sections, source code.
2. Mark each `FOUND` or `ABSENT` — never "assumed present".
3. Any section whose required input is ABSENT is **`NOT ASSESSED — NO DATA`**. Do not estimate it,
   do not infer it from a neighbouring artifact, do not leave a cell for the next reader to fill.
4. If every required input is ABSENT, the whole verdict is `NOT ASSESSED — NO DATA`, naming what was
   missing and what produces it (a GDD from the `game-design-doc` skill, a simulation from the
   scripts here, telemetry from the `playtesting` skill).

`NOT ASSESSED` is a success: it is the correct answer to "what does the data say?" when there is no
data. The failure it prevents is the false clean pass — a check that reports HEALTHY on a project
with no data and no targets. Absence of evidence is not evidence of absence: a scan that found no
matches because there were no files has verified nothing. Say which of the two happened.

| Bad | Good |
| --- | --- |
| "Economy: HEALTHY — no inflation detected." (no earn-rate data exists) | "Economy: NOT ASSESSED — NO DATA. Missing: faucet rates per hour and the shop catalog. Produce them with a golden-path table (systems-balance.md §7.1) or a simulation." |

## 1. Identify the domain

From the request (the whole string — a path may contain spaces):

- **Combat** → weapon/ability DPS, time-to-kill, damage-type interactions.
- **Economy** → faucets and sinks, acquisition rates, item pricing.
- **Progression** → XP and power curves, dead zones, power spikes.
- **Loot** → rarity distribution, pity timers, inventory pressure.
- **Matchups / meta** → win rates by option, first-move skew, viable roster.
- **File path given** → load that file and infer the domain from its content.

No argument: ask which system to check (one question, with these options).

## 2. Read the data

Look where the project keeps tuning data — common places are `assets/data/`, `data/`
(`data/config.json` in a web game), `design/balance/`, ScriptableObjects or resources in an engine
project, spreadsheets exported to CSV. Note every file read: they go in the report's Data Sources.

## 3. Read the targets

1. **Registry first.** If the project has a cross-document registry of named values (for example
   `design/registry/entities.yaml` with `constants:` and `formulas:` blocks, each with a `source:`
   document and an optional `revised:` date), read it before the GDD — its values and output ranges
   are the authoritative targets. An empty or missing registry is skipped.
2. **Then the GDD** for the system (the `game-design-doc` skill's layout or the project's own): its
   intended values, tuning knobs and expected ranges. Read by section — find headings first, then
   read only those ranges.
3. **Then `targets.json`** if the measured loop is set up (SKILL.md, step 2).

If data is FOUND but no source gives targets for this domain, the sections that judge against targets
(Outliers Detected; Progression Analysis where the domain has a curve) are `NOT ASSESSED — NO DATA`,
naming what was looked for and where.

## 4. Analyze

**Every domain: compare each value with its target.** For each named value in the data, take its
target (registry value, registry output range, GDD range or band) and compare. A value outside its
target is a row in Outliers Detected (`player_damage_base` 140 against 90–110). A value with no
target anywhere is neither in range nor an outlier: list it under Values That Need Attention as
`no stated range — not judged`.

Then the domain checks:

**Combat** (formulas: systems-balance.md §3)
- DPS for every weapon/ability at each power tier; TTK at each tier; the STK table across every HP and
  armor value (breakpoints).
- Any option that dominates all others (strictly better at every range or situation).
- Defensive options that create unkillable states (DPS ≤ HPS, uncapped percentage reduction).
- Damage-type/resistance interactions; an interaction matrix when there are many types.

**Economy** (systems-balance.md §7)
- Map every faucet and sink with flow rates; for each currency: faucet rate, sink capacity
  (including sinks that run out, like a catalog the player can exhaust) and projected surplus or
  deficit over time.
- Project accumulation over time (golden path, then simulation).
- Check for infinite resource loops; verify sinks scale with generation.
- Items never worth buying.

**Progression** (systems-balance.md §4.1, §7.3)
- Plot the XP curve and the power curve together.
- Dead zones (no meaningful progression for too long); power spikes.
- Content gates aligned with expected player power.
- Skip or grind strategies that break the intended pacing.

**Loot** (systems-balance.md §5.2, §7.6)
- Expected time to acquire each rarity tier; pity-timer math; no loot strictly useless at any stage;
  inventory pressure versus acquisition rate.

**Matchups / meta** (systems-balance.md §2.2–2.5)
- Win rate by option against the band, read together with play rate; first-move Δ;
  `meta_equilibrium.py` on the matchup matrix (viable count, dominated options, exploitability).
- Check the sample: below ~2,400 games per option a ±2 pp verdict is noise (`sample_size.py`).

## 5. Report

```markdown
## Balance Check: [System Name]

### Data Sources Analyzed
- [every file read; FOUND / ABSENT per required input]

### Health Summary: [NOT ASSESSED / HEALTHY / CONCERNS / CRITICAL ISSUES]

### Outliers Detected
| Item/Value | Expected Range | Actual | Issue |
|-----------|---------------|--------|-------|

### Degenerate Strategies Found
- [strategy and why it is a problem]

### Progression Analysis
[table or chart description of the curve's health]

### Recommendations
| Priority | Issue | Suggested Fix | Impact |
|----------|-------|--------------|--------|

### Values That Need Attention
[values with suggested adjustments and rationale; "no stated range — not judged" entries]
```

Pick the Health Summary by the worst finding; the first match wins:

1. **CRITICAL ISSUES** — a degenerate strategy (one choice dominates every alternative), a
   progression that stalls or cannot be completed, or an economy loop with no sink.
2. **CONCERNS** — outliers or curve problems a tuning pass can fix, with nothing critical.
3. **NOT ASSESSED** — nothing to analyze, a section needing targets is `NOT ASSESSED — NO DATA`, or a
   value had no stated range; name which. It ranks below the two finding verdicts (a measured problem
   is more actionable than a gap) and above HEALTHY.
4. **HEALTHY** — every value judged against a stated target, no outliers, no degenerate strategies,
   progression within targets.

## 6. Fix and verify

After the report, offer three options (in plain text if your tool has no question widget; a
subagent ends its reply with the options and lets the caller ask):

- **[A] Fix the highest-priority issue now** — ask which Recommendations row to take first; guide the
  edit to the data file or formula (data before rules before new mechanics, see the symptom table);
  after each fix offer to re-run the relevant checks so no new outlier appears. If the value is
  defined in a design document or an ADR, update that document in the same change (the
  `game-design-doc` skill, mode "sync") and find what else references it before committing.
- **[B] Save the report** to `design/balance/balance-check-[system]-[YYYY-MM-DD].md` (create the
  folder), confirm the write, end with "Re-run the balance check after fixes to verify."
- **[C] Stop** — summarize the open issues, same closing line.

Write files only after the user agrees, unless an orchestrator named the destination for this report
(then a new file under `design/`, `docs/` or `production/` is pre-approved; never an edit to existing
source or config).

## 7. Symptom table: what you see → smallest fix → where to read

Start with the smallest change: a number in data, then a rule, and only then a new mechanic. Accept a
change only if the target metric moved significantly toward its band and no metric got worse
(`metrics_compare.py`). Do not port a fix across genres blindly (the coin, rubber banding and pity
timers can break another genre's pillars) — check the genre in the `game-genres` skill and measure.

| Symptom | Metric signal | Try first (data) | Then (rule) | Read |
| --- | --- | --- | --- | --- |
| One option dominates | win rate above band at high play rate; `meta_equilibrium.py` shows one viable pick | nerf the leader's off-curve stat (`cost_curve.py` residual) | add a counter (Yomi layer 3) | systems-balance.md §2.1–2.4 |
| Dead option | low play and low win rate in every segment | buff toward the top tier | give it a role window it leads | §2.3, §2.4, §4.2 (roles) |
| First-move / side skew | `rate:win@went_first=true` outside 48–52% | resource compensation (extra card) | coin, komi, pie rule, side switch, first-turn restriction | §2.5, §4.10 |
| Snowballing, decided early | low `comeback`, long dull ending | trim the positive loop's payout | catch-up open to all, inertia against lame duck | §6.1 |
| Rubber band feels rigged | finish gap always tiny | weaken and fade the adjustment | race script; visible symmetric catch-up | §4.6, §6.1 |
| Difficulty spike or wall | quit or death share jumps at one level/floor | enemy scale, checkpoint spacing | forgiving mechanics, teach before test | §4.8, §4.1 |
| Grind / dead zone | long time between unlocks; flat power curve | reward growth to match XP growth | new reward schedule | §7.3 |
| Inflation | median balance and prices rise over days | add repeatable sinks matched by power | tight value chains, a legal token | §7.1, §7.2 |
| Hoarding / nothing worth buying | `sink_ratio` low; unused shop items | reprice the item (EV) | repeatable sinks over big fixed ones | §7.1, §2.1 |
| Bad-luck streaks | long dry streaks in drops or procs | PRD constant | shuffle bag, pity timer, duplicate protection | §5.2 |
| Resource screw in decks | `mana_screw` above band | resource count (hypergeometric) | draw rules, guaranteed growth | §4.10, §5.1 |
| Unkillable state | DPS ≤ HPS; stacked reduction | cap healing or reduction | anti-heal, division armor | §3.1, §3.2 |
| Weapon kills too fast / too slow | TTK median or p90 out of band | damage across STK breakpoints | falloff steps, role windows | §3.1, §4.2 |
| Idle "wall" | time to next purchase explodes | price growth r, multipliers | prestige | §7.5 |
| Meta-progression replaces skill | newcomer win rate with full upgrades ≫ without | shrink upgrade values | voluntary difficulty, cosmetics | §7.4 |
| Frustration at "fair" numbers | win rate near 50% but ban rate or complaints high | non-interactive effect toned down | add counterplay | §2.4 (not only numbers) |

**Contested decisions** (both sides are in systems-balance.md): input versus output randomness (§5.2),
introducing new content strong versus weak (§2.4), bans versus balance (§2.3).
