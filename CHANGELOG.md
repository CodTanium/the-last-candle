# Changelog

## 2.1.2 (2026-12-31): One hero, one place
- **The same hero on two computers:** the first game now stops and says why. On the public server the reason got lost on the way, so both games could take the hero from each other again and again.
- **Quicker back after a restart of the server:** the game hears at once that the line ends, not after 20 seconds.

## 2.1.1 (2026-12-31): Unstuck, and a server that may sleep
- **Unstuck** (Esc): caught between things? The hero steps to the nearest free place. Again within 30 seconds: to the nearest waypoint, checkpoint or the start of the map, but not in a fight.
- **Playing online waits for a sleeping server:** a free host needs about a minute to wake up. The game now waits up to 90 seconds and says so; before, it gave up after 15.
- **The website runs on Render** (`homepage/render/`): one container, one small repo, a privacy page, and `ADMIN_NAME` for the first admin.

## 2.1.0 (2026-12-30): a new dragon, sharp monsters and a chat
- **Vharoth is new:** a long black head with a crown of horns, thousands of scales in many sizes, ember light under his chest, two great paws on the sill and folded wings. How: `docs/DRAGON.md`.
- **Sharp monsters:** the motion blur is gone. It smeared whole packs.
- **Fewer short stops in big fights:** shaders, models and sounds are made ready while the map loads. How: `docs/SPEED.md`.
- Fixed: after some time the legs and the body of the running hero were out of step.
- **A far picture behind the station:** a dead royal city, a monastery on a cliff with waterfalls, a long bridge and a burning mountain. The camera looks up to it at the platform.
- **Chat:** press Enter while you play online. The game and the website share one room.
- **The website can do more:** news, make a hero, bring your offline hero online, chat, and an admin who can silence an account or remove a line.
- **Ready for a real server:** one file to upload (`homepage/pack.mjs`), backup and restore (`homepage/backup.mjs`), and the game reads the address of the server from `server.txt`. Steps: `homepage/README.md`.
- Fixed: the .exe of 2.0.0 could not open the Colosseum and the arena behind the train. Both maps were missing in it.

## 2.0.0 (2026-12-30): finer light, the farmland, the colosseum and a website
- **A sharper picture:** full screen in the size of your screen, smooth edges, a sharpness slider and three picture levels (Fast, High, Ultra). How: `docs/PICTURE.md`.
- **Models with more detail:** 281 monsters, objects and weapons got a paint pass with folds, worn edges and dust. New firs, birds, crystals, farm beds, and finer stone and earth.
- **Finer light:** darkness in folds and corners, bridges and lamps mirrored in water and puddles, light through skin, 41 roughness maps, beams in the air, and a light motion blur of fast things only. How: `docs/PICTURE.md`.
- **Tabs in the inventory:** All, Gear (weapons, armour, jewels), Potions, Scrolls, Spells, Parts, Misc and Farmin. A tab shows only its own things, close together. The stash follows the same tab.
- **Nobody walks through things:** about 1080 pieces on all maps are solid now, for people, animals, monsters and you.
- **Red marks only from bosses.** Normal monsters show a blow with their body.
- **Basic attacks without light effects,** and big packs under attack no longer make the game stutter so much.
- Fixed: after some minutes of fighting and changing weapons the hero ran with a bent body.
- Fixed: the extra portal north of the great candle is gone. Its reward is still there.
- **Website and server:** a limit on wrong passwords per name, a queue for many logins at once, and safe cookies behind an https address. How to run it: `homepage/README.md`.
- **Music with names:** all 50 new tracks stand in `CREDITS.md`, and `tools/get-music.py` downloads them again.
- **The Colosseum:** a stair in the middle of the square goes down to an arena in the desert at night, with full seats and Caesar with his guards. 20 waves, and a chest with a part of a great set after every fifth wave.
- **The arena behind the train:** Ovid at the station sends you to a platform with another weather and other monsters every time. Tolla buys, sells and mends after each wave.
- **The auction house:** Lysander sells for others and for you: starting bid, buyout, time, deposit and a share for the house. Prices follow what is really paid.
- **Complete gear sets** for the five classes, and a new hero begins with class, body, outfit, hair and name.
- **The ground remembers a fight:** heavy blows break stone, sand, earth and ice, and it stays broken. From level 50 a circle of light wakes under the great blows. How: `docs/GROUND-EFFECTS.md`.
- **Accounts and playing online:** heroes on a server, other players in the same places. You run the server yourself for now (`homepage/README.md`); monsters, quests and treasure are not shared.
- **A longer jungle river** with The Mayur, the royal submarine of Maharaja Vyaghraj.
- **The farmland:** a new place on the right side of the village: thirteen beds, a great barn, a kitchen house, a windmill, a moon house, a pasture and people at work. Plough, compost, sow, water, weed, harvest. 14 kinds of seeds up to legendary. How: `docs/FARMING.md`.
- **Farmin skills:** 24 nodes in three branches (field, kitchen, moon garden), 50 levels, 22 recipes for food, medicine and weapon oils. In the skill window (K).
- **A farmin bag and a farmin stash:** farm things have their own places in the backpack and in every stash. The stash suggests what you can make of what you have, and what is almost there.
- **Auto farmin:** choose a seed or a product, and the hero does the whole line by himself. Any key stops it, and "Continue farmin" goes on at the same step.
- **Rent and trade:** a stand on the square, more beds, a room and farm hands, all paid by the month.
- **The Sky Bridge and the royal airship:** a long wooden bridge behind the station and a flying boat to the farmland, the castle, Cinderhold and the jungle. How: `docs/BALLOON.md`.
- **The realm, now (J):** is the train here, is the grim reaper here, what does the farm do. A line of news always stands beside the small map.
- **The person window is new:** a portrait card, facts to click, golden words that explain themselves, questions as buttons, quest progress. All 70 people have a short profile.
- **Seven strange cellars** under the seven houses, with pages, signs and a secret for later. How: `docs/CELLARS.md`.
- **People keep their distance:** villagers walk round each other and round you.
- **The grim reaper leaves the square from 10:00 to 13:00,** unless it has a quest for you.
- Fixed: autorun to a marked place ran on to the quest instead of stopping there.
- **A year in the village:** ten periods of ten minutes, from Thaw to Deep winter. Work, clothes, crops, trees, snow and talk follow. How: `docs/CITIZENS.md`.
- **Real citizens:** seven families with a trade, a home and children. Two new houses: the farmhouse and the smithy.
- **Clothes for the weather:** coats, cloaks, hoods, fur, mittens, skirts and straw hats, for quest people too. Rain pulls the hoods up.
- **The map (M) and the quest log:** this area or a painted world, all quest lines, what to do now and where. How: `docs/MAP-AND-QUESTS.md`.
- **Always a small map,** now on every map and not only in the halls, with the road to the goal.
- **Autorun (G):** the hero walks the followed quest, through gates to other maps too. Any key stops it.
- **Waypoints and checkpoints:** walk over the rings once, then travel from the map.
- **Who are you talking to:** a big window with portrait, life, quest line and three questions: is it a chain, must I bring something, what do I do now.
- **A smaller game:** textures as big as a 4K screen can show, lighter stored models, better packing. How: `docs/HOUSE-CLEANING.md`.
- **Movement from real gait numbers:** the hero runs upright, the chest turns against the hips, the leg in the air swings from the hip, feet stand on steps and slopes, and no wrist or elbow bends further than a real one. Villagers and human-like monsters turn their trunk and place their feet the same way. Numbers and sources: `docs/MOVEMENT.md`.
- **New waterfalls:** water that speeds up and tears as it falls, foam, rings, spray and a rainbow in the right place. The great fall of the village runs down a real cliff and faces the camera. How: `docs/WATERFALLS.md`.
- Fixed: small plants floated on the river of the jungle.

