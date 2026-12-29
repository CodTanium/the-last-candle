# Changelog

## Not released yet
- **Highcandle Castle:** houses 4 and 7 are gone. In their place one big castle runs south from the town in three steps: the outer ward, the royal court with the keep, and the round garden of the guardians over the valley. You can walk all of it. Walls between you and the camera fade away. Level design only for now: no enemies yet.
- **The night line:** a railway behind the town with a viaduct, a tunnel, a glass-roofed station and the steam train "Eventide". It comes in, stands ten minutes (travellers get off, wait and board), whistles and drives away; three minutes later the next one comes.
- **The caravan:** a bazaar with camels, wagons, tents and five traders. It walks up the mountain road, opens for eight minutes, folds up and walks away.
- **A town that answers:** 32 things to use: bells, fountains, telescopes, training dummies, a camel to stroke, food stalls, a fortune teller, a lute, notice boards, and 14 candles to light (light them all for a reward). Quests can ask for them later.
- **Own sounds** for train, bells, camels, lute and water, made by `tools/make-sounds.py`.
- **New colours:** the yellow cast is gone. Dark, calm stone, cold air, warm light only round fire, violet dusk and blue neon nights. Softer contrast, so it is easier on the eye.
- **The dragon has many colours:** a night-blue and teal back with violet sheen, crimson snout and throat, turquoise eyes, light in the seams between the scales.
- **New lava:** a drifting skin of dark plates with glowing cracks (yellow in the middle, red at the edge), bubbles that burst, sparks and smoke.
- **The Ninth Lantern:** Cinderhold now tells what happened to the company that came for the dragon forty years ago: 52 fallen soldiers, their camp, graves, ram, shield wall and last barricade, eight pages to read, and a quest from old Rurik.
- **Running:** the legs no longer point outwards. Feet land close to one line, as real runners do (step width 0.37 before, 0.15 now, measured in the leg length).
- **Library in the README:** maps of every floor from above and pictures of all bosses, monsters, weapons, houses, people, quests, animals, objects and items, each with a fixed number (`tools/library/library.py`).
- **Bigger halls:** four new wings on both floor plans (The Catacombs, The Great Nave, The Sunken Gaol, The Brood Pit), a rocky cavern under the floors, foundations under the walls, and a new court in the fortress, The Beast Pens. About twice as many monsters; a second group comes when the first is almost beaten.
- **Boss fights:** every boss changes twice during the fight (shield, swarm, giant, wraith, mirror, burning ground, storm or another body), calls its own kin, has new attacks, and some stand up a second time.
- **Hands:** fingers close round the grip, the wrist follows, and long weapons are held with both hands. Nine new weapon models, so a greatsword, a hammer and a slim blade look different.
- **Fighting:** own chains of blows for each kind of weapon, 15 new moves for the hero and the human-like monsters, bodies that give way to a blow, heads that follow you, and getting up after a fall.
- **Salvage and craft at the anvil:** salvage gives dust, make gear from materials, raise the rank (up to 8) and the tier (up to 5), temper, and fuse two things of the same grade. Nothing worn or locked can be lost.
- **Backpack:** choose many things at once and sell or salvage them; a lock protects what you want to keep.
- **Animals:** real sheep, goats, cows, pigs, dogs, cats, hens and roosters with legs that walk. They were balls before. The dog comes to say hello.
- **The halls look lived in:** 15 new small models (full bookcases, heaps of books, rugs, banners, candles, bones, dead guards, a feast table, an alchemy table, crates, chains, webs), about 200 of them on each floor plan, placed to fit the story of each room. The fortress got 47 of them and the seven houses 48.
- Water: light lines that move on the bottom, a stone rim round the pools, round leaves and flowers on them.
- 20 new objects for the halls, a fine grain on all models up close, 6 new quests, more chests.
- Fixed: with a full backpack, melting and salvaging lost materials. Melting now waits for room, and salvage pays the rest in ashes. Helpers called by a boss give a quarter of the experience.
- Fixed: the walk test ran into a portal; it looks for open ground now.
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
