# Today — 2026-11-30

Panel layouts finished: `docs/qa/panel-layouts/run-capture.sh` totals 208 PASS, 0 FAIL across the panel play tests; APK rebuilt (`Builds/Android/FactoryTM.apk`). QA page for #26 is built and sent (acceptance round 1 passes, `docs/qa/panel-layouts/qa.html`); the phone test (#17) remains.

Fixed the two QA defects (no-icon upgrade card, stray "$+"); 208 PASS again and APK rebuilt.

APK published as pre-release `mobile-test-3` for aj's phone test.

Phone feedback built: tap a building to open its menu, bigger outlined hotbar in front of windows; shipped as pre-release `mobile-test-4` (8 PASS, `Logs/tfpt-8.log`); ui-look.md cites updated.

---

# Today — 2026-11-24

**Today is a documentation day.** It maps to no roadmap milestone; it exists so the six-tier structure is in
place before the next piece of work starts.

## What was done

- Read the code, git history (255 commits, 2026-05-08 to 2026-07-29), the old `history/` and `docs/decisions/`
  records, `Assets/Notes/ToDo.txt` and the two open issues.
- Wrote tier 4 first (seven system docs), then the roadmap, the state page, the landing page, the decision
  log, and `CHANGELOG.md`.
- Moved `history/` and `docs/decisions/` into `docs/archive/` with a note on why; pointed `.agents/AGENTS.md`
  at the new entry point.

- Owner approved the roadmap weights and asked for a visual overhaul; M8 is now 10% (M4 12%, M5 13%).
- Owner decided: destroying the IDT ends the run (logged in Decisions.md; open work in M3).
- Built `docs/generated/roadmap-review.html` and `docs/page-style.json` so the roadmap weights can be approved.
- Unity check: a batch compile gave 0 `error CS`; a scripted play-mode run showed 0 errors, 2 engine warnings.

## 2026-11-29 — mobile edition proposal (M9)

- The owner asked for the game to run on mobile, with touch controls and a phone-friendly UI.
- I mapped every input path: 19 direct `UnityEngine.Input` calls in 8 files, and canvases at a constant pixel
  size against 800x600.
- I wrote `docs/plans/mobile-edition-proposal.html`: four choices, a six-step plan and a playable phone mockup.
  It is waiting for the owner's approval; no code was changed.
- The owner designed the build, inventory and weapon controls themselves; the page and its mockup were updated
  to match, and every new interaction was exercised in the browser.
- The owner could not place or buy in the mockup. Cause: the second tap landed on the ghost, not the map, and
  the store was a static picture. Fixed both; retested with hit-tested taps (place, line, refuse when out of
  stock, buy, place). Two page reviews' findings (15 in all) are applied.
- The owner approved the design: 1A, 3A, 4A and their own build controls (recorded in `Decisions.md`). The
  house design gate has not opened: it reads "proposal" as no stage, so it needs "Design approved: mobile edition".
