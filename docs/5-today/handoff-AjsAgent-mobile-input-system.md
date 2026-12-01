# Handoff — AjsAgent/mobile-input-system

## What the work is for

Make FactoryTM playable on an Android phone in landscape, with touch controls and a phone-friendly UI, following
the approved design (`docs/plans/mobile-edition-proposal.html`) and build plan (`docs/plans/mobile-edition-plan.html`).

## Where it stands

Step 1 of 6 is built: every keyboard and mouse control is now an Input System action read through
`PlayerInputController`, and `PlayerController.SetMode` exists for the coming touch hotbar (commits `40c1acc`
code, `3bc7328` docs). A batch-mode Unity 6000.3.10f1 compile gave 0 `error CS` and exit code 0, and a search
of `Assets/Scripts` for `Input.Get` and `Input.mouse` finds nothing.

Step 2 (UI scaling and safe area) first targeted `SampleScene` by mistake. That scene has no level, so
`GameManager.Awake` throws at line 85 and no HUD is built. The game is played in `RuleTileGym`, whose HUD
canvas is in `LevelPrefab.prefab` (ledger D2). Step 2 is built: `HudSafeArea.cs` fits that HUD to the
screen and safe area when the level loads (commit `0df0c8f`), because the 84 MB prefab cannot be committed
as a plain file (ledger K1). The prefab edit that does the same is kept in the stash named "step2 LevelPrefab safe-area edit" and
`_to_delete/LevelPrefab.step2-fit.prefab`; if aj types "LFS approved:
Assets/Resources/prefabs/Scenes/LevelPrefab.prefab", commit that instead and delete the script.

