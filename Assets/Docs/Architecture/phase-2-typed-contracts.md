# Phase 2: Typed contracts and lifecycle cleanup

Phase 2 migrated the combat-critical vertical slice while retaining the legacy
`EventBus` for progression, menus, settings, and tarot until those slices move.

## Implemented boundary

- `CombatEvents` exposes typed commands for damage, healing, status buildup, and
  buffs. Commands with a named target call that target directly.
- Typed signals notify presentation and application listeners about resolved
  damage, healing, activated/expired statuses, and defeated enemies.
- `Signal<T>.Subscribe` returns an idempotent `IDisposable` ownership handle.
- `DamageNumbersService`, `HeroManager`, and `EconomyManager` own and dispose
  their typed subscriptions.
- `HeroManager` and `EnemyManager` no longer route targeted damage messages.
- Legacy subscriptions remain paired with teardown. The anonymous
  `EnemyMenu` handlers and mismatched `GameManager` teardown were corrected.

## Compatibility boundary

The legacy bus remains available for non-combat slices. New combat code must
use `CombatEvents`; it must not publish `HeroDamaged`, `EnemyDamaged`,
`HeroHealed`, `EnemyHealed`, `StatusEffectApplied`, or `DamageEvent`.

## Verification

- Unity Editor compilation: clean.
- EditMode characterization tests: 9 passed, including typed targeted damage.
- PlayMode bootstrap smoke tests: 2 passed.
- Static audit: no combat-critical legacy bus references or anonymous runtime
  subscriptions remain.
