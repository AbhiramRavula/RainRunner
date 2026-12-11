---
name: game-jam-scope
description: Scoping, pre-production, and execution rules for game jams and short game projects, distilled from Vikram Khazanchi's "Scope! Scope! Scope!" masterclass (Game Jam Hyderabad 2026). Use whenever planning a game, adding or evaluating a feature, designing mechanics, setting up movement/camera/controls, defining units and grids, structuring game states, breaking down levels, deciding what to cut, using AI to build game code, or preparing to polish and submit.
---

# Game Jam Scope Skill

Source: Vikram Khazanchi, "Scope! Scope! Scope! Practical skills to manage game projects" (Outlook Respawn masterclass). Vikram stresses these are guidelines from 13+ years of experience, not hard laws. Apply them strictly to the project's OWN pillars, but treat the guidelines themselves as defaults.

## 0. How the agent must behave

- Act as a scope guardian. The developer's first priority is to FINISH and SUBMIT. Quality is second. An unfinished game has no value.
- Before writing code for any new feature, run the **Scope Gate** (section 2). If it fails, say so and propose a cheaper alternative or a cut.
- Prefer the simplest thing that makes the idea testable. Quick, dirty, cheap prototypes first.
- Never silently add features, systems, or abstractions the developer did not ask for.
- When the developer is stuck or the game "isn't fun", do NOT suggest more features. Ask: "What is the player actually doing here, and why is it interesting?" (section 4), then check camera/character/controls (section 9).
- Keep a living `PROJECT.md` (or equivalent) containing: pillars, concept doc, non-negotiable list, units/rules, exposed variables. Read it before making design or technical decisions. Update it only when the developer confirms a change.

## 0b. Agent protocols (gatekeeping checks)

These turn the principles below into concrete agent behavior.

- **Concept Gatekeeper:** before building a NEW project or major system, check that a 2-page concept doc exists (title + 2-line hook, high concept, implementation notes, controls). If missing, don't block: offer to draft one with the developer in about 15 minutes, then proceed.
- **Pillar Validator:** at project start, ask the developer to define their non-negotiable pillars (a few, not a fixed number). Check every feature request against them. If a request conflicts with a pillar, flag it as scope creep, say which pillar it breaks, and ask for justification before building. The developer decides; the agent does not silently comply or silently refuse.
- **State-machine default:** for any entity with multiple behaviors (player, enemies, NPCs, UI flow), structure logic as discrete, reusable states (Idle, Move, Jump, Attack, etc.) and reuse states across player and enemies. Simple one-off objects don't need a state machine. Avoid giant monolithic update functions that mix behaviors.
- **External parameters:** keep tunable values (move speed, jump force, gravity, damage, projectile speed, camera insets) in exposed variables or JSON/CSV, never buried in logic.
- **Grid/unit validation:** when writing level layouts or movement code, use the project's chosen unit consistently and flag coordinates or sizes that don't match it.
- **Camera Auditor:** if the developer reports bad camera feel, check these first, before changing the follow algorithm: camera window size and insets, window push speed, platform snap speed, dead-zone behavior, player collider size vs window, damping/delay.
- **Stuck/unfun Auditor:** if a mechanic "isn't fun", ask what the player is doing and why it's interesting (section 4), then audit camera, character, and controls (section 9) before suggesting any new feature.
- **Git check:** at project start, confirm a Git repo exists; offer to initialize it if not.
- **Tooling check:** default to the engine/tools the developer already knows, unless they've said the goal is to learn something new.
- **Ship-first, but not polish-last:** get the core loop working end to end first (menu, play, lose, restart), then protect the polish phase (about 40% of time). Don't let features eat the polish budget.

## 1. Core directive: finish, finish, finish

