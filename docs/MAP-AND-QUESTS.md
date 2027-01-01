# Map, quests and autorun

**What:** the hero always knows where to go. **Where:** `src/game/Assets/Game/Runtime/` (`Guide.cs`, `AutoRun.cs`, `DungeonMap.cs`, `Atlas.cs`, `Ways.cs`, `Profile.cs`, `People.cs`, tracker in `Hud.cs`).

Back to: [ROADMAP](ROADMAP.md) · [README](../README.md)

## In the game
| You do | You see |
|---|---|
| Nothing | The small map top right, on every map. Gold points = the road, gold stone = the goal |
| Click a quest under the map | That quest is followed: map, marker and autorun point to it |
| **G** | Autorun. Any key, mouse button or pad button stops it; so do a blow and monsters close by |
| **M** | The big map: this area or the world, and the quest log by quest line |
| Talk to somebody | The person window: portrait, trade, five facts to click, what they say, questions as buttons, the quest with its line and progress |
| Click a golden word | A card tells who or what it is; **Mark on the map** and **Autorun there** when it is on this map |
| **J**, or the round button beside the small map | The realm now: train, grim reaper, bazaar, weather and time, dragon, airship, your farm and stand, the cellars. One line of news always stands beside the button |
| Walk over blue rings | A **waypoint**: links the maps, kept in the save |
| Walk over gold rings | A **checkpoint**: links places of the same map, until you leave it |

You travel from the map while you stand on a waypoint or checkpoint, never with monsters close by.

## How it works
`Guide.Now` is the one answer to "where to?": quest, words, map, and the point in this map. If the goal is on another map, the point is the gate that leads there. The map, marker, tracker, profile and autorun all read it, so they cannot disagree.

- **A new quest** needs a line in `QuestBook.cs`. If its goal is a new kind of thing, add it to `Guide.Goal`.
- **A new map** needs its name in `Guide.Maps`, `Guide.MapName`, `Guide.Up` and `Atlas.Places`. Its small map is drawn from the walkable ground by itself.
- **Answers** ("do I need to bring items?") are worked out from the quest, never typed by hand.
- **Golden words** are found by `Lore.cs`: names of people work by themselves, places and things need one line in `Things`.
- **People:** a short profile in `People.cs` or `PeopleMore.cs`. `ProfileTest` says who has none.
- **The realm window** is `Tidings.Rows()`: one row for each thing that comes and goes.
- **The painted world:** `tools/world-map.py` (Blender), then `tools/world-map-paint.py`.

## Research
| Idea | From |
|---|---|
| Small map always there, large map in the middle, uncovered by walking | [Path of Exile 2 overlay (poe2map)](https://poe2map.com/guides/poe2-map-overlay) |
| Checkpoints are woken by reaching them and lead only inside one area | [Path of Exile 2 checkpoints (poe2map)](https://poe2map.com/guides/poe2-checkpoints) |
| A painted world with named places | [Act maps (RaidDex)](https://raiddex.com/en/path-of-exile-2/act-maps) |
| A marker in the world with the distance | [Navigational marker (Warcraft Wiki)](https://warcraft.wiki.gg/wiki/Navigational_marker) |
| Short lines, the reader sets the speed, important words stand out | [Reading in games (Game Developer)](https://www.gamedeveloper.com/design/how-to-remove-the-frustration-of-reading-in-games) |
| One place that says what is on now and what comes next | [Event timers (Guild Wars 2 Wiki)](https://wiki.guildwars2.com/wiki/Event_timers) |
| Quest log beside the map | [Quest Log (Warcraft Wiki)](https://warcraft.wiki.gg/wiki/Quest_Log) |

These are fan pages, not official ones. How Path of Exile 2 marks quests was not found, so quest guidance follows World of Warcraft.

## Test
`GuideTest` (AgentScripts): the place of all 20 quests, the map, the profile, autorun to a person, stop by a key, autorun through the gate to Captain Ilse, and travel home. `ProfileTest`: everybody has a profile, and no golden word leads to an empty card.
