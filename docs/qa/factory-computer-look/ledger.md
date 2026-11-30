# Design review loop: deviations and parked decisions

Every change from the approved build plan, and every question parked instead of asked. Each row says what the plan said, what was done, why, and how to undo it. aj reviews this on the QA page.

## Choices

| # | Step | Choice made | Assumption | Why | How to undo |
|---|---|---|---|---|---|
| K1 | plan | Amber detail text is brightened from #9a6a00 to at least a 4.5:1 contrast on the near-black screen | aj picked amber for the look, not for the exact mockup shade | The review measured the mockup detail colour at 4.1:1, below the 4.5:1 floor for small text; readability is aj's first priority | Set the detail colour back in the UiTheme asset |
| K2 | plan | Withdrawn: aj chose 2A, so panels keep all their content | The approved look says one title, slots and a close button, so this was aj's call | Plan review finding 12 | None needed |
| K3 | plan | Each scheme gets one alarm colour, red, for failures: low health, game over and OFFLINE errors. The new-resource alert and other discoveries use plain amber (aj's choice 1B) | Three colours cannot show danger | Warnings must stand out at a glance | Point the alarm colour at the accent colour in the UiTheme asset |
| K4 | plan | Pressable things are marked by shape as well as colour: buttons get a filled bar, slots a plain outline | Amber text and amber press colours are close in hue | Colour alone fails for colour-blind players and at a glance | Use outline style for buttons in the UiTheme asset |
| K5 | plan | Health stays as hearts, redrawn in amber | aj did not ask to change the health display; the mockup's HP text was a drawing shortcut | Keep what was not asked to change | Swap the heart row for text in PlayerHealthUi |
| K6 | plan | This feature gets its own parent issue; issue #1's diegetic aim (information on machines, not panels) stays open in #1 | aj's 1B made the rework cover the whole UI, but did not ask for diegetic UI | Roadmap M7 calls for diegetic UI; this rework restyles floating panels, so it does not finish M7 | Move the child issues under #1 |
| K7 | plan | On a phone, a pinch inward goes from the close view to the whole zone, and a pinch outward comes back; the other zoom levels stay as today | The approval said a pinch shows the whole zone but not how to return | Plan review finding 10 asked for it to be stated and tested | Change the pinch levels in ZoneManager |
| K8 | build | Builders run one at a time in this checkout, not in separate worktrees | Steps 1 and 4 touch different files | Unity locks a project while it compiles, and a worktree needs its own 8.5 GB Library with 23.4 GB free | Run the next builder with worktree isolation |
| K9 | build | Every alert that is not a failure (mode switches, IDT fuelled, boosted, boost ended, IDT ONLINE, discoveries) uses plain amber | aj's 1B named only failures and discoveries; the plain reading is that red is for failures alone | Plan review round 2 finding 1 | Give mode-switch alerts the alarm colour in their ShowGeneralAlert calls |
| K10 | 1 | UiState is a static class with a C# event; empty hotbar slots hide by CanvasGroup alpha 0; dialogue counts as a pop-up as the issue lists it | a plain static event matches the small singletons here; alpha 0 keeps empty slots as drop targets | smallest change meeting the issue text | revert the commits of issue 11 |
| K11 | build | aj answered (2026-11-29): "make the objectives appear top middle so you can have both". The MISSION OBJECTIVES box sits top middle (PlacementTop) and is not a pop-up, so the touch controls stay up beside it | The objectives box is the only in-game use of the dialogue box (TutorialManager.cs:690,702) | aj's answer | Put UiState.SetPanel back on the objective path at DialogueManager.cs:526 and DefaultBottom back in its position calls |
| K12 | build | Objectives strip at the very top middle (880x40, y -10), MISSION OBJECTIVES box pushed to y -60 below it | Owner's top-middle box stays; a 60 px shift of the box is acceptable | Top-left strip at 600 px overlapped the 880 px box at 1920 wide; stacking top middle never overlaps at any width | Revert DialogueManager.cs PlacementTop y to -20 and move ObjectivesStrip back into PlayerStatsPanel |
| K13 | build | Touch close view uses a 640x360 reference (two thirds of 960x540); follow reaches one neighbour zone per axis, no diagonal check | Diagonal neighbour zones are rare in the gym | Smallest change that gives one whole pixel-perfect step and keeps the camera inside unlocked zones | Edit ZoneManager.FollowPlayer (ZoneManager.cs:184) |
| K14 | build | The pinch steps are play-tested by calling ZoneManager.ZoomOut/ZoomIn; the real two-finger gesture is checked on the phone in #17 | PlayerInputController.PinchZoom is unchanged from the build aj played | A simulated two-finger pinch never reaches the game in batch runs (mobile edition roadblock record) | Restore the Touchscreen pinch in PhoneCameraPlayTest |
| K15 | build | Hearts use a runtime greyscale copy of the heart sprite tinted amber; hotbar slots get an amber outline; touch buttons are filled amber bars with dark labels; no press colour yet | A tint cannot recolour red art; no new art is allowed | K5 and K4 with the flat frame choice (issue #18) | Remove HudTheme.Hearts / Slot / Touch calls |
| K16 | build | ShowGeneralAlert takes isFailure (bool) not a colour; failures are STORE OFFLINE and IDT OFFLINE only | Mode switches, fuel, boost, IDT ONLINE, new resource are not failures (K9) | Build-plan choice 1B | Pass true for a call |
| K17 | panel layouts proposal | Hold the APK and phone test (#17) until the panel layouts are approved and built | aj wants to phone-test the redesigned panels, not the recoloured ones | aj said step 6 looks like a paint job and asked for layouts | Run #17 now on the step 6 build |
| K18 | panel layouts plan | Safety-plate pictograms are PNG sprites rendered by headless Chrome from the approved page's SVG drawings, imported under Assets/Resources/UiIcons | Drawings aj approved on the design page count as approved UI icon art, so no separate art spec is needed | Building them from UI primitives in code would be fragile and would not match the approved drawings | Rebuild the icons from UI Image primitives, or write an art spec |

## Deviations

| # | Step | The plan said | What was done | Why | How to undo |
|---|---|---|---|---|---|
| D1 | build | Issue #13: tiles 1.5x larger at 2340x1080 and 2x at 1280x720 | 1.5x at both sizes (96 vs 64 and 64 vs 42.67 px/unit, Logs/pcpt-4.log) | The 2x figure assumed today's camera draws 32 px/unit at 720; it already upscales to 42.67, so one pixel-perfect step is 1.5x on every screen, which is what aj approved ('about 1.5 times closer') | Pick the reference resolution by screen height in ZoneManager |

## Parked decisions

| # | Step | Question | Default taken for now | What it affects | How to answer |
|---|---|---|---|---|---|
