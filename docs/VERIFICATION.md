# Release verification

## v0.9.1

The published WebGL and Windows x64 builds use Unity **2023.1.14f1** and source commit `c34dc2a`. The release includes the Windows player, Unity project archive, and SHA-256 checksums. [v0.9.1 release](https://github.com/GraysonWills/haunter-in-the-dark/releases/tag/v0.9.1) · [Live browser build metadata](https://graysonwills.github.io/haunter-in-the-dark/build-info.json)

| Check | Result |
|---|---|
| Windows campaign | 65 assertions passed on the release candidate and again from the extracted release ZIP. Coverage includes all six levels, navigation, distraction timing, reaching to feel, and the final exit. |
| Windows guided opening | 87 assertions passed. Coverage includes the cane, pickup and throw lessons, pause and resume, retry, and skipping the tutorial. |
| Browser touch adapter | 26 tests passed, including keyboard activation, crouch retention, and the expanded pause behavior. |
| Browser play | Chrome and Firefox passed desktop mouse capture and input checks. An emulated iPad WebKit profile passed touch controls, pause and resume, and orientation changes. |
| Public downloads | All eight deployed WebGL files matched the published SHA-256 manifest. A live Chrome run entered Daredevil level 6, retained crouch after pausing, and emitted a cane pulse from the focused button. The public Windows ZIP matched the tested archive. |

One concurrent Windows campaign run missed the courtyard's five-second timing assertion. Both the standalone rerun and the extracted ZIP run passed. The iPad browser check used emulation on Windows. Physical iPhone and iPad testing remains open.

Run the native tests from the project folder in PowerShell after installing the editor and Windows build support:

```powershell
.\Build.ps1 -Target Windows
.\Test-Expansion.ps1
.\Test-Tutorial.ps1
node --test Tests/touch-controls.test.cjs
```

For the WebGL build and playable browser checks, see [browser build and hosting](WEBGL.md). The [expansion report](EXPANSION-VERIFICATION.md) and the [browser touch report](TOUCH-VERIFICATION.md) document earlier releases.

## v0.3.0 Archive prototype, November 11, 2026

Built successfully with the installed Unity 2023.1.14f1 editor for Windows x64 using Direct3D 11 and the built-in renderer. The delivered player is a non-development build.

Before publishing v0.3.0, a fresh copy of `Assets`, `Packages`, `ProjectSettings` and `Build.ps1` was built successfully with no existing Library or build cache. The PowerShell script detected the editor automatically and produced the Windows executable. The release includes a standalone play guide and SHA-256 checksums for both download archives.

The final in-player integration run passed **50 checks**, with **zero failed checks and zero Unity runtime errors/exceptions**. Exact results are preserved in `evidence/smoke-report.json`.

Checks cover scene references, title rendering, beginning gameplay, runtime navigation, exit reachability, visible monochrome cane ripples, sound pulses, 32 throwable props, pickup, persistent held outlines, near-wall viewmodel retraction and actual visible pixels, physics/scale restoration on throw, collision sound, tabletop decoys, bounded noise investigation, self-sound exclusion, hearing range, retargeting, pawstep generation, finite stopping, actual proximity capture, restart and the physical exit threshold.

Version 0.3 verifies reduced hearing, immediate diversion from a fresh player pursuit, full travel to a 7.5 m-away impact, a full five-second timer beginning on arrival, and immunity to player footsteps, cane taps, other objects and repeated bounces during both travel and inspection. The timer is not extended by these sounds. Logged drift and target displacement during the linger are both 0.0000 m. Actual movement remains faster than the player's sprint, and the creature returns to the exit afterward.

A physical escape test moves the CharacterController from (0,0,6) toward the door at the real 1.35 m/s crouch speed while emitting crouched footsteps every metre. A distraction to the right of the door keeps the creature committed until the player crosses the actual exit threshold. This test passes without calling Escape directly.

The saved scene explicitly contains chase speed 5.8, return speed 4.8, paw interval .22, movement hearing scale 80, cane multiplier 14, impact multiplier 6, and object listen time 5. Hearing caps are 28 m for footsteps, 16 m for cane taps and 8 m for impacts. The existing environment was preserved during the targeted scene migration.

Inspected actual captured frames for the title, cane wave, carried bottle (including facing a nearby wall), creature, and ending screens. Also used the normal Windows player UI to verify Enter starts play, Space taps the cane, Escape pauses and releases the cursor, and Start Again returns to the title.

### Browser verification — November 11, 2026

Built the same scene for WebGL 2 using Unity 2023.1.14f1, with Gzip compression and decompression fallback for ordinary static hosting. The complete site is approximately 5.4 MB. The final WebGL player passed all **50 integration checks with zero failures and zero Unity runtime errors**, including runtime navigation, echo shader pixels, held-object outlines, physical throwing, the five-second distraction commitment, capture, restart and an actual crouched escape through the door. Results and representative browser-rendered frames are in [evidence/webgl](evidence/webgl).

Separate Chromium input checks verified starting with Enter, mouse capture and camera movement, walking, crouching, cane input, running Web Audio contexts producing non-silent buffers, Escape pause, Enter resume, and fullscreen entry/exit. An immediate resume after Escape safely returns to pause if the browser rejects mouse capture; another user gesture can retry. This also fixes Unity's deferred pointer-lock request missing a fast key-up event. Normal browser visits do not enable the test sequence or diagnostic state.

Chromium emits six WebGL format-capability probe warnings during Unity startup; rendering checks pass and no console errors were recorded. Browser validation was performed on Windows in Chromium; mobile touch controls and cross-browser/platform testing remain outside this prototype's verification.

After remapping browser crouch to Shift/C and sprint to R, focused Chromium input checks confirmed actual movement with Left Shift + W, Right Shift + W, C + W, and R + W. Holding crouch and sprint together remained quiet, releasing the keys returned to walking, and the tab stayed open. Title and pause screenshots confirmed the matching control hints. Native Windows bindings remain unchanged.

### Limits of the v0.3.0 checks

This is a one-room prototype with procedural placeholder models/audio. Automated checks cover the core loop but do not replace a full player-driven balance test. Mouse look, movement, crouching and charged throws should receive more playtesting before expanding the level. No validation was performed on macOS, Linux, mobile, URP or HDRP.

Earlier checks caught and corrected HUD transform scaling, held Rigidbody interpolation, near-wall occlusion, unreachable tabletop sound targets, and a partial-stride reset that could suppress footsteps. Live keyboard input is disabled during scripted checks to keep creature behavior tests deterministic. Hidden Windows test windows cannot provide reliable screenshot evidence, so visual tests use a visible player.
