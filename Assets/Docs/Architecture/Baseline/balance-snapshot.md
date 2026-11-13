# Representative Balance Snapshot

Captured from authored assets on 2026-11-13. These values are evidence for
regression review, not a declaration that the balance is final.

## Formula checkpoints

The EditMode baseline uses base maximum health 100, attack damage 2, dodge 0.05,
physical resistance 10, level 10, and attributes VIT 5 / STR 3 / DEX 2 / INT 4 /
FAI 2 / END 3 / WIL 2 / CON 4 / LCK 3. Current output:

- Maximum health: 125.
- Attack damage: 2.3.
- Dodge chance: 0.10.
- Physical resistance: 11.5.
- A 50-point physical hit against 20 resistance deals 40 damage.
- 40 poison buildup against 25 poison resistance adds 30 meter.

## Representative authored content

| Asset | Selected authored values |
| --- | --- |
| Knight Sword Strike | cooldown 6, stamina 10, base damage 4, Strength scaling 0.25 |
| Cleric Sacred Mending | cooldown 6, stamina 15, base heal 8, Faith scaling 0.25 |
| Warden | health 100, stamina 125, attack 1, speed 1; STR 5 / END 2 / CON 3 |
| Ghoul | health 75, stamina 100, attack 0.75, speed 1.25 |
| Golem | health 250, stamina 100, attack 1, speed 0.5 |
| Death Knight | health 350, stamina 150, attack 1.5, speed 1 |
| Revenant King | health 750, stamina 100, attack 1, speed 1 |
| Lich | health 2500, stamina 100, attack 1, speed 1 |

## Trace status

No reproducible whole-battle trace exists in the legacy runtime because random
state, time, coroutines, and animation callbacks are not injectable. Formula
checkpoints above are deterministic and executable. Full seeded traces become a
required artifact once Phase 3 supplies an explicit seed, simulation clock, and
trace sink.
