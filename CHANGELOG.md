# Changelog

## Not released yet
- Better 3D models for the whole game: 119 monsters and bosses, 67 objects, the villagers, four loose weapons and 116 pieces of houses, fortress, ruins and portals. Real skin, fur, cloth, stone and metal, with new pictures for each model. Skeletons, animations and heights are the same as before.
- Two new bodies instead of the old mannequins: the hollow husk and the gloam archer.
- Fixed: a plant pot blocked the top of the stairs in three houses.
- New commands `tools/remodel/rich.sh` (monsters, weapons, objects) and `pieces.sh` (house, fortress, ruin and portal pieces), both with undo. The first versions stay in the repo. New checks: `RichCheck`, `PieceCheck`, `Lineup` (picture sheets, before and after).
- New body for the hero (Warden): same skeleton and moves, new steel, cloak, gear, cloth, leather and skin; pictures up to 4K. Undo: `bash tools/remodel/remodel.sh warden undo`.
- The dragon has a body: neck, back, folded wing, claw and a tail round his gold. He sleeps rolled up in a real cavern (no more black hole behind the head), breathes, and wakes when you come close.
- Fog and weather in layers: ground fog that drifts, light from the sun and lamps in the air, rain and snow in four depths, own air for the village, the fortress and each world. The air stays clear round the hero. The Weather slider rules it all.
- The village is calmer and richer: far fewer lamps, and houses with trade signs, awnings, flower boxes, roses, flags, barrels, crates, benches, roof windows, weather vanes, a stork and a cat. The insides got furniture.
- The hero runs upright with long steps (own run move) and no longer slides when turning back.
- Reach of every weapon = its real length in the picture; all attacks are shorter. Knives short, swords middle, spears long.
- Bosses are twice as big again, with longer reach and their own light.
- Fixed: an attic desk that stuck out through the house wall.
- New tool `tools/remodel/`: does the same for other characters, one recipe file each. New steps `ng.sh model`, `moves`, `remodel`, `remodel-undo`.
- New look: carved warm stone, moss, palms, vines and fire bowls. The village has a temple with a round terrace over the way down, broken arches, stone walls along the cliff and striped market stalls; the sun stands lower and the ground is worn stone and earth.
- The halls below (both floor plans) use the same stone: carved walls, floors and columns, moss, plants and fire along the walls, warm light instead of blue moonlight. The other worlds keep their own colours.
- The village camera uses a longer lens, closer to a painted isometric picture.

## 0.1.0 (2026-12-26): first open source version
- The village Candlepeak, five worlds, more than 100 kinds of monsters, 20 bosses, 259 items, quests, Hard Run and play on one network.
- Eight monsters, three swords and some music from paid or store packs were replaced or taken out, so everything in this repo is free to share.
