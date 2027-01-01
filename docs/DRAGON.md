# Vharoth, the dragon of Cinderhold

**What:** how the second Vharoth (2.1.0) was made, and what was learned from people who sculpt dragons.
**Where:** head `tools/blender/vharoth.py` · body `tools/blender/vharoth_body.py` · shared tools `dragon.py`, `dragon_body.py` · place and light `Editor/FortressBuilder.cs` · life `Runtime/GreatDragon.cs`, `DragonFire.cs` · tests `FortTest`, `FireTest`

## What was wrong with the first one
A round face flat on the ground, scales of one size, brown clay, short horns. The shape did not say "dragon" before you came close.

## What the sources say, and what we did
| Rule | Source | In the game |
|---|---|---|
| Big shapes first: skeleton, muscles, skin. Details cannot save a weak outline | [80.lv, from skeleton to skin](https://80.lv/articles/005cg-sculpting-a-dragon-in-zbrush-from-skeleton-to-skin) | A long wedge, a sharp brow over the eye, a hollow under it, then the cheekbone |
| Look at real reptiles and mix them | [80.lv, designing a dragon-like creature](https://80.lv/articles/designing-a-dragon-like-creature-in-zbrush) | Jaw thorns, broad belly plates, slit eyes under a hard edge |
| Never one size of scale: small where the skin moves, big where it protects | [Gnomon, a creature with scales](https://www.thegnomonworkshop.com/blog/designing-modeling-a-creature-with-scales) | From 5 cm at the eye and lips to about 1 m on the chest; plates in rows on the ridges |
| Scales follow the flow of the body | [80.lv, a realistic dragon](https://80.lv/articles/learn-how-to-create-a-realistic-dragon-with-zbrush-mari/) | Every scale points away from the snout and bends round eye and nostril |

Everything is our own code and our own design; no model or picture was taken from these pages.

## Film light
Dark skin needs light from behind, or he is a black hole in a cave. `FortressBuilder.Dragon()` places a warm light from the braziers, a cold one from the right, one cold and one warm light from behind on horns and wings, and the glow of his own chest from below. When you come near, he opens his eyes and lifts his nose, and the camera goes low.

**Cost** (`DragonCost`, in the editor): 50 pictures a second with him, 51 without him.

## Make him again
```bash
B="/c/Program Files/Blender Foundation/Blender 5.3/blender.exe"
"$B" -b -P tools/blender/vharoth.py -- --draft --shots hero,side,eye        # quick look, 2 minutes, pictures in src/game/Temp/dragon
"$B" -b -P tools/blender/vharoth.py -- --final --shots hero,open,closed     # the game model: about 10 minutes
"$B" -b -P tools/blender/vharoth_body.py -- --final --shots game,talk
bash AgentScripts/ng.sh fortress                                            # from src/game: puts him into Cinderhold
```
Run one bake at a time and no game test beside it. A bake needs about 6 GB; Unity alone can hold 12 GB after a long day (open an empty scene first).

| You want to change | Where |
|---|---|
| Outline of the head | the tables `D.SKULL`, `D.JAW`, `D.LIP` in `vharoth.py` |
| Horns and thorns | `horns()` |
| Colours | `tone()`; fire between the scales: `fire()` |
| How far he lifts his nose when he wakes | `Rise` in `GreatDragon.cs` |
| How high he holds his head | `TILT` and `LIFT` in `vharoth_body.py`, and the same numbers in `FortressBuilder.cs` |
