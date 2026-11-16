# Decision Log and Open Questions

Status: first decision round answered on 2026-11-13. Remaining questions
materially affect the target architecture. Answers should be recorded rather
than removing the original question.

## Resolved decisions — round 1

1. **Platforms:** Windows is the only committed shipping platform. macOS may be
   pursued only if equivalent transparent-overlay behavior can be implemented.
   No other platforms are targeted.
2. **Presentation mode:** The game is always an overlay; conventional fullscreen
   or windowed presentation is not a target.
3. **Movement:** Simulation uses fixed slots. Animated transitions between slots
   are allowed and desirable, but are not currently implemented.
4. **Party capacity:** Four permanent slots per side, expandable to eight total
   positions. The additional four are summon-only and interleaved between the
   permanent slots.
5. **Determinism:** Undecided. The strategy documents costs, benefits, and a
   recommendation for deterministic combat without promising replay support.
6. **Background behavior:** Progress continues while the user is passive or
   focused on another window.
7. **Ability AI:** Tactical scoring with weighted-random fallback. Selection
   policy must be independently toggleable in the Editor, especially for enemy
   behavior testing.
8. **Level sequence:** An authored easy opening wave, randomized intermediate
   waves from an authored list, and an authored final boss wave. A boss level has
   a unique boss and dialogue.
9. **Endgame:** Congratulation/dialogue/unlocks followed by NG+. Overall level is
   retained and scaling continues indefinitely as an idle/incremental game.
10. **XP:** One shared user currency spent on hero levels. Heroes and enemies do
    not need individual XP. The currency may be renamed.
11. **Status reapplication:** Statuses stack, but applying further stacks to an
    already affected target becomes substantially harder through a higher meter
    threshold or temporary resistance.
12. **Tarot/items:** Both passive and active/triggered effects are required.
13. **Authoring:** Most content must be authorable without code; focused custom
    C# extensions must remain possible.
14. **Saves:** No save format exists. A save system is required.
15. **DI:** Retain InitArgs.
16. **Runtime model:** Pure/testable C# runtime objects behind Unity views are
    acceptable.
17. **Migration:** Migrate serialized assets carefully and retain originals until
    code behavior and UX are validated by the project owner.
18. **Documentation:** Keep architecture documentation under `Assets/Docs`.
19. **Inspector workflow:** Hero, enemy, ability, stats, preferred positions,
    targeting strategies, and related content must remain easy to edit directly
    in Unity.
20. **UI:** Migrate runtime UI from uGUI/Canvas to UI Toolkit.

## Resolved decisions — round 2

21. **Deterministic randomness:** Adopt deterministic combat under explicit
    seeds and a simulation clock. Gameplay may remain random; seeded sources
    make outcomes reproducible.
22. **Passive progression:** Progress only while the application is running. No
    offline progress is calculated while closed. Suspend/lock behavior still
    needs a precise clock policy.
23. **AI configuration:** Global mode is either tactical-with-weighted-fallback
    or weighted-random-only. Each hero/enemy definition selects tactical or
    weighted behavior, constrained by the global mode.
24. **Tactical priorities:** Consider damage, healing need, kills, status
    vulnerability, stamina, position, cooldowns, boss priority, and party
    composition. Priority order is authored per actor to express its role.
25. **Selection scope:** Tactical scoring and weighted fallback choose among an
    actor's currently available abilities. They are not global or independently
    owned by each ability.
26. **Summon sources:** Future heroes and enemies may summon units.
27. **Summon model:** Summons are full actors with health, abilities, statuses,
    levels, and UI.
28. **Summon lifecycle:** Summons are targetable/healable and may terminate on
    death, timer, or summoner death according to their definition. Enemy summons
    must die before a wave completes.
29. **Summon slots:** Each permanent slot has one adjacent summon slot. Summoners
    may fill multiple free summon slots; summon abilities are unusable without
    sufficient capacity.
30. **Boss levels:** Only designated boss levels contain unique boss enemies and
    dialogue.
31. **Wave authoring:** Intermediate-wave count remains authored per level; wave
    selections may repeat.
32. **NG+ retention:** Preserve roster, hero levels, Essence, tarot, items,
    unlocks, zone access, and statistics. Increase enemy levels for the new lap.
