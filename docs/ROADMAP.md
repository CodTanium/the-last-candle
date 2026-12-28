# What is next

**Works now:** the village, the fortress Cinderhold with its dragon, five worlds, more than 100 monsters, 20 bosses, quests, Hard Run, and seeing each other on one network.

## Where we stopped (2026-12-28)
- In `pre-alpha`, not released: better models for the whole game, bigger halls, richer boss fights, hands that hold, craft and salvage, animals, and the numbered library in the README.
- Tests at the stop: see the last commit message.

## Before that (2026-12-26)
- Release 0.1.0 is online, with a Windows zip that was tested from an empty folder. Work goes on in the branch `pre-alpha`.
- Tests at the stop: `check`, `friends`, `ui`, `bot`, `trip`, `pad`, `quests`, `houses` and `exe` had no errors.
- Not tested yet: a fresh clone from GitHub on another PC. If monsters look backwards there, run `ng.sh run Scripts Scripts.Go`, then `ng.sh compile`: Unity can lose scripts at the first start.
- The secret scan on `main` is red because of a false alarm (a lamp called `_key`). It is fixed in `pre-alpha`.

## Next steps
1. Play together for real: share monsters and loot over the network.
2. Give the portals of Noon, Tides and the Moon places of their own; today they lead to floors 5, 2 and 4.
3. Boss element: the game uses the element of the world, the wiki shows the one from the boss table. Make them the same.
4. The "E: talk" and "open the stash" lines overlap at Rook.
5. More music: exploring outdoors has no track of its own.
6. Unique bosses for the fortress, and a real fight with the dragon.

Want to do one of these? See [CONTRIBUTING.md](../CONTRIBUTING.md).
