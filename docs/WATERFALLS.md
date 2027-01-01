# Waterfalls

**What:** how the falls of the game are made, and which ideas come from which game.
**Where:** shape `Editor/FallBuilder.cs` · water `Shaders/Fall.shader` · foam `Shaders/Churn.shader` · spray `Runtime/Air.cs` + `Shaders/Puff.shader`
**Before this page:** [CLAUDE.md](../CLAUDE.md) (project rules) · [TOOLS-AND-PLUGINS.md](TOOLS-AND-PLUGINS.md) (commands)

## 1. The layers

| Layer | What it does | Idea from |
|---|---|---|
| Three sheets of water | lie over each other, each with its own streams | Jedi: Fallen Order stacks meshes [1]; a Rime-like fall uses extra copies [2] |
| Falling time in the mesh | each point knows how long ago the water left the lip (gravity against drag, about 13 m/s at most), so the pattern gets faster and longer by itself | texture faster where the water falls [2] |
| Tearing | whole and clear at the lip, strands and holes further down | alpha cut from the moving mask [2] |
| Swelling | the sheet itself moves along its normal | vertex movement, stronger below [2] |
| White water | where the water hits a ledge and at the foot | [2][3] |
| Foam on the pool | carried outwards; two copies half a beat apart fade into each other | flow maps of Uncharted [4] |
| Spray | a burst low down, a veil that rises, single drops in arcs | low and rising mist [3] |
| Light | sun with shadows, light through thin water, lamps, a rainbow at 40° to 42° round the shadow of your head | own work |

## 2. The great fall of the village
It runs down a real cliff in two steps, carved into the mountain by `FallRock`, and is turned towards the camera. Before, it was a flat strip in the air, seen from the side.

## 3. Make or change a fall
1. `Ribbon("Name", material, points, direction to the rock)`: every point is place, height and half width. Foam and spray come by themselves.
2. `bash AgentScripts/ng.sh village` or `jungle` builds it again.

All falls use this: the village, the river in the jungle, the fountains and lion heads of the castle.

## Sources
1. [Simon Schreibt: water of Jedi: Fallen Order](https://simonschreibt.de/gat/jedi-fallen-order-splishy-splashy/)
2. [Math Roodhuizen: a Rime-inspired waterfall](https://www.therookies.co/blog/stylized-vfx-in-unity-a-rime-inspired-waterfall/)
3. [Roblox: create waterfalls](https://create.roblox.com/docs/tutorials/use-case-tutorials/vfx/create-waterfalls)
4. [Naughty Dog: Water Technology of Uncharted, GDC 2012](https://www.slideshare.net/slideshow/water-technologyofunchartedgdc2012/12977478)