33. **Difficulty index:** Eventually combine completed levels, average party
    level, NG+ cycle, and a separate scaling value. Exact design is deferred to
    the leveling-system rework.
34. **NG+ scaling curve:** Undecided.
35. **Currency:** Rename shared XP to `Essence`.
36. **Status stacking:** Successful reapplication refreshes duration and combines
    damage. Reapplication becomes harder while active.
37. **Status resistance:** Increase both buildup threshold and resistance during
    the active effect. Do not impose a hard stack cap.
38. **Tarot/item activation:** Support passive, automatically triggered, and
    explicitly activated effects.
39. **Items:** Generate runtime item instances with rarity plus affixes/prefixes
    and suffixes selected from authored definitions.
40. **Inventory interaction:** Support drag-and-drop.
41. **Save profile:** One profile with automatic saves at meaningful mutations
    and progression checkpoints.
42. **Dialogue:** Pause simulation and allow line-by-line skipping/advancement.
43. **Localization:** Planned for later. New interim content is English only.
44. **Actor HUD:** Use screen-space UI Toolkit positioned from the actor's visual
    location, including animated slot transitions.

## Resolved decisions — round 3

45. **Suspend behavior:** Freeze simulation while Windows is sleeping or locked;
    do not calculate catch-up progress.
46. **Global AI override:** Weighted-only global mode forces all actors to use
    weighted selection even when an actor profile requests tactical behavior.
47. **Tactical profile:** Use an ordered consideration list with a tunable weight
    per entry.
48. **AI ties:** Weighted random resolves tied or zero tactical scores.
49. **Behavior authoring:** Use reusable behavior-profile assets with optional
    per-actor overrides.
50. **Summon placement:** Fill the nearest available summon slot first, then the
    next-nearest free slot.
51. **Summon level:** Inherit level from the summoner.
52. **Recursive summons:** Summons cannot summon additional units.
53. **Summoner-linked death:** A linked summon receives lethal damage when its
    summoner dies, preserving normal death handling and presentation.
54. **Wave terminology:** Reserve `BossWave` for boss levels and use `FinalWave`
    for the authored final wave of an ordinary level.
55. **Status damage stacking:** Reapplications add a diminishing percentage of
    additional damage and refresh duration.
56. **Status difficulty scaling:** Active-status buildup threshold and resistance
    grow multiplicatively. The exact multiplier derives from the target actor's
    stat spread.
57. **Status UI:** Keep one buildup bar and show multiple icons above it to
    communicate active stack counts per status.
58. **Active-effect UI:** Player-activated tarot/item effects are available only
    during active combat through a dynamically populated hotbar.
59. **Item acquisition:** Items enter the inventory only when enemies drop them
    as loot. Boss rewards, shops, crafting, and item unlock systems are out of
    scope.
60. **Inventory:** Use a capacity-limited grid. Items can be favorited or
    destroyed; destruction returns Essence. `Destroy All` affects only
    non-favorite items.
61. **Save retention:** Maintain one rolling primary save plus periodic backups.
62. **Dialogue pause:** Pause every simulation clock, including statuses,
    cooldowns, summons, VFX-driven gameplay, and progression. UI animation may
    continue.
63. **Localization:** Introduce stable localization keys now; English remains the
    only authored language during the current phase.
64. **UI migration:** Preserve the current visual design during every UI Toolkit
    migration. Any redesign is a separate future project.

## Resolved decisions — round 4

65. **AI scoring:** Calculate every consideration. The ordered list is used only
    for deterministic tie-breaking, encouraging diversified behavior.
66. **AI authoring complexity:** Expose scalar consideration weights, not curves.
67. **Default profiles:** Provide reusable role profiles such as Tank, Healer,
    Assassin, Summoner, and Boss, with per-actor overrides.
68. **Enemy summon rewards:** Killed enemy summons grant Essence and activate
    ordinary enemy-kill triggers.
69. **Allied summon events:** Allied summon deaths activate ordinary ally-death
    triggers.
70. **Wave cleanup:** Remove all remaining summons when a wave ends.
71. **Summon choice:** A summon ability may choose among multiple summon
    definitions.
72. **Status diminishing factor:** Author one shared factor per status type for
    every application of that status.
73. **Status refresh:** Successful reapplication resets remaining duration to the
    status's base duration.
