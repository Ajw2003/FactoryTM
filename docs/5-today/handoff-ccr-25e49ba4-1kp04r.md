# Handoff

## What the work is for
A start menu with three save slots, and a lightweight save file for money, upgrades, unlocks, zones, buildings, machine contents and ore, restored when the game scene starts, with the slot chosen before it loads.

## Where it stands
Accessor edits and the PlacementManager refactor are in. The Save folder (SaveData, SaveSystem, SaveAutosave) and the GameManager hook are not written: code edits are gated until the design is approved. The proposal page is revised after review and now includes the start menu and three slots.

## The next step
aj sends "Build plan approved: save system" with answers on restart and on dying. Then build the Save folder, StartMenu, the MainMenu scene, the GameManager hook and per-machine save and restore.

## What is unverified
Nothing compiled: no Unity or dotnet is available in this sandbox. The refactor and accessors are UNTESTED, and so will the hand-written menu scene be.

## Issue numbers
None created yet.
