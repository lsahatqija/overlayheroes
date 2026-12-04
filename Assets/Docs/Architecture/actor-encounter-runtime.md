# Actor and encounter runtime

```mermaid
flowchart TD
    Scene["SampleScene and Init Args"] --> Entry["EntryPoint"]
    Content["Authored catalog and spawn slots"] --> Entry
    Entry --> Game["GameManager"]
    Game --> Mode["CampaignGameMode"]
    Mode --> Level["LevelManager and CampaignProgression"]
    Mode --> Rosters["HeroManager and EnemyManager"]
    Mode --> Economy["EconomyManager"]
    Mode --> Dialogue["DialogueCoordinatorService"]
    Rosters --> Actor["Actor and owned abilities"]
    Actor --> Combat["CombatantState and CombatResolver"]
    Combat --> Modifiers["Owned modifier handles"]
    Actor --> Presentation["ActorPresentation and actor HUD"]
    Mode --> UI["Overlay views and encounter log"]
```

- **Startup.** `EntryPoint` validates scene slots and catalog content, initializes settings, and creates each scene-owned roster manager through Init Args with explicit dependencies. It opens the gameplay gate only after presentation and gameplay services are available. The overlay hosts the in-place Retry and Quit surface.
- **Actors and combat.** The roster admits an actor after its state and ability instances are ready. The cast clock owns effect resolution, recovery and cooldowns. Target selection locks at acceptance, execution filters the locked set, and cancellation refunds the actual stamina spend when no locked target survives. Presentation reads actor state and plays the corresponding sprite and animation.
- **Modifiers and resources.** `CombatantState` retains its modifier collection across base-stat updates. Modifier handles own removal. `CombatResolver` applies damage and healing, and ability restoration uses the amounts actually applied. Leveling owns level-up restoration and committed changes.
- **Encounters and progression.** `GameManager` hosts one active mode. The campaign owns the encounter ID, spawn and reward timers, rest dialogue, progression and checkpoints. Spawn publication and wave completion check encounter authority. The final defeated enemy has a timed presentation expiry before the wipe is committed. Mode replacement or reset revokes the old encounter's authority and cancels its pending work.
- **Lifecycle.** Roster managers, scene views and the dialogue coordinator dispose their signal handles at their respective lifecycle boundaries. Dialogue uses its own advancement clock while encounter and combat ticks are paused. The Windows overlay owns its native window integration and suspend/resume notifications.

The [integration verification](../ActorEncounterRefactor/16-integration.md) maps the scene and isolated regression coverage to these contracts.
