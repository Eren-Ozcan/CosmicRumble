# CosmicRumble

**CosmicRumble** is a 2D turn-based shooter built with Unity. Multiple characters battle on small planets where gravity comes from local `GravitySource` objects, taking turns to jump, use weapons and activate special skills.

![A planet with bites blown out of it and two fighters on its surface](docs/readme/planet.jpg)

| | |
|---|---|
| ![A deep crater after a bomb](docs/readme/crater.jpg) | ![A map with two planets](docs/readme/twin-worlds.jpg) |

The project is in release preparation (Android first, not in any store yet): the core game, online multiplayer (Unity NGO), economy (currency, chests, costumes), achievements, quests, trophies/leaderboard, cloud save, localization (7 languages), and the full menu UI are all implemented. See `TODO.md` for the detailed release roadmap.

## Gameplay Overview

- Characters are switched with **Tab** using the `TurnManager`.
- A turn timer (15 seconds by default) limits how long each character can act.
- Jump with **W** or **Space** when near a gravity source. Super jumps are limited and triggered via ability keys.
- Skills/weapons are bound to the number keys (on a phone, to the bar at the bottom of the screen) and usually require pressing **Enter** to confirm before firing or activating:
  - **1** Pistol
  - **2** Shotgun
  - **3** RPG
  - **4** Grenade
  - **5** Super Jump
  - **6** Shield
  - **7** Teleport
  - **8** Bat Hammer
  - **9** Black Hole
  - **0** Bomb
- Aim by dragging the mouse from the character to set power and direction.

The build contains two scenes: **`Assets/Scenes/MenuScene.unity`** (menus, shop, profile) and **`Assets/Scenes/SampleScene.unity`** (the match).

## Requirements

- **Unity Editor:** version `6000.1.17f1` as specified in `ProjectSettings/ProjectVersion.txt`.
- **Unity packages** (from `Packages/manifest.json`):
  - `com.unity.render-pipelines.universal` (`17.1.0`)
  - `com.unity.inputsystem` (`1.14.0`)
  - `com.unity.feature.2d` (`2.0.1`)
  - `com.unity.netcode.gameobjects` (`2.13.0`)
  - `com.unity.services.multiplayer` (`2.2.4`)
  - `com.unity.visualscripting` (`1.9.7`)
  - `com.unity.timeline` (`1.8.7`)
  - plus other standard Unity modules.

## Opening the Project

1. Launch Unity Hub and choose **Open**.
2. Select this repository folder. Ensure the editor version matches `6000.1.17f1` or later.
3. After opening, load `Assets/Scenes/MenuScene.unity`, or `SampleScene.unity` to go straight to a match.
4. Press **Play** to test in the editor.

## Building

1. Go to **File ▸ Build Settings…**
2. Confirm that `MenuScene` and `SampleScene` are in the **Scenes In Build** list.
3. Choose your target platform and click **Build**.

