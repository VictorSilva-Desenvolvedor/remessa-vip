# Design log

Every hypothesis of the improvement loop (steps 6–8 of the measured balance loop in SKILL.md) is one
row, merged or rejected. The log stops rejected ideas from being re-tested and serves as the balance
history for patch notes.

## Baselines

| Date | Rig version (`--meta`) | Matches | Metrics file | Metrics out of band |
| --- | --- | --- | --- | --- |
| YYYY-MM-DD | sim=runs, bots=greedy, seeds=1-3000 | 3000 | `metrics/before.json` | `rate:win@character=rogue` 0.5%, `rate:win@character=warrior` 42.7% |

## Hypotheses

| Date | Hypothesis | Type | Source | Metric | Before | After | `metrics_compare.py` verdict | Playtest | Decision |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| YYYY-MM-DD | Rogue +10 health and +1 armor | data | systems-balance.md, combat math | `rate:win@character=rogue` | 0.5% | 8.6% | better, no worse | not needed | merged |
| YYYY-MM-DD | The coin for the second player in the duel | rule | balance-check.md, symptom table (first-move skew) | `rate:win@went_first=true` | 72.5% | 57.9% | better, but 5 × worse | not needed | rejected |
| | | data / rule / interface / onboarding | | | | | | | merged / rejected |

## Rejected ideas and why

- <Hypothesis>: <which metric got worse or which pillar was broken>. Do not repeat until <condition>.
