---
name: add-state
description: Add a new state to the hand-rolled finite state machine (Player or Enemy) in this Unity 2D platformer, following the project's established pattern. Use when adding a new player ability or enemy behavior that needs its own state.
---

# /add-state — add an FSM state

Follow the project's state pattern (see `CLAUDE.md` → "Adding a new state"). Decide Player vs Enemy family first. Remember: Player movement uses `PlayerController` (`core`), Enemy movement uses `PhysicCore` (`Core`) — they are separate implementations.

## Steps

1. **Create the state class** in the matching folder:
   - Player → `Assets/Code/PlayerState/Player_XxxState.cs` extending `PlayerState`.
   - Enemy → `Assets/Code/Enemy/Enemy_XxxState.cs` extending `EnemyState`.
   The constructor passes `stateName` to base — **`stateName` IS the Animator bool parameter name** (reuse an existing one if the state shares it, e.g. `"Grounded"` / `"Jump"`). Override `Enter` / `HandleInput` / `LogicUpdate` / `PhysicsUpdate` / `Exit` as needed. Drive movement via `core` / `Core`. Poll `triggerCalled` to react to animation-clip events.

2. **Register it** in the owner's `Awake`:
   - Player: add a `public Player_XxxState xxxState { get; private set; }` field in `Player.cs` + `xxxState = new Player_XxxState(this, stateMachine, "<AnimParam>");`.
   - Enemy: add the field in `Enemy.cs` + construct it in `EnemySkeleton.cs` `Awake`.

3. **Animator wiring** (the `.controller`): add the bool parameter (or reuse) and the clip + transitions.
   - Inspect the current graph first via `/tune` → Dump Animator.
   - Structural edits: prefer a `[MenuItem]` helper in `Assets/Editor/McpTuningTools.cs` (fully-qualify `UnityEditor.Animations.AnimatorController`!) invoked via `execute_menu_item`, or guide the user to do it in the Animator window. If the state must react to an animation moment, add a `CurrentStateTrigger` / `AttackTrigger` event on the clip.

4. **Transition in**: from another state's `HandleInput` / `LogicUpdate`, call `stateMachine.ChangeState(player.xxxState)` (or the enemy equivalent) under the triggering condition. Make sure there's also a way back out.

5. **Compile & check**: `mcp__mcp-unity__recompile_scripts`, then `get_console_logs` (`logType:"error"`) to confirm it's clean. Optionally use `/tune` to screenshot it in action.
