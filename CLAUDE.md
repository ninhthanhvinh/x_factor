# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

Unity 6000.5.3f1 2D action game (URP 2D, Input System, Cinemachine 3, TextMeshPro, Behavior Designer Pro by Opsive, Smart Lighting 2D by FunkyCode). One scene: `Assets/Scenes/SampleScene.unity`; the maps are root objects inside it (`Scene01`, `Scene02`), one active at a time. Generic coding guidelines live in `.claude/CLAUDE.md`; this file is project-specific.

## Session workflow (from `.claude/AGENTS.md`)

- Read `.claude/session-handoff.md` (settled decisions), `.claude/claude-progress.md` (session log, newest first) and `.claude/feature_list.json` before starting. `tasks/todo.md` and `tasks/lessons.md` hold per-task plans and past mistakes.
- At the end of a session, update `claude-progress.md` and `session-handoff.md`, and `feature_list.json` when a feature's status changes. These docs, code comments and Inspector tooltips are written in **Vietnamese**: keep them that way.
- **Re-read every file right before editing it.** The user edits files in Unity between turns; a previous overwrite of an unread user file (`Skill.cs`) could not be recovered.
- Don't hand-edit `.unity`, `.prefab`, `.asset` or `.meta` files unless the user asks. Prefer an editor builder script or Unity instructions.
- Don't run the `Tools > …` builder menus (or tell the user to) without asking first: they overwrite manual scene edits.
- When an undo request could mean several things (clip, `Player.cs` logic, Inspector values), ask which.
- Never claim "done" before a clean compile. Behaviour changes stay marked **not tested in Play mode** until the user confirms.
- Version control is both git and Plastic SCM (`.plastic/`).

## Compile check (no Unity needed)

There are no automated tests. The check is a Roslyn compile of all project scripts:

```bash
bash .claude/init.sh
```

It must report `0 lỗi biên dịch` (0 errors) and no new warnings (currently 15: 11 from `Assets/FunkyCode`, 4 others). It compiles `Assets/Resources/Scripts/**`, `Assets/InputSystem_Actions.cs` and `Assets/FunkyCode/**` using Unity's bundled `dotnet`/`csc` at `D:/Unity/6000.5.3f1/Editor/Data`, references taken from `Assembly-CSharp*.csproj` HintPaths and `Library/ScriptAssemblies/Opsive.*.dll`. If it reports a missing `.csproj`, the user must regenerate project files in Unity (Preferences > External Tools). Log: `$TMPDIR/sample2d-check/build.log` (`/tmp` when `TMPDIR` is unset).

## Driving the open Editor

`com.unity.pipeline` is installed, so the `unity` CLI can control the user's running Editor (recompile, console, Play Mode, screenshots, evaluate C#). Read the `unity-pipeline` skill first and run from the project folder. The builder-menu rule above also applies to menus run through the CLI, and the scene may hold the user's unsaved edits.

## Code layout

All project code is in `Assets/Resources/Scripts/` with no asmdefs (runtime → `Assembly-CSharp`, `Editor/` → `Assembly-CSharp-Editor`). `Assets/Opsive`, `Assets/Cainos`, `Assets/Phong Design` (VFX), `Assets/FunkyCode` (no asmdef, so it also lands in `Assembly-CSharp`) and `Assets/TextMesh Pro` are third-party. Item/Mission/Equipment/Skill data are ScriptableObjects in `Assets/Resources/Data/`.

## Architecture

**Player (`Player.cs`)** — one MonoBehaviour that drives the Animator with `animator.Play(stateName)` through `ChangeAnimationState`; state names are string constants that must match the clip/state names in `Animation/Player/Player.controller` (no transitions or parameters). Movement/physics run in `FixedUpdate` with priority: dead → hurt → dash → attack/run/land/idle → air. Attack lock durations are hard-coded to clip lengths (e.g. `39f / 24f`) and must change with the clip.

**Input** — `Move` is read from the project-wide `InputSystem.actions`; the other actions come from a generated `InputSystem_Actions` instance. Actions added later (`Attack2`, `Attack3`) are fetched with `FindAction("Player/…")`. To lock the player, the `Player` action map is disabled on **both** instances.

**Modal UI ↔ input lock** — `TabMenuUI`, `SettingsUI`, `ItemPickupPopup` and `DialogueUI` each expose `IsOpen` and `event Action<bool> OpenChanged`; `Player.RefreshInputLock` subscribes to all four. A new modal screen must follow the same pattern and be added there. The tab menu and Settings share LB/RB/B, so opening one closes the other.

