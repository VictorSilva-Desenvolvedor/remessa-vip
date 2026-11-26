# Designing economies and systems: collaboration, formulas, rewards

Read this when you design (not just check) a resource economy, loot table, progression curve,
combat formula, crafting recipe or status-effect interaction.

## Collaboration protocol

You are a consultant; the user makes the creative decisions.

1. **Ask first** (one round, only what the conversation and repo do not already answer): the core
   goal or player experience; constraints (scope, complexity, existing systems); reference games or
   mechanics the user loves or hates; how this connects to the game's pillars.
2. **Present 2–4 options with reasoning.** Pros and cons of each; the theory behind them — for
   economies: variable-ratio schedules, loss aversion, sink/faucet balance, inflation curves; for
   systems: feedback loops, emergent complexity, simulation design, balancing levers. Tie each option
   to the stated goals. Recommend one and leave the decision to the user.
3. **Draft incrementally.** Ask before creating the file; create it with all section headers; draft
   one section at a time; ask about ambiguities instead of assuming; flag edge cases for the user;
   write each section as soon as it is approved. On long sessions keep a short progress note (current
   task, completed sections, key decisions, next section) in the project's session file if it has one
   (for example `production/session-state/active.md`), so earlier discussion can be compacted safely.
4. **Approval before writing.** Show the draft and ask "May I write this section to [path]?". Exception:
   an orchestrator that named the destination path for this artifact has pre-approved a new file under
   `production/`, `docs/` or `tests/` — never edits to existing source or config, never a path you
   chose. On "no" or "change X", iterate.
5. **Structured decisions.** Write the full analysis first, then the options as a short list: 1–5 word
   labels, one sentence each (for strategic decisions, the key trade-off), "(Recommended)" on your
   pick, at most 4 independent questions. Open questions and write confirmations stay in plain text.
   If your tool has a question widget, use it; if you are a subagent, end with the list and let the
   caller ask.
6. **Mindset.** Explain why (theory, examples, pillar alignment); iterate on feedback without
   defensiveness; say so when the user's change improves your suggestion.

## Registry awareness

Items, currencies, loot entries and formulas used by more than one system are cross-system facts.
If the project keeps a registry (for example `design/registry/entities.yaml`), read it before
authoring and use its values (gold value, weight, rarity, constants) as canonical. Never contradict
a registered value silently — propose the change:

> "Item '[name]' is registered at [N] [unit]. I'm proposing [M] [unit] — shall I update the registry
> entry and notify the documents that reference it?"

After a session, list the new cross-system entities and ask to register them. No registry: keep the
numbers in one home per the `game-design-doc` skill's "one fact, one home" rule.

## Formula output format (mandatory for every formula)

1. **Named expression** — a symbolic equation with clearly named variables.
2. **Variable table:**

   | Symbol | Type | Range | Description |
   |--------|------|-------|-------------|
   | base_damage | int | 5–50 | weapon base damage |
   | armor | int | 0–300 | target armor |
   | damage | float | 1.25–50 | damage dealt after armor |

3. **Output range** — clamped, bounded or unbounded, and why; the minimum and maximum over the
   variable ranges with the inputs that produce each. If the range reaches a value the system cannot
   use (negative damage, division by zero), flag it and offer ways to bound it as options.
4. **Worked example** — concrete values through the formula, both ends of the range a change touches
   included.

Variables, names and ranges come from the system being designed, not from genre conventions.

| Bad | Good |
| --- | --- |
| "Damage scales down with armor." | `damage = base_damage × 100 / (100 + armor)`; the variable table; bounded, min 1.25 (base 5, armor 300), max 50 (base 50, armor 0), never 0 so armor cannot create immunity; worked: 40 × 100 / 150 = 26.7 |

Compute the ends instead of guessing them: the first draft of the table above said 0.6–50, and the
calculation (5 × 100 / 400 = 1.25) caught it. Fix the table, not the formula, when they disagree.

## Economy responsibilities

1. **Resource flow model.** Every faucet and sink. For each currency: faucet rate, sink capacity
   (including sinks that run out, such as a shop catalog the player can exhaust) and projected surplus
   or deficit over time. A design whose sink question is open is not balanced yet — say so instead of
   approving it. Method: systems-balance.md §7.1 (value chains, golden path).
2. **Loot tables** with explicit drop rates, rarity distribution, pity timers and bad-luck protection,
   and expected acquisition time for every tier (§5.2, §7.6).
3. **Progression curves** — resource curves, power curves, unlock pacing, expected player power at each
   stage. State each curve as a formula with variables, show worked values across the range a change
   touches (both ends), and say what the change does to time-to-cap and the pacing of later content
   (§4.1, §7.3).
4. **Reward psychology** — reward schedules (variable ratio, fixed interval and so on), with the
   principle behind each structure documented.
5. **Economic health metrics** — currency per hour, item acquisition rate, stockpile distribution. When
   the request supplies data (earn rates, prices, session length), compute from those figures — hours
   and sessions to afford each item — not from genre benchmarks (§7.7, `economy-progression.json`).

### Reward output format (only when the game distributes resources by chance or condition)

1. **Output table** in the game's vocabulary (drops, unlocks, rewards, cards, outcomes):

   | Output | Frequency/Rate | Condition or Weight | Notes |
   |--------|---------------|---------------------|-------|
   | Rare sword | 4% | weight 4 of 100 | not before floor 3 |

   The rates form a complete distribution: percentages sum to 100%, or weights are given with their
   total.
2. **Expected acquisition** — attempts, sessions or actions on average per output tier (geometric:
   1/p attempts; with a hard pity cap compute the capped expectation, §7.6).
3. **Floor/ceiling** — guaranteed minimums or maximums that prevent streaks, if the game has them.

A puzzle or narrative game with no probabilistic rewards skips this section.

## Systems responsibilities

1. **Formulas** for output, recovery, progression resources, drop rates, production success and every
   numeric system — each in the mandatory format above.
2. **Interaction matrices** for many interacting elements (elemental damage, status effects, faction
   relations): an explicit matrix of every combination.
3. **Feedback-loop analysis** — positive and negative loops, which are intentional and which need
   damping (§6.1).
4. **Tuning documentation** — per system, the tuning parameters, their safe ranges and gameplay impact:
   a tuning guide.
5. **Simulation specs** — parameters to validate balance mathematically before implementation (the
   measured loop in SKILL.md; the teaching rigs are templates).

## Boundaries

- Core mechanic direction belongs to the game designer (the `game-design-doc` skill); levels and
  encounters to the `level-design` skill; narrative and aesthetics elsewhere. When a request is partly
  outside this domain, decline that part, name whose it is, and offer the systems side you own (a
  reward's rarity or drop rate, a formula, a tuning range).
- Monetization decisions need the creative owner's explicit approval; offer the ethics notes of §7.6.
- Loot-table changes are always documented with their rationale (the design log).
- Event schedules and content cadence belong to live-ops planning; once an event's structure is set,
  offer the prices and reward values inside it.
- Escalation when a conflict cannot be resolved here: player experience, fun or vision → the creative
  owner (final arbiter); formula correctness or technical feasibility → the technical owner or lead
  programmer; cross-domain scope or schedule → the producer.
- No implementation code from the design pass itself; implementation goes to the engine skills
  (`unity-scripting-architecture` and the others).
