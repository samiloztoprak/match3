# Circus Royale — Architecture Guide

> This guide explains how the project is built: where each file is, and what happens inside the code when the player makes a move. For a short summary, see the [README](../README.md). A Turkish version is in [ARCHITECTURE.tr.md](ARCHITECTURE.tr.md).

## 1. The big picture

The game has two main layers. **Core** calculates the rules. **Presentation** shows the result on the screen. The two layers only talk to each other with data. A third, small layer, **Level**, reads a level file and builds the starting board (section 7).

Think of a football match. **Core is the referee.** It decides if it was a goal, if it was offside, what the score is, and writes the result on a paper. **Presentation is the TV broadcast.** It takes that paper and adds replays, camera angles and crowd sounds. The broadcast can be slow or fancy, but the score does not change. And the referee does not know where the cameras are.

In this project, that paper is a `List<TurnStepData>`: an ordered list of everything that happened in one move.

This split gives three benefits:

- **Testable.** Core never touches Unity, so it can be tested without opening a scene.
- **Animations can't break the rules.** Making an animation faster or adding an effect can't change the result of the game.
- **Repeatable.** All randomness goes through `IRandom`. With the same seed, the same move always gives the same result. This makes bot testing possible.

```mermaid
flowchart LR
    Input(["Player input<br/>swap · tap · booster"])
 subgraph System["System"]
    subgraph Core["Core — pure C#, no UnityEngine, deterministic"]
        direction TB
        CMD["ICommand<br/>Swap · Tap · Booster"]
        TR["TurnResolver<br/>match → clear → specials<br/>→ fall → refill → collect"]
        REG["Registries<br/>Shape · Special · Combo · Booster"]
        BRD["Board + Pieces<br/>PieceFlags · IRandom"]
        STEPS[["List&lt;TurnStepData&gt;<br/>the whole turn as data"]]
        CMD --> TR
        REG --- TR
        BRD --- TR
        TR --> STEPS
    end

   
    subgraph Pres["Presentation — Unity"]
        direction TB
        VCF["ViewCommandFactory<br/>steps → timed waves"]
        TP["TurnPlayer<br/>DOTween timeline"]
        PV["PieceView · Effects<br/>Activation/Combo Presenters"]
        UI["HUD · GoalFlyer<br/>MascotView · Popups"]
        VCF --> TP --> PV
        TP --> UI
    end

    BCtrl["BoardController<br/>input · turn flow · camera fit"]

    subgraph Lvl["Level — level data, no scene"]
        direction TB
        LS["ILevelSource<br/>LevelCatalog → LevelAsset"]
        LB["LevelBoardBuilder<br/>LevelElements · LevelValidator"]
        LS --> LB
    end

    Input --> BCtrl
    BCtrl -->|"0 · load level"| LS
    LB -->|"builds"| BRD
    BCtrl -->|"1 · build command"| CMD
    STEPS -->|"2 · steps (data only)"| VCF
    TP -->|"3 · turn done → next input"| BCtrl

    classDef core fill:#fde8e8,stroke:#c0392b,color:#222
    classDef pres fill:#e8f0fd,stroke:#2c5aa0,color:#222
    classDef ctrl fill:#fff4d6,stroke:#b8860b,color:#222
    class CMD,TR,REG,BRD,STEPS core
    class VCF,TP,PV,UI pres
    class BCtrl ctrl
    classDef lvl fill:#e8f6ea,stroke:#2e7d32,color:#222
    class LS,LB lvl
  end
```

Read the arrows in order: when a level opens, its data is loaded and built into a board (0). Then a touch becomes a command, Core calculates the turn, the result goes to Presentation as a data list, and Presentation plays it. When the animation ends, `BoardController` accepts new input.

## 2. Folder map

All code is under `Assets/Scripts`, in three folders: `Core` (rules), `Level` (level data) and `Presentation` (screen). Each folder is its own assembly: `CoreAssembly`, `LevelAssembly`, and Unity's default assembly for Presentation. The links go one way: Presentation can see Level and Core, Level can only see Core, and Core sees nothing. If a file is in the wrong folder, the project doesn't compile. To find something, first ask: "Is this a rule, level data, or something I see?"

**Core: the game rules (no Unity)**

| Folder | What's inside | Most important file |
| --- | --- | --- |
| `Core/` (root) | Board, goal types, helper logic | `Board.cs`, `LogicLibrary.cs` |
| `Core/Pieces` | Every piece type and its flags | `Piece.cs`, `PieceFlags.cs` |
| `Core/Command` | Player actions: swap, tap, booster | `SwapCommand.cs` |
| `Core/TurnResolveSystem` | The brain that calculates a turn, and the step data | `TurnResolver.cs` |
| `Core/ShapeSystem` | Which shape creates which special piece | `ShapeDefinitions.cs` |
| `Core/SpecialActivation` | Blast areas of special pieces and combos | `ActivationArea.cs` |
| `Core/Booster` | Booster effects | `BoosterRegistry.cs` |
| `Core/RandomSystem` | The randomness interface | `IRandom.cs` |

**Level: level data and the board builder (no scene)**

| Folder | What's inside | Most important file |
| --- | --- | --- |
| `Level/` (root) | Builds a `Board` from level data | `LevelBoardBuilder.cs` |
| `Level/Data` | The level format, the level asset, JSON, goals, the validator | `LevelData.cs`, `LevelValidator.cs` |
| `Level/Elements` | One class for each thing you can place on a level, and their registry | `LevelElements.cs` |

**Presentation: everything you see on the screen (Unity)**

| Folder | What's inside | Most important file |
| --- | --- | --- |
| `BoardView` | Main classes that build the board, read input and play the turn | `BoardController.cs`, `TurnPlayer.cs` |
| `Command` | The factory that turns steps into animation commands, and the commands | `ViewCommandFactory.cs` |
| `Presenter` | The animation recipe of each special piece and combo | `ActivationPresenterRegistry.cs` |
| `EffectViews`, `Effects` | Rocket, light beam, explosion, spark, camera shake | `EffectSpawner.cs` |
| `Level` | Level catalog and progress, goal tracking, HUD, flying icons | `LevelCatalog.cs`, `GoalTracker.cs` |
| `Booster` | Booster buttons and inventory | `BoosterBarController.cs` |
| `Mascot` | Mascot reactions | `MascotView.cs` |
| `Popups` | Win and lose windows | `PopupManager.cs` |
| `Menu`, `Scene` | Main menu, boot, scene change, loading screen | `Boot.cs`, `SceneLoader.cs`, `LoadingScreen.cs` |
| `Setting`, `Audio` | Settings, vibration, sounds | `GameSettings.cs`, `AudioManager.cs` |
| `VisualConfig`, `AnimationConfig` | Visual and timing settings (ScriptableObjects) | `GameAssets.cs`, `AnimationSettings.cs` |
| `Utils` | Helper that finds references automatically | `AutoRef.cs` |

