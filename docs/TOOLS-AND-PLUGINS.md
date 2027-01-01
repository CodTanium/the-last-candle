# Tools and plugins

**What:** every program, plugin and asset source of The Last Candle, with version, how to get it, and what it does here.
**Where next:** [ROADMAP.md](ROADMAP.md) (what is next) · [CLAUDE.md](../CLAUDE.md) (project rules) · [CREDITS.md](../CREDITS.md) (licences)

## 1. Setup, in this order
```powershell
git config --global core.longpaths true
git clone https://github.com/CodTanium/the-last-candle.git "$HOME\Documents\the-last-candle"
cd "$HOME\Documents\the-last-candle"
New-Item -ItemType Junction -Path "$HOME\TheLastCandle" -Target "$HOME\Documents\the-last-candle\src\game"

winget install Unity.UnityHub Unity.CLI Git.Git OpenJS.NodeJS.24 Microsoft.DotNet.SDK.10
winget install BlenderFoundation.Blender JannisX11.Blockbench astral-sh.uv
```
1. In Unity Hub install **6000.3.29f1** with Windows Build Support, and sign in (a free Personal licence is enough).
2. Open the game: `unity open $HOME\TheLastCandle`. Always use this short path. The first start is slow: Unity downloads the packages and builds `Library`.
3. Test in Git Bash: `cd ~/TheLastCandle && bash AgentScripts/ng.sh compile 60`, then `bash AgentScripts/ng.sh check`. Good is `compile OK` and `bad 0`.

## 2. In the game (comes with the clone, nothing to install)
| Plugin | Version | Where | Used for |
|---|---|---|---|
| Jolt Physics (JoltPhysicsUnity by seep) | 0.6.0 | `Packages/com.seep.jolt` | Splinters of broken things: `Runtime/Rubble.cs` |
| Effekseer for Unity | release 1808 | `Packages/manifest.json` | Crits, level up, boss arrives and falls: `Runtime/Efk.cs`, effects in `Resources/Effekseer` |
| Yarn Spinner | 3.3.2 | `Packages/manifest.json` | Talks with choices, 21 villagers: `Runtime/Chat.cs`, `Resources/Dialogue` |
| Mirror | 96.11.6 | `Assets/Mirror` | Play together on one network (port 7788): `Runtime/Together.cs` |
| Recast navigation | in Unity AI Navigation 2.0.16 | `Packages/manifest.json` | All paths of monsters and people |
| Unity Terrain Tools | 5.3.4 | `Packages/manifest.json` | Installed, not used in a scene yet |
| Unity MCP (CoplayDev) | 10.3.0 | `Packages/manifest.json` + `.mcp.json` | Lets Claude steer the Unity editor |
| Unity Pipeline | 1.2.0 | `Packages/manifest.json` | `unity command`, which `ng.sh` needs |
| URP / Input System / Cinemachine | 17.3.0 / 1.20.1 / 3.1.8 | `Packages/manifest.json` | Picture, controls, camera |

- **Jolt** is copied into the project because its own download needs an SSH key.
- **Terrain3D** exists only for the Godot engine. Unity Terrain Tools is here in its place.
- **Mirror** shows the other players walking and hitting. Monsters and loot are not shared yet.

## 3. On your PC
| Tool | Version | State | How |
|---|---|---|---|
| Blender | 5.3.1 | Used: makes all own monsters, bosses and objects | winget, see above |
| Blender MCP | add-on 2.11 | Works; Poly Haven switched on, telemetry off | See 3a |
| Unity CLI | 1.4.0 | Used by `ng.sh` | winget |
| uv | 0.13.4 | Starts both MCP servers | winget |
| Node.js | 24 | Browser check of the website | winget |
| .NET SDK | 10 | Builds the website | winget |
| Agent Sprite Forge | 1.0.1 | Installed, not used yet | In Claude Code: `/plugin marketplace add 0x0funky/agent-sprite-forge`, then `/plugin install agent-sprite-forge@agent-sprite-forge`. Needs Python with numpy and Pillow |
| Blockbench | 5.2.4 | Installed, not used yet | winget |
| Cascadeur | latest | Installed, not used: needs your own sign-in, and the free plan cannot export FBX | cascadeur.com |
| UniRig | commit `6793c66` | Only downloaded. Needs Python 3.11 + CUDA PyTorch. Our Blender scripts make the skeletons themselves | `git clone https://github.com/VAST-AI-Research/UniRig` |
| Hunyuan 3D | none | **Not installed:** its licence does not cover the EU | none |