**Facing** — facing left = `rotation.y = 180` (`Player.SetFacing`, `AI/Facing2D`), not negative scale. Hitboxes are local offsets passed through `transform.TransformPoint`, so they flip automatically. Child particle VFX don't follow the rotation; `Player.SetFacing` flips their `flip.x` / `flipRotation` instead, and `ParticleFacingFlip` does the same for enemy attack VFX each time the clip activates them.

**Combat** — damage is dealt from Animation Events named `AttackHit` on the slash frames:
- Player attack clips → `Player.AttackHit()` → `OverlapBoxAll` → `EnemyHealth.TakeHit()` (once per enemy per event).
- `Enemy_Attack` / `Enemy_Attack_2` → `EnemyAttack.AttackHit()` → `Player.TakeHit()`.

Health is a hit count (`maxHits`). Player death fades via `ScreenFader` and respawns at the start position (warping Cinemachine cameras). Enemy death gives gold/EXP to `HUDUI`.

**Enemy** — `EnemyHealth` (hurt/death), `EnemyAttack` (hitbox, `IsInReach`, cooldown via `NextAttackTime`), and `EnemyAnimation`, which picks Idle/Move from Rigidbody velocity in `LateUpdate` without interrupting the states listed in its serialized `oneShotStates`; a new one-shot state must be added there, including on enemies already in the scene. AI uses Behavior Designer Pro tasks in `Scripts/AI/` (`Action`/`Conditional` subclasses). Every file touching Opsive APIs is wrapped in `#if GRAPH_DESIGNER`. The tree's branches, by priority: take damage (aborts everything below) → attack (random between the two attacks) → Attack 3 (big enemy only: parabolic projectile via `EnemyShooter`, skipped when the arc is blocked) → chase → idle/patrol. Attack range is the `EnemyAttack` hitbox, not a tree variable. The tree is built in code by `EnemyTreeBuilder` (Tools > Enemy AI > Build Behavior Tree), which relies on undocumented Behavior Designer internals (tasks wrapped in `StackedAction`/`StackedConditional`). The enemy sprite art faces left, so `EnemyAnimatorBuilder` sets `flipX`.

**Menu UI (`Scripts/UI/`)** — `TabMenuUI` owns the tabs (LB/RB or Q/E to switch, B/Esc to close, Select/Tab to toggle). Its visible part is the child named `Content` (`menuRoot`), never the `UI` object itself, which must stay active to receive the toggle. Each tab's content implements `ITabContent` (`GetFocusTarget`, `HandleBack`). `GetFocusTarget` must return `null` when the tab hasn't run `Awake` yet (the menu can start hidden). Slots derive from `SlotUI`, which adds a `Selectable` in `Awake` so mouse and gamepad share one `OnSelect`/`OnSubmit` path, and scrolls the parent `ScrollRect`. Locked slots aren't selectable; empty unlocked slots are. The reference canvas is 3840×2160. The builders convert 2000 px mockup coordinates with `X = (sx-1000)*1.92`, `Y = -(sy-562.5)*1.92 + 116.15`.

**Maps** — `Scene02Builder` and `Scene02LightingBuilder` (Tools > Map) place layers, colliders and lights from pixel coordinates measured on the reference image (6897×2315, PPU 100, map scaled 0.9). Rebuilding deletes and recreates `Scene02` or its `Lighting` child, so rebuilding the map also requires rebuilding the lighting. Scene01 is lit by the URP `Global Light 2D`; Scene02 uses Smart Lighting 2D, whose root-level `Lighting Manager 2D` darkens the whole scene, including Scene01 if it is re-enabled. `MinimapUI.worldBounds` still points to `Scene01/CameraBounds`.

**Static state** — statics (`Inventory`, `GameSettings`) are reset with `[RuntimeInitializeOnLoadMethod]`, so they stay correct if domain reload is turned off. Domain reload is currently on (`m_EnterPlayModeOptions: 0`). Keep the pattern for new statics.

**Editor builders (`Scripts/Editor/`, under `Tools/` menus)** generate scene hierarchy, animation clips and controllers in code: Menu UI (Setup Scene, Build Map/Equipment Tab, Settings, HUD…), Data import (Google Sheet → `Data/ItemData.csv` → ScriptableObjects), Enemy AI (Animator, Attack VFX, Behavior Tree), Map (Scene02, lighting), Animation (Player Dash/Death/Hurt/Jump-Fall-Land), Camera and Fonts. Builders edit existing clips in place to keep their GUIDs, which controllers and prefabs reference. When changing generated content, change the builder too so it stays in sync with the scene.
