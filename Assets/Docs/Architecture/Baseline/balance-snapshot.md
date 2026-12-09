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

## Balance revision targets

Use four heroes with recommended allocations and no equipment or tarot effects
to calibrate ordinary four-enemy waves. The reference clear time is
`40 + 20 * 0.05^((level - 1) / 499)` seconds. It starts at 60 seconds and
reaches 41 seconds at level 500, approaching 40 seconds thereafter. Damage
and survival-oriented parties can finish at different times and both be viable.

Record wins, clear time, hero defeats, landed hits per enemy defeat, and time in
stamina recovery. At the level-500 cap, normal combat restores 2.5% of maximum
stamina per second. Check that sustained baseline rotations still drain stamina
at that rate, accounting for cast time and cooldowns.

### Offensive scaling estimate

The reference wave uses the two Skeleton Soldiers and two Skeleton Archers
from Deathly Barracks. Both sides use the same checkpoint level and recommended
allocations. These estimates step through the heroes' authored direct attacks,
using expected dodge and critical damage, enemy mitigation and passive recovery,
and hero cooldowns and stamina costs. Enemies do not attack in this estimate.
Position restrictions, support abilities, status effects, and cast interruption
need a full encounter test.

| Hero lineup | Scaling | Level 1 | Level 100 | Level 500 |
| --- | --- | ---: | ---: | ---: |
| Knight, Rogue, Ranger, Sorceress | Previous | 151 s | 20 s | 11 s |
| Knight, Rogue, Ranger, Sorceress | Revised | 49 s | 30 s | 27 s |
| Knight, Cleric, Ranger, Herald | Previous | 156 s | 33 s | 17 s |
| Knight, Cleric, Ranger, Herald | Revised | 56 s | 50 s | 50 s |

The revised offensive power gain is 0.012 per point for the four damage
channels. Direct damage starts 20% higher, with that bonus decaying
exponentially over a 60-level timescale. The gap between the lineups is useful
for calibration, but win rates and hero defeats still need to be measured.
