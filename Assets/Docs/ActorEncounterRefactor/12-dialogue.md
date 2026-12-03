# 12 — Dialogue combat blocking

Track status and evidence in [PLAN.md](PLAN.md). Dependencies: 06, 07, 11.

## Scope

Full dialogue blocks gameplay and advances after six seconds per line. Quips use hero-canvas text and leave gameplay running. Off suppresses both formats, Quips enables hero-canvas text, and Full enables both formats.

Create standalone assets with Assets > Create > Overlay Heroes > Dialogue and save global assets under a Resources/Dialogue folder. Give each conversation a stable ID, choose BossSpawned, BossDefeated, or Rest, and add ordered exchanges. Levels can reference these assets. Enable Require Level Reference when a conversation should only play in levels that reference it. Each trigger selects one eligible conversation and each exchange chooses one eligible reply. A hero speaker must be present and alive. An enemy intro speaker must match a living enemy in the committed boss roster. The migrated boss outros remain scripted final words. Existing hero death quips still fire on entering the death state.

Repeat policies are always available, once per save, once per NG cycle, and a cooldown measured in completed waves. Dialogue history uses the current game's local PlayerPrefs storage.

Choose the speaker class from Speaker ID on each line. Heroes are listed first, followed by enemies. The speaker name comes from Hero Data or Enemy Data, and the localization key follows the class, for example `hero.knight.name` or `enemy.bonegolem.name`. Spoken text keeps its own localization key.

Authored quips can also trigger on Enemy Kill, Hero Death, Hero Ascending, Self Ascending, and Self Death. Enemy Kill uses the killer as the speaker. Hero Death and Hero Ascending let another living party member react. Self Ascending uses the ascending hero, and Self Death displays the fallen hero's first eligible line immediately. Trigger Hero can restrict which class causes the event. Existing kill, level-up, and death quips serve as fallbacks when an authored quip for that actor is unavailable.

Every completed wave enters Reward before Rest. The wave's authored reward quality determines whether Reward lasts five seconds and can be skipped, or lasts one second with no presentation. Existing boss waves are marked Boss quality, and ordinary waves default to None. The future reward window can read PendingReward and call SkipReward. The existing loot economy continues to grant drops through its current path.

## Implementation notes

Coordinator owns auto-advance using time that continues while combat is blocked; remove random view-owned 5–7-second delay. Freeze combat execution/cooldowns/statuses/regeneration without catch-up. Release only dialogue-owned block on completion/skip/teardown. Separate boss selected from actually spawned facts.

## Acceptance criteria

Evaluate optional authored rest dialogue two seconds into Rest, using the existing rest durations. Rest entries can target ordinary waves, boss waves, or either. Full rest dialogue pauses attacks, cast timers, cooldowns, status timers, regeneration, and the rest countdown. Playback uses its own clock, and completion or skip resumes the remaining rest time without catch-up. Test dialogue near rest expiry, skip, and mode teardown for stranded blocks or duplicate wave activation.

Queued lines hold the block continuously; dialogue completes even while blocked or view absent; combat resumes safely.

## Verification and boundaries

Verify the multi-line queue, manual advance, skip, reset, playback without a view, and other active blocks.

## Migration notes

Audit callers, tests and serialized assets before changing contracts. Preserve asset GUIDs and inspector workflows. Follow [migration safety rules](../Architecture/migration-safety-rules.md); classify approved gameplay changes separately from structural moves. Keep a rollback path until replacement validation passes. Use existing test assemblies and clock/random seams. Record unavailable checks honestly.

At feature-slice completion, record compilation, relevant EditMode/PlayMode suites, content validation and Windows build evidence. Presentation slices also require reference comparisons and UX acceptance. This does not require a player build for every tiny intermediate edit.

## Verification on Unity 6000.3.26f1

- Unity compiled successfully. The focused dialogue EditMode tests and authored content validation passed. The full EditMode run passed 73 of 80, with the same seven legacy combat failures recorded in Step 11.
- The actor readiness PlayMode fixture passed 23 of 24. The Reward skip, delayed multi-line rest dialogue, status freeze, and next-wave regressions passed. The remaining failure was the previously recorded Init Args error in the hero-retargeting test.
- Extracted 24 standalone boss conversation assets from 12 levels. The level references preserve the existing speaker display names, text, portraits, and boss associations.
- After extraction, Unity recompiled, the focused EditMode fixture passed 6 of 6 including asset loading, and the level-independent rest dialogue PlayMode regression passed.
- Closeout compilation passed. EditMode passed 74 of 81, including the six dialogue and loadout tests and authored content validation. The seven failures match the legacy combat characterization failures recorded in Step 11.
- Actor readiness PlayMode passed 23 of 24, with the same previously recorded Init Args error in hero retargeting. The expanded focused regression passed with dialogue starting 1.25 seconds before Rest expires. It covered six-second advance without a view, manual advance, skip, one next-wave spawn, preservation of the separate Reward phase after dialogue skip, and teardown with dialogue active.
- In Play Mode, the Settings dropdown mapped Off, Quips, and Full to their runtime modes. The final 1280 × 720 dialogue capture showed the 90-unit portrait above the paper with the speaker and wrapped dialogue text clear.
- The full Windows x64 player build succeeded at `Builds/Phase12/OverlayHeroes.exe` with zero errors and zero warnings.

To roll back the migration, revert the dialogue code and its level and settings asset changes together. Level asset GUIDs were preserved.

