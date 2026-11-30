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
- owner health/stamina, target health states, party health, and minimum-valid-target conditions;
- stamina cost and cooldown;
- damage and healing independently, including amount, damage type, attribute
  scaling, critical hits, and dodge rules;
- target stamina drain and caster health or stamina restoration;
- status type, tick damage, buildup, duration, tick interval, and diminishing
  damage factor;
- an optional VFX prefab, offset, and lifetime.

Assign the resulting asset to a hero or enemy data ability list. All 27 gameplay
ability assets use the shared `Ability` type. The existing asset GUIDs and
hero/enemy ability-list references were preserved when the subclasses were removed.

Position selection happens before state preference. Summons use an
`AbilityTargetSlot` component whose adjacent position (1–4) makes them eligible
whenever that main position is selected. State preference then orders eligible
targets by random choice, health, stamina, absence of active status effects, or
the active Poison, Freeze, Curse, and Bleed effects. Selecting no positions is
equivalent to selecting all four. Consecutive targeting can include neighboring
actors at full strength. Piercing locks the next actor behind a primary target
and applies the target effects at half strength.

## Runtime boundaries

The actor owns cast timing, stamina cost, cooldown, and locked targets.
`AuthoredAbilityExecutor` selects targets at acceptance and executes effects
against the surviving locked targets. Damage, healing, status buildup, resistances,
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