Step 3 (#6), the touch controls, is built and compiles with 0 errors (head `4e9b2f7`):
`TouchControls.prefab` is created at level load by `TouchControls.cs`, with gamepad bindings Dodge = south,
Heal = west, Reload = east. Look lost its `<Pointer>/delta` binding so mouse movement is not read as aiming.
The layered test (`Assets/Editor/TouchControlsPlayTest.cs`, log `Logs/tcpt6.log`) found and fixed a
missing `GraphicRaycaster` on the touch canvas (`7014865`). It then showed: left-stick input moves the
player (x 15.5 to 20.5); right-stick input fires (rounds 30 to 20); Reload, Heal and Interact work through
their buttons; clicking the weapon slot sets Combat; and all seven controls are the top raycast hit at their
own centres in the 640x480 batch window.

Step 4 (#7) is built (`abe6bda`, `64d86b4`): `TouchBuildGesture.cs` holds the owner's tap-lock, tap-place
and drag-a-line rules (self-check: 11 PASS, 0 fails), and PlacementManager runs them through the same
placement code as the mouse while the touch controls show. A play-mode run placed 1 building for 1 stock,
a 5-tile line for 5 stock, capped a line at the stock left, and removed the locked building; a hotbar click
set Build. Dragged lines face the drag direction (`766e375`, ledger K2): a 4-tile line up read (0,1) on
every belt; a 4-tile line right read (1,0) on three belts, and the third tile was refused by the game's own
"blocked or outside zone" rule on the random map.

Step 5 (#8) is built (`b4dc4ad`, `6018298`, `dad1f1f`). Play-mode screenshots in
`docs/qa/mobile-edition/step5/` show every panel fitting at 2340x1080 and 1920x1080, with the smallest button
at 56 px. Tap-to-move items passed through the slot handlers: Stone x5 moved to an empty slot, merged onto
Stone x2 to make 7, and was refused by a Copper slot. Tapping the Seller's tile targeted it, and Interact
opened its panel.

Step 6 (#9), build half (`ba5e6e6`): `RuleTileGym` is scene 0, the app is landscape only, IL2CPP ARM64, min
API 26, package `com.DefaultCompany.factorytm`. `Builds/Android/FactoryTM.apk` (39,931,766 bytes, ignored by
git) built with `BuildResult: Succeeded`. The switch to Android reimported eight assets with changes
nobody asked for, including `LevelPrefab.prefab`; they are in `stash@{0}` ("Unity reimport side effects"),
unreviewed. The step 2 prefab edit is now `stash@{1}`.

## The next step

Latest (2026-11-30, phone feedback): aj tested `mobile-test-3` ("works well") and asked for three changes, all built and shipped as pre-release `mobile-test-4` (https://github.com/Ajw2003/FactoryTM/releases/tag/mobile-test-4, 39,991,932 bytes): (1) a tap on a building in Combat mode opens its menu (`PlacementManager.TapWorld`, any distance, unlike E which needs 2 tiles); (2) the hotbar is 1.3 times larger with a 3 px amber outline, and an empty slot is a dark box instead of invisible (`HotbarUI.cs`); (3) the hotbar has its own canvas at sorting order 50, above the windows, so a drag from it reaches the IDT's fuel slot. `Logs/tfpt-8.log`: 8 PASS, 0 FAIL, including a real raycast on every hotbar slot with the IDT window open and 1 coal moved into FUEL; screenshots in `docs/qa/panel-layouts/phone-feedback/`; the older four panel tests still 208 PASS. Doc cites in `docs/4-systems/ui-look.md` to `HotbarUI.cs` were moved to the new lines. Not verified: a real finger (the tap is checked through its own steps, not a simulated touch, see the roadblock record), and a phone.

Latest (2026-11-30, release): at aj's request the rebuilt APK is the public pre-release `mobile-test-3` (https://github.com/Ajw2003/FactoryTM/releases/tag/mobile-test-3, 39,989,644 bytes, same size as `Builds/Android/FactoryTM.apk`). No phone was reachable by adb, so aj tests it by download.

Latest (2026-11-30, last): both reviewer defects fixed: `UpgradeUi.cs` hides the icon block when an upgrade has no icon, and `unlock_furnace.asset` no longer ends in "$+". Runner 208 PASS, 0 FAIL again; the APK is rebuilt (`Logs/apk-final2.log`, Succeeded). Not seen: a card with no icon (this capture's random picks all had icons). Next: aj's phone test (#17).

Latest (2026-11-30, later): the QA page for #26 is built and sent (`docs/qa/panel-layouts/qa.html`, commit `a47bc05`); a separate reviewer passed all six criteria in `docs/qa/panel-layouts/round-1.md` and the acceptance stamp is written. The runner has now run twice, 208 PASS, 0 FAIL each time. Next: aj's phone test of `Builds/Android/FactoryTM.apk` (#17); then fix the two defects the reviewer saw (plain orange blocks instead of icons on two upgrade cards, stray "$+" on the furnace store description) if aj wants.

Latest (2026-11-30, end of session): steps 1 to 7 of panel layouts are built. `docs/qa/panel-layouts/run-capture.sh` runs the four panel play tests and gave 208 PASS, 0 FAIL (`Logs/*-qa.log`); screenshots recaptured in `docs/qa/panel-layouts/step3` to `step6` (commit `a08df47`). `Builds/Android/FactoryTM.apk` rebuilt (39,988,920 bytes, `BuildResult: Succeeded`, `Logs/apk-final.log`). The build left reimport changes (LevelPrefab, LevelGrid, URP assets, UnityConnectSettings) uncommitted; LevelPrefab is over the 50 MB limit. Next: build the QA page for #26 (`docs/qa/panel-layouts/qa-content.json` is still the template) and send it, then the phone install and test (#17).

Latest (2026-11-30): aj approved the build plan. The plan review's 24 findings are logged as deviations D1 to D7 in `docs/qa/panel-layouts/ledger.md` (`8df6b12`); each later builder must be given its step's deviation. Step 1 (#20) is built (`db63b51`, `Logs/pwpt-3.log` 10 of 10) and `needs review`; its screw size and capture order go to step 3 as D8. Step 2 (#21) is built (`f61eda7`, `Logs/sppt-3.log` 42 of 42) and `needs review`. A builder is on step 3 (#22) with D3 and D8 (expect `Logs/bwpt-*.log`). Next: check its log and screenshots against `docs/plans/img/panel-layouts-plan/step3-building.svg`, then steps 4 to 6 one at a time, then steps 3 to 6 one at a time, then step 7 (#26) and the QA page.

Latest (2026-11-29): step 6 (#16) is built (`6c7262f`, `62753aa`; `Logs/ptpt-1.log` 60 of 60, htpt-5 and uspt-play5 0 fails), but aj found it a recolour only and asked for real layouts. The proposal `docs/plans/ui-panel-layouts.html` (four choices: where building panels open, store layout, frame, game over) waits on aj's "Design approved: panel layouts" line. #17 (APK and phone test) is on hold until those layouts are built (ledger K17). A page review found 15 problems; all are fixed (`cf961e6`), and the page is stamped open-risks because no second review ran. aj then asked for machine safety labels with drawn instructions instead of empty space; the page now has them (Idea 4, choice 5), checked by eye and at 375 px, not re-reviewed. On 2026-11-30 aj approved it as "Design approved: panel layouts 1B 2A 3A 4A 5A" (centred window, not docked). The build plan `docs/plans/ui-panel-layouts-plan.html` (issues #19 to #26) is drafted and under plan review; next, apply the review, send it, and wait for "Build plan approved: panel layouts". Pictograms will be PNGs rendered from the approved drawings (ledger K18). Next: on aj's approval line, write the build plan with one issue per group (building panels; store; pause, stats and upgrades; objectives box and game over).

aj's first phone test of `mobile-test-1` found no replacement for Space or E and a 30 fps feel. Both are
fixed (`ed3cdd8`, `b322194`, ledger K5 and K6) and `Builds/Android/FactoryTM.apk` is rebuilt (39,930,226
bytes) and published as the public pre-release `mobile-test-2` at aj's "yes publish". aj's retest "works decent", and they asked for a
UI rework, a closer camera, and controls that hide when not in use. aj approved the proposal `docs/plans/mobile-ui-rework.html`
with "Design approved: mobile UI rework 1B 2A 3A" (whole UI on PC and phone, a camera about 1.5 times closer that follows
the player on phones, objectives as one tappable line; Decisions.md 2026-11-29). The UI inventory is `docs/plans/ui-rework-inventory.md`
(no shared panel-open flag; nothing listens to PlayerModeChangedEvent). aj wants a new factory-computer look for every screen; `docs/plans/ui-look.html`
was approved as 1A 2A 3A (amber, Thaleah Fat with monogram, faint scan lines). The systems doc (`docs/4-systems/ui-look.md`), issues #11 to #17 under parent #10, the choices ledger
(`docs/qa/factory-computer-look/ledger.md`, K1 to K6) and the build plan page `docs/plans/ui-rework-plan.html` are written and
committed (`71209a2`). Plan review round 1 found 18 problems (`docs/qa/review-ui-rework-plan-2026-11-29/report.md`); all are fixed on
the page and in issues #11 and #13 to #17, and two became choices for aj (alert colour, how much panels keep). Ledger K2 is
withdrawn and K7 (pinch) added; Decisions.md records the separate parent #10. aj approved it as "Build plan approved: factory computer look 1B 2A" (red only for failures; panels keep all content). Round 2 found 12 page problems, now fixed or logged as open risks (report above); ledger K8 (builders one at a time, Unity locks the project) and K9 (non-failure alerts amber) added. A builder is on step 1 (#11); step 4 (#14) follows; then 2, 3, 5, 6, the APK and phone test (#17) and the QA page. Step 1 is built (`0db33b6`, test fix `03a6c61`): 0 compile errors; play test `Logs/uspt-play2.log` gives 25 PASS, 6 FAIL. The 6 are the MISSION OBJECTIVES box (`DialogueManager.cs:463`) re-opening when the tutorial advances, which keeps the touch controls hidden; aj answered "make the objectives appear top middle so you can have both": the box now opens top middle and is not a pop-up (ledger K11, Decisions.md); step 1's play test now passes 33 of 33 (`Logs/uspt-play3.log`). Step 4 (#14) is built: `UiTheme` asset, contrast self-check all PASS (text 10.62:1, detail 6.26:1, press 14.15:1, alarm 6.31:1), test panel `docs/qa/factory-computer-look/step4/theme-panel-960x540.png`; its files landed in commit `fa38942` with the objectives change. The metal frame with screws is missing: the art pipeline needs a spec aj approves, and aj has been asked. Step 2 (#12) is built (`ea81aaf` plus a draw-order fix): the objectives line sits at the very top middle, the box 60 px below it (ledger K12); `Logs/olpt-14.log` 0 fails, `Logs/uspt-play4.log` 0 fails, and the open-list screenshot `docs/qa/factory-computer-look/step2/open-1920x1080.png` shows both items over the box. aj chose "flat frame now"; the screwed frame is issue #18. Step 3 (#13) is built (`f223f7c` plus a test fix): 1.5x closer on every phone (the plan's 2x at 720 was a wrong assumption, ledger D1), follow, zone-edge rules and both pinch steps pass 12 of 12 (`Logs/pcpt-4.log`); steps 1 and 2 still pass. The real two-finger pinch and the camera look are checked on the phone (#17); batch screenshots do not render the world. Step 5 (#15) is built (`b788205`): HUD, hotbar, touch controls, objectives line and every alert use the theme; HUD test `Logs/htpt-2.log` 0 fails, steps 1-3 still pass. Measured on the screenshots at 1080 tall, monogram text at font size 24 draws letters only 12-13 px tall (money 21 px), aj chose "Raise to 36": body size 36, HUD alerts at least 36, capitals now 15 px at 1080; touch buttons show the press colour while held (`PressTint.cs`); HUD test 24 of 24 (`Logs/htpt-4.log`), steps 1-3 still pass. Open: hotbar slots not seen (the gym has no items). Step 6 (#16), the panels, was handed to a builder at commit `8a40389` when the usage limit was reached; check `git log` and `docs/qa/factory-computer-look/step6/` for what it finished, and rerun its play test before trusting it. Then the APK and phone test (#17), and the QA page. A builder is on step 4 (#14). Unverified for step 1: PC keyboard and mouse, a filled hotbar slot showing. Wireless or USB debugging with Unity's bundled adb
(`Editor/Data/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb.exe`) is the route for installs from this PC.

## Roadblock record: a simulated finger driving a control

Tried 1) touches queued with the default input setting: the UI module never saw them (`Logs/tcpt6.log`,
`lastRaycastTouch=none`); 2) the builder's run with "all device input goes to the Game view" saved to the
project: no effect, but that ran before the raycaster fix; 3) the same setting swapped in memory during the
run: all input, gamepad included, stopped reaching the game (`Logs/tcpt7.log`), and the edit was undone. The
remaining ways to check it are Unity's Device Simulator in an open editor, or a phone in step 6. Step 6 must put `RuleTileGym` in the
build list, which today holds only `SampleScene`.

## What is unverified

The new APK has not been installed on a phone. The two defects above are unfixed.

The panel layouts page fits 375 px in light and dark (headless Chrome, page in a 375 px frame, because headless Chrome's window minimum is 500 px). Step 6's stats, dialogue and 2340x1080 captures were not looked at by eye. The build plan's review findings are logged but not yet built; the art pipeline may refuse the icon PNGs (fallback in D2).

The PC controls have not been played since step 1: aim, fire, reload, place, rotate, remove, Tab, Esc,
Space for dialogue, keys 1–9 and Ctrl-scroll zoom. Esc, Space and Tab now arrive through the player's input
script, so they would stop if the player object were destroyed; that case was not checked. No Android phone
has been tested. The hotbar never appeared in step 2's 3-second play-mode screenshots, so its fit is
unchecked. Step 5's store descriptions are readable but dim green on green, the game's existing style.
Step 4's pinch zoom, tap to mine, on-screen Rotate and Remove buttons, and ignoring taps on UI
are untested for the same reason. A real or simulated finger has not driven a touch control end to end (see the roadblock record).
In batch runs the dodge check passed only through its event (`canDodgeRoll=False`), so the roll itself is
unchecked.

## Issue numbers

#3 mobile controls and phone UI (parent); #4 move every control onto the Input System (built); #5 make the UI
scale to the phone screen (in build); #6 touch controls; #7 touch building and camera; #8 phone panels;
#9 Android APK on a phone. UI rework (parent #10): #11 shared UI state and hidden controls; #12 one-line objectives;
#13 closer phone camera; #14 factory computer theme; #15 HUD, hotbar, touch controls and alerts restyle; #16 panels and full
screens restyle; #17 APK and phone test of the new UI. #18 hand-made frame art (stays open whichever frame choice aj makes). Panel layouts (parent #19): #20 shared window and keys; #21 safety plates; #22 building panels; #23 store; #24 pause, stats, upgrades, objectives box; #25 game over; #26 capture and QA.

- Round 2 phone feedback: the hotbar canvas is raised only while the Building panel is open (HotbarUI.Update), and on touch InventorySlot.OnPointerDown skips the grab for hotbar slots when no building window is open. The old grab emptied the tapped slot and set DragLayer.IsDragging, which stops placement (PlacementManager.Update). TFPT 11 of 11. Not checked: a real finger on a phone; the older runners were not rerun (touch is off in them, so the new branch is not reached).
