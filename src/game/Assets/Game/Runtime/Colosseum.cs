using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TypeO.Core;
using UnityEngine;
using UnityEngine.AI;

namespace TypeO
{
    /// <summary>
    /// The colosseum behind the dark bubble: twenty waves, each a show with a name, all of them at night by torchlight. The hero strikes the gong (or tells the lanista) and only then a wave begins.
    /// The house plays along: gates rise, lifts bring packs up through the sand, spikes stand in it from the sixth wave on, two levers let the bronze lions breathe fire, and the crowd falls in love or falls asleep (Favour) and throws gifts.
    /// The well of Asclepius heals and refills: always between waves, once in a wave. Built by Editor/ColosseumBuilder.cs.
    /// </summary>
    public sealed class Colosseum : MonoBehaviour
    {
        public sealed class Show { public string Name = "", Line = "", Foes = "", Boss = "", Called = ""; public int Champions; public bool Lifts; }
        static Show W(string name, string line, string foes, int champions = 0, bool lifts = false, string boss = "", string called = "") => new Show { Name = name, Line = line, Foes = foes, Champions = champions, Lifts = lifts, Boss = boss, Called = called };
        public static readonly Show[] Shows =
        {
            W("The First Hunt", "Rats and wolves. The people are still finding their seats.", "crypt_rat*6 wolf*4"),
            W("The Hounds", "Hungry since the day before yesterday.", "wolf*5 cinder_hound*3 phase_hound*2"),
            W("The First Pairs", "Men who owe money, and men who like this.", "grave_robber*5 tomb_guard*4", 1),
            W("Boars and Rams", "Stand still, step aside. In that order.", "boar_raider*5 ram_guard*3 sporeling*4", 1),
            W("The Queen of the Pack", "She raised two boys who built a city. She did not like it.", "wolf*6 frost_wolfkin*2", 0, false, "wolf_queen", "Lupa, Queen of the Pack"),
            W("The Fishermen", "Watch the sand. They come up through it.", "swamp_lizard*6 drowned_one*5", 1, true),
            W("Arrows from the Shade", "The cheap seats throw better than this. Not by much.", "bone_archer*6 pale_huntress*3 grave_robber*6", 1),
            W("The Convicts", "Who lives till evening goes home. They have been told that before.", "chained_convict*6 crypt_monk*5 grave_robber*4", 2, true),
            W("Beasts of the South", "A senator paid for all of this. He is leaning forward.", "mantis_blade*4 cobra_dancer*3 beetle_guard*2 sun_scarab*2 copper_beetle*6", 1, true),
            W("The Bull Under the House", "It has lived under this floor for a long time. Somebody left the door open.", "cog_soldier*6 gear_monk*3", 0, true, "iron_calf", "Asterion, the Bull Below"),
            W("The Show from the North", "They brought their own snow. It melted in the port.", "yeti*2 ice_ghoul*6 snow_goblin*9", 2, true),
            W("The Four Colours", "Red, white, blue and green. Everybody up there has money on one of them.", "rime_knight*4 stag_knight*4 tomb_guard*4 cog_soldier*4", 4),
            W("The Fire Eaters", "Do not let the small ones come close.", "bomb_goblin*9 salamander*4 ember_dancer*4 lamp_eater*2", 2, true),
            W("The Heavy Door", "It takes twelve men to open that gate. They have all gone home.", "forge_bull*2 coffin_bearer*3 shard_brute*2 bloated_dead*3", 2),
            W("The Grey Mountain", "It crossed the Alps. It is still angry about that.", "snow_goblin*10 ram_guard*4", 1, false, "white_mammoth", "Surus, the Grey Mountain"),
            W("The Masks", "The theatre has closed. The actors needed work.", "puppet*11 glass_dancer*6 page_wraith*4", 3, true),
            W("The Sea Battle", "There used to be water in here, and ships. Some never left.", "drowned_one*9 eel_priest*4 bloated_dead*3 swamp_lizard*5", 3, true),
            W("The Old Guard", "Ten years each on this sand. They nod at you.", "tomb_guard*6 rime_knight*5 stag_knight*4 pale_huntress*4", 8),
            W("The Last Pairs", "Everything that is left in the cellar.", "mantis_blade*4 salamander*4 yeti*2 forge_bull*1 glass_dancer*4 bone_archer*5 phase_hound*5", 7, true),
            W("The Champion", "Three hundred fights. The crowd has gone quiet.", "cog_soldier*6 stag_knight*4", 2, true, "clock_tyrant", "Ferox, who never lost"),
        };
        public const int Last = 20; const string B = "colo_best_", Won = "colo_free";
        public static Colosseum Current { get; private set; }
        public Light Sun; public Transform[] Gates = new Transform[0], Mouths = new Transform[0], Lifts = new Transform[0], Lions = new Transform[0], Levers = new Transform[0], Spikes = new Transform[0]; public Light[] Torches = new Light[0]; public Transform Gong, Well; public Transform[] Captives = new Transform[0]; public Light WellGlow; public DarkBubble Home;
        public int Wave { get; private set; } public bool Resting { get; private set; } = true; public float Favour { get; private set; } = 25f; public int Gifts { get; private set; } public int Drinks { get; private set; } public int Blasts { get; private set; } public Show Now => Wave > 0 ? Shows[(Wave - 1) % Last] : null; public List<EnemyBrain> Alive => _alive; public int Left => _alive.Count + _left;
        readonly List<EnemyBrain> _alive = new List<EnemyBrain>(); int _left; bool _go, _fell, _drunk; float _hunt, _cheer = 0.15f, _want = 0.15f, _ola = -1f, _lionAt = -99f, _lastKill, _shake; Vector3[] _shut, _down; float[] _open, _sink; readonly List<FlameJet> _jets = new List<FlameJet>(); static readonly int CrowdId = Shader.PropertyToID("_NGCrowd");
        public static int Best { get { var k = LootChest.Taken.FirstOrDefault(t => t.StartsWith(B)); return k != null && int.TryParse(k.Substring(B.Length), out var n) ? n : 0; } private set { LootChest.Taken.RemoveWhere(t => t.StartsWith(B)); LootChest.Taken.Add(B + value); } }
        public static bool Free => LootChest.Taken.Contains(Won);
        public string Objective => Resting ? Wave == 0 ? "Strike the gong to begin the games" : Wave >= Last ? "You are free. Strike the gong and the games begin again" : $"Show {Wave} of {Last} is over. Drink, trade, then strike the gong" : $"{Wave}/{Last}  {Now.Name}   left {Left}   best {Best}";
        /// <summary>Where the games may begin: the first show, or the one after a champion that has fallen.</summary>
        public static IEnumerable<int> Starts => new[] { 1, 6, 11, 16 }.Where(n => n == 1 || Best >= n - 1);

