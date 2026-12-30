using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TypeO.Core;
using UnityEngine;
using UnityEngine.AI;

namespace TypeO
{
    /// <summary>
    /// The Arena: a ring as large as the floor of a house. Every visit another place (theme) with its own weather and its own monsters. Waves come harder and in bigger packs, every wave with a twist, a champion every third and a boss every fifth.
    /// After each wave Tolla steps in: sells, buys, forges, opens the auction board, and only a word to her calls the next wave. Built by Editor/ArenaBuilder.cs, reached through Corvo on the platform.
    /// </summary>
    public sealed class Arena : MonoBehaviour
    {
        [System.Serializable] public sealed class Look { public string Name = "", Line = "", Realm = "crypt"; public GameObject Root; public Color Sun = Color.white, Sky, Side, Ground, Fog; public float Power = 1.4f, Near = 22f, Far = 70f; public Weather.Kind[] Falls = new Weather.Kind[0]; }
        public static Arena Current { get; private set; } public static int Pick = -1, Sky = -1; public static bool Back; public Light Sun; public Transform Stand; public List<Look> Looks = new List<Look>(); public Look Now { get; private set; } public int Wave { get; private set; } public bool Resting { get; private set; } = true; public string Twist { get; private set; } = ""; public Npc Tolla { get; private set; }
        public const float Half = 12.6f; public List<EnemyBrain> Alive => _alive; readonly List<EnemyBrain> _alive = new List<EnemyBrain>(); int _left; bool _go, _fell; float _hunt; static int _last = -1; public int Left => _alive.Count + _left; const string B = "arena_best_";
        public static int Best { get { var k = LootChest.Taken.FirstOrDefault(t => t.StartsWith(B)); return k != null && int.TryParse(k.Substring(B.Length), out var n) ? n : 0; } private set { LootChest.Taken.RemoveWhere(t => t.StartsWith(B)); LootChest.Taken.Add(B + value); } }
        public string Objective => Resting ? Wave == 0 ? "Talk to Tolla to call the first wave" : $"Wave {Wave} is over. Trade with Tolla, then call the next" : $"Wave {Wave}{(Twist != "" ? ": " + Twist : "")}   left {Left}   best {Best}";

        void Awake()
        {
            Current = this; int n = Pick >= 0 ? Pick % Looks.Count : Random.Range(0, Looks.Count); if (Pick < 0 && n == _last) n = (n + 1) % Looks.Count; _last = n; for (int i = 0; i < Looks.Count; i++) if (Looks[i].Root != null) Looks[i].Root.SetActive(i == n); var l = Now = Looks[n];
            if (Sun != null) { Sun.color = l.Sun; Sun.intensity = l.Power; Sun.transform.rotation = Quaternion.Euler(Random.Range(34f, 58f), Random.Range(70f, 150f), 0); } RenderSettings.ambientSkyColor = l.Sky; RenderSettings.ambientEquatorColor = l.Side; RenderSettings.ambientGroundColor = l.Ground; RenderSettings.fogColor = l.Fog; RenderSettings.fogStartDistance = l.Near; RenderSettings.fogEndDistance = l.Far; if (Camera.main != null) Camera.main.backgroundColor = l.Fog;
            var w = gameObject.AddComponent<Weather>(); w.FadeSeconds = 1f; Weather.Force = l.Falls.Length == 0 ? Weather.Kind.Clear : l.Falls[Sky >= 0 ? Sky % l.Falls.Length : Random.Range(0, l.Falls.Length)];
        }
        void OnDestroy() { if (Current == this) Current = null; Weather.Force = null; }
        void Start()
        {
            Hud.Banner(Now.Name); Hud.Toast(Now.Line); var g = new GameObject("Tolla"); g.SetActive(false); g.transform.SetPositionAndRotation(Stand.position, Stand.rotation); Tolla = g.AddComponent<Npc>(); Tolla.Id = "tolla"; Tolla.DisplayName = "Tolla of the Ring"; Tolla.Look = "villager_f|8A3A2A|1.04|2"; Tolla.Role = "smith"; Tolla.Merchant = "Tolla of the Ring"; Tolla.Service = "smith"; Tolla.Idle = "Still alive? Good. Dead ones never pay."; g.SetActive(true); StartCoroutine(Loop());
        }
        /// <summary>The word to Tolla.</summary>
        public void Next() { if (Resting) _go = true; } public static void Leave() { Back = true; Session.Travel("Village"); }