74. **Status stack display:** Display stack icons individually without collapsing
    them into a count.
75. **Active effects:** Tarot/item hotbar actions may have cooldowns and charges.
76. **Hotbar input:** Support mouse activation and configurable keyboard
    shortcuts.
77. **Equipment:** Each hero has exactly two item slots.
78. **Inventory capacity:** Fixed capacity of 12 items; it does not expand.
79. **Overflow loot:** Full-inventory drops enter a pending list. The player may
    replace inventory items or clear pending items into Essence.
80. **Item destruction value:** Combine base value, rarity, affix quality, and
    progression level.
81. **Bulk destruction safety:** Confirm `Destroy All` with item count and total
    recovered Essence; favorites are excluded.
82. **Battle persistence:** Save only completed-wave checkpoints, not exact
    in-progress battle state.
83. **Backup cadence:** Create at most one periodic backup per day, and only while
    the application is running.
84. **Dialogue pause:** Pause character and gameplay animations as well as all
    simulation clocks.
85. **Localization keys:** Use human-readable, feature-scoped keys.
86. **Visual parity:** Capture reference screenshots at target resolutions before
    each UI panel migration and use them as acceptance references.
87. **Tarot collection:** Tarot cards come from a fixed authored catalog and are
    unlocked by game events. The retained collection has no capacity and cards
    cannot be destroyed. Equipped tarot effects apply to the entire hero party.
88. **Item scope:** Runtime items combine an authored base, optional authored
    prefix and suffix, and rarity. Equipped item effects apply only to the hero
    carrying the item.

## P0 — Must answer before finalizing the architecture

### Product and platform

1. Is Windows the only intended shipping platform, or should non-overlay builds
   eventually run on macOS/Linux/Steam Deck?
2. Is transparent desktop-overlay mode mandatory at all times, or should the
   game also support a conventional window/fullscreen mode?
3. Is the game strictly offline and single-player? Are cloud saves, Steam
   achievements, or live configuration planned?
4. What are the minimum and target Windows versions?
5. Should gameplay continue when the overlay is click-through, unfocused, the
   desktop is locked, or the computer resumes from sleep?

### Combat semantics

6. Does “actors cannot move” prohibit only player/navigation movement, or should
   slot-reordering animations such as the current HeroManager lerp also be
   removed?
7. Is combat intended to be deterministic for a given seed? Are replays,
   simulation, balance tooling, or server verification future goals?
8. Should combat use frame time, a fixed simulation tick, or discrete scheduled
   actions independent of rendering?
9. How does an actor choose among multiple usable abilities: authored priority,
   first-in-list, weighted random, utility scoring, or another rule?
10. Can multiple actors resolve actions simultaneously, and if so how are deaths,
    healing, and target invalidation ordered?
11. When an actor dies, should it become untargetable immediately even if its
    corpse remains visible for an animation?
12. Are party positions exactly four fixed slots per side? Can future effects
    swap, push, summon, or temporarily add actors?
13. Are current damage, resistance, critical, dodge, healing, stamina, and stat
    scaling formulas authoritative, or are they prototypes open to redesign?
14. Should a heal be dodgeable? The current implementation checks dodge chance.
15. Should healing scale with the caster, the target, or both?

### Statuses, buffs, and modifiers

16. For each status type, what happens when it is reapplied: refresh duration,
    extend duration, add stacks, replace magnitude, keep strongest, or create
    independent instances?
17. Is buildup shared per status type and target? Does buildup decay during an
    active effect, reset on trigger, or persist?
18. Can status effects be cleansed, resisted completely, reflected, made immune,
    or converted to another effect?
19. Are buffs conceptually the same modifier system as statuses, differing only
    in source and tags?
20. Do you need triggered effects such as “after taking damage,” “on kill,” “once
    per wave,” or “when below 30% health” for tarot/items?

### Encounter progression

21. Precisely define a level: how many ordinary waves, when the boss wave spawns,
    and when the level-complete event fires.
22. Precisely define a boss level versus an ordinary level with a boss wave.
23. What happens after the final level of the final zone: endless scaling,
    campaign completion, loop, prestige, or stop?
24. On defeat, what is the checkpoint and what state persists: zone, level,
    recruited heroes, hero levels, XP, items, tarot, and health?
25. Are waves authored exactly, randomly sampled from a pool, procedurally
    generated, or some combination?

