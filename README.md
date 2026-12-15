# Skylanes

A retro sci-fi arcade space racing and jumping game inspired by the classic **Skyroads** (1993). Built as a production-ready, fully self-contained Unity project with custom-generated sprites, full jump & road physics, procedural audio synthesis, and an interactive playable browser preview.

---

## 🚀 Quick Start in Unity

1. Open **Unity Hub**.
2. Click **Add** -> **Add project from disk**.
3. Select the cloned `skylanes` project folder.
4. Open with any modern Unity Editor version (**Unity 2021 LTS, 2022 LTS, 2023, or Unity 6**).
5. In the Project window, navigate to [Assets/Scenes/MainGame.unity](Assets/Scenes/MainGame.unity) and double-click to open.
6. Press the **Play** button at the top of the Unity Editor!

> [!NOTE]
> The project includes [GameBootstrap.cs](Assets/Scripts/GameBootstrap.cs). Even if an empty scene is created, the game will automatically instantiate and link the Spaceship, Camera, Road Track, Starfield, Audio Synthesizer, and HUD at runtime.

---

## 🕹️ Controls

| Action | Primary Key | Secondary Key | Description |
| :--- | :--- | :--- | :--- |
| **Steer Left** | `A` | `Left Arrow` | Steers spaceship left with visual roll & banking sprite |
| **Steer Right** | `D` | `Right Arrow` | Steers spaceship right with visual roll & banking sprite |
| **Accelerate** | `W` | `Up Arrow` | Increases forward speed up to 36+ m/s |
| **Brake / Decelerate** | `S` | `Down Arrow` | Slows forward speed down to 10 m/s |
| **Jump** | `Spacebar` | - | Leaps into the air to clear gaps and obstacles |
| **Restart Game** | `R` | - | Instantly respawns at the beginning of the road |

---

## 🎮 Gameplay & Victory Condition

- **Clear the Road to Win**:
  The game ends in victory when the spaceship successfully navigates the segmented space track and crosses the **Finish Line** platform through the **Finish Gate Arch**!
  Crossing the finish line triggers:
  1. Transition to the `Cleared` state.
  2. Spaceship cruises forward into hyperspace.
  3. Celebratory victory fanfare arpeggio.
  4. Victory Modal displaying your **Clear Time**, **Top Speed**, and **Best Record Time**.

- **Fail Conditions**:
  - **Cosmic Abyss**: If the spaceship steers off the floating road or fails to jump over a gap, it plunges into space ($Y < -4.0\text{m}$), triggering an explosion and defeat screen.
  - **Barricade Crash**: Hitting a red energy obstacle cube directly crashes the craft.

---

## 🎨 Generated Sprites Catalogue

All sprites are custom generated and located in [Assets/Sprites/](Assets/Sprites):

| Sprite File | Dimensions | Description |
| :--- | :--- | :--- |
| `spaceship.png` | 128x128 | Sleek sci-fi wedge fighter viewed from behind with cockpit canopy, delta wings, and dual engines |
| `spaceship_left.png` | 128x128 | Banking left sprite showing roll angle and tilted stabilizers |
| `spaceship_right.png` | 128x128 | Banking right sprite showing roll angle and tilted stabilizers |
| `thruster_flame.png` | 64x96 | Twin plasma rocket exhaust plumes with dynamic acceleration scaling |
| `road_tile.png` | 128x128 | Cybernetic slate road platform with neon cyan grid and bevel borders |
| `road_tile_dark.png` | 128x128 | Obsidian dark space road segment with subtle violet highlights |
| `road_tile_boost.png` | 128x128 | High-speed boost pad featuring luminous forward chevrons (`>>>`) |
| `road_tile_hazard.png` | 128x128 | Caution road segment with high-contrast diagonal hazard stripes |
| `road_tile_finish.png` | 128x128 | Checkered neon victory road platform with holographic glow |
| `obstacle.png` | 128x128 | Crimson energy barricade block with warning triangle symbol |
| `finish_arch.png` | 256x256 | Towering futuristic victory gateway arch with overhead energy emitter |
| `space_nebula.png` | 512x512 | Deep space nebula backdrop with cosmic dust clusters and glowing moon |
| `ship_shadow.png` | 64x64 | Soft drop shadow cast onto the road surface for height reference |
| `star_particle.png` | 32x32 | Sparkling particle flare for jump trails and starfield |
| `ui_speedometer.png` | 256x64 | Angular sci-fi speedometer gauge housing |

---

## 🏗️ Architecture & Scripts

- [ShipController.cs](Assets/Scripts/ShipController.cs):
  Full 3D movement handling lateral steering with inertia, banking sprites and tilt, throttle/braking, jumping physics with gravity, ground raycasting, boost triggers, and drop shadow positioning.
- [RoadBuilder.cs](Assets/Scripts/RoadBuilder.cs):
  Constructs the modular segmented 3D track floating in deep space. Places straight sections, jump gaps, lane branches, obstacle courses, boost pads, and the final victory gateway arch.
- [RoadSegment.cs](Assets/Scripts/RoadSegment.cs):
  Handles tile identification and collision/trigger logic for `Normal`, `Dark`, `Boost`, `Hazard`, `Obstacle`, and `Finish` tiles.
- [CameraController.cs](Assets/Scripts/CameraController.cs):
  Third-person chase camera with dynamic FOV speed zoom, camera shake on crashes and boosts, and cinematic victory tracking.
- [GameManager.cs](Assets/Scripts/GameManager.cs):
  State machine (`Ready`, `Playing`, `Cleared`, `Crashed`), timer, progress calculation, top speed tracker, and `PlayerPrefs` high score saving.
- [UIManager.cs](Assets/Scripts/UIManager.cs):
  High-performance in-engine HUD displaying digital speed in km/h, road clearance percentage bar, airborne/grounded flight status, and responsive modal victory/crash overlays.
- [ProceduralAudio.cs](Assets/Scripts/ProceduralAudio.cs):
  Pure C# procedural audio synthesizer using `OnAudioFilterRead`. Synthesizes dynamic pitch-modulated engine hum, jump sweeps, boost arpeggios, crash explosion noise, and 8-bit victory fanfares without requiring any WAV/MP3 files.
- [StarfieldEffect.cs](Assets/Scripts/StarfieldEffect.cs):
  Infinite deep-space starfield wrapping around the ship to create high-speed space velocity sensations.
- [GameBootstrap.cs](Assets/Scripts/GameBootstrap.cs):
  Scene bootstrapper ensuring all required GameObjects and lighting are ready.

---

## 🌐 Instant Playable Browser Preview

You can play and test the exact same Skylanes mechanics directly in your browser without waiting for Unity to load:

- Open [PlayablePreview/index.html](PlayablePreview/index.html) in Chrome, Edge, or Firefox.
- Features real-time 3D perspective projection, spaceship banking, jumping over gaps, boost pads, obstacles, road clearance condition, and Web Audio API synthesis!
