# 03 — Actor initialization and registration

Track status and evidence in [PLAN.md](PLAN.md). Dependencies: 02.

## Scope

Initialize actors completely before registering or publishing them. Remove reliance on Start ordering for readiness.

## Implementation notes

Prepare attributes, stats, combat state and owned ability instances; validate prefab components and slots before membership commit. Clean up failed instances and guard repeated initialization.

## Acceptance criteria

Recruit/spawn callbacks receive combat-ready actors; failure leaves no orphan or party entry.

## Verification and boundaries

PlayMode immediate state queries inside recruitment callback; malformed prefab and repeated initialization.

## Implementation

Roster operations initialize each instance synchronously with its existing service dependencies before registration. A ready actor owns its ability instances and exposes its attributes and combat state. Repeated initialization of a ready actor preserves both its combat state and its ability instances. Failed instances are deactivated and destroyed. Actors dispose owned ability instances when destroyed.

Enemy waves stage their actors before publishing. Step 03 uses one attempt plus two immediate retries. A failed attempt rolls back its staged enemies while retries remain. The final attempt skips failing entries and publishes once if any ready enemies can be registered. If every enemy fails, the roster stays as it was and the spawn operation reports the failure without publishing a spawn event.

## Verification on Unity 6000.3.26f1

- The three focused PlayMode tests passed. They cover synchronous hero and enemy readiness, repeated initialization, malformed hero cleanup, and wave rollback and fallback with one spawn publication.
- EditMode passed 27 of 28. The existing content validation test reproduced the baseline errors. The two existing authored-scene PlayMode failures reproduced, and four opt-in cases were skipped by default.
- The Windows x64 build succeeded in the isolated project. It repeated the known missing-script messages. The executable is at `%TEMP%/overlayheroes-verified-d246075fa58c49e495cac728292582ec/Player-Step03/OverlayHeroes.exe`. The adjacent project root contains `Step03-Build.log`, and the isolated test results are in `%TEMP%/oh-35020`.

## Migration notes

Audit callers, tests and serialized assets before changing contracts. Preserve asset GUIDs and inspector workflows. Follow [migration safety rules](../Architecture/migration-safety-rules.md); classify approved gameplay changes separately from structural moves. Keep a rollback path until replacement validation passes. Use existing test assemblies and clock/random seams. Record unavailable checks honestly.

At feature-slice completion, record compilation, relevant EditMode/PlayMode suites, content validation and Windows build evidence. Presentation slices also require reference comparisons and UX acceptance. This does not require a player build for every tiny intermediate edit.

