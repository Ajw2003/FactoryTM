# Mobile controls and phone UI

> **Status: step 1 of 6 built (2026-11-29, commit `40c1acc`).** Every control is an Input System action read
> through `PlayerInputController` (new: `PointerPosition`, `Fire`, `Reload`, `ToggleMode`, `Pause`,
> `AdvanceDialogue`, `HotbarScroll`, `HotbarSlot`, `Zoom`), plus `PlayerController.SetMode`. It compiles with
> 0 errors; the PC controls are not yet checked in play. **Step 2 built (commit `0df0c8f`):** when the level
> loads, `HudSafeArea` sets the HUD canvas match to 0.5 and moves `PlayerUi`, `HealthBar` and `HotBarContainer`
> under a full-screen `SafeArea` object sized by `SafeAreaFitter`. It is done in code because
> `LevelPrefab.prefab` is 84 MB and a plain Git file (ledger K1). Play-mode screenshots at 1920x1080 and
> 2340x1080 show nothing clipped. **Step 3 built (commits `0584495`, `7014865`):** `TouchControls.cs` creates
> `TouchControls.prefab` (its own canvas and safe area) at level load. The sticks and buttons drive gamepad
> controls (move = left stick, aim = right stick, Dodge = south, Heal = west, Reload = east, Interact =
> north); the weapon slot calls `SetMode(Combat)`. An `InputSystem.onEvent` handler shows the controls on a
> touch and hides them on mouse or keyboard input. Look no longer binds `<Pointer>/delta`, so mouse movement
> is not read as aiming. **Step 4 built (`abe6bda`, `766e375`):** `TouchBuildGesture` (plain C#, cell in,
> lock/place/line out) holds the build rules; while the touch controls show, `PlacementManager.UpdateTouch`
> feeds it and runs its output through the same `TryPlace` and `RemoveAt` the mouse uses. A dragged line
> faces the drag direction (rotation 0 right, 1 down, 2 left, 3 up) and skips blocked tiles. Rotate and
> Remove are gamepad shoulder bindings driven by a build bar shown in Build mode. **Step 5 built
> (`b4dc4ad`, `6018298`, `dad1f1f`):** building panels are bottom sheets (55% height); full-screen panels call
> `SetAsLastSibling` on open, and `DialogueManager` sets the dialogue box's alpha to 0 while one is open.
> `InventorySlot` keeps a tapped stack held until the next slot tap (touch only; mouse drag unchanged).
> Hover shows nothing visible in this game, so a tap in Combat sets the same `Hovered*` target the mouse sets
> (ledger K3). **Phone fixes (`ed3cdd8`, `b322194`):** a tap on the dialogue box advances it; USE mines
> the nearest ore node in range when nothing else is targeted (ledger K5); `InventorySlot.ClickSlot` ignores
> empty slots, which had caught stray taps and switched to Build; and `FrameRate` sets 60 fps with vSync
> off on mobile (ledger K6). The "today" section below predates steps 1 to 5. Approved design:
> [mobile-edition-proposal.html](../plans/mobile-edition-proposal.html), decision
> [2026-11-29 — Mobile edition (M9) design approved](../6-decisions/Decisions.md). Every "today" claim below is
> cited to code; every "after" claim is the plan, and moves to "today" as each step lands.

## What it owns

How the player's hands reach the game on a touchscreen: the on-screen sticks and buttons, the build gestures,
the weapon-and-ammo hotbar, tap-to-select inventory slots, and how every canvas scales to a phone screen. It
does not own what those inputs do once they arrive — that stays with
[player-and-states.md](player-and-states.md), [buildings-and-conveyors.md](buildings-and-conveyors.md) and
[inventory-slots.md](inventory-slots.md).

## How it works today

