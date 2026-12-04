# Overlay Heroes Architecture Refactor

Status: discovery draft. Four product/architecture decision rounds were recorded
on 2026-11-13; remaining decisions are tracked in `open-questions.md`.

This folder is the working record for the large-scale refactor of Overlay Heroes.
The documents intentionally separate observations from recommendations so that
the current implementation can be understood before it is changed.

## Documents

- [Actor and Encounter Runtime](actor-encounter-runtime.md) describes the integrated startup, combat, encounter and presentation ownership.
- [Current Architecture Audit](current-architecture-audit.md) — verified structure,
  dependency flow, risks, and correctness concerns in the existing project.
- [Target Architecture and Migration Strategy](refactoring-strategy.md) — proposed
  boundaries and an incremental migration sequence.
- [Decision Log and Open Questions](open-questions.md) — product and technical
  decisions that must be answered before the target design is finalized.

- [Phase 0 Baseline and Safety Rails](phase-0-baseline.md) — build, tests,
  captures, and known limitations established before structural changes.
- [Known Behavior Classification](known-behavior-classification.md) — preserve,
  fix, and intentionally undefined behavior.
- [Migration Safety Rules](migration-safety-rules.md) — mandatory evidence and
  rollback constraints for every migration.
- [Representative Balance Snapshot](Baseline/balance-snapshot.md) — executable
  formula checkpoints and selected authored values.

## Scope examined

- All 90 first-party C# files under `Assets/Scripts` (about 5,100 lines).
- The active `SampleScene`, its hierarchy, and live Unity compiler state.
- ScriptableObject definitions for heroes, enemies, levels, zones, abilities,
  tarot cards, settings, and visual effects.
- InitArgs service usage and the embedded package layout.
- Project packages, build scene configuration, Resources-based loading, and
  first-party assembly boundaries.

Imported TextMesh Pro examples, Cartoon FX, Code Monkey utilities, and other
vendor code were inventoried but excluded from architectural conclusions.

## Guiding constraint

This should be an incremental refactor, not a rewrite. Each milestone should
leave the project compiling and preserve serialized asset GUIDs wherever
practical. Behavior changes should be isolated from structural changes and
covered by characterization tests first.
