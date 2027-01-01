# Remodel: better 3D models for the whole game

**Where:** `tools/remodel/` · **Three commands, one for each kind of model:**

| What you want better | Command | First version back |
|---|---|---|
| A person with own clothes (Warden, villagers) | `bash tools/remodel/remodel.sh warden` | `remodel.sh warden undo` |
| Monsters, bosses, loose weapons, objects | `bash tools/remodel/rich.sh monsters goblin` or `... objects chest` | `rich.sh undo monsters goblin` |
| Pieces of houses, fortress, ruins and portals | `bash tools/remodel/pieces.sh home bed` (kinds: home, fortress, ruins, portals) | `pieces.sh undo bed` |

## Monsters, bosses, weapons and objects (`rich.sh`)
| Command | What it does |
|---|---|
| `rich.sh draft monsters goblin` | quick picture only (about 10 seconds), changes nothing in the game |
| `rich.sh monsters goblin` | shape, bake and into the game (about 1 minute each) |
| `rich.sh bake objects missing` | makes everything that has no better version yet |
| `rich.sh game monsters` | only the Unity step |
| `LANES=3 rich.sh ...` | how many run side by side. 3 or 4 is safe, 9 crashed the video driver |

`rich.py` runs the **old recipe** of the model (`tools/blender/`) on better building blocks: skin, fur, folds, wounds, seams, metal plates. Then it bakes three pictures: colour, normal and mask. So skeleton, animations and height stay the same. `store.py` packs the pictures small.

## Pieces (`pieces.sh`)
`rich_pieces.py` makes the same pieces with finer shapes and light, worn edges. `surfaces.py` makes 20 close-up pictures (cloth, leather, clay, bread and more) for the shader `Carved`. After new pieces, build the maps again: `ng.sh village`, `ng.sh fortress`, `ng.sh build`.

---

# A richer body for one person (`remodel.sh`)

It takes a character that already works in the game and gives it a new body: rounder shape, new armour and gear, and real cloth, leather and metal. The skeleton and the animations stay the same.

## Do this for the next model
1. Copy `models/_template.py` to `models/<id>.py` and change the lines marked `CHANGE`.
2. `bash tools/remodel/remodel.sh <id> draft`. **Verify:** pictures in `Temp/remodel/<id>/sheet.jpg` (about 40 seconds).
3. Change the recipe until the draft looks right.
4. `bash tools/remodel/remodel.sh <id>`. **Verify:** the last lines say `REMODEL OK` (about 2 to 3 minutes).
5. In `C:\Users\<you>\TheLastCandle`: `bash AgentScripts/ng.sh moves <Prefab> after`. **Verify:** no holes or clipping while it runs, hits and rolls.
6. `bash AgentScripts/ng.sh check`. **Verify:** `bad 0`.

## Commands
| Command | What it does |
|---|---|
| `remodel.sh <id> draft` | quick pictures, changes nothing in the game |
| `remodel.sh <id>` | bakes, exports, puts it in the game, takes pictures |
| `remodel.sh <id> all "gear cloak"` | the same, but bakes only these sets again |
| `remodel.sh <id> game` | only the Unity step |
| `remodel.sh <id> undo` | **the old model comes back** |

If a part changes shape, or its UV layout changes, bake its set again. Only colours changed: bake that set again too.

## How it works
```
models/<id>.py  ->  remodel.py (Blender)  ->  Models/Remodel/<id>/  ->  RemodelBuilder.cs (Unity)  ->  the prefab
   recipe             shape + bake             fbx + pictures + json       same bones, new meshes       + Backup/
```

## Good to know
- **Height:** the game scales a character by its total height. A tall new spike makes the whole body smaller.
- **Bone names** must be the same as in the prefab. The Unity step stops if a bone is more than 2 cm off.
- **Villagers** that wear the Warden's outfit use `Warden_Classic.prefab`. Do not remove it.
- **Needs:** Blender 5.3, Unity open with the project (not in Play), Python with Pillow for the picture sheets.

**Clothes of the villagers:** the pieces for the seasons are the picture set `winter`. Look first: `WEAR="Coat Hood" blender -b --factory-startup -P remodel.py -- villager_m --draft`. Then bake only them: `remodel.sh villager_m blender winter`.

## The paint pass (`paint.sh`)

A model with even colours looks like plastic. This pass paints on the finished pictures what a painter does by hand: dark folds, light worn edges, a light head, dusty feet, patches of colour.

| Command | What happens |
|---|---|
| `bash paint.sh` | All models, 3 at a time (about 10 minutes) |
| `bash paint.sh pit_ogre fire_golem` | Only these |
| `bash paint.sh undo pit_ogre` | The first pictures come back |

The first pictures are kept in `the-last-candle-work/paint/before`, next to the repo. The pass always starts from them, so it can run again without getting darker.

## Roughness maps (`tools/textures/rough.py`)
Makes a roughness map from a normal map or photo of our own: it finds the heights again, then folds and pores become rough and worn tops smooth. The red channel is roughness, the green one is cracks.
1. `bash AgentScripts/ng.sh run CraftRun CraftRun.List` writes the list of our photos to `Temp/rough.txt`.
2. In `src/game`: `python ../../tools/textures/rough.py Temp/rough.txt Assets/Game/Textures/Rough` makes the maps that are missing (41 maps, about 9 MB).
3. `bash AgentScripts/ng.sh run CraftRun CraftRun.Go` gives them to the materials, and gives living bodies the skin shader.