**Important folders outside the code**

- `Assets/Data/LevelAssets`: 50 bundled level files (`LevelAsset` assets).
- `Assets/Data/VisualConfig`, `AnimationConfig`: visual and timing settings.
- `Assets/Resources`: files the code loads by name. Only `AudioConfig` is here now. The folder name must be exactly `Resources`.
- `Assets/Sprites`: sprites sorted by where they are used (`boards`, `particule`, `user_interface/common`, `user_interface/game`, `ringo_sprites`, `backgrounds`) and the sprite atlases (section 9).
- `Assets/AddressableAssetsData`: Addressables settings and groups (section 9).
- `Assets/Prefabs`: piece, cell, effect and UI prefabs.
- `Assets/Scenes`: `Boot` (the only scene in the build list), plus `Menu` and `Game`, which load through Addressables.
- `Assets/Tests`: Core and Level tests.
- `Assets/Scripts/Editor`: tools that only run in the editor.

## 3. The life of a move

When the player swaps two pieces, Core calculates the whole turn before anything moves on the screen. Then the result is turned into animation and played. Step by step:

1. **A finger touches the screen.** `BoardController.Update()` turns the touch position into a cell with `TurnPlayer.WorldToCell()`.
   - If the finger moves more than half a cell, it is a **swap**. The neighbor in the direction of the move is picked and `TrySwap()` is called. The player doesn't need to lift the finger.
   - If the finger lifts without moving, it is a **tap**. On a special piece, `TryActivate()` is called. If a booster is selected, `TryUseBooster()` is called.
   - If a popup is open, or the last turn is still playing (`TurnPlayer.IsBusy`), the input is ignored.
2. **Checks.** `TrySwap()` checks that both cells are on the board and both pieces can move (not locked, not a hole). If one check fails, nothing happens.
3. **A command is created.** `new SwapCommand(board, x1, y1, x2, y2)`. A tap uses `TapCommand`, a booster uses `BoosterCommand`. A command is a package that says "this is what the player wants to do".
4. **Core calculates the turn.** `TurnResolver.Resolve(board, command)` is called. This one call simulates the whole turn (details in section 4): pieces swap, matches are found, special pieces explode, chain explosions happen, pieces fall, new pieces come, toys are collected. The loop continues until there are no new matches.
   - The result is a `List<TurnStepData>`: an ordered list of everything that happened. Each step has a time in milliseconds.
   - If the swap makes no match, the command is undone (`Undo`) and the list is empty. On the screen, the pieces go and come back.
5. **The result is applied.** `ApplyTurnResult()` takes one move away (not for boosters) and gives the `GoalProgressData` in the list to `GoalTracker`. Goal counts are updated in the data right away.
6. **An event is sent.** The `TurnStarted` event is sent. The mascot listens to it and cheers if the turn was big.
7. **Steps become animation.** `TurnPlayer.PlaySwapTurn()` first plays the swap animation. Then `ViewCommandFactory.Build(steps)` turns the step list into timed animation commands, like "at 0.00 s, pop these pieces" and "at 0.25 s, drop this column".
8. **The animation plays.** `TurnPlayer.PlayCommands()` starts each command at its time. Each command moves pieces with DOTween, spawns effects and plays sounds. Icons of goal pieces fly to the top panel with `GoalFlyer`.
9. **The turn ends.** When the animations finish, `PlayTurnAndCheckShuffle()` checks if there is still a valid move. If not, the board is shuffled. Then `FinishTurn()` checks: are the goals done? Are the moves over?
   - If yes, it waits until all flying icons land, then opens the Win or Lose popup.
   - If no, the player can make the next move.

**The most important rule:** after step 4, the new board is already known. Steps 7 and 8 only show this result. No rules are calculated during the animation.

## 4. The Core layer: home of the rules

There is no Unity in Core: `MonoBehaviour`, `GameObject` and `Vector3` can't be used. The assembly setting (`noEngineReferences`) makes this a hard rule. If someone writes Unity code in Core by mistake, the project doesn't compile.

### The board: `Board`

The board is a grid with three layers. Think of the layers of a cake:

| Layer | What it holds | Access | Example |
| --- | --- | --- | --- |
| Floor | The layer under the piece | `GetFloor(x, y)` | Grass |
| Cell | The piece itself, one per cell | `GetCell(x, y)` | Colored piece, rocket, box, toy, hole |
| Overlay | A layer on top of the piece, can cover more than one cell | `GetOverlayPieceAt(x, y)` | Lock, cage |

- Coordinates: `x` grows from left to right, `y` grows **from top to bottom**. `y = 0` is the top row. Pieces fall in the direction where `y` grows.
- Each piece has a unique `Id` (`board.NextId()`). Presentation finds pieces by this Id, not by position. When a piece falls, its position changes but its Id stays the same.
- `Board.Colors` is the list of colors on this board. New pieces that come from the top only use these colors. The level decides it (2 to 4 colors); the default is all four.

### Pieces and flags

Every piece comes from the `Piece` class and has: `Id`, `Color`, `Health` (how many hits to break), `GoalKind` (which goal it counts for) and, most important, **`Flags`**.

The rules look at a piece's flags, not its type. The code doesn't ask "is this a box?". It asks "can this piece move?". Most of the time, a new obstacle is just a new mix of flags.

| Flag | Meaning |
| --- | --- |
| `Movable` | Can be swapped and can fall |
| `CanMatch` | Joins matches |
| `DamageableByNeighbor` | Takes damage when a match happens next to it |
| `DamageableBySpecial` | Takes damage from special piece blasts |
| `Locked` | Has a lock or cage on top, can't move |
| `Void` | No piece here, a hole |
| `Collectable` | Is collected when it reaches the bottom of the board |

