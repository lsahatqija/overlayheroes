# Migration Safety Rules

These rules apply to every refactoring phase.

1. Keep the original implementation and assets until the replacement passes
   automated checks and receives UX approval.
2. Do not combine balance changes with architectural moves.
3. Do not move or rename serialized types, fields, scenes, prefabs, or
   ScriptableObjects without an explicit migration and rollback plan.
4. Preserve asset GUIDs and current Inspector authoring workflows.
5. Introduce new paths beside legacy paths, bridge them, validate both, then
   remove the legacy path in a later reviewed change.
6. Add or update a characterization test before changing classified behavior.
7. Every feature slice must end with clean compilation, EditMode tests,
   PlayMode smoke tests, content validation, and a Windows player build.
8. UI Toolkit slices must compare against reference captures at 1920x1080 and
   1280x720 and preserve layout, typography, colors, animation timing, and
   anchored actor HUD behavior unless a redesign is separately approved.
9. No new gameplay rule may depend on animation callbacks, frame timing,
   global random state, or unowned static subscriptions.
10. Save migrations must be versioned, atomic, and reversible from the most
    recent daily backup.
11. Platform-specific window code stays behind a platform adapter and never
    enters combat, progression, or content assemblies.
12. A discovered defect is recorded in `known-behavior-classification.md`; it is
    never preserved accidentally merely because the old code did it.

## Review evidence for each migration

- Changed behavior and classification.
- Serialized assets touched, including GUID preservation.
- Automated test results.
- Content-validation result.
- Windows build result and output path.
- Before/after UI images where presentation changed.
- Manual UX approval status.
- Rollback instructions while the legacy path still exists.
