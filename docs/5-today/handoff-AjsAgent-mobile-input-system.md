# Handoff — AjsAgent/mobile-input-system

## What the work is for

Make FactoryTM playable on an Android phone in landscape, with touch controls and a phone-friendly UI, following
the approved design (`docs/plans/mobile-edition-proposal.html`) and build plan (`docs/plans/mobile-edition-plan.html`).

## Where it stands

Step 1 of 6 is built: every keyboard and mouse control is now an Input System action read through
`PlayerInputController`, and `PlayerController.SetMode` exists for the coming touch hotbar (commits `40c1acc`
code, `3bc7328` docs). A batch-mode Unity 6000.3.10f1 compile gave 0 `error CS` and exit code 0, and a search
of `Assets/Scripts` for `Input.Get` and `Input.mouse` finds nothing.

Step 2 (UI scaling and safe area) is being built on this branch.

## The next step

Check step 2's compile output and its before-and-after HUD screenshots in `docs/qa/mobile-edition/step2/`,
then build step 3, the touch controls.

## What is unverified

The PC controls have not been played since step 1: aim, fire, reload, place, rotate, remove, Tab, Esc,
Space for dialogue, keys 1–9 and Ctrl-scroll zoom. Esc, Space and Tab now arrive through the player's input
script, so they would stop if the player object were destroyed; that case was not checked. No Android phone
has been tested.

## Issue numbers

#3 mobile controls and phone UI (parent); #4 move every control onto the Input System (built); #5 make the UI
scale to the phone screen (in build); #6 touch controls; #7 touch building and camera; #8 phone panels;
#9 Android APK on a phone.
