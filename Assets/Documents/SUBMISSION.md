# Rain Runner — Game Jam Hyderabad 2026 Submission Brief

**Event:** Game Jam Hyderabad 2026 (11–13 December 2026 · Bharat Future City, Hyderabad)  
**Organised by:** Outlook Respawn  
**Theme:** SMALL BEGINNINGS  
**Document Version:** Full 6-Zone Seasonal Build + Narration (`RainRunnerMain.unity`, Last updated: 2026-12-12)

---

## 1. Team Details

- **Team Name:** `: YALP `
- **Participating Members & Roles:**
  - `Abhiram ravula`

---

## 2. Game Overview

- **Title:** Rain Runner
- **Genre:** Top-Down 2D Endless/Course Runner
- **Short Description:**  
  _Rain Runner_ is a top-down 2D runner inspired by the Musi River. You guide a small rain-fed current down a continuous three-lane river channel, making tactical water-management choices—taking immediate water or diverting rain into a restored riverbank inlet—so the river survives a dry stretch and reaches the Hyderabad bridge with **Flow** above zero.

---

## 3. Theme Interpretation ("SMALL BEGINNINGS")

- **Core Connection:** _"Something small sets something bigger in motion."_
- **How It Shapes Gameplay:**
  - A single small raindrop / initial trickle in the Anantagiri Hills sets the entire Musi River in motion.
  - Small early decisions compound downstream: choosing to divert a modest amount of water into a **Bank Inlet** early on seems to yield nothing immediately, but that saved reserve returns later as a life-saving **collectible trickle** during the parched **Dry Stretch**, keeping the river alive to pass under the bridge.
  - Designed around an environmental basis (soil infiltration, groundwater recharge, and riverbank vegetation stabilizing flow between storms).

---

## 4. Gameplay

### Player Objective

- **Win Condition:** Cross the Hyderabad bridge (`y = -225`) and reach the **Bay of Bengal (`y = -320`)** with **RIVER WATER > 0%**.
- **Lose Condition:** If **Flow** reaches **0** at any point (e.g., inside the Dry Stretch), the riverbed dries to cracked earth, movement stops, and a **Retry** button appears to immediately reset the scene.

### Core Mechanics (Playable in `RainRunnerMain.unity`)

- **Combined Intro Cutscene (`combined_video.mp4` + `intro_narration.mp3`):** Clicking `PLAY` plays the portrait-native `720×1280` intro video (`FitInParent`, hidden until frame 0 decodes to prevent white-box flashes) synced with `intro_narration.mp3` (`SKIP >>` or `Space`/`Enter`/`Esc` skips both immediately).
- **6-Zone, 320-Unit Downhill River & Indian Seasons (`y = 0` to `-320`):** Gravity-driven `-Y` movement (`4.0 → 7.2` u/s smooth ramp) with tight 3-lane camera zoom (`3.65` portrait half-width), `-3.5` look-ahead, `A`/`D`/Arrow/Touch-Swipe lane switching, muted/spotlighted side scenery (`SideFocusCurtains`), and seasonal lighting/particle effects (`SeasonAtmosphereController`: Monsoon rain, Autumn leaves, Winter mist, Summer dry-heat dust, Spring blossom petals).
- **Animated Wave Crest, Drying Riverbed & Zero-Audio Signposting:** `Player` leads with a 4-frame animated wave crest (`water_gushing_4.png`) into a UV-scrolling feathered wake (`WaterTrail_Soft.png` + `FullChannelFlowTrail` widening `0.8` → `6.5` units), while `RiverVitalityController` visually fades the river water over cracked earth as Flow drops. Every pickup and hazard displays a color-coded pulsing ground ring, contact shadow, and world badge (`+FLOW`, `SAVE`, `!`) via `PickupVisualCue`, paired with `RIVER WATER: X%`, `SAVED IN BANK: X`, labeled `JourneyProgressBar` milestones, and `SwipeOnboardingHint`.
- **High-Energy Audio, Narration & Reactions:** `136 BPM` procedural Indian-pentatonic runner music (Menu, Gameplay, ducked on Pause & narration), rain ambience, SFX, `5` `edge-tts` narration clips (`Assets/Audio/`), and `12` first-encounter reaction clips (`Assets/Audio/Reactions/`) + `ReactionToast`, all controlled by synced Mute/Unmute speaker icons.
- **Choice Row (`y = -80`) & Zone Hazards:**
  - **Forest (`0` to `-50`):** `Hazard_LogDebris`, tributary & water clusters.
  - **Villages (`-50` to `-105`):** `Hazard_FarmRunoff`, Choice Row (`ImmediateWater` `+28`, `Hazard_ErodedBank`, `BankInlet` `45` stored with `Prop_RestoredBank_Roots`), `Hazard_Boulder`.
  - **Towns (`-105` to `-160`):** `Hazard_SewageDrain`, `Hazard_MunicipalWaste`, `Hazard_SiltBar`.
  - **Hyderabad City & Dry Stretch (`-165` to `-215`):** Drains `11/sec` and releases `5` right-lane trickle droplets from `Prop_SeepInlet`, alongside `Hazard_IndustrialToxic` and `Hazard_LandEncroachment`.
  - **Bridge (`-225`) → Eastern Ghats & Krishna (`-225` to `-280`) → Bay of Bengal (`-320`):** Crossing the Hyderabad bridge continues downstream to the Bay of Bengal (`Flow > 0` wins with `EpilogueController` + responsive `EpilogueSeaBackdrop`), or shows `DriedUpMarker` + instant `Retry` at `0` Flow.

