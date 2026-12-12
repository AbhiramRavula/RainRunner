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

- **Win Condition:** Pass under the **Bridge** (`y = 64`) with **Flow > 0**.
- **Lose Condition:** If **Flow** reaches **0** at any point (e.g., inside the Dry Stretch), the river dries up, movement stops, and a **Retry** button appears to immediately reset the scene.

### Core Mechanics (Playable in `RainRunnerMain.unity`)

- **Combined Intro Cutscene (`combined_video.mp4` + `intro_narration.mp3`):** Clicking `PLAY` plays the portrait-native `720×1280` intro video (`FitInParent`) and waits until `intro_narration.mp3` finishes completely before starting gameplay (`SKIP >>` or `Space`/`Enter`/`Esc` skips both immediately).
- **6-Zone, 320-Unit Downhill River & Indian Seasons (`y = 0` to `-320`):** Gravity-driven `-Y` movement (`7.0` u/s) with portrait-aware camera framing, `-3.5` look-ahead, `A`/`D`/Arrow/Touch-Swipe lane switching, zone-specific bank edges (`Zone_BankEdges_Sheet.png`) & side scenery (`Zone_Banks_Sheet.png`), and seasonal lighting/particle effects (`SeasonAtmosphereController`: Monsoon rain, Autumn leaves, Winter mist, Summer dry-heat dust, Spring blossom petals).
- **Full 3-Lane Flow Growth + Single-Lane Collision:** `FullChannelFlowTrail` expands across **all 3 lanes** (`0.8` → `6.5` units) as Flow approaches `100`, while `Player`'s `BoxCollider2D` stays single-lane (`0.85 × 0.85`).
- **Audio & Narration:** Looping procedural pentatonic background music (Menu, Gameplay, ducked on Pause), rain ambience, SFX, and 5 `edge-tts` narration clips (`Assets/Audio/`), all controlled by synced Mute/Unmute speaker icons on Menu, HUD, and Pause.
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
    - `RainRunnerConfig.cs` — Exposed `ScriptableObject` for all movement, Flow, leaf/chute, and camera parameters.
    - `RainRunnerController.cs` — 3-phase state machine (`LeafSteer`, `ChuteAuto`, `RiverLane`), Flow & Bank Reserve state, animated leaf/stream sprites, Flow-scaled `TrailRenderer`, win/lose triggers.
    - `RainRunnerCamera.cs` — 2D orthographic follow camera with Leaf-to-River zoom pullback and hazard hit shake.
    - `RiverPickup.cs` — Trigger handling for `LeafDroplet`, `ImmediateWater`, `BankInlet`, `TrickleDroplet`, and `DebrisHazard`/`Hazard_Boulder`.
    - `RainRunnerGameManager.cs` — Title screen flow, intro cutscene handoff, phase banners, Dry Stretch drain & trickle spawning, Pause & Mute toggles, splash VFX, Dried-Up Marker, Flow HUD, Win & Retry overlays.
    - `SpriteFrameAnimator.cs` — Frame-by-frame 2D sprite & one-shot FX animator (`Player_LeafDrop`, `Player_Stream`, `FX_Splash`, `FX_DryRing`).
    - `RainRunnerAudio.cs` — Procedural rain ambience and SFX (pickup, bank inlet, hazard thud, win chord, dry-up) with HUD mute toggle.
    - `RainRunnerIntroPlayer.cs` — Skippable `VideoPlayer` cutscene (`rainfall_intro.mp4`) between Title Screen and gameplay.
  - **Editor Tooling (`Assets/Editor/`):**
    - `BuildRainRunnerScene.cs`, `BuildRainRunnerMainScene.cs`, `BuildRainRunnerArtScene.cs` — Scene builders, SpriteAtlas packer, and URP Bloom setup.

---

## 6. External Resources

- **Unity Built-in & Official Packages:** URP 2D, Input System, uGUI, built-in `LegacyRuntime.ttf` font.
- **Design & Scope Framework:** `Assets/Documents/MastercalsssGameJamSKILL_V2.md` (Game Jam Hyderabad 2026 scoping guidelines).
- **Art / Audio Assets:** None external yet (current scene uses procedurally generated greybox square/circle sprites).

---

## 7. AI Disclosure

Per Section 6 of the Game Jam Hyderabad 2026 Rules & Conditions:

- **Tools Used:** Antigravity (Gemini AI coding assistant), ChatGPT (2D sprite sheet generation), Gemini AI Video Generator (`combined_video.mp4`), `edge-tts` (`en-IN-NeerjaExpressiveNeural` narration voice clips).
- **Purpose & Scope of Assistance:**
  - **Code:** Antigravity assisted in authoring the C# gameplay scripts, procedural audio/music, video player wrapper, Python TTS generator (`Assets/py tools/generate_tts.py`), and Unity Editor scene-builder scripts.
  - **2D Visuals & Video:** ChatGPT generated the transparent-background 2D sprite sheets in `Assets/Sprites/` and title/epilogue backdrops, which the team sliced and configured in Unity. Gemini AI Video Generator produced the opening cutscene (`Assets/Videos/combined_video.mp4`).
  - **Voice Narration:** `edge-tts` (`en-IN-NeerjaExpressiveNeural`) synthesized the 5 narration `.mp3` clips in `Assets/Audio/` (`intro_narration`, `dry_stretch_tip`, `bridge_crossed`, `outro_narration`, `retry_encouragement`).
  - **Documentation:** Antigravity assisted in structuring and drafting this submission brief from the team's design documents (`Rain Runner.docx`, `corePrincipals`).
- **Team Verification:** All generated code, sliced sprites, video playback, and gameplay paths were compiled, executed, and verified in Unity Play Mode by the team.

---

## 8. Build Status & Setup Requirements

- **Current State:** Downhill River + Zone Hazards Build (`RainRunnerMain.unity`).
- **Verification:** Verified in Unity Editor Play Mode (`0` compile errors, `0` console errors) — Title screen (`gameplayActive: false`), skippable `rainfall_intro.mp4` cutscene, downhill `-Y` river movement with camera look-ahead (`-3.5`) and falling rain particles, Bank Inlet + Dry Stretch trickle + Bridge win (`Flow > 0`), and `ResetScene()` direct restart (`TitlePanel` hidden, `gameplayActive: true`) confirmed.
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
