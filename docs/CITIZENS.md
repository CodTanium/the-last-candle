# Citizens and the year

**What:** the village has families with a home, a trade and children, and a year of ten periods that changes work, clothes, crops, trees and weather. **Where:** `src/game/Assets/Game/Runtime/` (`Year.cs`, `Citizens.cs`, `Wardrobe.cs`, `Villager.cs`, `Folk.cs`).

Back to: [ROADMAP](ROADMAP.md) · [README](../README.md)

## The year
One day is one period and takes 10 minutes. Ten periods are one year: 100 minutes. The name stands under the clock ("Blossom 3 / 10").

| # | Period | Farmer | Smith | Clothes | Outside |
|---|---|---|---|---|---|
| 1 | Thaw | mends fences | forge | scarves, shawls, coats, cloaks | mist, the last snow |
| 2 | Sowing | sows | forge | hoods | rain |
| 3 | Blossom | tends the field | forge | light, some hats | first green |
| 4 | Early summer | makes hay | forge | straw hats | crops half high |
| 5 | High summer | carries water | forge | straw hats | dry grass |
| 6 | Harvest | cuts the grain, the village helps | forge | aprons and straw hats | the field empties |
| 7 | Harvest feast | dances on the square | dances too | the best and brightest | warm light |
| 8 | Leaf fall | chops wood | forge | cloaks | yellow trees |
| 9 | First frost | feeds the animals | forge | coats, scarves, mittens | first snow |
| 10 | Deep winter | chops wood | forge | fur, coats, mittens | deep snow, long meals |

Rain pulls hoods up at once. A roof, a fire or a bed takes the thick layer off. Smiths keep the apron on all year.

## The families
| House | Parents | Children |
|---|---|---|
| The Warm Kettle | Odo (cellar), Liss (kitchen) | Posy |
| Weaver's house | Jory (dyer), Wenna (weaver) | Elin |
| Hunter's house | Fenn (hunter), Skye (tanner) | Runa |
| Healer's house | Garrick (lamps), Isa (herbs) | Mio |
| Miner's house | Hob, Gerda (stonemasons) | Stig |
| The farmhouse (new) | Bram, Marit (farmers) | Tam, Nell |
| The smithy (new) | Ulf, Sigrun (smiths) | Kettil, Ebba |

- A family shares a colour in its clothes, eats at its own table and sleeps in its own beds.
- Children learn from a parent in the morning, play in the afternoon, throw snowballs in snow, and are home before dark.
- Quest people have a trade, a family colour and clothes for the season too. They stay at their post, so that the guide always finds them.

## Change something
| You want | Change |
|---|---|
| Another person or family | `Citizens.All` (the order in a house is the order of the beds) |
| Other work in a period | the table `Work` in `Citizens.cs`; a new job also needs a place in `Editor/LifeBuilder.cs` |
| Other clothes | `Wardrobe.Pick` |
| Weather, crops, talk | the list of periods in `Year.cs` |
| New pieces of clothing | `tools/remodel/models/_folk.py`, then `remodel.sh villager_m blender winter` (and `villager_f`), then `ng.sh remodel <id>` |

## Tests
| Test | It checks |
|---|---|
| `AgentScripts/YearTest.cs` | all ten periods: everybody gets to work, right clothes, crops, snow, snowballs, home before dark, the save |
| `AgentScripts/LifeTest.cs` | every bed, chair and work place can be reached; every job of the season has somebody; all in bed at night |
| `ng.sh houses` | all four floors of the seven houses |

## Where the ideas come from
Read as search summaries, not as whole books. The game bends them where it plays better.

| Topic | Taken from it | Source |
|---|---|---|
| Work through the year | sowing, hay, harvest, wood, winter by the fire | [Labours of the Months](https://en.wikipedia.org/wiki/Labours_of_the_Months), [Monthly tasks](https://www.medievalists.net/2024/02/monthly-tasks-medieval-farms/), [Calendars](https://www.medievalists.net/2022/07/medieval-calendars-labours-months/), [The agricultural year](https://strangehorizons.com/wordpress/non-fiction/articles/the-medieval-agricultural-year/) |
| Clothes | wool cloak and hood in cold and rain, mittens, straw hats in the field | [Farmers' clothes](https://www.encyclopedia.com/history/news-wires-white-papers-and-books/farmers-and-peasants-clothes-and-hygiene), [Clothes in medieval England](https://www.worldhistory.org/article/1248/clothes-in-medieval-england/), [Peasant costume](https://encyclopedia.com/humanities/culture-magazines/peasant-costume) |
| The smith | tools for the farm, horseshoes | [Agricultural tools](https://brewminate.com/medieval-agricultural-tools/), [The men behind the metal](https://www.medievalists.net/2015/04/the-men-behind-the-metal) |
| Children | small chores, play, learning from parents | [Kids in the Middle Ages](https://www.getty.edu/news/what-was-life-like-for-kids-in-the-middle-ages), [Training children](https://encyclopedia.com/history/news-wires-white-papers-and-books/training-children-adulthood) |

Not found in the sources, so made up for the game: what a smith wears in each season, how many people lived in a house, and the exact month of ploughing.