### Controls

| Action                 | PC Controls                                      |
| :--------------------- | :----------------------------------------------- |
| Skip Intro Cutscene    | `Space`, `Enter`, `Esc`, or `SKIP >>` button     |
| Switch Lanes in River  | `A` / `D`, `Left` / `Right` Arrows, or Touch Swipe |
| Pause / Resume         | `Esc` or top-right `\|\|` button                 |
| Retry / Play Again     | Click `Retry` or `Play Again` button             |

---

## 5. Development

- **Engine & Packages:**
  - Unity `6000.0.85f2` (2D URP — `com.unity.render-pipelines.universal` `17.0.4`)
  - Unity Input System (`com.unity.inputsystem` `1.20.0`)
  - Unity UI (`com.unity.ugui` `2.0.0`)
- **Built During the Jam (Current):**
  - **Main Playable Scene:** `Assets/Scenes/RainRunnerMain.unity` (primary scene index `0` in Build Settings; `Assets/Scenes/RainRunnerGreybox.unity` preserved as fallback).
  - **Tuning & Rendering Assets:** `Assets/Settings/RainRunnerConfig.asset`, `Assets/Settings/RainRunnerVolumeProfile.asset` (URP 2D Bloom), `Assets/Art/Atlas/RainRunnerAtlas.spriteatlas`.
  - **2D Art & Video:** Sliced 2D sprite sheets in `Assets/Sprites/` and combined opening cutscene `Assets/Videos/combined_video.mp4`.
  - **Runtime Scripts (`Assets/Scripts/RainRunner/`):**
    - `RainRunnerConfig.cs` — Exposed `ScriptableObject` for movement, speed ramp, Flow, leaf/chute, and camera parameters.
    - `RainRunnerController.cs` — Phase state machine (`LeafSteer`, `SoilCutaway`, `ChuteAuto`, `RiverLane`), Flow & Bank Reserve state, Flow-scaled `TrailRenderer` & drop scale, low-flow tint pulse, win/lose triggers.
    - `RainRunnerCamera.cs` — 2D orthographic follow camera with portrait 3-lane zoom (`3.65` half-width), `-3.5` look-ahead, and hazard hit shake.
    - `RiverVitalityController.cs` — Dynamic receding/drying riverbed underlay, low-flow warning vignette (`< 25%`), `SideFocusCurtains`, and UV-scrolling `WaterTrail_Soft` wake.
    - `RiverPickup.cs` & `PickupVisualCue.cs` — Trigger handling, contact shadows, pulsing Cyan/Green/Red ground rings, and `+FLOW` / `SAVE` / `!` world badges.
    - `RainRunnerGameManager.cs` — Title screen flow, intro cutscene handoff, phase banners, Dry Stretch drain & trickle spawning, Pause & Mute toggles, splash VFX, Dried-Up Marker, Flow HUD, Win & Retry overlays.
    - `SpriteFrameAnimator.cs` — Frame-by-frame 2D sprite & one-shot FX animator (`Player_LeafDrop`, `Player_Stream`, `FX_Splash`, `FX_DryRing`).
    - `RainRunnerAudio.cs` — `136 BPM` procedural runner BGM, rain ambience, SFX, `5` narration clips, and `12` reaction voice clips with cooldown & music ducking.
    - `RainRunnerIntroPlayer.cs` — Skippable `VideoPlayer` cutscene (`combined_video.mp4`) with `frameReady` reveal.
  - **Editor Tooling (`Assets/Editor/`):**
    - `BuildRainRunnerScene.cs`, `BuildRainRunnerMainScene.cs`, `BuildRainRunnerArtScene.cs` — Scene builders, SpriteAtlas packer, and URP Bloom setup.