### Recruitment, heroes, and economy

26. Is four heroes a permanent rule or a configurable current limit?
27. Can duplicate hero classes be recruited?
28. Is recruitment free, one-time, random, gated by progression, or purchased?
29. Is XP one shared currency, per-hero experience, or both?
30. Must leveling validate and spend XP atomically even when triggered outside
    the current button UI?
31. Is there a hero level cap, respec, dismissal refund, death penalty, or
    permanent death?

### Tarot and items

32. How many tarot cards may be equipped, and can duplicates stack?
33. Can tarot loadouts change during combat, only between waves, or only outside
    a run?
34. Are tarot cards passive modifiers, triggered abilities, active abilities, or
    all three?
35. What item slots exist per hero, and can items be shared/moved while equipped?
36. Are items persistent inventory objects with rolled affixes, or immutable
    definition assets like the current tarot cards?
37. Do tarot cards and items level up, have rarity, durability, charges, or set
    bonuses?

### Content-authoring expectations

38. Who will add most future content: programmers, designers using the Inspector,
    or external data/mod authors?
39. Should a designer be able to create most abilities/cards/items without new
    C# classes?
40. Is runtime mod support a goal? If yes, ScriptableObject-only content and
    Addressables assumptions change substantially.
41. Approximately how many heroes, enemies, abilities, items, cards, levels, and
    zones are expected at launch?

### Persistence and compatibility

42. Does any save data already exist outside the empty settings methods?
43. Must future refactors preserve compatibility with existing player saves?
44. Is preserving every current ScriptableObject and prefab reference mandatory,
    or may we run explicit asset migrations?
45. May serialized field names/types change if `[FormerlySerializedAs]` and a
    verified migration are provided?

## P1 — Needed before implementation planning

### Architecture preferences

46. Do you want to keep InitArgs as the long-term DI framework?
47. Are you comfortable with ordinary C# domain objects behind MonoBehaviour
    views, or do you prefer gameplay state to remain directly inspectable on
    components?
48. Should we retain an event-driven style with typed events, or prefer direct
    service calls except for presentation notifications?
49. Do you want strict feature asmdefs and namespaces even though they initially
    increase setup and migration work?
50. Are additional production packages acceptable, or should the refactor avoid
    new dependencies unless essential?

### Dialogue and localization

51. Does dialogue pause combat, run concurrently, or depend on the scene/event?
52. Must dialogue be skippable, manually advanced, branching, voiced, or timed?
53. Can more than two speakers participate in one sequence?
54. Is localization planned for all player-facing text? The settings model lists
    languages, but current content stores raw strings.
55. Should speaker eligibility use stable hero IDs rather than parsing display
    names into the `HeroClass` enum?

### UI and presentation

56. **Resolved:** UI Toolkit is the target runtime UI framework. uGUI may coexist
    temporarily during staged migration.
57. Should UI panels be allowed to issue domain commands only, with all
    validation in application services?
58. Are the current animation controllers and prefab structures expected to
    remain visually unchanged during the architecture work?
59. What are the expected minimum hardware and performance targets?

### Testing and delivery

60. Which build target should be the mandatory regression build?
61. May we add EditMode and PlayMode test assemblies and test-only content?
62. Is seeded combat simulation acceptable for golden/characterization tests?
63. Must every migration phase remain release-ready, or is a temporary refactor
    branch allowed to be unplayable between commits?
64. What source-control workflow should be used for this work, and who approves
    milestone behavior changes?

### Documentation placement

65. **Resolved:** Keep documents under `Assets/Docs/Architecture`.

## Initial recommendation defaults

Current defaults and confirmed decisions are:

- Windows-only launch scope, with a possible future macOS overlay adapter;
- always-overlay presentation;
- offline single-player;
- four permanent fixed slots plus four interleaved summon-only slots;
- deterministic simulation under an injected seed and clock;
- InitArgs retained only at the Unity composition boundary;
- pure C# combat/application code with typed events;
- UI Toolkit migration by vertical slice, with temporary uGUI coexistence;
- designer-authored ScriptableObject definitions with composable targeting and
  effect strategies;
- incremental serialized-asset migration;
- versioned saves and endless NG+ progression;
- documentation retained under `Assets/Docs/Architecture`.