- The owner sent "Design approved: mobile edition". Wrote `docs/4-systems/mobile-controls.md`, opened issues #3
  (parent, under #2) and #4–#9 (one per step), and built `docs/plans/mobile-edition-plan.html` for approval.

- The owner approved the build plan. Step 1 (#4) is built: every control goes through the Input System with
  the same keys, plus a set-mode call (commit `40c1acc`). A batch compile gave 0 errors; it has not been played.
- Step 2 (#5, UI scaling and safe area) first targeted `SampleScene`, which has no level, so play-mode
  captures showed no HUD (`GameManager.cs:85` throws). The owner spotted the wrong scene. Step 2 is retargeted
  to `RuleTileGym` and `LevelPrefab` (ledger D2). The prefab is 84 MB and the commit hook refuses it as a
  plain file, so the fit runs from a script at level load instead (ledger K1, commit `0df0c8f`). Play-mode
  screenshots at 1920x1080, 2340x1080 and with an 80 px notch show the HUD unclipped. The prefab edit is kept
  in the stash named "step2 LevelPrefab safe-area edit" and in `_to_delete/` in case LFS is approved later.
- Step 3 (#6) is built. Layered play-mode checks found the touch canvas had no raycaster (fixed, `7014865`).
  The game responds to stick and button input, and every control is the top hit at its centre, but batch
  mode would not pass a simulated touch to the UI (three tries, recorded in the handoff note).
- Step 4 (#7) is built: the owner's tap-lock, tap-place and drag-a-line rules, Rotate and Remove buttons,
  pinch zoom and tap to mine. Checked by an 11-case self-check and a play-mode run; a dragged line now faces
  the drag direction (ledger K2).
- Step 5 (#8) is built: bottom-sheet building panels, full-screen store, upgrades, pause, stats and game
  over, tap-to-move items, and tap targeting for Interact. The dialogue box now hides under full-screen panels
  (ledger K4). Hover turned out to show nothing visible, so tap only sets the same target (ledger K3).
- Step 6 (#9), first half: `RuleTileGym` leads the build list and a landscape Android APK builds (39.9 MB).
  The reimport from switching to Android touched eight assets nobody asked to change; they are stashed
  (`stash@{0}`), not committed. No phone is attached (`adb devices` lists none).
- At the owner's request ("post it"), the APK is a public GitHub pre-release, `mobile-test-1`, so they can
  install it on their phone while away from the PC. Their touch test results are pending.
- The owner's phone test (Galaxy S25) failed in two ways. Nothing replaced Space or E, so they could not mine or
  progress, and the game felt like 30 fps or lower. The fixes are a tap to advance dialogue, USE to mine
  the nearest ore, empty hotbar slots that no longer swallow taps, a non-overlapping build bar (`ed3cdd8`), and
  a 60 fps target on phones (`b322194`). A new APK built (39,930,226 bytes) and, at the owner's "yes publish", is the public pre-release `mobile-test-2`.

## What was deliberately not done

- No source code was changed.
- No playthrough was done; the acceptance checks need a person at the controls. Behaviour claims come from
  reading code, and anything not confirmed by reading is marked "not yet verified".
- Roadmap weights and the M7/M9 acceptance criteria were not invented; they are flagged for the owner.
- `docs/plain/` was not created (a later pass, `house-rules:plain-docs`).

## Surfaced, not today's job

- "Destroy the IDT = game over" is documented everywhere and built nowhere (see
  [ProjectState](../3-state/ProjectState.md)).
- Two `EventManager` subscribers never unsubscribe (`PlayerInputController`, `AudioManager`).
- `PlacementManager` and `HotbarManager` still poll `UnityEngine.Input`.
- `Assets/Scripts.zip` and `Assets/_Recovery` have not been compared with live source.

## What to do next, in order

1. **Confirm the roadmap** (weights, and the IDT game-over rule). Everything else is measured against it.
2. **Define the acceptance criteria for M7 and M9** (issues #1 and #2). Neither can be started honestly until
   a design and a device target exist.
3. **Run the M1 and M3 acceptance checks in the editor** and record a pass or fail in the state page. These
   unblock the headline number, which is 0% only because nothing has been checked.
4. **Finish M6**: unsubscribe the two leaking subscribers, move placement and hotbar to the Input System, and
   decide whether the remaining public fields are worth the scene churn.
5. **Fix the IDT game-over gap** or record the decision to drop it.
- The owner's mobile-test-2 test "works decent". They asked for a UI rework, a closer camera, and controls that hide when unused; their screenshot shows the touch controls drawn over the reactor panel. Wrote `docs/plans/mobile-ui-rework.html` with three ideas and three choices; it waits for "Design approved: mobile UI rework".
- The owner approved it as "Design approved: mobile UI rework 1B 2A 3A": the whole UI, a closer follow camera on phones, and objectives as one line (Decisions.md). Planning has started with an inventory of every UI element.
- The UI inventory is written (`docs/plans/ui-rework-inventory.md`): no shared panel-open flag, and nothing listens for mode changes. The build plan waits on the owner's answer about a new panel look.
- The owner wants a new look for everything: an old factory computer, low density, readable at a glance. Wrote `docs/plans/ui-look.html` (colour scheme, font and screen effect choices); it waits for "Design approved: factory computer look".
- The owner approved the look as "Design approved: factory computer look 1A 2A 3A" (amber, Thaleah Fat with monogram, faint scan lines). Planning the UI rework and the look as one build plan is next.
- Wrote the build plan for the UI rework and the factory computer look: seven steps, issues #11 to #17 under parent #10 (`docs/plans/ui-rework-plan.html`). It is being reviewed, then it waits for "Build plan approved: factory computer look".
- The build plan's first review found 18 problems; all are fixed, and two became choices for the owner on the page (the new-resource alert colour, and how much the panels keep).
- The owner approved the build plan as "Build plan approved: factory computer look 1B 2A": red only for failures, and panels keep all their content. The round-2 page review's 12 findings are fixed or logged. Building started with step 1 (#11).
- Step 1 (#11), the shared UI state, is built: 25 of 31 play-test checks pass; the 6 fails are the objectives box re-opening during play, which is a question for the owner. Step 4 (#14), the theme file, is being built.
- The owner chose to show the objectives box top middle, with the touch controls staying up; the change is made and waits for its play test.
- Step 1 passes all 33 play-test checks with the objectives box top middle. Step 4, the theme file, is built and its contrast check passes; the frame with screws waits on an art spec for the owner.
- Step 2 (#12) is built: the objectives are one line at the very top middle, a tap opens the full list over the objectives box, and both play tests pass.
- The owner chose the flat panel frame for now; the frame with screws moved to issue #18.
- Step 3 (#13), the phone camera, is built: 1.5 times closer on every phone, following the player inside unlocked zones, with the agreed pinch; all three play tests pass.
- Step 5 (#15), the HUD restyle, has started with a builder; the step 3 test now cites ledger D1 for the 1.5x-at-720 correction.
- Step 5 (#15), the HUD restyle, is built and its tests pass; the 24-size body text draws letters only 12-13 px tall on a 1080-tall screen, which is a question for the owner before step 6.
- The owner chose 36 for body text; the HUD now uses it, touch buttons light up in the press colour while held, and all four play tests pass.
- Step 6 (#16), the panel restyle, was started with a builder just as the usage limit was reached; its result is unchecked.

## 2026-11-29 — panel layouts, after step 6

- Step 6 (#16) was built by a builder: all seven panels themed, `Logs/ptpt-1.log` 60 of 60 (`6c7262f`, `62753aa`).
- The owner found it a recolour only ("a paint job") and asked for real layouts.
- I wrote `docs/plans/ui-panel-layouts.html` (built by `docs/plans/src/build_ui_panel_layouts.py`): terminal windows
  with bezel, title bar, status line and key-style buttons, four choices; waiting for approval. The phone test (#17)
  is on hold (ledger K17).
- A page review found 15 problems in that proposal; all are fixed and the page was rebuilt and re-sent.
- The owner asked for less empty space without purpose and for machine safety labels with drawings. Each machine window now carries an operating plate (IDT, furnace, miner), every line checked against the code; destroying the IDT is left off because it is not built yet. Choice 5 picks the plate colours.

## 2026-11-30 — panel layouts approved, build plan drafted

- The owner approved the panel layouts as 1B 2A 3A 4A 5A: building panels open as a centred window, not the docked one I suggested.
- Recorded in Decisions.md and the systems doc; issues #19 (parent) and #20 to #26 (steps) are open; #17 now waits on #19.
- The build plan page `docs/plans/ui-panel-layouts-plan.html` was approved ("Build plan approved: panel layouts").
- The plan review then found 24 problems; none changes what was approved. They are logged as deviations D1 to D7 in `docs/qa/panel-layouts/ledger.md` (screws stored in the theme, panels guarded from the old theme pass, plate colours in the theme, objectives box hidden over building windows, game-over stats reset on TRY AGAIN).
- Step 1 (#20) is built (`1417bf8`, `db63b51`): `UiWindow` and `UiKey`; `Logs/pwpt-3.log` 10 of 10, 0 compile errors, PanelThemePlayTest still 60 of 60. The screenshot shows the screws too small and, in the capture only, map sprites over the window; both go to step 3 as D8. #20 is `needs review`.
- Step 2 (#21), the safety plates, is built (`9e75025` to `f61eda7`): 12 icon PNGs, `SafetyPlate.cs`; after a look-fix round `Logs/sppt-3.log` is 42 of 42 and the IDT plate matches the approved drawing (stripe border, warning triangle, tags, dividers). #21 is `needs review`.
- A builder is on step 3 (#22), the building windows, with D3 and D8.
- Phone feedback round 2 (mobile-test-5): hotbar in front of building windows only; a touch tap on a hotbar slot selects it instead of grabbing the stack (that grab blocked placing). TFPT 11 of 11 (Logs/tfpt-10.log).
- Phone playtest diagnosis (no game code changed): a run of `TouchFlowDiagnostic` showed a hotbar tap enters Build, but one world tap places nothing (`TouchBuildGesture.cs:42-52` locks on the first tap). From code, not run: `PlayerInputController.PinchZoom` (`:51`) reads the two stick fingers as a pinch, so the outpost raid changes zoom, and `PlacementManager.cs:413` cancels a build tap while a stick is held. Fixes await the owner's go-ahead.
- Fixed (unattended): one world tap now places (`TouchBuildGesture.cs:52`; self-check TBG passes, play run buildings 2 to 3), and a pinch needs both fingers off UI (`PlayerInputController.cs` `TwoWorldTouches`) so the sticks no longer zoom or cancel a build tap. The pinch fix is compiled but not tested on the phone; the outpost raid needs a phone check. Decision logged in the ledger.
- Phone feedback round 3 (unattended): closing the store with its X left the player in the store state (`StoreUiScript.cs:368` now leaves it), and `PlayerController.Update` frees a stuck store/building state when no such panel is open. The camera letterboxed even with StretchFill (360 of 480 px tall); on touch `ZoneManager.cs` now sets crop None and a full rect, and the follow clamp uses the screen's width. Item 3 (build, then combat, frozen until use) did not reproduce in play; it is covered only by the stuck-state guard, so recheck on the phone. Logs: `Logs/tfd-run7.log`, `Logs/pcpt-6.log`.
- Phone feedback round 4 (unattended): Use now opens the IDT menu (`PlayerController.cs` Use branch), which holds STORE and SATELLITE MAP keys (`BuildingUiManager.cs` `OpenStoreFromIdt`; tutorial lock kept, objective text updated). On touch, any finger landing on open ground aims and fires there (`PlayerWeapon.cs` `TapAim`), so it works while the other thumb holds the move stick; taps on UI, ore or menu buildings are excluded. Play run `Logs/tfd-run20.log`: Use opens the IDT menu, the map key opens the store on the map tab. Tap-to-shoot is not play-tested: batch mode resets queued touches, so check it on the phone. Ledger K3.
