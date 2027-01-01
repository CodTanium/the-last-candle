using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>
    /// The player's quests for the whole session (survives scene changes). Built from the world layout the first time the
    /// world loads; listens to kills; NPCs, camps and place zones send their events here. Rewards go to the player.
    /// </summary>
    public static class QuestBook
    {
        public static QuestLog Log { get; private set; }
        public static System.Collections.Generic.Dictionary<string, string> Pending;   // from a save, applied when the log exists

        public static void EnsureFor(WorldLayout w)
        {
            if (Log != null) return;
            Log = new QuestLog(QuestLog.ForWorld(w));
            if (Pending != null) { Log.Restore(Pending); Pending = null; }
            Log.Updated += q => Hud.Toast($"Quest updated: {q.Title}");
            EnemyBrain.Killed += e => { if (e != null && e.Def != null) Log?.Event(ObjectiveKind.Kill, e.Def.Id); };
        }

        static bool _hooked;
        /// <summary>The refuge's own quests (dungeon scene).</summary>
        public static void EnsureDungeon()
        {
            Objective O(ObjectiveKind k, string t, int n, string text) => new Objective { Kind = k, Target = t, Need = n, Text = text };
            Sagas = Saga.Read(Resources.Load<TextAsset>("Data/saga")?.text); Log = new QuestLog(new[]
            {
                new QuestDef { Id = "way_down", Title = "The way down", Giver = "maren", TurnIn = "ilse", Requires = "", Intro = "You see the candle? It has burned since before the village. Below us, in the Drowned Halls, something is blowing on it. Cross the bridge, go through the door, and find Captain Ilse. She keeps the last light down there.", Outro = "You look like someone who can carry a flame. Good. The halls are deep, and we were never many.", Xp = 50, Gold = 100, Objectives = { O(ObjectiveKind.Talk, "ilse", 1, "Go through the door over the bridge and find Captain Ilse") } },
                new QuestDef { Id = "four_doors", Title = "Four sleeping doors", Giver = "ysolde", TurnIn = "", Requires = "", Intro = "Stand near each of the four gates for a moment, will you? They answer to warm blood. I want to know which of them wakes first.", Outro = "All four? Then they know you now. Remember that, when one of them opens.", Xp = 70, Gold = 140, Objectives = { O(ObjectiveKind.Reach, "gate_ember", 1, "Stand before the Ember Throat"), O(ObjectiveKind.Reach, "gate_frost", 1, "Stand before the White Silence"), O(ObjectiveKind.Reach, "gate_grove", 1, "Stand before the Drowned Garden"), O(ObjectiveKind.Reach, "gate_storm", 1, "Stand before the Broken Sky") } },
                new QuestDef { Id = "old_places", Title = "Old hiding places", Giver = "sela", TurnIn = "", Requires = "", Intro = "My grandmother hid five chests on this peak and drew no map. I am too well known to go looking. You are not.", Outro = "Ha! She always said the edge was the safest place. Keep what you found.", Xp = 60, Gold = 160, Objectives = { O(ObjectiveKind.Reach, "village_chest", 3, "Open hidden chests in Candlepeak") } },
                new QuestDef { Id = "kind_word", Title = "A kind word", Giver = "anwen", TurnIn = "", Requires = "", Intro = "People here forget to ask each other how they are. Speak with Tove, with Hald and with old Rurik. Just listen. It is medicine too.", Outro = "See? They stand a little straighter. Take this, for your own wounds.", Xp = 50, Gold = 90, Objectives = { O(ObjectiveKind.Talk, "tove", 1, "Speak with Tove the Hunter"), O(ObjectiveKind.Talk, "hald", 1, "Speak with Hald the Innkeeper"), O(ObjectiveKind.Talk, "rurik", 1, "Speak with Old Rurik") } },
                new QuestDef { Id = "thin_pack", Title = "Tracks that lead up", Giver = "tove", TurnIn = "", Requires = "", Intro = "I found footprints on the north path. No boots. No toes either. Whatever climbs out of there, make it fewer.", Outro = "I slept a whole night. That is your doing.", Xp = 140, Gold = 260, Objectives = { O(ObjectiveKind.Kill, "*", 30, "Slay what walks in the halls") } },
                new QuestDef { Id = "picture_book", Title = "The picture book", Giver = "pim", TurnIn = "", Requires = "", Intro = "My book fell in the hole. The one with the dragon! It said burnt library on the sign. Can you go look? Please please please?", Outro = "You went ALL the way there? Was there a dragon? ...You can keep the book. You need it more.", Xp = 90, Gold = 120, Objectives = { O(ObjectiveKind.Reach, "The Burnt Library", 1, "Find the Burnt Library") } },
                new QuestDef { Id = "hald_keg", Title = "The keeper's keg", Giver = "hald", TurnIn = "", Requires = "", Intro = "My father hid a keg in the old forge under us, the day the water came. I do not want it back. I want to know somebody drank to him there.", Outro = "To my father, then. And to you. The soup is free, tonight and always.", Xp = 100, Gold = 180, Objectives = { O(ObjectiveKind.Reach, "The Drowned Forge", 1, "Stand in the Drowned Forge") } },
                new QuestDef { Id = "rurik_oath", Title = "Forty years at the door", Giver = "rurik", TurnIn = "", Requires = "", Intro = "I never went in. Forty years, and I never went in. Go for me. Find the hall where the bones are kept and say my name. Rurik. They will know.", Outro = "You said it? Out loud? ...Good. Good. I can sit down now.", Xp = 110, Gold = 200, Objectives = { O(ObjectiveKind.Reach, "Ossuary Hall", 1, "Say Rurik's name in the Ossuary Hall") } },
                new QuestDef { Id = "ninth_lantern", Title = "The Ninth Lantern", Giver = "rurik", TurnIn = "", Requires = "rurik_oath", Intro = "There was a company once. The Ninth Lantern, sixty-one of them. They went through the Gate of Embers to kill the dragon, and I held the door. Eight things of theirs must still lie in Cinderhold. Read them. Then come and tell me how it ended.", Outro = "So she wrote my name. Forty years I thought I was the coward. ...Nine came home, you say? Then I know who left the flowers.", Xp = 260, Gold = 380, Objectives = { O(ObjectiveKind.Reach, "remnant", 8, "Read what the Ninth Lantern left in Cinderhold") } },
                new QuestDef { Id = "first_light", Title = "Below the last candle", Giver = "ilse", Intro = "You came down alive. Good. The halls behind me breathe with the dead. Thin them out, and learn how your blade sings.", Outro = "I heard steel all the way up here. Take these ashes. They spend well with the merchants.", Xp = 60, Gold = 120, Objectives = { O(ObjectiveKind.Kill, "*", 12, "Lay the dead to rest") } },
                new QuestDef { Id = "two_seals", Title = "Two seals", Giver = "ilse", Requires = "first_light", Intro = "The Abbot locked himself in with two seals. One lies in the burnt library, one in the forge. Each has a keeper.", Outro = "Both seals gone. I can feel the cold from the crypt already.", Xp = 180, Gold = 300, Objectives = { O(ObjectiveKind.ClearCamp, "seal", 2, "Break the seals") } },
                new QuestDef { Id = "the_abbot", Title = "The Ashen Abbot", Giver = "ilse", Requires = "two_seals", Intro = "Now the crypt is open. Go and put the Abbot out like the candle he is.", Outro = "It is done, then. The candle still burns, and so do you.", Xp = 400, Gold = 800, Objectives = { O(ObjectiveKind.Kill, "crypt_abbot", 1, "Slay the Ashen Abbot") } },
                new QuestDef { Id = "cistern", Title = "What the water keeps", Giver = "odile", Intro = "My brother carried candles to the flooded cistern. He never came back. Will you look?", Outro = "Only water, then. Thank you for looking. Few would.", Xp = 80, Gold = 150, Objectives = { O(ObjectiveKind.Reach, "The Flooded Cistern", 1, "Find the Flooded Cistern") } },
                new QuestDef { Id = "vault", Title = "A key to nothing", Giver = "brenn", Intro = "There is a king's vault past the forge. I forged its hinges. Tell me if they still hold.", Outro = "Still holding! I knew it. Here, for your trouble.", Xp = 120, Gold = 250, Objectives = { O(ObjectiveKind.Reach, "The King's Vault", 1, "Find the King's Vault") } },
                new QuestDef { Id = "quiet_graves", Title = "Quiet graves", Giver = "maelis", Intro = "Behind the library lie the catacombs. The bones there do not lie still any more, and I cannot read bones that walk. Put them back to sleep for me.", Outro = "Ah. Hear that? Nothing. The best word a bone ever said to me.", Xp = 160, Gold = 280, Objectives = { O(ObjectiveKind.ClearCamp, "The Catacombs", 1, "Clear the Catacombs") } },
                new QuestDef { Id = "ninth_cup", Title = "The ninth cup", Giver = "torin", Requires = "first_light", Intro = "Nine of us went down. We prayed in the great nave the night before, all nine. Something else prays there now. Throw it out, and light one candle for them.", Outro = "Nine cups, and tonight all of them full. Sit with me a while.", Xp = 220, Gold = 360, Objectives = { O(ObjectiveKind.Reach, "The Great Nave", 1, "Find the Great Nave"), O(ObjectiveKind.ClearCamp, "The Great Nave", 1, "Clear the Great Nave") } },
                new QuestDef { Id = "inside_lock", Title = "Locked from the inside", Giver = "dunstan", Intro = "I dug my way into a gaol once, east of here. Every cell was locked from the inside. Think about that. Then go and see what they were hiding from.", Outro = "So it was still in there with them. I am glad I dug the other way.", Xp = 170, Gold = 300, Objectives = { O(ObjectiveKind.ClearCamp, "The Sunken Gaol", 1, "Clear the Sunken Gaol") } },
                new QuestDef { Id = "warm_eggs", Title = "Warm eggs", Giver = "vey", Intro = "There is a pit where eggs lie in heaps, warm as bread. Do not bring me one. Bring me the news that there will be no more.", Outro = "Good. Some spells should not hatch.", Xp = 190, Gold = 320, Objectives = { O(ObjectiveKind.ClearCamp, "The Brood Pit", 1, "Clear the Brood Pit") } },
                new QuestDef { Id = "singing_steel", Title = "Steel that sings", Giver = "corin", Intro = "You carry half a smithy of junk on your back. Break five things down, then make one thing you are proud of. That is the whole trade.", Outro = "Hear the ring in it? That is not my work. That is yours.", Xp = 130, Gold = 240, Objectives = { O(ObjectiveKind.Reach, "salvage", 5, "Salvage five things"), O(ObjectiveKind.Reach, "make", 1, "Make one thing at the anvil"), O(ObjectiveKind.Reach, "rank", 1, "Upgrade a thing at the anvil") } },
                new QuestDef { Id = "beast_pens", Title = "The beast pens", Giver = "ysolde", Requires = "four_doors", Intro = "The Gate of Embers is awake, and I hear dogs behind it. Many. The lord of that fortress keeps pens east of his outer ward. Empty them before they find the way up to us.", Outro = "Quiet on the other side. Even the gate breathes easier.", Xp = 240, Gold = 420, Objectives = { O(ObjectiveKind.ClearCamp, "The Beast Pens", 1, "Clear the Beast Pens in Cinderhold") } }
            });
            for (int d = 2; d <= CryptRoom.Depth; d++) { var q = new QuestDef { Id = "floor_" + d, Title = "Floor " + d, Giver = "ilse", Intro = "The portal keeps sinking. Another floor, another keeper. Go, before it learns your name.", Outro = "One floor quieter. I marked it on the wall, with your name beside it.", Xp = 200 + 60 * d, Gold = 300 + 120 * d }; q.Objectives.Add(O(ObjectiveKind.ClearCamp, "seal", 2, "Break the seals")); q.Objectives.Add(O(ObjectiveKind.Kill, "crypt_abbot", 1, "Slay the keeper")); Log.Defs[q.Id] = q; Log.State[q.Id] = QuestState.Available; }
            foreach (var line in Sagas) foreach (var q in line.Parts) { Log.Defs[q.Id] = q; Log.State[q.Id] = QuestState.Available; }
            if (Pending != null) { Log.Restore(Pending); Pending = null; } Log.Updated += q => Hud.Feed("Quest: " + q.Title, new Color(1f, 0.85f, 0.45f)); Smith.Worked = w => Event(ObjectiveKind.Reach, w); if (_hooked) return; _hooked = true; EnemyBrain.Killed += e => { if (e == null || e.Def == null) return; Log?.Event(ObjectiveKind.Kill, e.Def.Id); if (e.IsElite) Log?.Event(ObjectiveKind.Kill, "elite", 1, true); if (e.IsBoss) Log?.Event(ObjectiveKind.Kill, "boss", 1, true); };
        }

        /// <summary>The long quest lines for the legendary sets (Resources/Data/saga.txt), new for every session.</summary>
        public static System.Collections.Generic.List<Saga.Line> Sagas = new System.Collections.Generic.List<Saga.Line>();

        public static void Event(ObjectiveKind k, string target) => Log?.Event(k, target);

        /// <summary>Take a quest. Chests opened before this moment count too: they open only once, so the quest could never end otherwise.</summary>
        public static bool Accept(string id) { if (Log == null || !Log.Start(id)) return false; CountChests(); return true; }
        /// <summary>Village chests already opened (LootChest.Taken is kept in the save) into the quest. Also repairs an older save that got stuck.</summary>
        public static void CountChests() { int n = 0; foreach (var k in LootChest.Taken) if (k.StartsWith("peak_")) n++; Log?.AtLeast(ObjectiveKind.Reach, "village_chest", n); int read = 0; foreach (var k in LootChest.Taken) if (k.StartsWith("read_nine_")) read++; Log?.AtLeast(ObjectiveKind.Reach, "remnant", read); int pages = 0; foreach (var k in LootChest.Taken) if (k.StartsWith("read_")) pages++; Log?.AtLeast(ObjectiveKind.Reach, "remnant_page", pages); }

        /// <summary>An heirloom with its magic rolled at the level of the hero: into the bag, or at the feet when the bag is full.</summary>
        public static ItemStack Give(string item)
        {
            var pc = PlayerController.Instance; var d = ItemDb.Get(item); if (d == null || pc == null) return null; var s = new ItemStack(d); if (d.Gear) LootTable.Roll(s, new Rng((uint)UnityEngine.Random.Range(1, int.MaxValue)), pc.Progress.Level); if (!pc.Bag.AddStack(s)) LootDrop.Drop(s, pc.transform.position, null, true);
            var c = BackpackUi.Rar[d.rarity]; Juice.Pillar(pc.transform.position, c, 1.8f, 12f, 1.6f); Strike.Star4(pc.transform.position + Vector3.up * 1.6f, 2.4f, c); return s;
        }

        public static void TurnIn(string id)
        {
            var pc = PlayerController.Instance; if (Log == null || pc == null) return;
            var (xp, gold) = Log.TurnIn(id);
            if (xp <= 0) return; Juice.Quest(true);
            pc.Progress.AddXp(xp); pc.Bag.Ashes += gold; if (Give(Log.Defs[id].Reward) is { } got) { Hud.Toast($"{got.Def.name} is yours!"); Sfx.Play("key", pc.transform.position); return; }
            Hud.Toast($"Quest complete! +{xp} xp, +{gold} ashes"); Sfx.Play("key", pc.transform.position);
        }
    }
}
