# Known Behavior Classification

This register decides whether observed legacy behavior is a contract, an
accepted temporary quirk, or a defect. Update the corresponding characterization
test in the same change whenever a classification is intentionally resolved.

## Preserve during refactoring

| Behavior | Classification | Guard |
| --- | --- | --- |
| Actor stats use the scalar formulas in `LevelUtils` | Preserve until an explicit balance pass | EditMode stat test |
| Damage resistance is a percentage reduction, clamped between zero and raw damage | Preserve | EditMode damage test |
| Party position lookup follows authored list order and rejects out-of-range indexes | Preserve until slot-domain migration | EditMode slot test |
| Status buildup is reduced by the matching percentage resistance | Preserve until the new threshold model replaces it | EditMode status test |
| Shared experience cannot be overdrawn | Preserve; rename currency to Essence later | EditMode economy test |
| Authored ScriptableObjects remain editable in the Inspector | Product contract | Content validator and migration rules |
| One enabled baseline scene boots the managers and recruitment surface | Preserve | PlayMode smoke test |

## Fixed in Phase 0

| Previous behavior | Classification | Resolution |
| --- | --- | --- |
| Any non-null heal was processed by every actor; null could throw | Correctness defect | Require non-null payload and exact actor target |
| Runtime files imported `UnityEditor`/`NUnit.Framework` | Player-build boundary defect | Removed unused imports |

## Known defects to fix in later phases

| Behavior | Classification | Planned phase |
| --- | --- | --- |
| `ProgressWave` clamps to `maxWavesInLevel - 1`, while `IsLastWaveInLevel` requires `>= maxWavesInLevel` | Defect; temporarily characterized, not accepted design | Phase 5 |
| Hero/enemy death listeners are faction-wide and the first death tears down same-faction subscriptions | Defect | Phase 2 |
| `EnemyMenu` unsubscribes different lambda instances | Defect | Phase 2 |
| `EnemyCanvas`, `XPText`, and `LevelUpButton` leave subscriptions behind | Defect | Phase 2 / UI slice |
| `HeroBuffHandler` subscribes in a MonoBehaviour constructor and never unsubscribes | Defect | Phase 2 |
| Replacing a status coroutine skips cleanup; multiply/divide restoration can corrupt stats | Fixed in Phase 4: exact modifier handles own cleanup and refreshed effects replace their coroutine safely | Phase 4 |
| `StatusEffectApplier` argument semantics differ from `StatusEffectInfo` construction order | Fixed in Phase 4 | Phase 4 |
| Dead actors remain target candidates while delayed destruction runs | Fixed in Phase 3: domain death clears targetability immediately | Phase 3 |
| `GameManager.GameOver` unsubscribes the wrong enemy-party handler | Defect | Phase 2 |
| `Hero.LevelUpAvailable` always returns true and affordability is partly UI-owned | Defect | Phase 5 |
| `TransparentWindow` can execute native style updates in the Editor with no player window handle | Defect/platform isolation problem | Phase 7 |

## Intentionally undefined until its owning phase

- Exact deterministic replay compatibility across game versions.
- Final NG+ scaling formula and large-number representation.
- Final item destruction-value formula.
- Exact tactical AI consideration weights.
- macOS transparent-overlay implementation.

Undefined behavior must not be silently converted into a compatibility contract
by a characterization test.
