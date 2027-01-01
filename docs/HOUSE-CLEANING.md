# House cleaning

**What:** what makes the game big or slow, and how to keep it small. **Where:** `src/game/AgentScripts/TexFit.cs`, `MeshSmall.cs`, `SizeReport.cs`.

Back to: [ROADMAP](ROADMAP.md) · [README](../README.md)

| Rule | Why |
|---|---|
| A texture is only as big as a 4K screen can show (200 pixels a metre), never under 512; people, monsters and the hero get three times more, for close pictures | `TexFit.Go` measures it from the real size of each thing in the scenes, `TexFit.Apply` sets it |
| Models use mesh compression **Low** | The worst point of a 30 metre temple moves 0.02 mm (`MeshSmall.Try`) |
| The game file is packed with LZ4HC | Smaller, and it is read as fast as before |
| Nothing is deleted by these scripts | Undo: `git checkout` of the `.meta` files |

After new models: run `TexFit.Go`, then `MeshSmall.Go` until it says `0 left`.

## Measured
| Date | Game folder | Village, self-test | With |
|---|---|---|---|
| 2026-12-29 | 2,074 MB | 152 pictures a second | before the cleaning |
| 2026-12-30 | 1,592 MB | 151 pictures a second | after it, with the farmland, the airship and seven cellars added |
