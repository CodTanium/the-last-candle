using System.Collections.Generic;
using System.Linq;
using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>The farm of the hero in the running game: the state (Core/Farming.cs) grows on every map, is saved with the hero and speaks through the messages. Lives as long as the game.</summary>
    public sealed class FarmBook : MonoBehaviour
    {
        public static readonly FarmState S = new FarmState(); static FarmBook _i; public static bool Dark => Ambience.Current != null ? Ambience.IsNight : S.Clock % Farming.Month > Farming.Month * 0.62f; public static bool Rain => Year.Here && Ambience.Now is Ambience.Sky.Rain or Ambience.Sky.Storm;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Clean() { S.Reset(); _i = null; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (_i != null) return; var g = new GameObject("Farm book"); DontDestroyOnLoad(g); _i = g.AddComponent<FarmBook>(); g.AddComponent<FarmUi>(); g.AddComponent<Tidings>(); g.AddComponent<FarmAuto>(); g.AddComponent<MarketBook>(); g.AddComponent<HomeBook>(); g.AddComponent<HomeEdit>();
            S.Say = t => { if (PlayerController.Instance != null) Hud.Toast(t); }; S.Luck = () => Random.value; S.Sold = (item, money) => { Tidings.Sold(item, money); foreach (var s in FarmStation.All2) if (s.Kind == "stand") s.Customer(item, money); };
            S.Pay = n => { var b = PlayerController.Instance != null ? PlayerController.Instance.Bag : null; if (b == null || b.Ashes < n) return false; b.Ashes -= n; b.Touch(); return true; }; S.Returned = l => { foreach (var (item, n) in l) Give(item, n, true); };
        }
        void Update() { if (PlayerController.Instance == null || Title.Open) return; S.Tick(Time.deltaTime, Year.Day, Dark, Rain); }

        /// <summary>Farm things go into the farmin bag, then the farmin stash; the rest into the backpack, then the stash. Nothing is lost.</summary>
        public static void Give(string item, int n, bool stash = false)
        {
            var pc = PlayerController.Instance; var d = ItemDb.Get(item); if (pc == null || d == null || n <= 0) return; if (!stash) n = pc.Bag.Add(item, n); else if (d.Farm) n = Backpack.Put(pc.Bag.FarmStash, d, n); var st = pc.Bag.Stash; for (int i = 0; i < st.Length && n > 0; i++) if (st[i] is { } s && s.Def == d && s.Plain && s.Count < d.stack) { int k = Mathf.Min(n, d.stack - s.Count); s.Count += k; n -= k; } for (int i = 0; i < st.Length && n > 0; i++) if (st[i] == null) { int k = Mathf.Min(n, d.stack); st[i] = new ItemStack(d, k); n -= k; } if (n > 0) pc.Bag.Ashes += n * d.value; pc.Bag.Touch();
        }
        public static int Have(string item) => PlayerController.Instance != null ? PlayerController.Instance.Bag.Count(item) : 0;
        public static void Learned(float xp, Vector3 at)
        {
            if (xp <= 0f) return; int up = S.Gain(xp); FloatingText.Say(at + Vector3.up * 1.6f, $"+{xp:0} farmin", new Color(0.7f, 1f, 0.45f), 15); if (up <= 0) return; Juice.Level(PlayerController.Instance.transform.position); Sfx.Play("bell_station", at, 0.6f, 1.3f);
            var news = Farming.Seeds.Where(s => s.Level > S.Level - up && s.Level <= S.Level).Select(s => s.Name + " seed").Concat(Farming.Recipes.Where(r => r.Level > S.Level - up && r.Level <= S.Level).Select(r => ItemDb.Get(r.Out)?.name)).ToArray(); Hud.Toast($"Farmin level {S.Level}! +{up} point" + (up > 1 ? "s" : "") + " (K)" + (news.Length > 0 ? $". New: {string.Join(", ", news.Take(3))}" : ""));
        }
        public static void First(string id, string name) { if (S.First(id)) Hud.Toast($"First {name}: +1 farmin point (K)"); }
        /// <summary>What food, medicine and oil do besides healing: longer with Salt and time, stronger with Enchanted harvest.</summary>
        public static void Taste(HeroPower p, ItemDef d)
        {
            var r = Farming.Recipes.FirstOrDefault(x => x.Out == d.id); float k = S.Strong(r != null && r.Moon); foreach (var (key, amount) in Farming.Boosts(d.boost)) p.Boost(key == "fire" ? "dmg" : key, amount * k, d.dur * S.Lasts, d.name, d.icon); Hud.Toast($"{d.name}: {Farming.Does(d)}"); Juice.Rise(p.transform.position, d.id.StartsWith("oil_") ? new Color(1f, 0.6f, 0.25f) : new Color(1f, 0.85f, 0.45f), 24, 0.8f, 2f);
        }
        /// <summary>Is a farm hand at work next to the hero? Together it goes faster and teaches more.</summary>
        public static Villager Mate(Vector3 at) => Villager.All.Where(v => v.Always == "farmland" && v.There && (v.transform.position - at).sqrMagnitude < 144f).OrderBy(v => (v.transform.position - at).sqrMagnitude).FirstOrDefault();
        /// <summary>One line for the realm window.</summary>
        public static string Word { get { int on = S.Beds.Count(b => b.Seed != ""), ripe = S.Beds.Count(b => b.Ripe), dry = S.Beds.Count(b => b.Seed != "" && !b.Ripe && b.Water < 0.25f); return on == 0 ? "Nothing is planted yet" : $"{on} bed(s) planted" + (ripe > 0 ? $", {ripe} ripe" : "") + (dry > 0 ? $", {dry} dry" : ""); } }
    }

    /// <summary>The hero works with their hands: walks there, takes the tool, plays the clip, a ring fills, the thing happens. A step, a blow or a dodge stops it.</summary>
    public sealed class FarmWork : MonoBehaviour
    {
        static FarmWork _w; public static bool On => _w != null; public static float Part => _w == null ? 0f : Mathf.Clamp01(_w._t / _w._all); public static string Doing => _w == null ? "" : _w._name; public static Vector3 At => _w == null ? Vector3.zero : _w._look; public static int Done; /// <summary>How far the last work was when it was interrupted, 0 = it was finished.</summary>
        public static float Left; public static void Skip(float part) { if (_w != null) _w._t = _w._all * Mathf.Clamp(part, 0f, 0.95f); }
        string _name; Vector3 _look; WorkSpot.Fx _fx; string _sound; float _t, _all, _grace; System.Action _do; ActPlayer _act; GameObject _held; PlayerController _pc; Animator _anim; float _speed = 1f; string _clip;
        public static void Start(string name, Vector3 look, string clip, string tool, WorkSpot.Fx fx, string sound, float seconds, System.Action done, float speed = 1f)
        {
            var pc = PlayerController.Instance; if (pc == null || !pc.Actor.Alive) return; Halt(); Left = 0f; var w = _w = pc.gameObject.AddComponent<FarmWork>(); w._pc = pc; w._name = name; w._look = look; w._fx = fx; w._sound = sound; w._all = Mathf.Max(0.2f, seconds); w._do = done; w._grace = 0.35f; w._clip = clip; w._speed = speed; var d = (look - pc.transform.position).WithY(0); if (d.sqrMagnitude > 0.04f) pc.FaceTo(d.normalized);
            if (pc.Visual == null) return; w._anim = pc.Visual.Animator; w._act = pc.Visual.GetComponent<ActPlayer>(); if (w._act == null) w._act = pc.Visual.gameObject.AddComponent<ActPlayer>(); w._act.Play(clip, speed); pc.Visual.Bare(true); if (tool == "" || w._anim == null || !w._anim.isHuman) return;
            var pf = Resources.Load<GameObject>("Folk/Things/" + tool); if (pf == null) return; w._held = Instantiate(pf); foreach (var r in w._held.GetComponentsInChildren<Renderer>()) r.renderingLayerMask |= 2u; var info = w._held.GetComponent<HeldThing>(); if (info != null && info.Big) { w._held.transform.SetParent(pc.Visual.transform, false); w._held.transform.localPosition = new Vector3(0, 1.05f, 0.42f); } else CharacterVisual.Grip(w._anim, w._anim.GetBoneTransform(HumanBodyBones.RightHand), w._held, info != null ? info.Length : 0.8f);
        }
        public static void Halt() { if (_w != null) { Left = Part; _w.Tidy(); var w = _w; _w = null; Destroy(w); } }
        void Tidy() { if (_act != null) _act.Stop(); if (_held != null) Destroy(_held); if (_pc != null && _pc.Visual != null) _pc.Visual.Bare(false); }
        void OnDestroy() { if (_w == this) { Tidy(); _w = null; } }
        void Update()
        {
            if (_w != this) return; _grace -= Time.deltaTime; if (!_pc.Actor.Alive || _pc.Dodging || _pc.Runner.Busy || _grace < 0f && _pc.PlanarVelocity.magnitude > 0.6f || Npc.Talking != null) { Halt(); return; } _t += Time.deltaTime; if (_act != null && _act.Beat) { var at = Vector3.Lerp(_pc.transform.position, _look, 0.7f).WithY(_pc.transform.position.y + (_fx is WorkSpot.Fx.Dust or WorkSpot.Fx.Water ? 0.2f : 0.9f)); if (_fx != WorkSpot.Fx.None) WorkFx.Burst(at, _fx); if (_sound != "") Sfx.Play(_sound, at, 0.35f, Random.Range(0.9f, 1.2f)); }
            if (_t < _all) return; var f = _do; Done++; Halt(); Left = 0f; f?.Invoke();
        }
    }

}
