# Rain Runner: Keep the Musi Flowing

A top-down 2D runner built in **Unity `6000.0.85f2` (2D URP)** for **Game Jam Hyderabad 2026** (*Theme: SMALL BEGINNINGS*).

Guide a single raindrop from the Ananthagiri Hills into the Musi River, manage **Flow** across a continuous three-lane channel, and pass under the Hyderabad bridge before the river runs dry.

- **Main Game Design Document:** [Docs/RainRunner-GDD.md](Docs/RainRunner-GDD.md)
- **Jam Submission Brief:** [Assets/Documents/SUBMISSION.md](Assets/Documents/SUBMISSION.md)
- **Core Design Principles:** [Assets/Documents/corePrincipals](Assets/Documents/corePrincipals)

---

## Current Build (What's Playable Today)

- **Primary Scene (`Build Index 0`):** `Assets/Scenes/RainRunnerMain.unity`
  - **Title Screen & Skippable Combined Intro:** Responsive portrait/landscape `TitleBackdrop` (`ResponsiveBackdrop`), `UI_Title_Logo`, `PLAY` button, synced Mute icon, and `Assets/Videos/combined_video.mp4` (`RainRunnerIntroPlayer`, native `720×1280` `FitInParent`) paired with `intro_narration.mp3`. Holds on the final video frame until narration completes (or skips both instantly on `SKIP >>` / `Space`/`Enter`/`Esc`), then enters the 3-lane river (`startingFlow = 55`).
  - **Continuous 6-Zone Downhill River (`320` units, `y = 0` to `-320`):** Gravity-driven `-Y` movement (`7.0` u/s) with portrait-aware camera framing (`RainRunnerCamera`), `-3.5` look-ahead, `A`/`D`/Arrow/Touch-Swipe lane switching, zone-specific bank edges (`Zone_BankEdges_Sheet.png`) & side scenery (`Zone_Banks_Sheet.png`), and **Indian seasons** (`SeasonAtmosphereController`: Monsoon rain streaks, Autumn leaves, Winter mist, Summer dry-heat dust, Spring blossom petals).
  - **Full 3-Lane Flow Growth & Single-Lane Collision:** As Flow rises toward `100`, `FullChannelFlowTrail` widens across **all 3 lanes** (`0.8` → `6.5` units), while `Player`'s `BoxCollider2D` stays single-lane (`0.85 × 0.85`) so only the obstacle or powerup under your water-directing sprite triggers.
  - **Choice Row (`y = -80`) & All 9 Hazard Sprites (`RiverPickup`):** Immediate Water (`+28`), Bank Inlet (`45` stored, releasing `5` right-lane trickle droplets in the Summer Dry Stretch), plus all 9 hazards (`Hazard_LogDebris`, `Hazard_Boulder`, `Hazard_SiltBar`, `Hazard_ErodedBank`, `Hazard_FarmRunoff`, `Hazard_SewageDrain`, `Hazard_MunicipalWaste`, `Hazard_IndustrialToxic`, `Hazard_LandEncroachment`).
  - **Ocean Finish & Epilogue:** Crossing the Hyderabad bridge (`y = -225`) continues downstream past the Krishna confluence to the **Bay of Bengal** (`y = -320`, `Flow > 0`) with an evaporation-to-cloud epilogue (`EpilogueController` + responsive `EpilogueSeaBackdrop`), or shows `DriedUpMarker` + instant `Retry` at `0` Flow.
  - **Audio, Narration, Safe-Area HUD & VFX:** Looping procedural pentatonic background music (plays on Menu, Gameplay, and ducked on Pause), rain ambience, SFX, and 5 `edge-tts` narration `.mp3` clips (`Assets/Audio/`), all controlled by synced Mute/Unmute speaker icons on Menu, HUD, and Pause (`RainRunnerAudio`). Top HUD uses `SafeAreaFitter` with a 2-row layout for notched phones. URP 2D Bloom (`RainRunnerVolumeProfile.asset`).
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
- `Assets/Videos/` — `combined_video.mp4` (and earlier `rainfall_intro.mp4`)
- `Assets/Audio/` — Generated narration clips (`intro_narration.mp3`, `dry_stretch_tip.mp3`, `bridge_crossed.mp3`, `outro_narration.mp3`, `retry_encouragement.mp3`)
- `Assets/py tools/` — `generate_tts.py` (`edge-tts` narration generator)
- `Assets/Settings/` — `RainRunnerConfig.asset`, `RainRunnerVolumeProfile.asset`, URP 2D settings
- `Docs/` — `RainRunner-GDD.md`
