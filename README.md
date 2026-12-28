<div align="center">

# 🕯️ The Last Candle

**One village still has light. Under it, five halls do not.**

An open source 3D action RPG, seen from above, made with Unity 6.

[**⬇ Download for Windows**](https://github.com/CodTanium/the-last-candle/releases/latest) · [How to play](release/HOW-TO-PLAY.txt) · [Help to build it](CONTRIBUTING.md)

![licence](https://img.shields.io/badge/licence-MIT-22d3ee?style=for-the-badge)
![engine](https://img.shields.io/badge/Unity-6000.3.29f1-0b1020?style=for-the-badge&logo=unity)
![status](https://img.shields.io/badge/status-demo-f59e0b?style=for-the-badge)

<img src="docs/images/village.jpg" width="100%" alt="The village of Candlepeak by night, around the great candle">

</div>

## What is in it
- **Candlepeak**, a mountain village with day, night and weather, and seven houses you can walk into, from the basement to the third floor.
- **Cinderhold**, a fortress over lava behind one of four portals, with a sleeping dragon you can talk to.
- **Weather you can stand in:** fog that lies on the ground and drifts, light in the air, rain and snow in four layers of depth.
- **Five worlds** below it, by depth: crypt, frost, elder wood, rift and brass.
- **More than 100 kinds of monsters and 20 bosses**, all with their own bodies.
- **Five starting heroes**, spells, kill chains, 259 items, traders, an anvil and quests.
- **Hard Run:** endless waves.
- **Play together** on one network. You see each other; monsters and loot are not shared yet.
- Keyboard and mouse, or an Xbox controller.

## Pictures
All pictures are taken in the game itself (`AgentScripts/Postcards.cs`).

**Vharoth, the dragon of Cinderhold.** He sleeps rolled up in his cave, with his tail round the gold. Come too close and he wakes.

<img src="docs/images/dragon-awake.jpg" width="100%" alt="The dragon Vharoth looks at the hero from his cave">

| Asleep in the cave | The fortress Cinderhold |
|---|---|
| <img src="docs/images/dragon-asleep.jpg" alt="The sleeping dragon seen from the court"> | <img src="docs/images/fortress.jpg" alt="The bridge and the gate of the fortress over the lava"> |

**The city, Candlepeak**

| Day | Sunset |
|---|---|
| <img src="docs/images/city-day.jpg" alt="The square with the great candle by day"> | <img src="docs/images/city-dusk.jpg" alt="The square at sunset"> |
| **Morning mist** | **Rain** |
| <img src="docs/images/city-mist.jpg" alt="The square in thick morning mist"> | <img src="docs/images/city-rain.jpg" alt="The square in the rain"> |
| **The bakery** | **The valley** |
| <img src="docs/images/houses.jpg" alt="A house with flower boxes, a trade sign and barrels"> | <img src="docs/images/valley.jpg" alt="Mountains over a sea of clouds"> |

**The four portals**

| Noon | Moon |
|---|---|
| <img src="docs/images/portal-sun.jpg" alt="The Gate of Noon"> | <img src="docs/images/portal-moon.jpg" alt="The Gate of the Moon"> |
| **Embers** | **Tides** |
| <img src="docs/images/portal-forest.jpg" alt="The Gate of Embers"> | <img src="docs/images/portal-tide.jpg" alt="The Gate of Tides"> |

**The 20 bosses**

<img src="docs/images/bosses.jpg" width="100%" alt="The 20 bosses">

## Play
Download the zip from [Releases](https://github.com/CodTanium/the-last-candle/releases/latest), unzip the whole folder and start `TheLastCandle.exe`. You need Windows 10 or 11 (64-bit) and a graphics card made for games.

The game is not signed, so Windows may warn you. Click **More info**, then **Run anyway**.

## Build it yourself
```powershell
git config --global core.longpaths true
git clone https://github.com/CodTanium/the-last-candle.git "$HOME\Documents\the-last-candle"
New-Item -ItemType Junction -Path "$HOME\TheLastCandle" -Target "$HOME\Documents\the-last-candle\src\game"
```
1. Install Unity **6000.3.29f1** with Windows Build Support.
2. Open `TheLastCandle` in your home folder. The short path matters: Unity cannot read very long ones. The first start is slow.
3. Open `Assets/Game/Generated/Village.unity` and press Play.

All tools, plugins and commands: [docs/TOOLS-AND-PLUGINS.md](docs/TOOLS-AND-PLUGINS.md).

## Where things are
| Folder | What |
|---|---|
| `src/game/Assets/Game` | Our code, scenes, models and data |
| `src/game/AgentScripts` | Tests and helpers (`ng.sh`) |
| `tools/blender` | The scripts that make the monsters and objects |
| `website` | The wiki: open `website/index.html` |
| `docs` | Tools, plan and next steps |

## Licence
The code and our own art are free under the [MIT licence](LICENSE). Art, sound and fonts by others keep their own licence: see [CREDITS.md](CREDITS.md).
