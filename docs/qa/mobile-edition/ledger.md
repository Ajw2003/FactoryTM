# Design review loop: deviations and parked decisions

Every change from the approved build plan, and every question parked instead of asked. Each row says what the plan said, what was done, why, and how to undo it. aj reviews this on the QA page.

## Choices

| # | Step | Choice made | Assumption | Why | How to undo |
|---|---|---|---|---|---|

## Deviations

| # | Step | The plan said | What was done | Why | How to undo |
|---|---|---|---|---|---|
| D1 | Step 1 (#4) | multi-file work runs in an isolated worktree | built in the main checkout on branch AjsAgent/mobile-input-system | a new worktree has no Unity Library folder and needs a full asset re-import; about 30 GB is free on the drive | move the branch into a worktree once the Library cost is acceptable |

## Parked decisions

| # | Step | Question | Default taken for now | What it affects | How to answer |
|---|---|---|---|---|---|
