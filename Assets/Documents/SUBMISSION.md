# Rain Runner — Game Jam Hyderabad 2026 Submission Brief

**Event:** Game Jam Hyderabad 2026 (11–13 December 2026 · Bharat Future City, Hyderabad)  
**Organised by:** Outlook Respawn  
**Theme:** SMALL BEGINNINGS  
**Document Version:** Downhill River + Zone Hazards Build (`RainRunnerMain.unity`, Last updated: 2026-12-11)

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

- **Combined Intro Cutscene (`combined_video.mp4`):** Clicking `PLAY` on the Title Screen plays the combined opening video (`Assets/Videos/combined_video.mp4` — clouds → leaf → soil pores → groundwater → stream, skippable via `SKIP >>` or `Space`/`Enter`/`Esc`), then drops straight into the 3-lane river (`startingFlow = 55`).
- **Single Continuous 3-Lane Downhill River:** Gravity-driven top-to-bottom (`-Y` at `6.5` units/sec) movement with falling rain particles, camera look-ahead (`-3.5` units), `A`/`D`/Arrow/Touch-Swipe lane switching along three lanes (`x = -2.2`, `0`, `+2.2`), dashed lane dividers, and a **Flow-scaled water trail** (`TrailRenderer`).
- **Flow Meter:** Capped `0–100` Flow resource displayed on the HUD with `REACH THE OCEAN` objective banner and a separate `BANK STORED` reserve readout.
- **Choice Row (`y = -14`) & Zone Hazards:**
  - **Villages / Farmland (`y = -8`):** Agricultural fertilizer & pesticide runoff (`Hazard_FarmRunoff`, `-18` Flow) beside `Prop_CropFieldEdge`.
  - **Choice Row (`y = -14`):** Left **Immediate Water** (`+28` Flow), Center **Log Debris** (`-22` Flow), Right **Bank Inlet** (stores `40` Flow).
  - **Town / Peri-Urban (`y = -22` to `-40`):** Open sewage drain (`Hazard_SewageDrain`, `-22`), municipal waste (`Hazard_MunicipalWaste`, `-20`), and boulder (`-22`).
  - **Industrial / City (`y = -48` to `-58`):** Industrial toxic slick (`Hazard_IndustrialToxic`, `-30`) and land encroachment (`Hazard_LandEncroachment`, `-25`).
- **Dry Stretch (`y = -24` to `-56`), Bridge (`y = -64`) & Ocean Win (`y = -96`):** Drains Flow continuously (`16/sec`) and releases Bank Inlet water as `4` collectible right-lane trickle droplets. Crossing the Hyderabad bridge continues downstream past the Krishna tributary (`y = -76`) to the **Bay of Bengal** (`y = -96`) where `Flow > 0` wins and triggers the evaporation-to-cloud epilogue (`EpilogueController`). At `0` Flow, a **Dried-Up Marker** appears with an instant **Retry** button.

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

- **Tools Used:** Antigravity (Gemini AI coding assistant), ChatGPT (2D sprite sheet generation), Gemini AI Video Generator (`rainfall_intro.mp4`).
- **Purpose & Scope of Assistance:**
  - **Code:** Antigravity assisted in authoring the C# gameplay scripts, procedural audio, video player wrapper, and Unity Editor scene-builder scripts.
  - **2D Visuals & Video:** ChatGPT generated the transparent-background 2D sprite sheets in `Assets/Sprites/` and title backdrop (`UI_Menu_Backdrop.png`), which the team sliced and configured in Unity. Gemini AI Video Generator produced the opening rainfall cutscene (`Assets/Videos/rainfall_intro.mp4`).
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
