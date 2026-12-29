# Haunter in the Dark

## New workshop demo

[Download Half an Inch](https://github.com/GraysonWills/haunter-in-the-dark/raw/refs/heads/demo/workshop-20261229/Haunter-Workshop.zip) · [Player guide](workshop/README.md)

Four years after his brother leaves, Sonny finds a familiar mechanism at Black Rock. Listen for the part that stays still. This standalone browser chapter includes touch and keyboard controls, sound captions and a journal. Extract the ZIP and open **index.html**. The original Unity game and Windows download below remain available.

## Original Unity prototype

A playable first-person Unity horror concept. Footsteps, cane taps, thrown objects and the creature's paws send expanding waves across a black world, briefly revealing white outlines.

**[Play in your browser](https://graysonwills.github.io/haunter-in-the-dark/)** · [Download for Windows](https://github.com/GraysonWills/haunter-in-the-dark/releases/latest/download/HaunterInTheDark-Windows.zip) · [Release notes and source downloads](https://github.com/GraysonWills/haunter-in-the-dark/releases/latest)

[Quick-start guide](docs/PLAY.txt) · [Browser controls and hosting](docs/WEBGL.md) · [v0.9.1 verification](docs/VERIFICATION.md#v091)

## Campaign

| Level | What to expect |
|---|---|
| 1. Archive | Learn the cane, throwing, and crouching in the guided opening. |
| 2. Courtyard | Approach the crossing to trigger the collapse, then backtrack to the side stairs. |
| 3. Ballroom | Weave between furniture as echoes overlap. Use the distortion setting in the pause menu to soften the effect. |
| 4. Final Maze | Use the overhead echo to get your bearings. Press **M** or tap **Maze scan** to replay it. |
| 5. Quiet Room | In Classic and Ultra Hard, follow prompts to find furniture that gives no echo, then use **G** or **Feel** within reach to trace it. In Daredevil, use the padded furniture as cover. |
| 6. Muffled Hall | Tap the cane near cover. Short, faint echoes make distant sounds harder to read. |

Choose any level from the title screen. Clearing a level and entering the next one saves the farthest entrance you reached in that mode on this device or browser profile. **Continue** opens that checkpoint. **Retry** restarts the current level. Reaching out with **Feel** is silent and becomes available after the guided opening.

![A cane ripple reveals white outlines across the dark room](docs/evidence/03-cane-ripple.png)

## Game modes and sound

Choose a mode before starting or selecting a level. Each mode keeps a separate checkpoint.

- **Classic** uses echo vision and a creature that hunts by sound.
- **Daredevil** gives you continuous red vision and a slower sighted creature. The throw guide marks the first impact with a visible wall.
- **Ultra Hard** gives the creature sight and quieter pawsteps. Its outline is easier to detect up close. Break sight behind cover and listen for the alert cue while it searches.

Echoes fade with distance throughout the campaign. The score swells when the creature detects you, eases during a distraction and settles as it returns to guard. The current cue resumes after a pause.

## Play in your browser

Open **[Haunter in the Dark](https://graysonwills.github.io/haunter-in-the-dark/)** and select **Play in browser**. The game loads directly on the page; no installation or Unity editor is needed. Desktop players use a keyboard and mouse: click the game to capture the mouse, and press Escape to pause and release it. Touch controls appear automatically on compatible touch devices, with large buttons for starting, resuming and restarting.

The browser version uses the same Unity scene, echo shaders and creature behavior as the Windows game. It requires WebGL 2 and WebAssembly. On a phone or tablet, use an up-to-date browser and turn the device sideways for more room. The touch layout keeps the controls and tutorial prompts readable on narrow screens. The first load downloads the game into your browser, so allow the loading bar to finish.

Use the **Touch controls** toggle before starting or while paused to choose the input mode. You can also open **[the touch-mode link](https://graysonwills.github.io/haunter-in-the-dark/?touch=1)** to force touch controls. The fullscreen button expands the game with its controls; when browser fullscreen is unavailable, touch mode uses an expanded page view.

## Play on Windows

1. Download **HaunterInTheDark-Windows.zip** using the link above.
2. Right-click the ZIP and choose **Extract All**.
3. Open the extracted folder and run **HaunterInTheDark.exe**. Keep it beside its `HaunterInTheDark_Data` folder, `UnityPlayer.dll`, and the other included files.
4. Press **Enter** to begin. Headphones help locate sounds.

The Windows 64-bit ZIP contains the playable build. Use **Code → Download ZIP** to get the Unity project for editing.

## Controls and objective

| Action | Browser keyboard/mouse | Windows |
|---|---|---|
| Move / look | WASD / mouse | WASD / mouse |
| Tap your cane | Space or right mouse | Space or right mouse |
| Feel a nearby surface in Classic or Ultra Hard | G | G |
| Crouch and move quietly | Hold either Shift key or C | Hold Left Ctrl or C |
| Sprint with louder footsteps | Hold R | Hold Left Shift |
| Pick up an object / use the exit | E | E |
| Charge and throw the held object | Hold and release left mouse | Hold and release left mouse |
| Drop the held object | Q | Q |
| Pause and release the cursor | Esc | Esc |
| Resume | Enter or click Resume | Esc or click Resume |
| Retry after being caught | R | R |
| Replay the overhead scan in the maze | M | M |
| Skip the guided opening | T, or the pause-menu button | T, or the pause-menu button |

In the browser, **Shift + W** moves forward quietly and **R + W** sprints. Close the browser tab to leave the web game, or use **Alt + F4** for the Windows player.

### Touch controls

| Action | Touch input |
|---|---|
| Move | Drag the left stick |
| Look | Drag an empty part of the game view |
| Tap your cane | Tap **Tap cane** |
| Feel a nearby surface in Classic or Ultra Hard | Tap **Feel** |
| Pick up an object / use the exit | Tap **Pick up** / **Exit** when available |
| Charge and throw | Press and hold **Hold to throw**, then release |
| Drop the held object | Tap **Drop** |
| Crouch and move quietly | Tap **Crouch** to toggle it on or off |
| Sprint | Hold **Hold to run** while moving |
| Pause / resume | Tap **Pause**, then **Resume** |
| Replay the maze scan | Tap **Maze scan** |
| Skip the guided opening | Use **Skip tutorial** on the title screen, or **Pause → Skip tutorial & resume** |

Movement, looking and action buttons support simultaneous touches. Use **Tab** to focus an on-screen button, then **Enter** or **Space** to activate it. Touch crouch stays on through pause and resume. In the browser's expanded page view, **Escape** pauses the game while it stays expanded.

Hold the throw control to fill the ring around the crosshair and draw the object back, then release. Tap the cane while charging to reveal nearby surfaces. You can pick up small, visible props when your aim is slightly off center. Use **Drop** to put a prop down at your feet.

### Guided opening

Each new Archive run teaches the controls inside the encounter. Tap the cane, watch the creature's paw echoes by the exit, then take two steps. When it charges, time freezes and the camera finds a nearby object. Press **E** or **Pick up** to grab it, then follow the camera to aim a distraction. **Hold and release left mouse**, or the **Throw** button, to throw. The impact draws the creature away for its usual five-second inspection. Hold the crouch key, or toggle **Crouch** on in touch mode, and move quietly as it returns to guard the exit.

The pickup and throw instructions lock movement and looking and wait as long as you need. Pausing preserves the current step. Press **T** or choose **Skip tutorial & resume** in the pause menu. The title screen also offers **Play without tutorial** on desktop or **Skip tutorial** in touch mode. Retrying the Archive starts the lesson again.

Follow the exit arrow and crouch to reduce footstep noise. In Classic and Ultra Hard, the creature can outrun your sprint. An impact within its hearing range can divert it. The five-second inspection starts when the creature reaches the impact area. Use that time to pass at a safe distance, and use cover to break sight in the sighted modes.

## Unity project

1. Clone this repository, or use **Code → Download ZIP** and extract it for the current project, including browser support. Each release's Unity project archive contains the source used for its Windows download.
2. Install **Unity 2023.1.14f1** through Unity Hub, with **Windows Build Support** available if you want to make a Windows player.
3. In Unity Hub, choose **Add → Add project from disk** and select the folder containing `Assets`, `Packages`, and `ProjectSettings`.
4. Open the project with Unity 2023.1.14f1 and let the first import finish. Open `Assets/Haunter/Scenes/HaunterInTheDark.unity`, then press **Play**.

The project uses the **built-in render pipeline**. No Asset Store downloads, paid assets, imported audio, input-system package, or third-party dependencies are needed. Unity 2023.1.14f1 is the version used for the release; other editor versions have not been verified.

The saved scene is editable: move furniture, place props, adjust the creature and inspect the components. `Haunter → Rebuild prototype scene` regenerates the original authored room and replaces scene edits. `Haunter → Build Windows prototype` creates the Windows player.

### How the sight effect works

1. `NoiseSystem.Emit` publishes a hearing event and starts a spatial sound and a world-space wave.
2. `EchoSurface.shader` computes the wave arrival time at each surface fragment. Its temporary render target stores reveal masks, persistent-object masks and floor rings.
3. `OutlineComposite.shader` detects depth and normal discontinuities, then gates those white edges with the reveal mask. Faces stay black. Several waves can overlap; there is a short fading trail behind each wave.
4. Held objects and the cane use `_AlwaysVisible` so their outlines remain readable between echoes. Other surfaces return to black.

The synthetic audio, procedural room and creature are original placeholders. The Unity build tools generate the sound effects as WAV assets. If Web Audio is unavailable, the echo visuals and tutorial still work. This is a fictional horror mechanic, not a simulation of blindness. The reference informs the visual language; no Avatar assets are used.

### Tuning

- **Game services → NoiseSystem:** `WaveSpeed` and `Afterglow` change propagation and fade. Up to 32 active waves; oldest waves are replaced when full.
- **Player → PlayerController:** movement speeds, mouse sensitivity, pickup reach, cane cooldown.
- **First person camera → EchoRenderer:** line width and brightness.
- **The listener → ListenerCreature:** chase/return speeds, paw interval, source-specific hearing, object listening time and guard offset. Footstep range is `clamp(loudness² × 80, 2, 28)` metres; cane range is `min(loudness × 14, 16)`; impact range is `min(loudness × 6, 8)`. Player steps grant 18–28 pawsteps and cane taps 12–20. Object investigations follow the full reachable path, then linger for `objectListenSeconds` (5 by default). The guard anchor is 2.2 m in front of the exit.
- **PrototypeWorld.cs:** room layout and prop positions. Navigation is rebuilt at runtime around static colliders; loose props are physical but do not carve the navigation mesh.

The screen-space echo outlines obey camera occlusion. Large furniture is handled by navigation, and the creature can push small loose objects.

`Haunter → Apply distraction balance and build` applies the version 0.3 creature tuning/spawn to the saved scene without rebuilding the room. Ordinary builds preserve Inspector tuning.

## Build and verify

In the editor, choose **Haunter → Build Windows prototype**. The output is `Builds/Windows/HaunterInTheDark.exe`; double-click it or use `Play.cmd` after the build completes. To share your build, zip the **entire** `Builds/Windows` folder so the EXE stays with its data and Unity DLLs.

Alternatively, close the project in Unity and run this from the project folder in PowerShell:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
```

The script finds Unity 2023.1.14f1 in the standard Unity Hub location or the standalone installation location. For a different location, specify the editor executable:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1 -UnityPath "D:\Unity\2023.1.14f1\Editor\Unity.exe"
```

`-ExecutionPolicy Bypass` applies only to that PowerShell process; it does not change your saved execution policy. Build output is logged to `Logs/build.log`.

For a browser build, install the matching **WebGL Build Support** module, then choose **Haunter → Build browser prototype** or run:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1 -Target WebGL
```

Output goes to `Builds/WebGL`. Serve that folder over HTTP rather than opening `index.html` directly. See [browser build and hosting instructions](docs/WEBGL.md).

Run `Test.ps1` to execute the opt-in smoke test in a visible Windows player window (a hidden player returns black screen captures). It writes `Builds/Windows/Evidence/smoke-report.json` and eight screenshots, including darkness, the cane wave, held prop near a wall, creature, and both ending screens. It checks rendering, physics impacts, sound-driven AI, reachability and state transitions. Automated input is isolated from the keyboard. It has a real-time timeout and exits with a nonzero code on failure. The normal game does not run these checks.

The [release verification log](docs/VERIFICATION.md) includes the latest test results and the earlier prototype checks.

For the guided opening, run `Test-Tutorial.ps1` after building Windows. It checks the real action sequence, frozen camera and physics, pause/resume, all skip stages, death/retry, and backward/sideways starts. The hidden player writes `Builds/Windows/TutorialEvidence/tutorial-report.json`; its screenshots may be black because the window is hidden. For rendered browser checks, serve `Builds/WebGL`, open `/?tutorialSmoke=1`, and click **Play in browser**. The opt-in test displays its JSON result below the game. `/?smoke=1` runs the existing gameplay/rendering regression suite. Normal play does not run either suite.

Rendering references: [Unity camera depth textures](https://docs.unity3d.com/2023.1/Documentation/Manual/SL-CameraDepthTexture.html) and [OnRenderImage](https://docs.unity3d.com/2023.1/Documentation/ScriptReference/MonoBehaviour.OnRenderImage.html).
