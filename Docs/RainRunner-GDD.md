# Rain Runner: Keep the Musi Flowing — Game Design Document

**Project:** Rain Runner (`RainRunner`)  
**Engine:** Unity `6000.0.85f2` (2D URP)  
**Target Platforms:** Mobile-first Landscape (Touch) with PC Support (Keyboard & Mouse)  
**Jam Context:** Game Jam Hyderabad 2026 · Theme: *SMALL BEGINNINGS*  
**Related Docs:** [README.md](../README.md) · [corePrincipals](../Assets/Documents/corePrincipals) · [SUBMISSION.md](../Assets/Documents/SUBMISSION.md)

---

## 1. Core Principles (Non-Negotiable Pillars)

1. **Keep the Musi flowing:** Passing under the Hyderabad bridge with `Flow > 0` is the sole win condition.
2. **Start with one drop:** One small raindrop sets the entire river in motion (*Small Beginnings*).
3. **Make growth visible:** The player visibly grows from a single bead/droplet into a widening river trail (`TrailRenderer` scaled by `CurrentFlow / MaxFlow`).
4. **Show where saved rain returns:** Players see where underground/bank-saved water re-enters the channel. **Groundwater** supplies the returning dry-season trickle; the **restored bank** can reduce silt at a specific bend.
5. **Keep hazards fair:** Telegraph hazards early, resolve damage cleanly once per contact, and ensure both immediate-water and saved-water routes can reach the bridge.
6. **Allow quick retries:** On `Flow <= 0`, show where the river dried up and provide an instant **Retry** that resets run state without replaying the title/intro.

---

## 2. Current Build Snapshot (Verified in Repo)

The following reflects what is **actually implemented** in the project right now:

- **World Orientation:** `+Y` is uphill (mountains/clouds/sky); `-Y` is downhill (gravity, falling rain, river flow toward Hyderabad and the sea). `RainRunnerConfig.downhillSign = -1` and `cameraLookAheadY = -3.5` keep movement, camera look-ahead, and course progress aligned in one place while the HUD stays upright.
- **Scenes (`Assets/Scenes/`):**
  - `RainRunnerMain.unity` *(Build index `0`, active main scene)*: Title screen (`TitleBackdrop` with `ResponsiveBackdrop` portrait/landscape swap, `UI_Title_Logo`, `PLAY` button) → Skippable combined intro video (`Assets/Videos/combined_video.mp4`, `FitInParent` at native `720×1280`) → **6-Zone, 320-Unit Downhill River** (`startInLeafPhase = false`, `forwardSpeed = 7.0`, `startingFlow = 55`):
    1. *Ananthagiri Forest (`0` to `-50`)* — `Bank_Forest_Trees`, `Prop_Ananthagiri_Source`, `ForestTributary`, `LogDebris`.
    2. *Rural Villages (`-50` to `-105`)* — `Bank_Village_Huts`, `Prop_CropFieldEdge`, `FarmRunoff`, Choice Row (`y = -80`: `ImmediateWater` `+28`, `ErodedBank`, `BankInlet` `45` + `Prop_RestoredBank_Roots`), `Boulder`.
    3. *Towns (`-105` to `-160`)* — `Bank_Town_Buildings`, `SewageDrain`, `MunicipalWaste`, `SiltBar`.
    4. *Hyderabad City & Dry Stretch (`-160` to `-225`)* — `Bank_City_Hyderabad`, Dry Stretch (`-165` to `-215`, `11/s` drain, `5` right-lane trickle droplets from `Prop_SeepInlet`), `IndustrialToxic`, `LandEncroachment`, **Hyderabad Bridge (`y = -225`, crosses without ending run)**.
    5. *Downstream Villages & Eastern Ghats (`-225` to `-280`)* — `Bank_Hills_Ghats`, `KrishnaTributary` (`y = -242`), `ErodedBank`, `Boulder`.
    6. *Bay of Bengal Coast (`-280` to `-320`)* — `Bank_Coastal_Palms`, `SiltBar`, `BayOfBengalDelta` (`y = -320`, `Flow > 0` wins) + **Epilogue** (`EpilogueController` + `ResponsiveBackdrop` `EpilogueSeaBackdrop`) / `DriedUpMarker` + `Retry` at `0` Flow.
  - `RainRunnerGreybox.unity` *(Build index `1`, fallback greybox, `winAtBridge = true`)*.
  - `SampleScene.unity` *(default URP 2D template)*.
