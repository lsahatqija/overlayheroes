# 14 — Current game mode and mode lifetime

Track status and evidence in [PLAN.md](PLAN.md). Dependencies: 11, 12, 13.

## Scope

GameManager owns session/active mode lifecycle; one ordinary runtime GameMode object composes current encounter, recruitment, victory/defeat and progression policy using services.

## Implementation notes

Provide a small start/stop contract and configuration separate from mutable state. Stop cancels casts/spawns/transitions and releases subscriptions/blocks before activating another mode. Do not route each attack through GameManager.

## Acceptance criteria

Current mode fully reproduces intended flow; stale callbacks cannot affect another session. Only one production mode is introduced.

## Verification and boundaries

Start-stop-start, same-mode restart, stop during cast/spawn/dialogue and replacement by a test stub. Future state-transfer policies are deferred.

## Migration notes

Audit callers, tests and serialized assets before changing contracts. Preserve asset GUIDs and inspector workflows. Follow [migration safety rules](../Architecture/migration-safety-rules.md); classify approved gameplay changes separately from structural moves. Keep a rollback path until replacement validation passes. Use existing test assemblies and clock/random seams. Record unavailable checks honestly.

At feature-slice completion, record compilation, relevant EditMode/PlayMode suites, content validation and Windows build evidence. Presentation slices also require reference comparisons and UX acceptance. This does not require a player build for every tiny intermediate edit.