        void Awake()
        {
            Current = this; _shut = Gates.Select(g => g.localPosition).ToArray(); _open = new float[Gates.Length]; _down = Lifts.Select(g => g.localPosition).ToArray(); _sink = new float[Lifts.Length]; Weather.Force = Weather.Kind.Sand; Weather.Gust = 0.5f; Light(0f);
            foreach (var l in Lions) { var j = l.gameObject.AddComponent<FlameJet>(); j.Manual = true; j.Length = 8.5f; j.Burst = 2.2f; j.Period = 4f; j.Phase = 0f; j.Damage = 60f; _jets.Add(j); }
            Curio C(Transform t, float reach, System.Func<string> ask, System.Action act) { var c = t.gameObject.AddComponent<Curio>(); c.Key = t.name; c.Reach = reach; c.Ask = ask; c.Do = act; return c; }
            if (Gong != null) C(Gong, 2.9f, () => Resting ? "strike the gong: " + (Wave >= Last ? "begin again" : Shows[Wave].Name) : "", () => { Next(); });
            if (Well != null) C(Well, 3.9f, () => Resting || !_drunk ? "drink from the well of Asclepius" : "", Drink); foreach (var l in Levers) { var it = l; C(it, 2.2f, () => Time.time - _lionAt > 22f ? "pull the lever: the lions breathe fire" : "", () => Roar(it)); }
            if (Home != null) Home.Open = () => Resting; foreach (var t in Captives) { var it = t; C(it, 2.4f, () => Resting ? "give the prisoners bread (20 ashes)" : "", () => Feed(it)); }
        }
        void OnEnable() => EnemyBrain.Killed += Fell; void OnDisable() => EnemyBrain.Killed -= Fell;
        void OnDestroy() { if (Current == this) Current = null; Weather.Force = null; Shader.SetGlobalVector(CrowdId, Vector4.zero); }
        void Start() { Hud.Banner("The Colosseum"); Hud.Toast(Free ? "They know your name here. Fifty thousand of them." : "Fifty thousand people hold their breath. Then they see you."); Cheer(0.8f, "crowd_roar", 0.5f); StartCoroutine(Loop()); }

