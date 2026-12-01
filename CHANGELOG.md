# Changelog

What changed in this repo, newest first. One line per change: plain words first, exact detail after.
No releases or tags exist yet; history before 2026-11-24 is summarised from `git log` (255 commits).

## Unreleased
- Published the tap-to-shoot and IDT menu APK as GitHub prerelease `phone-build-2026-11-30-d`.
- The APK with tap-to-shoot and the IDT menu built successfully (`Builds/Android/FactoryTM.apk`, 39,993,032 bytes, `Logs/apk-8.log`); waiting on a yes to publish it.
- Started a new APK build with tap-to-shoot and the IDT menu (`Logs/apk-8.log`); not yet published.
- Moved code line references in the systems docs after the tap-to-shoot and IDT menu change; docs only.
- Use now opens the IDT menu, with STORE and SATELLITE MAP keys inside it, and on touch a finger on open ground aims and shoots there (taps on ore or buildings keep their old meaning). Play run: Use opens the IDT menu, the map key opens the store on the map tab; tap-to-shoot compiles but is untested (batch cannot hold a real touch).
- Published the APK with the store-freeze and full-screen fixes as GitHub prerelease `phone-build-2026-11-30-c`.
- Moved code line references in the systems docs after the freeze fixes and started a new APK build (`Logs/apk-7.log`); docs only.
- Closing the store or a building window now frees the player at once (no second press of use), and on touch the camera fills the whole screen instead of leaving black bars. Play checks: store X leaves the store state, a stuck building state is freed, camera 640x480 of 640x480, phone-camera test 0 fails. Build then combat did not reproduce the freeze (state stayed idle), so item 3 is covered by the stuck-state guard only.
- Published the new APK as a GitHub prerelease, `phone-build-2026-11-30-b`, so it can be downloaded on the phone.
- Built a new Android APK with the one-tap build and stick-zoom fixes (`Builds/Android/FactoryTM.apk`, 39,995,932 bytes, log `Logs/apk-6.log`).
- Moved a code line reference in the player-and-states doc after the pinch fix (`PlayerInputController.cs:123-168`); docs only.
- Touch building now places on the first world tap, and holding both sticks no longer zooms the camera or cancels a build tap (a pinch needs two fingers off the UI). Gesture self-check 10 of 10 pass; the pinch change is compile-checked only.
- Added a throwaway touch-flow diagnostic (`Assets/Editor/TouchFlowDiagnostic.cs`) that showed one tap on a fresh cell places nothing (the first tap only locks a ghost) and that the dialogue box covers the bottom taps; no game code changed.

