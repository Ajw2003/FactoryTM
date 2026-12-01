# UI rework and the factory computer look

> **Status: build plan approved 1B 2A, building (2026-11-29).** Plan: [ui-rework-plan.html](../plans/ui-rework-plan.html). Approved designs:
> [mobile-ui-rework.html](../plans/mobile-ui-rework.html) ("Design approved: mobile UI rework 1B 2A 3A") and
> [ui-look.html](../plans/ui-look.html) ("Design approved: factory computer look 1A 2A 3A"); decisions in
> [Decisions.md](../6-decisions/Decisions.md) and the ledger `docs/qa/factory-computer-look/ledger.md` (K1–K8).
> The "today" claims below are cited to code. The "after" claims are the plan, and each moves to "today" as
> its step lands.

## What it owns

How every screen looks, and what shows when. That covers the colours, fonts, frames and screen effect of all
UI, which UI is hidden while a panel is open or in a mode that does not use it, the objectives line, and the
phone camera's distance and follow. It does not own what a control does once pressed
([mobile-controls.md](mobile-controls.md)) or what a panel's buttons do
([buildings-and-conveyors.md](buildings-and-conveyors.md), [inventory-slots.md](inventory-slots.md)).

## How it works today

The full list of UI pieces is [ui-rework-inventory.md](../plans/ui-rework-inventory.md) (12 pieces).