        // ---------------------------------------------------------------- what the hero can do
        /// <summary>The gong: the next show, or show n.</summary>
        public void Next(int n = 0) { if (!Resting || _go) return; if (n > 0) Wave = n - 1; else if (Wave >= Last) Wave = 0; _go = true; if (Gong != null) { Sfx.Play("gong", Gong.position, 1f); _shake = 1f; Fx.Ring(Gong.position, 6f, new Color(1f, 0.8f, 0.4f, 0.6f)); Strike.Shock(Gong.position, 6f, new Color(1f, 0.75f, 0.35f)); } }
        void Drink()
        {
            var pc = PlayerController.Instance; if (!Resting) _drunk = true; Drinks++; float miss = pc.Actor.Health.Max - pc.Actor.Health.Health; if (miss > 1f) FloatingText.Heal(pc.transform.position + Vector3.up * 2f, miss); pc.Actor.Health.Heal(99999f); pc.Potions.Refill(pc.Potions.Max); Sfx.Play("potion", Well.position, 1f, 0.75f); Fx.Ring(Well.position, 4.5f, new Color(0.2f, 0.95f, 0.85f, 0.7f)); Juice.Rise(pc.transform.position, new Color(0.35f, 1f, 0.85f), 34, 0.9f, 2.2f); FlashLight.At(Well.position + Vector3.up * 2f, new Color(0.3f, 1f, 0.85f), 40f, 11f, 0.8f); Hud.Toast(Resting ? "Healed, and every flask is full." : "Healed, and every flask is full. The water runs dry until this show is over.");
        }
        void Roar(Transform lever) { _lionAt = Time.time; Blasts++; Sfx.Play("chain", lever.position, 0.8f); foreach (var j in _jets) j.Blow(); Hud.Toast("The bronze lions open their mouths. Stand aside."); Cheer(0.75f, "crowd_roar", 0.35f); StartCoroutine(Turn(lever)); }
        IEnumerator Turn(Transform l) { var part = l.childCount > 0 ? l.GetChild(0) : l; var q = part.localRotation; for (float t = 0; t < 0.9f; t += Time.deltaTime) { part.localRotation = q * Quaternion.Euler(0, 0, Mathf.Sin(t * 40f) * 1.6f * (1 - t)); yield return null; } part.localRotation = q; }

        // ---------------------------------------------------------------- the crowd
        void Cheer(float k, string sound = "", float loud = 0.5f) { _cheer = Mathf.Max(_cheer, k); if (sound != "" && PlayerController.Instance != null) Sfx.Play(sound, PlayerController.Instance.transform.position, loud); }
        void Love(float k) { Favour = Mathf.Clamp(Favour + k, 0f, 100f); if (Favour >= 100f && !Resting) { Favour = 35f; Gift(); } }
        void Gift()
        {
            Gifts++; var pc = PlayerController.Instance; Cheer(1f, "crowd_roar", 0.9f); Sfx.Play("crowd_clap", pc.transform.position, 0.6f); _ola = 0f; var at = pc.transform.position + pc.transform.forward * 1.6f; Juice.Coins(at + Vector3.up * 5f, 40); int money = 30 + 6 * Wave; pc.Bag.Ashes += money; pc.Bag.Touch();
            string what; switch (Gifts % 4) { case 0: pc.Potions.Refill(2); what = "two flasks of wine"; break; case 1: pc.Power?.Boost("crit", 0.2f, 25f, "Darling of the crowd", "rm_gemBlue"); what = "roses, and +20% crit for 25 seconds"; break; case 2: pc.Actor.Health.Heal(pc.Actor.Health.Max * 0.4f); what = "bread, and some of your health"; break; default: pc.Power?.Boost("speed", 0.18f, 25f, "Darling of the crowd", "rm_axe2"); what = "ribbons, and 18% more speed for 25 seconds"; break; } Hud.Banner("The crowd loves you"); Hud.Toast($"They throw {money} ashes, {what}.");
        }
        void Fell(EnemyBrain e) { if (!_alive.Contains(e)) return; bool fast = Time.time - _lastKill < 2.2f; _lastKill = Time.time; bool boss = e.Def.Role == EnemyRole.Boss; Love(boss ? 40f : (fast ? 5f : 3f) + (e.Def.Role == EnemyRole.Brute ? 4f : 0f)); _cheer = Mathf.Min(1f, _cheer + (boss ? 1f : fast ? 0.14f : 0.07f)); if (boss) Sfx.Play("crowd_roar", e.transform.position, 1f); else if (_cheer > 0.7f && Random.value < 0.25f) Sfx.Play("crowd_roar", e.transform.position, 0.35f); }

