# 13 — Service authority and event contracts

Track status and evidence in [PLAN.md](PLAN.md). Dependencies: 04, 05, 06, 10.

## Scope

Services own invariants; coordinators compose behaviour. Direct operations perform essential work and signals announce completed facts.

## Implementation notes

Expose read-only rosters. Separate command helpers from result signals. Make reward/progression ordering explicit rather than dependent on global listeners. Define subscriber error handling so presentation failure cannot interrupt authoritative death processing.

## Acceptance criteria

Notifications observe consistent state/membership; duplicate facts cannot duplicate rewards; subscriptions have explicit disposal owners.

## Implementation

- The hero and enemy managers own roster mutations and expose read-only views. The enemy menu consumes a read-only spawn snapshot.
- Callers use `CombatCommands` to apply effects directly. Defeat and wipe signals report results. Publishing them cannot award Essence, roll loot, or advance the campaign.
- The enemy manager accepts each death through roster removal, then explicitly asks the economy to commit eligible Essence and loot before publishing the defeat. A hero wipe calls the game coordinator directly.
- The final enemy leaves the roster immediately and remains visible for the existing five-second death presentation. When that presentation expires, the enemy manager asks the game coordinator to complete the matching active encounter. Reset discards the pending corpse and invalidates completion.
- The final-kill wait is an approved change to encounter timing.
- The serialized-asset audit found no references to the changed runtime contracts. Asset GUIDs and Inspector authoring are preserved.

## Verification and boundaries

Failing presentation subscriber, nested callbacks, duplicate kill facts and scene reload. Do not introduce a general asynchronous event bus.

## Verification on Unity 6000.3.26f1

- Compilation passed. Authored content validation reported zero errors and two existing duplicate zone-order warnings.
- EditMode passed 74 of 81. The seven legacy combat characterization failures recorded in Step 12 reproduced.
- PlayMode passed 26 of 27, including the scene smoke tests, delayed completion, reset during final death presentation, nested defeats, and duplicate reward protection. The existing Init Args failure in `CastCancelsWithoutRetargetingAndRefundsActualSpend` reproduced.
- The Windows x64 player build succeeded at `Builds/Phase13/OverlayHeroes.exe`. Unity reported five worker shutdown errors and zero warnings while producing the player.
- Manual PlayMode validation passed with user sign-off.
- After removing the bridge, compilation passed and EditMode reproduced the same seven legacy failures. PlayMode passed 26 of 27, with the previously recorded Init Args error surfacing in `RecruitingAgainRetargetsAHeroAlreadyMoving`.

## Migration notes

Audit callers, tests and serialized assets before changing contracts. Preserve asset GUIDs and inspector workflows. Follow [migration safety rules](../Architecture/migration-safety-rules.md); classify approved gameplay changes separately from structural moves. Keep a rollback path until replacement validation passes. Use existing test assemblies and clock/random seams. Record unavailable checks honestly.

At feature-slice completion, record compilation, relevant EditMode/PlayMode suites, content validation and Windows build evidence. Presentation slices also require reference comparisons and UX acceptance. This does not require a player build for every tiny intermediate edit.