- **Scripts (`Assets/Scripts/RainRunner/`):**
  - `RainRunnerConfig.cs` (`Assets/Settings/RainRunnerConfig.asset`): Single source of truth for `downhillSign (-1)`, `cameraLookAheadY (-3.5)`, `leafGravityPull`, leaf, chute, river, Flow, hazards, dry stretch (`-24` to `-56`), bridge (`-64`), `oceanY (-96)`, trail, and camera.
  - `RainRunnerController.cs`: `LeafSteer` (with downward `leafGravityPull`), `SoilCutaway`, `ChuteAuto`, and `RiverLane` (`-Y` downhill movement, `A`/`D`/Arrow keys + `Touchscreen` horizontal swipe lane switching); `CompleteSoilCutawayToRiver()` hands off to center lane (`x = 0, y = 0`).
  - `SoilCutawayController.cs`: Skippable in-engine soil & aquifer cutaway with storm-to-dry fade and groundwater recharge caption.
  - `EpilogueController.cs`: Animates `FX_Evaporation_0..1` rising into `Prop_StormCloud` on the Ocean Win screen.
  - `RainRunnerCamera.cs`: 2D orthographic follow camera with `cameraLookAheadY (-3.5)` so more of the route below the player is visible ahead, plus leaf-to-river zoom interpolation and hazard hit shake.
  - `RiverPickup.cs`: Trigger handler for `LeafDroplet`, `ImmediateWater`, `BankInlet`, `TrickleDroplet`, and `DebrisHazard`.
  - `RainRunnerGameManager.cs`: Coordinates Title → Intro → River flow, Dry Stretch drain/trickle spawning, Pause (`GameplayActive`-guarded `Esc`), Mute, `DriedUpMarker`, Win/Retry overlays, `titlePanel` hiding inside `BeginGameplay()`, and `s_SkipTitleOnReload` (reset via `RuntimeInitializeOnLoadMethod`).
  - `RainRunnerIntroPlayer.cs`: Plays `Assets/Videos/combined_video.mp4` via `VideoPlayer` at native `720×1280` (`FitInParent`), waits for `intro_narration.mp3` to finish before entering gameplay, and supports instant skip (`SKIP >>` / `Space`/`Enter`/`Esc`).
  - `RainRunnerAudio.cs`: Looping procedural pentatonic background music (plays on Menu/Gameplay, ducks on Pause), rain ambience, SFX, optional custom `AudioClip` overrides, and 5 `edge-tts` narration clips (`Assets/Audio/`) obeying synced Mute/Unmute icons.
  - `SeasonAtmosphereController.cs`: Transitions `Global Light 2D` tint/intensity and soft procedural weather particles across Monsoon, Autumn, Winter, Summer (Dry Stretch), Spring, and Coastal Breeze.
  - `ResponsiveBackdrop.cs` & `SafeAreaFitter.cs`: Automatic landscape/portrait backdrop swapping (`UI_Menu_Backdrop_portrait`, `Epilogue_Sea_Backdrop_portrait`) and `Screen.safeArea` insets for notched phones.
  - `SpriteFrameAnimator.cs`: Frame-by-frame sprite animator for `Player_LeafDrop_0..3`, `Player_Stream_0..3`, `FX_Splash_0..3`, and `FX_DryRing_0..3`.
- **Rendering & Art:** URP 2D (`17.0.4`), `RainRunnerVolumeProfile.asset` (Bloom), `RainRunnerAtlas.spriteatlas`, sliced sheets in `Assets/Sprites/`.

---

## 3. Platform Direction & Controls

**Target:** Mobile-first **Landscape** (`16:9` reference `1280×720`) with full **PC** support.