        // ---------------------------------------------------------------- the games
        IEnumerator Loop()
        {
            var pc = PlayerController.Instance; while (pc == null) { yield return null; pc = PlayerController.Instance; } float hp = pc.Actor.Health.Health; StartCoroutine(Watch());
            while (true)
            {
                Resting = true; _want = 0.12f; while (!_go) yield return null; _go = false; Resting = false; _drunk = false; Wave++; var s = Now; Favour = Mathf.Max(20f, Favour * 0.6f); Hud.Banner($"{Roman(Wave)}. {s.Name}"); Hud.Toast(s.Line); Cheer(0.9f, "crowd_roar", 0.6f); Sfx.Play("horn", pc.transform.position, 0.6f); _want = 0.3f; yield return new WaitForSeconds(1.1f);
                int depth = Mathf.Max(1, pc.Progress.Level / 4 + Mathf.RoundToInt((Wave - 1) * 0.55f)); var foes = new List<(string id, bool elite)>(); foreach (var part in s.Foes.Split(' ')) { var q = part.Split('*'); string id = EnemyDef.Defaults.ContainsKey(q[0]) ? q[0] : "husk"; for (int i = 0; i < int.Parse(q[1]); i++) foes.Add((id, false)); } foes = foes.OrderBy(_ => Random.value).ToList(); for (int i = 0; i < s.Champions && i < foes.Count; i++) foes[i * foes.Count / Mathf.Max(1, s.Champions)] = (foes[i * foes.Count / Mathf.Max(1, s.Champions)].id, true); _left = foes.Count + (s.Boss != "" ? 1 : 0);
                for (int i = 0; i < Gates.Length; i++) _open[i] = 1f; Sfx.Play("chain", pc.transform.position, 0.8f); Juice.Punch(0.4f); yield return new WaitForSeconds(0.9f); if (Wave >= 6) foreach (var x in Spikes) x.gameObject.SetActive(true);
                if (s.Boss != "") { int d = Enumerable.Range(1, 20).FirstOrDefault(n => Bestiary.BossAt(n).Model == s.Boss); CryptRoom.NextBoss(Mathf.Max(1, d)); EnemyDef.Defaults[CryptRoom.BossId].Name = s.Called; CryptRoom.BossName = s.Called; Hud.Boss = Spawn(CryptRoom.BossId, Mouths[Random.Range(0, Mouths.Length)].position, false, depth); _left--; yield return new WaitForSeconds(1.2f); }
                int at = 0, most = Mathf.Min(24, 11 + Wave), lift = 0; while (at < foes.Count && !_fell)
                {
                    while (_alive.Count >= most && !_fell) yield return null; if (_fell) break; bool up = s.Lifts && at % 12 >= 6 && Lifts.Length > 0; int n = Mathf.Min(up ? 5 : 3, foes.Count - at);
                    if (up) { int k = lift++ % Lifts.Length; var p = Lifts[k].position; _sink[k] = 1f; Sfx.Play("chain", p, 0.7f); Telegraph(p); yield return new WaitForSeconds(1.5f); var pack = new List<EnemyBrain>(); for (int i = 0; i < n; i++, at++) { pack.Add(Spawn(foes[at].id, p.WithY(0.05f) + Quaternion.Euler(0, i * 72f, 0) * Vector3.forward * 0.9f, foes[at].elite, depth)); _left--; } _sink[k] = 0f; Juice.Punch(0.5f); Particles.Puff(p, 2.4f); Sfx.Play("wood_hit", p, 0.8f, 0.7f); yield return new WaitForSeconds(0.8f); }
                    else { var m = Mouths[Random.Range(0, Mouths.Length)]; for (int i = 0; i < n; i++, at++) { Spawn(foes[at].id, m.position + m.right * ((i - 1) * 0.6f), foes[at].elite, depth); _left--; yield return new WaitForSeconds(0.12f); } yield return new WaitForSeconds(0.55f); }
                }
                while (_alive.Count > 0 && !_fell) yield return null; for (int i = 0; i < Gates.Length; i++) _open[i] = 0f; foreach (var x in Spikes) x.gameObject.SetActive(false);
                if (_fell) { Cheer(0.5f, "crowd_ooh", 0.9f); foreach (var e in _alive.ToArray()) if (e != null) Destroy(e.gameObject); _alive.Clear(); _left = 0; Hud.Boss = null; while (!pc.Actor.Alive) yield return null; int was = Wave; Wave = (was - 1) / 5 * 5; _fell = false; Favour = 25f; Hud.Banner($"You fell in show {was}"); Hud.Toast($"Thumbs up. The games go on from show {Wave + 1}."); continue; }
                Hud.Boss = null; yield return End(pc, s.Boss != "");
            }
        }
        IEnumerator End(PlayerController pc, bool boss)
        {
            Cheer(1f, "crowd_roar", 1f); Sfx.Play("crowd_clap", pc.transform.position, 0.7f); _ola = 0f; QuestBook.Event(ObjectiveKind.Reach, "colosseum"); if (Wave > Best) { Best = Wave; Hud.Feed($"New best: show {Wave} of {Last}", new Color(1f, 0.85f, 0.4f)); }
            int pay = Mathf.RoundToInt((60 + Wave * 34 + (boss ? 300 : 0)) * (1f + Favour / 100f)); pc.Bag.Ashes += pay; pc.Bag.Touch(); Hud.Feed($"+{pay} ashes ({Favour:0}% love of the crowd)", new Color(1f, 0.8f, 0.45f)); pc.Progress.AddXp(30 + 12 * Wave);
            var mid = Vector3.zero; for (int i = 0; i < (boss ? 4 : 1 + Wave / 8); i++) LootDrop.Spawn(mid + Quaternion.Euler(0, i * 90f, 0) * Vector3.forward * 1.4f, boss, true, Vector3.up * 2f);
            if (Wave % 5 == 0) { var best = ItemDb.Items.Values.Where(d => d.Gear && d.rarity >= (Wave >= 15 ? 4 : 3) && !d.grow && d.world == "" && d.value > 0 && d.lvl <= pc.Progress.Level + 3).ToList(); if (best.Count > 0) { var s = new ItemStack(best[Random.Range(0, best.Count)]) { Tier = Mathf.Min(4, Wave / 5) }; LootTable.Roll(s, Actor.Rng, pc.Progress.Level); LootDrop.Drop(s, mid, Vector3.up * 2f); } }
            if (Wave % 5 == 0) SetHoard.Drop(Wave >= 20 ? 5 : Wave >= 15 ? 4 : 3, mid);
            if (Wave == Last) { bool first = LootChest.Taken.Add(Won); Hud.Banner("You are free"); Hud.Toast(first ? "Caesar stands up. Nobody has seen that before. +5000 ashes, and a wooden sword that means: never again, unless you want to." : "Caesar stands up again. It is getting to be a habit."); if (first) { pc.Bag.Ashes += 5000; pc.Progress.AddXp(4000); } Juice.Quest(true); for (int i = 0; i < 3; i++) { Juice.Coins(pc.transform.position + Vector3.up * 5f, 60); yield return new WaitForSeconds(0.7f); _ola = 0f; Cheer(1f, "crowd_roar", 0.8f); } } else Hud.Banner($"Show {Roman(Wave)} is over");
        }
        /// <summary>The people do not like it when the hero is hit, and they get bored.</summary>
        IEnumerator Watch() { var pc = PlayerController.Instance; float hp = pc.Actor.Health.Health; while (true) { yield return new WaitForSeconds(0.25f); if (pc == null) yield break; float now = pc.Actor.Health.Health; if (!Resting) { if (now < hp - 1f) { Love(-2.5f); if ((hp - now) / pc.Actor.Health.Max > 0.18f) Cheer(0.4f, "crowd_ooh", 0.45f); } if (Time.time - _lastKill > 6f) Love(-0.35f); } hp = now; } }
        void Telegraph(Vector3 at) { Particles.Puff(at, 1.6f); }
        EnemyBrain Spawn(string id, Vector3 at, bool elite, int depth) { if (NavMesh.SamplePosition(at, out var h, 4f, NavMesh.AllAreas)) at = h.position; var e = Spawner.SpawnEnemy(id, at, elite ? Elites.Roll(Actor.Rng, Wave > 11 ? 2 : 1) : new EliteAffix[0], null, depth); _alive.Add(e); return e; }
        public static string Roman(int n) { string o = ""; foreach (var (v, s) in new[] { (10, "X"), (9, "IX"), (5, "V"), (4, "IV"), (1, "I") }) while (n >= v) { o += s; n -= v; } return o; }

