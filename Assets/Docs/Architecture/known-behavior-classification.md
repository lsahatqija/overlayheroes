# Known Behavior Classification

This register decides whether observed legacy behavior is a contract, an
accepted temporary quirk, or a defect. Update the corresponding characterization
test in the same change whenever a classification is intentionally resolved.

## Preserve during refactoring

| Behavior | Classification | Guard |
| --- | --- | --- |
| Actor stats use the scalar formulas in `LevelUtils` | Preserve until an explicit balance pass | EditMode stat test |
| Damage uses the resistance-rating curve for its damage type | Preserve the current curve | EditMode damage test |
| Party position lookup follows authored list order and rejects out-of-range indexes | Preserve until slot-domain migration | EditMode slot test |
| Status buildup uses the resistance-rating curve for the matching status type | Preserve the current curve | EditMode status test |
| Shared Essence cannot be overdrawn | Preserved | EditMode economy test |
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
| Wave progression previously clamped before its terminal count | Fixed by the Phase 5 state machine | Phase 5 progression test |
| Hero/enemy death listeners are faction-wide and the first death tears down same-faction subscriptions | Defect | Phase 2 |
| `EnemyMenu` unsubscribes different lambda instances | Defect | Phase 2 |
| `EnemyCanvas`, `XPText`, and `LevelUpButton` leave subscriptions behind | Defect | Phase 2 / UI slice |
| `HeroBuffHandler` subscribes in a MonoBehaviour constructor and never unsubscribes | Defect | Phase 2 |
| Replacing a status coroutine skips cleanup; multiply/divide restoration can corrupt stats | Fixed in Phase 4: exact modifier handles own cleanup and refreshed effects replace their coroutine safely | Phase 4 |
| `StatusEffectApplier` argument semantics differ from `StatusEffectInfo` construction order | Fixed in Phase 4 | Phase 4 |
| Dead actors remain target candidates while delayed destruction runs | Fixed in Phase 3: domain death clears targetability immediately | Phase 3 |
| `GameManager.GameOver` unsubscribes the wrong enemy-party handler | Defect | Phase 2 |
| Hero level affordability was partly UI-owned | Fixed by atomic `EconomyManager.TryLevelUp` | Phase 5 economy test |
| `TransparentWindow` can execute native style updates in the Editor with no player window handle | Defect/platform isolation problem | Phase 7 |

## Actor encounter follow-up

The original source audit at `60979bb` informed the fixes below. See the [integration verification](../ActorEncounterRefactor/16-integration.md) for current regression evidence.

| Observed code path | Classification | Owning step |
|---|---|---|
| Level-up replaces the state containing active modifiers. | Defect | Actor encounter 02 |
| Recruitment publishes before `Hero.Start` initializes combat state. | Defect | Actor encounter 03 |
| Level-up fills both resources. | Approved behavior change to `LevelUpRestoration` | Actor encounter 04 |
| Death leaves the animation-timed effect coroutine pending on the corpse object. | Defect | Actor encounter 05–06 |
| Defeat/reset leaves delayed spawn work scheduled. | Defect | Actor encounter 11 |
| An empty ordinary wave could be selected and leave combat waiting for enemies. | Defect addressed by filtering the runtime pool and rejecting unusable levels and bosses | Actor encounter 09 |
| An unqualified wipe could advance a later encounter, and retained progression results tracked the live position. | Defects addressed by checking the active encounter ID and retaining immutable positions | Actor encounter 10 |
| A wave that spawned no enemies could leave the encounter waiting forever. | Defect addressed by dropping the failed wave, logging its source, and advancing without victory credit | Actor encounter 11 |
| EditMode characterization actors lacked combat readiness, and two tests referenced the removed animator field. | Test fixture defect corrected with the existing combat clock and seeded random source. The original combat assertions and authored values are preserved. | Actor encounter 16 |
| The authored scene retained a button listener with a null target and the retired `AddXP` method name. | Disconnected serialized callback removed after auditing the active scene. | Actor encounter 16 |

## Intentionally undefined until its owning phase

- Exact deterministic replay compatibility across game versions.
- Final NG+ scaling formula and large-number representation.
- Final item destruction-value formula.
- Exact tactical AI consideration weights.
- macOS transparent-overlay implementation.

Undefined behavior must not be silently converted into a compatibility contract
by a characterization test.
