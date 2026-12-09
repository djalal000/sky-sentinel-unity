# Sky Sentinel (Unity)

Aerial gunship support game for Android, converted from the HTML5 version.
You are the gunship crew: fly real attack runs over a village and keep the medic and the squad alive through 3 waves.

## What's in stage 1
- Procedural map built in code: ground, roads, the compound (sandbags, watchtower, medic shelter), colorful village houses,
  hangar, water tower, fuel depot, trees and rocks. The whole static map is merged into a few meshes (very few draw calls).
- Gunship flight: **attack runs** (pass beside the target, run out, bank around, come back) or **pylon orbit**, with camera bank and turbulence.
- Weapons: **25MM** chaingun, **40MM** Bofors cannon, **Hellfire** missiles (3, recharging).
- Zoom (1x / 2x / 4x), **thermal white-hot** view, stabilized sensor crosshair.
- Soldiers with articulated rigs (run, crouch, aim, recoil, fall), enemy RPG gunners, squad and medic AI, blood, craters,
  fire, smoke, explosive barrels, friendly-fire warnings.
- Synthesized sound effects and music (no audio files).
- Waves, score, stars, mission complete / mission failed.

## Controls
- **Phone:** drag anywhere to aim, hold **FIRE**; tap weapon / ZOOM / THERMAL / FLIGHT buttons.
- **PC:** mouse aims, hold left button to fire; `1` `2` `3` weapons, `Z` zoom, `T` thermal, `B` flight mode, `R` reload, `Esc` pause.

## Build an Android APK with Unity Cloud (Build Automation)
1. Unity Cloud dashboard -> project -> **Build Automation** -> connect this GitHub repo (branch `main`).
2. Add an **Android** target. Unity version: the latest **Unity 6 (6000.0.x)**.
3. Start a build and download the APK.

## Open locally
Open the folder with Unity Hub (Unity 6, Android module). Press Play in `Assets/Scenes/Main.unity`.
Everything is created by code at startup (`Assets/Scripts/Boot.cs`), so the scene is empty on purpose.
