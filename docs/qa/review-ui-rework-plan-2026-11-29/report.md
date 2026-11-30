# Review: UI rework build plan, round 1 (2026-11-29)

Reviewer: house-rules:reviewer, plan mode, on `docs/plans/ui-rework-plan.html` at commit `71209a2`. Verdict: 18 findings.
The reviewer writes nothing in plan mode, so this file holds its findings as the main session received them.

| # | Finding | Fixed how |
|---|---|---|
| 1 | Approved 24 px labels and 56 px close button dropped | Step 4 sets text to 24 px or more and the close button to 56 px; step 6 tests both |
| 2 | "PC play is unchanged" contradicts 1B | Reworded: PC controls work as before; on PC the objectives become one line and empty slots hide |
| 3 | 9 more `ShowGeneralAlert` callers hard-code colours (`PlayerController.cs:248,396,408`, `InterDimensionalTransporter.cs:90,116,128,166,188,197`, `FuelDCTTutorialState.cs:44`) | Step 5 moves every alert colour onto theme roles |
| 4 | Choice: is the new-resource alert red? | Put to aj as the first choice on the page |
| 5 | Stamina line (`UiManager.cs:95-110`) missing | Added to step 5 and to issue #15 |
| 6 | "Stats" names two panels | Issue #11 names `UiManager.StatsPanel` and `StatsUiScript`; the always-on `PlayerStatsPanel` does not hide controls |
| 7 | No done-when on the page for steps 2, 5, 6, 7 | Added |
| 8 | Untestable done-whens ("readable") | Replaced with 24 px text and 4.5:1 contrast, press and alarm colours included |
| 9 | Acceptance tests miss items | One test per item, listed on the page |
| 10 | Camera: 720 px case and pinch untested | Step 3 tests 1280x720 too; pinch behaviour is ledger K7 |
| 11 | K6 undoes a Decisions.md line without an entry | Dated Decisions.md entry added |
| 12 | Choice: K2 keeps panel content against look Idea 2 | Put to aj as the second choice on the page; K2 withdrawn |
| 13 | Mobile edition issues #4 to #9 still open | Page and #17 say the phone test also covers them |
| 14 | No viewport tag | Added after the build; the template fix is for the house-rules plugin |
| 15 | Body font falls back to serif | Removed the quoted body stack from `docs/page-style.json`, so the template's sans-serif default applies |
| 16 | Code names and jargon on the page | Plain words on the page; code names stay in the issues |
| 17 | Picture alt text misses the 2 to 5 arrow | Fixed |
| 18 | Two different "next step" lines | Both say steps 1 and 4 start |

## Round 2 (page mode), after the fixes: 12 findings

All 18 round-1 fixes were confirmed on the page and in the issues; 375 px in light and dark had no overflow and no console errors.
aj approved the plan ("Build plan approved: factory computer look 1B 2A") while this round ran.

| # | Finding | Handled how |
|---|---|---|
| 1 | Six alerts are neither failures nor discoveries (`PlayerController.cs:396,408`, `InterDimensionalTransporter.cs:90,116,128,188,197`, `FuelDCTTutorialState.cs:44`) | Ledger K9: every non-failure alert uses plain amber, the plain reading of 1B; issue #15 updated |
| 2 | Option 1A said "like every other alert", which is false | Reworded |
| 3 | Option 1C miscounted the colours | Reworded |
| 4 | The wrap-up shows one suggestion, not one per choice | Open risk: make_page lists only the first; moot after approval |
| 5 | Acceptance tests skip both choices | Added |
| 6 | Step 6's summary pre-stated choice 2 | Now states aj's choice 2A |
| 7 | "13 pieces" not explained | Explained |
| 8 | `docs/page-style.json` keys are not the ones make_page reads, so pages use the template colours | Open risk: left as is; every page aj has seen uses the template look |
| 9 | To-do line left out the choice letters | Moot after approval; to-do now records the approval |
| 10 | Option 1B's reason read as a downside | Reworded |
| 11 | "Choice 2A" means two things in `ui-look.md` and the issues | Fixed after the step 1 builder finishes with `ui-look.md` |
| 12 | Older Decisions.md entry lacks a pointer to the K6 entry | Status line now points to it |