        // ---------------------------------------------------------------- the house
        /// <summary>It is always night here: a cold moon from the side, warm fire everywhere else. Every fire breathes on its own.</summary>
        void Light(float late)
        {
            if (Sun != null) { Sun.color = new Color(0.68f, 0.74f, 1f); Sun.intensity = 1.7f; Sun.transform.rotation = Quaternion.Euler(47f, 152f, 0); } RenderSettings.ambientSkyColor = new Color(0.21f, 0.25f, 0.44f); RenderSettings.ambientEquatorColor = new Color(0.25f, 0.185f, 0.20f); RenderSettings.ambientGroundColor = new Color(0.20f, 0.13f, 0.10f); RenderSettings.fogColor = Color.Lerp(new Color(0.105f, 0.085f, 0.125f), new Color(0.24f, 0.155f, 0.12f), Weather.Gust * 0.6f); if (_fires == null) _fires = Torches.Select(t => t.intensity).ToArray();
            for (int i = 0; i < Torches.Length; i++) if (Torches[i] != null) Torches[i].intensity = _fires[i] * (0.90f + 0.07f * Mathf.Sin(Time.time * 8.3f + i * 2.4f) + 0.06f * Mathf.Sin(Time.time * 13.7f + i * 5.1f) - 0.10f * Weather.Gust * Mathf.PerlinNoise(Time.time * 3f, i)) * (1f + 0.25f * _cheer);
        }
        float[] _fires; float _arrive = 6.5f, _gustAt = 14f; int _bread;
        /// <summary>The desert breathes: calm, and now and then half a minute of flying sand.</summary>
        void Wind() { if (Time.timeSinceLevelLoad > _gustAt) { _gustAt = Time.timeSinceLevelLoad + Random.Range(38f, 70f); _storm = Random.Range(9f, 17f); Sfx.Play("amb_wind", Vector3.zero, 0.5f); } _storm -= Time.deltaTime; Weather.Gust = Mathf.MoveTowards(Weather.Gust, _storm > 0f ? 1f : 0.16f, Time.deltaTime * 0.28f); } float _storm;
        /// <summary>Bread for the condemned. It costs a little, the crowd sees it, and they tell what they know.</summary>
        static readonly string[] Thanks = { "\"I stole one sheep. It was not even a good sheep.\"", "\"The lions are fed at noon. After noon they are only bored.\"", "\"You strike the gong yourself? Nobody ever asked us when.\"", "\"My daughter sits up there on the right. If you win, she will not have to watch the other part.\"", "\"Stand near the wall when the bronze mouths glow. No, the other wall.\"" };
        void Feed(Transform t) { var pc = PlayerController.Instance; if (pc.Bag.Ashes < 20) { Hud.Toast("Bread costs 20 ashes. You do not have them."); return; } pc.Bag.Ashes -= 20; pc.Bag.Touch(); Sfx.Play("coin_water", t.position, 0.4f); Favour = Mathf.Clamp(Favour + 8f, 0, 95f); Cheer(0.45f, "crowd_clap", 0.4f); Hud.Toast(Thanks[_bread++ % Thanks.Length]); }
        public float Hour => 4f; public int Breads => _bread;
        void Update()
        {
            float dt = Time.deltaTime; _alive.RemoveAll(e => e == null || e.State == AiState.Dead); var pc = PlayerController.Instance; if (pc != null && !Resting && !pc.Actor.Alive) _fell = true; if (pc != null && Time.time > _hunt) { _hunt = Time.time + 1.2f; foreach (var e in _alive) e.Hear(pc.Actor); }
            Light(0f); Wind();
            _cheer = Mathf.MoveTowards(_cheer, Resting ? _want : _want + Favour * 0.004f, dt * 0.16f); if (_ola >= 0f) { _ola += dt * 0.34f; if (_ola > 2.2f) _ola = -1f; } Shader.SetGlobalVector(CrowdId, new Vector4(_cheer, Mathf.Repeat(_ola, 1f), _ola < 0f ? 0f : Mathf.Clamp01(Mathf.Min(_ola * 6f, (2.2f - _ola) * 4f)), 4f));
            for (int i = 0; i < Gates.Length; i++) { var p = Gates[i].localPosition; float y = _shut[i].y + _open[i] * 2.75f; p.y = Mathf.MoveTowards(p.y, y, dt * (y > p.y ? 2.6f : 5f)); Gates[i].localPosition = p; } for (int i = 0; i < Lifts.Length; i++) { var p = Lifts[i].localPosition; float y = _down[i].y - _sink[i] * 2.4f; p.y = Mathf.MoveTowards(p.y, y, dt * (y < p.y ? 2.2f : 5.5f)); Lifts[i].localPosition = p; }
            if (_shake > 0f && Gong != null) { _shake = Mathf.Max(0f, _shake - dt * 0.35f); var part = Gong.childCount > 0 ? Gong.GetChild(0) : null; if (part != null) part.localRotation = Quaternion.Euler(0, Mathf.Sin(Time.time * 60f) * 0.5f * _shake, 0) * _gong; } if (WellGlow != null) WellGlow.intensity = Resting || !_drunk ? 9f + 2f * Mathf.Sin(Time.time * 1.7f) : 0.8f;
            var o = Outland.Current; if (o != null) { bool far = Resting && Npc.Talking == null; if (_arrive > 0f) { _arrive -= dt; if (!Resting) _arrive = 0f; } o.Plain = _arrive > 0f ? new Outland.View { Pitch = 13f, Dist = 1.75f, Fov = 54f } : new Outland.View { Pitch = far ? 21f : 40f, Dist = far ? 1.42f : 1.2f, Fov = far ? 46f : 37f }; }
        }
        Quaternion _gong = Quaternion.identity; public void Rest(Quaternion q) => _gong = q;

