---
name: tune
description: Inspect or tune the LIVE Unity Editor for this 2D platformer via the mcp-unity bridge — read/edit component parameters, edit player-feel stats, dump animator state machines, read the console, and capture screenshots. Use when the user wants to change gameplay feel, inspect or edit a scene object/component/animator at runtime, debug console errors, or see the running game.
---

# /tune — drive the live Unity Editor

This project is connected to Unity via **mcp-unity** (see memory `mcp-unity-tuning`). Use the `mcp__mcp-unity__*` tools plus the custom `Tools/MCP Tuning/*` menu items.

## 1. Preflight (always first)
Call `get_scene_info`.
- Returns the scene → connected, proceed.
- **Times out** → Unity isn't ticking. Tell the user: open Unity with this project and **keep its window visible (not minimized)**; the bridge auto-starts. Then retry. Don't fire calls blindly.

Under background throttling, make calls **one at a time** (the 60s timeout covers slow ticks). Don't click the Server Window's "Configure Claude Code" button — `.mcp.json` is authoritative.

## 2. Where each thing lives
- Scene objects: read resource `unity://scenes_hierarchy` (underscore!), then `get_gameobject`. Enemy = **`Enemy_Skeleton`** (`PhysicCore`, `Entity_Combat`, `Enemy_Health`); player = **`Player`** (`PlayerController`, `Player_Combat`, `Entity_Health`).
- **Player movement feel** (MaxSpeed, JumpPower, Dash*, FallAcceleration, CoyoteTime, JumpBuffer, WallJumpForce…) lives in the ScriptableObject asset **`Assets/New Player Stats.asset`** (`ScriptableStats`), NOT on a scene component (`PlayerController._stats` references it). Edit that asset's YAML directly with the Edit tool, then `recompile_scripts` / ask the user to refocus Unity. In Play mode a re-enter may be needed for it to take.
- Enemy AI numbers (moveSpeed, _attackDistance, _battleMoveSpeed, retreatVelocity, stunnedDuration…) are serialized on the `EnemySkeleton`/`Enemy` component → edit via `update_component`.

## 3. Edit a component parameter
`update_component` with `instanceId` (or `objectPath`) + `componentName` + `componentData`. Private serialized fields use their real name (e.g. `_groundCheckDist`). **Read back** with `get_gameobject` to confirm. If it was a test, **restore the original value**.

⚠️ The editor is usually in **Play mode** → edits are live but revert on stop and are NOT saved. For permanent changes: do it in Edit mode then `save_scene`, or edit the asset/`ScriptableStats` YAML.

## 4. Animator state machine
- Inspect: `execute_menu_item` → `Tools/MCP Tuning/Dump Animator (Player)` or `(Skeleton)`, then `Read` `McpCaptures/animator_<name>.txt`.
- Simple numeric tweaks (transition duration / exitTime): edit the `.controller` YAML directly.
- Structural edits (add param/state/transition): add a `[MenuItem]` helper to `Assets/Editor/McpTuningTools.cs` using `UnityEditor.Animations.AnimatorController` and invoke it via `execute_menu_item`. **Fully-qualify** `UnityEditor.Animations.AnimatorController` — the project has a clashing global class (memory `mcp-unity-quirks`).

## 5. See the game
`execute_menu_item` → `Tools/MCP Tuning/Capture Main Camera` (edit & play) or `Capture Game View (Play Mode)`, then `Read` `McpCaptures/latest_camera.png` (or `latest_gameview.png`) as an image.

## 6. Console / errors
`get_console_logs` with `logType:"error"`, `includeStackTrace:false` (saves tokens), or read `unity://logs`.
