# Circus Royale

A circus-themed, swap-based match-3 game for Android, built in Unity 6 (C#).

<table>
  <tr>
    <td><img src="ProjectExternal/readme/rocket.gif" width="400" alt="Rocket special piece"></td>
    <td><img src="ProjectExternal/readme/bomb.gif" width="400" alt="TNT special piece"></td>
  </tr>
  <tr>
    <td><img src="ProjectExternal/readme/propeller.gif" width="400" alt="Propeller special piece"></td>
    <td><img src="ProjectExternal/readme/cage.gif" width="400" alt="Cage obstacle"></td>
  </tr>
  <tr>
    <td><img src="ProjectExternal/readme/ball.gif" width="400" alt="Collectible toy"></td>
    <td><img src="ProjectExternal/readme/wheel.gif" width="400" alt="Reward wheel"></td>
  </tr>
  <tr>
     <td colspan="2" align="center"><img src="ProjectExternal/readme/collection.gif" width="400" alt="Card collection"></td>
  </tr>
</table>

## Features

- Swap-based match-3 with Rockets, TNT, Propellers and Light Balls, plus all ten special-piece pairs and chain reactions.
- Layered boards with holes, boxes, locks, 2×2 cages, grass and collectible toys. Goals and move budgets vary by level.
- Hammer, Row, Column and Shuffle boosters. Shuffle resolves any matches and special pieces it leaves behind.
- Win and lose screens, a one-time extra-moves option, a reactive circus mascot, sound and haptics.
- A star-powered reward wheel with boosters, stars and three-card packs. Collection unlocks after completing level 10. Duplicate cards give one star and completed sets award three of each booster.

## Campaign and level tools

The campaign has 600 levels. Levels after the first 50 are downloaded, so new ones go live without an app update.

| Content | Delivery |
| --- | --- |
| Levels 1–50 | Bundled Unity assets referenced by [LevelCatalog](Assets/Data/VisualConfig/LevelCatalog.asset) |
| Levels 51–600 | Revisioned JSON served by Firebase Hosting and cached on the device |
| Cards | One eight-card set, shipped as a local fallback and also available through the remote Addressables catalog |

Open **Match3 → Level Editor** to paint the cell, overlay and floor layers, set goals, moves and star thresholds, validate, play or export a level as JSON. Open **Match3 → Level Generator** to create seeded layouts with optional mirroring and bot-assisted difficulty tuning.

The editor uses the same level rules and turn resolver as the game. A seeded bot samples candidate moves on board copies, runs playtests and reports win rate, move and star thresholds, and the goals most often left unfinished. Bot results guide tuning and are separate from human playtests.

<table>
  <tr>
    <td><img src="docs/images/level_editor.png" width="400" alt="Level Editor"><br>Level Editor: board layers, goals and bot-test results</td>
    <td><img src="docs/images/level_generator.png" width="400" alt="Level Generator"><br>Level Generator: seeded, mirrored layouts with piece counts and difficulty</td>
  </tr>
</table>

## Architecture

```mermaid
flowchart LR
    L["Level asset or cached JSON"] --> B["LevelBoardBuilder"]
    B --> R["TurnResolver"]
    I["Swap, tap or booster"] --> R
    R --> S["Timed TurnStepData"]
    S --> V["Unity view commands and DOTween"]
    S --> G["GoalTracker"]
    G --> M["MetaProgress"]
    F["Firebase Hosting and Addressables"] --> C["Collection catalog"]
    C --> W["Collection and reward wheel"]
    M --> W
```

The **Core** assembly contains the board, match rules, special and booster registries, and turn simulation in plain C#. **LevelAssembly** handles board definitions, validation, generation, goal tracking and the bot. **Presentation** translates the resolved turn into Unity animation and UI. It also handles scene loading, card delivery and local progression. Piece views, effects and reward icons use pools. The card reveal reuses a scene-placed prefab.

Read the [English architecture guide](docs/ARCHITECTURE.md) or the [Turkish architecture guide](docs/ARCHITECTURE.tr.md) for the project layout, authoring workflow and release steps.

## Run locally

1. Open the project in **Unity 6000.4.4f1**. Install Android Build Support to build for a device.
2. Open `Assets/Scenes/Boot.unity` and press Play. During daily editing, use **Addressables → Groups → Play Mode Script → Use Asset Database**.
3. Use **Window → General → Test Runner → EditMode → Run All** to run the test suite. In the Game scene, use **[** and **]** to change levels, **R** to restart and **M** to add moves.

Use a platform-matched Addressables build to test packaged content. For Android, verify on a device. See the [content build and publishing workflow](docs/ARCHITECTURE.md#9-assets-and-memory-atlases-and-addressables).

## Performance and release status

A November 2026 profiling pass on a Xiaomi Redmi Note 10 Pro (Development Build, Unity Profiler) brought gameplay to a steady 60 FPS. The full write-up with profiler screenshots is in the [performance notes](docs/PERFORMANCE.md).

| Metric | Before | After |
| --- | --- | --- |
| Frame time, median | 33.3 ms (30 FPS) | **16.7 ms (60 FPS)** |
| Frames over the 16.7 ms target | GPU: 84% | **0%** |
| GC.Collect, median / max | 4.7 / 7.6 ms | **1.5 / 3.1 ms** |
| Move-availability check per turn | 5.4 ms, 7,904 allocations | Local check without collections |
| Remote collection bundle | 16.4 MB | **2.3 MB** (ASTC) |

<table>
  <tr>
    <td><img src="docs/images/profiler_session_before.png" width="400" alt="Profiler session before"><br>Before: locked to 30 FPS, GPU-bound</td>
    <td><img src="docs/images/profiler_session_after.png" width="400" alt="Profiler session after"><br>After: 60 FPS, no frames over target</td>
  </tr>
</table>

Main changes: a local swap check in `MoveLogic.IsValidSwap`, `Application.targetFrameRate = 60`, URP Render Scale 0.85, ASTC card textures and a shorter loading screen. Earlier Memory Profiler captures for the [menu](docs/images/memory_menu.png), [gameplay](docs/images/memory_game.png) and [return to menu](docs/images/memory_menu_return.png) predate the current campaign and remote cards.

Remaining release work includes checking pooled effect resets, adding the second collection set and updating the first set's title, reviewing mobile button sizes, and adding an interstitial after every fifth completed level on return to the menu. The interstitial and Google Play release are planned.
