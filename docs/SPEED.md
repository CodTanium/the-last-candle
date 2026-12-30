# Smooth fights: where the short stops came from

**What:** why the picture stood still for a moment in big fights, and what stops it now.
**Where:** `Runtime/Ready.cs` · `Assets/StreamingAssets/ready.graphicsstate` · `Editor/Builder.cs` (`Trace`) · tests `FightReal`, `FightRun`, `TheLastCandle.exe -fighttest`

## The cause
The first time a spell, a weapon or a monster was shown, the game had to load it and the graphics card had to prepare its shader. Both happened in the middle of the fight.

| Problem | Now |
|---|---|
| Shader is prepared at the first blow | A list of 474 prepared states is warmed up at the start. This is the way Unity describes: [PSO tracing and warming](https://docs.unity3d.com/Manual/shader-pso-trace-warming.html) |
| Models, icons and sounds are read from disk at first use | `Ready.cs` reads them while the map loads |

## Numbers (real build, 1920 x 1080, 40 monsters and all spells, 4 rounds)
| | Before (in the editor) | Now (the 2.1.0 .exe, two runs) |
|---|---|---|
| Pictures slower than 25 ms in a round | 5 to 14 | 1, 0, 0, 0 and 0, 0, 0, 0 |
| Slowest picture | 52 to 141 ms | 25, 22, 20, 20 ms and 22, 23, 16, 21 ms |
| Pictures a second | | 88 to 96 |

The two columns are not the same thing (editor and build), so read them as a direction and not as an exact gain.

**What the list alone does is not proven here.** Without it (`-notready`) this PC gives nearly the same: slowest 29, 18, 21, 20 ms. The driver of the graphics card already keeps the shaders of earlier runs. The list is meant for the first start on a new PC, and that has not been measured yet.

## Record the list again
Do this after new shaders or new effects.
1. In Unity: `TypeO.EditorTools.Builder.Trace()` makes a test build in `dist/Trace`.
2. `dist/Trace/TheLastCandle.exe -trace <file> -fighttest`, then the same with `-selftest`.
3. Copy the file to `src/game/Assets/StreamingAssets/ready.graphicsstate` and build the game.

Compare: start the game with `-fighttest`, and with `-fighttest -notready` (without the list).