        void OnGUI()
        {
            var pc = PlayerController.Instance; if (Resting || pc == null || Hud.PanelOpen || PauseMenu.Open || Title.Open || Event.current.type != EventType.Repaint) return; var m = Kit.Begin(0f, new Rect(0, 0, 1600, 900)); var r = new Rect(620, 60, 360, 12); Kit.Fill(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), new Color(0.05f, 0.03f, 0.02f, 0.75f)); float k = Favour / 100f; Kit.Fill(new Rect(r.x, r.y, r.width * k, r.height), Color.Lerp(new Color(0.55f, 0.12f, 0.10f), new Color(1f, 0.78f, 0.28f), k)); for (int i = 1; i < 4; i++) Kit.Fill(new Rect(r.x + r.width * i / 4f, r.y, 1, r.height), new Color(0, 0, 0, 0.5f)); UiText.Label(new Rect(r.x, r.y + 14, r.width, 22), k > 0.75f ? "The crowd is on its feet" : k > 0.4f ? "The crowd is with you" : "Win the crowd: be quick, do not get hit", Kit.Mid); Kit.End(m);
        }
        /// <summary>Tests: everybody on the sand falls.</summary>
        public void Sweep() { foreach (var e in _alive.ToArray()) if (e != null && e.Actor.Alive) e.Actor.TakeHit(new HitSpec { BaseDamage = 1e7f }, null, e.transform.position); }
    }
}