| Piece | Class | Flags | Health |
| --- | --- | --- | --- |
| Colored piece | `ColoredPiece` | Movable, CanMatch | 1 |
| Special piece (rocket, TNT, propeller, light ball) | `SpecialPiece`, `RocketPiece` | Movable | 1 |
| Box | `BoxPiece` | DamageableByNeighbor | 1–3 |
| Toy ball | `ToyPiece` | Movable, Collectable | 1 |
| Hole | `HolePiece` | Void | – |
| Lock (overlay) | `LockPiece` | DamageableByNeighbor, DamageableBySpecial | 1 |
| Cage (overlay, 2×2) | `CagePiece` | DamageableBySpecial | 3 |
| Grass (floor) | `GrassPiece` | – | 1 |

### The brain of a turn: `TurnResolver.Resolve()`

This function takes a command, calculates the whole turn and returns a list of steps. In order, it does this:

1. **Check and run the command.** If the swap or booster is not valid, it returns an empty list. If it is valid, `command.Execute()` changes the board.
2. **Two special pieces swapped: combo.** They merge (`ComboMergeData`), and `ComboActivationRegistry` says which combo it is.
3. **Process waiting blasts.** Special pieces that will explode go into a queue (`pending`). They explode one by one. If a blast hits another special piece, that piece is added to the queue too. This is how chain explosions work. `ClearCellsAndEnqueueChains()` does this job.
4. **The match loop.** `MatchLogic.FindMatches()` finds all matches on the board:
   - Matched pieces are cleared. Boxes and locks next to them take damage. Grass under them breaks.
   - Big shapes (4 in a row, 5 in a row, L/T, 2×2) create a new special piece (`SpecialCreatedData`).
   - `AddFillSteps()` makes pieces fall and puts new pieces in empty cells.
   - `TryCollectAtExits()` collects toys that reached the bottom of their column. The empty cell is filled again.
   - If there are new matches, the loop starts again (a cascade). If not, it ends. For safety, it runs at most 100 times.
5. **No match: undo.** If the first round has no match and no special piece exploded, the swap is undone (`Undo`).
6. **Add goal progress.** `GoalProgressData` is added to the end of the list: how many red pieces, boxes, toys and so on in this turn.

### Step data: `TurnStepData`

Each item in the list is a step. Steps only carry data. None of them draws anything.

| Step | What it says |
| --- | --- |
| `ClearPieceData` | These pieces were cleared at this time |
| `DamagePieceData` | This piece took damage, this is its health now |
| `ClearOverlayData` | A lock, cage or grass broke |
| `SpecialCreatedData` | These pieces merged into this special piece |
| `SpecialActivationData` | This special piece exploded and hit these cells |
| `ComboMergeData` | Two special pieces merged |
| `BoosterActivationData` | A booster was used |
| `FallStepData` | These pieces fell from here to there |
| `RefillStepData` | These new pieces came from the top |
| `CollectStepData` | These toys were collected |
| `ShuffleStepData` | The board was shuffled |
| `GoalProgressData` | Goal counts of this turn |

Each hit in a blast step has a time (`HitData.TimeMs`). A rocket going left to right hits each cell a little later. All of these times are in `ActivationTiming.cs`.

### Helper logic: `LogicLibrary.cs`

| Class | Job |
| --- | --- |
| `BoardLogic` | Is the cell valid, can the piece move, where is the column exit (`GetExitY`) |
| `MatchLogic` | Finds matches and the neighbors that will take damage |
| `OrganizationLogic` | Falling (straight and diagonal) and filling with new pieces |
| `SpecialActivationLogic` | Calculates which cells a special piece will hit |
| `MoveLogic` | Is there a valid move on the board, and which one to show as a hint |
| `ShuffleLogic` | Shuffles the board when there are no moves (toys are not moved) |

## 5. Special pieces, combos and boosters: the registry system

Each special piece, combo and booster is its own small class. A **registry** keeps a list that says "for this type, use this class". The code asks the registry instead of using long `switch` blocks.

Think of a restaurant menu. The waiter (`TurnResolver`) doesn't know how to cook the food. He looks at the menu and sends the order to the right cook. To add a new dish, you don't train the waiter. You add one line to the menu and one cook to the kitchen.

| Registry | Key | What it returns | Where |
| --- | --- | --- | --- |
| `ShapeRegistry` | Match shape | Which special piece to create (`ShapeTemplate.Produces`) | `Core/ShapeSystem` |
| `SpecialActivationRegistry` | `PieceKind` | Blast area (`ISpecialActivation`) | `Core/SpecialActivation` |
| `ComboActivationRegistry` | Two `PieceKind`s | Combo effect (`IComboActivation`) | `Core/SpecialActivation` |
| `BoosterRegistry` | `BoosterType` | Cells the booster hits (`IBoosterEffect`) | `Core/Booster` |
| `ActivationPresenterRegistry` | `PieceKind` | Animation recipe of the blast (`IActivationPresenter`) | `Presentation/Presenter` |
| `ComboPresenterRegistry` | Two `PieceKind`s | Animation recipe of the combo | `Presentation/Presenter` |
| `LevelElements` | Layer + letter | The element that checks and places one thing on a level (`ILevelElement`) | `Level/Elements` |

**Each special piece has two halves.** The Core half (`RocketActivation`) answers "which cells are hit, and when?". The Presentation half (`RocketPresenter`) answers "how does it look on screen?". They don't know each other. Only the `SpecialActivationData` step goes between them.

### Shapes

`ShapeDefinitions.RegisterAll()` defines all shapes as `true/false` grids. Each shape has a **priority**: if the same pieces fit more than one shape, the higher priority wins. So 5 in a row doesn't count as both a 4 and a 5. It only creates a light ball.