- **One UI state (issue #11).** `UiState` (`UiState.cs:10-34`) records which pop-up panels are open and the player's mode, and raises `Changed`. Panels report open and close: building (`BuildingUiManager.cs:584,570`), store (`StoreUiScript.cs:602,652`), stats pop-up (`StatsUiScript.cs:97,92`), upgrades (`UpgradeUi.cs:121,161`), pause (`PauseManager.cs:76,98`), dialogue (`DialogueManager.cs:263,270`), game over (`UiManager.cs:171`; a scene reload clears it, `UiState.cs:28`). `PlayerController.SetMode` reports the mode (`PlayerController.cs:423`).
- **Touch controls follow it.** `TouchControls.Refresh` (`TouchControls.cs:52`) hides every control while a panel is open and otherwise shows each only in its mode; the old polling is gone. `HotbarUI.Update` (`HotbarUI.cs:69`) draws an empty slot as a dark box with the amber outline (a CanvasGroup at alpha 1, still a drop target); the hotbar has its own canvas (`HotbarUI.cs:51`) that sits at sorting order 50, above the windows, only while a building window is open (so coal can be dragged into the IDT); with the store or any other window open it sits behind it. It is scaled 1.3 times. The touch canvas is a Screen Space - Overlay canvas, so it cannot sort below the HUD canvas; the panels win because the controls are hidden.
- **The theme asset (issue #14).** `UiTheme` (`UiTheme.cs:6-46`, asset `Assets/Resources/UiTheme.asset`, loaded by `UiTheme.Instance`, `UiTheme.cs:10`) holds the six colours (amber text, detail amber, press, alarm red, background, frame), the two TMP fonts (Thaleah Fat headings, monogram body), heading 40 px, body 36 px (owner's choice; `[Min(24)]` floor, `UiTheme.cs:32`), close button 56 px, the frame sprite slot and the scan-line and heading-glow settings. `UiThemeSelfCheck.Run` (`UiThemeSelfCheck.cs:21`) prints PASS/FAIL contrast per role (all at least 4.5:1); `UiThemePlayTest.Begin` builds one themed panel in `RuleTileGym` and saves `docs/qa/factory-computer-look/step4/theme-panel-960x540.png`. The HUD reads it since step 5 (issue #15); panels and full screens read it since step 6 (issue #16, below). The frame sprite is empty: the art pipeline blocked a generated one, so the test panel uses a flat frame colour with no screws. CRT: the HUD canvas runs as Screen Space - Overlay (`UiThemePlayTest` log), so the `CRT_MainMenu` volume does not reach it; scan lines must be drawn by the UI itself.
- **The HUD look (issue #15).** `HudTheme` (`HudTheme.cs:6-73`) styles the always-on HUD from code, because the HUD canvas lives in the uncommittable `LevelPrefab`: money and health text (`UiManager.cs:242`), the stamina line (`UiManager.cs:107`), hearts (`UiManager.cs:130`, greyscale copy of the sprite tinted amber, as a tint cannot turn red art amber), ammo (`AmmoUI.cs:31`), hotbar slots (`HotbarUI.cs:61`, amber outline), touch sticks and buttons (`TouchControls.cs:45`, filled amber bars with dark labels, K4) and the objectives strip (`TutorialManager.cs:743`, theme background). `UiManager.ShowGeneralAlert(message, isFailure)` (`UiManager.cs:578`) takes a role, not a colour: red only for `STORE OFFLINE` and `IDT OFFLINE`, plain amber for the rest (K3, K9). The flat frame colour is used until issue #18. No press colour on touch buttons yet (they have no Selectable). Play test: `HudThemePlayTest.Begin`, `Logs/htpt-2.log`, shots in `docs/qa/factory-computer-look/step5/`.
- **The panel look (issue #16).** `HudTheme.Panel(root)` (`HudTheme.cs:49`) re-styles a built panel in place and is safe to call twice: theme background, flat frame-colour outlines (no screws, issue #18), amber button bars with dark labels plus `PressTint`, Thaleah Fat headings at 40, monogram body at 36 or larger (auto-size floor 24), close buttons at least 56 x 56, icons untouched. Called where each panel opens or is built: building `BuildingUiManager.cs:586`, store `StoreUiScript.cs:606`, stats `StatsUiScript.cs:93` (opened by `UiManager.OpenStats`), upgrades `UpgradeUi.cs:124`, pause `PauseManager.cs:88`, dialogue `DialogueManager.cs:421`, game over `UiManager.cs:174` (heading, if one exists, in alarm red). Hover, active-tab, map-cell and page-button states in `StoreUiScript.cs`, `UpgradeUi.cs` and `PauseManager.cs` now use `HudTheme.Bar/Ink/Edge/Fill` instead of green literals; map cells say OFFLINE in plain amber and blocked cells in alarm red. The fuel bar is a dim amber fill with amber text. Limits: the game over panel has no heading text of its own (only a Try Again button), and nothing was added; the store, pause and upgrade screens have no close button to resize. Play test: `PanelThemePlayTest.Begin`, `Logs/ptpt-1.log` (`PTPT summary pass=60 fail=0`), shots in `docs/qa/factory-computer-look/step6/`.
- **The shared window (issue #20).** `UiWindow.Build` (`UiWindow.cs:62`) builds the terminal window for every panel: frame-colour bezel with a top highlight, four screws (`UiTheme.screwSprite`, the built-in Knob sprite saved into the asset by `UiThemeBuilder` because built-in sprites are editor-only), background-colour screen, title bar with a dim-amber rule, 56 x 56 outlined close key, optional status line, tiled scan-line `RawImage` (no raycasts). `UiKey.Build` (`UiWindow.cs:172`) makes an outlined key; `SetSelected` fills it amber with a dark "> " label; `PressTint` shows the press colour. `HudTheme.Panel` skips the window chrome and keys (`HudTheme.cs:55,78`) but still themes anything inside `UiWindow.Content`. No existing panel uses it yet (steps 3 to 6). Play test: `PanelWindowPlayTest.Begin`, `Logs/pwpt-3.log` (`PWPT summary pass=10 fail=0`), shots in `docs/qa/panel-layouts/step1/`.
- **The safety plates (issue #21).** `SafetyPlate.Build` (`SafetyPlate.cs:75`) builds a yellow operating-instructions plate for the IDT (4 rules), furnace (4) and miner (3): hazard-stripe border (tiled `stripe.png`), black band with a warning triangle, then thin divider lines between rows, each a tick or cross tag, a pictogram and the rule in monogram at 26 px, black ink; the rules are a table in the same file (`SafetyPlate.cs:19-39`) with the approved wording. The twelve icons (eight drawings, tick, cross, warning triangle, stripe tile) are PNGs in `Assets/Resources/UiIcons/`, drawn by `docs/plans/src/export_ui_icons.py` and imported by `UiIconImport.cs`; `HudTheme.Panel` skips the plate (`SafetyPlateMarker`, `UiWindow.cs:166`). Nothing shows it in the game yet (step 3). Test: `SafetyPlatePlayTest`, log `Logs/sppt-3.log` (42 pass, 0 fail), shots in `docs/qa/panel-layouts/step2/`.
- **Always on:** the hotbar and the objectives line (issue #12). `TutorialManager.GetObjectivesStrip` (`TutorialManager.cs:851`) builds a strip on the canvas at the very top middle (880x40); its header shows the first unfinished objective and a tap or click opens the full list (`ApplyObjectivesView`, `TutorialManager.cs:880`). While the list is open, `TutorialManager.LateUpdate` (`TutorialManager.cs:872`) moves the strip to the top of the draw order every frame, because the dialogue box re-takes last sibling in its own `Update` (`DialogueManager.cs:222`). A nested canvas does not work here: Unity ignores the sorting-layer setter on it, so it draws on `Default` below the HUD's `Ui` layer. The MISSION OBJECTIVES box sits 60 px below it (`DialogueManager.cs:400`, ledger K12). Not yet verified: the open list's screenshot showed only the header (see CHANGELOG).
- **Look:** green panels with green text; slot labels are 16 px (`BuildingUiManager.cs:364`) and titles 52 px (:192).
- **Camera:** a PixelPerfectCamera (32 pixels per unit, 960x540 reference, in `LevelPrefab.prefab`) sets the
  size, so zoom comes only in whole steps. `ZoneManager` frames a whole zone, steps out 2x per zoom level
  (`ZoneManager.cs:210-238`), and jumps to a zone when the player enters it (`PlayerMoveState.cs:56`).
- **Edge block:** a step within 2% (left and right) or 4% (top and bottom) of the screen edge is refused unless
  the zone next door is unlocked (`PlayerMoveState.cs:64-86`).
- **Build mode on touch:** WEAPON is the only touch control back to Combat (`TouchControls.cs:34`).

## How it will work

1. **One UI state.** A single place records which pop-up panel is open (building panels, store, the stats
   pop-up `UiManager.StatsPanel`, upgrades, pause, dialogue, game over), and every piece of UI reads it. Panels
   draw on top; while one is open the touch controls hide. The always-on `UiManager.PlayerStatsPanel`
   (objectives and stamina) is not a pop-up.
2. **Show only what the mode uses.** Combat shows move, aim, WEAPON, AMMO, HEAL, DODGE, USE and the hotbar.
   Build shows move, WEAPON, USE, Rotate, Remove and the hotbar. Empty hotbar slots are hidden.
3. **Objectives as one line** at the top, which a tap opens into the full list (rework choice 3A).
4. **Phone camera** (rework choice 2A, touch only), built (issue #13): on touch the PixelPerfectCamera reference drops from
   960x540 to 640x360, one whole step closer, 1.5x on every screen (ledger D1); `ZoneManager.FollowPlayer`
   (`ZoneManager.cs:184`) follows the player in `LateUpdate`, clamped to the current zone plus any unlocked neighbour on
   each axis. On touch the screen-edge block is skipped (`PlayerMoveState.cs:64`); the zone-change check refuses locked
   zones. A pinch inward goes to the whole-zone view and outward comes back (K7, `ZoneManager.cs:210-238`). PC keeps
   today's camera. Play test: `PhoneCameraPlayTest.Begin`, `Logs/pcpt-4.log`, 12 of 12.
5. **The look** (look choices 1A, 2A, 3A), defined once in a theme asset that every screen reads:
   - amber text on a near-black screen inside a metal frame with screws;
   - a dimmer amber for detail, at least 4.5:1 contrast (ledger K1);
   - a press colour, plus a filled-bar shape for buttons (K4);
   - a red alarm colour for failures only: low health, game over, OFFLINE errors (K3, build-plan choice 1B); the
     new-resource alert and other discoveries use plain amber;
   - Thaleah Fat for headings and monogram for text, with body text at 36 (raised from 24 by the owner; capitals draw about 15 px tall at 1080) and a 56 px close button;
   - faint scan lines, with a soft glow on headings only.
6. **Everything restyled, nothing removed.** All 13 pieces (the 12 in the inventory plus the stamina line,
   `UiManager.cs:95-110`) and every `UiManager.ShowGeneralAlert` call get the look. Panels keep their detail
   text, fuel bar, buttons and port status (build-plan choice 2A). Health stays as hearts, in amber (K5).
7. **Panel layouts** (approved 2026-11-30 as 1B 2A 3A 4A 5A; design page
   [ui-panel-layouts.html](../plans/ui-panel-layouts.html), built by `docs/plans/src/build_ui_panel_layouts.py`).
   Step 6 recoloured the panels but kept their layouts; this replaces the layouts.
   - **One window for every panel:** a grey bezel with four screws drawn from UI shapes (3A; issue #18's
     hand-made art stays open), a title bar holding the name and the 56 px close key, a status line along the
     bottom, and faint scan lines. One builder makes it, so all seven panels match.
   - **Buttons are outlined keys.** Only the selected or pressed key fills in, with a `>` cursor; `PressTint` stays.
   - **Building panels** (IDT, furnace, miner, chest; `BuildingUiManager.cs:584-599`) open as a centred window
     over a dimmed map (1B). Slots are squares; the furnace's cook bar sits between FUEL and OUTPUT.
   - **Safety plates** (5A): the IDT, furnace and miner windows each carry a yellow-and-black plate of drawn
     do and do-not rules under the slots. Each line is taken from the code (`InterDimensionalTransporter.cs:61,66,110-166`,
     `Furnace.cs:25-26,53,57,85`, `Miner.cs:55,62,77`). The chest gets no plate. Plate print is font size 26 at 1080
     tall. Destroying the IDT is left off the plate until that rule is built (Decisions.md, 2026-11-24).
   - **Store** (2A): a list of four items with prices on the left, the selected item's details and BUY on the
     right, tabs on top, full-size `<` and `>` page keys. The console log shrinks to its last line in the status line.
   - **Pause, stats, upgrades and the objectives box** become windows; stats read as a list with dotted leaders,
     upgrades as three framed cards with INSTALL keys.
   - **Game over** (4A): a red SYSTEM FAILURE heading, days survived, ore mined and money earned, and TRY AGAIN.

## Invariants

1. Every colour, font and size comes from the theme asset; no screen hard-codes its own.
2. PC controls work as before. On PC the look changes, the objectives become one line and empty hotbar
   slots hide; the camera change is touch only.
3. A control needed to leave a mode is never hidden in that mode (WEAPON in Build).

## Traps

- **The pixel-perfect camera overrides `orthographicSize`.** Zoom by changing its reference resolution, not
  the camera size.
- **The CRT filter's reach is unknown.** The HUD canvas is Screen Space - Camera with no world camera set, so
  whether the CRT volume in `RuleTileGym` also blurs the UI is not established. Check it before tuning the
  scan lines.
- **Scope.** This restyles floating panels. Roadmap M7's diegetic UI (information on machines) stays open in
  issue #1 (ledger K6).
