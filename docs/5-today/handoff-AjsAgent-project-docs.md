# Handoff — AjsAgent/project-docs

## What the work is for

Put FactoryTM's documentation into the six-tier structure (landing, roadmap, state, systems, today, decisions) so
anyone starting a session can find where the project stands. No game code was changed.

## Where it stands

Committed on branch `AjsAgent/project-docs`: seven system docs, roadmap, project state, decision log, today's
plan, `CHANGELOG.md`, and the old `history/` and `docs/decisions/` moved to `docs/archive/`. All 138 links in
the new docs resolve (checked with a script).

On 2026-11-29 the mobile edition (M9) proposal was added: `docs/plans/mobile-edition-proposal.html`, with a
"Proposed" entry in `Decisions.md`. No game code was changed. A reviewer found nine problems on the page; all
nine are fixed in commit `83fb831`, including a false claim that this branch's code matched `main` (it carries
the event refactor's five code commits). The page has no house review stamp: auto mode refused my attempt to
write the stamp myself.

## The next step

Approved on 2026-11-29 (1A, 3A, 4A and aj's own build design; see `Decisions.md`). First: aj types
"Design approved: mobile edition" so the house design gate opens (it found no stage word in "Mobile proposal
approved"). Then a parent issue for M9
and one child issue per plan step, and the work starts on a new `AjsAgent/` branch.

Also: weights are approved (M8 visual overhaul now 10%). Define "similarly detailed" for sprites, or ask for a draft style sheet (page: `docs/generated/roadmap-review.html`). The IDT rule is decided:
destroying it ends the run, and it still has to be built. Then merge by pull request; do not commit to `main`.

## What is unverified

A Unity batch compile gave 0 `error CS`, and a scripted play-mode run showed 0 errors and 2 engine warnings.
No playthrough was done, so each roadmap acceptance check is unrun and the state page shows 0% verified.
The review page was not checked at 375px or in dark mode. The mobile proposal was checked at 375px and desktop
width in light mode only (the preview pane always shows local files in light), and its mockup controls were
exercised by script with hit-tested taps after the owner found placing broken (fixed in `8534de6`). Two review
rounds are applied; the page carries no house review stamp. No Android phone has been tested yet.

## Issue numbers

#1 UI and UX overhaul (diegetic); #2 beginner-friendly mobile edition with a tower-defense spin. Milestones M7
and M9 in the roadmap map to them; their acceptance criteria are not yet defined.
