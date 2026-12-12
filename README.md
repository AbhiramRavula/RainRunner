# Rain Runner: Keep the Musi Flowing

**Play Now (Web):** https://play.unity.com/en/games/2433979a-7edf-4a8c-b203-c9a3d60533c5/rainrunner

A top-down 2D runner built in **Unity `6000.0.85f2` (2D URP)** for **Game Jam Hyderabad 2026** (*Theme: SMALL BEGINNINGS*).

Guide a single raindrop from the Ananthagiri Hills into the Musi River, manage **Flow** across a continuous three-lane channel, and pass under the Hyderabad bridge before the river runs dry.

- **Main Game Design Document:** [Docs/RainRunner-GDD.md](Docs/RainRunner-GDD.md)
- **Jam Submission Brief:** [Assets/Documents/SUBMISSION.md](Assets/Documents/SUBMISSION.md)
- **Core Design Principles:** [Assets/Documents/corePrincipals](Assets/Documents/corePrincipals)

---

## Gameplay Showcase


https://github.com/user-attachments/assets/09d8045a-58ae-44e6-b25d-25d2c346fe1a



### Gameplay Demo Video
<video src="Assets/Documents/media_gamplay/demo_video.mp4" controls width="720"></video>

- Direct link: [Watch Gameplay Demo Video (demo_video.mp4)](Assets/Documents/media_gamplay/demo_video.mp4)

### Screenshots

| Title Screen (Mobile Portrait) | Phone Gameplay (Forest · Monsoon) | Desktop / Landscape Gameplay |
| :---: | :---: | :---: |
| <img src="Assets/Documents/media_gamplay/menu_screeen.png" alt="Rain Runner Title Screen" width="220" /> | <img src="Assets/Documents/media_gamplay/phone_gameplay.png" alt="Rain Runner Mobile Portrait Gameplay" width="220" /> | <img src="Assets/Documents/media_gamplay/webwindowsGameplay.png" alt="Rain Runner Villages Autumn Gameplay" width="440" /> |
| *Title screen with tagline, animated logo, and Play button.* | *Zoomed 3-lane mobile view with wave crest, safe-area HUD, and milestone pills.* | *Landscape view showing `+FLOW` pickup, farm runoff hazard, and milestone bar.* |

---

## About the Game & How It Plays

**Rain Runner** is a top-down 2D river-conservation runner inspired by Hyderabad's **Musi River** and the Game Jam theme **SMALL BEGINNINGS** (*"Something small sets something bigger in motion"*).

1. **Start With One Drop:** After a short opening cutscene (`combined_video.mp4`) showing rain soaking into healthy living soil, you guide the emerging current downhill across a continuous **3-lane river**.
2. **Keep the River Alive (`RIVER WATER > 0%`):** Collect water clusters (`+FLOW`) to swell the river across all three lanes, and dodge debris, eroded banks, farm runoff, sewage, municipal waste, industrial toxins, and land encroachment (`!`). If `RIVER WATER` drops low, the river visibly dries out to cracked earth underneath you.
3. **Save Water for the Dry Season:** At the **Villages Choice Row**, choose between taking **immediate water** on the left or diverting rain into a **restored vegetated riverbank (`SAVE`)** on the right. Whatever you bank returns as a life-saving **collectible trickle** during Hyderabad's parched **Summer Dry Stretch**.
4. **Forest to Sea:** Survive through **6 seasonal zones** (*Forest · Monsoon → Villages · Autumn → Towns · Winter → Hyderabad City · Summer Dry Stretch & Bridge → Eastern Ghats · Spring → Bay of Bengal Coast*) and reach the **Bay of Bengal** with Flow remaining to complete the water cycle.

---

## Current Build (What's Playable Today)