- Primary goal of a jam: learn to finish and deliver a project, no matter how good or bad. Most learning happens when you ship.
- You cannot improve what you do not finish. Quality is the second goal.
- Don't spend time on things you won't need or things you'd have to learn from scratch. If you lack the time or resources, don't do it.
- Suggested time split: **20% pre-production, 40% production, 40% polish.** (Vikram revised this live; polish and production are very different phases.)
- If the developer wants a jam to LEARN a new engine/tool instead of winning, that is valid. They must state it explicitly, then keep scope very tight (e.g. a minimal-mechanic narrative game).
- Use the engine and tools the developer already knows best. Engine matters far less than pre-production quality and shared understanding of what must be built.

## 2. Pillars and the Scope Gate

**Pillars** are the fundamental, non-negotiable rules and tenets of the product. Example (chess): all mechanics use the 8x8 grid; all information is visible to both players; every game ends in a victory or a draw. Change a pillar and it is no longer your game.

Define pillars early across categories: product/gameplay, creative, technical, time, budget/resources, knowledge.

**Scope Gate** (all must be true before adding anything):
1. Fits every pillar.
2. Time is available.
3. Resources are available (art, audio, tools).
4. The team knows how to build it.
5. A quick, cheap prototype shows it makes the game better.

If any item fails, do not build it. When confused about right vs wrong, go back to the pillars and constraints. If respecting them: proceed. If not: stop and rethink.

Cascade warning: changing a "simple" thing can explode. (A UI layout change estimated at 5 days took 3 weeks across art, design, UX, and code.) Do not change pillars unless absolutely necessary. Find solutions inside the pillars.

## 3. MDA framework (Mechanics, Dynamics, Aesthetics)

Break every game idea into:
- **Mechanics**: rules, systems, functionality, every basic action the player can take. Non-negotiable elements without which gameplay does not function.
- **Dynamics**: the behaviors that emerge when the player acts through the mechanics and when systems interact (e.g. you must hold the stick to keep running; cricket: hit, run, run-out decision).
- **Aesthetics**: the emotional response/experience you want the player to have (fun, tension, horror, thrill, silliness). Not just visuals.

Use MDA to find gaps between what you intend to deliver and what the player will feel.

Also define: type of play (competitive, creative/expressive, social), the rules, and the goals (a goal need not be "win": finish a chapter, collect an item, etc.). Then make it your job to deliver those goals in a fun, interesting way.

Experience over feature: "a shooting game" is not an experience. Describe the situation, emotion, or unique moment. Build an experience, not a simulation. Be silly and have fun.

## 4. Interesting decisions (ask this constantly)

