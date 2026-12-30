# Picture: sharpness, detail and collision

**What:** how the game gets its sharp picture, how the models got more detail, and how nobody walks through things.
**Where:** Esc > Settings > Screen. **Next:** [MOVEMENT.md](MOVEMENT.md) · [HOUSE-CLEANING.md](HOUSE-CLEANING.md)

## 1. Choose your picture
The game starts in full screen, in the size of your screen. In a window it is 1920 x 1080 (or 1600 x 900 on a small screen).

| Picture | Drawn at | Smooth edges (MSAA) | Shadows | For |
|---|---|---|---|---|
| Fast | 1 x | off | 2048 | Older cards |
| High | 1.25 x | 2 x | 2048 | From 3.5 GB video memory |
| Ultra | 1.5 x | 4 x | 4096 | From 7 GB video memory |

- The game chooses by itself the first time. You can change it at any moment.
- **Sharpness** is a slider next to it. It lifts small detail after all other effects. At 0 it costs nothing.
- Measured in the village at 1080p in the editor: Fast 10.4 ms, High 11.4 ms, Ultra 16.4 ms per picture.

## 2. More detail
| Part | What is new | Where |
|---|---|---|
| 281 monsters, objects and weapons | A paint pass: dark folds, worn edges, light head, dusty feet | `tools/remodel/paint.sh` |
| Trees | Firs with real boughs and needles in place of flat cones | `tools/blender/ruins.py` |
| Stone, paving, earth | A second, finer relief close to the camera | `Shaders/Carved.shader`, `Shaders/Land.shader` |
| Crystals and jewels | Cut faces that catch the light | `Shaders/Carved.shader` |
| Birds | Feathered wings and a body | `Runtime/Air.cs` |
| Farm beds | Real clods of earth | `tools/blender/farm.py` |

## 3. Nobody walks through things
`Editor/SolidFit.cs` runs at the end of every map build.
1. It looks at every drawn piece between knee and chest.
2. Can you still walk there? Then it puts an invisible box in that place.
3. It builds the walking floor again, for people, animals and monsters.
4. It checks every person, chest and pack. A box that cuts the way is taken out again.

About 1080 pieces were closed on the eight maps. **Verify:** `bash AgentScripts/ng.sh run ThroughTest ThroughTest.Plan 60`.

## 4. Calmer fights
- Red marks on the ground come **only from bosses**. Normal monsters show the blow with their body.
- Basic attacks have no light effects. Spells and special blows keep theirs.
- When a whole pack is hit at once, the effects share a budget, so the game does not stutter.

## 5. The finer light
![The river mirrors the bank and the royal boat](images/river-mirror.jpg)

Each part follows a known method from other games. All of it runs without extra packages.

| Part | What you see | How it is done | Where | Levels |
|---|---|---|---|---|
| Ambient occlusion | Dark folds, corners and feet that stand on the ground | GTAO: the angle to the horizon is measured in several directions, at half size, then smoothed along the depth. Light that bounces in a fold keeps the colour of the stone | `Shaders/Lens.shader`, `Runtime/Lens.cs` | High, Ultra |
| Planar reflection | Bridges, walls, trees and lamps in the river, the pools and the puddles | A second camera under the water looks up. Its picture is blurred by the roughness of the surface | `Runtime/Mirrors.cs`, `Shaders/Mirror.hlsl` | High: every second picture, Ultra: every picture |
| Light through skin | Soft skin, ears and leather with light from behind | Wrapped light plus light from behind, with a strength for each kind of body | `Shaders/Flesh.shader` | All |
| Roughness maps | Worn stone shines, dust does not | 41 maps made from our own photos: heights from the light, roughness from the heights | `tools/textures/rough.py`, `Editor/Craft.cs` | All |
| Procedural noise | No pattern repeats on grass, earth and rock | Noise that bends noise, and two cuts of one photo mixed by a large soft noise | `Shaders/Scenery.hlsl` | All |
| Light in the air | Beams at the candle, lamps, windows and under leaves | 32 steps through the air, with shadows | `Shaders/Atmosphere.shader` | High, Ultra |

**Motion blur is gone (2026-12-30).** Unity reported far too long ways for running monsters, so whole packs were smeared: their sharpness fell from 30 to 21 in `BlurShot`. Now it is 30.

**The game holds its own speed.** When a picture takes longer than 12.5 ms on the graphics card, it is drawn a little smaller, and larger again when there is room.

**Verify:** `t.sh CraftShots 50 Village` makes the same view with each part off and on, with the time.

Sources: [Unity on GTAO](https://discussions.unity.com/t/preview-of-urp-ground-truth-ambient-occlusion-gtao/1724061/1) · [Frostbite, light through things](https://www.ea.com/frostbite/news/approximating-translucency-for-a-fast-cheap-and-convincing-subsurface-scattering-look) · [GPU Gems 16](https://developer.nvidia.com/gpugems/gpugems/part-iii-materials/chapter-16-real-time-approximations-subsurface-scattering) · [Diablo IV graphics](https://news.blizzard.com/en-us/article/23964183/iv) · [Specular antialiasing](https://www.jcgt.org/published/0010/02/02/paper-lowres.pdf)

## The far background at the station (2.1.0)
Mountains, a castle in the fog, waterfalls and a tower on the hill, seen from the platform:

<img src="images/far.jpg" width="100%" alt="The station square with mountains, a castle in the fog and a waterfall far behind it">
