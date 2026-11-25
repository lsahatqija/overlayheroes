# 13 — Service authority and event contracts

Track status and evidence in [PLAN.md](PLAN.md). Dependencies: 04, 05, 06, 10.

## Scope

Services own invariants; coordinators compose behaviour. Direct operations perform essential work and signals announce completed facts.

## Implementation notes

Expose read-only rosters. Separate command helpers from result signals. Make reward/progression ordering explicit rather than dependent on global listeners. Define subscriber error handling so presentation failure cannot interrupt authoritative death processing.

## Acceptance criteria

Notifications observe consistent state/membership; duplicate facts cannot duplicate rewards; subscriptions have explicit disposal owners.

## Verification and boundaries

Failing presentation subscriber, nested callbacks, duplicate kill facts and scene reload. Do not introduce a general asynchronous event bus.

## Migration notes

Audit callers, tests and serialized assets before changing contracts. Preserve asset GUIDs and inspector workflows. Follow [migration safety rules](../Architecture/migration-safety-rules.md); classify approved gameplay changes separately from structural moves. Keep a rollback path until replacement validation passes. Use existing test assemblies and clock/random seams. Record unavailable checks honestly.

At feature-slice completion, record compilation, relevant EditMode/PlayMode suites, content validation and Windows build evidence. Presentation slices also require reference comparisons and UX acceptance. This does not require a player build for every tiny intermediate edit.