- **Two input paths.** `PlayerInputController` uses the Input System for Move, Dodge, Heal and OpenStore (E)
  ([player-and-states.md](player-and-states.md)). Nineteen other reads go straight to `UnityEngine.Input` in
  eight files: aim and fire (`PlayerWeapon.cs:89,95,115,124`), place, remove and rotate
  (`PlacementManager.cs:122,146,258,374`), hotbar keys and scroll (`HotbarManager.cs:52,62`), the mode toggle
  (`PlayerController.cs:325`), zoom (`ZoneManager.cs:199-200`), pause (`PauseManager.cs:41`), dialogue
  (`DialogueManager.cs:207`) and hover (`BuildingUiManager.cs:685,717`). None of those can take touch.
- **Inventory drag already works with a finger.** `InventorySlot` implements the pointer down, up, drag and
  end-drag handlers (`InventorySlot.cs:11`), which the Event System raises for touch as well as mouse.
- **Placing paints.** While the left button is held, `PlacementManager` places on every cell the cursor
  crosses (`PlacementManager.cs:146`).
- **The mode toggle flips.** `PlayerController.ToggleGameMode` swaps Combat and Building
  (`PlayerController.cs:355`); it has no "set to" form.
- **The game is played in `RuleTileGym.unity`, not `SampleScene`.** `RuleTileGym` holds `LevelPrefab.prefab`,
  which nests the level grid and the HUD canvas (Scale With Screen Size at 1920x1080, matched to width only).
  `SampleScene` has no level, so `GameManager.Awake` throws at `GameManager.cs:85` there; it is nonetheless the
  only scene in the build list (`ProjectSettings/EditorBuildSettings.asset:9`), which step 6 must fix before an
  Android build. `Canvas.prefab` is referenced by nothing.

## How it will work (approved design)

1. **One action map, two binding sets.** Every control above becomes an Input System action. PC bindings stay
   as they are; touch bindings come from the Input System's On-Screen Stick and On-Screen Button components
   (package `com.unity.inputsystem` 1.18.0, already installed). `PlayerInputController` is the only reader.
2. **Touch controls show only on a touchscreen** (choice 3A). The same scene runs on PC and Android.
3. **Combat:** left stick moves; right stick aims and fires past half deflection (choice 1A).
4. **Build, the owner's design:**
   - Tapping a hotbar item sets Build mode (a new set-mode call; `ToggleGameMode` stays for Tab).
   - The first tap on a tile locks a ghost there; a second tap on the same tile places it; a tap elsewhere
     moves the lock.
   - Pressing on the locked ghost and dragging places a straight line along the longer axis.
   - Rotate and Remove buttons replace R and right-click.
   - A tap on an ore node mines only in Combat mode, because in Build a tap locks a building.
5. **Weapon-and-ammo hotbar**, two slots on the left above the move stick. Weapon sets Combat; ammo calls the
   existing reload (`PlayerWeapon.Reload`, `PlayerWeapon.cs:187`).
6. **Inventory slots by tap:** tap an item to pick it up, tap a slot to put it down. Drag still works.
7. **Phone UI** (choice 4A): canvases scale with screen size at a 1920x1080 reference inside the safe area;
   building panels are bottom sheets; store, upgrades, pause and stats are full screens; touch targets are at
   least 48 px. Tapping a building or node shows the info a mouse hover shows today
   (`BuildingUiManager.cs:685,717`).

## Invariants

1. **One input reader.** After step 1, no file outside `PlayerInputController` reads input directly; a search
   of `Assets/Scripts` for `Input.Get` and `Input.mouse` finds nothing (searching for `UnityEngine.Input` would also
   match the `UnityEngine.InputSystem` imports that stay) (this is also milestone M6's check).
2. **PC behaviour does not change** when touch is added. Every step is checked on keyboard and mouse.
3. **Mode changes are explicit.** Hotbar sets Build and weapon sets Combat; nothing toggles blindly.

## Traps

- **A ghost on top of the map swallows taps.** The design mockup's first version listened only on the map
  layer, so the second tap hit the ghost and nothing was placed. In Unity the same applies to any raycast
  target over the world: the ghost and preview sprites must not block world taps.
- **Serialized field names must not change** (landing page convention); the canvas scaler change is a scene
  edit, not a renamed field.
