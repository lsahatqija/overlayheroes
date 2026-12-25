# Hero identity and recruitment

## Scope

Use the authored hero identity for recruitment eligibility and equipment restoration across departures and re-recruitment.

## Acceptance criteria

- Only one instance of an authored hero type can be recruited at a time. The recruitment command enforces this even if called with stale UI state.
- Disable and gray out the recruit button while that hero is recruited. Re-enable it when the hero leaves and is eligible to return.
- Heroes can be recruited again immediately after death. A recruitment cooldown is future work.
- On re-recruitment, restore the equipment saved for that authored hero. Reordering the party or recruiting another type leaves equipment ownership intact.

## Testing requirements

- EditMode tests for duplicate recruitment, separate hero types, and recruiting a departed hero again.
- PlayMode checks for button availability, departure and return, equipment restoration, and loading a campaign with gear assigned to an absent hero.

See the [inventory plan](plan.md) for dependencies and open design decisions.
