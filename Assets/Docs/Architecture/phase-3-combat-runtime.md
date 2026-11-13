# Phase 3: Extract combat runtime

Phase 3 introduces an engine-free combat model in `OverlayHeroes.Core` and
keeps the existing MonoBehaviours and ScriptableObjects as Unity adapters.

## Pure combat runtime

- `CombatantState` owns health, stamina, alive, and targetable state.
- `CombatResolver` owns damage, healing, resistance, dodge, critical hits,
  stamina spending, regeneration, death, and one-shot prevention.
- `ICombatClock`, `IRandomSource`, and `ICombatTraceSink` isolate time,
  randomness, and diagnostics.
- `SeededRandomSource`, `ManualCombatClock`, `CombatTrace`, and
  `BattleSimulator` support reproducible headless simulations.
- `OverlayHeroes.Core` has `noEngineReferences` enabled and its tests assert
  that it has no UnityEngine assembly reference.

## Unity adapters

- `CombatantStateFactory` converts the existing serialized `ActorStats` DTO
  into pure `CombatStats`; no authored HeroData or EnemyData assets changed.
- `Actor` mirrors domain health and stamina into the existing `ActionStat`
  properties used by current presentation code.
- `Hero` and `Enemy` rebuild their domain combatant after authored/level-scaled
  stats are calculated.
- Animation, sprites, coroutines, GameObjects, and typed presentation signals
  remain on the Unity side of the boundary.

## Verification

- Unity compilation completed with zero errors and warnings.
- The EditMode suite includes a deterministic seeded duel, state ownership,
  and engine-reference boundary tests.
- The PlayMode bootstrap suite verifies the existing scene still boots through
  the MonoBehaviour adapters.
