# Farmland and farmin skills

**What:** a peaceful game inside the game: thirteen beds, two big houses to work in, skills that open like a tree, and a market stand with monthly rent. **Where:** right side of the village map. Rules and data `src/game/Assets/Game/Core/Farming.cs`; the running game `Runtime/FarmBook.cs`, `FarmBed.cs`, `FarmStation.cs`, `FarmUi.cs`; the bags `Core/Items.cs`, `Runtime/FarmBagUi.cs`; auto farmin `Core/FarmPlan.cs`, `Runtime/FarmAuto.cs`; the place `Editor/FarmBuilder.cs`; the models `tools/blender/farm.py`.

Back to: [ROADMAP](ROADMAP.md) · [README](../README.md)

## Play it
1. Walk over the rock bridge on the right side of the village (or fly there).
2. In the **great barn**, click the seed chest and buy wheat.
3. Click a bed and choose **Work until it grows**. The hero ploughs, spreads compost, sows and waters. Any step stops the work.
4. Come back when it is ripe. Pull the weeds and water once in between, and the harvest gets better.
5. Threshing floor, mill stones, oven: grain, flour, bread.
6. **K**, tab **Farmin**: spend your points.

| Key or click | Does |
|---|---|
| Click a bed or a workplace | the hero walks there and opens it |
| **E** | does the next step at once |
| **K**, Farmin | the farmin skills |
| **I**, tab Farmin | the farmin bag |
| A stash chest, page Farmin stash | the farmin stash and what you can make of it |
| **Continue farmin** (left side of the screen) | goes on after auto farmin was stopped |
| **J** | what happens in the realm, also on your farm and stand |

## The farmin bag and the farmin stash
Seeds, harvest, flour, oil, food and medicine have their own places. They go there by themselves when you harvest, buy, cook or find them.

| Place | Cells | Where |
|---|---|---|
| Farmin bag | 60 | backpack (I), tab **Farmin** |
| Farmin stash | 120 | every stash chest, page **Farmin stash** |

- Right click or drag moves one pile. **Put all in** and **Take all** move everything.
- Is the bag full? New things go to the farmin stash.
- Cooking, sowing and the market stand use both places, wherever you are.
- Food still works on the keys 3 and 4 when it lies in the farmin bag.
- A save from before moves its farm things by itself.

## What can I make?
The farmin stash shows two lists: **You can make now** and **Almost**, with what is missing. **All products** opens the farmin book: every product, the way to it step by step, and one button.

The book counts backwards: a berry pie needs flour, flour needs grain, grain needs wheat. So it finds a pie also when you only have wheat and berries.

## Auto farmin
1. Choose a seed (a bed, or the book) or a product (the stash, or the book).
2. The hero does everything: plough, compost, sow, water, weed, harvest, thresh, grind, cook. He walks and works as fast as by hand and learns as much.
3. Any key, a click, a dodge or a blow stops it.
4. **Continue farmin** goes on at the same step, as far as it was. When your farm things changed meanwhile, it says so and thinks again.

| Rule | Why |
|---|---|
| First the interrupted step, then the care of all beds, then the goal | nothing dries out while he cooks |
| It never spends ashes | no seed left: it finishes the beds, stops and says it |
| The goal is saved with the hero | you can go on tomorrow |

## The line of steps
Plough, compost, sow, water, weed, harvest. Every step you do well adds care, and care decides the quality: poor, good, fine, golden (more pieces, more experience). Dry soil grows at a third of the speed, tall weeds at little more than half. Work next to a farm hand is 15% faster and teaches 15% more.

A crop out of its time grows at 40%, in deep winter almost not at all. The moon house has its own weather. The year: [CITIZENS](CITIZENS.md).

## Seeds
| Seed | Rank | Farmin level | Minutes | Pieces | Grows best in |
|---|---|---|---|---|---|
| Candlepeak carrot | common | 1 | 3 | 6 | thaw, sowing, blossom, early summer, high summer, harvest, leaf fall |
| Monk's wheat | common | 1 | 5 | 8 | sowing, blossom, early summer, high summer, harvest |
| Frostleaf cabbage | common | 3 | 6 | 5 | sowing, blossom, feast, leaf fall, first frost |
| Golden corn | common | 5 | 8 | 7 | early summer, high summer, harvest |
| Red mountain berry | common | 7 | 7 | 10 | blossom, early summer, high summer |
| Healer's yarrow | uncommon | 8 | 8 | 6 | sowing, blossom, early summer, high summer, harvest |
| Ember pepper | rare | 10 | 14 | 6 | high summer, harvest |
| Lantern pumpkin | uncommon | 12 | 12 | 4 | harvest, feast, leaf fall |
| Sunwheel | uncommon | 14 | 12 | 6 | early summer, high summer, harvest |
| Moon lily | rare | 16 | 14 | 4 | the whole year |
| Abbey grape | uncommon | 18 | 16 | 9 | high summer, harvest, feast |
| Frost melon | epic | 24 | 22 | 3 | first frost, deep winter, thaw |
| Star fruit | epic | 32 | 28 | 4 | feast, leaf fall, first frost |
| Candle tree | legendary | 45 | 40 | 3 | the whole year |

Magic seeds (Ember pepper, Moon lily, Frost melon, Star fruit, Candle tree) grow only in bed 13, under the glass, until you learn **Moon soil**. The Moon lily grows only at night.

