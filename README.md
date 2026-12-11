# Rain Runner: Keep the Musi Flowing

A top-down 2D runner built in **Unity `6000.0.85f2` (2D URP)** for **Game Jam Hyderabad 2026** (*Theme: SMALL BEGINNINGS*).

Guide a single raindrop from the Ananthagiri Hills into the Musi River, manage **Flow** across a continuous three-lane channel, and pass under the Hyderabad bridge before the river runs dry.

- **Main Game Design Document:** [Docs/RainRunner-GDD.md](Docs/RainRunner-GDD.md)
- **Jam Submission Brief:** [Assets/Documents/SUBMISSION.md](Assets/Documents/SUBMISSION.md)
- **Core Design Principles:** [Assets/Documents/corePrincipals](Assets/Documents/corePrincipals)

---

## Current Build (What's Playable Today)

- **Primary Scene (`Build Index 0`):** `Assets/Scenes/RainRunnerMain.unity`
  - **Title Screen & Skippable Combined Intro Video:** `UI_Menu_Backdrop`, `UI_Title_Logo`, `PLAY` button, and `Assets/Videos/combined_video.mp4` (`RainRunnerIntroPlayer`, aspect-filled for landscape and portrait), showing the raindrop's journey from clouds → leaf → soil pores → groundwater → stream before dropping directly into the 3-lane river (`startingFlow = 55`). *(Playable `LeafSteer` and `SoilCutawayController` remain in code for future expansion.)*
  - **Continuous 6-Zone Downhill River (`320` units, `y = 0` to `-320`):** Gravity-driven `-Y` movement (`7.0` u/s) with camera look-ahead (`-3.5`), falling rain particles, `A`/`D`/Arrow/Touch-Swipe lane switching, Flow-scaled `TrailRenderer`, and changing bank terrain/props/banners across **Forest → Villages → Towns → Hyderabad City & Dry Stretch (`-165` to `-215`) → Bridge (`-225`) → Downstream Villages & Eastern Ghats (`-225` to `-280`) → Bay of Bengal (`-320`)**.
  - **Choice Row (`y = -80`) & Zone Hazards (`RiverPickup`):** Immediate Water (`+28`), Bank Inlet (`45` stored, flanked by `Prop_RestoredBank_Roots`, releasing `5` right-lane trickle droplets in the Dry Stretch), plus `Hazard_LogDebris`, `Hazard_FarmRunoff`, `Hazard_ErodedBank`, `Hazard_Boulder`, `Hazard_SewageDrain`, `Hazard_MunicipalWaste`, `Hazard_SiltBar`, `Hazard_IndustrialToxic`, and `Hazard_LandEncroachment`.
  - **Ocean Finish & Epilogue:** Crossing the Hyderabad bridge continues downstream past the Krishna confluence to the **Bay of Bengal** (`y = -320`, `Flow > 0`) with an evaporation-to-cloud epilogue (`EpilogueController` + responsive `EpilogueSeaBackdrop`), or shows `DriedUpMarker` + instant `Retry` at `0` Flow.
  - **Audio, VFX & HUD:** Procedural rain ambience + SFX with HUD mute toggle (`RainRunnerAudio`), Pause (`Esc` / `||`), splash & dry-ring animations (`SpriteFrameAnimator`), and URP 2D Bloom (`RainRunnerVolumeProfile.asset`).
- **Fallback Greybox Scene (`Build Index 1`):** `Assets/Scenes/RainRunnerGreybox.unity`

---

## How to Run in Unity

1. Open the project in **Unity `6000.0.85f2`** (or newer `6000.0.x` patch).
2. Open **`Assets/Scenes/RainRunnerMain.unity`**.
3. Press **Play** in the Editor (16:9 `1280×720` recommended).

### Controls
- **Skip Intro Video:** `Space`, `Enter`, `Esc`, tap/click `SKIP >>`
- **Switch River Lanes:** `A` / `D`, `Left` / `Right` Arrow keys, or horizontal touch **Swipe**
- **Pause / Resume:** `Esc` or tap/click the top-right `||` button
- **Mute / Unmute Audio:** Tap/click the top-right speaker icon
- **Retry / Play Again / Home:** Tap/click the on-screen buttons

*(Mobile-first landscape touch drag for the upcoming underground soil/aquifer chapters is planned for the next milestone; see [Docs/RainRunner-GDD.md](Docs/RainRunner-GDD.md).)*

---

## Project Structure

- `Assets/Scenes/` — `RainRunnerMain.unity`, `RainRunnerGreybox.unity`, `SampleScene.unity`
- `Assets/Scripts/RainRunner/` — Gameplay, camera, audio, intro video, animation, and config scripts
- `Assets/Editor/` — Editor scene builders (`BuildRainRunnerScene.cs`, `BuildRainRunnerMainScene.cs`, `BuildRainRunnerArtScene.cs`)
- `Assets/Sprites/` & `Assets/Art/Atlas/` — Sliced 2D sprite sheets and `RainRunnerAtlas.spriteatlas`
- `Assets/Videos/` — `rainfall_intro.mp4`
- `Assets/Settings/` — `RainRunnerConfig.asset`, `RainRunnerVolumeProfile.asset`, URP 2D settings
- `Docs/` — `RainRunner-GDD.md`
