# 10 — Transactional encounter progression

Track status and evidence in [PLAN.md](PLAN.md). Dependencies: 09.

## Scope

Retain pure CampaignProgression, but guard completion with active encounter identity and immutable before/after snapshots.

## Implementation notes

Reject duplicate/stale completion and ensure rejected state transitions cannot continue mutating progression. Capture completed and next encounters without exposing mutable historical state.

## Acceptance criteria

Exactly one advancement per encounter; retained results remain unchanged. Existing progression/checkpoint rules preserved.

## Verification and boundaries

Ordinary/boss/level/zone/cycle boundaries, duplicate completion, checkpoint reset and result immutability. Save helpers remain untouched.

## Migration notes

Audit callers, tests and serialized assets before changing contracts. Preserve asset GUIDs and inspector workflows. Follow [migration safety rules](../Architecture/migration-safety-rules.md); classify approved gameplay changes separately from structural moves. Keep a rollback path until replacement validation passes. Use existing test assemblies and clock/random seams. Record unavailable checks honestly.

At feature-slice completion, record compilation, relevant EditMode/PlayMode suites, content validation and Windows build evidence. Presentation slices also require reference comparisons and UX acceptance. This does not require a player build for every tiny intermediate edit.

