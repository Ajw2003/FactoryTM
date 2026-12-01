# Design review loop: deviations and parked decisions

Every change from the approved build plan, and every question parked instead of asked. Each row says what the plan said, what was done, why, and how to undo it. aj reviews this on the QA page.

## Choices

| # | Step | Choice made | Assumption | Why | How to undo |
|---|---|---|---|---|---|
| K1 | 1 | one world tap places and keeps the lock; pinch counts only when both fingers are off UI | owner wants hotbar tap then one world tap to build; sticks are UI so never a pinch | play test showed one tap placed nothing; two sticks read as a pinch | revert TouchBuildGesture.cs:52 and PlayerInputController TwoWorldTouches |
| K2 | 2 | frees the player when the store or building panel is closed; camera fills the whole screen on touch | owner wants no black bars; showing more world at the sides of the close view is fine | store X left the store state (measured: fixed to idle at once); camera letterboxed 360 of 480 px | revert PlayerController.Update heal, StoreUiScript close lambda, ZoneManager cropFrame and rect lines |
| K3 | 3 | Use opens the IDT menu from anywhere; STORE and SATELLITE MAP keys inside it open the store (map on its tab). A finger landing on open ground aims and fires; a node or a building with a menu keeps its tap | the owner's 3 menus are IDT, store, satellite map; shooting should not steal taps meant for ore or buildings | owner request after the phone test | revert PlayerWeapon TapAim, the IdtMenuRow in BuildingUiManager and the PlayerController Use branch |

## Deviations

| # | Step | The plan said | What was done | Why | How to undo |
|---|---|---|---|---|---|

## Parked decisions

| # | Step | Question | Default taken for now | What it affects | How to answer |
|---|---|---|---|---|---|
