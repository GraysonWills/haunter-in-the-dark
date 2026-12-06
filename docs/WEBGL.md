# Browser build and hosting

Play at **https://graysonwills.github.io/haunter-in-the-dark/** using a desktop keyboard/mouse or the browser's touch controls. The browser and Windows builds include all six levels and use the same gameplay code.

## Build

1. Install Unity **2023.1.14f1** with **WebGL Build Support** using Unity Hub.
2. Open the project and choose **Haunter → Build browser prototype**. Alternatively, close the editor and run `powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1 -Target WebGL` from the project folder. Use `-UnityPath` if the editor is installed outside its standard location.
3. The complete site is written to `Builds/WebGL`. Build logs are in `Logs/build-webgl.log`.

To preview locally with Python installed:

```powershell
python -m http.server 8000 --directory Builds/WebGL
```

Then open http://localhost:8000/ . Opening the HTML through a `file://` URL will not work.

## Hosting

Upload the **entire contents** of `Builds/WebGL` to a static web host, preserving the paths and filenames. The included `.nojekyll` file makes the output suitable for GitHub Pages. The Unity build uses compressed files with JavaScript decompression fallback, so custom compression headers are not required. The build is single threaded and does not require cross-origin isolation headers.

The live GitHub Pages site publishes from the root of `codex/pages`. Keep Unity source on the default branch and deploy the generated browser files to the Pages branch. Ship the HTML, loader, touch adapter, and the hash-named Unity files it references together. After the Pages workflow succeeds, check the deployed version, source commit, and asset hashes in [build-info.json](https://graysonwills.github.io/haunter-in-the-dark/build-info.json), then open the public play link and start a level.

## Browser controls

Select **Play in browser** to load the game, then use the game's start button or **Enter**. On desktop, click the canvas to capture the mouse. If mouse capture is unavailable, turn on **Touch controls**, drag the game view to look, and use WASD to move. **Escape** opens the pause menu. Audio starts after interaction with the page. The page also has a **Fullscreen** button.

The title screen lets you start any level or continue from the farthest entrance you reached. The browser saves a checkpoint for each game mode in the current site and profile. Retry restarts the current level. In the maze, press **M** or tap **Maze scan** to view the overhead echo again.

Use WASD to move. Hold **either Shift key or C** to crouch, and hold **R** to sprint. **Shift + W** moves forward quietly. **R + W** runs forward. These browser bindings avoid the Ctrl + W tab-closing shortcut. Crouching takes priority if both crouch and sprint are held. Press R after being caught to retry the current level. The Windows player retains Ctrl/C for crouching and Shift for sprinting.

Hold left mouse while carrying an object to charge it. The ring around the crosshair fills and the object draws back. The aim arc shows the intended flight through areas you can't see. In Daredevil, it ends at the impact point if a visible wall blocks the throw. Press **Space** or right mouse while charging to reveal nearby obstacles with the cane.

### Touch controls on phones and tablets

Touch mode activates automatically on compatible touch devices. Use the **Touch controls** toggle before beginning or while paused to change input modes. Append `?touch=1` to force touch mode, or `?touch=0` to choose keyboard/mouse controls.

- Drag the **left stick** to move; drag an empty area of the view to look.
- Use **Tap cane** to send an echo. Use **Pick up** or **Exit** when available. Use **Feel** while close to a surface in Classic or Ultra Hard.
- Press and hold **Hold to throw** to charge, then release. A second finger can use **Tap cane** while you charge. Use **Drop** to put the held object at your feet.
- Tap **Crouch** to toggle quiet movement. This setting stays on when you pause and resume. Use **Hold to run** while moving to sprint.
- Tap **Pause** to open the menu for **Resume**, **Restart level**, and **Level select**. While the archive tutorial is active, **Skip tutorial & resume** is also available. The title screen's **Skip tutorial** starts in the archive with the guided opening skipped.

Multiple touches can move, look and use actions together. The tutorial prompts adapt to touch input and limit controls to the current lesson, including pickup and throwing while game time is frozen. Touch mode does not request mouse capture or pause because mouse capture is unavailable. Leaving the browser window or hiding the page still pauses the game and clears held controls. Pointer cancellation clears movement and cancels a charged throw rather than throwing accidentally.

Use **Tab** to focus an on-screen button and **Enter** or **Space** to activate it. **Escape** opens the game’s pause menu inside the expanded page view.

The game requires **WebGL 2 and WebAssembly**. Use a current browser. On iPhone and iPad, landscape gives the touch controls more room. The fullscreen control keeps the touch overlay with the game and uses an expanded page view when browser fullscreen is unavailable. The renderer uses a lower pixel ratio in touch mode to reduce the load on mobile graphics hardware.

See [v0.9.1 verification](VERIFICATION.md#v091) for desktop browser coverage and the iPad WebKit emulation results.

Audio uses browser playback of the packaged Unity sound effects. If the browser cannot initialize Web Audio, use the visible echoes to play. The tutorial and creature still respond to sound events.

## Diagnostics

Append `?debug=1` to expose read-only game state at `window.haunterState` and `window.render_game_to_text()`, including touch mode, the tutorial stage and freeze state. The same snapshot is shown below the game for inspection. Use `?debug=1&touch=1` for a normal interactive touch-mode check.

Append `?smoke=1` for the Archive gameplay and rendering checks, `?tutorialSmoke=1` for the guided opening, or `?expansionSmoke=1` for the campaign checks. Select **Play in browser** to start the suite. Its report appears below the game, in the browser console, and in `window.haunterSmokeReport`. Use a separate normal play session to check pointer capture, touch controls, and pause and resume.
