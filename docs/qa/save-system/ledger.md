# Design review loop: deviations and parked decisions

Every change from the approved build plan, and every question parked instead of asked. Each row says what the plan said, what was done, why, and how to undo it. aj reviews this on the QA page.

## Choices

| # | Step | Choice made | Assumption | Why | How to undo |
|---|---|---|---|---|---|
| K1 | design | Read 'doesn't reload them' as: restore saved state in place at scene start, never reload the scene | aj does not want a scene reload on load | smallest design, also survives the death restart | choose option B on the proposal page |
| K2 | design | Used default page style (docs/page-style.json = defaults) | aj has no preferred page look yet | nobody present to choose | run make_page.py style --draft |
| K3 | design | Machine contents: option B, save everything (chest slots, miner fuel, furnace output) | aj's reply 'everything is saved' answers the contents question | aj stated it | ask aj to switch back to option A |
| K4 | design | Loading: option A, restore once at scene start | aj left this question unanswered | suggested default, smallest | ask aj for option B |
| K5 | design | Death: stop saving at game over; no New Game button (not asked) | reviewer holes 1 and 2 answered with suggested options | smallest, nothing unasked | pick B or C on page |
| K6 | design | Three save slots, menu UI built in code, hand-written MainMenu scene as build scene 0; restart reloads same slot | aj wants a pre-game slot choice (reading 'before the scene loads where you choose') | also gives New Game and resolves 'doesn't reload' | change on proposal page |

## Deviations

| # | Step | The plan said | What was done | Why | How to undo |
|---|---|---|---|---|---|

## Parked decisions

| # | Step | Question | Default taken for now | What it affects | How to answer |
|---|---|---|---|---|---|
