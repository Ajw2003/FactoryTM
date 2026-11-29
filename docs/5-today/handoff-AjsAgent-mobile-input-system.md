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
as a plain file (ledger K1). The prefab edit that does the same is kept in `stash@{0}` and
`_to_delete/LevelPrefab.step2-fit.prefab`; if aj types "LFS approved:
Assets/Resources/prefabs/Scenes/LevelPrefab.prefab", commit that instead and delete the script.

Step 3 (#6), the touch controls, is built and compiles with 0 errors (head `4e9b2f7`):
`TouchControls.prefab` is created at level load by `TouchControls.cs`, with gamepad bindings Dodge = south,
Heal = west, Reload = east. Look lost its `<Pointer>/delta` binding so mouse movement is not read as aiming.
The first play-mode test failed: touches queued in phone coordinates missed the controls in the 640x480
batch window.

## The next step

Read the layered step 3 test results (game response to gamepad input, control wiring, show and hide, and
hit-testing at the real screen size), fix what fails, then build step 4 (#7). Step 6 must put `RuleTileGym` in the
build list, which today holds only `SampleScene`.

## What is unverified

The PC controls have not been played since step 1: aim, fire, reload, place, rotate, remove, Tab, Esc,
Space for dialogue, keys 1–9 and Ctrl-scroll zoom. Esc, Space and Tab now arrive through the player's input
script, so they would stop if the player object were destroyed; that case was not checked. No Android phone
has been tested. The hotbar never appeared in step 2's 3-second play-mode screenshots, so its fit is
unchecked.

## Issue numbers

#3 mobile controls and phone UI (parent); #4 move every control onto the Input System (built); #5 make the UI
scale to the phone screen (in build); #6 touch controls; #7 touch building and camera; #8 phone panels;
#9 Android APK on a phone.