        static int Cost(EnemyRole r) => r switch { EnemyRole.Swarm => 1, EnemyRole.Brute => 5, _ => 2 };
        static readonly (string name, string line)[] Twists = { ("", ""), ("The swarm", "Small ones, and far too many of them."), ("Heavy steps", "Only the big ones came."), ("The firing line", "They shoot. Do not stand still."), ("Champions", "Every one of them has a name."), ("From all sides", "They come from every corner at once."), ("The guests", "These are not from here.") };
        IEnumerator Loop()
        {
            var pc = PlayerController.Instance; while (pc == null) { yield return null; pc = PlayerController.Instance; }
            while (true)
            {
                Resting = true; while (!_go) yield return null; _go = false; Resting = false; Wave++; int tw = Wave < 3 || Wave % 5 == 0 ? 0 : Random.Range(0, Twists.Length); Twist = Twists[tw].name; Hud.Banner("Wave " + Wave); if (tw > 0) Hud.Toast(Twists[tw].name + ". " + Twists[tw].line); Sfx.Play("boss_phase", pc.transform.position, 0.5f, 1.1f); if (Tolla != null) Tolla.gameObject.SetActive(false);
                int depth = Mathf.Max(1, pc.Progress.Level / 4 + (Wave - 1) / 2); float money = 9f + Wave * 4.5f + Mathf.Pow(Wave, 1.35f); bool boss = Wave % 5 == 0; var foes = new List<(string id, bool elite)>(); if (boss) { money *= 0.45f; var pool = Enumerable.Range(1, 21).ToList(); CryptRoom.NextBoss(pool[Random.Range(0, pool.Count)]); }
                string realm = tw == 6 ? Bestiary.Realms[Random.Range(0, 5)] : Now.Realm; var all = Bestiary.Homes[realm].Where(id => EnemyDef.Defaults.ContainsKey(id)).Select(id => (id, role: EnemyDef.Defaults[id].Role)).Where(q => q.role != EnemyRole.Boss).ToList(); if (tw == 1) all = all.Where(q => q.role == EnemyRole.Swarm).ToList(); if (tw == 2) all = all.Where(q => q.role == EnemyRole.Brute).ToList(); if (tw == 3 && all.Any(q => q.role == EnemyRole.Ranged)) all = all.Where(q => q.role == EnemyRole.Ranged).ToList(); if (all.Count == 0) all = Bestiary.Homes[realm].Select(id => (id, EnemyRole.Swarm)).ToList();
                var few = all.OrderBy(_ => Random.value).Take(5).ToList(); if (Wave % 3 == 0 && !boss) { foes.Add((few[0].id, true)); if (Wave > 8) foes.Add((few[few.Count - 1].id, true)); } float champ = tw == 4 ? 0.45f : 0.012f * Wave; while (money > 0.9f && foes.Count < 46) { var k = few[Random.Range(0, few.Count)]; foes.Add((k.id, Random.value < champ)); money -= Cost(k.role) * (tw == 4 ? 1.6f : 1f); }
                _left = foes.Count + (boss ? 1 : 0); if (boss) { yield return new WaitForSeconds(1f); Hud.Boss = Spawn(CryptRoom.BossId, Vector3.forward * 5f, false, depth); _left--; }
                int at = 0, most = Mathf.Min(26, 12 + Wave); foreach (var (id, elite) in foes) { if (_fell) break; while (_alive.Count >= most && !_fell) yield return null; float a = tw == 5 ? at * 90f + Random.Range(-20f, 20f) : at / 6 * 137f + Random.Range(-24f, 24f); at++; var p = Quaternion.Euler(0, a, 0) * Vector3.forward * Random.Range(7.5f, 11f); if ((p - pc.transform.position).WithY(0).magnitude < 4f) p = -p; Spawn(id, p, elite, depth); _left--; yield return new WaitForSeconds(at % 6 == 0 ? 0.7f : 0.09f); }
                while (_alive.Count > 0 && !_fell) yield return null; if (_fell) { foreach (var e in _alive.ToArray()) if (e != null) Destroy(e.gameObject); _alive.Clear(); Hud.Boss = null; while (!pc.Actor.Alive) yield return null; int was = Wave; Wave = 0; Twist = ""; _fell = false; if (Tolla != null) { Tolla.Idle = "You died. It happens to everybody here, sometimes twice a day. From the first wave, then."; Tolla.gameObject.SetActive(true); } Hud.Banner($"You fell in wave {was}"); continue; }
                Hud.Boss = null; if (Wave > Best) { Best = Wave; Hud.Feed("New best: wave " + Wave, new Color(1f, 0.85f, 0.4f)); } QuestBook.Event(ObjectiveKind.Reach, "arena"); int pay = 40 + Wave * 30 + (boss ? 200 : 0); pc.Bag.Ashes += pay; pc.Bag.Touch(); Hud.Feed($"+{pay} ashes for the wave", new Color(1f, 0.8f, 0.45f)); var mid = Vector3.zero; LootDrop.Spawn(mid + new Vector3(1.2f, 0, 0), boss, true, Vector3.up); if (Wave % 2 == 0) LootDrop.Spawn(mid + new Vector3(-1.2f, 0, 0), false, true, Vector3.up);
                if (Wave % 5 == 0) SetHoard.Drop(Wave >= 30 ? 5 : Wave >= 15 ? 4 : 3, mid);
                if (Wave % 10 == 0) { var best = ItemDb.Items.Values.Where(d => d.Gear && d.rarity == 4 && !d.grow && d.world == "" && d.value > 0 && d.lvl <= pc.Progress.Level + 3).ToList(); if (best.Count > 0) { var s = new ItemStack(best[Random.Range(0, best.Count)]) { Tier = Mathf.Min(3, Wave / 10) }; LootTable.Roll(s, Actor.Rng, pc.Progress.Level); LootDrop.Drop(s, mid + new Vector3(0, 0, 1.4f), Vector3.up); } }
                pc.Actor.Health.Heal(pc.Actor.Health.Max * 0.35f); pc.Potions.Refill(1); Twist = ""; if (Tolla != null) { Tolla.Idle = Lines[Wave % Lines.Length]; Tolla.gameObject.SetActive(true); Fx.Ring(Tolla.transform.position, 1.6f, new Color(1f, 0.8f, 0.4f, 0.6f)); } Hud.Banner("Wave " + Wave + " is over");
            }
        }
        static readonly string[] Lines = { "Still alive? Good. Dead ones never pay.", "You left a tooth over there. Not yours? Even better.", "I sweep, I sell, I count. You do the rest.", "They get bigger. My prices do not. Think about that.", "The ring changes its coat when you leave. I never saw it do that. I only hear it.", "Forty years, and only one ever asked me how I am. Fine, thank you." };
        EnemyBrain Spawn(string id, Vector3 at, bool elite, int depth) { if (NavMesh.SamplePosition(at, out var h, 4f, NavMesh.AllAreas)) at = h.position; Particles.Puff(at, 1.2f); var e = Spawner.SpawnEnemy(id, at, elite ? Elites.Roll(Actor.Rng, Wave > 9 ? 2 : 1) : new EliteAffix[0], null, depth); _alive.Add(e); return e; }
        void Update() { _alive.RemoveAll(e => e == null || e.State == AiState.Dead); var pc = PlayerController.Instance; if (pc != null && !Resting && !pc.Actor.Alive) _fell = true; if (pc != null && Time.time > _hunt) { _hunt = Time.time + 1.2f; foreach (var e in _alive) e.Hear(pc.Actor); } }
        /// <summary>Tests: everything in the ring dies.</summary>
        public void Sweep() { foreach (var e in _alive.ToArray()) if (e != null && e.Actor.Alive) e.Actor.TakeHit(new HitSpec { BaseDamage = 1e7f }, null, e.transform.position); }
    }
}
