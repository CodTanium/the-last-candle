# What is next

**Works now:** the village with castle, night train and caravan, the fortress Cinderhold with its dragon, the jungle The Drowned Green with the submarine The Iron Wreck, five worlds, more than 100 monsters, 20 bosses, quests, craft and salvage, Hard Run, and seeing each other on one network.

## Where we stopped (2026-12-30)
- Version **2.1.0** is on the branch `pre-alpha`. It is also the newest zip to download. In the 2.0.0 zip the Colosseum and the arena do not open; 2.1.0 fixes that.
- Checked: the .exe opens the maps in its self-test without errors at 82 to 116 pictures a second. 19 of 20 bosses passed `BossTest`; the last one looks like a false alarm of the test, which counts every monster on the map.
- **Still open:** a camel of the caravan stops 0.7 m beside its place, a hen can stand in low stones, the light buckler gives way a little, and the difficulty is not balanced yet.

## Now: the order of 2026-12-29
1. Movement from real gait numbers: feet that stand on slopes and steps, hips and chest that turn against each other, limits for every joint. **Done for the hero, waits for the owner to look.** Also done: new waterfalls ([how](WATERFALLS.md)).
2. Lighter effects for normal blows and spells in big packs. **Done** ([SPEED](SPEED.md)).
3. Backpack: the whole hero in view, clearer icons, what each item gives.
4. Legendary sets from long questlines.
5. More spells, and combinations of blows and spells.
6. An auction house, and a trader of rare things at the train.
7. Renting floors of houses and decorating them.
8. The arena: a traveller in the station takes you to waves of harder packs and bosses.
9. Statues and story finds on all maps, and a fifth portal by the candle.

## Also done (2026-12-30)
A sharper picture, more detail on 281 models, solid things on all maps, red marks only from bosses, finer light with mirrors in water, and tabs in the inventory ([PICTURE](PICTURE.md)).

The year and the citizens, the map and autorun, the farmland with the farmin skills, the airship, the realm window, the new person window and the seven cellars. Next on this road:
1. A quest line that starts in the cellars ([CELLARS](CELLARS.md)).
2. More farmin nodes, seeds and dishes ([FARMING](FARMING.md)).

## Before that (2026-12-26)
- Release 0.1.0 went online, with a Windows zip that was tested from an empty folder.
- Tests at the stop: `check`, `friends`, `ui`, `bot`, `trip`, `pad`, `quests`, `houses` and `exe` had no errors.
- Not tested yet: a fresh clone from GitHub on another PC. If monsters look backwards there, run `ng.sh run Scripts Scripts.Go`, then `ng.sh compile`: Unity can lose scripts at the first start.
- The secret scan on `main` is red because of a false alarm (a lamp called `_key`). It is fixed in `pre-alpha`.

## Later
1. Play together for real: share monsters and loot over the network.
2. Give the portals of Noon and the Moon places of their own; today they lead to floors 5 and 4.
3. Boss element: the game uses the element of the world, the wiki shows the one from the boss table. Make them the same.
4. The "E: talk" and "open the stash" lines overlap at Rook.
5. More music: exploring outdoors has no track of its own.
6. Unique bosses for the fortress, and a real fight with the dragon.

Want to do one of these? See [CONTRIBUTING.md](../CONTRIBUTING.md).
