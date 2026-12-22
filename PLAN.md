# Curlaway — plan

## 1. Goal

A calm, level-based tap-away logic puzzle for phones. The board is a tangle of
curved lines, each ending in an arrowhead. Tap a line and it glides out along
its own curve — if nothing stands in its way. Clear the board, move on.

What sets it apart from the arrow-escape crowd:

- **Curves, not corners.** Every turn is drawn as a smooth arc; the board reads
  like ribbons or ink strokes, not a circuit diagram.
- **Fair taps.** Generous hit areas and pinch-zoom: a mistap never costs a life.
- **Styles.** Selectable visual themes from the shared catalog.
- **No ads in v1.** No network, no tracking, no interruptions.

## 2. Pillars

1. **Calm.** No timer, no energy system, no pressure screens.
2. **Readable.** A player can always see, with enough looking, which line is free.
3. **Fair.** The game punishes wrong thinking, never a fat finger.
4. **Pretty in every style.** Each theme is a full look, not a recolour of one asset.

## 3. Rules

- The board is a grid of `W × H` cells. Each cell is empty or belongs to exactly one line.
- A **line** is a path of 1..N orthogonally adjacent cells. One end is the
  **head**; it points in one of four directions.
- Corners of a line are rendered as arcs (radius = half a cell). The logic never
  sees the arcs — it is all grid.
- **Free line:** every cell from the head, in its direction, to the board edge is empty.
- **Tap a free line** → it slides out: the body follows the head along its own
  path, then leaves straight off the board. Its cells become empty.
- **Tap a blocked line** → it nudges toward the blocker, shakes back, and the
  player loses a life. The blocker flashes.
- **Win:** the board is empty. **Lose:** lives reach zero → retry the level.
- **Lives:** 3 per level, refilled on every attempt. No global energy.
- **Hint:** highlights one free line. Hints are earned by playing (see §6).
- **Undo:** none — removal is final and a board can never reach a dead end, so
  undo has nothing to save the player from.

**Solvability.** Removing a line only frees cells, so a board is solvable exactly
when repeatedly removing any free line empties it. The solver is a linear loop;
there are no traps, only reading. Difficulty is perceptual: how many lines are
free at a time, how long and tangled they are, how far the eye has to travel.

## 4. Levels

- **Generated offline, curated, shipped as data.** An editor tool generates
  levels from seeds, scores them, and writes them to a level asset. The game
  never generates at runtime, so every player sees the same levels.
- **Generator ("knot", decided 2026-12-17).** Tiles every cell with long
  winding paths, then peels them off from the outside in: a path whose head can
  see the edge goes next, and when none can, a path is cut at a cell that can.
  The peel order reversed is the solution, so every board is full and solvable;
  boards that fail readability checks (§4.2) are rejected.
- **v1 content:** 300 levels in 10 chapters of 30.
- **Board sizes:** from 7×7 (chapter 1, after the onboarding boards) up to
  17×25 (chapter 10); lines average about 5 cells in chapter 1 and 12 in chapter 10.

### 4.1 Difficulty score

Computed from the solve trace, stored per level, used to order levels:

- average number of free lines per step (fewer = harder)
- line count and average line length
- corners per line (more = harder to follow)
- "distance" between consecutive free lines

Each chapter is sorted by score, with a gentle saw-tooth: a breather level after
every few hard ones.

### 4.2 Level gate (tests)

Every shipped level must:

