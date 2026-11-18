# Phase 1 Compilation Boundaries

Status: implemented on branch `1-refactor` on 2026-11-13.

All first-party runtime types now use the `OverlayHeroes.Runtime` namespace.
Compilation is split into `OverlayHeroes.Core`, `OverlayHeroes.Runtime`, and
`OverlayHeroes.Platform.WindowsOverlay`; the existing Editor, EditMode test,
and PlayMode test assemblies remain isolated from player code.

`OverlayHeroes.Core` contains the stat and attribute contracts and references
no first-party gameplay, presentation, or platform assembly. Runtime depends on
Core, while the Windows overlay is compiled independently. Init(args), uGUI,
and TextMeshPro dependencies are explicit in the runtime assembly definition.

The Init(args) service tags on recruitable hero prefabs were migrated from
`Assembly-CSharp` type names to the namespaced `OverlayHeroes.Runtime`
assembly. Runtime Visual Scripting imports and unused framework imports were
removed. The overlay pointer check now uses Unity's EventSystem directly.

The content validator now checks duplicate hero classes and zone ordering, the
fixed Resources paths used by runtime loading, authored content, and missing
scripts. The current test zones intentionally produce two duplicate-zone-order
warnings; there are no validation errors.

## Verification

| Check | Result |
| --- | --- |
| Editor compilation | Passed; 0 current errors, 0 warnings |
| Content validation | Passed; 0 errors, 2 duplicate test-zone warnings |
| EditMode characterizations | 8 passed, 0 failed |
| PlayMode smoke tests | 2 passed, 0 failed |
| Windows x64 player build | Passed; 0 errors, 0 warnings, 461,132,725 bytes |

Player build ID: `build_810aec11cfdb`.
Output: `F:\overlayheroes\Builds\Phase1\OverlayHeroes.exe`.
