# Design review loop: deviations and parked decisions

Every change from the approved build plan, and every question parked instead of asked. Each row says what the plan said, what was done, why, and how to undo it. aj reviews this on the QA page.

## Choices

| # | Step | Choice made | Assumption | Why | How to undo |
|---|---|---|---|---|---|
| K1 | plan | Amber detail text is brightened from #9a6a00 to at least a 4.5:1 contrast on the near-black screen | aj picked amber for the look, not for the exact mockup shade | The review measured the mockup detail colour at 4.1:1, below the 4.5:1 floor for small text; readability is aj's first priority | Set the detail colour back in the UiTheme asset |
| K2 | plan | Panels keep every element they have today (detail text, furnace fuel bar, action buttons, port status) and are restyled only | The approved rework says layout and behaviour stay; low density comes from larger, clearer elements and hiding unused controls, not from removing panel content | Removing content was never asked for | Hide an element in its panel builder |
| K3 | plan | Each scheme gets one alarm colour, red, for low health, game over, errors and the new-resource alert | Three colours cannot show danger; the cyan alert today would clash with amber | Warnings must stand out at a glance | Point the alarm colour at the accent colour in the UiTheme asset |
| K4 | plan | Pressable things are marked by shape as well as colour: buttons get a filled bar, slots a plain outline | Amber text and amber press colours are close in hue | Colour alone fails for colour-blind players and at a glance | Use outline style for buttons in the UiTheme asset |
| K5 | plan | Health stays as hearts, redrawn in amber | aj did not ask to change the health display; the mockup's HP text was a drawing shortcut | Keep what was not asked to change | Swap the heart row for text in PlayerHealthUi |
| K6 | plan | This feature gets its own parent issue; issue #1's diegetic aim (information on machines, not panels) stays open in #1 | aj's 1B made the rework cover the whole UI, but did not ask for diegetic UI | Roadmap M7 calls for diegetic UI; this rework restyles floating panels, so it does not finish M7 | Move the child issues under #1 |

## Deviations

| # | Step | The plan said | What was done | Why | How to undo |
|---|---|---|---|---|---|

## Parked decisions

| # | Step | Question | Default taken for now | What it affects | How to answer |
|---|---|---|---|---|---|
