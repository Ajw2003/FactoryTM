# Decisions

A running, dated, append-mostly log of what was decided, why, and what it replaced. Newest first. An entry is
never rewritten; the only allowed edit is flipping its **Status** to `Superseded` with a pointer. Earlier
entries below were transcribed on 2026-11-24 from `history/` and `docs/decisions/` (now in
[archive](../archive/README.md)); the dates are the dates of the work, taken from git.

---

## 2026-11-30 — Panel layouts build plan approved

**Decision.** The owner replied "Build plan approved: panel layouts" to `docs/plans/ui-panel-layouts-plan.html`: seven
steps, issues #20 to #26 under #19, built one at a time because Unity locks the project (ledger K8). The approval
came while the plan's review was still running; its findings are applied during the build and logged as deviations.

**Status.** Standing.

---

## 2026-11-30 — Panel layouts approved (1B 2A 3A 4A 5A)

**Context.** Step 6 of the UI rework (issue #16, commit `6c7262f`) recoloured every panel but kept its old layout.
The owner called it "a paint job, not a redesign". The proposal `docs/plans/ui-panel-layouts.html` answered that, then
gained machine safety labels at the owner's request ("a label on a piece of machinery that tells you not to do X Y and Z").

**Decision.** The owner replied "Design approved: panel layouts 1B 2A 3A 4A 5A":
- 1B: building panels open as a centred window over a dimmed map. The docked window (1A) was not chosen.
- 2A: the store is a list on the left with the selected item's details and BUY on the right.
- 3A: a bezel with four screws, drawn by the UI from shapes.
- 4A: game over shows a red SYSTEM FAILURE heading, three run stats and TRY AGAIN.
- 5A: each machine window carries a yellow-and-black safety plate of drawn do and do-not rules.

Every panel becomes a terminal window with a title bar, a close key, a status line and outlined key-style buttons.

**Replaces.** The flat frame chosen on 2026-11-29 (entry "Flat panel frame for now"). That entry is now superseded
for the frame shape; issue #18 (hand-made frame art) stays open.

**Status.** Standing.

---

## 2026-11-29 — Body text raised from 24 to 36

**Decision.** Measured on the step 5 screenshots at 1080 tall, the monogram font at size 24 drew capital
letters 13 px tall. Asked, the owner replied "Raise to 36". `UiTheme.bodySize` is now 36 and the HUD alert
settings are at least 36; capitals now measure 15 px and the objectives line 16 px on a 1080-tall screen
(`docs/qa/factory-computer-look/step5/combat-1920x1080.png`). Every button label still fits its button
(`Logs/htpt-4.log`). Step 6 panels use the same size.

**Status.** Standing.

---

## 2026-11-29 — Flat panel frame for now; the screwed frame is issue #18

**Decision.** The metal frame with screws needs an art spec the owner approves before the art pipeline lets it
in. Asked how to proceed, the owner replied "flat frame now". Steps 5 and 6 use the flat frame colour from
`UiTheme`; the frame-with-screws sprite is deferred to issue #18.

**Status.** Superseded for the frame shape by "Panel layouts approved (1B 2A 3A 4A 5A)", 2026-11-30; issue #18 stays open.

---

## 2026-11-29 — The objectives box sits top middle and leaves the touch controls up

**Decision.** Step 1's play test showed the MISSION OBJECTIVES box re-opening during play and hiding the
touch controls, because the approved plan lists dialogue as a pop-up. Asked whether the box should hide them,
the owner replied "make the objectives appear top middle so you can have both". The box now opens top middle
and does not count as a pop-up (`DialogueManager.cs:526`, ledger K11). Step 2's one-line objectives must
share the top of the screen with it.

**Status.** Standing.

---

## 2026-11-29 — UI rework build plan approved (1B 2A)

**Decision.** The owner replied "Build plan approved: factory computer look 1B 2A" to
`docs/plans/ui-rework-plan.html`:
- 1B: red is used only for failures (low health, game over, OFFLINE errors); the new-resource alert and
  other discoveries use plain amber.
- 2A: every panel keeps all its content (detail text, fuel bar, action buttons, port status), restyled.

The owner approved before the round-2 page review finished; its findings, if any, are applied to the page
only and do not change the approved steps.

**Status.** Standing. Build starts with steps 1 (#11) and 4 (#14).

---

## 2026-11-29 — The UI rework gets its own parent issue, #10

**Decision (mine, logged as ledger K6).** The UI rework and the factory computer look are built under a new
parent issue, #10, with steps #11 to #17. This replaces the line in "UI rework design approved (1B 2A 3A)"
below that called the rework "the UI/UX overhaul in issue #1, milestone M7".

**Why.** Issue #1 and roadmap M7 also aim for diegetic UI, meaning information shown on the machines
themselves. This rework restyles floating panels, so it does not finish that aim; #1 stays open for it.

**Status.** Standing. Undo: move #11 to #17 under #1.

---

## 2026-11-29 — Factory computer look approved (1A 2A 3A)

**Decision.** The owner replied "Design approved: factory computer look 1A 2A 3A" to
[`docs/plans/ui-look.html`](../plans/ui-look.html): the amber terminal scheme (amber on near-black, in a metal
frame), Thaleah Fat for headings with monogram for body text, and faint scan lines with a soft glow on headings
only. With the UI rework (1B 2A 3A), this is one feature: it is planned and built together, on PC and phone.

**Status.** Standing.

## 2026-11-29 — The UI rework includes a new look

**Context.** I asked whether "whole UI" (choice 1B) meant a new look as well. The owner replied: "new look
for everything with better readability, keeping low density easy to read at a glance as the priority and the
look of an old factory computer".

**Decision.** Every screen gets a new look. Reading at a glance comes first, with few things on screen at a
time, and the style is an old factory computer. This replaces my assumption in the entry below that the
panels keep their current look. [`docs/plans/ui-look.html`](../plans/ui-look.html) offers the colour scheme,
the font and the strength of the screen effect as choices.

**Review findings carried into the build plan.** These come from the review of the UI rework proposal page.
- The camera's size comes from a PixelPerfectCamera (32 pixels per unit, 960x540 reference), which zooms only
  in whole steps. "1.5 times closer" is exact on a 1080-pixel-tall screen such as the S25; on a 720-pixel-tall
  phone the nearest step is 2 times.
- Movement blocks steps near the screen edge (`PlayerMoveState.cs:64-85`). A follow camera must replace that
  with a check against the zone boundary.
- In Build mode the WEAPON button is the only touch way back to Combat (`TouchControls.cs:34`), so it must
  stay visible there, and so must USE.

**Status.** Standing.

## 2026-11-29 — UI rework design approved (1B 2A 3A)

**Context.** After testing `mobile-test-2` the owner said it "works decent", but asked for a UI rework, a
closer camera, and for the UI not in use to be hidden. [`docs/plans/mobile-ui-rework.html`](../plans/mobile-ui-rework.html)
proposed three ideas: panels take over the screen, only the mode's own controls show, and a closer camera
that follows the player. It also asked three questions.

**Decision.** The owner replied "Design approved: mobile UI rework 1B 2A 3A":
- 1B: the rework covers the whole UI, on PC and on the phone, not the phone alone. This is the UI/UX
  overhaul in issue #1, milestone M7.
- 2A: on a phone the camera is about 1.5 times closer and follows the player; a pinch zooms back out to the
  whole zone.
- 3A: the objectives list shrinks to one line, and a tap opens it.

**Assumption (mine, logged).** "Whole UI" means the approved ideas apply to every screen: panels readable
and on top, unused UI hidden, and the objectives as one line. It does not mean a new art style; that stays
with M8. The closer camera is for phones only, because choice 2 asked how close the camera should be "on a
phone".

**Status.** Standing; partly superseded by "The UI rework gets its own parent issue, #10" above, which moves the rework off issue #1.

## 2026-11-29 — Mobile edition build plan approved

**Context.** [`docs/plans/mobile-edition-plan.html`](../plans/mobile-edition-plan.html) set out six steps, issues
#4–#9 under parent #3, after one review round (seven findings applied).

**Decision.** The owner replied "Build plan approved: mobile edition". Build starts with step 1 (#4, move every
control onto the Input System) on a new branch `AjsAgent/mobile-input-system`, cut from `AjsAgent/project-docs`.
The branch is made in the main checkout, not a separate worktree: a fresh worktree has no Unity `Library`
folder, and re-importing it costs a full asset import on a drive with about 30 GB free.

**Why.** Approved by the owner. Hover info on tap (added to step 5 in review) was my call, logged here.

**Status.** Standing.

## 2026-11-29 — Mobile edition (M9) design approved

**Context.** The owner reviewed [`docs/plans/mobile-edition-proposal.html`](../plans/mobile-edition-proposal.html)
and replied "Mobile proposal approved 1A 3A 4A with my build design".

**Decision.** Twin-stick aim and fire (1A); one game that shows touch controls when a touchscreen is in use (3A);
bottom-sheet building panels and full-screen menus with 48 px touch targets (4A). Building, inventory and weapons
follow the owner's design: a hotbar tap enters Build, tap to lock, tap again to place, drag from the lock for a
line, a weapon-and-ammo hotbar (weapon sets Combat, ammo reloads), and tap-to-select inventory slots. The four
assumptions stand: Android only, landscape only, 60 fps on a 2021 mid-range phone, branch from
`AjsAgent/project-docs`. The weapon-and-ammo bar goes on the left, as the page proposed, since the owner did not
ask for the right.

**Why.** Chosen by the owner from the proposal page.

**Status.** Standing. Supersedes the "Proposed" entry below.

## 2026-11-29 — Mobile edition (M9) proposal drafted, waiting for approval

**Context.** The owner asked for FactoryTM to run on mobile with touch controls and a redesigned UI. Input is
split: `PlayerInputController` uses the Input System, while 19 calls in 8 files read `UnityEngine.Input`
directly (aim, fire, place, rotate, hotbar, zoom, pause, dialogue). The `SampleScene` canvases use a constant
pixel size against an 800x600 reference.

**Decision.** None yet. [`docs/plans/mobile-edition-proposal.html`](../plans/mobile-edition-proposal.html) asks
four questions (aim and fire, building placement, one app or two, panel style) and proposes a six-step plan.
It also states four assumptions: Android only, landscape only, 60 fps on a 2021 mid-range phone, and branching
from `AjsAgent/project-docs`.

**Why.** Each choice changes how the game plays or looks, so the owner picks. Routing every control through
the Input System also closes the M6 check "no use of `UnityEngine.Input`".

**Status.** Superseded by [2026-11-29 — Mobile edition (M9) design approved](#2026-11-29--mobile-edition-m9-design-approved).

**Update 2026-11-29.** The owner replaced choice 2 with their own design. Selecting a hotbar item turns on
Build mode. One tap locks a building in place, a second tap confirms it, and pressing and dragging from the lock
places a line. A second two-slot hotbar holds the weapon (tapping it switches to Combat) and the ammo (tapping
it reloads). Inventory slots are selected by tapping. The page and its mockup now follow this; choices 1, 3 and
4 are still open.

## 2026-11-24 — Adopt the six-tier documentation structure

**Context.** The repo had two overlapping record sets (`history/` and `docs/decisions/`) plus a rules file for
a different assistant (`.agents/AGENTS.md`) that told agents to read `docs/decisions/project_summary.md` first.
None said where the project stood against a definition of done.

**Decision.** Create `docs/1-landing` … `docs/6-decisions`, move the old records to `docs/archive/`, and point
`.agents/AGENTS.md` at `docs/1-landing/README.md`.

**Why.** One entry point, one place for state, and a log that only grows. Old files were moved, not deleted,
so links from commit messages and notes still lead somewhere.

**Status.** Standing.

## 2026-11-24 — Roadmap weights approved; M8 becomes the visual overhaul at 10%

**Context.** The owner reviewed the draft weights and approved them, then asked for a visual overhaul: connected
textures and layers working on everything, and sprites at a similar level of detail.

**Decision.** Fold the overhaul into M8 (now "Visual overhaul and feedback") at 10%, taking 3 points from M4 (12%)
and 2 from M5 (13%). All other weights stand. "Similarly detailed" still needs a style sheet from the owner.

**Why.** Chosen from three options; folding keeps the milestone count at nine and leaves the UI (M7) and
mobile (M9) weights unchanged.

**Status.** Standing. Supersedes the weights in [2026-11-24 — Roadmap weights and acceptance criteria drafted, not confirmed](#2026-11-24--roadmap-weights-and-acceptance-criteria-drafted-not-confirmed).

## 2026-11-24 — Destroying the IDT ends the run

**Context.** Old notes say it; the code ends the game only when the player dies (`ShowGameOver` has one caller).

**Decision.** The rule stays and is to be built. It is open work inside milestone M3.

**Why.** Chosen by the project owner when reviewing the roadmap.

**Status.** Standing.

## 2026-11-24 — Roadmap weights and acceptance criteria drafted, not confirmed

**Context.** Tier 2 needs a definition of done; the repo had a to-do list but no acceptance tests.

**Decision.** Draft nine milestones with proposed weights; mark M7 and M9 acceptance as "not yet defined by the
owner".

**Why.** Inventing precise criteria would be guessing. The weights are proposals; changing them is a Tier 2
change and gets its own entry here.

**Status.** Superseded by [2026-11-24 — Roadmap weights approved; M8 becomes the visual overhaul at 10%](#2026-11-24--roadmap-weights-approved-m8-becomes-the-visual-overhaul-at-10) on 2026-11-24.

## 2026-07-25 — Manager state is encapsulated with `[SerializeField] private` plus getters

**Context.** After the player/building pass, 11 more clusters of hard references were audited again from
scratch. Only three real cross-subsystem writes existed (all into `DayNightManager`); the rest were reads.

**Decision.** Writes get methods (`SetTutorialActive`, `SetTimeRemaining`, `AddRaidEnemyReduction`,
`MarkOutpostCleared`…); polling reads get a PascalCase getter over a `[SerializeField] private` field that keeps
its exact old name. Nine already-PascalCase public fields (`MainTileMap`, `ActiveEnemies`, `Plates`, …) were
left public.

**Why.** Keeping the field name keeps every scene and prefab key valid; `Gamemanager.prefab` alone holds
`minPatchSize: 6` / `maxPatchSize: 12` against code defaults of 3 / 7, which an auto-property would have
silently dropped. The nine fields need `[FormerlySerializedAs]` and a scene rewrite, so they were deferred.

**Status.** Standing.

## 2026-07-25 — Events announce changes; they do not replace polling reads

**Context.** A full audit found player health read or written from 30+ sites, plus four events that were
subscribed to but never published.

**Decision.** Use `EventManager` for "notify me when X changed" (player health, ammo, mode; building damaged
and died). Keep polling reads (turret checking `IsAlive`, tile size in per-frame maths) as tightened properties.
Delete the four subscribed-but-never-published events rather than wire them up. `BuildingLogic.Health` is
`{ get; protected set; }` because three subclasses assign it in `Setup`. Events are an additional channel: the
existing `BuildingManager.NotifyBuildingDamaged()` and `outpost.RemoveBuilding(this)` calls stay.

**Why.** An event wrapped around a per-frame poll adds cost and no decoupling. Auto-property conversion of
`maxHealth`, `ammoReserve` and `canDodgeRoll` would have shipped a locked dodge-roll and 90 starting ammo,
because `Player.prefab` stores `canDodgeRoll: 1` and `ammoReserve: 120`.

**Status.** Standing. Detail: [event-system.md](../4-systems/event-system.md).

## 2026-07-23 — Grass/dirt blending uses a cross-tilemap auto-tiler

**Context.** Unity's `RuleTile` only inspects neighbours on the tilemap it is painted on, so it cannot read a
base layer and paint a different overlay layer.

**Decision.** `GrassDirtBlender` reads the base tilemap (tile present = grass) and paints one of five blend
pieces, rotated, onto a separate overlay tilemap; `GrassDirtBlendController` wires it to the scene.

**Why.** Needed two tilemaps working together; `RuleTile` cannot. One art piece (`GrassRightInner`) was visually
unusable, so edge variant B defaults to the same asset as variant A.

**Status.** Standing.

## 2026-07-22 — All items move to the `ItemData` / `InventorySlot` model

**Context.** Resources were a `ResourceType` dictionary on the UI; buildings had their own storage shapes.

**Decision.** Every item, including buildings, is an `ItemData` with a `specificItemType`. Player, hotbar and every
building's input/output hold stacks in `InventorySlot`s; buildings create their slots through
`BuildingSlotFactory`. Left click takes one, right click takes the stack; the grabbed stack follows the mouse
immediately on a top-level `DragLayer`.

**Why.** One transfer path for every pair of containers instead of one per building. Commits `aa674ab` →
`4159da9`. Detail: [inventory-slots.md](../4-systems/inventory-slots.md).

**Status.** Standing. Supersedes the Chest-as-dictionary design below.

## 2026-07-20 — Buildings have ports: one input, one opposite output (IDT: four inputs)

**Context.** Belts could only deliver to a hard-coded list of building types; Miner, Chest, Turret and Wall
were unreachable.

**Decision.** `BuildingLogic.CanAcceptInputFrom(direction)` is the single contract belts query. The IDT accepts
from all four sides; Furnace, Miner and Chest have one input and one output directly opposite and rotate with
the building; Turret and Wall deliberately get none.

**Why.** Giving turrets and walls fake ports "would have been more confusing than helpful" (turret ammo is a
separate system). Port arrows are procedural triangles, the same technique as the crack overlay.

**Status.** Standing.

## 2026-07-20 — Chest stores counts, not belt objects

**Context.** The first Chest kept deactivated pooled belt items in a queue.

**Decision.** Move to counted stacks that are deposited and withdrawn by drag, releasing a new pooled item
onto the belt when output is needed.

**Why.** Holding hidden pooled objects relied on `OnDisable` side effects and could not be resolved to a prefab
for raw ore.

**Status.** Superseded by [2026-07-22 — All items move to the ItemData / InventorySlot model](#2026-07-22--all-items-move-to-the-itemdata--inventoryslot-model) on 2026-07-22.

## 2026-07-20 — Break the tutorial stack overflow by assigning state before `Exit()`

**Context.** After the "defend first raid" step the game crashed: `Exit()` re-entered `ChangeState`, which
still saw the old state as current.

**Decision.** `BaseStateMachine.ChangeState` sets `CurrentState = newState` before calling `oldState.Exit()`.
Separately, the objective text is refreshed by a dirty flag in `Update`, not synchronously in the inventory and
currency handlers.

**Why.** Prevents unbounded recursion in both loops. Detail: [player-and-states.md](../4-systems/player-and-states.md),
[tutorial.md](../4-systems/tutorial.md).

**Status.** Standing.

## 2026-07-20 — Replace unsupported glyphs rather than add them to the font

**Context.** `█` and `▼` do not exist in the `monogram SDF` font; Unity logged a warning every frame.

**Decision.** Use `#` for the dialogue cursor and `v` for the intake arrow.

**Why.** Smallest fix; no font rebuild.

**Status.** Standing.

## 2026-06-26 — Floating text through a pooled singleton with ScriptableObject settings

**Context.** Damage numbers and pop-ups spawned ad hoc caused allocation spikes.

**Decision.** `FloatingTextManager` spawns pooled text configured by `FloatingTextSettings` assets under
`Resources/FloatingTextSettings`.

**Why.** Part of the pooling pass that introduced `ObjectPoolManager` for projectiles, floating text and items
(`7df4ab2`; see [object-pooling.md](../4-systems/object-pooling.md)). Floating text migration: `a4ab777`.

**Status.** Standing.

## 2026-06-25 — Fuel and ammo limit automation; each building gets its own panel

**Context.** Automation produced unlimited output, and every building shared one generic panel.

**Decision.** Miners and furnaces consume fuel; turrets consume ammo; each building type has a bespoke panel
opened with `E`; the player is frozen by `PlayerBuildingUiState` while one is open; enemy outposts and raids
do not occur during the tutorial.

**Why.** Operating costs stop passive infinite income; bespoke panels show fuel, queues and ammo where they matter.
Commits `299a992` (2026-06-25, bespoke panels) and `0872918` (2026-06-26, tutorial as states); the fuel and
ammo limits were part of the same session's work, with no single commit named in the old notes.

**Status.** Standing. (The 2026-07-20 port work later changed how items reach these panels.)

## 2026-06-24 — Map expansion by zones, with Control-scroll zoom

**Context.** The map was static.

**Decision.** The world is split into unlockable zones (default 30×15 tiles); unlocking costs money and
increases per zone; with four zones in a square, Control+scroll zooms out to a bird's-eye view.

**Why.** Gives scale and exploration. Commits `40a65fb`, `e4098b9`.

**Status.** Standing.

## 2026-06-24 — Enemy buildings use `BuildingData` ScriptableObjects; damage shown as cracks

**Context.** Enemy outposts were built from runtime values; combat had no feedback on structures.

**Decision.** Enemy turrets and spawners use the same `BuildingData` assets as player buildings. Buildings show
a procedural crack overlay that grows as health falls below 75%, 50%, 25%.

**Why.** Designers can tune enemies in the Inspector; the crack overlay avoids a health bar on every building.
Commits `45c3ab8`, `be5cf7d`.

**Status.** Standing.

## 2026-06-10 — Use the new Input System and remove mass-imported scripts

**Context.** A mass import of scripts from other projects brought in a large amount of unused code.

**Decision.** Refactor to the Input System and delete what was unused.

**Why.** Commit `refactor codebase to use new input system and remove a vast amount of unused scripts`.

**Status.** Standing, but `PlacementManager` and `HotbarManager` still poll `UnityEngine.Input`
(see [ProjectState](../3-state/ProjectState.md)).

## 2026-05-10 — A central `BuildingManager` ticks buildings; items do not move themselves

**Context.** Early belts and miners acted independently.

**Decision.** Items and transport are dictionary-driven and a central building manager fires commands each
frame, rather than each item running its own logic.

**Why.** Recorded in the commit message `rework logic to use dictionary based item spawning, selling and transport
and have a central building manager that fires commands rather than the items themselves`.

**Status.** Standing. Detail: [buildings-and-conveyors.md](../4-systems/buildings-and-conveyors.md).