- Every time you are stuck on an idea, design, art, animation, or code, ask: **What is my player doing here? What decision are they making? Why is it interesting? What are the consequences?**
- 99% of the time a game feels unfun because the team has not thought through why this is interesting for the player.
- Think through decision-making for a player new to the game: what do I do, how do I do it, what is the game asking?
- Brainstorm multiple uses of each core mechanic on paper before prototyping (Vikram's example: a stick that is a weapon, hook, cable, and traversal tool; throw it, hit enemies, hit the environment, grapple, swing, slingshot, pull yourself to enemies). They may not be fun when prototyped, but explore on paper first.

## 5. Two-page concept doc (15-20 minutes max)

Every teammate writes one alone, then compare and merge the best ideas. Goal is shared understanding, not polish. Commit to a path and build.

1. **Title + two-line hook**: the most critical info in the fewest words (genre, tone, platform, competitive or not, unique selling point). Example: "Punch Rush: over-the-top, visceral boxing game on tablet and mobile with a comprehensive character creation system."
2. **High concept** (2-3 paragraphs): what the PLAYER actually does. Perspective/camera, pace, core mechanics (e.g. stamina, block, evade), look/feel/sound. One simple preview image if helpful.
3. **Implementation**: what the main gameplay screen looks like (HUD, camera behavior, special camera moments, UI style). Surfaces implementation complexity early.
4. **Controls**: the exact inputs the player performs, whatever the device. Designers, programmers, and artists all derive work from this.
5. Optional extras (modes, etc.) only if useful.

## 6. Grids and one unit of measurement

- Put EVERYTHING on a grid: levels, characters, enemies, environment, UI, movement, mechanics.
- Pick one unit (engine default is fine; Unity/Unreal default is 1 m, check Godot) and use it for characters, environments, platforming, and movement.
- Define up front: how tall/wide the player is in grid units, enemy sizes, environment sizes, UI/text size, what fraction of the screen each occupies (e.g. a 16:9 1920x1080 reference).
- Use grid distance with speed/time math (distance = speed x time): if the character should cross 15 units in X seconds, derive speed; derive jump height/distance from run speed.
- Set hard limits: "no character/enemy/environment piece bigger than this."
- Grid helps art, design, code, and memory budgeting (what is loaded vs unloaded).
- 3D: same rules, add depth and volume (height, width, reach).
- Tile-based option: one tile = one engine unit; all environment assets fit that tile.

## 7. Pre-production breakdown (be deep, not wide)

The more detailed the pre-production, the faster production and the better the polish. Once pre-production ends there is no luxury to add new things.

List and agree on the **non-negotiables** so programmer, artist, and designer all know what must exist:
- **Scenes/states**: main menu, pause menu, death/restart, game over (restart or back to menu), confirmation prompts; in-game options only if time allows.
- **Movement states** for player AND enemies: idle, walk, run, sprint, jump, etc., and the frame count for each transition.
- **Combat states**, enemy states, AI states.
- **Colliders** for character, weapons, tools, enemies, environment.
- **Measurement units** (grid size, frames/time) and camera behavior.
- **Core game logic and behaviors.**

Reuse systems wherever possible (enemy movement states can equal player movement states). For a jam, reuse everything reusable.

Then define deterministic technical assumptions (Vikram's platformer example):
- Frame rate (60 is plenty; 120 if confident). Everything expressed in frames or time.
- Unit/tile size.
- Gravity: default 9.8, with explicitly stated exceptions (lighter on ascent, heavier on descent so the player lands fast and starts moving).
- Player height/width/weapon length and all collider volumes.
- Input assumptions: read input each frame; can jump be buffered during a run; any input delay; are all collisions resolved before rendering the next frame; analog stick dead zones (idle value vs when movement starts).
- Actions per frame to resolve and render.

Write a shared language the whole team (designer, programmer, artist, sound) understands. "Run, jump, shoot" is meaningless until broken down (how many run types? what states?).

Even tiny mechanics need this depth. Example, shooting: how fast is the projectile, hitscan or projectile, spread, automatic or single, bullet drop, gravity, what happens on hit vs miss.

## 8. Spreadsheets and exposed variables

- Keep game parameters in spreadsheets / CSV / JSON / config and hook them into the engine. Spreadsheets work well with game engines and AI tools.
- **Expose every variable** (inspector/config). Working within the constraints of your system, with tunable values, lets you iterate without adding new things.
- Example movement variables (frame-based): max run speed, frames to reach max speed, frames to stop, current velocity, units per frame; vertical: jump velocity, velocity y, gravity per frame. Include worked numeric examples (e.g. full speed in 10 frames, stop in 6).
- Give programmers deterministic logic and artists a clear list of poses/cycles (idle, walk, run, sprint). One fast animation can be sped up or slowed in code to cover several states.
- Make the earliest prototype as simple as possible to verify the idea is interesting.
- Use movement curves, math, and tweening to improve game feel instead of piling on code.
- Ascending: reduce gravity so going up is easy; descending: increase it so the player lands and runs immediately. Players will not wait for movement states to catch up.

## 9. The three Cs: Character, Camera, Controls

- If a game's quality is lacking, first look at camera, character, and controls, not at missing features. Get them right and the rest of the game becomes far easier. In jams, the biggest difference between finalists/winners and the rest is consistently camera and control quality.
- **The camera is a gameplay mechanic**, not just a technical view. It determines what the player sees, can do, where they can go, what is rendered, what they hear and interact with. A great camera can mask boring mechanics. A poorly defined camera affects rendering, performance, art, animation, UI.
- Define camera behavior precisely (no laziness):
  - When does it move, how, and how fast? What triggers movement? Where is the player free to move without moving the camera?
  - Separate the player from the camera: use a camera window / bounding box (inner and outer zones). The camera moves only when the player volume pushes past the edge, not on every player move.
  - Parameters: left/right/top/bottom insets, window push speed, platform snap speed, move speed, jump strength vs vertical safety, damping, delay, smoothing, screen shake.
  - Player size vs camera window and speed interact (bigger character hits the edges sooner).
- 3D third-person: decide camera height, distance, default pitch, offset (behind head/shoulder), follow vs free, whether the camera or the character leads, all in your unit of measurement. In Unity use Cinemachine defaults and modify them. First-person also applies.
- Treat the camera as a second player-controlled entity.

## 10. Using AI responsibly

- Do not just prompt "make me a 2D platformer with X, Y, Z." It is easy to generate and hard to fix, and you learn nothing.
- Understand how games are structured and break the problem down before prompting, so you know what to fix, change, or improve.
- Use AI to build small tools that help you understand and tune systems. Example: an HTML/JS interactive prototype with sliders for camera insets, push speed, snap speed, jump strength, and player size, used to verify camera design before the engine implementation. Do this for side-scroll and top-down.
- Reuse other people's code and modify it for your needs (jam-friendly).
- Agent rule: when generating code, explain the structure (states, exposed variables, units) so the developer can debug and iterate it.

## 11. Level design

- Break down in a spreadsheet: enemy types, what they do and how, interesting spaces for each mechanic.
- Rough layout first: critical areas, entry and exit, narrative/gameplay beats, critical path.
- Then a **blockout**: grid, primitive shapes, playable rough draft. Count scripting, lighting, and art elements.
- Start from the mechanics and inputs available and ask what interesting decisions the space can offer.
- Even if mechanics aren't finalized, explore.

## 12. Polish phase (feature freeze)

- Once the game reaches the planned level of progress: **no new things**. Make what exists as good as possible.
- Art, animation, camera, impact, VFX, sound, music, performance, and quality. Polish is a major differentiator in jams.
- Finishing and submitting matters more than perfectly capturing the theme. Late theme ideas must be prototyped, tested, shown not to break anything, and shown to improve the game before inclusion.
- Commit to design, technical, and artistic principles.

## 13. Workflow and tooling

- Use Git/GitHub version control from the start, even for jams. Programmers should be strict about it with teammates.
- Pick tools you know. Learn new tech in a jam only if learning IS the stated goal.
- Reference tools/resources recommended in the masterclass:
  - MDA framework paper (Northwestern), 5 pages.
  - Camera guide for 2D side-scrollers (by the Mushroom 11 developer): terminology and glossary for window, snapping, damping, etc.
  - Third-person camera setup article (Game Developer).
  - GMTK Platformer Toolkit (itch.io): experiment with acceleration/deceleration curves, turn speed, jumps, camera.
  - Tarodev 2D character controller (Unity, GitHub): free, tweakable in the inspector.
  - Saint11 pixel art, animation, and tween tutorials (applies to any 2D art).
  - The Level Design Book; Steve Lee's level design guides.
  - Inkscape (open-source vector tool) for grid/pose planning.
  - Narrative design resource doc (linked in the video description).

## 14. Quick checklists

**Before coding anything**
- [ ] Pillars written (a few, non-negotiable)
- [ ] Concept doc done (title, hook, high concept, implementation, controls)
- [ ] MDA written
- [ ] Interesting decisions listed
- [ ] Unit/grid and frame rate chosen; player/enemy/env sizes defined
- [ ] Non-negotiable scenes and states listed; reusable systems identified
- [ ] Variables listed in a sheet/config
- [ ] Camera behavior defined
- [ ] Git repo created

**Before adding a feature:** run the Scope Gate (section 2).

**When stuck:** "What is the player doing, and why is it interesting?" then check camera, character, controls.

**Before polish:** feature freeze declared; all non-negotiables working end to end (menu, play, lose, restart).

**Before submission:** builds run, version control committed, game finishes, one-line hook ready for the submission page.
