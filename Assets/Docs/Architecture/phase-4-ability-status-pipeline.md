# Phase 4: ability and status pipeline

Phase 4 replaces subclass-first ability authoring with a composed `Ability`
asset. A conventional hero or enemy ability is now data: targeting,
conditions, stamina cost, cooldown, damage, healing, stamina change, status
effect, and a presentation-only VFX cue.

## Authoring workflow

Create **Ability > Composed Ability**, or copy
`Resources/Abilities/Templates/Basic Damage Ability.asset`. Configure:

- target side, any combination of the four positional slots, a separate state
  preference, maximum count, owner exclusion, alive/targetable requirements,
  and target health range;
- owner health/stamina and minimum-valid-target conditions;
- stamina cost and cooldown;
- damage and healing independently, including amount, damage type, attribute
  scaling, critical hits, and dodge rules;
- stamina gain or loss;
- status type, tick damage, buildup, duration, tick interval, and diminishing
  damage factor;
- an optional VFX prefab, offset, and lifetime.

Assign the resulting asset to a hero or enemy data ability list. Existing
subclassed ability assets are not migrated: they remain temporary compatibility
while content is manually recreated in the composed authoring system, then may
be deleted.

Position selection happens before state preference. Summons use an
`AbilityTargetSlot` component whose adjacent position (1–4) makes them eligible
whenever that main position is selected. State preference then orders eligible
targets by random choice, health, stamina, absence of active status effects, or
the active Poison, Freeze, Curse, and Bleed effects. Selecting no positions is
equivalent to selecting all four.

## Runtime boundaries

`AuthoredAbilityExecutor` selects and validates targets, pays the cost, and
executes the composed effects. Damage, healing, status buildup, resistances,
and regeneration continue through the Phase 3 typed combat runtime. VFX stays
outside that domain path.

Statuses use exact disposable modifier handles. Refreshing or replacing a
status disposes only its own modifiers, so cleanup restores the correct value
even when several effects overlap. Reapplication refreshes duration, increases
the buildup threshold and resistance, and applies the authored diminishing
tick-damage factor.

## Validation

The content validator rejects invalid authored abilities, including missing
effects, invalid health ranges or target counts, and non-positive configured
amounts. EditMode coverage checks classless ability authoring and exact modifier
replacement/restoration; the existing headless combat and PlayMode suites
remain the regression boundary.
