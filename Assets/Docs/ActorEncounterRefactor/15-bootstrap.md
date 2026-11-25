# 15 — Explicit composition and readiness

Track status and evidence in [PLAN.md](PLAN.md). Dependencies: 03, 09, 14.

## Scope

Use DI for references and explicit initialization for readiness.

## Implementation notes

Sequence content validation, settings readiness, services, presentation and mode activation. Fail bootstrap without partially enabling recruitment/combat. Guard repeated initialization and subscription ownership.

## Acceptance criteria

Mode cannot start before required dependencies are ready; Start order is incidental.

## Verification and boundaries

PlayMode varied activation order, missing catalog/slots and repeated bootstrap. No generic dependency-graph framework or settings persistence.

## Migration notes

Audit callers, tests and serialized assets before changing contracts. Preserve asset GUIDs and inspector workflows. Follow [migration safety rules](../Architecture/migration-safety-rules.md); classify approved gameplay changes separately from structural moves. Keep a rollback path until replacement validation passes. Use existing test assemblies and clock/random seams. Record unavailable checks honestly.

At feature-slice completion, record compilation, relevant EditMode/PlayMode suites, content validation and Windows build evidence. Presentation slices also require reference comparisons and UX acceptance. This does not require a player build for every tiny intermediate edit.

