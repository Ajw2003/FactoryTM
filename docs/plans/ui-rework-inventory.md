# UI rework: what exists today

Inventory for the approved UI rework (Decisions.md, 2026-11-29, "Design approved: mobile UI rework 1B 2A 3A").
Gathered by reading code only; prefab internals and hover details were not read.

| UI | Built or shown at | Visible |
|---|---|---|
| Money, health hearts, ammo | `Canvas.prefab`; `AmmoUI.cs:33`; hearts `UiManager.cs:145` | Always |
| Hotbar | `HotbarUI.cs:35` | Always, empty slots included |
| Touch controls | `TouchControls.cs:35` | Touch only |
| Build bar (Rotate, Remove) | `TouchControls.cs:43-46` | Touch, Building mode |
| Building panels | `BuildingUiManager.cs:165`, `OpenPanel` :672, `IsPanelOpen` :59 | On interact |
| Store and stats | `StoreUiScript.cs:642`; `UiManager.cs:272`, stats hidden :193 | On open |
| Pause | `PauseManager.cs:190`, hidden :314 | On Esc |
| Dialogue box | `DialogueManager.cs:320`, hidden :422 | During dialogue |
| Objectives (SYS_OBJECTIVES) | `TutorialManager.cs:713` | Always |
| "New resource" alert | `BuildingUiManager.cs:101` | On discovery |
| Upgrades | `UpgradeUi.cs:63` | On open |
| Game over | `UiManager.cs:195` | On death |

Notes:
- No single "a panel is open" flag exists; each panel tracks its own state. The rework needs one.
- `PlayerModeChangedEvent` is raised at `PlayerController.cs:412` but nothing listens to it yet.
- No tooltip or standalone inventory panel was found.
