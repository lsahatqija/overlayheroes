# Persistence and end-to-end verification

## Scope

Persist inventory and equipment in the campaign save. Coordinate the persistence boundary early with ownership and wave rewards.

## Acceptance criteria

- Save rolled item records, including their Essence value and location, against the campaign save. Preserve equipment by stable authored hero identity across departures and re-equip it when that hero returns. Restore compatible older saves, rebuild equipment effects once, and follow the agreed handling for missing content or heroes.
- Honor the chosen cooldown and pending-loot lifetime. Coordinate item reward commits and campaign checkpoints so interruption cannot replay or silently lose a committed award under the supported save flow.
- Verify the normal loop from combat through reward, inventory, equipment effects, unequip, sale, and the next wave.

## Testing requirements

- EditMode save tests for old saves, round trips, absent heroes with saved gear, missing references, and repeated loads.
- PlayMode or standalone checks for victory through reward and reload, interrupted reward flow and duplicate claim or sale attempts, defeat/retry, departing and returning heroes, Essence sales, and growing the inventory beyond 36 items.

See the [inventory plan](plan.md) for dependencies and open design decisions.
