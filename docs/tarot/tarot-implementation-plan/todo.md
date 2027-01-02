# Tarot implementation tasks

## 1. Define the authored card and milestone model

**Dependencies** None

**Planned work**

- Define stable card IDs, six authored ranks, party targets, effect timing, and typed unlock and rank conditions. Compile the schema and run its focused Edit Mode tests.

**Acceptance criteria**

- [x] All 22 existing assets have explicit, unique IDs matching their previous asset-name IDs.
- [x] Ranked cards resolve all six ranks. Validation rejects duplicate IDs, missing ranks, and unordered thresholds.

**Status** Implementation complete. The Edit Mode test project compiled and a standalone check verified the schema and asset IDs. Unity batch mode exited before running the focused Edit Mode tests. The project had an active Unity lock during verification.

## 2. Build the global collection save

**Dependencies** 1

**Planned work**

- Add versioned player-wide storage for ownership, ranks, and counters. Initialize a fresh collection when no save exists.

**Acceptance criteria**

- [ ] Unlocks, ranks, and counters survive restart, campaign reset, and mode changes.

**Status** Implementation complete. The shared tarot collection lives in the versioned `progression.json` file alongside the Adventure and Chaos checkpoints. The game imports legacy PlayerPrefs saves when the JSON file is missing.

**Verification**

- [x] Edit Mode and Play Mode test projects compile.
- [x] A standalone smoke test verified that campaign checkpoints and tarot progress reload from JSON in a new process using a substitute for Unity's serializer.
- [ ] Verify tarot persistence through a game restart, campaign reset, and mode switch in Unity. Batch mode exited before running the focused tests.

## 3. Verify shared progression with The Fool

**Dependencies** 2

**Planned work**

- Wire successful wave clears and dodge credit into progression. Show the unlock and next milestone. Apply the authored rank through the four-slot loadout.

**Acceptance criteria**

- [x] The first wave clear unlocks the card. Eligible dodges count once per successful encounter. Rank-up refreshes the equipped bonus and survives restart and a new campaign.

**Status** Complete. Adventure and Chaos save successful wave awards and the campaign checkpoint together in `progression.json`. Dodge milestones start with the wave after the unlock. The tarot menu shows the unlock requirement or the next dodge milestone, and equipped bonuses refresh when the saved rank increases.

**Verification** Play Mode verification was confirmed by the user. Edit Mode and Play Mode test projects compile. A separate-process smoke test with a substitute for Unity's serializer verified unlock, duplicate settlement, rank-up, bonus replacement, and loadout restoration after writing new campaign and mode checkpoints. The focused Edit Mode batch run exited before executing the tests.

## 4. Verify tag tracking and enemy targeting with Death

**Dependencies** 3

**Planned work**

- Read enemy tags on defeat and apply Death’s first-kill debuff through shared enemy targeting.

**Acceptance criteria**

- [x] An Undead defeat counts once per eligible card even when it has multiple tags. Eligible enemies inherit the active debuff. Removal and encounter end clear the modifiers.

**Status** Implementation complete. Adventure and Chaos settle tagged kills in the same checkpoint write as The Fool. Death unlocks at 10 Undead defeats, and rank progress starts on the following wave. When equipped at the first enemy death, Death reduces the outgoing damage of surviving enemies and reinforcements until unequipped or the wave ends.

**Verification** The user verified Death?s unlock and rank-up tracking in game. All 16 focused Unity Edit Mode tests passed, including tagged credit, retry protection, and outgoing damage. Both Unity Play Mode cases passed in Adventure and Chaos, covering the first death, reinforcements, unequipping, wave transitions, and cleanup on defeat.

## 5. Connect remaining milestone events

**Dependencies** 3

**Planned work**

- Connect hero, damage, healing, status, timed-clear, boss, zone, and NG+ events. Verify which events each playable mode produces.

**Acceptance criteria**

- [x] Each qualifying event advances the intended milestone. Training targets, failed attempts, and duplicate events produce no credit. NG+ milestones require NG+.

**Status** Complete. Ranked card definitions receive typed combat and successful-wave credit in Adventure and Chaos, including boss waves. Committed recruitments add distinct hero classes to the shared collection, and committed level-ups update its highest hero level. Adventure?s first-zone clear unlocks The Sun. Adventure?s base campaign completion unlocks The World, and only waves that started in Adventure NG+ advance its ranks. Full-deck card authoring remains in Step 8.

**Verification** Focused Unity Edit Mode tests passed for conditions, tag and hit filtering, progression, and save retries. Five Unity Play Mode cases passed, covering Adventure?s NG+ boundary, a full Chaos cycle, training targets, abandoned waves, and defeats.

## 6. Implement conditional combat effects

