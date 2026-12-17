# Curlaway — plan

## Goal

A relaxing, no-timer tap-away puzzle in the arrow-escape genre, set apart by
smooth curved lines instead of hard 90° corners, generous tap targets and light
ads.

## Core loop

1. A grid holds lines. Each line is a path of cells ending in an arrowhead.
2. Corners are drawn as arcs; the logic stays on the grid.
3. Tapping a line: if every cell from the head to the board edge is free, the
   line slides out following its own curve, then leaves straight off the board.
4. Tapping a blocked line costs a life and shakes it.
5. The board is empty → level won. Lives gone → retry, or a rewarded ad for a life.

Removing a line only ever frees space, so a board never reaches a dead end: it
is solvable exactly when repeatedly removing any free line empties it.
Difficulty comes from reading the tangle, not from traps.

## Scope — v1

- Rules, solver and level generator in an engine-free assembly, covered by EditMode tests.
- Generated levels, scored and sorted into a difficulty curve.
- Lives, hints (highlight a free line), progress save.
- Daily level from a date seed.
- Pinch-zoom and forgiving hit areas.
- Ads: rewarded (life, hint), interstitial between levels, banner.

## Not in v1

Free-form (non-grid) curves, tournaments, trophies, purchases, themes.

## Before the first line of code

Per `_shared/CHECKLIST.md`: trademark check of the name, application id
(`com.gor903.curlaway`), free, store language, signing key, orientation
(portrait), minimum API level.
