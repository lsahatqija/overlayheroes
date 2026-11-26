# 04 — Extract leveling calculations and transaction

Track status and evidence in [PLAN.md](PLAN.md). Dependencies: 02, 03.

## Scope

Move level/stat/attribute calculations out of Actor/Hero/Enemy into a service returning calculated attributes and base stats.

## Implementation notes

Reuse LevelUtils formulas initially. Spawn passes enemy scaling inputs rather than Enemy querying LevelManager. Validate/calculate paid hero requests before committing charge and application. Apply the approved restoration formula through `LevelUpRestoration` for each resource while preserving modifiers.

## Acceptance criteria

Actor contains no leveling formulas/campaign lookup; failed requests spend nothing; modifiers survive; successful leveling restores resources with approved floor/cap.

## Verification and boundaries

Formula parity, insufficient funds, invalid/dead actor requests, resource floors/caps and level-up during status. Do not redesign difficulty curves.

## Implementation

- Hero recruitment accepts a starting level. Enemy spawn passes the completed-level count as its scaling input. A level 1 enemy uses a scaling input of zero. Enemy attributes and stat inputs retain their legacy behavior.
- Hero-requested upgrades charge Essence and apply one level. A game-logic grant can apply several levels for free and restores resources once against the final maxima. Both require a living, initialized hero in the party, outside encounter rest.
- The service prepares the upgrade before the economy commits the charge. Notifications follow the balance and actor changes. The actor retains its combat state and modifier handles. Level-up presentation no longer starts a busy timer or replaces a busy hero's sprite.
- Encounter rest includes the delay before a subsequent wave spawns. Stamina recovery remains eligible for leveling.

## Verification on Unity 6000.3.26f1

- Unity compiled the runtime and test assemblies. EditMode passed 28 of 28, including authored content validation.
- PlayMode passed all seven runnable tests, including the new paid upgrade, free grant, and enemy scaling cases. Four opt-in smoke cases were skipped by the default suite.
- The Windows x64 build succeeded. The isolated project under `%TEMP%/overlayheroes-verified-d246075fa58c49e495cac728292582ec` contains `Player-Step04/OverlayHeroes.exe`, `Step04-Final-Build.log`, `Step04-Final-PlayMode.xml`, and `Step04-Synced-EditMode.xml`.

## Migration notes

Audit callers, tests and serialized assets before changing contracts. Preserve asset GUIDs and inspector workflows. Follow [migration safety rules](../Architecture/migration-safety-rules.md); classify approved gameplay changes separately from structural moves. Keep a rollback path until replacement validation passes. Use existing test assemblies and clock/random seams. Record unavailable checks honestly.

At feature-slice completion, record compilation, relevant EditMode/PlayMode suites, content validation and Windows build evidence. Presentation slices also require reference comparisons and UX acceptance. This does not require a player build for every tiny intermediate edit.

