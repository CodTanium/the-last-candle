# The seven cellars

**What:** every house in Candlepeak has a cellar with something strange in it. The start of a quest line that is not written yet. **Where:** under the stairs of each house. `src/game/Assets/Game/Editor/CellarBuilder.cs`, `Runtime/Oddity.cs`.

Back to: [ROADMAP](ROADMAP.md) · [README](../README.md)

## The idea
The village stands on an older town. The miners dug one step too deep and found a street, swept clean. Every cellar has a piece of that town: an arch of old stones that somebody bricked up in a hurry, a sign on the floor, a thing, and two pages.

| House | The thing | What it does |
|---|---|---|
| The Warm Kettle | The ninth lantern | hangs in the air |
| Weaver's house | The loom that works alone | works by itself |
| Hunter's house | The skull with warm breath | breathes |
| Healer's house | The patient | breathes |
| Miner's house | The stone that turns | turns to you while you look away |
| The farmhouse | What grows without sun | breathes |
| The smithy | The brass man | ticks while you stand still |

Read the page beside the thing and its sign begins to burn. When all seven burn, something far below knocks back. The realm window (**J**) counts them.

## For the quest line
| Happens | Quest can ask for (`Reach`) | Kept in the save |
|---|---|---|
| One sign wakes | `cellar_kettle`, `cellar_weaver` and so on | `read_cellar_<key>` |
| All seven burn | `cellars` | `under_all` |

A new thing is one `Secret` in `CellarBuilder.cs`.

## Test
`CellarTest`: the way down, two pages in each cellar, every sign, and the knock at the end.
