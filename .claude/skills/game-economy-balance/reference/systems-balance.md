# Systems design: balance, combat math, probability, economy and progression

A systems designer's reference for games of any genre. General methods: the cost curve, the
matchup matrix, "when to nerf" frameworks. Combat math: DPS, TTK, EHP, armor formulas,
Lanchester's laws. Balance by genre at equal depth: RPGs, shooters, MOBAs and hero shooters,
RTS, fighting games, racing, sports sims, action and platformers, puzzles, card and board games.
Then probability, feedback loops, economy and progression, and ratings.

Section [9](#9-numeric-benchmarks) collects numeric benchmarks with sources; they are the input
for the target bands of the measured loop (SKILL.md, step 2). Section
[10](#10-draft-target-bands) leads to ready `targets.json` sets per game type.

Translated in full from the Russian original (Betreazen game-design-knowledge, MIT). Links that
pointed at files of the original library that are not part of this skill are kept as named
pointers: *genres* → the `game-genres` skill, *playtesting and metrics* → the `playtesting`
skill, *pipeline* → SKILL.md § Measured balance loop of this skill, *mechanics patterns* → the
symptom table in `reference/balance-check.md`.

- [1. Order of work](#1-order-of-work)
- [2. General balance methods](#2-general-balance-methods)
- [3. Combat math](#3-combat-math)
- [4. Balance by genre](#4-balance-by-genre)
- [5. Probability](#5-probability)
- [6. Feedback loops and dynamic difficulty](#6-feedback-loops-and-dynamic-difficulty)
- [7. Economy and progression](#7-economy-and-progression)
- [8. Rating and matchmaking](#8-rating-and-matchmaking)
- [9. Numeric benchmarks](#9-numeric-benchmarks)
- [10. Draft target bands](#10-draft-target-bands)
- [11. Systems designer's tools](#11-systems-designers-tools)
- [12. Sources](#12-sources)

Tags: `[unverified]` — the primary source was not opened, or the fact comes from a single
secondary source; `[calc]` — the number or formula was derived by the compiler and can be
reproduced; `[outdated]` — the data is old, a replacement is given next to it.

## 1. Order of work

1. **Model.** A table or formula first: cost curve, payoff matrix, TTK calculation,
   hypergeometric odds, a table of faucets and sinks. A model catches gross errors cheaply,
   before code.
2. **Simulation.** Bots play thousands of matches, fights, runs or races; an economy is run day
   by day (Monte Carlo). Simulation catches what the model missed: effect interactions and
   dominant lines. Row schema: SKILL.md § Measured balance loop; summary:
   [design_metrics.py](../scripts/design_metrics.py).
3. **Playtest.** People check what a bot cannot measure: perceived fairness, frustration,
   clarity, the "feel" of weapons and controls. Methods: the `playtesting` skill.

Schreiber's rule: if exact counting is impractical, simulate. Short series always look uneven,
and with a large audience a rare event is guaranteed to happen (Level 4–5, 2010).

**Two kinds of balance.**

| Kind | What it is | Tool | Examples |
| --- | --- | --- | --- |
| Transitive | Better means more expensive. Objects compare on one scale | Cost curve ([2.1](#21-transitive-balance-the-cost-curve)), [cost_curve.py](../scripts/cost_curve.py) | Unit price in an RTS, weapon in a shooter, item in an RPG, card in a CCG |
| Intransitive | Every option has a counter; there is no "best" | Payoff matrix ([2.2](#22-intransitive-balance-the-payoff-matrix)), [meta_equilibrium.py](../scripts/meta_equilibrium.py) | Fighting-game characters, MOBA heroes, RTS factions, deck archetypes, rock–paper–scissors |

Most competitive games use both: the object (unit, weapon, card) is balanced on the curve, and
the player's choice (character, faction, deck, build) on the matchup matrix.

## 2. General balance methods

### 2.1 Transitive balance: the cost curve

Core idea: for every object, the sum of costs equals the sum of benefits in a common currency
(Schreiber, Level 3, 2010).

1. List all costs and benefits of the object.
2. Convert them into one currency.
3. Choose the curve's shape: linear, increasing or decreasing.
4. Price the single-effect objects.
5. Check whether effects add up additively.
6. Solve for unknowns using objects where everything but one thing is known.
7. Compare near-identical pairs.

```text
Σ costs = Σ benefits                              (in a common currency)
unit price   ≈ w₁·HP + w₂·DPS + w₃·range + w₄·speed + Σ w_k·[ability k]
weapon price ≈ w₁·damage/s + w₂·range + w₃·accuracy − w₄·reload time
```

The weights `w` are not assigned, they are found: [cost_curve.py](../scripts/cost_curve.py) fits
a linear regression "cost ← stats" over the objects already made. It prints the price of each
stat (like "1 attack ≈ 0.5 resource"), R² and the off-curve objects. A positive residual means
the object gives more than it costs (a nerf candidate, or deliberately "above the curve"). A
negative one means it overpays. A low R² means the price contains effects you did not model.
The input can be a table of units, weapons, items or cards. The curve finds outliers; it does not
set prices.

Schreiber's CCG example (trading-card game prices, 2011): colored mana costs more than colorless, 1 power or 1
toughness = 1, a keyword ≈ +1. A white 2/1 creature for W is exactly on the curve: costs 1 + 2 =
3, benefits 2 + 1 = 3.

**The vanilla test.** The baseline is objects without abilities: a creature with no rules text, a
unit without skills, a weapon without perks. First calibrate stats against cost, then price each
ability as the difference from the line. Rosewater in New World Order (2011) suggests playing
decks of vanilla creatures only: if the game is already interesting, the foundation is healthy.
The same test in a shooter is a match with base weapons only; in an RTS, base units only.

**What else goes into a price.**

- **Shadow costs** (Schreiber, Level 6): switching cost, prerequisites ("needs building X",
  "needs a card on the table"), opportunity cost. A situational object is priced by how often it
  is actually used.
- **A situational effect** is priced by expected value. Flexibility is worth more when the player
  does not know what they will face. A "one of two" choice is worth no less than the more
  expensive option.

```text
EV = Σ (effect in situation × frequency of situation)
area damage            ≈ damage × expected number of targets
bonus versus a type    ≈ bonus × share of targets of that type in the meta
```

- **One big versus several small** — see [3.4](#34-armies-lanchesters-laws-and-overkill): damage
  beyond a target's HP is wasted, so many small units are usually stronger than one big unit with
  the same "stat sum".

### 2.2 Intransitive balance: the payoff matrix

Build the payoff matrix and solve the mixed-strategy equilibrium: against the opponent's optimal
mix, every option yields the same expected payoff (Schreiber, Level 9).

| System | Equilibrium shares |
| --- | --- |
| Rock–paper–scissors | 1/3, 1/3, 1/3 |
| Rock wins double | rock 1/4, paper 1/2, scissors 1/4 |
| Knights / Archers / Fliers (prices 50/75/100) | 14/37, 10/37, 13/37 |
| Only one player wins double | mixes 3:5:4 and 4:5:3, an edge of about 1/12 point per game |
| Rock-Paper-Scissors-Lizard-Spock | 20% each |

Main takeaway: buffing option X raises most the frequency of the option that **beats** X, while X
itself moves the least. A dominated option (paper in RPS-Dynamite) must be removed.

**How to compute it on your data.** [meta_equilibrium.py](../scripts/meta_equilibrium.py) takes a
win-rate matrix (from `design_metrics.py` with `--by pick,opp_pick`, or from a CSV) and solves the
game by fictitious play. For every option it prints its share in the equilibrium found, its result
against a uniform field and against the equilibrium meta (draws count as half), and a status:
viable — the option is usable by a perfect player; beaten — it loses to the equilibrium meta. A
0% share by itself does not mean the option is redundant: the equilibrium is not always unique,
and in a flat meta every option is viable. It also prints weakly dominated options (another
option is no worse against everyone, the head-to-head included) and the exploitability of the
uniform meta. An option can be a character, hero, faction, deck, unit or build.

**Yomi Layer 3** (Sirlin, Part 2). A strong move has a counter, the counter has its own counter.
The fourth layer usually loops back to the original move. If a situation does not support the
third layer, a dominant move is hiding somewhere.

**Scale.** The number of matchups grows as n(n − 1)/2: 17 options give 153 pairs, 20 give 190.
Sirlin estimates 100 characters as roughly 100 times harder to balance than 20. Hence the advice
to keep the choice pool compact.

### 2.3 Sirlin: viable options and fairness

Definitions from "Balancing Multiplayer Games" (Sirlin, 2014): **balance** — at expert level there
are enough viable options; **fairness** — equal chances from different starts; **depth** — the
game stays interesting as skill grows. Techniques:

- **Tiers.** Five levels: God, Top, Middle, Bottom, Garbage. God and Garbage must be empty. The
  reference is the top tier: pull the weak up to it, then tighten the gap.
- **Targeted fixes.** A counter-matchup is fixed quietly, without special rules like "+HP against
  Y". Bans are a poor substitute for balance. But with 100+ characters Sirlin admits bans are
  unavoidable (Part 2).
- **Local and global fairness.** A single situation may be unfair; fairness is judged over the
  whole match. A long play-out after the outcome is decided (lame duck) is removed with momentum
  mechanics. Example: a last-character comeback buff in a tag-team crossover fighter.
- **Failsafes** — global mechanics that damp unforeseen skews: guard meter, burst in an anime fighter.
  Analogues in other genres: resource cap, hand limit, fatigue, damage-reduction cap (75% in one MMORPG,
  [3.2](#32-damage-and-armor-formulas)). The analogies are the compiler's.
- **Share of viable roster** (Sirlin's estimates): a crossover fighter — about 10 of 54; a classic arcade fighter — nearly all 16; an anime fighter — nearly all 23; a fixed-deck card fighter — all 20 fixed decks.

### 2.4 When to nerf: data frameworks

The published thresholds of different studios converge: a win-rate band of about 45–55%, with
popular options held tighter.

| Studio, game | "Too strong" signal | "Too weak" signal | Source |
| --- | --- | --- | --- |
| A MOBA developer, Average Play (below top 10%) | win rate above 54.5%; with a ban rate 5× the average (~7%) the threshold drops to 52.5% | below 49% | MOBA champion balance framework, 2019 |
| Same, Skilled Play (top 10%) | above 54%; at 5× ban rate — 52% | below 49% | same |
| Same, Elite (top 0.1%, top 0.5% since 2020) | ban rate 45% | presence below 5% | 2019, 2020 |
| Same, Pro | presence 90% in a patch, or 80% several patches in a row | presence below 5% | 2019 |
| A hero shooter developer | outside the 45–55% win-rate band; a high ban rate is "a concrete indicator" | outside the band | Scott Kennedy, Weekly Recall, 2025 |
| A sci-fi RTS developer | adjusted win rate beyond ±5%; about 55:45 is acceptable, past 60:40 investigate | — | RTS convention panel, 2010 |
| A military-shooter studio | weapon TTK noticeably faster than baseline | noticeably slower than baseline | Tony Flame, 2020 (as retold by Charlie Intel) |
| A digital card game developer | WR 55%+ and play rate 15%+ | — | patch 2.5, 2021 (per outof.games) |

The MOBA framework's presence is pick rate plus ban rate. Its rules:

- Nerf if the object is skewed in at least one segment. Buff only if it falls short in all of
  them.
- Read win rate together with popularity: the higher the ban or pick rate, the lower the
  acceptable win rate.
- Mastery-curve data does not enter the decision. But champions with a steep mastery curve
  (two notoriously hard-to-master champions) have win rates among experienced players that are "typically much
  higher" than among newcomers.
- In 2020 a power-creep failsafe was added: if more than half of the recent patches' changes are
  buffs, nerf the leaders by presence and by the win rate × ban rate combination. The meta
  diversity metric is the share of champions "in the meta". Patch 10.12: Average 81%, Skilled
  87%, Elite 30%, Pro 36%, SoloQ 93%.

**Matchmaker correction.** A good matchmaker pushes any player toward 50% wins and hides
imbalance. In 2010 a sci-fi RTS developer computed an adjusted win percentage for its game: a race's win
share corrected for players' hidden rating. A raw 50% under skill-based matchmaking does not prove
balance. Compare options in skill-comparable matches or through a rating model
([8](#8-rating-and-matchmaking)).

**Not only numbers.** A hero shooter's team looks at "enjoyment and ease of playing a Hero" and feedback on
how a hero feels in a match. A digital card game's team nerfed a champion with a win rate of about 53% because it
was "unpleasant to play against". Another digital card game nerfs for non-interactivity and frustration
([4.10](#410-card-and-board-games)).

**Play rate × win rate.** One metric alone misleads.

| Play rate | Win rate | What it means | What to do |
| --- | --- | --- | --- |
| High | High | Nerf candidate | Check by skill segment whether the threshold is lower at high popularity |
| High | About 50% | Popular but fair | Look at frustration and interactivity |
| Low | High | A niche strong option, or small-sample noise | Check the confidence interval; sort by the Wilson lower bound |
| Low | Low | Dead option | Buff only if weak in every segment (the MOBA framework's rule) |

**Stronger or weaker.** Sirlin (Part 3) advises giving new things to testers noticeably strong
and cutting later: otherwise nobody notices them. Schreiber (Level 3) advises, when in doubt,
shipping slightly weaker: an object skewed toward power distorts the whole game, while a weak one
is simply not used. There is no contradiction: Sirlin speaks about internal playtests, Schreiber
about release.

**How much data a verdict needs.** An option with 200 games carries ±7 pp of noise: too early to
call it "OP". Correlation is not causation: in a classic economic board game 95 of 100 winners bought the same production building,
but that does not make the Factory broken (Schreiber, Level 8). Sample sizes are in
[section 10](#how-many-matches-you-need).

### 2.5 Starting asymmetry: first move and sides

In almost any game the sides are unequal: first move, color, map side, attack or defense. There
is one metric: the difference in the sides' win rates.

```text
Δ = WR(side A) − WR(side B)
without draws and with "one row per player": WR(A) = 0.5 + Δ/2
Δ = 4 pp  ↔  WR of side A = 52%
with draws: score = (wins + ½ draws) / games
```

| Game | Skew | Compensation | Source |
| --- | --- | --- | --- |
| Chess | white scores 54–55% (chessgames.com, 2015: 54.95% over 739,769 games; Streeter, 1946: 53.4%) | none; tournaments alternate colors | Wikipedia, First-move advantage in chess |
| Go | at komi 5.5 black won 51.855% of games (Japan) | komi raised to 6.5 (Nihon Ki-in, 2002); 7.5 in China and the AGA | Wikipedia, Komi |
| Digital card game | 52.15% for the first player after a 2018 patch, record Δ 5.75 pp | A one-shot mana coin and a fourth card for the second player | Vicious Syndicate, 2018 |
| Trading-card game, limited format | 52.3–53% for the first player | the first player skips the draw | calculation from 17lands, 2025 |
| MOBA (map sides) | one side 53.5% in pubs and 52.6% in pro matches on a 2026 patch (1,090,989 and 3,216 matches) | jungle and safe-lane tower changes on the other side (2025 patch) | a pro-match stats tracker, 2026; developer patch notes |
| Tactical team shooter | defender round share by map from 45.2% to 53.1% | map changes, side switch at half-time | Abios, Q1–Q3 2024 |

You can compensate with a resource (The Coin), points (komi), a choice right (pie rule: one
divides, the other chooses), side switching (tactical shooters, tennis) or a first-turn restriction. Patterns:
the symptom table in `reference/balance-check.md`. Skew is also measured per option: in
In a digital card game aggro decks gain the most from going first and reactive decks the least
([4.10](#410-card-and-board-games)).

## 3. Combat math

Schreiber and Romero's "Game Balance" (2021) has no dedicated chapter on combat. The techniques
you need are spread over the chapters Numeric Relationships, Transitive Mechanics and Cost
Curves, Situational Balance and Progression in PvE Games (per the Routledge table of contents;
the chapters' contents were not checked for this overview). The formulas below are industry
standard; where a formula was derived by the compiler it is marked `[calc]`.

### 3.1 DPS, TTK and EHP

```text
DPS  = damage per hit × hits per second × accuracy × (1 + crit chance × (crit multiplier − 1))
EHP  = HP / (1 − damage reduction share)          effective health
TTK  ≈ EHP / DPS                                  continuous approximation

discrete (weapons that fire shots):
STK  = ceil(EHP / damage per shot)                shots to kill
TTK  = (STK − 1) / fire rate                      first shot at time 0
with accuracy a: TTK ≈ (STK / a − 1) / fire rate          [calc]
```

- **TTK is the main knob of combat pace.** A short TTK rewards whoever sees first, and
  positioning. A long TTK rewards tracking, team focus fire, and leaves time to react and retreat.
  A military-shooter studio: "Time-To-Kill (TTK) is king" — weapons are tuned by deviation from the base TTK
  (2020). A battle-royale studio (2021) raised average TTK by about 60–100 ms and cut weapons that stood
  out from their class to raise the "skill ceiling" (Season 4 patch notes, as retold by Charlie
  Intel).
- **Breakpoints.** STK is a step function: +5% damage does nothing until it turns 5 shots into 4.
  Before a damage change, build the STK table over every HP and armor value in the game. A change
  that does not move STK barely moves TTK.
- **Crit and damage spread.** The average is computed through expectation, but feel and TTK depend
  on the variance. An 85–100% spread (as in a creature-collecting JRPG) shifts STK only near a threshold.
- **EHP by damage type.** If armor differs against physical and magic damage, compute EHP per type
  and weight by the opponents' damage share.
- **Healing.** If the target heals at HPS, then TTK = EHP / (DPS − HPS), and at DPS ≤ HPS the
  target is immortal `[calc]`. Hence healing limits and "anti-heal" (in a hero shooter the damage
  heroes' passive cuts the target's healing; in 2025 it was raised from 25% to 30%).

**Teaching rig.** [example_runs_sim.py](../scripts/example_runs_sim.py) is a toy roguelike with the
combat math of this section: trade blows until death, crit ×2, enemy damage minus hero armor (at
least 1, the subtraction formula from [3.2](#32-damage-and-armor-formulas)), enemy health and
damage grow by `enemy_scale` per floor (1.24 by default: by floor 8 an enemy is 1.24⁷ ≈ 4.5 times
stronger than on floor 1 `[calc]`). The configuration is data: `--dump-config` exports it to
JSON, `--config` loads an edited one. It is a handy place to check how an armor, crit or
enemy-growth change moves characters' win rates and floor of death
([4.1](#41-rpg-stats-levels-and-level-gaps), [4.8](#48-action-and-platformers-difficulty-curves-and-reaction-windows)).

### 3.2 Damage and armor formulas

Comparison after Margaris ("You Smack The Rat for ??? Damage", 2024); the MOBA and MMORPG formulas
are from the games' wikis.

| Formula | Expression | Properties | Where it fits |
| --- | --- | --- | --- |
| Subtraction | `D = max(D_min, A − R)` | Easy to read. At R ≥ A damage is 0: a hard invulnerability threshold. Armor devalues weak frequent hits and barely hinders strong ones. Breakpoints | Small numbers, mental math: tabletop, tactics, tactics RPGs, early JRPGs |
| Percentage reduction | `D = A · (1 − r)` | Its value grows with r itself: EHP = HP / (1 − r), 50% → ×2, 75% → ×4, 90% → ×10 `[calc]`. Needs a cap | Categorical resistances (fire, poison) |
| Division (EHP-linear) | `D = A · 100 / (100 + R)` | Each armor point gives +1% EHP of base, no threshold and no blow-up. DR: 100 → 50%, 200 → 66.7%, 300 → 75% `[calc]` | MOBAs, build-heavy RPGs |
| Division with level | `DR = R / (R + K(L))`, K grows with the attacker's level | Same curve, but armor loses value against higher-level enemies | Level-based MMOs (one classic MMORPG: `K = 400 + 85·L` up to level 59) |
| "Ratio" hybrid | for A > R: `A − R/2`; otherwise `A² / (2R)` | Like subtraction for strong attacks, but damage tends smoothly to 0 instead of cutting off | Margaris's proposal as the "default" formula |
| Attack-to-defense ratio | `D ∝ A/R · move power · f(level)` | Scale invariance: doubling both sides does not change damage | Creature-collecting JRPGs and many others |

```text
MOBA:  damage after armor = damage × 100 / (100 + R)         for R ≥ 0
      damage × (2 − 100 / (100 − R))                        for R < 0
      EHP = (1 + R/100) × HP
MMORPG (classic patch), attacker level 1–59:  DR = R / (R + 400 + 85 × L);  DR ≤ 75%
      "effective lifetime" = base / (1 − DR), at the 75% cap no more than ×4
Another MOBA: multiplier = 1 − 0.06·R / (1 + 0.06·|R|)            (Liquipedia, Armor)
Creature-collecting JRPG, fifth generation (Smogon):
      base = ((2·L/5 + 2) · move power · Atk / Def) / 50 + 2
      then: crit ×2, random multiplier 0.85–1.00, STAB ×1.5,
      type ×0.25…×4, burn ×0.5, minimum 1
```

**How to choose.**

1. Do you need invulnerability to weak attacks? If yes — subtraction (the knight does not fear the
   rat). If not — division.
2. Will players stack armor? Uncapped percentage reduction breaks under stacking. Division stacks
   safely.
3. Does the player see the numbers? A player computes subtraction in their head, division they
   cannot. For division, show the final percentage.
4. How many levels of gap are allowed? Formulas with `K(L)` and `f(L)` build in the devaluation of
   armor and attack against higher-level enemies.

### 3.3 Damage pace, spread and fairness

- **Overkill.** Damage beyond the remaining HP is wasted. A slow high-damage weapon loses more to
  overkill than a fast one.
- **Minimum damage.** Subtraction formulas need a floor (`D_min`), otherwise weak units are useless
  against armor. In an anime fighter every hit deals at least 1 damage.
- **Hidden damage adjustments.** Many games change damage by context: an anime fighter reduces
  damage taken at low HP through "guts" (rating 2: 95% at ≤70% HP … 50% at ≤10% HP). This is a soft
  negative loop inside the formula ([6.1](#61-positive-and-negative-loops)).
- **Fairness for the player.** Damage the player cannot predict feels like output randomness
  ([5.2](#52-tamed-randomness)). Example — a class-based team shooter: in 2009 its developer narrowed random damage spread from
  ±25% to ±10% and added a server flag, `tf_damage_disablespread`, that turns it off (patch notes,
  2 Feb 2009); the RGL league's competitive config turns the flag on.

### 3.4 Armies: Lanchester's laws and overkill

Lanchester's laws (Lanchester, "Aircraft in Warfare", 1916; independently Osipov, 1915) model a
battle of attrition. In games they apply to army skirmishes: RTS, tactics, autobattlers, PvE
waves.

```text
square law (aimed fire, everyone shoots everyone):
  dA/dt = −β·B,   dB/dt = −α·A        A, B — head count; α, β — kills per unit time per fighter
  army strength ∝ α · N²              effectiveness grows with the square of the count
  winner's survivors: √(A² − (β/α)·B²)
  example: 20 versus 10 with equal fighters → √(400 − 100) ≈ 17.3 survive   [calc]

linear law (one-on-one duels, area fire):
  army strength ∝ α · N
  example: 20 versus 10 → 10 survive   [calc]
```

**Consequences for balance.**

- **Concentration.** In a square-law world a twofold edge in numbers gives a fourfold edge in
  strength. The smaller army needs four times the firepower. Hence the importance of focus fire,
  splitting the enemy army, and range.
- **Unit price.** Army value ≈ Σ √(damage × HP) over units (Qumsieh, 2015). This agrees with the
  square law: a unit with double damage and double HP gives √4 = 2, as much as two ordinary ones
  `[calc]`. But overkill and wasted area damage make one big unit weaker than two small ones. In
  Company of Heroes 2 heavy tanks got +30–40% strength over their "fair" price, otherwise nobody
  built them (Qumsieh).
- **Where the law breaks.** Area damage, melee with a limited front (closer to the linear law),
  differing range, healing.
- **Lanchester as a predictor.** Stanescu, Barriga and Buro (AIIDE 2015) learned sci-fi RTS unit
  strengths from battle logs and predicted skirmish outcomes with Lanchester's law. A bot with
  this model won more often than a bot with a full combat simulation. The same trick works for an
  "attack or retreat" AI and for quick unit-price checks.

## 4. Balance by genre

Each subsection: what gets balanced, formulas, what to measure and where to write the bands.
Genre principles and mistakes live in the `game-genres` skill; here only math and metrics.

### 4.1 RPG: stats, levels and level gaps

**Stat growth shapes.**

```text
linear:       S(L) = a + b·L          ratio of neighboring levels → 1 as L grows
exponential:  S(L) = a · r^L          ratio of neighboring levels is always r
power:        S(L) = a · L^k          in between

gap of Δ levels:
  linear:      S(L+Δ)/S(L) = (a + b(L+Δ)) / (a + bL)
               a = 1, b = 0.1: Δ = 5 at level 10 → ×1.25, at level 50 → ×1.08   [calc]
  exponential: S(L+Δ)/S(L) = r^Δ;  r = 1.1: Δ = 5 → ×1.61, Δ = 10 → ×2.59      [calc]
```

- **Linear growth** smooths the gap toward the end of the game: an enemy 5 levels higher is
  dangerous early and nearly harmless late. **Exponential** keeps the gap constant: "5 levels
  higher" is always equally scary.
- **Combat strength is a product.** If damage and HP grow as r^L, then for both player and enemy
  "damage × HP" grows as r^(2L). The strength ratio at gap Δ is r^(2Δ): at r = 1.1 and Δ = 5 that
  is ×2.59 `[calc]`. Hence the rule: design a zone for a level band of ±2–3, not an exact level
  `[calc]` (the threshold is the designer's decision).
- **Level in the formula.** A creature-collecting JRPG multiplies damage by (2L/5 + 2); an MMORPG grows the armor
  denominator with the attacker's level ([3.2](#32-damage-and-armor-formulas)). These are direct
  knobs for "how much more level matters than gear".
- **Scaling enemies to the player** (level scaling) removes the gap but eats the feeling of growth.
  The compromise is to scale within the zone's band (minimum and maximum level).
- **The XP curve and the power curve** go on one chart ([7.3](#73-xp-curves)). The typical picture
  is smooth power growth and a difficulty spike toward the boss or the end of a zone (Schreiber,
  Level 7).

**What to measure.** TTK of a regular enemy and of a boss by level (a bot with a typical build),
time per level, death share by zone, the "player level − zone level" gap on entry. Bands:
[economy-progression.json](../assets/targets/economy-progression.json) and
[levels.json](../assets/targets/levels.json).

### 4.2 Shooters: weapons, TTK, spread and range

**TTK bands.** Weapon balance is held around the base TTK at the class's "home" range. A military-shooter
studio (2020) tunes weapons by deviation from the base TTK. A large-scale war shooter studio
lengthened TTK in update 5.2 through damage falloff with range, and after player backlash in 6.2
(March 2020) mostly restored the 5.0 damage, tied range to weapon type and softened the falloff
(patch notes, as retold by TheSixthAxis). A looter-shooter studio (weekly dev blog, 8 March 2018) named
two PvP-mode problems from feedback — "Time to Kill" and "Team Shotting" (as retold by PlayStation
LifeStyle).

A worked tactical hero shooter example `[calc]` on data from the Inven Global guide (2020): the main rifle — 39 body
damage and 156 head damage, 9.25 shots per second. Target 100 HP + 50 armor (Heavy Armor per the
the game's community wiki: absorbs 66% of damage until it has taken 50, so the total pool is still 150).

```text
body:     STK = ceil(150 / 39) = 4,  TTK = 3 / 9.25 ≈ 0.32 s
no armor: STK = ceil(100 / 39) = 3,  TTK = 2 / 9.25 ≈ 0.22 s
head:     156 ≥ 150 → one-shot kill at any range up to 50 m
```

Takeaway: with a one-shot headshot, accuracy is worth enormously, and body TTK only sets the
"window to respond".

**Range and damage falloff.**

```text
damage(d) = D_max                                         for d ≤ r₁
          = D_max − (D_max − D_min) · (d − r₁)/(r₂ − r₁)  for r₁ < d < r₂
          = D_min                                         for d ≥ r₂
```

Instead of smooth falloff, STK steps are often used: "4 shots up to 15 m, 5 shots beyond". Steps
are easier for the player to read.

**Spread and hit chance.** If bullets land uniformly in a circle with half-angle θ, and the target
is a circle of radius R at distance d `[calc]`:

```text
spread radius s = d · tan θ
P(hit) = 1                 for s ≤ R
       = (R / s)²          for s > R
θ = 1°, R = 0.3 m: 10 m → 100%, 20 m → 74%, 40 m → 18%
effective range for hit share p:  d = R / (tan θ · √p)
expected TTK with accuracy a: (STK / a − 1) / fire rate
```

**Recoil** is growing spread or aim drift over a burst that the player counters with skill. A fixed
recoil pattern is learnable and rewards practice; a random one does not. Check recoil balance
with a bot at different compensation accuracies: if the TTK of a "perfect" and an "average"
shooter differ too little, the weapon has no skill ceiling `[calc]`.

**Weapon roles.** Every class must be the best at at least one range or in one situation:

| Class | Window where it is best | What it pays |
| --- | --- | --- |
| Shotgun | close quarters, STK 1–2 | steep damage falloff with range |
| SMG | close and mid range, fast TTK, mobility | falloff, spread |
| Assault rifle | mid range, versatility | best at nothing |
| Sniper rifle | long range, one-shot kill | fire rate, field of view while scoped |
| Machine gun | suppression, magazine | mobility, aim-down-sights time |

Role check `[calc]`: plot TTK(d) of every class on one chart. At every range one or two classes
should lead, and every class should have a range where it leads. A class that leads nowhere is
dead. A class that leads everywhere is dominant.

**What to measure.** Kill share and pick share by weapon, TTK from telemetry (first hit to death),
kill distance by class, accuracy by skill segment. Bands: [team-pvp.json](../assets/targets/team-pvp.json)
sliced by `hero` or `weapon`. For TTK bound both the median and the tail: a pattern in
`targets.json` can take a list of bands, each with its own statistic
([10](#ready-targetsjson-sets)).

### 4.3 MOBA and hero shooters: heroes, roles, draft

**The unit of balance is the hero.** Metrics: win rate, pick rate, ban rate, presence (pick + ban).
The MOBA and hero shooter thresholds are in [2.4](#24-when-to-nerf-data-frameworks): the MOBA holds
49–54.5% with a lower ceiling for popular picks, the hero shooter 45–55%.

**Corrections when reading win rate.**

- **Mastery curve.** A hard hero sags among newcomers and is strong among experienced players
  (two notoriously hard-to-master champions in the MOBA framework). Look at win rate by games played on the hero and by skill
  segment.
- **Side.** In one MOBA one side has 53.5% in pubs and 52.6% in pro matches (2026 patch,
  a pro-match stats tracker). Compare a hero's win rate within a side or corrected for it.
- **Composition.** A hero is strong in a combo: look at the win rate of hero pairs on the same
  team, like card combos in a CCG.

**Roles.** A role is a set of tasks (tank, damage, support; lanes in a MOBA) that every team must
cover. Check role balance by queue-time share and by the role's contribution to winning. If one
role is massively avoided, buff it systemically, not hero by hero. Example: the hero shooter's damage
passive that cuts the target's healing was raised from 25% to 30% so damage could "keep up" with
support (Weekly Recall, 2025).

**Counterpicks.** The hero-versus-hero matrix is the same matchup matrix
([2.2](#22-intransitive-balance-the-payoff-matrix)). Hard counters (65%+ in a matchup) make the
draft matter more than the game. Soft ones (55–60%) give the draft meaning but leave the outcome
to play `[calc]` — the numbers are the compiler's guide; no public thresholds were found. Run
[meta_equilibrium.py](../scripts/meta_equilibrium.py) on the hero-pair matrix: a hero with a 0%
share in equilibrium is needed only as a counterpick, or not at all.

**Bans.** Ban rate is a direct frustration signal ("High ban rates are a concrete indicator that a
Hero is an issue", hero shooter dev blog, 2025). Sirlin: bans are a poor substitute for balance but unavoidable
with a large roster ([2.3](#23-sirlin-viable-options-and-fairness)).

**What to measure.** Win rate by hero and segment, presence, the share of heroes "in the meta"
(the MOBA framework's meta diversity), match length, comeback share, MMR gap within a match. Bands:
[team-pvp.json](../assets/targets/team-pvp.json).

### 4.4 RTS: unit cost, counter triangles, Lanchester

**Unit cost.** The price in resources and build time is a cost curve
([2.1](#21-transitive-balance-the-cost-curve)). Features for [cost_curve.py](../scripts/cost_curve.py):
HP, DPS, range, speed, supply, "flies" and "area" flags, bonuses against types. Army strength is
not a sum but the square law ([3.4](#34-armies-lanchesters-laws-and-overkill)): compare armies of
equal price, not units.

```text
cost efficiency = (damage × HP)^½ / price                            [calc]
bonus vs type:   damage_to_target = damage × multiplier[attack type][armor type]
```

**Counter triangles.** The classic: spearmen beat cavalry, cavalry beats archers, archers beat
infantry (so in the official tutorial of a classic historical RTS). A triangle with
different prices is solved like Knights / Archers / Fliers
([2.2](#22-intransitive-balance-the-payoff-matrix)): equilibrium shares depend on the prices, not
only on who beats whom. Set the counter-bonus multiplier so the counter unit wins an equal-price
fight with a margin, but does not wipe it out without losses.

**Races and factions.** Asymmetric faction balance is a matchup matrix. A sci-fi RTS developer (in
2010) computed skill-adjusted win rate by matchup and region: about 55:45 was acceptable, past
60:40 a reason to investigate. In that data one race matchup in one region reached 59.8%.

**What to measure.** Win rate by faction matchup and skill segment, unit share in armies over
match time, time to key technologies, match length, resource split across unit types. Bands:
[pvp-duel.json](../assets/targets/pvp-duel.json) with `pick` = faction.

### 4.5 Fighting games: frame data and damage scaling

**Frame data.** Time is measured in frames at 60 frames per second: 1 frame ≈ 16.7 ms `[calc]`.
Dustloop's definitions (an anime fighter):

```text
startup   — frames from input to the first active frame, inclusive
active    — frames in which the attack has a hitbox
recovery  — frames after the active ones when the character cannot act
on block  — the difference between the attacker's recovery and the defender's blockstun
            > 0 — attacker acts first; < 0 — defender acts first

simplified [calc]:
  advantage on block = blockstun − (remaining active + recovery)
  a move at −N on block is punishable by an opponent's move with startup ≤ N
  a move at +N gives the attacker N "free" frames for the next action
```

- **Reaction windows.** Simple human reaction to a visual stimulus is about 190 ms, to an auditory
  one about 160 ms (Wikipedia, Mental chronometry), i.e. 11–12 and 9–10 frames `[calc]`. Hence: a
  move with startup under ~12 frames cannot be "seen and blocked" on reaction, it is guessed. A
  move with 20+ frames of startup is reactable. Choosing a reaction among several options is
  slower: Hick's law, RT = a + b·log₂(n + 1).
- **Balance through frame data.** Block safety, the speed of the fastest move (the jab) and the
  reaction windows decide who "has the turn" in neutral. A 1–2 frame change alters punishability,
  so frame-data changes get their own "what punishes what" table.

**Combo damage scaling.** Without it a long combo kills from one touch. an anime fighter schemes
(Dustloop):

- **Proration** is set by the combo's first hit: most normals 90%, lights and overheads 80%, low K
  70%, throws forced to 50%, Overdrive 100%. Proration applies to all subsequent hits.
- **Negative R.I.S.C.** reduces damage with each combo hit: about 12.5% per 1000 units, most hits
  add 1000.
- **Minimum damage:** most Overdrives 20%, any hit at least 1.
- **Guts** reduces damage at the defender's low HP ([3.3](#33-damage-pace-spread-and-fairness)).

In a modern street fighter, per a community wiki glossary, scaling is set by the starter and by hits inside
the combo; after a Perfect Parry the whole combo runs at a 50% multiplier, a Drive Rush mid-combo
cuts another 15%; multipliers stack, and scaling can drop to 4% where the usual floor is 10%.

A generic scheme `[calc]`: the first two hits at 100%, then −10 pp per hit, floor 10%. Ten hits of
100 damage deal 560 instead of 1000. The floor guarantees a long combo still grows, but slowly.

**What to measure.** Win rate by character matchup (matrix), damage of an average combo from a
typical touch, touches to win, round share with a comeback, viable roster share (Sirlin). Bands:
[pvp-duel.json](../assets/targets/pvp-duel.json). Genre details: the `game-genres` skill.

### 4.6 Racing: rubber banding and catch-up

**Rubber banding** — AI opponents ahead slow down, those behind speed up. Eduardo Jimenez (on an arcade off-road
racer, 2009) described why classic rubber banding is bad: "No matter how well a
player does during the first 75% of the race, everything is decided by how they perform at the
end". It is easy to notice and feels unfair.

The racer's solution is a **race script**:

```text
AI skill ∈ [0..1]  (speed, cornering, obstacle avoidance)
each AI group has a target point relative to the player:
  rear group:      from 0 m at the start to −500 m at the finish
  middle:          from +250 m to −250 m
  front:           from +500 m to 0 m
  "tight" (3 AIs): always 0 m
skill shift ∝ distance to the target point (up to 150 m on the article's chart)
first 10–20 s — maximum skill, then a transition over ~5 s
lap bonus: +0.05 on the first, +0.025 on the second, 0 on the last
last 20% of the race: modifier → 0, the AI does not rescue the player's mistakes
```

**Catch-up through items.** In a kart racer the item table is chosen by distance to the leader,
not by position: 10 distance thresholds (the series' community wiki). Those behind get strong items, the leader
defensive ones. It is a catch-up mechanic available to everyone under one rule, not a hidden
adjustment ([6.1](#61-positive-and-negative-loops)). Symmetric catch-up is slipstream: whoever
drives close behind an opponent for a while gets a boost (in that kart series since its second console entry, per
the series' community wiki).

**Time gap.** Metrics `[calc]`: the finish gap between 1st and Nth place, lap-time spread by skill
segment, lead changes per race, share of races where the halfway leader did not win. If the finish
gap is almost always under a second whatever the player does, the rubber band is too strong. If
the halfway leader almost always wins, the race is decided early. Bands: by analogy with
[pvp-duel.json](../assets/targets/pvp-duel.json) (`comeback`) or
[levels.json](../assets/targets/levels.json) for solo tracks.

### 4.7 Sports sims: player and team ratings

**A player rating** is usually a weighted sum of attributes with per-position weights:

```text
overall(position) = Σ w[position][attribute] · attribute,    Σ w = 1
```

The leading football sim does not publish the overall formula: the official ratings pages only describe data
sources (match statistics, experts, Data Reviewers). Pick the weights so that overall predicts a
player's contribution to the result. Check with a regression "match outcome ← squad ratings" on
simulations, by analogy with [cost_curve.py](../scripts/cost_curve.py).

**Team rating and match forecast.** World Football Elo Ratings (eloratings.net, per Wikipedia):

```text
Rn = Ro + K · G · (W − We)
We = 1 / (10^(−dr/400) + 1)          dr — rating difference; +100 for the home side
K: 60 World Cup; 50 continental championships; 40 qualifiers and major tournaments;
   30 other tournaments; 20 friendlies
G: 1 for a draw or a one-goal win; 1.5 for two; (11 + N)/8 for N ≥ 3
a penalty shoot-out counts as a draw
+100 to the home rating ≈ 64% expected result   [calc]
```

**Score model.** Football goals are often modeled with a Poisson distribution using the teams'
attack and defense strengths (Maher, Statistica Neerlandica, 1982,
doi:10.1111/j.1467-9574.1982.tb00782.x; Dixon and Coles, JRSS C, 1997,
doi:10.1111/1467-9876.00065). For a sports sim this is a convenient check: the simulated score
distribution should match a real league in average goals and draw share.

**What to measure.** Favorite win share by rating difference (calibrating We), draw share, mean and
spread of the score, home advantage, the gap between leader and bottom of the season table. Bands:
[team-pvp.json](../assets/targets/team-pvp.json) (`side` = home / away, `mmr_gap`).

### 4.8 Action and platformers: difficulty curves and reaction windows

**Difficulty curve.** Sawtooth: difficulty rises inside a zone, drops after a boss or chapter, and
each zone's base level is higher than the previous one. Smooth player-power growth and a difficulty
spike toward the boss is the typical picture (Schreiber, Level 7). Introduce a new mechanic on its
own and without pressure; test it later together with the old ones.

**Reaction windows** `[calc]`, from a reaction time of about 190 ms to a visual stimulus (Wikipedia,
Mental chronometry):

```text
window < ~200 ms (≈ 12 frames at 60 fps)  — too fast to react, only knowledge and anticipation
window 300–500 ms                          — reactable, demands attention
window > 500 ms                            — comfortable for most
choosing among n options takes longer: RT = a + b·log₂(n + 1)  (Hick's law)
```

The window bounds are the compiler's guide. An action's difficulty grows with the number of
simultaneous threats and with the length of a chain without a checkpoint: the probability of
clearing a stretch of k independent trials is Π pᵢ. Ten jumps at 95% give 60% success on one
attempt `[calc]`.

**Forgiving mechanics** (Maddy Thorson on forgiveness in a precision platformer, 2020): coyote time (a jump is still
possible right after leaving a ledge), jump buffering (an early input executes on the landing
frame), half gravity at the apex of a held jump, corner correction on jumps and dashes, wall jump
from 2 pixels away from the wall. The article gives no exact window durations. Principle: the
player should lose to errors of decision and execution, not because an input one frame early "did
not count".

**What to measure.** Attempts to clear by level and screen, deaths per minute, death locations
(heat map), quit share on a level, p90 clear time. Bands: [levels.json](../assets/targets/levels.json).
Genre principles: the `game-genres` skill (platformer); control "feel": the `game-feel` skill.

### 4.9 Puzzles: estimating difficulty

**The measure of difficulty.** Jarušek and Pelánek (Sokoban, 2010; about 2000 successful solutions,
785 hours of online play) showed that solving time, move count and the number of solvers are
strongly correlated. Median solving time and solver count: r = −0.95. So a single metric, for
example the median time of a successful solve, already describes difficulty well. Yet very similar
levels (4 boxes each, similar mazes) have median times ranging from a minute to almost an hour.

**What predicts difficulty** (correlation of a metric with the median human time, Pearson /
Spearman):

| Metric | Pearson | Spearman | Verdict |
| --- | --- | --- | --- |
| State-space size | −0.11 | −0.07 | Does not work |
| Mean "live" branching | −0.24 | −0.36 | Does not work |
| Shortest-solution length | 0.30 | 0.47 | Weak |
| Number of counter-intuitive moves | 0.52 | 0.69 | Good |
| Problem decomposition (2-decomposition) | 0.63 | 0.82 | Best by rank |
| Human-like solver model | 0.76 | 0.66 | Best by magnitude |

Takeaway for the designer: solution length and branching are poor estimates. Difficulty comes from
counter-intuitive moves and from steps that cannot be split into independent subproblems. Pelánek
(Sudoku, 2014; 1700+ puzzles, hundreds of solvers) reached the same conclusion: a model of human
solving works best, and difficulty is the sum of the difficulty of individual logical steps and
the structure of dependencies between them.

**Practice.**

1. Write a solver that searches "like a human": obvious moves first, then harder techniques.
2. For every level record: solution length, number of steps per technique, number of
   counter-intuitive moves, dependency depth.
3. Calibrate against a playtest: median time on 10–20 levels, Spearman correlation with the
   metrics.
4. Order levels by predicted difficulty and check that the curve has no dips or sharp jumps.

**What to measure.** Median time and attempts per level, solver share, hint share, where people
quit. Bands: [levels.json](../assets/targets/levels.json). Genre principles: the `game-genres` skill
(puzzle).

### 4.10 Card and board games

**First move.** The comparison with chess, go and other genres is in
[2.5](#25-starting-asymmetry-first-move-and-sides). A digital card game: 51.3% for the first player
(developer convention panel, 2013) `[outdated]`, "very close to 50-50" (2015), 52.15% after a 2018 patch. By archetype
(Vicious Syndicate, 2018) aggro gains the most from going first: the two fastest odd-cost aggro decks have
Δ above 10 pp, the mirror of one of them 24 pp; a reactive control class wins more often going second.
The game's compensation is a one-shot mana coin plus a fourth card; 35 HP for the second player and a
stronger coin card were rejected (Dodds, 2014). Trading-card game limited format from 17lands data `[calc]` (3 sets
of 2025, 0.55–0.77 million games per set): Δ 4.6–5.9 pp, 52.3–53% for the first player.

**Deck consistency** is hypergeometric ([5.1](#51-sampling-without-replacement-the-hypergeometric)).
Karsten's rule (TCGplayer, 2022, updated 2025): a spell of mana value M with N colored symbols plays
reliably if the probability of having ≥ N sources of that color by turn M on the play is at least
**89 + M %**. The probability is conditional: only games where you have ≥ M lands by turn M, with
the London mulligan. The rule catches color shortage, not land shortage.

| Cost | 40 cards, 17 lands | 60 cards, 25 lands |
| --- | --- | --- |
| C / 1C / 2C / 3C | 9 / 9 / 8 / 7 | 14 / 13 / 12 / 10 |
| CC / 1CC / 2CC | 14 / 12 / 11 | 21 / 18 / 16 |
| CCC / 1CCC | 16 / 14 | 23 / 21 |

The resource share carries over when the deck size changes: 25/60 × 40 ≈ 17 lands in 40 cards, a
working range of 16–18. Karsten's regression for 60 cards: lands ≈ 19.59 + 1.90 × average mana
value − 0.28 × number of cheap draw and ramp spells. If the resource does not come from the deck
(guaranteed growth, as in many digital card games), the hypergeometric is only needed for key cards. A resource
failure in a simulation is written as the `mana_screw` field.

**Nerf frameworks in CCGs.**

- **A digital card game with champions:** the unit of balance is the deck, not the card. "Getting every card to exactly 50%
  winrate would not be fun": every champion should have a "home" deck. The threshold for a
  corrective change is 55%+ win rate at 15%+ play rate.
- **A mobile card battler** (Glenn Jones, 2023): a card has win rate when drawn, popularity and cube
  contribution; a deck cluster has win rate, cubes per game, matchups. Going out of tolerance puts a
  card on a watchlist; it does not oblige a change. No tolerance numbers are given.
- **A digital collectible card game** (Dodds, 2014): nerfs for non-interactivity, for "infuriating to play against",
  for unpredictability and for outclassing everything at its cost. Strong archetypes are countered
  with new cards. Weak ones are rarely buffed.
- **Asymmetric CCGs** (a cyberpunk hacker-vs-corporation card game, 2021) balance the two sides; ice power creep
  was treated with bans and weaker ice in new sets.

**17lands draft metrics** (per game, each copy separately): GIH WR — win rate when the card was in
hand (opening hand or drawn); GNS WR — the card was in the deck but not seen; IIH (IWD before
2025-08-01) = GIH WR − GNS WR; ALSA / ATA — average last seen at and average taken at pick. OH WR is
biased: expensive cards are mulliganed more often. This is a template for any game with a deck or
pool: "win rate when the object was in play" minus "when it was in the pool but unused".

**Set skeleton** (Rosewater, Nuts & Bolts #13, 2021). Slots are laid out before the cards are
designed: faction × rarity × type × cost × role. In one trading-card game's 2021 set: 101 commons (19 per color + 6
artifacts) and 80 uncommons; the common creature curve per color by mana value 1…6+ is 1 / 2–3 / 2
/ 2 / 1 / 0–1; common removal is spread unevenly across colors (black 4, blue 0). Creature share
sets a faction's aggression, removal distributes interaction. A theme that is not in the commons is
not a theme. The template fits any game with factions and rarities.

**Complexity budget** (New World Order, 2011; Lenticular Design, 2014). Complexity at the lower
rarity is a limited resource. Three kinds: comprehension (understanding the card), board
(interactions on the table), strategic (how to play better). Board complexity is the most
dangerous. A lenticular card looks simple to a newcomer and deep to an expert.

**Single-player deckbuilders** (Giovannetti, GDC 2019): metrics from early development;
community feedback is checked with metrics and vice versa. Per the talk recording: on death or
victory the game sends an anonymous run report (enemies, cards, relics, events, choices, duration).
Two traps: one cost-reducing card showed up more often in winning decks because an event at the end of act three
granted it; two "super playtesters" outweighed everyone in the averages. In a single-player game
strong combos are acceptable.

**Board games without patches.** A balance error cannot be fixed after printing, so the model and
the simulation carry more of the work. Fixed decks (a fixed-deck card fighter, a generated unique-deck card game) are balanced at the level of the
set or generator, not the cards; the unique-deck game's generator broke in 2021 and development was paused.
Genre details: the `game-genres` skill (card game) and the `tabletop-game-master` skill.

**What to measure.** First-move Δ, win rate by deck and matchup, `mana_screw`, game length,
comebacks. Bands: [card-duel.json](../assets/targets/card-duel.json) or the general
[pvp-duel.json](../assets/targets/pvp-duel.json).

## 5. Probability

### 5.1 Sampling without replacement: the hypergeometric

A general tool for anything drawn without replacement: a deck, a bag of tokens, a loot pool without
repeats, a hero pool in a draft, a starting tile set.

```text
P(X ≥ k) = Σ_{i=k..min(K,n)} C(K, i) · C(N − K, n − i) / C(N, n)

N — pool size (deck, bag)
K — number of wanted objects in the pool
n — how many drawn: in a card game 7 + (turn − 1) on the play, +1 more on the draw
C(a, b) — number of combinations
```

The script [deck_odds.py](../scripts/deck_odds.py) has four modes:

```bash
python scripts/deck_odds.py at-least --deck 40 --copies 17 --need 3 --turn 3       # ≥3 wanted by turn 3 on the play
python scripts/deck_odds.py by-turn --deck 40 --copies 2                           # table for turns 1..10
python scripts/deck_odds.py min-copies --deck 40 --need 1 --turn 3 --target 0.90   # how many copies you need
python scripts/deck_odds.py hand --deck 40 --copies 17 --from 2 --to 5             # opening hand with 2..5 wanted
```

The `--hand` and `--draws-per-turn` parameters carry the calculation over to a bag, pool or starting
set of any size. The script does not model mulligans or searching the pool.

Check numbers (all `[calc]`, no mulligan):

| Pool | Event | Probability |
| --- | --- | --- |
| 17 wanted of 40 | ≥ 3 in 9 drawn (turn 3 on the play) | 84.5% |
| 17 of 40 | ≥ 3 in 10 drawn (on the draw) | 90.4% |
| 17 of 40 | ≥ 4 in 10 drawn | 70.7% |
| 17 of 40 | Opening 7 with 2–5 wanted | 87.8% |
| 8 wanted of 40 | ≥ 1 by the 9th / ≥ 2 by the 10th | 89.7% / 65.9% |
| 2 copies in 30 | At least one in 7 drawn | 41.8% |
| 1 copy in 30 | Find it in 7 drawn | 23.3% |
| 1 copy in 12 | Find it in 9 drawn | 75% |

**How to apply it.** Compute "the wanted object is there at the needed moment" for each key role: a
resource by turn k, an answer to a threat by turn k, a key item by floor k. If the probability is
below the design pillar, change the copy count, the pool size or the draw rate. In a simulation,
count the share of games with a failure.

### 5.2 Tamed randomness

**Pseudo-Random Distribution (PRD).** The chance grows after each failure and resets after a
proc. It cuts both failure streaks and success streaks. Used in a fantasy RTS and a MOBA; the
constants were recomputed `[calc]`.

```text
P(N) = min(1, C · N)      N — attempts since the last proc
C is chosen so the average frequency equals the nominal one
guaranteed proc on attempt ceil(1 / C)
```

| Nominal | C | Guaranteed by attempt |
| --- | --- | --- |
| 5% | 0.380% | 264 |
| 10% | 1.475% | 68 |
| 15% | 3.222% | 32 |
| 20% | 5.570% | 18 |
| 25% | 8.474% | 12 |
| 30% | 11.895% | 9 |
| 40% | 20.155% | 5 |
| 50% | 30.210% | 4 |

**Shuffle bag.** Shuffle a bag of all outcomes, deal without replacement, then take a new bag.
Falling-block 7-bag: no more than 12 pieces between two I pieces, an S/Z run no longer than 4 (the genre's community wiki).
Cook calls this constrained randomness. Fits rewards, events, enemy spawns and item drops.

**Pity timers and duplicate protection** (a digital card game, per its support page, 2023). A hard attempt
cap (Legendary averages 5% per pack, cap 40; Epic 21%, cap 10), a guarantee within the first N
(a Legendary in the first 10 packs), no duplicates until the whole rarity pool is collected. The same
trick works for loot in RPGs and roguelites: even without monetization it removes frustration.

**Input versus output randomness.** Randomness before the decision (the deal, map generation, a
shop's item set) creates a planning problem. Randomness after the decision (a hit roll, damage
spread) gives excitement and a sense of unfairness. Competitive games move randomness to the input.
Engelstein and Burgun argue "input beats output"; in a small CCG experiment (Zhang et al., 2021,
arXiv:2107.08437, 16 participants) input randomness instead lowered satisfaction, while output
randomness had no significant effect. Both sides of the debate: the symptom table in
`reference/balance-check.md` (contested decisions).

**Distribution shape.** 2d6 and 1d11+1 share a mean of 7, but σ ≈ 2.5 versus ≈ 3.5 (Schreiber,
Level 8). Summing dice compresses outcomes toward the mean: that is how damage spread is made
"almost always near the average". Compute distributions in AnyDice.

**A stake instead of a fudge.** In a mobile card battler, doubling the stake and a cheap retreat turn a bad
deal into a decision rather than a loss (Ben Brode, GDC 2023). The trick carries over to any game
with short matches: give the player a way to "concede cheaply".

## 6. Feedback loops and dynamic difficulty

### 6.1 Positive and negative loops

| Loop | What it does | Example | Risk |
| --- | --- | --- | --- |
| Positive | Success yields resources for more success; the match accelerates toward the end | RTS economy, gold for kills in a MOBA, an engine in a CCG | The match is decided early, a long play-out |
| Negative | Helps whoever is behind or brakes the leader | Distance-based items in a kart racer, a bounty on the leader's streak, rubber banding | Punishes success, feels rigged |

Regulate match length with loops and phases, not a hard limit (Schreiber, Level 7). Adams and
Dormans give the notation for loops, sources, sinks and converters (Machinations, 2012). The pattern
catalog: the symptom table in `reference/balance-check.md`.

**Snowballing.** Signals in a measurement: a low comeback share, an outcome predictable from the
halfway score, a dragged-out ending. The `comeback` metric in JSONL is the share of matches won by
whoever was behind at the halfway point.

The number depends on the "behind" scale. Example `[calc]` from 17lands replay data (a trading-card game, 2025, 462k
games): the life leader at mid-game loses 44%; with a lead of ≥ 10 on turn 5, 29%. In that game life is a
resource and a poor predictor of the outcome. In your game compute `comeback` on the main scale of
progress toward victory: points, gold, structures destroyed, race position. Fixes: the symptom table
in `reference/balance-check.md` (pace and length).

**Catch-up mechanics.**

- Rosewater (Ten Things Every Game Needs, 2011): a game needs a catch-up feature and inertia — the
  game must tend toward its end.
- In PvP, symmetric mechanics that are more accessible to whoever is behind beat a hidden bonus to
  the loser. Example: kart racer items by distance to the leader — the rule is known and the same
  for everyone.
- Lame duck is cured with inertia (Sirlin, Part 2), see
  [2.3](#23-sirlin-viable-options-and-fairness).
- AI-opponent adjustment (rubber banding) must be moderate and fade toward the finish, otherwise the
  last seconds decide the outcome (the off-road racer, [4.6](#46-racing-rubber-banding-and-catch-up)).

### 6.2 Dynamic difficulty adjustment (DDA)

**Hunicke, "The Case for Dynamic Difficulty Adjustment in Games"** (ACE 2005). The classic paper:
the Hamlet system adjusts a shooter player's supplies. The full text was not read; the gist is from
Wikipedia.

**A survival horror action game (2005)** — hidden DDA with a narrow band: an internal rank 1–10 driven by deaths and
accuracy. On Normal it starts at 4, range 2–7 (Wikipedia, citing the Future Press guide, 2005).

DDA risks: players who figure out the adaptation play badly on purpose; a visible adjustment looks
like rubber banding; in 2020 a lawsuit was filed against a large sports-game publisher over hidden DDA, withdrawn in 2021
(Wikipedia). Rule: hide the adaptation, make it soft and keep it within a band.

### 6.3 AI Director (co-op zombie shooter)

Adaptive Dramatic Pacing (Booth, 2009):

```text
a survivor's intensity grows:
  with damage taken (proportionally),
  when incapacitated or pulled off a ledge,
  when an enemy dies nearby (inversely proportional to distance)
it decays toward 0, but not during active combat
decisions use the maximum intensity among the 4 players

Build Up       full threat population until intensity peaks
Sustain Peak   hold the peak for 3–5 s
Peak Fade      minimal threats, wait for a natural lull in combat
Relax          30–45 s or until progress toward the safe room
horde          random interval of 90–180 s on Normal ("structured unpredictability")
```

Transfer to any PvE game (action, roguelite, tactics, survival): set the strength of the next
encounter by the "intensity" of the last one (HP lost, resources spent). After a peak, give a
breather.

## 7. Economy and progression

### 7.1 Sources, sinks, converters

Machinations notation (Adams, Dormans, 2012; the formalism is Dormans's PhD, 2012): sources create a
resource, pools store it, converters exchange one resource for another, sinks destroy it. Friction
(static / dynamic friction) is a constant or growing drain.

**Cook's method: value chains** (Value Chains, 2021). A chain leads from a player action to an
anchor motivation. Source and sink in one chain must match in "power":

| Source type | Matching sink |
| --- | --- |
| Limited (granted once) | Fixed (bought once) |
| Drip (a little, regularly) | Repeatable |
| Grind, investment | Exponential or competitive |

Cook's rules:

- Keep the chain "tight": sinks slightly exceed sources. Then every unit of the resource means
  something.
- In an endless game, do not rely on fixed sinks outside events, and drip investment sources.
- A large fixed sink (50 gold for 5 points) is worse than a repeatable one (10 gold per point).
- Diagnose by player phrases: "X is pointless", "X is boring", "I didn't notice X", "I don't
  understand why I'm playing".

**Golden-path table** for a finite game (campaign, run, season): sum all sources and sinks along the
player's optimal path (Cook, 2021). A mismatch between sources and sinks on the golden path is the
first check, before simulation.

**Loops and arcs** (Cook, Loops and Arcs, 2012). A loop repeats and builds mastery; an arc is played
once and needs a stream of content. Test: remove the missions and story and check whether the core
holds.

### 7.2 Inflation

- A currency without reliable sinks inflates. The signal: players' average balance and prices rise.
- If demand for "real money ↔ game currency" exchange is unavoidable, a legal token beats a grey
  market: a space MMO introduced a tradeable subscription token in November 2008.
- A serious MMO economy needs a dedicated person watching the money supply: one space-MMO studio hired an economist
  in 2007, and the game publishes a monthly economic report with currency sinks and faucets data.
- The academic textbook is Lehdonvirta and Castronova, Virtual Economies (MIT Press, 2014).

### 7.3 XP curves

```text
linear:       XP(L) = a · L
quadratic:    XP(L) = a · L²
exponential:  XP(L) = a · r^L

Fantasy MMORPG:  XP(L) = floor( ¼ · Σ_{n=1..L−1} floor(n + 300 · 2^(n/7)) )
            the threshold doubles roughly every 7 levels
            XP(99) = 13,034,431, XP(92) = 6,517,253 ≈ half
```

Rules (Schreiber, Level 7):

- Exponential XP plus exponential rewards feel like an even pace. Pure exponential XP without
  growing rewards feels like grind.
- Draw the player power curve and the difficulty curve on one chart
  ([4.1](#41-rpg-stats-levels-and-level-gaps)).
- The interval between levels lengthens slightly.
- A reward follows a deliberate action. Rewards that are too frequent lose value; too rare ones
  demotivate.

### 7.4 Meta-progression

A roguelite is permadeath plus meta-progression kept between runs. Josh Ge (Designing for Mastery in
Roguelikes, 2025): player mastery matters more than meta-progression, which must not replace skill.
A mythological action roguelite gives story and cosmetics, and difficulty is voluntary (an opt-in heat system). Metric: a
newcomer's win rate with full meta-upgrades and without. A big gap means meta-progression has become
mandatory grind. Run bands: [roguelike-runs.json](../assets/targets/roguelike-runs.json); genre
details: the `game-genres` skill (roguelike).

### 7.5 Idle math

Pecorella, The Math of Idle Games, Part I (2016):

```text
price of the next one:  cost_next = base · r^owned
buy n at once:          cost = b · r^k · (r^n − 1) / (r − 1)        k — already owned
max affordable:         n_max = floor( log_r( c · (r − 1) / (b · r^k) + 1 ) )   c — money
production:             production = base · owned · multipliers
example: a lemonade-stand idle tycoon, r = 1.07, base ≈ 4, 1.67 per second
```

An exponential price against a linear-multiplicative income creates "walls". They are removed with
multipliers or prestige.

### 7.6 Gacha and ethics

- Mechanics (Wikipedia, Gacha game): soft pity, hard pity, spark (exchanging accumulated pulls for a
  chosen reward), 50/50.
- Model `[calc]`: at a 0.6% base and a hard cap of 90 with no soft pity, the expected number of pulls
  is 69.7, and the cap fires in 58.5% of cases. This is a model, not a specific game's data. A leading gacha RPG's
  rates (0.6% base, hard cap 90) agree across secondary guides; no official page was found.
- Regulation: kompu gacha was banned in Japan in 2012, China requires odds disclosure, Belgium and
  the Netherlands have their own position on loot boxes, the FTC fined a gacha publisher $20 million. Apple
  (App Store 3.1.1) requires loot-box odds to be disclosed before purchase.
- For a game without monetization only the guarantees are useful: pity timer, duplicate protection,
  odds disclosure. Risks and fixes: the symptom table in `reference/balance-check.md` (economy and
  monetization).

### 7.7 How to measure an economy

A bot-player simulation over N days or runs writes one JSONL row per session: `gold`, `level`,
`unlocked` (row schema: SKILL.md § Measured balance loop). Look at the median and p90 of currency
balance per day, time to key unlocks, the share of currency spent. The collected sources give no
public numeric benchmarks for these metrics: bands are set from the golden path and a reference and
marked as assumptions. Template: [economy-progression.json](../assets/targets/economy-progression.json).

## 8. Rating and matchmaking

**Elo.**

```text
E_A = 1 / (1 + 10^((R_B − R_A) / 400))
R_A' = R_A + K · (S_A − E_A)          S_A — 1, 0.5 or 0
+100 points → 64%, +200 → 76%, +400 → 10 times the odds   [calc]
K: FIDE 40 (newcomers, juniors) / 20 (below 2400) / 10 (2400+); USCF K = 800 / (Nₑ + m)
```

A team-sport variant is World Football Elo with tournament weight, a goal-difference multiplier and
+100 for the home side ([4.7](#47-sports-sims-player-and-team-ratings)).

**Glicko-2** (Glickman, PDF rev. 2022-03-22). Rating r, deviation RD (uncertainty) and volatility σ.

```text
start: r = 1500, RD = 350, σ = 0.06
τ (constrains the change in volatility) in the range 0.3–1.2
95% interval: r ± 2 · RD
rating period — on average at least 10–15 games per player
```

**TrueSkill** (Herbrich, Minka, Graepel, NIPS 2006; Microsoft Research). A Bayesian rating for teams
and FFA.

```text
start: μ = 25, σ = 25/3 ≈ 8.33; displayed rating μ − 3σ
games to estimate skill: 1v1 — 12; 4v4 — 46; 4 teams of 4 — 20; 8-player FFA — 3
with a high-variance game — up to 3 times more
```

**OpenSkill** (Joshy, 2024, arXiv 2401.05451). An open alternative to TrueSkill on models such as
Plackett-Luce. Faster, supports many teams.

| Situation | What to use | Why |
| --- | --- | --- |
| 1v1 duel, simplicity over precision | Elo | One formula, players understand it. No uncertainty: slow calibration, smurfs |
| 1v1 duel with infrequent games (fighting, CCG, RTS) | Glicko-2 or OpenSkill | Accounts for uncertainty |
| Teams, FFA, battle royale | TrueSkill-class or OpenSkill | Rates the player within a team |
| Option strength in a simulation | Elo or Glicko-2 over options (character, faction, deck) treated as "players" | Reduces the matchup matrix to one scale. Still look at the matrix: intransitivity is lost in one number |

Matchmaking that optimizes only queue time is a typical mistake. Skill-based matchmaking hides
option imbalance ([2.4](#24-when-to-nerf-data-frameworks)). More on competitive modes: the
`game-genres` skill.

## 9. Numeric benchmarks

Reliability: **P** — primary source read; **S** — secondary source or old data; **U** — a single
claim, `[unverified]`; **C** — reproducible calculation.

Benchmarks are a starting point, not a standard. Someone else's numbers carry over to your game with
a caveat: in a MOBA the unit of balance is the champion, in a CCG the deck, in an RTS the faction.

### 9.1 Balance bands and sides

| Metric | Benchmark | Context | Source | Reliability |
| --- | --- | --- | --- | --- |
| Hero win-rate band, mass tier | 49% … 54.5%; ceiling down to 52.5% at 5× average ban rate | MOBA, Average Play | MOBA framework 2019 | P |
| Win-rate band, experienced | 49% … 54%; ceiling down to 52% at 5× ban rate | MOBA, top 10% | MOBA framework 2019 | P |
| Ban rate and presence threshold | elite: ban 45%, presence from 5%; pro: presence 90% in a patch | MOBA | MOBA framework 2019, 2020 | P |
| Power-creep failsafe | more than 50% of changes are buffs → nerf the leaders | MOBA | MOBA framework 2020 | P |
| Meta diversity | Average 81%, Skilled 87%, Elite 30%, Pro 36% | MOBA, one 2020 patch | MOBA framework 2020 | P |
| Hero win-rate band | 45–55% | Hero shooter | developer blog 2025 | P |
| Faction matchup band | about 55:45 acceptable, past 60:40 investigate; skill-adjusted | Sci-fi RTS | developer panel 2010 | P |
| Corrective deck change | WR 55%+ and play rate 15%+ | Digital card game, 2021 | patch notes per outof.games | S |
| Nerf at a "normal" win rate | about 53%, nerfed for frustration | Digital card game, 2020 | outof.games, designer interview | S |
| White's advantage | 54–55% score (54.95% over 739,769 games) | chess | Wikipedia per chessgames.com 2015 | P |
| Black's advantage before the komi change | 51.855% at komi 5.5 → komi 6.5 | go, Nihon Ki-in 2002 | Wikipedia, Komi | P |
| Standard komi | 6.5 (Japan, Korea); 7.5 (China, AGA) | go | Wikipedia, Komi | P |
| Side skew | one side 53.5% in pubs, 52.6% in pro | MOBA, 2026 patch | pro-match stats tracker, 2026 | P |
| Side skew by map | defender round share 45.2% … 53.1% | tactical team shooter, Q1–Q3 2024 | Abios | S |
| First move | 51.3% (2013) → "close to 50-50" (2015) → 52.15% (2018) | Digital card game | community wiki; Vicious Syndicate | S / P |
| First move by archetype | aggro above 10 pp; fastest aggro mirror 24 pp | Digital card game, 2018 | Vicious Syndicate | P |
| First move | 52.3–53% for the first player | Trading-card game limited format, 2025 | 17lands public data | C |
| Viable roster share | a crossover fighter ~10/54; a classic arcade fighter ~16/16; an anime fighter ~23/23 | fighting games | Sirlin Part 2 | P |
| Number of matchups | n(n − 1)/2: 17 → 153, 20 → 190 | balance difficulty growth | Sirlin Part 3 | P |

### 9.2 Combat, weapons and formulas

| Metric | Benchmark | Context | Source | Reliability |
| --- | --- | --- | --- | --- |
| Armor by division | +1% EHP per point; DR 100 → 50%, 300 → 75% | MOBA | community wiki + calc | P |
| Damage-reduction cap | 75% → effective lifetime no more than ×4 | MMORPG | community wiki (page marked outdated) | S |
| Armor by attacker level | DR = R / (R + 400 + 85·L) for L 1–59 | MMORPG, classic patch | community wiki | S |
| Damage formula with level | ((2L/5 + 2) · power · Atk/Def)/50 + 2; spread 0.85–1.00; STAB 1.5 | Creature-collecting JRPG, fifth generation | Smogon | P |
| Damage and fire rate | main rifle: 39 body, 156 head, 9.25 shots/s | Tactical hero shooter, 2020 | Inven Global; sources disagree (156 or 160) | S |
| Body TTK | 4 shots, ≈ 0.32 s against a 150 target | Tactical hero shooter, main rifle | calc from the row above | C |
| Army scale | square law: 2× numbers = 4× strength; 20 versus 10 → 17.3 survivors | attrition combat | Lanchester 1916; calc | P / C |
| Overkill markup | +30–40% strength over the price of heavy units | A WWII RTS | Qumsieh 2015 | S |
| Combo proration | normals 90%, lights 80%, low K 70%, throws 50% | Anime fighter | Dustloop | P |
| Super minimum damage | 20% for most Overdrives | Anime fighter | Dustloop | P |
| Frame duration | 16.7 ms at 60 fps | fighting, action | calc | C |
| Simple reaction | vision ~190 ms (≈ 11–12 frames), hearing ~160 ms | humans, college age | Wikipedia, Mental chronometry | P |

### 9.3 Racing, sports, difficulty, puzzles

| Metric | Benchmark | Context | Source | Reliability |
| --- | --- | --- | --- | --- |
| Race script | AI targets from +500 to −500 m around the player; modifier → 0 in the last 20% of the race | Arcade off-road racer, 2009 | Jimenez, Game Developer | P |
| AI lap bonus | +0.05 / +0.025 / 0 over three laps (skill 0..1) | Arcade off-road racer | Jimenez | P |
| Items by deficit | table by distance to the leader, 10 thresholds | Kart racer | community wiki | S |
| Match weight in Elo | K 60 (World Cup) … 20 (friendlies); +100 home | football | World Football Elo, Wikipedia | P |
| Forgiving mechanics | half gravity at the jump apex; wall jump from 2 px | Precision platformer | Thorson 2020 | P |
| Puzzle difficulty measure | time, moves and solver count strongly correlate (r = −0.95) | Sokoban, ~2000 solutions | Jarušek, Pelánek 2010 | P |
| What predicts difficulty | state-space size r ≈ −0.1; solution length 0.30 / 0.47; decomposition 0.63 / 0.82 | Sokoban | Jarušek, Pelánek 2010 | P |
| Difficulty spread of similar levels | median from 1 minute to almost 1 hour | Sokoban, 4 boxes | Jarušek, Pelánek 2010 | P |
| Hidden DDA | scale 1–10; Normal: starts at 4, band 2–7 | Survival horror action game, 2005 | Wikipedia per the official strategy guide | S |
| Sustain Peak / Relax / horde | 3–5 s / 30–45 s / 90–180 s | Co-op zombie shooter AI director | Booth 2009 | P |

### 9.4 Probability, decks, economy, ratings, sampling

| Metric | Benchmark | Context | Source | Reliability |
| --- | --- | --- | --- | --- |
| Resource consistency target | 89 + M % to have the color by turn M on the play, given ≥ M lands | Karsten's rule | Karsten 2022 | P |
| Resources in a deck | 17 of 40 (16–18); 25 of 60 at an average mana value of 3 | Trading-card game | Karsten 2022; Draftsim | P / S |
| Hypergeometric, 17/40 | ≥ 3 by turn 3: 84.5% on the play, 90.4% on the draw; hand 2–5: 87.8% | no mulligan | deck_odds.py | C |
| Card in a pool | 2 copies in 30 within 7 cards 41.8%; 1 copy in 12 within 9 cards 75% | no mulligan | deck_odds.py | C |
| Game length, mulligan | median 9 turns (p10–p90 6–13); mulligan in 11–13% of games | Trading-card game, limited format | 17lands | C |
| PRD 25% / 10% / 50% | C = 8.474% (by the 12th) / 1.475% (by the 68th) / 30.21% (by the 4th) | crits, procs | calc | C |
| 7-bag | no more than 12 pieces between I pieces; at most 4 S/Z in a row | Falling-block puzzle guideline | community wiki | P |
| Pity timer | Legendary 5% per pack, cap 40; Epic 21%, cap 10 | Digital card game | community wiki per the support page, 2023 | P |
| Expected number of pulls | 69.7 at a 0.6% base and cap 90 | gacha model without soft pity | calc | C |
| Idle price growth | r = 1.07 | Idle tycoon game | Pecorella 2016 | P |
| Fantasy MMORPG XP curve | doubles every ~7 levels; 99 = 13,034,431 XP | exponential progression | community wiki | P |
| Elo: expectation | +100 → 64%, +200 → 76% | ratings | Wikipedia + calc | P |
| Glicko-2: start | 1500 / RD 350 / σ 0.06; τ 0.3–1.2 | — | Glickman 2022 | P |
| TrueSkill: games to estimate | 1v1 12; 4v4 46; FFA-8 3 | up to ×3 with variance | Microsoft Research | P |
| Sample for a share of ±5 / ±3 / ±2 / ±1 pp | 385 / 1,068 / 2,401 / 9,604 games | 95%, p = 0.5 | sample_size.py margin | C |
| Tell 52% from a fixed 50% | 4,904 (two-sided α 0.05); 3,863 (one-sided) | power 80% | sample_size.py vs | C |
| Tell 50% from 52% between versions | 9,806 per version | power 80%, α 0.05 | sample_size.py diff | C |

## 10. Draft target bands

### How many matches you need

All numbers use the normal approximation for proportions, power 80%. Script:
[sample_size.py](../scripts/sample_size.py).

```bash
python scripts/sample_size.py margin 0.02            # n = 2401: share known to ±2 pp (95%)
python scripts/sample_size.py vs 0.50 0.52           # n = 4904: one sample against a fixed 50%, two-sided α 0.05
python scripts/sample_size.py vs 0.50 0.52 --alpha 0.10   # n = 3863: same, one-sided α 0.05
python scripts/sample_size.py diff 0.50 0.52         # n = 9806 per group, 19612 total: two groups, before and after a change
```

Comparing two versions (`metrics_compare.py` runs a two-proportion z-test) needs 9,806 games per
version. For slices count games per group: each option's win rate to ±2 pp needs 2,401 games per
option. A "match" here is any outcome unit: game, fight, run, race, level attempt.

### Ready targets.json sets

Starting bands for different game types live in [assets/targets/](../assets/targets/README.md).
Format: [metrics_compare.py](../scripts/metrics_compare.py) — the key is a metric-name pattern, the
first match wins, so the matchup pattern `pick=*,opp_pick=*` sits above the general `pick=*`. The
`pick` and `opp_pick` fields are neutral: character, hero, faction, deck or build. Almost all numbers
in the sets are assumptions; replace them with your own.

| Game type | File | Where to take the numbers from |
| --- | --- | --- |
| 1v1 duel: fighting, RTS, card, board, chess-like | [pvp-duel.json](../assets/targets/pvp-duel.json) | Sides and first move — [2.5](#25-starting-asymmetry-first-move-and-sides) (chess 54–55%, digital card game 52%, go komi). Option band — [2.4](#24-when-to-nerf-data-frameworks) (45–55%, RTS 55:45). Matchups — [2.2](#22-intransitive-balance-the-payoff-matrix), [4.5](#45-fighting-games-frame-data-and-damage-scaling) |
| Team PvP: MOBA, hero shooter, shooter, sports | [team-pvp.json](../assets/targets/team-pvp.json) | Hero band — MOBA framework 49–54.5%, hero shooter 45–55%. Sides — MOBA, tactical shooter ([9.1](#91-balance-bands-and-sides)). TTK and weapon roles — [4.2](#42-shooters-weapons-ttk-spread-and-range). Sports — Elo and home advantage ([4.7](#47-sports-sims-player-and-team-ratings)) |
| Roguelike, roguelite, run | [roguelike-runs.json](../assets/targets/roguelike-runs.json) | The teaching rig [example_runs_sim.py](../scripts/example_runs_sim.py) writes these fields. Meta-progression and the newcomer gap ([7.4](#74-meta-progression)), encounter pacing ([6.3](#63-ai-director-left-4-dead)), genre — the `game-genres` skill |
| Levels: platformer, action, puzzle, campaign | [levels.json](../assets/targets/levels.json) | Reaction windows and trial chains ([4.8](#48-action-and-platformers-difficulty-curves-and-reaction-windows)), puzzle difficulty estimation ([4.9](#49-puzzles-estimating-difficulty)), difficulty curve ([7.3](#73-xp-curves)) |
| Economy and progression: RPG, F2P, idle, city builder | [economy-progression.json](../assets/targets/economy-progression.json) | Golden path and Cook's chains ([7.1](#71-sources-sinks-converters)), XP curves and level gaps ([7.3](#73-xp-curves), [4.1](#41-rpg-stats-levels-and-level-gaps)), idle ([7.5](#75-idle-math)) |
| Special case of a duel: card game with the resource in the deck | [card-duel.json](../assets/targets/card-duel.json) | Karsten, 17lands, digital card game ([4.10](#410-card-and-board-games)); the `mana_screw` field |

**Median and tail at once.** A numeric metric can take a list of bands, each with its own statistic;
`metrics_compare.py` prints one line per band, tagged `[stat]`. That is how
[levels.json](../assets/targets/levels.json) bounds both the median and the p90 of attempts. A weapon
example (the numbers are an assumption):

```json
"num:ttk_ms@weapon=*": [{"min": 300, "stat": "median"}, {"max": 1500, "stat": "p90"}]
```

The median stops a weapon from killing instantly; p90 stops fights from dragging on. The same trick
works for match length, run time and time to unlock.

Metrics come from JSONL with the row schema of SKILL.md § Measured balance loop, for a duel for
example: `design_metrics.py --rate win --rate comeback --num turns --by went_first --by pick --by
pick,opp_pick --by bot`. How to read the duel bands:

| Key | Band in pvp-duel.json | Where from | Status |
| --- | --- | --- | --- |
| `rate:win@went_first=true` | 48–52% | First-move skew no more than 4 pp: a digital card game's 52.15% was considered a problem; chess lives with 54–55% but has no compensation, and go introduced it (komi). The lower bound is symmetric | Grounded in sources, width is the compiler's decision |
| `rate:win@pick=*,opp_pick=*` | 35–65% | No public number for matchups. Sirlin: fix counter-matchups in a targeted way. In trading-card game draft, archetype matchups are narrower: 50 ± 5 pp | Assumption |
| `rate:win@pick=*` | 45–55% | In a bot round-robin an option's average share is 50% by construction. For people — hero shooter 45–55%, MOBA framework 49–54.5% with "the more popular, the lower the threshold", sci-fi RTS 55:45 | Grounded in sources |
| `spread:win@pick` | no more than 10 pp | Consistent with the 45–55% band | Assumption |
| `rate:win@bot=random` | lower is better | If a random bot often beats a smart one, decisions matter little (SKILL.md § Measured balance loop) | Direction only |
| `rate:comeback` | at least 20% | Pillar "a comeback is possible until the end". Trading-card game: the life leader at mid-game loses 44% (17lands); the off-road racer keeps the race open until the last 20%. The number depends on the "behind" scale | Assumption backed by data |
| `num:turns@went_first=true` | median 7–12 | Set from the pillar "a match of N minutes" and a reference. For real-time games — `duration_min` | Assumption |

Not in the sets: meta diversity (effective number of options 1 / Σ p², or the share of viable
options — by analogy with the MOBA framework's meta diversity of 81–87%) and the meta equilibrium are computed
separately: [meta_equilibrium.py](../scripts/meta_equilibrium.py) on the matchup matrix. TTK, curves
over time and pick shares are written into JSONL as ready numbers.

## 11. Systems designer's tools

| Tool | What for | Notes |
| --- | --- | --- |
| [Machinations](https://machinations.io/) | Simulating economies and loops in the browser | Adams and Dormans notation: sources, pools, converters, sinks. Free tier to start |
| Google Sheets / Excel | Cost curves, STK and TTK tables, golden path, XP curves, frame data | Techniques in Schreiber and Romero's book (2021) |
| This skill's scripts | Cost curve, meta equilibrium, pool odds, metrics and bands | [cost_curve.py](../scripts/cost_curve.py), [meta_equilibrium.py](../scripts/meta_equilibrium.py), [deck_odds.py](../scripts/deck_odds.py), teaching rigs [example_sim.py](../scripts/example_sim.py) (duel) and [example_runs_sim.py](../scripts/example_runs_sim.py) (runs), [design_metrics.py](../scripts/design_metrics.py), [metrics_compare.py](../scripts/metrics_compare.py), [sample_size.py](../scripts/sample_size.py) |
| Python, Jupyter, Monte Carlo | Simulating fights, races, runs, economies; Lanchester models | Attrition combat is easier to compute numerically than analytically |
| [AnyDice](https://anydice.com/) | Dice distributions | Its own mini-language, by Jasper Flick, free |
| [Tabletop Simulator](https://www.tabletopsimulator.com/) | A quick digital prototype of a board or card game | Import your own assets, Scripting API. Paid |
| Paper and cards | First prototype, the "is it fun" check | For board and card games almost always faster than code (the `rapid-prototyping` skill) |

Bots and automated playtesting: the `playtesting` skill and SKILL.md § Measured balance loop.

## 12. Sources

### Balance and math

| Source | Author, year | Why read it |
| --- | --- | --- |
| [Game Balance](https://www.routledge.com/Game-Balance/Schreiber-Romero/p/book/9781498799577) | Ian Schreiber, Brenda Romero, CRC 2021, paid | The most complete book: economies, probability, PvE and PvP progression, analytics, payoff matrices. No dedicated combat chapter |
| [Game Balance Concepts](https://gamebalanceconcepts.wordpress.com/) | Ian Schreiber, 2010, free | L3 cost curves, L4–L5 probability, L6 situational balance, L7 progression, L8 metrics, L9 intransitivity |
| [Level 3: Transitive Mechanics and Cost Curves](https://gamebalanceconcepts.wordpress.com/2010/07/21/level-3-transitive-mechanics-and-cost-curves/) | Ian Schreiber, 2010 | The step-by-step cost-curve method |
| [Game Mechanics: Advanced Game Design](https://www.oreilly.com/library/view/-/9780132946728/) | Ernest Adams, Joris Dormans, 2012 | Internal economy, loops, Machinations |
| [Engineering emergence](https://eprints.illc.uva.nl/id/eprint/2118/) | Joris Dormans, PhD, 2012 | The primary source of the Machinations formalism |
| [MDA](https://users.cs.northwestern.edu/~hunicke/MDA.pdf) | Hunicke, LeBlanc, Zubek, 2004 | Which layer an imbalance lives on |
| [Balancing Multiplayer Games, Part 1](https://www.sirlin.net/articles/balancing-multiplayer-games-part-1-definitions), [Part 2](https://sirlin.net/articles/balancing-multiplayer-games-part-2-viable-options), [Part 3](https://www.sirlin.net/articles/balancing-multiplayer-games-part-3-fairness), [Part 4](https://www.sirlin.net/articles/balancing-multiplayer-games-part-4-intuition) | David Sirlin, 2014 | Definitions, Yomi Layer 3, tiers, fairness. Part 4 not read |
| [Playing to Win](https://www.sirlin.net/ptw) | David Sirlin | Why competitive players will find the dominant strategy |
| [How Not To Sort By Average Rating](https://www.evanmiller.org/how-not-to-sort-by-average-rating.html) | Evan Miller, 2009 | The Wilson lower bound for small samples |
| [MOBA champion balance framework](https://www.leagueoflegends.com/en-us/news/dev/dev-champion-balance-framework/) | MOBA developer, 2019 | Win-rate, ban-rate and presence thresholds by segment |
| [MOBA balance framework update](https://www.leagueoflegends.com/en-us/news/dev/dev-balance-framework-update/) | MOBA developer, 2020 | Power-creep failsafe, meta diversity |
| [Hero shooter dev blog: the balancing act](https://overwatch.blizzard.com/en-us/news/24214498/weekly-recall-the-balancing-act/) | Scott Kennedy, 2025 | The 45–55% band in a hero shooter, ban rate, hero feel |
| [Sci-fi RTS: the balancing act](https://news.blizzard.com/en-us/article/1136961/starcraft-ii-the-balancing-act) | RTS developer, convention panel 2010 | Adjusted win percentage, 55:45 and 60:40 thresholds |
| [First-move advantage in chess](https://en.wikipedia.org/wiki/First-move_advantage_in_chess) | Wikipedia | White's score share by database and year |
| [Komi (go)](https://en.wikipedia.org/wiki/Komi_(go)) | Wikipedia | Point compensation for the second player, history of values |

### Combat math and genres

| Source | Author, year | Why read it |
| --- | --- | --- |
| [You Smack The Rat for ??? Damage](https://jmargaris.substack.com/p/you-smack-the-rat-for-damage) | James Margaris, 2024 | Comparing damage and armor formulas: subtraction, percentage, division, hybrid |
| [Armor (MOBA community wiki)](https://wiki.leagueoflegends.com/en-us/Armor) | MOBA community wiki | Division formula, EHP, negative armor |
| [Armor (MMORPG community wiki)](https://warcraft.wiki.gg/wiki/Armor) | MMORPG community wiki | Armor with a level-dependent constant, 75% cap; the page is marked outdated |
| [BW Complete Damage Formula](https://www.smogon.com/bw/articles/bw_complete_damage_formula) | Xfr, Bond697, Kaphotics, Smogon | Creature-collecting JRPG damage formula with level and modifier order |
| [Lanchester's laws](https://en.wikipedia.org/wiki/Lanchester%27s_laws) | Wikipedia | Linear and square laws, history |
| [Using Lanchester Attrition Laws for Combat Prediction in StarCraft](https://ojs.aaai.org/index.php/AIIDE/article/view/12780) | Stanescu, Barriga, Buro, AIIDE 2015 | Lanchester as a quick skirmish-outcome predictor |
| [Opportunity, Power and Relativity](https://www.gamedeveloper.com/design/balancing-multiplayer-games-opportunity-power-and-relativity) | Peter Qumsieh, 2015 | Army value, overkill, heavy-unit markup |
| [How a military-shooter studio decides which weapons to nerf](https://www.charlieintel.com/black-ops-cold-war/how-treyarch-decides-which-weapons-to-nerf-in-black-ops-cold-war-65738/) | Charlie Intel, 2020, quoting Tony Flame | "TTK is king": weapon balance around the base TTK |
| [Tactical hero shooter weapon guide: the main rifle](https://www.invenglobal.com/articles/11138/valorant-weapon-guide-the-vandal) | Inven Global, 2020 | Damage and fire rate for the TTK example |
| [Anime fighter: damage](https://www.dustloop.com/w/GGST/Damage), [Anime fighter: frame data](https://www.dustloop.com/w/GGST/Frame_Data) | Dustloop Wiki | Proration, R.I.S.C., guts, minimum damage; frame-data definitions |
| [Advanced racing game AI (postmortem)](https://www.gamedeveloper.com/design/the-pure-advantage-advanced-racing-game-ai) | Eduardo Jimenez, 2009 | Why rubber banding is bad and how a race script works |
| [Kart racer item probability distributions](https://www.mariowiki.com/Mario_Kart_8_item_probability_distributions) | Kart racer community wiki | Items by distance to the leader |
| [World Football Elo Ratings](https://en.wikipedia.org/wiki/World_Football_Elo_Ratings) | Wikipedia | Elo for team sports: match weight, goal difference, home side |
| [Forgiveness in a precision platformer](https://maddymakesgames.com/articles/celeste_and_forgiveness/) | Maddy Thorson, 2020 | Forgiving platformer mechanics |
| [Mental chronometry](https://en.wikipedia.org/wiki/Mental_chronometry) | Wikipedia | Reaction time, Hick's law |
| [Human Problem Solving: Sokoban Case Study](https://www.fi.muni.cz/adaptivelearning/documents/sokoban.pdf) | Petr Jarušek, Radek Pelánek, FI MU 2010 | Which metrics predict puzzle difficulty |
| [Difficulty Rating of Sudoku Puzzles](https://arxiv.org/abs/1403.7373) | Radek Pelánek, 2014 | A human-solving model beats simple metrics |

### Card and board games

| Source | Author, year | Why read it |
| --- | --- | --- |
| [How Many Sources Do You Need to Consistently Cast Your Spells? A 2022 Update](https://www.tcgplayer.com/content/article/How-Many-Sources-Do-You-Need-to-Consistently-Cast-Your-Spells-A-2022-Update/dc23a7d2-0a16-4c0b-ad36-586fcca03ad8/) | Frank Karsten, TCGplayer, 2022 (upd. 2025) | The 89 + M % threshold, source tables |
| [How Many Lands Do You Need in Your Deck? An Updated Analysis](https://www.tcgplayer.com/content/article/How-Many-Lands-Do-You-Need-in-Your-Deck-An-Updated-Analysis/cd1c1a24-d439-4a8e-b369-b936edb0b38a/) | Frank Karsten, TCGplayer, 2022 | Resource-count regression |
| [How many lands in a 40-card deck](https://draftsim.com/mtg-40-card-deck-number-of-lands/) | Draftsim, 2024 | Karsten retold: 17/40 |
| [First-move coin differential by archetype](https://www.vicioussyndicate.com/?p=14794) | Vicious Syndicate, 2018 | How to measure first-move advantage by archetype |
| [Second-player coin card](https://hearthstone.wiki.gg/wiki/The_Coin), [Card pack](https://hearthstone.wiki.gg/wiki/Card_pack) | Digital card game community wiki | Second-player compensation; pity timers |
| [A digital card game's card balance philosophy](https://hearthstone.blizzard.com/en-gb/blog/12383909) | Eric Dodds, 2014 | Nerf criteria: non-interactivity, frustration |
| [Card game dev interview recap](https://outof.games/comments/165611) | outof.games, ~2021, interview with Travis Boese | "All cards at 50% is not the goal", the "home" deck |
| [The most popular decks before a balance patch](https://outof.games/news/2927-the-12-most-popular-runeterra-decks-before-patch-25/) | outof.games, 2021 | 55% WR and 15% play-rate thresholds |
| [Card game designer on card balance](https://outof.games/news/2215-riots-rubinzoo-discusses-recent-runeterra-card-changes-card-balance-design-process-and-more/) | Steve Rubin, 2020 | Nerf for frustration at a win rate around 53% |
| [Balance Update – February 8, 2023](https://marvelsnap.com/?p=162) | Glenn Jones, 2023 | Mobile card battler metrics: cube contribution, clusters, watchlist |
| [Designing a mobile card battler (GDC talk)](https://gdcvault.com/play/1029024/Designing-MARVEL-SNAP) | Ben Brode, GDC 2023 | Short matches, stake and retreat |
| [Standard ban list, 2021](https://nullsignal.games/blog/ban2106/) | Card game organized-play group, 2021 | Side balance in an asymmetric CCG |
| [Nuts & Bolts #13: Design Skeleton Revisited](https://magic.wizards.com/en/news/making-magic/nuts-bolts-13-design-skeleton-revisited-2021-03-22) | Mark Rosewater, 2021 | The set-skeleton template |
| [New World Order](https://magic.wizards.com/en/news/making-magic/new-world-order-2011-12-05), [Lenticular Design](https://magic.wizards.com/en/articles/archive/making-magic/lenticular-design-2014-03-31) | Mark Rosewater, 2011, 2014 | Complexity budget, vanilla test, lenticular cards |
| [Ten Things Every Game Needs, Part 1](https://magic.wizards.com/en/news/making-magic/ten-things-every-game-needs-part-1-2011-10-24) | Mark Rosewater, 2011 | Catch-up feature and inertia |
| [A trading-card game's mulligan rule change](https://magic.wizards.com/en/news/announcements/london-mulligan-2019-06-03) | Trading-card game publisher, 2019 | Mulligan design |
| [Metrics-driven design and balance of a deckbuilding roguelike (GDC talk)](https://www.gdcvault.com/play/1025731/Slay-the-Spire-Metrics-Driven) | Anthony Giovannetti, GDC 2019 | Balancing a single-player deckbuilder with telemetry |
| [17lands metrics definitions](https://www.17lands.com/metrics_definitions), [public datasets](https://www.17lands.com/public_datasets) | 17Lands | GIH WR, GNS WR, IIH; draft games and replays |
| [Procedurally generated unique-deck card game](https://en.wikipedia.org/wiki/KeyForge) | Wikipedia | Balance at the deck-generator level |

### Probability, randomness, difficulty, ratings

| Source | Author, year | Why read it |
| --- | --- | --- |
| [Falling-block puzzle random generator](https://tetris.wiki/Random_Generator) | Falling-block puzzle community wiki | The 7-bag and its bounds |
| [AI systems of a co-op zombie shooter](https://steamcdn-a.akamaihd.net/apps/valve/2009/ai_systems_of_l4d_mike_booth.pdf) | Michael Booth, 2009 | AI Director, pacing phases |
| [The Case for Dynamic Difficulty Adjustment in Games](https://dl.acm.org/doi/10.1145/1178477.1178573) | Robin Hunicke, ACE 2005 | The DDA classic; full text not read |
| [Dynamic game difficulty balancing](https://en.wikipedia.org/wiki/Dynamic_game_difficulty_balancing) | Wikipedia | RE4, rubber banding, DDA risks |
| [Elo rating system](https://en.wikipedia.org/wiki/Elo_rating_system) | Wikipedia | Formula and K-factors |
| [Example of the Glicko-2 system](http://www.glicko.net/glicko/glicko2.pdf) | Mark Glickman, rev. 2022 | The Glicko-2 algorithm |
| [TrueSkill: A Bayesian Skill Rating System](https://www.microsoft.com/en-us/research/publication/trueskilltm-a-bayesian-skill-rating-system/) | Herbrich, Minka, Graepel, 2006 | Rating for teams |
| [OpenSkill](https://arxiv.org/abs/2401.05451) | Vivek Joshy, 2024 | Open alternative to TrueSkill |

### Economy and progression

| Source | Author, year | Why read it |
| --- | --- | --- |
| [Value chains](https://lostgarden.com/2021/12/12/value-chains/) | Daniel Cook, 2021 | Sources and sinks matched by power |
| [Loops and Arcs](https://lostgarden.com/2012/04/30/loops-and-arcs/) | Daniel Cook, 2012 | What repeats and what is played once |
| [Virtual Economies](https://mitpress.mit.edu/9780262027250/virtual-economies/) | Lehdonvirta, Castronova, MIT Press 2014 | Textbook: money, inflation, markets |
| [Monthly economic report, November 2024](https://www.eveonline.com/news/view/monthly-economic-report-november-2024) | A space MMO's economic council, 2024 | A public report on faucets and sinks |
| [The Math of Idle Games, Part I](https://www.gamedeveloper.com/design/the-math-of-idle-games-part-i) | Anthony Pecorella, 2016 | Exponential price formulas |
| [Experience table](https://runescape.wiki/w/Experience) | A fantasy MMORPG's community wiki | Exponential XP curve |
| [A roguelike developer's blog](https://www.gridsagegames.com/blog/) | Josh Ge, 2013–2026 | Mastery over meta-progression |
| [Gacha game](https://en.wikipedia.org/wiki/Gacha_game) | Wikipedia | Pity, spark, regulation |
| [App Store Review Guidelines](https://developer.apple.com/app-store/review/guidelines/) | Apple | 3.1.1: loot-box odds disclosure |

### Disagreements

1. **Stronger or weaker.** Sirlin — introduce strong; Schreiber — when in doubt, weaker. Resolution:
   internal test versus release ([2.4](#24-when-to-nerf-data-frameworks)).
2. **50% as the goal.** The MOBA framework holds 49–54.5%, the hero shooter 45–55%, the sci-fi RTS tolerates 55:45, the digital card game with champions says
   50% for every card is not the goal. Different units of balance: hero, faction, deck. Set the band
   on the unit the player chooses.
3. **First move is tolerated differently.** A digital card game considered 52.15% a problem, trading-card game limited format
   lives with 52.3–53%, chess with 54–55% without compensation, go introduced komi at 51.9%. What
   decides is not the number but whether the game has a compensation and alternation mechanism.
4. **Armor formula.** Margaris recommends the "ratio" hybrid by default and advises against
   percentage reduction; MOBAs use division; the MMORPG uses division with level and a cap.
   Resolution: the choice depends on whether you need invulnerability to weak attacks and whether
   armor stacks ([3.2](#32-damage-and-armor-formulas)).
5. **Rubber banding.** A kart racer openly helps those behind with items; the off-road racer dropped the rubber band
   for a race script. Resolution: a rule the player knows and that is the same for everyone is
   accepted better than a hidden adjustment.
6. **Tactical hero shooter: guides disagree on the numbers** (156 or 160 to the head, 39 or 40 to the body,
   different fire rates). The TTK calculation is an example of the method, not a reference value.
7. **Tactical team shooter: map sides.** Per Abios (Q1–Q3 2024) one map gives defenders 53.1% of rounds; csdb.gg snippets cited
   up to 58%, but the page returns empty tables. Samples and periods differ.
8. **Sirlin on bans:** against bans as a substitute for balance (Part 3), but admits they are
   unavoidable with 100+ characters (Part 2).
9. **Puzzle solution length** intuitively looks like a difficulty measure but correlates weakly
   (Spearman 0.47), and state-space size does not correlate at all (Jarušek, Pelánek, 2010).

### Gaps

- **Shooters:** no official studio TTK tables were found; two arena/battle-royale shooters' official TTK posts
  did not open; three other shooter studios are via media retellings (the studios'
  sites return empty pages). Tactical hero shooter damage comes from guides.
- **Fighting games:** the modern street fighter scaling scheme is from the SuperCombo glossary (wikitext via the API),
  without frame tables.
- **Racing:** exact kart racer item tables by distance threshold were not extracted. No public
  benchmarks for the finish time gap.
- **Sports sims:** no official rating methodology from the leading football sim. The Poisson models (Maher,
  Dixon–Coles) were checked by DOI metadata; the full texts were not opened.
- **RTS:** no recent official sci-fi RTS matchup win rates, only 2010; historical RTS counter-bonus tables were
  not checked.
- **MOBA:** no public "hard counter" thresholds were found; MOBA and tactical shooter side data come from
  trackers (a pro-match stats tracker, Abios), not from the developer.
- **Card games:** typical GIH WR bands, official patch notes of the digital card game, Brode's GDC 2023 talk, Pecorella
  parts II–III, and Marc LeBlanc's "Feedback Systems and the Dramatic Structure of Competition" (GDC
  1999) were not opened.
- **Economy:** no public benchmarks (currency accumulation speed, time to unlocks), only Cook's method
  and the golden path.
- **Schreiber and Romero's book:** the contents of the combat-related chapters were not checked, only
  the table of contents.

Related: the `balance-check` procedure in `reference/balance-check.md` (symptom → fix), the
`game-genres` skill (genre principles), the `playtesting` skill (metrics and bots), the
`game-design-doc` skill (design frameworks and review), the `game-ai` skill (simulators and AI).
