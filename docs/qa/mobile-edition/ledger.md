# Design review loop: deviations and parked decisions

Every change from the approved build plan, and every question parked instead of asked. Each row says what the plan said, what was done, why, and how to undo it. aj reviews this on the QA page.

## Choices

| # | Step | Choice made | Assumption | Why | How to undo |
|---|---|---|---|---|---|
| K1 | 2 | Apply the HUD safe-area wrapper and the 0.5 scaler match in a runtime script, and leave LevelPrefab.prefab unchanged | aj would rather not move an 84 MB prefab into Git LFS without being asked; the commit hook refuses it as a plain file | This is reversible and needs no change to how the repo stores files; the prefab edit was proven in play but cannot be committed | Delete the runtime script and apply the prefab edit with Assets/Editor/HudPrefabFit.cs after approving LFS for the prefab |
| K2 | 4 | A dragged line of buildings faces the drag direction (right, left, up or down); a single tap-placed building keeps the Rotate button's rotation | The owner's 'drag to place conveyors in a line' means belts that carry items along the line | Belts facing an old rotation would not carry anything along the line the player drew | Remove the rotation set in PlacementManager's line placement |
| K3 | 5 | A tap on a building or node in Combat sets the same hover target the mouse sets; the Interact button then opens that building's panel. No new info panel. | The plan's 'show the info a hover shows' meant reaching what hover reaches; hover shows nothing visible today (its only readers are PlayerController.cs:228, :259 and BuildingUiManager.cs:703) | Building a new info panel would add a feature nobody asked for | Add an info panel driven by HoveredBuilding and HoveredNode |
| K4 | 5 | Hide the mission and tutorial dialogue box while a full-screen panel (store, upgrades, pause, stats, game over) is open, and show it again when the panel closes | The dialogue box sits on its own canvas above the panels and covers their buttons | Raising the panels above it failed in testing; hiding is the smallest change and loses no text | Remove the hide and show calls in the panel open and close code |
| K5 | 6 | On touch, USE mines the nearest ore node in reach when nothing else is targeted, besides tap-on-node mining; tapping the dialogue box replaces Space | The owner's phone test found no way to mine or advance dialogue; a button that mines is easier with a thumb on the move stick | Phone players need both without a keyboard; tap-on-node alone is fiddly | Remove the nearest-node fallback from the USE handler |
| K6 | 6 | On phones, set vSyncCount 0 and targetFrameRate 60 at startup; PC frame pacing unchanged | The owner wants a steady 60 fps on a Galaxy S25; nothing in the project sets a frame rate, so Android's 30 fps default applies | The owner reported it feels like 30 fps or lower | Delete the frame-rate bootstrap |

## Deviations

| # | Step | The plan said | What was done | Why | How to undo |
|---|---|---|---|---|---|
| D1 | Step 1 (#4) | multi-file work runs in an isolated worktree | built in the main checkout on branch AjsAgent/mobile-input-system | a new worktree has no Unity Library folder and needs a full asset re-import; about 30 GB is free on the drive | move the branch into a worktree once the Library cost is acceptable |
| D2 | 2 (#5) | Scale the SampleScene canvas to 1920x1080 and fit the safe area | Retargeted to the real game scene, RuleTileGym, whose HUD canvas lives in LevelPrefab; the SampleScene edits (a862337) stay but do not affect play | SampleScene has no BuildingTilemap, so GameManager.Awake throws at line 85 and no HUD is built; the owner's last fix (2e87a28) was made in RuleTileGym, which holds LevelPrefab and LevelGrid | git revert the step 2 commits on AjsAgent/mobile-input-system |

## Parked decisions

| # | Step | Question | Default taken for now | What it affects | How to answer |
|---|---|---|---|---|---|
