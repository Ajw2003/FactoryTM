# Design review loop: deviations and parked decisions

Every change from the approved build plan, and every question parked instead of asked. Each row says what the plan said, what was done, why, and how to undo it. aj reviews this on the QA page.

## Choices

| # | Step | Choice made | Assumption | Why | How to undo |
|---|---|---|---|---|---|

## Deviations

| # | Step | The plan said | What was done | Why | How to undo |
|---|---|---|---|---|---|
| D1 | 1 | Screws use Unity's built-in Knob sprite loaded at runtime; HudTheme stays as is | Knob stored in a new UiTheme.screwSprite by UiThemeBuilder; the shared window is protected from HudTheme.Panel repainting it | Built-in UI sprites cannot be loaded in a phone build, and HudTheme.Panel refills keys and paints over the bezel and plate (plan review findings 1 and 5) | Remove screwSprite and the HudTheme guard |
| D2 | 2 | Plates and ten icons; theme unchanged | UiTheme gains plateYellow, plateInk, okGreen, plateTextSize 26; the ten PNGs are eight rule drawings plus tick and cross tags (monogram has no tick or cross glyph), labels inside drawings re-rendered in monogram, imported as Sprite, no compression, no mipmaps, Bilinear, exported at 2x; if the art pipeline refuses the PNGs, draw the icons from UI Image shapes instead | Plan review findings 6, 7, 8 and 9 | Drop the four theme fields and re-import the icons |
| D3 | 3 | Centred building window; tap checks from the mobile edition still pass | The objectives box hides while a building window is open; detail text, fuel bar, both action buttons and port status stay inside the window; the test taps coal into FUEL and back for IDT, furnace and miner and checks centring, dim layer, plate and square slots | Plan review findings 3, 4, 13 and 16: the box would cover the window, and the old tap checks no longer exist | Remove the hide check from DialogueManager |
| D4 | 4 | Store list with detail pane | Page size set in StoreUiScript.cs:83 (today 2) to 4; the new close key calls StoreUiScript.CloseStore | Plan review findings 11 and 15 | Set the page size back to 2 |
| D5 | 5 | Pause, stats, upgrades, objectives as windows | Up to three upgrade cards; pause close key resumes; objectives window is built on the existing dialogueBox so the draw-order code keeps working; status lines as in the design; PASS checks for key rows, five stat rows with leaders, INSTALL per card, non-amber objectives background | Plan review findings 11, 12, 13, 17 and 18 | None needed |
| D6 | 6 | Game over shows the run's stats; game-over logic unchanged | UiManager.RestartGame resets daysSurvived, oreMined and moneyEarnedToDate; the test checks they are 0 after TRY AGAIN; TRY AGAIN stays the prefab's button and the heading and stats are added from code | GameStatsManager persists between scenes and never resets, so after one retry the report would show totals across runs (plan review findings 2 and 15) | Remove the reset lines from RestartGame |
| D7 | 7 | Capture test checks text size, key size and fit | Plate tick tags skip the no-green check; plate text is checked at 24 or more, not 36; close keys checked only on building, store, pause and stats | Plan review findings 11 and 14: the approved green tag and size-26 plate print would fail the old checks | None needed |
| D8 | 3 | Step 1's window is reused as built | Step 3 enlarges the screws to about 19 px across at 1080 (the mockup's r 2.4 at 4x scale; step 1 built 9.6 px) and widens the bezel to fit, and its captures put the test canvas above the world's sorting layers so map sprites no longer draw over the window | Step 1's screenshot docs/qa/panel-layouts/step1/window-1920x1080.png shows barely visible screws and map edges over the window; the real HUD canvas is overlay (LevelPrefab m_RenderMode 0), so the overlap is a capture artifact | Restore ScrewSize 16 and Bezel 12 in UiWindow.cs |
| D9 | 3 | The furnace's bar is the cook bar | The bar shows fuel left (FUEL n/100) because Furnace keeps its cook progress in a coroutine local and does not expose it; the status line reads NO FUEL at 0 and ONLINE otherwise | Showing a full static bar would mislead; exposing cook progress is a Furnace change outside this step | Expose cook progress on Furnace and drive the bar from it |
| D10 | 3 | Keys are at least 56 px tall at 1080 | Measured in canvas reference units (screen px divided by canvas scale factor, 0.75 here), as Step5PanelsPlayTest does; the test also sets the capture camera to the full screen because the main camera letterboxes to 810 px of 1080 | In screen px the 56-unit close key is 42 px; the letterbox made the dim layer look 810 px tall | Raise closeButtonSize to 75 and measure screen px |
| D11 | 4 | Four items per page | Pages still group by item type (existing rule), so a page holds up to four rows but the consumables page holds two; six pages today | Mixing types across pages is a shop-order change outside this step | Fill pages across types |
| D12 | 4 | Console log shrinks to its last line | The scroll console panel is removed; the window's status line shows the line being typed, then the last line; the boot printout loses its final rule line | A one-line status cannot hold a scrolling log | Add the log back as a pane |
| D13 | 4 | Rows show type and description | Rows show name and price only; type, description and BUY are in the detail pane; the first row of a page is selected when the selection is not on it; row hover animation is removed | Choice 2A: list with prices, details on the right; hover is not a touch gesture | Restore hover scaling |
| D14 | 3 | Dim layer looked absent in step 3 shots | It is there: a map pixel drops from 0.392 to 0.267 (sRGB) with the panel open; the canvas blends in linear space so 0.55 alpha looks faint. BWPT now checks it | Not a defect | Raise the dim alpha |

## Parked decisions

| # | Step | Question | Default taken for now | What it affects | How to answer |
|---|---|---|---|---|---|