- Phone feedback round 2: the hotbar now sits in front of building windows only (the store and other windows cover it again), and on a phone a tap on a hotbar slot selects it instead of picking up the stack, which had emptied the slot and blocked placing until you switched modes (`HotbarUI.cs`, `InventorySlot.cs`, `TouchFixesPlayTest` 11 of 11, `Logs/tfpt-10.log`).
- Game over shows a failure report: a red SYSTEM FAILURE heading, days survived, ore mined and money earned, and a TRY AGAIN key that reloads the run with those three stats back at 0; stats leaders now sit on the label line (`UiManager.BuildFailureReport`, `Assets/Editor/GameOverPlayTest.cs`, `Logs/gopt-1.log`, `docs/qa/panel-layouts/step6/`).
- Pause, stats, upgrades and the MISSION OBJECTIVES box are terminal windows: pause keys in a small window with a close key that resumes, stats as five rows with dotted leaders, up to three upgrade cards each with an INSTALL key, and the objectives box dark instead of solid amber (`PauseManager.cs`, `StatsUiScript.cs`, `UpgradeUi.cs`, `DialogueManager.cs`, `WindowsStep5PlayTest.cs`; issue #24); also removed the unused `AddHoverToNavButton`.
- The store opens as a centred window with four rows per page and prices, a detail pane with a BUY key on the right, full-size `<` `>` page keys, and the console shrunk to the status line (`StoreUiScript.cs`, `UpgradeShopItem.cs`, issue #23); `StoreWindowPlayTest` checks select, buy, page turn, key height and close, and `BuildingWindowPlayTest` now checks the dim.
- The IDT, furnace, miner and chest panels now open as a centred window over a dimmed map, with square slots, the furnace bar between FUEL and OUTPUT, and each machine's safety plate; the objectives box hides while one is open (`BuildingUiManager.cs`, `DialogueManager.cs`, `BuildingWindowPlayTest` 102 pass, issue #22).

- Safety plates now match the approved drawing: hazard-stripe border, warning triangle in the band, bigger pictograms next to the tick or cross tag, and divider lines (`SafetyPlate.cs`, icons `stripe.png` and `warn.png`, `SafetyPlatePlayTest` 42 pass, issue #21).

- Adds the yellow safety plates for the IDT, furnace and miner (not shown in the game yet): tick and cross rows with drawn pictograms and the approved wording (`SafetyPlate.cs`, ten PNGs in `Assets/Resources/UiIcons/`, four theme fields `plateYellow`, `plateInk`, `okGreen`, `plateTextSize` 26, `SafetyPlatePlayTest` 27 pass, issue #21).

- Adds the shared panel window and key buttons (nothing uses them yet): a metal bezel with screws, title bar, close key, status line and scan lines, plus outlined terminal keys (`UiWindow.cs`, `UiTheme.screwSprite`, `PanelWindowPlayTest`, issue #20).

- Records seven build-plan corrections from the plan review as deviations D1 to D7: screws stored in the theme so phone builds get them, panels protected from the old theme pass, plate colours added to the theme, the objectives box hidden over building windows, and game-over stats reset on TRY AGAIN so they show one run (`docs/qa/panel-layouts/ledger.md`).

- Records the owner's approval of the panel layouts (1B 2A 3A 4A 5A) and drafts their seven-step build plan as issues #19 to #26 (`docs/6-decisions/Decisions.md`, `docs/4-systems/ui-look.md` item 7, `docs/plans/ui-panel-layouts-plan.html`).

- Tightens the panel layouts page wording: the label font size is stated exactly (26 at 1080) and the summary is split into two sentences.

- Adds safety labels to the panel layouts proposal at the owner's request: each machine window (IDT, furnace, miner) carries a yellow-and-black operating plate with drawn do and do-not rules, filling the space that was empty; a fifth choice picks the plate colours (`docs/plans/src/build_ui_panel_layouts.py`, facts from `InterDimensionalTransporter.cs`, `Furnace.cs`, `Miner.cs`).

- Checks the panel layouts page at phone width: it fits 375 px in light and dark (headless Chrome, 375 px frame).

- Updates the branch handoff note with the reviewed panel layouts proposal and what is still unverified (`docs/5-today/handoff-AjsAgent-mobile-input-system.md`).

- Fixes the panel layouts proposal after review: 15 findings applied, among them the issue #18 claim, additions now named, real store and dialogue text, full-size page keys, and the reversal of the flat-frame choice stated (`docs/plans/src/build_ui_panel_layouts.py`).

- Proposes real panel layouts after the owner found step 6 a recolour only: terminal windows with bezel, title bar, status line and key-style buttons, with four choices (`docs/plans/ui-panel-layouts.html`, built by `docs/plans/src/build_ui_panel_layouts.py`).

- Restyles every panel and full screen from the theme (step 6): building, store, stats, upgrades, pause, dialogue and game over are amber on near-black with a flat frame, amber button bars and no green; panel play test 60 of 60 (`HudTheme.Panel`, `Assets/Editor/PanelThemePlayTest.cs`, `Logs/ptpt-1.log`, `docs/qa/factory-computer-look/step6/`).

- Raises body text to 36 at the owner's request and adds the press colour to touch buttons; HUD test 24 of 24 and steps 1 to 3 still pass (`UiTheme.asset`, `PressTint.cs`, `HudTheme.cs`, `Logs/htpt-4.log`).

- Measures the restyled HUD on its screenshots: body text at font size 24 draws letters 12-13 px tall on a 1080-tall screen; the size question goes to the owner before step 6 (`docs/qa/factory-computer-look/step5/`).

- Restyles the HUD (money, ammo, amber hearts, stamina, hotbar, touch sticks and buttons, build bar, objectives line) and every general alert from the theme (step 5): alerts take `isFailure` instead of a colour, red only for the two OFFLINE failures, all other alerts amber; the HUD play test passes (`Assets/Scripts/Ui/HudTheme.cs`, `Assets/Editor/HudThemePlayTest.cs`, `Logs/htpt-2.log`, ledger K3, K5, K9).

- Finishes the phone camera (step 3): 1.5 times closer on every phone, following the player inside unlocked zones, pinch between the close view and the whole zone; the camera test passes 12 of 12 and steps 1 and 2 still pass (`Assets/Editor/PhoneCameraPlayTest.cs`, `Logs/pcpt-4.log`, ledger D1, K13 and K14).

- Records the owner's choice of a flat panel frame for now and opens issue #18 for the frame with screws (`Decisions.md`).

- Fixes the open objectives list drawing under the objectives box: the strip moves to the top of the draw order each frame while open; both play tests pass and the screenshot shows the list (`TutorialManager.cs`, `Logs/olpt-14.log`, `Logs/uspt-play4.log`); updates shifted line references in `tutorial.md`, `event-system.md` and `ui-look.md`.

- Shrinks the objectives to one tappable line at the top middle with the objectives box moved 60 px below it (issue #12, ledger K12); play test `Assets/Editor/ObjectivesLinePlayTest.cs` passes, but its open-list screenshot shows only the header, so the open list is not confirmed visible (`TutorialManager.cs`, `DialogueManager.cs`).

- Confirms the objectives box change: the step 1 play test passes 33 of 33 (`Logs/uspt-play3.log`); notes that step 4's theme files were committed inside `fa38942`, and fixes a line reference in `docs/4-systems/ui-look.md`.

- Shows the MISSION OBJECTIVES box at the top middle of the screen and keeps the touch controls up beside it, at the owner's request; not yet play-tested (`DialogueManager.cs`, `Assets/Editor/UiStatePlayTest.cs`, ledger K11).

- Adds the factory computer theme asset (`UiTheme`: amber colours, fonts, sizes, scan-line settings) with a contrast self-check and a play-mode test panel; the frame sprite is still missing, and no screen uses the theme yet (`UiTheme.cs`, `UiThemeSelfCheck.cs`, issue #14).

- Makes the step 1 play test close the objectives box first and test the dialogue box as a panel: 25 of 31 checks pass, and the 6 fails are the objectives box re-opening during play, a question for the owner (`Assets/Editor/UiStatePlayTest.cs`, `Logs/uspt-play2.log`, ledger K11); re-stamps the build plan page with the viewport line inside the review hash (`docs/plans/ui-rework-plan.html`).

- Applies the second review of the UI rework build plan: non-failure alerts are plain amber (ledger K9), the page states the owner's choices, and choice names now say which page they come from (`docs/plans/ui-rework-plan.html`, `docs/4-systems/ui-look.md`).

- Adds one shared UI state (`UiState`) that every pop-up panel reports to; touch controls hide while a panel is open and show per mode, and empty hotbar slots hide (`UiState.cs`, `TouchControls.cs`, `HotbarUI.cs`, issue #11).

- Records the owner's approval of the UI rework build plan with choices 1B (red only for failures) and 2A (panels keep all content) (`Decisions.md`, issues #15 and #16).

- Fixes the UI rework build plan after its first review: 24 px text and a 56 px close button, every alert and the stamina line restyled, testable done-when lines, and two new choices for the owner; the plan pages use a sans-serif body font again (`docs/plans/ui-rework-plan.html`, `docs/page-style.json`, issues #11 to #17).
- Adds the seven-step build plan for the UI rework and the factory computer look, the look's system doc, and its choices ledger; opens issues #11 to #17 under parent #10 (`docs/plans/ui-rework-plan.html`, `docs/4-systems/ui-look.md`, `docs/qa/factory-computer-look/ledger.md`).

- Records the owner's approval of the factory computer look, 1A 2A 3A: amber terminal, Thaleah Fat with monogram, faint scan lines (`Decisions.md`, issue #1).
- Stamps the approved UI rework page with its one review round; its 14 findings stay open because the owner had already approved it, and the three that matter for building are in `Decisions.md` (`docs/plans/mobile-ui-rework.html`).
- Proposes the new factory-computer look for every screen, with the colour scheme, font and screen effect as the owner's choices; marks the UI rework page as approved; logs the owner's request for a new look and three review findings for the build plan (`docs/plans/ui-look.html`, `Decisions.md`, issue #1).
- Notes the UI inventory and the open question about a new panel look in the handoff note and today's log (`docs/5-today/`).
- Lists every UI element the rework touches, with where each is built and when it shows (`docs/plans/ui-rework-inventory.md`, issue #1).
- Updates the handoff note and today's log for the approved UI rework (`docs/5-today/`).
- Records the owner's approval of the UI rework, 1B 2A 3A: the whole UI on PC and phone, a camera about 1.5 times closer that follows the player on phones, and objectives as one tappable line (`Decisions.md`, issues #1 and #3).
- Adds a proposal for the next mobile pass after the owner's mobile-test-2 test: hide controls while a panel is open or when the mode does not use them, a closer camera that follows the player, and readable phone panels (`docs/plans/mobile-ui-rework.html`, issue #3).
- Publishes the second Android test build as the public pre-release `mobile-test-2` at the owner's request (asset `FactoryTM.apk`, 39,930,226 bytes, issue #9).
- Runs the game at 60 frames per second on phones; Android otherwise caps it at 30 (`FrameRate.cs`, commit `b322194`, issue #9, ledger K6).
- Fixes the owner's first phone test: a tap now advances dialogue, USE mines the nearest ore node in range, empty hotbar slots no longer catch taps and switch to Build, and the Rotate and Remove bar no longer overlaps other controls (commit `ed3cdd8`, issue #9, ledger K5).
- Publishes the Android test build as a public GitHub pre-release, `mobile-test-1`, at the owner's request so they can install it on their phone (asset `FactoryTM.apk`, 39,931,766 bytes, issue #9).
- Builds the game for Android: `RuleTileGym` is now the first scene in the build list, the app is landscape only (IL2CPP, ARM64, Android 8.0 / API 26 and up), and `AndroidBuild.Build` writes `Builds/Android/FactoryTM.apk` (39.9 MB, not committed) (`ProjectSettings`, `Assets/Editor/AndroidBuild.cs`, issue #9).
- Lays the panels out for a phone: building panels open as bottom sheets, the store, upgrades, pause, stats and game over fill the screen above the HUD with buttons of at least 56 px, the dialogue box hides under them, items move by tap-to-pick-up and tap-to-place, and a tap on a building targets it for Interact (`BuildingUiManager.cs`, `InventorySlot.cs`, `DialogueManager.cs`, issue #8, ledger K3 and K4).
- Adds the owner's touch building: tapping a hotbar slot turns on Build, a first tap locks a building and a second places it, and dragging from the locked tile lays a line that faces the drag; also Rotate and Remove buttons, pinch zoom, and tap to mine in Combat (`TouchBuildGesture.cs`, `PlacementManager.cs`, `TouchControls.prefab`, issue #7, ledger K2).
- Adds the touch controls: move and aim sticks, Dodge, Heal, Interact, and the weapon-and-ammo bar, shown only while touch is in use; fixes their canvas missing the raycaster that lets taps reach them (`TouchControls.cs`, `TouchControls.prefab`, gamepad bindings in `InputSystem_Actions`, issue #6).
- Fits the game's HUD to phone screens: the HUD canvas scales by width and height equally and keeps clear of notches, applied by a script when the level loads so the 84 MB level prefab stays unchanged (`HudSafeArea.cs`, `SafeAreaFitter.cs`, screenshots in `docs/qa/mobile-edition/step2/`, issue #5, ledger K1).
- Points step 2 of the mobile edition at the real game scene, which is `RuleTileGym` and not `SampleScene`, after the first attempt captured a scene with no level; repairs merge-conflict lines left in `SampleScene` (`e098569`, issue #5, `mobile-controls.md`, ledger D2).
- Routes every keyboard and mouse control through the Input System with the same keys, and adds a set-mode call for the coming touch hotbar; it compiles with 0 errors but has not been played yet (`PlayerInputController.cs`, 8 scripts, `InputSystem_Actions`, issue #4).
- Fixes two wording slips from the second plan review: one canvas scaler, and the step order in the diagram text (`mobile-edition-plan.html`, `mobile-controls.md`, issue #5).
- Records the owner's approval of the mobile edition build plan; step 1 starts on `AjsAgent/mobile-input-system` (`Decisions.md`, `.claude/house-rules-loop.json`).
- Applies the build-plan review: a step 1 test that can pass, a PC check after every step, hover info on tap, and the missing step 4 dependency (`docs/plans/mobile-edition-plan.html`, `mobile-controls.md`, issues #4 and #8).
- Records the owner's "Design approved: mobile edition" in the house design-loop state, moving the feature to planning (`.claude/house-rules-loop.json`).
- Plans the mobile edition build: a system doc, a build-plan page and issues #3–#9 (`docs/4-systems/mobile-controls.md`, `docs/plans/mobile-edition-plan.html`).
- Ignores the `_to_delete/` holding folder, where a page-builder probe file was moved instead of deleted (`.gitignore`).
- Records the owner's approval of the mobile edition design: 1A twin stick, 3A one adaptive game, 4A sheets, plus their own build controls (`Decisions.md`).
- Fixes the mobile mockup so a second tap places the building (the ghost was catching the tap), and makes the store sell items into the hotbar; applies the second page review (`docs/plans/mobile-edition-proposal.html`).
- Puts the owner's own build, inventory and weapon controls into the mobile proposal: tap a hotbar item to enter Build, tap to lock, tap to place, drag for lines, and a weapon-and-ammo hotbar (`docs/plans/mobile-edition-proposal.html`, `Decisions.md`).
- Adds the mobile edition proposal: touch controls, a scaled phone UI and four choices for the owner (`docs/plans/mobile-edition-proposal.html`).
- Adds the six-tier documentation structure and moves the old session logs to `docs/archive/` (`docs/1-landing` to `docs/6-decisions`, 7 system docs).
- Records the existing sprite size standard (32x32 at 32 pixels per unit) as the measurable part of the M8 finish test (`Roadmap.md`).
- Approves the roadmap weights and grows M8 into a 10% visual overhaul (connected textures, layers, consistent sprites); M4 is now 12% and M5 13% (`Roadmap.md`).
- Adds a roadmap review page and a repo page style (`docs/generated/roadmap-review.html`, `docs/page-style.json`) and records that destroying the IDT must end the run (`Decisions.md`).
- Points `.agents/AGENTS.md` at `docs/1-landing/README.md` instead of the archived summary files.

## History

- 2026-07-29 — Fixes the player's hearts not showing after the event refactor (`2e87a28`).
- 2026-07-28 — More event and optimisation work (`bf74abc`).
- 2026-07-25 — Player and building health move to events; dead events and many public fields removed or made private (`3642fcb`, `ab88503`, `82921e4`); merges the grass-blending branch into `StagingMain`.
- 2026-07-23 — Grass and dirt blend tiles, with the ore tilemap using ore textures again (`b761ccd` to `d486cbf`); scenes are tracked.
- 2026-07-20 to 2026-07-22 — Whole inventory rewritten around `InventorySlot` and `ItemData`, with drag and drop; every building uses it (`aa674ab` to `4159da9`). Buildings gain input and output ports; Chest becomes real storage (`03463d1`, `0626359`). Fixes a tutorial stack overflow and unsupported font glyphs (`cc0d4a0`).
- 2026-07-02 — Project-wide namespace clean-up; the to-do list is itemised; `.agents/AGENTS.md` and the first `docs/decisions` records are added for assistant context.
- 2026-06-24 to 2026-06-26 — Zone unlocking with Control-scroll zoom, enemy buildings from ScriptableObjects, damage cracks, a bespoke panel per building, object pooling, tutorial as a state machine, floating text through a pooled singleton.
- 2026-06-16 to 2026-06-21 — Multi-tile buildings, dialogue begun, enemy target switching, currency as floats, hearts for health, stats tracking, the tutorial framework.
- 2026-06-08 to 2026-06-10 — Floating damage numbers; first roguelike days, upgrades and store; mass script import, then a move to the new Input System.
- 2026-05-26 to 2026-06-07 — Weapons, projectiles and enemies that shoot; health interface; rectangle-overlap hit detection.
- 2026-05-08 to 2026-05-24 — First belts, miners, seller and economy; resource nodes and furnaces; zones; grid manager; player movement, hotbar, animated tiles, CRT effect.
- 2026-11-30: panel play-test runner (208 pass), recaptured screenshots, APK rebuilt.
- 2026-11-30: fixed no-icon upgrade card block and stray "$+" in the furnace description.
- 2026-11-30: published APK as pre-release mobile-test-3.
- 2026-11-30: tap a building opens its menu; hotbar larger, outlined and in front of windows; release mobile-test-4.
