# 14 — Current game mode and mode lifetime

Track status and evidence in [PLAN.md](PLAN.md). Dependencies: 11, 12, 13.

## Scope

GameManager owns session/active mode lifecycle; one ordinary runtime GameMode object composes current encounter, recruitment, victory/defeat and progression policy using services.

## Implementation notes

Provide a small start/stop contract and configuration separate from mutable state. Stop cancels casts/spawns/transitions and releases subscriptions/blocks before activating another mode. Do not route each attack through GameManager.

### Approved design

- Use an ordinary C# `CampaignGameMode` as the sole production mode. Select it in code and replace it only at a session boundary. Stop the old instance completely before starting a fresh one. Exercise replacement with a test stub.
- `GameManager` owns the active mode and authoritative `CurrentGameState`. It validates the request against the active session, commits the change, and publishes `GameStateChanged`. The mode defines explicit legal gameplay transitions. Keep existing `GameState` values and preserve current actor and service behavior within those states.
- Use an internal `IGameMode` for lifecycle, game inputs and transition policy. Use a narrow `IGameModeHost` for state reads and transition requests tied to the active mode instance. Keep serialized pacing on `GameManager` and pass configuration into the runtime mode.
- The campaign mode owns first-recruit start, recruitment eligibility and pricing, automatic spending priority, encounter reward eligibility, and encounter progression. Roster services own actor creation and roster mutations. The economy owns charges and credits. Progression services continue to own their data and invariants.
- Preserve the existing campaign reset behavior for roster and economy. Restore campaign progression according to the checkpoint toggle. Stop invalidates stale callbacks and cancels pending spawn, wave completion, dialogue and casts. Preserve actor cancellation semantics for surviving actors.

### Save ownership

- Each mode has a stable save key and its own progress. Playing or resetting one mode must never modify another mode's progress.
- A central user save owns the list of associated mode saves. Each mode save owns its gameplay progress. A mode loads only its own save through the session's persistence boundary.
- Full save/load, including the central index and complete mode saves, is deferred. The campaign uses the stable key `campaign`.
- The default-off `Load Campaign Checkpoint` toggle starts or restarts at zone 0, level 0, wave 0 and leaves any stored checkpoint intact. When enabled, record progress after each successfully completed wave. Resume at the next encounter after that wave, including across boss, zone and NG+ boundaries. Missing or invalid data starts a fresh campaign. The checkpoint stores encounter position and campaign counters only.

## Acceptance criteria

Current mode fully reproduces intended flow; stale callbacks cannot affect another session. Only one production mode is introduced.

## Verification and boundaries

Start-stop-start, same-mode restart, stop during cast/spawn/dialogue and replacement by a test stub. Future state-transfer policies are deferred.

Checkpoint slice evidence is limited to compiling Core, Runtime and EditMode test assemblies with Unity's generated compiler inputs, and running the six progression tests directly. Unity PlayMode verification of the Inspector toggle and checkpoint storage is pending.

## Migration notes

Audit callers, tests and serialized assets before changing contracts. Preserve asset GUIDs and inspector workflows. Follow [migration safety rules](../Architecture/migration-safety-rules.md); classify approved gameplay changes separately from structural moves. Keep a rollback path until replacement validation passes. Use existing test assemblies and clock/random seams. Record unavailable checks honestly.

At feature-slice completion, record compilation, relevant EditMode/PlayMode suites, content validation and Windows build evidence. Presentation slices also require reference comparisons and UX acceptance. This does not require a player build for every tiny intermediate edit.

