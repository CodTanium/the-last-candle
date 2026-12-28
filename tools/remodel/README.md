# Remodel: a richer body for any character

**Where:** `tools/remodel/` · **One command:** `bash tools/remodel/remodel.sh warden`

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
