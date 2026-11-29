# Design review loop: deviations and parked decisions

Every change from the approved build plan, and every question parked instead of asked. Each row says what the plan said, what was done, why, and how to undo it. aj reviews this on the QA page.

## Choices

| # | Step | Choice made | Assumption | Why | How to undo |
|---|---|---|---|---|---|

## Deviations

| # | Step | The plan said | What was done | Why | How to undo |
|---|---|---|---|---|---|
| D1 | Step 1 (#4) | multi-file work runs in an isolated worktree | built in the main checkout on branch AjsAgent/mobile-input-system | a new worktree has no Unity Library folder and needs a full asset re-import; about 30 GB is free on the drive | move the branch into a worktree once the Library cost is acceptable |
| D2 | 2 (#5) | Scale the SampleScene canvas to 1920x1080 and fit the safe area | Retargeted to the real game scene, RuleTileGym, whose HUD canvas lives in LevelPrefab; the SampleScene edits (a862337) stay but do not affect play | SampleScene has no BuildingTilemap, so GameManager.Awake throws at line 85 and no HUD is built; the owner's last fix (2e87a28) was made in RuleTileGym, which holds LevelPrefab and LevelGrid | git revert the step 2 commits on AjsAgent/mobile-input-system |

## Parked decisions

| # | Step | Question | Default taken for now | What it affects | How to answer |
|---|---|---|---|---|---|
