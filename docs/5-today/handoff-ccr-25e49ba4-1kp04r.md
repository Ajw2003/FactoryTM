# Handoff

## What the work is for
A lightweight save file for money, upgrades, unlocks, zones, buildings, machine contents and ore, restored once at scene start without a second scene load.

## Where it stands
Accessor edits and the PlacementManager refactor are in. The Save folder (SaveData, SaveSystem, SaveAutosave) and the GameManager hook are not written: code edits are gated until the design is approved. The proposal page is revised after review.

## The next step
aj sends "Build plan approved: save system" with answers on loading and on dying. Then build the Save folder and the GameManager hook, plus per-machine save and restore.

## What is unverified
Nothing compiled: no Unity or dotnet is available in this sandbox. The refactor and accessors are UNTESTED.

## Issue numbers
None created yet.