| Chapter / Context | Action | Mobile (Touch) — *Planned Next* | PC (Keyboard / Mouse) | Status |
| :--- | :--- | :--- | :--- | :--- |
| **Ch. 1–3 (Leaf, Soil, Groundwater)** | Free 2D steering | Touch **drag** in any direction | `WASD` or Arrow keys *(mouse drag fallback exists in `LeafSteer`)* | PC partial (`LeafSteer` in code); Touch drag **Planned Next** |
| **Ch. 4–5 (3-Lane River)** | Switch lanes | **Swipe** left / right once per lane change | `A` / `D` or `Left` / `Right` Arrow keys | **Implemented** (Keyboard & `Touchscreen` swipe) |
| **Cutscene** | Skip intro video | Tap `SKIP >>` button | Click `SKIP >>`, `Space`, `Enter`, or `Esc` | **Implemented** |
| **Menus / HUD** | Pause / Mute / Retry / Home | Tap HUD/modal buttons | Click buttons or `Esc` (Pause) | **Implemented** |

---

## 4. The Expanded 6-Chapter Journey

### Chapter 1 — Rain and Leaf *(Implemented)*
- A short storm opening (`rainfall_intro.mp4`) introduces monsoon rain over the Ananthagiri Hills and leads into free steering on `Prop_StartingLeaf` (`LeafSteer`, with gentle downward `leafGravityPull` toward the lower tip).
- The player merges 3 water beads to grow and spills into the **in-engine Soil Cutaway** (`SoilCutawayController`: soil pores → worm burrow → saturated aquifer cracks → valley seep, storm-to-dry fade, caption, and `>>` skip) before entering the 3-lane river center lane.

### Chapter 2 — Beneath the Soil *(Cutaway Implemented; Playable Cross-Section Planned Next)*
- Currently represented by the skippable in-engine soil cutaway explaining how healthy soil absorbs rain.
- Full playable 2D cross-section with size-based route choices (narrow pores vs. earthworm burrows / old root channels, compacted ground) remains **Planned Next**.

### Chapter 3 — Groundwater *(Cutaway Implemented; Playable Recharge Planned Next)*
- Currently represented by the aquifer & dry-weather time-jump sequence in `SoilCutawayController`.
- Full playable saturated-aquifer level storing a `groundwaterRecharge` value for the river's dry-season trickle remains **Planned Next**.

### Chapter 4 — Stream to Musi *(Implemented Core + Zone Hazards)*
- Emerge as a trickle from the Ananthagiri hillside (`Prop_Ananthagiri_Source`) and grow into the **three-lane runner**.
- **One continuous river channel** with no physical fork.
- **Zone-based readable lane interactions** (reusing `RiverPickup` with `DebrisHazard` Flow damage):
  - **Villages / Farmland:** `Hazard_FarmRunoff` (`-18` Flow, fertilizer/pesticide runoff from `Prop_CropFieldEdge`), plus water pickups (`Pickup_WaterCluster`) and `Hazard_LogDebris` (`-22`).
  - **Town / Peri-Urban:** `Hazard_SewageDrain` (`-22` Flow, open drainage outfall), `Hazard_MunicipalWaste` (`-20` Flow, floating trash jam), and `Hazard_Boulder` (`-22`).
  - **Industrial / City (Approaching Bridge):** `Hazard_IndustrialToxic` (`-30` Flow, factory toxic slick) and `Hazard_LandEncroachment` (`-25` Flow, concrete/rubble lane pinch).
  - **Eroded Banks (`Hazard_ErodedBank`):** *Planned Next* alongside `Prop_RestoredBank_Roots` silt reduction.

### Chapter 5 — Dry-Season Bridge & Ocean *(Implemented Core + Planned Groundwater Integration)*
- After the rain stops, **Flow drains** continuously through the Dry Stretch (`y = -24..-56`).
- **Groundwater vs. Bank Inlet:**
  - In the **current build**, `BankInlet` (`Pickup_BankInlet`) remains the source of the `4` collectible `TrickleDroplet`s on the right lane while the soil cutaway explains groundwater recharge.
  - In the **next milestone**, **Groundwater** (`groundwaterRecharge` from playable Chapters 2–3) will supply the returning dry-season trickle, while the **restored bank / Bank Inlet** can reduce silt at a specific eroded bend.
