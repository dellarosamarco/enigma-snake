# Enigma Snake: rules and structure

A snake puzzle seen from the side. The original project had one idea worth keeping: a snake that moves one step at a
time, grows when it eats and is pulled down by gravity. Its two levels, prefabs and physics were replaced.

## Rules

1. One swipe is one step of the head; the body follows. The head cannot enter walls, thorns, cracked bricks, closed
   gates, the body, or leave the board. It may enter the cell that the tail is leaving, if the snake is longer than two.
2. After each step everything without support falls, cell by cell. The snake is rigid while it falls and is held if any
   part of it rests on something: wall, closed gate, cracked brick, fruit, sour berry, or a crate that is itself held.
3. **Fruit** adds one part. The **portal** opens when no fruit is left. The level is won when the head is in the open
   portal, also while falling.
4. Falling out of the board or on **thorns** is a mistake: the move is not counted and the position goes back.
5. **Crates** are pushed one at a time, in any direction. They fall, hold the snake and may lie on thorns and plates.
   A crate that falls out of the board is gone.
6. A **sour berry** removes one part. A snake of two parts cannot eat it.
7. A **cracked brick** crumbles at the end of the move in which what lay on it (snake or crate) has left it. Then things
   may fall again.
8. **Gates** are open while the snake or a crate is on at least one **plate**. A gate does not close on what is inside.
9. The **orb** turns gravity over each time the head steps into it. Falling through it does nothing.

## Content

| World | New | Levels | Fewest moves |
|---|---|---|---|
| 1. Meadow | falling, fruit, portal | 12 | 4 to 25 |
| 2. Thorns | thorns | 12 | 9 to 33 |
| 3. Warehouse | crates | 12 | 10 to 37 |
| 4. Sour orchard | sour berries | 12 | 10 to 40 |
| 5. Ruins | cracked bricks | 12 | 11 to 43 |
| 6. Mechanism | plates and gates | 12 | 12 to 46 |
| 7. Orbit | gravity orbs | 12 | 13 to 50 |
| 8. Enigma | everything together | 12 | 14 to 53 |

Plus 183 puzzles of the day. With their mirror images they last 366 days without a repetition. The date of the phone
chooses the puzzle, so no network is needed; the last seven days stay open.

- **Unlocking**: 3 levels ahead are always open in a world; 8 solved of 12 open the next world.
- **Stars**: 3 for the fewest possible moves, 2 for up to 25% more, 1 for any solution. A hint limits a level to 2.
- **Hints**: 5 at the start, one more for each level first finished with 3 stars and for each puzzle of the day. A hint
  shows the next 3 moves of a shortest solution from the current position. If the position is a dead end, the game goes
  back to the last good one, free of charge. Undo is free and unlimited.
- An unfinished attempt is saved and goes on after the app was closed. All levels solved: ending screen.

## Proof that every level can be solved

- `Assets/Scripts/Core/Solver.cs` visits every reachable position, breadth first, without heuristics. The first solution
  it finds is therefore a shortest one, and "unsolvable" is a proof. The game uses the same class for the hints.
- `Tools/Tests` solves all levels again and requires that the stored number of moves is the minimum, then plays every
  stored solution in a game session, mirrored puzzles included.
- `Tools/verify_levels.py` is a second implementation of the rules, written apart, that replays every solution.

`Tools/Generator` creates the levels: random starts, improved step by step, measured by the solver (length, dead ends,
turns). It then removes each tile that does not change the length of the solution, and rejects a level if its new mechanic can be
taken away without changing the solution. The first 3 levels are made by hand. Same seeds, same levels.

## Code

| Folder | Content |
|---|---|
| `Assets/Scripts/Core` | Pure logic, no Unity: rules, solver, hints, unlocking, daily puzzle, save format |
| `Assets/Scripts/Game` | Unity side: `App` (start, navigation), `GameScreen`, `BoardView`, `Menus`, `Ui`, `Art`, `Sound`, `Loc`, `Tour` |
| `Assets/Editor` | `EsBuild` (Tour, TestApk, Release), `EsImport` (import settings) |
| `Tools` | Level generator, tests, level checker, picture and sound generator |

## Commands

```
dotnet test Tools/Tests
python3 Tools/verify_levels.py
dotnet run -c Release --project Tools/Generator     # rewrites the levels, about 15 minutes on 4 cores
python3 Tools/make_assets.py                        # rewrites pictures and sounds
Unity -batchmode -projectPath . -buildTarget Android -executeMethod EsBuild.Tour -logFile tour.log      # no -quit, no -nographics
Unity -batchmode -quit -projectPath . -buildTarget Android -executeMethod EsBuild.TestApk -logFile apk.log
Unity -batchmode -quit -projectPath . -buildTarget Android -executeMethod EsBuild.Release -logFile aab.log
```

`EsBuild.Tour` plays the 96 levels with the stored solutions, saves pictures in `Screenshots/`, lists the assets for which a
placeholder was used (`[tour]` in the log) and ends with exit code 0 or 1. `Release` needs `BB_KEYSTORE`, `BB_KEYSTORE_PASS`,
`BB_KEY_ALIAS`, `BB_KEY_PASS`, `BB_VERSION_CODE`, `BB_VERSION_NAME`, `BB_OUTPUT`; keys are never stored in the project.
The scene is empty and is created by these methods: `App` starts by itself.