### 3a. Blender MCP
1. Get `addon.py` from github.com/ahujasid/blender-mcp. In Blender: Edit > Preferences > Add-ons > Install from Disk, and tick it.
2. In its settings tick **Poly Haven** and leave **Allow Telemetry** off.
3. In the 3D view press N > MCP for Blender > start the server. The Claude side is already in `.mcp.json`.

## 4. Assets
| Source | Where | Licence |
|---|---|---|
| Own models: monsters, 20 bosses, 67 objects | `Assets/Game/Models/Forge`, `Models/Objects`; made by `tools/blender` | Own work |
| Quaternius, KayKit, ambientCG, Poly Haven | `Assets/ThirdParty` | CC0 |
| Effekseer samples | `Resources/Effekseer` | CC0 |
| Icons (Ravenmore, J. W. Bjerk, game-icons.net) | `Resources` | CC-BY, names are on the title screen |

## 5. Commands
Run the first group in Git Bash from `~/TheLastCandle`, one at a time (there is one editor).

| Command | Does |
|---|---|
| `bash AgentScripts/ng.sh village` / `build` | Makes the village / dungeon scenes again |
| `... ng.sh check`, `trip`, `quests`, `bot`, `pad`, `ui`, `houses`, `slots`, `orbs`, `air`, `friends` | Tests |
| `... ng.sh run Face Face.Go 60` | Finds models that look backwards |
| `... ng.sh wiki village`, `DEPTH=2 ... wiki halls`, `... wiki fortress` | Pictures and data for the website and the library (also `wiki jungle`, `wiki wreck`) |
| `... ng.sh jungle` / `wreck` / `fortress` | Makes these maps again and checks that every place can be reached |
| `... ng.sh run MeshLod MeshLod.Go` | Lighter far copies for new models; repeat until it says `0 left` |
| `... ng.sh maps`, then `python tools/library/library.py` | Maps from above, then the numbered library in `docs/library/README.md` |
| `bash AgentScripts/forge-import.sh monsters` / `things` | Brings new Blender models into Unity |
| `... ng.sh dist`, then `exe` | Builds the Windows game and tests it |
| `bash tools/make-exe.sh` (from the repo folder) | The same in one step: code, build and self-test |
| `powershell -File src/game/AgentScripts/pack.ps1 2.1.0` | Packs the built game as a zip in `dist`. GitHub takes at most 2 GB for one file |
| `tools/blender/castle.py`, `railway.py`, `jungle_kit.py`, `jungle.py`, `submarine.py`, `litter.py`, `weapons.py` | Make the castle, train, jungle, its monsters, submarine, small ground things and weapons (run with `blender -b -P`) |
| `python tools/make-sounds.py` | Makes our own sounds (train, bells, camels, lute, water) |
| `bash tools/blender/bake-all.sh`, `bake-objects.sh` | Makes missing models in Blender |
| `cd website && dotnet run Build.cs` | Builds the wiki; then open `website/index.html` |

With 16 GB memory, do not run Blender while Unity imports models: Unity stopped once for lack of memory.

## 6. A new version
The number stands in three places: `VERSION`, `bundleVersion` in the Unity player settings (the title screen shows it) and `CHANGELOG.md`. The website reads it from `website/data/game.json`. The git tag is `v` + the number.