- **Primary Scene (`Build Index 0`):** `Assets/Scenes/RainRunnerMain.unity`
  - **Title Screen & Skippable Combined Intro:** Responsive portrait/landscape `TitleBackdrop` (`ResponsiveBackdrop`), floating `UI_Title_Logo`, clear 1-line tagline (`TitleTaglineBg`), pulsing `PLAY` button, synced Mute icon, and `Assets/Videos/combined_video.mp4` (`RainRunnerIntroPlayer`, native `720×1280` `FitInParent`, white-box flash suppressed until frame 0 decodes) paired with `intro_narration.mp3` (`9.864s`). Holds cleanly until narration completes (or skips both instantly on `SKIP >>` / `Space`/`Enter`/`Esc`), then enters the 3-lane river (`startingFlow = 55`).
  - **Continuous 6-Zone Downhill River (`320` units, `y = 0` to `-320`):** Gravity-driven `-Y` movement with gradual speed ramp (`4.0 → 7.2` u/s), tight 3-lane zoomed camera (`RainRunnerCamera`, `3.65` portrait half-width, `-3.5` look-ahead, locked `60 FPS`), `A`/`D`/Arrow/Touch-Swipe lane switching, calm/muted side scenery (`Zone_Banks_Sheet.png`, `Zone_BankEdges_Sheet.png`, `OuterSceneryLayer`, plus `SideFocusCurtains`), and **Indian seasons** (`SeasonAtmosphereController`: Monsoon rain streaks, Autumn leaves, Winter mist, Summer dry-heat dust, Spring blossom petals).
  - **Living River Visuals & Single-Lane Collision:** `Player` leads with the 4-frame animated wave crest (`water_gushing_4.png`, `10 FPS`) into a feathered UV-scrolling wake (`WaterTrail_Soft.png` + `FullChannelFlowTrail` widening `0.8` → `6.5` units across all 3 lanes), while `Player`'s `BoxCollider2D` stays single-lane (`0.85 × 0.85`). `RiverVitalityController` dynamically fades wet river tiles over a cracked-earth underlay as Flow drops (with a pulsing low-water danger vignette below `25%`).
  - **Zero-Audio Signposting & All 9 Hazard Sprites (`RiverPickup` + `PickupVisualCue`):** Color-coded pulsing ground rings, contact shadows, and world badges (`+FLOW`, `SAVE`, `!`), in-world `ChoiceRowSignpost`, `RIVER WATER: X%` & `SAVED IN BANK: X` HUD, `SwipeOnboardingHint`, `JourneyProgressBar` with labeled milestone pills (`Choice`, `Dry`, `Bridge`, `Sea`), Choice Row (`y = -80`: `ImmediateWater` `+28`, `Hazard_ErodedBank`, `BankInlet` `45` stored releasing `5` right-lane trickle droplets in the Dry Stretch), and all 9 hazards (`Hazard_LogDebris`, `Hazard_Boulder`, `Hazard_SiltBar`, `Hazard_ErodedBank`, `Hazard_FarmRunoff`, `Hazard_SewageDrain`, `Hazard_MunicipalWaste`, `Hazard_IndustrialToxic`, `Hazard_LandEncroachment`).
  - **Ocean Finish, Stats & Epilogue:** Crossing the Hyderabad bridge (`y = -225`) continues downstream past the Krishna confluence to the **Bay of Bengal** (`y = -320`, `Flow > 0`) with end-of-run stats (`Flow`, `Best Flow` via `PlayerPrefs`, `Water Pickups`, `Hazards Dodged`) and an evaporation-to-cloud epilogue (`EpilogueController` + responsive `EpilogueSeaBackdrop`), or shows `DriedUpMarker` + instant `Retry` at `0` Flow.
  - **Audio, Narration & Reactions:** High-energy `136 BPM` procedural Indian-pentatonic background music (`RainRunnerAudio`, ducked on Pause & narration), rain ambience, SFX, `5` `edge-tts` narration clips (`Assets/Audio/`), and `12` first-encounter reaction voice clips (`Assets/Audio/Reactions/`) + color-coded `ReactionToast`, all controlled by synced Mute/Unmute speaker icons on Menu, HUD, and Pause. Top HUD uses `SafeAreaFitter` and URP 2D Bloom (`RainRunnerVolumeProfile.asset`).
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
- `Assets/Sprites/` & `Assets/Art/` — Sliced 2D sprite sheets (`water_gushing_4.png`, `Zone_Banks_Sheet.png`, `Zone_BankEdges_Sheet.png`, `Hazards_Pollution_Sheet.png`, `Pickups_Hazards_Sheet1.png`, etc.), `WaterTrail_Soft.png`, and `RainRunnerAtlas.spriteatlas`
- `Assets/Videos/` — `combined_video.mp4` (and earlier `rainfall_intro.mp4`)
- `Assets/Audio/` — `5` narration clips + `12` reaction clips in `Assets/Audio/Reactions/`
- `Assets/py tools/` — `generate_tts.py` & `generate_reaction_tts.py` (`edge-tts` voice generators)
- `Assets/Settings/` — `RainRunnerConfig.asset`, `RainRunnerVolumeProfile.asset`, URP 2D settings
- `Docs/` — `RainRunner-GDD.md`
