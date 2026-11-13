# Phase 0 Baseline and Safety Rails

Status: implemented on branch `1-refactor` on 2026-11-13.

## Supported baseline

- Unity: 6000.3.26f1.
- Shipping target: Windows x64 (`StandaloneWindows64`).
- Enabled build scene: `Assets/Resources/Art/Scenes/SampleScene.unity`.
- Presentation: always-on transparent desktop overlay.
- macOS remains exploratory and is not a supported Phase 0 build target.

## Implemented safety rails

- `OverlayHeroes.Phase0.Editor` contains a non-destructive content validator,
  available from **Overlay Heroes > Validation > Run Phase 0 Content
  Validation**.
- `OverlayHeroes.Phase0.EditMode.Tests` contains eight legacy
  characterizations. Reflection is intentional: tests can observe
  `Assembly-CSharp` without moving production code into asmdefs before Phase 1.
- `OverlayHeroes.Phase0.PlayMode.Tests` contains two smoke tests for scene
  bootstrap/recruitment presence and runtime access to zone/wave content.
- The current overlay UI is captured at 1920x1080 and 1280x720 under
  `Baseline/Images`.
- Editor compilation is clean: zero errors and zero warnings.

## Verification results

| Check | Result |
| --- | --- |
| Content structure and missing scripts | Passed |
| EditMode characterizations | 8 passed, 0 failed |
| PlayMode smoke tests | 2 passed, 0 failed |
| Windows x64 build dry-run | Passed; one expected scene resolved |
| Windows x64 player build | Passed; 0 errors, 0 warnings, 461,116,507 bytes |

The EditMode suite covers current stat scaling, percentage resistance damage,
targeted healing, party-position lookup, status buildup, the current
wave-counter terminal quirk, and shared-currency spending.

## Correctness blockers fixed

Only changes necessary for a reliable baseline were made:

1. Runtime files no longer import `UnityEditor` or `NUnit.Framework`; those
   imports crossed the player compilation boundary even though they were unused.
2. `Actor.Heal` now ignores null payloads and only changes the named target. The
   previous `||` condition accepted every non-null heal and could dereference a
   null payload.

No assets were moved, no serialized field was renamed, and no balance value was
changed.

## Visual references

- `Baseline/Images/overlay-idle-1920x1080.png`
- `Baseline/Images/overlay-idle-1280x720.png`

The black field is expected: it is the transparent overlay clear color when
viewed as a conventional PNG. The visible edge controls and bottom HUD are the
reference pixels to preserve during the UI Toolkit migration. Later UI states
(recruitment, hero detail, dialogue, active wave, settings, and tarot) should be
added immediately before their respective vertical-slice migrations.

## Deterministic trace limitation

The legacy combat loop has no injectable seed, clock, or trace sink. It consumes
`UnityEngine.Random`, `Time`, coroutines, and animation callbacks directly.
Claiming a reproducible seeded combat trace in Phase 0 would therefore be
misleading. The tests lock deterministic formulas and content reachability;
Phase 3 must introduce the random source, simulation clock, and event trace
before full seeded battle traces become an enforceable baseline.

## Build-performance observation

The first Windows build spends substantial time preparing TextMeshPro URP shader
variants. This is a performance risk for local and CI iteration, not a reason to
change rendering settings during behavioral characterization. Measure and tune
shader stripping in a dedicated build-performance change.

## How to rerun

With the project open and the Unity Pipeline connection available:

```text
unity recompile --project-path F:\overlayheroes --strict
unity command test run --mode editor --project-path F:\overlayheroes --caller plugin --skill unity-cli
unity command test run --mode playmode --async-tests true --project-path F:\overlayheroes --caller plugin --skill unity-cli
unity command test status --detail full --project-path F:\overlayheroes --caller plugin --skill unity-cli
```

The build output is intentionally outside `Assets` at
`F:\overlayheroes\Builds\Phase0Baseline\OverlayHeroes.exe`.

Final verified build ID: `build_17db0e44ada5`. The cached incremental build
completed in 4.211 seconds. The initial full build took 664.748 seconds, almost
entirely due to the TextMeshPro URP shader-variant preparation noted above.
