# Phase 7 UI art direction

- **Style:** illustrated dark-fantasy field guide: warm worn parchment held by bronze-black frames, ivory serif display type, compact jewel-toned combat meters.
- **Palette:** parchment `#B9936F`, parchment light `#D8BB94`, ink `#2A1711`, ivory `#F3E7D2`, bronze `#B58A45`, iron `#241916`, danger `#8D1717`.
- **Mood:** the game world remains transparent and cool; UI reads like a warm physical book and drawers laid over the desktop.

Panels use `Classic_RPG_GUI` art with nine-slicing. Side menus move horizontally from their nearest edge; settings and tarot move vertically from below. Detail views open by scaling from the book spine. Actor HUDs remain visually attached to their world actors.

## Suspend and resume semantics

- Unfocused desktop play continues normally through `Application.runInBackground`.
- Sleep, lock, and process suspension do not simulate missed combat or random ability decisions; doing so would make combat nondeterministic and alter balance.
- Presentation-only deadlines, including corpse cleanup, catch up on resume.
- Elapsed absence is clamped to eight hours and negative clock movement is ignored.
- The last active UTC timestamp is persisted so restart uses the same policy as resume.

## Resource-loading decision

The project has a small authored content set, so Addressables would add operational cost without a demonstrated scale benefit. Phase 7 replaces scattered path-based loads with one serialized `RuntimeContentCatalog`. The sole Resources lookup is the catalog bootstrap; UI documents, settings, zones, recruits, damage-number prefab, and VFX settings are serialized references inside it.