- **Bridge & Ocean Finish:** Passing under the Hyderabad bridge (`y = -64`) updates the objective and continues downstream past the **Krishna tributary** (`y = -76`) to the **Bay of Bengal** (`y = -96`), where `Flow > 0` wins!

### Chapter 6 — Epilogue *(Implemented Sequence)*
- Upon winning at the Bay of Bengal, `EpilogueController` animates evaporation (`FX_Evaporation_0..1`) rising into a raincloud (`Prop_StormCloud`) to close the water cycle.

---

## 5. Chapter Summary Table

| # | Chapter | Player Action | New Objects | Hazards | Carries Into Next Chapter | Status |
| :- | :--- | :--- | :--- | :--- | :--- | :--- |
| **1** | **Rain and Leaf** | Watch/skip storm intro; free-steer on leaf to merge beads & spill | Storm video (`rainfall_intro.mp4`), Leaf (`Prop_StartingLeaf`), Water beads | Leaf edge / missed beads | Drop size / starting Flow | Video **Implemented**; Leaf steer **Implemented in code** (disabled in Main) |
| **2** | **Beneath the Soil** | Free-steer in 2D cross-section; choose narrow pores vs. wide burrows/roots | Narrow soil pores, Earthworm burrows, Old root channels | Compacted ground (redirects water) | Filtered/collected water volume | **Planned Next** |
| **3** | **Groundwater** | Navigate saturated pores & cracks to seep; watch time jump | Saturated rock/soil cracks, Seep exit, Time-jump visual | Dead-end pockets / slow loss | Single `groundwaterRecharge` value | **Planned Next** |
| **4** | **Stream to Musi** | Switch 3 lanes (`A`/`D`, Arrows, or Swipe); collect water, dodge jams | Continuous 3-lane river, Water clusters, Tributaries, Bank inlet | Debris jams, Boulders, Eroded banks / Silt | `CurrentFlow`, Bank restoration state | 3-lane runner, Water, Debris, Boulder, BankInlet **Implemented**; Eroded bank/Silt **Planned Next** |
| **5** | **Dry-Season Bridge** | Survive Flow drain; catch returning groundwater trickle; pass bridge | Dry Stretch bed, Right-bank seep, Returning trickle, Hyderabad bridge | Continuous Flow drain, Silt at bend | Run outcome (`Won` / `OutOfFlow`) | Dry drain, Trickle, Bridge win, Retry **Implemented**; Groundwater feed & Silt reduction **Planned Next** |
| **6** | **Epilogue** | Watch water-cycle sequence | Krishna, Bay of Bengal, Evaporation, Cloud, New leaf drop | None | Loops back to Title / Leaf | **Later** |

---

## 6. Next Milestone: 30–45s Underground Slice

**Goal:** Build one **30–45 second** playable underground level (Chapters 2–3) connected to `RainRunnerMain.unity` by a **single `groundwaterRecharge` value**.

### Milestone Scope
1. One 2D cross-section scene (or pre-river phase) lasting 30–45 seconds with one clear **size-based route choice** (small drop through narrow pores vs. larger cluster through burrow/root channel) and **compacted ground** redirection.
2. Reaches the saturated seep, writes a single `groundwaterRecharge` value (e.g., `0–45`), plays a brief visual time-jump cue, and loads/transitions into the 3-lane river.
3. In the river's Dry Stretch, `groundwaterRecharge` spawns the visible returning trickle on the right lane (`TrickleDroplet`s).
4. Add touch drag (underground) and touch swipe (river) input support for mobile-first landscape.

### Acceptance Checks
- [ ] **Underground choice visibly changes trickle:** Choosing different underground paths changes `groundwaterRecharge`, and the player can clearly see a larger/smaller (or present/absent) returning trickle in the river's Dry Stretch.
- [ ] **Direct river route remains viable:** A player who gets minimal underground recharge can still win at the Hyderabad bridge by taking immediate water and dodging hazards in the river.
- [ ] **Retry resets run state cleanly:** Clicking `Retry` on `Flow == 0` resets `CurrentFlow`, `StoredFlow`, `groundwaterRecharge` (for the current run), pickups, hazards, and scene state without errors.