---

## 6. External Resources

- **Unity Built-in & Official Packages:** URP 2D, Input System, uGUI, built-in `LegacyRuntime.ttf` font.
- **Design & Scope Framework:** `Assets/Documents/MastercalsssGameJamSKILL_V2.md` (Game Jam Hyderabad 2026 scoping guidelines).
- **Art / Audio Assets:** Custom sliced 2D sprite sheets in `Assets/Sprites/` (plus `WaterTrail_Soft.png`), `combined_video.mp4` in `Assets/Videos/`, procedural `136 BPM` music/SFX in `RainRunnerAudio.cs`, and `edge-tts` voice clips in `Assets/Audio/`.

---

## 7. AI Disclosure

Per Section 6 of the Game Jam Hyderabad 2026 Rules & Conditions:

- **Tools Used:** Antigravity (Gemini AI coding assistant), ChatGPT (2D sprite sheet generation), Gemini AI Video Generator (`combined_video.mp4`), `edge-tts` (`en-IN-NeerjaExpressiveNeural` narration voice clips).
- **Purpose & Scope of Assistance:**
  - **Code:** Antigravity assisted in authoring the C# gameplay scripts, procedural `136 BPM` audio/music, video player wrapper, Python TTS generators (`Assets/py tools/generate_tts.py`, `generate_reaction_tts.py`), and Unity Editor scene-builder scripts.
  - **2D Visuals & Video:** ChatGPT generated the transparent-background 2D sprite sheets in `Assets/Sprites/` (including `water_gushing_4.png`) and title/epilogue backdrops, which the team sliced and configured in Unity. Gemini AI Video Generator produced the opening cutscene (`Assets/Videos/combined_video.mp4`).
  - **Voice Narration:** `edge-tts` (`en-IN-NeerjaExpressiveNeural`) synthesized the `5` narration `.mp3` clips in `Assets/Audio/` and `12` short reaction clips in `Assets/Audio/Reactions/`.
  - **Documentation:** Antigravity assisted in structuring and drafting this submission brief from the team's design documents (`Rain Runner.docx`, `corePrincipals`).
- **Team Verification:** All generated code, sliced sprites, video playback, and gameplay paths were compiled, executed, and verified in Unity Play Mode by the team.

---

## 8. Build Status & Setup Requirements

- **Current State:** Final 6-Zone Seasonal + Zero-Audio Signposting Build (`RainRunnerMain.unity`).
- **Verification:** Verified in Unity Editor Play Mode (`0` compile errors, `0` console errors/warnings) — Title screen (`TitleTaglineBg`, `gameplayActive: false`), skippable `combined_video.mp4` cutscene (no white-box flash), downhill `-Y` river movement with `water_gushing_4` wave crest, UV-scrolling feathered wake, `RiverVitalityController` receding riverbed, `PickupVisualCue` rings/badges, Bank Inlet + Dry Stretch trickle + Ocean win (`Flow > 0`) with `WinPanel` tap-through fix, and `ResetScene()` direct restart confirmed.
- **Setup Requirements:**
  - Runs offline; no internet connection, external account, or special controller required.
  - Standard keyboard (`WASD` / `A`/`D` / Arrow keys / `Space` / `Esc`) and mouse.
- **Known Limitations:**
  - Ready for final jam playtesting and standalone Windows build export.

---

## 9. Screenshots

- **Title Screen:** `Assets/Documents/Screenshots/TitleScreen.png`
- **Active River Gameplay:** `Assets/Documents/Screenshots/RiverGameplay.png`
- _(Concept visual reference: `Assets/Documents/gameplay_Demo_image.png`)_