- be solvable by the solver;
- have every cell covered at the start (or meet its chapter's density target);
- have no line shorter than 4 cells (3 in chapter 1; onboarding boards exempt);
- fit the screen at a minimum tap target of 48 dp per cell at max zoom;
- be unique (no duplicate board by hash, including rotations and mirrors).

### 4.3 Onboarding

Levels 1–5 teach one thing each, with a hand pointer and no text walls:
tap a free line → a blocked line costs a life → lines block each other in
chains → curves don't change the rule → hints exist.

## 5. Controls

- **Tap** a line: hit-test against the nearest line cell within a radius of
  0.6 cell; ties go to the line whose path passes closest to the touch point.
- **Pinch** to zoom, **drag** to pan once zoomed in; double-tap resets the view.
- A tap that lands on empty space or is ambiguous does nothing — never a life.

## 6. Progression and rewards

- Levels unlock in order; replaying any cleared level is allowed.
- A level is cleared, or not — no stars in v1.
- **Hints:** the player starts with 3; +1 for each cleared level without losing
  a life, up to a cap of 10.
- **Styles unlock:** two styles from the start, one more per completed chapter
  (§7). Locked styles are visible with their unlock condition.

## 7. Styles

Names and palettes come from `_shared/THEMES.md`, so "Neon" means the same in
every game. Roles mapped onto Curlaway:

| Shared role | In Curlaway |
| --- | --- |
| Background | board and screen background |
| Accents (1–3) | line colours, cycled per line |
| Foreground | arrowheads and the line under the finger |
| Foreground outline | arrowhead outline |
| UI text | all text and icons |

| Style | Unlock |
| --- | --- |
| MinimalLight | start |
| MinimalDark | start |
| Sumie | chapter 1 |
| Ocean | chapter 2 |
| Deco | chapter 3 |
| Bauhaus | chapter 4 |
| Neon | chapter 5 |
| Ember | chapter 6 |
| Crt | chapter 7 |

Per style, besides colours: line cap shape, line width (in a fixed range, so
hit areas never change), arc smoothness, slide-out easing and a background
texture. A style never changes rules, board geometry or hit areas — enforced by
a test.

Every palette passes the contrast check (WCAG 2.1): every accent, the
arrowheads, and the arrowhead outline against the arrowhead at 3:1, UI text
against the background at 4.5:1. The shared palettes give arrowheads the same
colour as some accents, so a head is separated from its line by its outline,
not by colour. The blocker flash is a blink (alpha and width pulse), not a
colour, so it reads in every style. (Decided 17 Dec 2026.)

## 8. Screens

1. **Home** — Play (continues the next level), Levels, Styles, Shop, Settings.
2. **Levels** — chapters as pages, levels as a grid with cleared marks.
3. **Game** — board; top bar with level number, lives, hint button, pause.
4. **Win** — short celebration (lines' colours burst), Next.
5. **Lose** — "Out of lives", Retry.
6. **Styles** — preview of each style on a sample board, locked ones greyed.
7. **Settings** — sound, haptics (no music toggle in v1, decided 2026-12-17), language, privacy policy, ad choices where consent rules require them.

## 9. Feel

- Slide-out: the line accelerates along its curve and fades past the edge; a
  soft pitched tone per line, rising as the board empties.
- Blocked: nudge, shake, short buzz (haptics), blocker flashes.
- Last line: a slower slide and a chord.
- 60 fps on a mid-range phone with the largest board.

## 10. Platform and tech

- Unity 6000.6.4f1, URP 2D, Android, **portrait locked**, ARM64.
- Application id `com.gor903.curlaway`. Free. No purchases, no ads in v1.
- **Permissions: `VIBRATE` only** (normal, install-time, no prompt; for the blocked-tap buzz, decided 17 Dec 2026). No network access in v1, so not even `INTERNET`.
- Minimum API level 26, target API 36 (decided 17 Dec 2026).
- Languages v1: English and Russian.
- Save: local file — current level, cleared levels, hints, unlocked and chosen
  style, settings. Versioned, survives a corrupt file by falling back to defaults.

### 10.1 Code layout

```
Assets/_Project/Scripts/
  Core/      rules, solver, difficulty score, level data, save model — no UnityEngine
  Gameplay/  board view, line renderer with arcs, input/hit-testing, game flow
  Themes/    style data (ScriptableObject) and applier
  UI/        screens
  Save/      file storage
  Audio/     sounds and haptics
  App/       bootstrap and wiring
Assets/_Project/Editor/   level generator tool, scene builder, release tool
Assets/_Project/Tests/    EditMode (Core, levels gate), PlayMode (flow, styles)
```

- `Core` has no reference to UnityEngine, enforced by a test.
- Numbers (lives, hint cap, radii, durations) live in config assets, not code.
- No allocations in the game loop; lines and effects come from pools.

## 11. Testing

- **EditMode, TDD:** free-line rule, slide-out removal, life loss, win/lose,
  solver, generator invariants, difficulty score, hint choice, save round-trip
  and corrupt-file fallback, unlock rules, every level passes the gate (§4.2).
- **PlayMode:** a full level played by a bot through real input; every screen
  opens; switching style changes no geometry.
- **On device (needs your eyes):** tap accuracy on the biggest boards, readability
  of each style, feel of the slide-out, sound.

## 12. Milestones

| # | Milestone | Done when |
| --- | --- | --- |
| M0 | Decisions | name trademark check, app id, min API, signing key confirmed in `docs/DECISIONS.md` |
| M1 | Core | rules, solver, difficulty score green in EditMode |
| M2 | Generator | editor tool produces 300 levels passing the gate |
| M3 | Playable | one scene: board, curved lines, tap, slide-out, lives, win/lose; playable on the phone |
| M4 | Game | screens, progression, hints, save, onboarding levels |
| M5 | Styles | all 9 styles, unlocks, contrast check |
| M6 | Polish | sound, haptics, animations, performance on a mid-range device |
| M7 | Release | signed `.aab`, verified artifact (only `VIBRATE`), store listing, privacy policy |

Each milestone is a branch and a PR; nothing ships without a fresh go-ahead.

## 13. Not in v1

Ads (rewarded hints/lives, interstitials, banner), purchases, daily levels,
tournaments, trophies, stars, free-form (non-grid) curves, iOS, cloud save.
Ideas go to a backlog, not into v1.

## 14. Open decisions

- ~~Minimum API level~~ — decided: 26.
- Exact chapter count and board-size ramp — to be tuned after M2 with real
  difficulty scores.
- Whether hints should also be buyable later, once ads/purchases come in v2.
