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
- Stop invalidates stale callbacks and cancels pending spawn, wave completion, dialogue and casts. Preserve actor cancellation semantics for surviving actors. A fresh recruit or an explicit load establishes the roster and Essence for the next campaign run.

### Save ownership

- Each mode has a stable save key and its own progress. Playing or resetting one mode must never modify another mode's progress.
- A central user save owns the list of associated mode saves. Each mode save owns its gameplay progress. A mode loads only its own save through the session's persistence boundary.
- The campaign uses the stable key `campaign`. The central save index and cross-mode persistence remain deferred.
- **Load Game** in the hero menu is the only load entry point. It restores the next encounter, NG+ cycle, cumulative waves, levels and zones cleared, recruited heroes with their exact levels and attributes, and both current and lifetime-earned Essence. Hero classes resolve against the recruit catalog. Heroes start with full health and stamina.
- Recruiting a hero from the pre-run menu starts a fresh roster with zero Essence at zone 0, level 0, wave 0. A successful recruit replaces the previous save. Subsequent recruits and level-ups save the roster and Essence immediately. Only a successfully completed wave advances the saved encounter. A failed recruit or a failed load leaves the stored save intact.
- The previous progression-only checkpoint lacks the roster data required by this format. It stays on disk until replaced by a successful fresh start and is unavailable from **Load Game**.

## Acceptance criteria

Current mode fully reproduces intended flow; stale callbacks cannot affect another session. Only one production mode is introduced.

## Implementation

- `GameManager` selects the campaign in code and retains its serialized configuration and public entry points. It accepts transition requests from the active mode and publishes the committed state. Replacement is available in Menu through the same lifecycle used for campaign restarts.
- `CampaignGameMode` owns encounter scheduling, settlement and checkpoint use, as well as recruitment pricing, automatic leveling priority and defeat reward eligibility. Services keep roster and economy mutations. `HeroManager` checks that the mode that quoted a recruit is still active before committing the recruit.
- Stop revokes the old mode's authority before cancelling its work. A restart requested during a tick waits for staged spawns to roll back before activating the next mode. A retained hero's interrupted cast uses the existing refund and cooldown.
- Existing scenes, prefabs, serialized fields and asset GUIDs were preserved. The pre-extraction implementation remains available at `ea3d360` for rollback.

## Verification and boundaries

Start-stop-start, same-mode restart, stop during cast/spawn/dialogue and replacement by a test stub. Future state-transfer policies are deferred.

### Unity 6000.3.26f1

- Compilation passed.
- PlayMode passed 30 of 31, including the scene smoke tests, replacement and stale transition rejection, restart during a tick, staged-spawn rollback, and cast and dialogue cancellation. The previously recorded Init Args failure reproduced in `RecruitingAgainRetargetsAHeroAlreadyMoving`.
- EditMode passed 75 of 82, including checkpoint progression restoration and authored content validation with zero structural errors. The seven legacy combat characterization failures from step 13 reproduced.
- Windows x64 player build succeeded at `Builds/Phase14/OverlayHeroes.exe` with zero errors and warnings in the build report.

The explicit-load follow-up compiled and passed both isolated save cases. They verify that entering the menu leaves the save unapplied, loading restores two distinct hero allocations and a large Essence balance, wave completion advances the stored encounter, and recruiting replaces the save. Unity imported a single **Load Game** button in the hero menu. Full PlayMode passed 32 of 33 with the known Init Args failure in `RecruitingAgainRetargetsAHeroAlreadyMoving`.

## Migration notes

Audit callers, tests and serialized assets before changing contracts. Preserve asset GUIDs and inspector workflows. Follow [migration safety rules](../Architecture/migration-safety-rules.md); classify approved gameplay changes separately from structural moves. Keep a rollback path until replacement validation passes. Use existing test assemblies and clock/random seams. Record unavailable checks honestly.

At feature-slice completion, record compilation, relevant EditMode/PlayMode suites, content validation and Windows build evidence. Presentation slices also require reference comparisons and UX acceptance. This does not require a player build for every tiny intermediate edit.

