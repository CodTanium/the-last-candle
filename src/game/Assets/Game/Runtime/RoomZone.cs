using System.Collections.Generic;
using System.Linq;
using TypeO.Core;
using UnityEngine;
using UnityEngine.AI;

namespace TypeO
{
    /// <summary>One area of the dungeon: its name, light mood and monsters. Monsters exist only when the hero comes near.</summary>
    public sealed class RoomZone : MonoBehaviour
    {
        [System.Serializable] public struct Pack { public string Id; public int Count; public Vector3 At; public float Spread; public bool Elite; public bool Guardian; }
        public string Title = ""; public Vector2 Size; public List<Pack> Packs = new List<Pack>(), Later = new List<Pack>(), Night = new List<Pack>(); public Color Sky = new Color(0.17f, 0.2f, 0.28f), Fog = new Color(0.012f, 0.016f, 0.024f); public float Moon = 0.9f; public bool HasSeal;
        bool _late, _quiet; /// <summary>Everything that lived here is dead, the second wave too.</summary>
        public bool Quiet => _quiet; public bool Entered { get; private set; } public bool Woken { get; private set; } public EnemyBrain Guardian { get; private set; } public bool SealBroken { get; private set; }
        public readonly List<EnemyBrain> Alive = new List<EnemyBrain>();
        public static readonly List<RoomZone> All = new List<RoomZone>(); void OnEnable() => All.Add(this); void OnDisable() => All.Remove(this);
        public bool Inside(Vector3 p, float grow = 0f) { var d = transform.InverseTransformPoint(p); return Mathf.Abs(d.x) < Size.x / 2 + grow && Mathf.Abs(d.z) < Size.y / 2 + grow; }

        /// <summary>A pack is this many times bigger than its list says; the extra ones are Lesser. Elites and guardians stay alone.</summary>
        public const int Crowd = 3; public static int Heads(Pack k) => k.Elite || k.Guardian ? k.Count : k.Count * Crowd; readonly Queue<System.Action> _coming = new Queue<System.Action>(); public int Coming => _coming.Count;

        void Update()
        {
            var pc = PlayerController.Instance; if (pc == null) return; var p = pc.transform.position; for (int i = 0; i < 2 && _coming.Count > 0; i++) _coming.Dequeue()();   // two a frame: a crowd of forty never stops the picture
            if (!Woken && Inside(p, 11f)) { Woken = true; foreach (var k in _dark && Night.Count > 0 ? Night : Packs) Spawn(k); }
            if (!Entered && Inside(p, -0.5f)) { Entered = true; DungeonRun.Current?.Enter(this); }
            Alive.RemoveAll(e => e == null || e.State == AiState.Dead);
            if (!_late && Entered && Later.Count > 0 && _coming.Count == 0 && Alive.Count <= 5 && Inside(p, 2f)) { _late = true; Hud.Toast("More of them are coming!"); Sfx.Play("boss_phase", p, 0.35f, 1.5f); foreach (var k in Later) Spawn(k, true); }
            if (!_quiet && Entered && Packs.Count > 0 && _coming.Count == 0 && Alive.Count == 0 && (_late || Later.Count == 0)) { _quiet = true; QuestBook.Event(ObjectiveKind.ClearCamp, Title); if (Later.Count > 0) { Hud.Toast(Realm.Room(Title) + " is quiet."); LootDrop.Spawn(p + pc.transform.forward * 1.5f, false, true); } }
            if (HasSeal && Woken && !SealBroken && _coming.Count == 0 && Guardian == null) { SealBroken = true; DungeonRun.Current?.BreakSeal(this); }
            if (Guardian != null && Guardian.State == AiState.Dead) Guardian = null;
        }

        void Spawn(Pack k, bool angry = false)
        {
            bool ambush = !k.Elite && !k.Guardian && Random.value < 0.3f;
            for (int j0 = 0, all = Heads(k); j0 < all; j0++) { int i = j0; _coming.Enqueue(() =>
            {
                bool lesser = i >= k.Count; var at = k.At + (lesser ? Quaternion.Euler(0f, i * 137.5f, 0f) * Vector3.forward * (Mathf.Max(1.6f, k.Spread) * (0.55f + 0.95f * Mathf.Sqrt((i - k.Count + 1f) / (k.Count * (Crowd - 1))))) : k.Count > 1 ? Quaternion.Euler(0f, i * 360f / k.Count + 20f, 0f) * Vector3.forward * k.Spread : Vector3.zero); if (NavMesh.SamplePosition(at, out var h, 3f, NavMesh.AllAreas)) at = h.position;
                var walk = new List<Vector3>(); for (int j = 0; j < 4; j++) { var q = at + Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * Random.Range(1.5f, 4.5f); if (NavMesh.SamplePosition(q, out var w, 1.5f, NavMesh.AllAreas)) walk.Add(w.position); }
                var affix = !lesser && !k.Elite && k.Id != "warden_of_ash" && Random.value < 0.05f + 0.03f * CryptRoom.Depth ? Elites.Roll(Actor.Rng, 1) : k.Elite ? Elites.Roll(Actor.Rng, k.Guardian ? 2 : 1) : new EliteAffix[0]; var e = Spawner.SpawnEnemy(k.Guardian || Fortress.Current != null || Outland.Current != null ? k.Id : Realm.Who(k.Id, Mathf.RoundToInt(transform.position.x * 3f + transform.position.z * 7f) * 64 + Packs.IndexOf(k) * 4 + (k.Count > 3 ? i % 2 : 0) & 0xffffff), at, affix, walk.ToArray(), CryptRoom.Depth); e.Pack = this; e.Buried = ambush; e.Lesser = lesser; if (lesser) e.transform.localScale *= Random.Range(0.84f, 0.95f); Alive.Add(e); if (k.Guardian) Guardian = e;
                if (angry && PlayerController.Instance != null) { if (!lesser) { Fx.Ring(e.transform.position, 1.2f, new Color(1f, 0.35f, 0.1f, 0.8f)); Particles.Puff(e.transform.position, 1.4f); } e.Hear(PlayerController.Instance.Actor); }
            }); }
        }
        bool _dark; /// <summary>Day turned into night or back: a ground the hero left fills again, with the hunters of that hour. A guardian never comes back this way.</summary>
        public void Again(bool night) { _dark = night; var pc = PlayerController.Instance; if (pc != null && Woken && Inside(pc.transform.position, 14f) || Packs.Exists(k => k.Guardian) || Woken && !_quiet && (Alive.Count > 0 || _coming.Count > 0)) return; Woken = Entered = _late = _quiet = false; }
        /// <summary>One monster saw the hero: its neighbours hear it.</summary>
        public void Alarm(Vector3 from, Actor target) { foreach (var e in Alive) if (e != null && (e.transform.position - from).sqrMagnitude < 81f) e.Hear(target); }
    }
}