## What you make
| Place | Makes | Level | From |
|---|---|---|---|
| Threshing floor | Threshed grain x3 | 1 | 4 Monk's wheat |
| Mill stones | Stone-ground flour x2 | 1 | 2 Threshed grain |
| Mill stones | Corn meal x2 | 5 | 3 Golden corn |
| Mill stones | Sunwheel oil | 14 | 3 Sunwheel |
| Oven | Farm loaf x2 | 1 | 2 Stone-ground flour |
| Hearth | Farmhand's soup | 3 | 3 Candlepeak carrot, 1 Frostleaf cabbage |
| Oven | Mountain berry pie | 7 | 2 Stone-ground flour, 4 Red mountain berry |
| Still | Yarrow tonic x2 | 8 | 3 Healer's yarrow |
| Still | Berry cordial x2 | 9 | 5 Red mountain berry, 1 Healer's yarrow |
| Oven | Ember cornbread | 10 | 2 Corn meal, 1 Ember pepper |
| Oven | Lantern pie | 12 | 2 Stone-ground flour, 1 Lantern pumpkin |
| Hearth | Lantern stew | 14 | 1 Lantern pumpkin, 2 Candlepeak carrot, 1 Sunwheel oil |
| Still | Ember oil | 15 | 1 Sunwheel oil, 2 Ember pepper |
| Hearth | Dragon stew | 16 | 2 Ember pepper, 1 Frostleaf cabbage, 1 Sunwheel oil |
| Still | Moon draught | 17 | 2 Moon lily, 1 Healer's yarrow |
| Still | Abbey wine x2 | 18 | 5 Abbey grape |
| Still | Moon oil | 20 | 1 Sunwheel oil, 1 Moon lily |
| Hearth | Harvest feast x2 | 22 | 2 Farm loaf, 1 Lantern stew, 1 Lantern pie, 1 Abbey wine |
| Hearth | Winter sorbet | 25 | 1 Frost melon, 3 Red mountain berry |
| Still | Frost balm | 27 | 1 Frost melon, 2 Healer's yarrow |
| Still | Star wine | 33 | 1 Star fruit, 3 Abbey grape |
| Still | Elixir of the Ninth Candle | 46 | 1 Candle tree, 1 Moon lily, 1 Star fruit |

Food and medicine give health and more: strength, armour, speed, sharper blows. Oils are enchantments for the weapon in your hand. One bite of each kind counts at a time.

## Skills
24 nodes in three branches of four rows: **The Field**, **The Kitchen** and **The Moon Garden** (the magic way). Three points in a branch open its next row. You get a point for each level (1 to 50) and one for the first time you grow or make a thing. "Take all points back" costs nothing.

## Rent, like in real life
One month is one day of the game: ten minutes.

| What | Rent | You get |
|---|---|---|
| The stand on the square | 60 ashes | eight places for goods; people buy by day, also while you are away |
| The six far beds | 45 ashes | beds 7 to 12 |
| The room in the kitchen house | 50 ashes | a bed (rested: 20% more farmin experience) and a chest that shares your stash |
| A farm hand | 35 ashes | waters and weeds your beds |

The rent is taken from your purse. With an empty purse you have one month of patience; after that the town takes the place back and your goods go to your stash. Selling much of one thing makes it cheaper for a while. You choose the price: cheap, fair or dear.

## Make it bigger
- **A new crop:** one line in `Farming.Seeds`, a model `crop_<id>` and two icons (`farm_crop_<id>`, `farm_seed_<id>`).
- **A new dish, medicine or oil:** one line in `Farming.Recipes` and one in `Farming.Made`.
- **A new skill:** one line in `Farming.Nodes`, and `S.Of("<id>")` where it should count.

Quests can already ask for `farm_sow`, `farm_harvest` and `farm_make` (objective `Reach`).

## Where the ideas come from
| Idea | From |
|---|---|
| Plough, sow, water each day, seasons, quality | [Farming (Stardew Valley Wiki)](https://stardewvalleywiki.com/Farming), [Skills](https://stardewvalleywiki.com/Skills) |
| Skill trees for a trade; first time gives a point | [Dragonflight professions (PC Gamer)](https://pcgamer.com/world-of-warcraft-wow-dragonflight-professions), [Knowledge points (Wowhead)](https://www.wowhead.com/news/how-to-earn-profession-knowledge-points-in-dragonflight-330188) |
| Plough, harrow, fallow and the work of the year | [Harrow and fallow (The Met)](https://www.metmuseum.org/en/perspectives/harrow-and-fallow) |
| About four grains for each one sown | [Crop yields database (British Agricultural History Society)](https://www.bahs.org.uk/crop-yields-database/the-data/) |
| Markets and stalls that pay the town | [Trade in medieval Europe (World History Encyclopedia)](https://www.worldhistory.org/article/1301/trade-in-medieval-europe/) |

Not found: what a stall really cost a month. The rents here are made up so that they fit the money of the game.

## Test
`FarmTest` (AgentScripts): the way to all 27 places, one bed from plough to harvest, bread from the grain, selling, rent, skills, the moon bed, saving and loading. `AutoFarmTest`: an old save, both bags, the suggestions, a loaf from one seed all by itself, stop and continue at the same step, a seed that is sold in between.
