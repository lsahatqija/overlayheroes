# Actor, encounter and authority refactor

Created 2026-11-25. Baseline recorded at `60979bb`.

This follow-up plan records the latest critique and user decisions. It does not reuse completion claims from [the older architecture roadmap](../Architecture/README.md). Latest explicit decisions take precedence; unrelated historical proposals are not automatically authorized here.

## Tracking

Read [DECISIONS.md](DECISIONS.md) first. Work in dependency order; independent tasks can proceed while a dependent rule is unresolved. Update status to in progress, blocked or complete and record evidence. Check a task only after its acceptance criteria and relevant verification pass. Planning documents do not count as implementation.

| Done | ID | Task | Dependencies | Status | Evidence |
|---|---|---|---|---|---|
| [x] | 01 | [Baseline and contracts](01-baseline.md) | None | complete | Compilation and Windows x64 build succeeded. Isolated runs recorded original EditMode 25/26, PlayMode 0/2, and 42 content errors. Four opt-in regressions were inconclusive at recruitment setup. See [verification evidence](01-baseline.md#verification-on-unity-6000326f1). |
| [x] | 02 | [Authoritative actor state](02-actor-state.md) | 01 | complete | Both focused regressions passed. Windows x64 build succeeded. Isolated runs reproduced the baseline smoke and content failures. [Verification evidence](02-actor-state.md#verification-on-unity-6000326f1). |
| [x] | 03 | [Actor initialization and registration](03-actor-readiness.md) | 02 | complete | Three focused PlayMode tests passed and Windows x64 build succeeded. Existing isolated-project failures matched the baseline. [Verification evidence](03-actor-readiness.md#verification-on-unity-6000326f1). |
| [x] | 04 | [Extract leveling calculations and transaction](04-leveling-service.md) | 02, 03 | complete | EditMode 28/28 including content validation. PlayMode 7 passed, 4 opt-in skipped. Windows x64 build succeeded. [Verification evidence](04-leveling-service.md#verification-on-unity-6000326f1). |
| [x] | 04.5 | [Attribute, stat, and leveling system](04.5-leveling-system.md) | 04 | complete | Authored UI, leveling milestones, and campaign through NG+ passed. EditMode 83/83, PlayMode 41/41, content validation and Windows x64 build passed. Balance tuning is deferred. [Acceptance evidence](04.5-leveling-system.md#acceptance-follow-up). |
| [x] | 05 | [Atomic death and retirement](05-retirement.md) | 02, 03 | complete | Retirement regression and Windows x64 build passed. Isolated suites reproduced the Step 04.5 baseline failures. [Verification evidence](05-retirement.md#unity-6000326f1). |
| [x] | 05.5 | [Ascending on level-up](05.5-ascending.md) | 04, 05 | complete | Focused PlayMode and Windows scripts build passed. Full suites reproduced the existing authored-content failures. |
| [x] | 06 | [Owned casts and locked targeting](06-cast-runtime.md) | 02, 05 | complete | Focused regressions and Windows x64 scripts build passed. Isolated suites reproduced the authored-content baseline failures. |
| [x] | 07 | [Explicit activity and regeneration](07-regeneration.md) | 02, 06 | complete | EditMode 67/67, focused PlayMode 17/17, and full Windows x64 build passed. |
| [x] | 08 | [State-driven actor presentation](08-presentation.md) | 05, 06, 07 | complete | User confirmed the implementation works in Play Mode and accepted Step 08. Formal verification remains unrecorded. |
| [x] | 09 | [Prepare valid runtime wave content](09-content-validation.md) | 01 | complete | Focused regressions, scene smoke tests, authored content validation, and the Windows x64 build passed. [Verification evidence](09-content-validation.md#verification-on-unity-6000326f1). |
| [x] | 10 | [Transactional encounter progression](10-progression.md) | 09 | complete | Progression regressions, scene smoke tests, authored content validation, and the incremental Windows x64 build passed. [Verification evidence](10-progression.md#verification-on-unity-6000326f1). |
| [x] | 11 | [Encounter scheduling and cancellation](11-encounter-lifetime.md) | 05, 10 | complete | Pacing, failed-wave skips, cancellation, authored content validation, and the full Windows x64 build passed. [Verification evidence](11-encounter-lifetime.md#verification-on-unity-6000326f1). |
| [x] | 12 | [Dialogue combat blocking](12-dialogue.md) | 06, 07, 11 | complete | Focused dialogue regressions, authored content validation, Settings and layout checks, and the full Windows x64 build passed. See [verification evidence](12-dialogue.md#verification-on-unity-6000326f1). |
| [x] | 13 | [Service authority and event contracts](13-authority.md) | 04, 05, 06, 10 | complete | Authority regressions and content validation passed. Windows x64 build succeeded with worker shutdown diagnostics. The compatibility bridge was retired after manual PlayMode sign-off. [Verification evidence](13-authority.md#verification-on-unity-6000326f1). |
| [x] | 14 | [Current game mode and mode lifetime](14-game-mode.md) | 11, 12, 13 | complete | Campaign lifecycle regressions, scene smoke tests, authored content validation, and Windows x64 build passed. Full suites reproduced known baseline failures. [Verification evidence](14-game-mode.md#unity-6000326f1). |
| [x] | 15 | [Explicit composition and readiness](15-bootstrap.md) | 03, 09, 14 | complete | All 34 PlayMode tests passed, including startup retry and the former Init Args failure. Content validation and Windows x64 build passed. [Verification evidence](15-bootstrap.md#verification-on-unity-6000326f1). |
| [x] | 16 | [Migration gate and architecture updates](16-integration.md) | 08, 12, 14, 15 | complete | All 82 EditMode and 38 PlayMode tests passed. Authored content validation and Windows x64 build passed. [Verification evidence](16-integration.md#verification-on-unity-6000326f1). |

## Groups and scope

Tasks 07, 08, 11 and 12 cover timed party rest after waves, longer rest between levels, resting presentation, enhanced regeneration, and optional hero dialogue. Step 12 adds Reward before Rest. Full dialogue pauses gameplay, including regeneration and the rest countdown. Quips leave gameplay running. Rest resumes without catch-up after full dialogue.

Actor ownership and behaviour: 01–08. Encounter/progression: 09–12. Network authority/composition: 13–15. Integration: 16.

The campaign save covers progression, recruited heroes and Essence. The central save index and cross-mode persistence are deferred. New equipment integration, new game modes, tactical AI, difficulty curve redesign, UI/art redesign and broad assembly reorganization are out of scope. Every feature slice must preserve serialized compatibility or supply an explicit migration/rollback plan.

