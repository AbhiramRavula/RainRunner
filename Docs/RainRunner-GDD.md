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
  - `RainRunnerMain.unity` *(Build index `0`, active main scene)*: Title screen (`UI_Menu_Backdrop_0`, `UI_Title_Logo`, `PLAY` button) → Skippable opening video (`Assets/Videos/rainfall_intro.mp4`) → Continuous 3-lane downhill river (`startInLeafPhase = false`, `startingFlow = 55`, `maxFlow = 100`, Ananthagiri source `Prop_Ananthagiri_Source` at `y = +4.5`, player stream rotated `180°` to point `-Y`, camera-attached `RainParticles` falling `-Y`) → Village/Farmland stretch (`Prop_CropFieldEdge` + `Hazard_FarmRunoff` `-18` at `y = -8`) → Choice row (`y = -14`: `ImmediateWater` left `+28`, `DebrisHazard` center `-22`, `BankInlet` right stores `40`) → Town/Peri-Urban stretch (`Hazard_SewageDrain` `-22` at `y = -22`, `Hazard_MunicipalWaste` `-20` at `y = -34`, `Hazard_Boulder` `-22` at `y = -40`) → Dry Stretch (`y = -24..-56`, drains `16/s`, releases `4` right-lane `TrickleDroplet`s from `StoredFlow`) → Industrial/City stretch (`Hazard_IndustrialToxic` `-30` at `y = -48`, `Hazard_LandEncroachment` `-25` at `y = -58`) → Bridge win (`y = -64`, `Flow > 0`) → `DriedUpMarker` + `Retry` / `Play Again` / `Home` + `Pause` (`Esc` / `||`) + `Mute` toggle.
  - `RainRunnerGreybox.unity` *(Build index `1`, fallback greybox, also reoriented to `-Y` downhill)*.
  - `SampleScene.unity` *(default URP 2D template)*.
- **Scripts (`Assets/Scripts/RainRunner/`):**
  - `RainRunnerConfig.cs` (`Assets/Settings/RainRunnerConfig.asset`): Single source of truth for `downhillSign (-1)`, `cameraLookAheadY (-3.5)`, `leafGravityPull`, leaf, chute, river, Flow, hazards, dry stretch (`-24` to `-56`), bridge (`-64`), trail, and camera.
  - `RainRunnerController.cs`: Contains `LeafSteer` (with downward `leafGravityPull`), `ChuteAuto`, and `RiverLane` (`-Y` downhill movement, `A`/`D`/Arrow keys + `Touchscreen` horizontal swipe lane switching); `TrailRenderer` width scales with `CurrentFlow / MaxFlow`.
  - `RainRunnerCamera.cs`: 2D orthographic follow camera with `cameraLookAheadY (-3.5)` so more of the route below the player is visible ahead, plus leaf-to-river zoom interpolation and hazard hit shake.
  - `RiverPickup.cs`: Trigger handler for `LeafDroplet`, `ImmediateWater`, `BankInlet`, `TrickleDroplet`, and `DebrisHazard`.
  - `RainRunnerGameManager.cs`: Coordinates Title → Intro → River flow, Dry Stretch drain/trickle spawning, Pause (`GameplayActive`-guarded `Esc`), Mute, `DriedUpMarker`, Win/Retry overlays, `titlePanel` hiding inside `BeginGameplay()`, and `s_SkipTitleOnReload` (reset via `RuntimeInitializeOnLoadMethod`).
  - `RainRunnerIntroPlayer.cs`: Plays `Assets/Videos/rainfall_intro.mp4` via `VideoPlayer` onto a `RawImage` with `SKIP >>` and `Space`/`Enter`/`Esc` skip.
  - `RainRunnerAudio.cs`: Procedural rain ambience and SFX (pickup, inlet, hazard thud, win chord, dry-up) with mute toggle.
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

### Chapter 1 — Rain and Leaf
- A short storm opening (`rainfall_intro.mp4`) introduces monsoon rain over the Ananthagiri Hills and leads into free steering on a leaf *(or transitions directly when skipped)*.
- The player steers across the leaf, merges with nearby water beads to grow, and spills onto the forest floor.
- *Current build note:* `rainfall_intro.mp4` is **Implemented**; `LeafSteer` + `LeafDroplet` + `ChuteAuto` exist in `RainRunnerController.cs` (**Implemented in code**, currently bypassed in `RainRunnerMain.unity` via `startInLeafPhase = false`).

### Chapter 2 — Beneath the Soil *(Planned Next)*
- A playable **2D cross-section** underground level.
- **Size-based route choice:** Small drops fit through **narrow soil pores**; larger merged clusters cannot fit narrow pores and instead take wider paths such as **earthworm burrows** and **old root channels**.
- **Compacted ground** blocks/redirects water sideways, forcing players to read pore size vs. droplet size.

### Chapter 3 — Groundwater *(Planned Next)*
- Guide water through connected pores and cracks in **saturated material** toward a bank/valley seep.
- Stores a **single `groundwaterRecharge` value** that carries directly into the river chapter.
- A short visual **time jump** (e.g., storm clearing / seasonal passage) communicates that groundwater moves slowly before re-emerging.

### Chapter 4 — Stream to Musi *(Implemented Core + Zone Hazards)*
- Emerge as a trickle from the Ananthagiri hillside (`Prop_Ananthagiri_Source`) and grow into the **three-lane runner**.
- **One continuous river channel** with no physical fork.
- **Zone-based readable lane interactions** (reusing `RiverPickup` with `DebrisHazard` Flow damage):
  - **Villages / Farmland:** `Hazard_FarmRunoff` (`-18` Flow, fertilizer/pesticide runoff from `Prop_CropFieldEdge`), plus water pickups (`Pickup_WaterCluster`) and `Hazard_LogDebris` (`-22`).
  - **Town / Peri-Urban:** `Hazard_SewageDrain` (`-22` Flow, open drainage outfall), `Hazard_MunicipalWaste` (`-20` Flow, floating trash jam), and `Hazard_Boulder` (`-22`).
  - **Industrial / City (Approaching Bridge):** `Hazard_IndustrialToxic` (`-30` Flow, factory toxic slick) and `Hazard_LandEncroachment` (`-25` Flow, concrete/rubble lane pinch).
  - **Eroded Banks (`Hazard_ErodedBank`):** *Planned Next* alongside `Prop_RestoredBank_Roots` silt reduction.

### Chapter 5 — Dry-Season Bridge *(Implemented Core + Planned Groundwater Integration)*
- After the rain stops, **Flow drains** continuously through the Dry Stretch (`y = -24..-56`).
- **Groundwater vs. Bank Inlet:**
  - In the **current build**, `BankInlet` (`Pickup_BankInlet`) stores `40` Flow into `StoredFlow` and releases it as `4` collectible `TrickleDroplet`s on the right lane.
  - In the **expanded design**, **Groundwater** (`groundwaterRecharge` from Chapters 2–3) is what supplies the returning dry-season trickle, while the **restored bank / Bank Inlet** can **reduce silt at a specific eroded bend** (and/or supplement bank stabilization) so both mechanics have distinct, readable roles without adding a river fork.
- **Win:** Pass under the Hyderabad bridge (`y = -64`) with `Flow > 0`.

### Chapter 6 — Epilogue *(Later)*
- Short visual sequence downstream of the bridge toward sea level: Musi → **Krishna River** → **Bay of Bengal** → **evaporation** (water rising into the sky) → **cloud formation**, ending on a **new drop landing on the leaf** (completing the water cycle).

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