## 0.2.0-pre-alpha.1 (2026-12-29): the jungle, the submarine, the castle and the train
A test version from the branch `pre-alpha`. It holds everything since 0.1.0, also what was in the downloads "update 1" and "update 2".

- **The Drowned Green:** a jungle hunting ground behind the green portal: fern road, a great fig tree, a drowned idol, a rotten camp, a waterfall, and a wide river you can cross. 45 new models. Day and night change who hunts you; macaws, moths, bats, fish and a herd of tapirs and capybaras live there by the clock. Glowing flowers open at night. The Green Regent rules it.
- **The Iron Wreck:** a rusted submarine lies in the river. Go in through the wound in its side: eight rooms on the upper deck, a stair at the stern, three flooded holds below, and a cave under the broken keel where the Captain Below waits. 56 new models, logs to read, eight chests.
- **The Thinking Room:** the last room of the upper deck holds the ship's computers: tube cabinets, tape, a cipher machine, a memory core, and screens where the code really runs. Type six commands at the terminal, and the program prints something it has looked for since 1943.
- **13 new monsters and bosses** for both places, all with their own skin and moves.
- **Weapons:** every weapon model is new, and nine legendary ones have one burning part that breathes and flares when you strike: Wickbrand, The Ninth Word, Spine of Cinderhold, Eventide's Last Whistle, Drowned Man's Anchor, Bell of the Ninth Hour, Crown of Nine Candles, Ember Fang and the shield Leviathan's Hatch.
- **Packs are three times bigger:** most are weaker followers round their leader, so it is a crowd and not a wall.
- **Three times the detail on the ground:** 28 new small pieces (bones, skulls, shards, slabs, arrows, coins, ash, fallen helmets, grass, flowers, leaves, twigs, mushrooms) lie by the thousand on every floor, thick along the walls and thin where you walk. They are drawn in batches round the hero.
- **Lighter copies for far away:** every piece of the town, castle, fortress, jungle, submarine and halls now has them (Unity Mesh LOD), so the finer models cost little.
- **Twice as fast:** the renderer first finds out what is visible and paints only that (depth priming). The fortress went from 50 to about 110 pictures a second with the same picture.
- **Light:** the light that belongs to characters no longer falls on floors and walls (it did, everywhere, and made the picture flat). Halls are dark with warm pools of light, characters have a bright edge, the camera is closer.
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
