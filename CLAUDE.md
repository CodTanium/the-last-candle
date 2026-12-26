# CLAUDE.md: The Last Candle (project rules)

**Setup, plugins and all commands:** [docs/TOOLS-AND-PLUGINS.md](docs/TOOLS-AND-PLUGINS.md). **Next steps:** [docs/ROADMAP.md](docs/ROADMAP.md).

## This repo is public
- Never add Unity Asset Store packs, paid art, secrets, private notes or personal data. Only own work, CC0, CC BY or OFL, with a line in [CREDITS.md](CREDITS.md).
- `Assets/ThirdParty/Store` is in `.gitignore` on purpose.

## Open and run
- Always open Unity through the short path `$HOME\TheLastCandle` (a junction to `src/game`). Unity fails on paths over 260 characters.
- Helper, from that folder in Git Bash: `bash AgentScripts/ng.sh <command>`. There is one editor, so run tests one at a time, and do not change `Assets` while one runs.

## Rules
- Goal: isometric 3D action RPG, graphics in the direction of Diablo and Path of Exile.
- Own code and content go in `Assets/Game`. Do not edit `Assets/Mirror`.
- Every MonoBehaviour needs its own file with the same name, or Unity loses it when the scene is saved.
- Never edit scenes by hand. `Editor/VillageBuilder.cs` + `HouseBuilder.cs` make the village (`ng.sh village`); `Editor/DepthsBuilder.cs` + `DepthsTwo.cs` make the two dungeons (`ng.sh build`).
- Files in `AgentScripts` must not have the same name as a game file.

## Where things are
| Part | File |
|---|---|
| Worlds by depth | `Runtime/Realm.cs`, `RealmDresser.cs` |
| Monsters | `Core/Content.cs` (first ones), `Resources/Data/bestiary.txt` + `Core/Bestiary.cs` (all others and the bosses) |
| Bodies of monsters and objects | `tools/blender`, then `AgentScripts/forge-import.sh`, `Editor/ForgeBuilder.cs`, `ObjectBuilder.cs` |
| Combat, spells | `Runtime/HeroPower.cs`, `Strike.cs`, `WeaponMoves.cs`, `BossSigns.cs` |
| Items and traders | `Resources/Data/items.json`, `merchants.json`, `Core/Items.cs` |
| Old stone (temple, rocks, palms, stalls) | `tools/blender/ruins.py` makes the pieces, `Shaders/Carved.shader` the look, `Editor/OldStoneBuilder.cs` places them in the village, `Editor/OldHallsBuilder.cs` in the dungeon |
| Village air | `Runtime/Ambience.cs`; hold it still for pictures with `Ambience.Set(hour, weather, true)` |
| Globes and slots | `Runtime/Orb.cs`, `Socket.cs`; a new spell needs one line in `Socket.Looks` |
| Controller | `Runtime/Pad.cs`; a new menu button must go through `Pad.Button/Hit` |
| Effekseer, Jolt, Yarn, Mirror | `Runtime/Efk.cs`, `Rubble.cs`, `Chat.cs`, `Together.cs` |
| Feet | `Runtime/FootLock.cs`; after a new character run `ng.sh run Gait Gait.Measure`, and `ng.sh run Face Face.Go 60` to see that it looks forward |
