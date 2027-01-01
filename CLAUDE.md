# CLAUDE.md: The Last Candle (project rules)

**Setup, plugins and all commands:** [docs/TOOLS-AND-PLUGINS.md](docs/TOOLS-AND-PLUGINS.md). **Next steps:** [docs/ROADMAP.md](docs/ROADMAP.md).

## What this repo is for
First the exam project (`homepage/`, documents in `docs/exam/`), second the game ([docs/GAME.md](docs/GAME.md)). The `README.md` is about the exam project. Work happens on `main`.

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
- Never edit scenes by hand. `Editor/VillageBuilder.cs` + `HouseBuilder.cs` make the village (`ng.sh village`); `Editor/DepthsBuilder.cs` + `DepthsTwo.cs` + `DepthsWings.cs` make the two dungeons (`ng.sh build`). They do not compile: run `ng.sh compile` first after a code change.
- Files in `AgentScripts` must not have the same name as a game file.

## Where things are
| Part | File |
|---|---|
| Worlds by depth | `Runtime/Realm.cs`, `RealmDresser.cs` |
| Monsters | `Core/Content.cs` (first ones), `Resources/Data/bestiary.txt` + `Core/Bestiary.cs` (all others and the bosses) |
| Bodies of monsters and objects | `tools/blender`, then `AgentScripts/forge-import.sh`, `Editor/ForgeBuilder.cs`, `ObjectBuilder.cs` |
| Better character models | `tools/remodel` (guide: its `README.md`), Unity side `Editor/RemodelBuilder.cs`. Change the recipe and run it again, never `Models/Remodel/<id>` by hand; `Backup/` there is the old prefab. Villagers use `Warden_Classic.prefab` (`Folk.cs`) |
| Better monsters, objects, weapons, house pieces | `tools/remodel/rich.sh` and `pieces.sh` (same `README.md`). The game uses `Models/Remodel/<id>` when it is there, else the first version in `Models/Forge` or `Models/Objects`. Look with `ng.sh run Lineup Lineup.Monsters`, check with `ng.sh run RichCheck RichCheck.Go` |
| **Numbers of things** ("House 1", "Stage 2", "Boss 7", "Room A5") | the library in `docs/library/README.md`, ids in `docs/library/codes.json`. After a change: `ng.sh wiki village`, `DEPTH=1..5 ng.sh wiki halls`, `ng.sh wiki fortress`, `ng.sh maps`, then `python tools/library/library.py`. Never change a number |
| Bosses | `Runtime/BossMind.cs` (`Kits`: kin, two changes, attacks, second life), `BossSigns.cs`; test `BossTest` |
| Second groups, quiet camps | `RoomZone.Later`, `RoomZone.Quiet`; test `RoomTest` (`DEPTH=1` or `2`) |
| Weapon in the hand | `Runtime/HandGrip.cs`, model by name in `CharacterVisual.ModelOf`; pictures `GripShot` |
| Bends, looks, leans | `Runtime/BodyMotion.cs`; moves come into the controllers with `ng.sh run Kit2 Kit2.Go`; test `MotionTest` |
| Craft, salvage, ranks | `Core/Smith.cs`, `Runtime/CraftUi.cs`; test `SmithTest` |
| Animals | shape `tools/blender/animals.py`, bones `Editor/AnimalBuilder.cs`, life `Runtime/Grazer.cs`; test `AnimalTest` |
| Combat, spells | `Runtime/HeroPower.cs`, `Strike.cs`, `WeaponMoves.cs`, `BossSigns.cs` |
| Items and traders | `Resources/Data/items.json`, `merchants.json`, `Core/Items.cs` |
| Old stone (temple, rocks, palms, stalls) | `tools/blender/ruins.py` makes the pieces, `Shaders/Carved.shader` the look, `Editor/OldStoneBuilder.cs` places them in the village, `Editor/OldHallsBuilder.cs` in the dungeon |
| Village air | `Runtime/Ambience.cs`; hold it still for pictures with `Ambience.Set(hour, weather, true)` |
| Fog and layered weather | `Runtime/Atmosphere.cs` (one profile per place in `Here()`), `Resources/Shaders/Atmosphere.shader`; test `FogTest` |
| Outside of the houses | `tools/blender/facade.py` makes the pieces, `Editor/FacadeBuilder.cs` places them; look with `ng.sh run Street Street.Go`, lamps with `Lamps.Go` |
| Dragon and cave | head `tools/blender/vharoth.py`, body `vharoth_body.py` (tools they use: `dragon.py`, `dragon_body.py`; guide [docs/DRAGON.md](docs/DRAGON.md)), hall `dragon_cave` in `fortress.py`; `Editor/FortressBuilder.cs`, `Runtime/GreatDragon.cs` (`ng.sh fortress`) |
| Castle, station and train, bazaar | `Editor/CastleBuilder.cs`, `StationBuilder.cs`; `Runtime/Train.cs`, `Caravan.cs`; tests `CastleTest`, `StationTest` |
| Jungle and submarine | `Editor/JungleBuilder.cs`, `WreckBuilder.cs`, `Runtime/Outland.cs`; make again with `ng.sh jungle` / `wreck` |
| Small things on the ground, speed | `Editor/LitterBuilder.cs`, `Runtime/Litter.cs`; `AgentScripts/Cost.cs` measures what costs time, `MeshLod.Go` after new models. Depth priming is on: an own opaque shader needs the passes `DepthOnly` and `DepthNormals`, or its things vanish |
| Version | `VERSION`, `bundleVersion` in the player settings, `CHANGELOG.md`; steps in `docs/TOOLS-AND-PLUGINS.md`, part 6 |
| Short stops in fights | `Runtime/Ready.cs`, `StreamingAssets/ready.graphicsstate` ([docs/SPEED.md](docs/SPEED.md), test `FightReal`, `-fighttest`) |
| Far picture behind the station | `Editor/FarBuilder.cs` (`FarOnly` = only this), `Shaders/Far.shader`, `FarAir.shader`; look with `FarView` |
| Chat, playing online | `Runtime/Talk.cs`, `Online.cs`, `homepage/`; test `bash tools/test-online.sh`. New keys go through `Pad.Keys`: it is null while somebody writes |
| Gait, joints, waterfalls | `Runtime/BodyRules.cs` + `BodyGait.cs` ([docs/MOVEMENT.md](docs/MOVEMENT.md), test `MoveTest`); `Editor/FallBuilder.cs` ([docs/WATERFALLS.md](docs/WATERFALLS.md)) |
| Map, quests, autorun, waypoints, profiles | `Runtime/Guide.cs`, `AutoRun.cs`, `DungeonMap.cs`, `Atlas.cs`, `Ways.cs`, `Profile.cs`, `People.cs` ([docs/MAP-AND-QUESTS.md](docs/MAP-AND-QUESTS.md), test `GuideTest`) |
| Farmland, farmin skills, stand and rent | `Core/Farming.cs` (all data), `Runtime/FarmBook.cs`, `FarmBed.cs`, `FarmStation.cs`, `FarmUi.cs`, `Editor/FarmBuilder.cs` ([docs/FARMING.md](docs/FARMING.md), test `FarmTest`) |
| Farmin bag and stash, suggestions, auto farmin | `Core/Items.cs` (`Farm`, `FarmStash`), `Core/FarmPlan.cs` (the thinking), `Runtime/FarmAuto.cs` (the doing), `Runtime/FarmBagUi.cs` (test `AutoFarmTest`) |
| Airship, sky bridge | `Runtime/Flight.cs`, `FlightStop.cs`, `AirShip.cs`, `Editor/BalloonBuilder.cs` ([docs/BALLOON.md](docs/BALLOON.md), test `FlightTest`) |
| Realm window (J), person window, golden words | `Runtime/Tidings.cs`, `Profile.cs`, `Lore.cs`, `People.cs`, `PeopleMore.cs` (test `ProfileTest`) |
| Strange things in the cellars | `Editor/CellarBuilder.cs`, `Runtime/Oddity.cs` ([docs/CELLARS.md](docs/CELLARS.md), test `CellarTest`) |
| People who do not walk into each other | `Runtime/Villager.cs`, `Npc.cs`; test `CrowdTest` |
| Citizens, families, the year, clothes | `Runtime/Year.cs`, `Citizens.cs`, `Wardrobe.cs`, `Villager.cs`; test `AgentScripts/YearTest.cs` ([docs/CITIZENS.md](docs/CITIZENS.md)) |
| Size of the game | `AgentScripts/TexFit.cs`, `MeshSmall.cs` ([docs/HOUSE-CLEANING.md](docs/HOUSE-CLEANING.md)) |
| How the hero runs | `AgentScripts/HeroRun.cs` bakes `Animation/HeroRun.anim`; only the hero uses `Generated/Anim/Hero.controller`. Look with `GaitShot`, `RunFilm` |
| Weapon reach | `CharacterVisual.WeaponLength` is the one source for picture and range; test `ReachTest` |
| Pictures in docs/GAME.md | `AgentScripts/Postcards.cs` (scenes Village and Fortress) |
| Globes and slots | `Runtime/Orb.cs`, `Socket.cs`; a new spell needs one line in `Socket.Looks` |
| Controller | `Runtime/Pad.cs`; a new menu button must go through `Pad.Button/Hit` |
| Effekseer, Jolt, Yarn, Mirror | `Runtime/Efk.cs`, `Rubble.cs`, `Chat.cs`, `Together.cs` |
| Feet | `Runtime/FootLock.cs`; after a new character run `ng.sh run Gait Gait.Measure`, and `ng.sh run Face Face.Go 60` to see that it looks forward |
