# Global tarot implementation plan

All campaigns and game modes share one tarot collection, including unlocks, ranks, and milestone counters. Each of the 22 existing cards gets a stable ID and six hand-authored tiers. The four equipped slots use one shared selection stored separately from collection ownership and campaign checkpoints in `progression.json`.

Use the existing party modifier handles for passive effects. Add enemy roster targeting and use combat or encounter hooks for conditional effects. Track milestone eligibility through shared combat events and mode-specific encounter outcomes. The World requires NG+ wave clears, while tag milestones use authored enemy tags.

Combat progress settles on a successful encounter. Failed and abandoned attempts discard pending combat counters. Recruitment and hero-level unlocks settle when those progression events are committed. Save each encounter award once using an identity that distinguishes campaigns, modes, and legitimately repeated clears. Define recovery across save boundaries before wiring campaign writes.

The Fool and Death are integration checks for the shared card system. Use The Fool to verify that a first wave clear unlocks a card, the menu equips it, later dodges rank it up, and a restart restores the new rank. Use Death to verify tag tracking, enemy targeting, and modifier cleanup. Both cards use the same authored schema and runtime as the rest of the deck.

The accepted design includes Death for Undead, The Devil for Demon, and The Tower for Horror. Temperance ticks every 30 seconds and caps at four stacks. The Hanged Man unlocks on a clear with all starting heroes alive and at least one below 25% health. Use the agreed revised rank thresholds and keep Judgement's original thresholds.

Before the full content pass, check which modes emit qualifying encounter outcomes and measure tag frequency and access to Arcane, Holy, and ally healing. Confirm which encounters permit swapping and how modes without wave clears settle progress.

See [the balance decisions](balance.md) for equipped effects, unlock conditions, and rank thresholds, and [the implementation checklist](todo.md) for dependencies and verification.