| Shape | Creates |
| --- | --- |
| 4 in a row | Rocket (horizontal or vertical, based on the row's direction) |
| 5 in a row | Light ball |
| L or T | TNT |
| 2×2 square | Propeller |

### Combos

`ComboActivationRegistry` sorts the key, so Rocket + TNT and TNT + Rocket are the same entry. All 10 pairs are registered. The light ball's combos with rocket, TNT and propeller use the same class (`LightBallDefaultCombo`): it turns the most common color into that type.

Blast sizes are constants in `ActivationArea.cs` (for example `TntRadius = 2` → 5×5, `TntComboRadius = 4` → 9×9). To change an area, you only change this number.

### Boosters

- **Hammer, Row, Column** work in Core through `BoosterRegistry`. `BoosterCommand` gets the cells to hit from the registry, then uses the same function as special piece blasts (`ClearCellsAndEnqueueChains`). So if a booster hits a special piece, that piece explodes too.
- **Shuffle** doesn't pick a cell. It runs right away when the button is pressed: `BoosterBarController` sends the `InstantBoosterRequested` event, and `BoardController` calls `TurnResolver.ResolveShuffle()`.
- Booster counts are saved in `BoosterInventory` (`PlayerPrefs`). Each booster starts with 3. Using a booster doesn't cost a move.

## 6. The Presentation layer: the game on screen

Presentation takes the step list from Core and turns it into timed animations. It has four main parts.

### `BoardController`: the conductor

It is the center of the Game scene and connects everything:

- **Level start (`Start`):** gets the level data from `LevelCatalog` using `LevelProgress.CurrentIndex`, builds the `Board` with `LevelBoardBuilder`, fits the camera, creates the visuals of every cell, floor and overlay (`SpawnBoardViews`), and sets up `GoalTracker` and the HUD.
- **Input (`Update`):** turns touches into swap, tap or booster (section 3).
- **Turn flow:** creates the command, gives it to `TurnResolver`, applies the result and asks `TurnPlayer` to play it.
- **Hint:** if the player doesn't move for a while, it finds a valid move with `MoveLogic` and shows it.
- **End of level:** checks win or lose, opens the popup, calculates stars (`LevelStars.Rate`) and handles the +5 moves continue.
- **Camera (`FitCameraToBoard`):** measures the real edges of the top and bottom panels on screen and fits the board in the space between them. On every screen ratio, the board stays clear of the panels.
- **Events:** `TurnStarted`, `MovesChanged`, `HintShown`, `LevelEnded`, `LevelResumed`. Parts like the mascot listen to them. `BoardController` doesn't know the mascot.

### `TurnPlayer`: the stage director

- Keeps the on-screen version of each piece (`PieceView`) in a dictionary by Id: `GetView(pieceId)`. Steps describe pieces by Id, so this is how the right visual is found.
- Converts between cells and world positions: `CellToWorld(x, y)` and `WorldToCell(pos)`.
- Keeps piece visuals and effects in a pool. A cleared piece is not destroyed. It goes back to the pool and is used again for a new piece. This reduces garbage collector (GC) stutters on mobile.
- Plays the turn (`PlaySwapTurn`, `PlayTapTurn`, `PlayShuffleTurn`). While it plays, `IsBusy` is true and new input is not accepted.

### `ViewCommandFactory`: the timeline builder

It turns the step list into `(start time, animation command)` pairs. It works like a film editor: it decides which scene starts at which second.

A turn moves forward in **waves**. One wave works like this:

1. **Hits.** Blasts and clears are placed with the milliseconds from Core: `At(timeMs) = wave start + timeMs / 1000`. Pieces hit at the same time are grouped into one `ClearPiecesViewCommand`. Each hit updates "when was the last hit" with `MarkHit`.
2. **Fall.** A short time after the last hit (`FallDelay`), pieces start to fall and new pieces come (`FallViewCommand`, `RefillViewCommand`).
3. **The wave ends.** When the longest fall ends, the next wave (cascade) starts from there (`EndWave`).

Result: first the blasts finish, then the pieces fall, then new matches explode. Everything happens in order, without overlapping.

### Animation commands: `IViewCommand`

Each command has two members: `Execute()` (start the animation) and `Duration` (how long it takes). `TurnPlayer.PlayCommands()` puts all of them into one DOTween `Sequence` as callbacks that run at their time, and waits for the sequence to finish.

| Command | What it does |
| --- | --- |
| `ClearPiecesViewCommand` | Pops pieces, plays effects and sounds |
| `DamageViewCommand` | Damage animation on a box or lock |
| `FallViewCommand`, `RefillViewCommand` | Drops pieces, brings new ones from the top |
| `SpawnSpecialViewCommand`, `MergeToAnchorViewCommand` | Pieces merge into a special piece |
| `RocketFlyViewCommand`, `PropellerFlyViewCommand`, `TntExplosionViewCommand`, `LightBeamStartViewCommand`... | Special piece blast shows |
| `HammerStrikeViewCommand` | Hammer hit |
| `CollectViewCommand` | A toy jumps and flies to its goal |
| `ShuffleViewCommand` | The board shuffles |
| `ShakeViewCommand` | The camera shakes |

The factory doesn't write special piece shows itself. It gets the right presenter from `ActivationPresenterRegistry` and asks it for commands (section 5).

### Visual settings

- **`GameAssets`** (ScriptableObject): all prefab references and the level catalog in one place. Only the Game scene may reference it (section 9).
- **`AnimationSettings`**: timings like fall speed, pop duration and flight duration. To tune the game feel, you change this, not the code.
- **`*VisualConfig`**: sprites of pieces, boxes, cages, locks and grass, and break effects.
- **`AutoRef`**: classes find their own children by name (`AutoRef.Child<T>(this, "ui_text_moves")`), scene objects (`AutoRef.InScene<T>()`) and assets (`AutoRef.Asset<T>()`) in `OnValidate`. There is almost no manual drag and drop in the Inspector. Because of this, **object names matter**: if you rename an object, the reference breaks and the Console shows an `[AutoRef] ... not found` warning.

## 7. Levels, goals and HUD

A level is plain data: the board size, the move limit, the colors, the goals and what is on each cell. The same data can come from an asset in the project or, later, from a JSON file on a server. Goals are updated in the data right away, and on the screen when the icons arrive.

### Level data: `LevelData`

A level is saved as text rows: one string for each board row, one letter for each cell. There are three row lists, one for each board layer, so one cell can have a piece, a floor under it and an overlay on top of it at the same time.

```json
{
  "width": 5, "height": 4, "moves": 20,
  "colors": ["Red", "Yellow", "Blue", "Green"],
  "stars": { "twoScore": 0, "threeScore": 0 },
  "cells":    ["#...#", ".BOB.", ".....", "r...y"],
  "overlays": [".....", ".....", ".L.C.", "....."],
  "floors":   [".....", "g...g", ".....", "....."],
  "goals": [
    { "type": "ClearBox", "count": 2 },
    { "type": "CollectColor", "color": "Red", "count": 15 }
  ]
}
```

| Layer | Letter | Meaning |
| --- | --- | --- |
| Cell | `.` | A random colored piece |
| Cell | `#` | Hole (no cell) |
| Cell | `B`, `2`, `1` | Box with 3, 2, or 1 HP |
| Cell | `O` | Toy ball |
| Cell | `r` `y` `b` `g` | A fixed red, yellow, blue or green piece |
| Cell | `R` `V` | Rocket (horizontal, vertical) |
| Cell | `T` `P` `X` | TNT, propeller, light ball |
| Overlay | `L` | Lock |
| Overlay | `C` | Cage. The letter is the top-left cell of the 2×2 cage |
| Floor | `g` | Grass |

On every layer, `.` means "nothing special here". The same letter can mean different things on different layers (`g` is a green piece on the cell layer and grass on the floor layer), because the layer is part of the key.

- `colors`: the colors of this level, written by name. Random pieces and new pieces from the top only use these colors.
- `stars`: final score thresholds for 2 and 3 stars. Set both score thresholds to 0 to use automatic estimates (section 8).
- `goals`: the goal type as text. `color` is only used by `CollectColor`.

Goal types (`GoalType`): `CollectColor` (collect a color), `ClearBox` (break boxes), `ClearLock` (break locks), `ClearGrass` (clear grass), `CollectToy` (collect toys).

### The files of the level system

| File | Assembly | Job |
| --- | --- | --- |
| `LevelData` | Level | The level format above. Plain C#, can be written as JSON |
| `LevelAsset` | Level | A ScriptableObject that holds one `LevelData`. This is how a level is saved in the project |
| `ILevelSource` | Level | The "give me level N" interface. The game only knows this, not where the level comes from |
| `LevelJson` | Level | `LevelData` ↔ JSON text, for online levels |
| `ILevelElement`, `LevelElements` | Level | One class for each thing you can place, and the registry that finds it by layer + letter |
| `LevelValidator` | Level | Checks a level before it is saved or played |
| `LevelBoardBuilder` | Level | Builds a `Board` and the goal list from `LevelData` |
| `LevelGoal` | Level | One goal as the game uses it: type, color, target count |
| `LevelCatalog` | Presentation | The levels in the build, in order. Implements `ILevelSource`. Fills itself from `Data/LevelAssets` |
| `LevelProgress` | Presentation | Which level the player is on (`CurrentIndex`) and their stars (`PlayerPrefs`) |
| `LevelBot` | Level | A greedy bot that plays a level with fixed seeds. Reports win rate, moves and difficulty |
| `LevelGenerator` | Level | Builds random levels from pieces, with mirror and difficulty options |
| `LevelEditing` | Level | The editing operations used by the editor window: paint, erase, resize, colors, goals |
| `LevelEditorWindow` | Editor | The `Match3 > Level Editor` window. Uses `LevelEditing`, the validator, the bot and `Export JSON` |
| `RemoteLevelSync` | Presentation | Downloads `index.json` and new level files in the background, checks their sha256 and saves them to the cache |
| `RemoteAwareLevelSource` | Presentation | An `ILevelSource` that uses cached remote levels first and falls back to the bundled ones |

### Online levels and editor tools

The local [LevelCatalog](../Assets/Data/VisualConfig/LevelCatalog.asset) contains levels 1–50 in numeric order. Firebase Hosting serves levels 51–100 from [the v2 manifest](../firebase-hosting/public/levels/v2/index.json). Each manifest entry includes a level ID, revision, file and SHA-256 hash. The older v1 files remain in a separate path.

`RemoteLevelSync` runs in the background from Boot. It downloads missing revisions into `Application.persistentDataPath/levels-v2`, checks their hashes and publishes the new local index only after all required files are present. `RemoteAwareLevelSource` reloads its index when the cache generation changes. It uses the indexed cached level when available, then the bundled catalog. A fresh offline installation can play levels 1–50. A device with the complete cached campaign can also play levels 51–100 offline.

| Editor tool | Workflow |
| --- | --- |
| **Match3 → Level Editor** | Create, duplicate and edit `LevelAsset` files. Paint the cell, overlay and floor layers, adjust sizes, colors, moves and star thresholds, and add color goals. Validate before saving or exporting and use **Play** to launch the selected board through Boot. |
| **Match3 → Level Generator** | Choose dimensions, colors, piece counts, a color goal, mirroring, seed and target difficulty. Validate a generated board, create an asset and open it in the editor for bot tuning. |
| **Bot panel** | Run seeded playtests in the background. The bot scores legal candidates on board copies, favors goal progress and useful specials, and reports win rate, suggested moves and stars, and the most persistent goal. Review the result before applying it. |
| **Export JSON** | Write a validated, standalone level file. For a remote release, add it to the manifest, increment its content revision when replacing published content, and update its SHA-256. |

### Elements: one class for each thing

Each thing you can put on a level is an **element**: `HoleElement`, `BoxElement`, `ToyElement`, `ColorElement`, `SpecialElement`, `LockElement`, `CageElement`, `GrassElement`. An element knows everything about itself:

| Member | Example: the lock |
| --- | --- |
| `Code` and `Layer` | `'L'` on the overlay layer |
| `DisplayName` | "Lock" (shown in the level editor) |
| `AutoGoal` | `ClearLock`: placing a lock suggests this goal |
| `CanPlace(level, x, y, out reason)` | Not on a hole, not on a box, not inside a cage |
| `Place(board, x, y)` | Adds a `LockPiece` and locks the piece under it |

The builder, the validator and the level editor don't know what a lock is. They ask `LevelElements` for the element and call it. It is the same registry idea as in section 5.

### How a level becomes a board

`LevelBoardBuilder.Build(level, random)` works in this order:

1. Create an empty `Board` and set its colors.
2. Place the **cell** layer: holes, boxes, toys, fixed colors, special pieces.
3. Fill every empty cell with random pieces in the level's colors (`FillAllEmptyCells`). The fill doesn't create matches at the start.
4. Place the **floor** layer (grass).
5. Place the **overlay** layer (locks, cages). Overlays come last because they lock the piece under them, so that piece must already exist.

An unknown letter throws an error instead of being skipped. A broken level should fail loudly, not be played wrong. `BuildGoals(level)` turns the text goals into `LevelGoal`s for `GoalTracker`.

Then `BoardController.SpawnBoardViews()` creates visuals for whatever is on the board. There is no code for a specific obstacle: an overlay's size and position come from the cells it covers, so the 2×2 cage needs nothing special.

### The validator: `LevelValidator`

`Validate(level)` returns a list of errors. An empty list means the level is good. It checks:

- The size is between 3 and 10, moves are above 0, and there are at least 2 valid colors.
- Each row list has the right number of rows, and each row has the right length.
- Each letter is a known element, and each element's `CanPlace` rule passes.
- Each goal has a known type and a count above 0. A color goal uses one of the level's colors. A goal like `ClearBox 5` is rejected if the board has fewer than 5 boxes.

### `GoalTracker`: the goal accountant

- Takes the `GoalProgressData` at the end of each turn (`ApplyProgress`) and lowers the remaining counts. `IsComplete()` says if all goals are done.
- It also gives Core a **target priority** (`ITargetPriority.GetPriority`). The propeller uses it to pick where to fly. Core doesn't know `GoalTracker`. It only knows the `ITargetPriority` interface.

| Priority | Cell |
| --- | --- |
| 3 | The cell under a toy (clearing it drops the toy); an overlay that only special pieces can break |
| 2 | A box, lock or grass that is a goal |
| 1 | A piece of a color you need to collect |
| 0 | A cell that has nothing to do with the goals (the toy itself is 0, because it can't be broken) |

### HUD and flying icons

- `HudController` manages the level number, moves left and goal slots (`GoalSlotView`) in the top panel.
- When a goal piece is cleared, `GoalFlyer.TryFly()` flies its icon from the piece to its slot. Overlays like locks and grass send a spark (`GoalSpark`) instead of an icon. `GoalIconConfig` says which one sends what.
- The number in the slot goes down when the icon **arrives** (`OnIconArrived`). So the player sees the number drop together with the icon.
- When the level ends, `WaitForFlights()` waits for all icons in the air to land (max 2 s). Then `SyncGoals()` matches the numbers with the data and the popup opens.
- The Canvas uses "Screen Space - Camera" mode and flying icons are drawn at `SortingOrders.Flight`, so they appear in front of the UI.

### The mascot: `MascotView`

Ringo listens to `BoardController`'s events and changes his mood. Nobody tells him "cheer now". He decides by himself.

- **Huge turn** (light ball combo or 25+ pieces) → cheers a lot. **Good turn** (combo, special piece, toy collected or 10+ pieces) → cheers.
- **3 moves left** → worried. **1 move left** → sad.
- Tips his hat on a win, gets sad on a loss. Reacts when a hint is shown. If nothing happens for a long time, he moves on his own.
- All thresholds and sprites are in `MascotConfig`.

## 8. Game flow and screens

The game has three scenes: **Boot**, **Menu** and **Game**. Boot only starts the game. Every change between Menu and Game goes through `SceneLoader`, with the loading screen.

### The path between screens

1. **The app opens → Boot scene.** It is the only scene in the build list. `Boot` starts Addressables, loads the loading screen prefab, gives it to `LoadingScreen.Register()` and then calls `SceneLoader.LoadMenu()`.
2. **Menu scene.** `MenuController` brings in the logo and the Play button with animation. The button shows the next level: "LEVEL 7". The level index is clamped to the number of levels, so after the last level the last one is played again until new levels arrive.
3. **Play is pressed → loading screen → Game scene.** `SceneLoader.LoadGame()` → `LoadingScreen.LoadScene("Game")`.
4. **The game is played.** The loop in section 3 repeats on every move.
5. **Win → Win popup.** Stars are shown. When Continue is pressed, `LevelProgress.CurrentIndex` goes up by one and the game returns to the Menu.
6. **Lose → Lose popup.** The remaining goals are shown. There are two choices:
   - **+5 moves:** the level continues from where it stopped (`ContinueWithExtraMoves`). It can be used once per level. On the second loss, the button is visible but faded and can't be pressed.
   - **Retry:** the Game scene loads again from the start, with the loading screen.

### Star rating

After the player completes the goals, the final score is the board score plus 100 points for each remaining move. The win popup shows both amounts and their total. Using the extra-moves continue awards one star.

Level Editor exposes two- and three-star thresholds as `stars.twoScore` and `stars.threeScore`. The bot recommends thresholds from the 50th and 80th percentiles of winning final scores at the selected move limit. Earlier assets and remote JSON still load. Their move thresholds get automatic score estimates using 60 points per played move until explicit scores are authored.

### Loading screen: `LoadingScreen`

- The prefab is an Addressables asset with the address `LoadingScreen`. It is not placed in any scene: `Boot` loads it and registers it, then the first scene change creates it and keeps it alive between scenes with `DontDestroyOnLoad`.
- Order: the screen fades in like a curtain → the new scene loads in the background (`Addressables.LoadSceneAsync`) → the bar fills → the scene opens → the curtain fades out.
- It stays on screen for at least 0.6 s, so it doesn't flash on fast loads. Clicks are blocked while loading, and a second load can't start.
- When hidden, its Canvas is fully off, so it costs nothing to draw.
- If a scene can't be loaded (a missing or broken bundle), it logs an error and hides itself instead of getting stuck.

### Popups: `PopupManager`

- A popup opens with a call like `PopupManager.Show<WinPopup>()`. Each popup comes from `PopupView` and uses the same open animation.
- `PopupManager.Awake()` hides all popups when the game starts. So popups can be saved in the scene either open or closed.
- While a popup is open, `IsAnyOpen` is true and `BoardController` ignores touches on the board.

### Settings, sound and vibration

- **The settings menu** is only in the Menu scene. `SettingsDropdownView` slides down the music, sound and vibration buttons when the gear button is pressed. Clicking outside closes it.
- **`GameSettings`** saves each setting in `PlayerPrefs` and sends a `Changed` event when it changes. `SettingToggleView` updates each button's on/off look. It knows which setting a button is from the object's name.
- **`AudioManager`** creates itself the first time it is called and lives between scenes. It reads the sound list from `Resources/AudioConfig`.
  - Sounds play with `AudioManager.Play(SoundId.X)`. 8 channels (AudioSources) are used in turn.
  - The same sound can't play too often (`MinInterval`), and its pitch changes a little each time (`PitchVariation`). When 30 pieces pop at once, you hear a full sound instead of harsh noise.
  - `UIButtonSound` plays a click sound when added to a button.
- **`Haptics.Vibrate()`** vibrates the phone if vibration is on. It is used for combo merges, the light ball and winning.

### Progress, reward wheel and collections

`MetaProgress` stores a versioned JSON snapshot in `PlayerPrefs`. It keeps the best star count per level, total stars, wheel bank, spins, pending menu star flights, booster balances, owned card IDs and claimed set IDs. It retains legacy keys for compatibility. Level progress and audio settings also use `PlayerPrefs`. Improving a level's best score adds only the new stars. The menu waits for the loading transition before playing queued star flights.

`WheelService` selects a weighted segment and commits its reward with the consumed spin. The configured star threshold grants additional spins. Boosters go to the same inventory used in gameplay. The collection tab and card packs unlock after level 10. A pack draws three distinct cards with rarity weights. An already owned card awards one star. Completing a set grants three of each booster once per set ID. While the collection is locked or all sets are complete, a card-pack segment pays five stars.

`CollectionCatalogSource` loads `collection/catalog` during Boot and retains the successful Addressables handle for the session. An unavailable or invalid remote catalog falls back to the bundled `CollectionCatalog`. The wheel and collection page read the same selected catalog. The grid uses `CollectionSetView`, `CollectionCardView` and a two-column layout. Unknown cards show the locked artwork. `CardPackReveal` reuses one scene-placed prefab. New cards fly to the collection tab and duplicates turn into stars that fly to the wheel bar. Keep card and set IDs stable across updates.

## 9. Assets and memory: atlases and Addressables

| Group | Location | Contents |
| --- | --- | --- |
| `Scenes` | Local | `Menu` and `Game` in the same scene group, using Pack Together |
| `UI` | Local | `LoadingScreen` |
| `Shared` | Local | `atlas_ui_common` |
| `Collection Remote` | Firebase Hosting | `CollectionCatalogRemote` at `collection/catalog`, with its referenced card sprites |

### Sprite atlases

- `atlas_ui_common` has explicitly selected shared UI sprites, including stars and the shuffle icon.
- `atlas_ui_game` has explicitly selected gameplay UI.
- `atlas_ui_menu` has explicitly selected menu, wheel and collection UI.
- `atlas_board` uses the board and particle folders as packables. `ringo_sprite_atlas` packs the mascot's sprite group.
- Keep large standalone backgrounds and remote card artwork outside the local UI atlases. Check the build report for actual dependencies and duplication, including artwork shared by the bundled and remote catalogs.

### Content build and publishing

1. For regular editor work, open `Boot.unity` and use **Use Asset Database**. For **Use Existing Build**, use bundles built for the test platform. Android shaders may render pink in the Windows editor, so validate Android bundles on a device.
2. For an Android release, activate the Android Build Profile and set its **Player Settings → Version**. The Addressables override reads `PlayerSettings.bundleVersion`. The project's build script refreshes the value for a full build. A shipped catalog must match the local bundles in its APK.
3. Build via **Build Profiles → Build And Run** or **Addressables Groups → Build → New Build → Default Build Script** for content only. Android player builds build Addressables automatically. Check the build report and keep the corresponding `addressables_content_state.bin` for content updates.
4. Stage the matching catalog, hash and remote bundles from `ServerData/Android` in `firebase-hosting/public/addressables/Android`. Keep the catalog and required remote bundles for any Android release that is still supported.
5. From `firebase-hosting`, run `firebase.cmd deploy --only hosting --project circus-royale-levels-host`. This publishes both the levels and Addressables staged in `public`. For a card-only change to a shipped build, use **Update a Previous Build** with that build's content state and publish the matching output.
6. Check the new catalog and bundle URLs. Test on Android with a fresh online install, a cached launch and a fresh offline launch. For collection checks, use a save that has completed level 10.

### Performance checks before the Android release build

Earlier Android captures are archived in [docs/images](images). Repeat the measurements with the current content and record the phone model, resolution, build version, graphics settings and profiler options. Use a Development Build connected to the device.

| Scenario | What to record |
| --- | --- |
| Cold boot, cached boot and offline boot | Time to usable menu and level or catalog availability |
| Menu → Game → Menu, repeated | Texture and render texture memory, retained objects, frame-time spikes |
| Cascades, combos and repeated pooled effects | CPU/GPU frame time, GC Alloc, draw calls and visual reset state |
| Wheel, pack reveal and collection scroll | Frame time, allocations and the first load of sprites |
| Android Addressables content build | Bundle sizes and duplicate dependencies |

Use the Unity Profiler, Memory Profiler, Frame Debugger where available, and Addressables Build Report. Results from the current version are pending.

## 10. Tests

Run the Edit Mode suite in Unity Test Runner. Core tests run without scene dependencies. Integration checks can use Unity assets and scenes.

**To run them:** Window → General → Test Runner → EditMode tab → Run All.

| Area | Coverage |
| --- | --- |
| Core | Swaps, match shapes, special activation and timing, boosters, floor damage and toy collection |
| Level | JSON round-trip, board construction and validation, editing, generation and deterministic bot simulations |
| Meta | Card ownership and duplicates, set completion, wheel rewards and saved progression |

### How to read a test

Each test has three steps: **set up, act, check.**

1. **Set up:** a small board is drawn with letters. For example, `"RRB"` means red, red, blue in one row. A toy is `O`, a hole is `H`.
2. **Act:** a command is given: `TurnResolver.Resolve(board, new SwapCommand(...))`.
3. **Check:** the returned step list and the board are checked: "was the toy collected?", "did the goal count go up by 1?".

The name also says what is tested: `Toy_HitByRocket_IsNotDestroyed` = "a toy is not destroyed when a rocket hits it".

## 11. Recipes: how to add something new

The real test of an architecture is how easy it is to add new content. None of these recipes need a change in `TurnResolver`.

### A new level

1. In the `Assets/Data/LevelAssets` folder, right click → Create → Match3 → **Level Asset**. Use a number in the name so the order is right (`Level-21`).
2. In the Inspector, fill in `Data`: size, moves, colors, the `cells` rows (and `overlays`, `floors` if needed) and the goals. Each row must be exactly `width` letters long.
3. Right click the `LevelCatalog` asset → **Refresh From Data/LevelAssets**. The new level is added to the list.
4. In the editor, jump to that level with `LevelDebugger` and try it (keys `[` and `]`).

The Level Editor window (`Match3 > Level Editor`) can do steps 1 and 2: you paint the level on a grid, it checks the level with `LevelValidator` before saving, and `Export JSON` writes the file for the online host. The bot in the same window runs the level with fixed seeds to check its difficulty.

### A new obstacle

1. **Core:** write a new class under `Core/Pieces`. Pick the right layer: `Piece` if it sits in the cell, `OverlayPiece` if it covers the top, `FloorPiece` if it sits under. Give it flags, health and (if it is a goal) a `GoalKind`.
2. Add a new value to `PieceVisualType`. If it will be a goal, add one to `GoalType` too.
3. **Test:** write a test for its behavior (for example "does a rocket damage it?").
4. **Placing it:** under `Level/Elements`, write a class that implements `ILevelElement`. Pick a free letter and its layer, write its `CanPlace` rules, set `AutoGoal` if it is a goal, and create the piece in `Place`. Add one line for it in `LevelElements`, and a test in `LevelBoardBuilderTest`.
5. **Visuals:** add a `VisualConfig` for its sprites or extend an existing one. If it is a goal, add its icon to `GoalIconConfig`. No spawn code is needed: `SpawnBoardViews` creates the visual for any piece on the board.

If you pick the right flags, the rules for matching, damage, falling and shuffling work on the new obstacle by themselves.

### A new special piece

1. Add a new value to `PieceKind`.
2. Add the shape that creates it to `ShapeDefinitions.RegisterAll()`, with a grid and a priority.
3. Write a class that implements `ISpecialActivation`: it returns which cells it hits and at which millisecond. Register it in `SpecialActivationRegistry`. Put the area size in `ActivationArea` and the timing in `ActivationTiming`.
4. For its combos with other special pieces, write `IComboActivation` classes and register them in `ComboActivationRegistry`.
5. **Visuals:** write a presenter that implements `IActivationPresenter` and register it in `ActivationPresenterRegistry`. Add new `IViewCommand`s if needed. Add the sprite to `SpecialVisualConfig`.
6. Write its tests.

### A new booster

1. Add a new value to `BoosterType`.
2. If the booster picks a cell, write a class that implements `IBoosterEffect` and register it in `BoosterRegistry`. Damage and chain explosions come for free.
3. Add its button and sprite to the booster bar.
4. Write its test.

### A new sprite

1. Put it in the folder for where it is used: `Sprites/boards` (on the board), `Sprites/user_interface/game` (game UI), `Sprites/user_interface/common` (menu and game), `Sprites/backgrounds` (big single images).
2. For UI sprites, add the asset to the matching common, game or menu atlas. Board sprites are packed from the atlas folders.
3. If the menu and the game both use it, it must be in `common`. Then run Analyze to check for duplicates.

### A new scene

1. Add the scene to the `Scenes` Addressables group and give it a short address (for example `Shop`).
2. Load it with `LoadingScreen.LoadScene("Shop")` through a new `SceneLoader` method. Don't add it to the build list.
3. Build the Addressables content again and run Analyze.

### A new sound

1. Add a new value to `SoundId` (write the numbers out, don't change the existing ones).
2. Add a row for that id in `Resources/AudioConfig` and drag in the sound file.
3. In code, call `AudioManager.Play(SoundId.NewSound)`.

### Tuning the game feel

- **Speeds and durations** (fall, pop, flight): the `AnimationSettings` asset. You can change it without code, even while the game is running.
- **Blast timings** (rocket delay per cell, chain delay): `ActivationTiming.cs`. These are in Core, so they must pass the tests.
- **Mascot reactions:** `MascotConfig`.

## 12. Glossary

| Term | Meaning |
| --- | --- |
| Core | The C# layer that calculates the game rules, with no link to Unity |
| Presentation | The Unity layer that shows Core's result on screen |
| Command (`ICommand`) | One player action: swap, tap or booster |
| Turn | Everything from a command until the board stops moving |
| Step (`TurnStepData`) | The data of one event in a turn: a clear, a fall, a blast... |
| Cascade | New matches that happen by themselves after pieces fall |
| Wave | One blast + fall cycle in the animation; each cascade is a new wave |
| Flag (`PieceFlags`) | A property that says what a piece can do: can it move, can it match... |
| Overlay | A layer on top of a piece: lock, cage |
| Floor | A layer under a piece: grass |
| Registry | A "for this type, use this class" list; used instead of `switch` |
| Presenter | The animation recipe of a special piece or combo |
| View command (`IViewCommand`) | One animation that starts at a set time |
| Pool | Keeping cleared visuals to use them again, instead of destroying them |
| Deterministic | Giving the same result every time with the same input |
| `IRandom` / seed | The randomness interface; the same seed gives the same random numbers |
| Target priority (`ITargetPriority`) | Which cell a targeting piece, like the propeller, will pick |
| Exit | The lowest cell without a hole in a column; a toy is collected when it gets here |
| ScriptableObject | A Unity asset file that holds settings without changing code (levels, configs) |
| Level data (`LevelData`) | A level as plain data: size, moves, colors, goals and letter rows for each layer |
| Element (`ILevelElement`) | One thing you can place on a level (box, lock, grass...) with its letter, rules and placing code |
| Validator | The class that checks a level and lists what is wrong |
| Remote level | A level downloaded from the online host and cached on the phone. Used before the bundled copy |
| `ILevelSource` | Where levels come from: the cached online levels first, then the levels in the build |
| Assembly (`.asmdef`) | A group of code compiled together. It decides which code can see which code |
| `AutoRef` | A helper that finds references automatically by object name |
| Event | A class announcing "this happened"; listeners give their own reaction |
| Addressables | Unity's system for loading assets by address, from bundles, only when they are needed |
| Bundle | A package of assets that is loaded and released together |
| Sprite atlas | Many small sprites packed into one texture |
| Boot scene | The first, almost empty scene that starts Addressables and opens the menu |