**Dependencies** 4

**Planned work**

- Connect typed vulnerabilities, health and roster thresholds, and per-enemy elapsed time to combat resolution.

**Acceptance criteria**

- [x] Effects activate at the authored conditions, apply to the intended damage types and targets, and combine correctly with other modifiers.

**Status** Complete. Incoming and outgoing modifiers evaluate damage type and live health at resolution. Roster conditions reflect the living party, and each enemy?s timer begins when it joins the active encounter. Separate cards multiply together. Chaos click damage retains its fixed amount.

**Verification** Unity Edit Mode tests passed for damage-type filters, exact health and time boundaries, live roster changes, late enemies, mid-wave swapping, and combined modifiers.

## 7. Implement encounter-triggered effects

**Dependencies** 4

**Planned work**

- Add first-death triggers, wave-start healing, Judgement stacks, and Temperance’s 30-second intervals.

**Acceptance criteria**

- [x] Triggers fire at the authored moment. Stack caps hold, and modifiers reset correctly on encounter end and loadout changes.

**Status** Complete. Wave start and first-death triggers fire once per wave. Judgement and Temperance add their bonuses within each card and cap at four stacks. The shared combat clock pauses outside active combat, including during dialogue. Unequipping clears that card?s effects and stacks. Re-equipping waits for a subsequent qualifying defeat or interval, and does not replay wave start or first death.

**Verification** Unity Edit Mode and Play Mode tests passed for capped starting heals, first deaths, interval timing through dialogue, stack caps, reinforcements, swaps, and wave cleanup in Adventure and Chaos. The full Edit Mode suite passed all 164 tests. The full Play Mode suite passed all 90 tests after updating the inventory interaction assertions, recruiting a distinct class in the leveling fixture, and isolating the ascend-quip layout fixture from persisted tarot effects. Full-deck card authoring remains in Step 8.

## 8. Author the full deck

**Dependencies** 5, 6, 7

**Planned work**

- Rewrite all 22 assets using the approved unlocks, thresholds, and effects. Give each card a stable ID and update its player-facing description.

**Acceptance criteria**

- [x] Every card has six valid ranks. Each rank resolves to the authored target and value, and its description matches the effect.

**Status** Complete. All 22 existing assets retain their stable IDs and now have six ranks, approved milestones, and player-facing effect descriptions. Each card resolves to the appropriate hero or enemy target and uses the existing shared collection.

**Verification** Compared all 132 rank effect values and 110 upgrade thresholds against the balance table. The full Unity suites passed all 165 Edit Mode and 91 Play Mode tests. The authored Sun, Temperance, Judgement, and Hanged Man ran through the Adventure and Chaos combat fixtures. The World applied its primary-attribute modifiers and restored the derived stats on removal.

**Content coverage** Only three Adventure zones are authored, with at least seven more planned. Current tag counts describe the authored rosters. Evaluate tag milestone pacing in Step 10 against the expanded zone and enemy roster. Arcane hits are available through the Sorceress and Herald. Holy hits and effective ally healing are available through the Cleric and Battlebard.

## 9. Finish collection and loadout UI

**Dependencies** 3, 8

**Planned work**

- Show locked-card requirements, rank colors, current effects, and next-rank progress. Persist slots separately from ownership using the agreed loadout scope.

**Acceptance criteria**

- [x] The UI reflects saved card progress. Equipped slots restore correctly after restart and mode changes according to the chosen scope.

**Status** Complete. The loadout shows four fixed positions. Empty slots use the black inventory frame, and ranks I through VI use the same white, green, blue, purple, orange, and red frames as items. Selecting an empty slot chooses where to equip the next card. Locked cards open the inspector, which shows the rank I effect and unlock requirement. Unlocked cards show their current effect, next-rank requirement, saved progress, and next effect.

**Verification** Reviewed the rendered collection, loadout, and inspector in Unity. The UI test verified all six rank frames, live rank and progress updates, exact slot restoration from the save, and slot persistence across Adventure and Chaos switches. The full Unity suites passed all 165 Edit Mode and 92 Play Mode tests.

## 10. Verify the release flow

**Dependencies** 8, 9

**Planned work**

- Run Unity Edit Mode and Play Mode tests, smoke-test a build, and check milestone pacing against campaign content.

**Acceptance criteria**

- [ ] A fresh profile can unlock and rank cards through T6. Restart, campaign reset, mode switching, and NG+ preserve eligible progress. Combat modifiers clean up correctly.

## Verification checkpoints

- [ ] After task 3, earn, equip, rank up, and reload one card.
- [ ] After tasks 4 and 5, verify tag credit, mode behavior, and replay safety.
- [ ] After tasks 6 and 7, verify effects and cleanup before authoring the full deck.
