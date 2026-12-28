using System.Collections;
using System.Collections.Generic;
using TypeO.Core;
using UnityEngine;
using UnityEngine.AI;

namespace TypeO
{
    /// <summary>
    /// The crypt: one dungeon room with a full loop. Step onto the floor -> three waves rise from the ritual circle ->
    /// the Abbot -> loot and a portal that leads one level deeper (same room, stronger enemies). R = rise again after death.
    /// </summary>
    public sealed class CryptRoom : MonoBehaviour
    {
        public static CryptRoom Current { get; private set; }
        /// <summary>1 on the first visit, +1 for every cleared crypt (enemy tier stops at 4).</summary>
        public static int Depth = 1;

        public Transform Circle;            // enemies rise around it
        public Transform RewardSpot;        // loot + portal
        public Renderer CircleGlow;
        public float TriggerRadius = 11f, PauseBetweenWaves = 2.5f;

        public int Wave { get; private set; }
        public bool Cleared { get; private set; }
        public int AliveCount => _alive.Count;

        public const string BossId = "crypt_abbot";
        static readonly (string id, int n, bool elite)[][] Waves =
        {
            new[] { ("thrall", 6, false), ("bone_crawler", 3, false) },
            new[] { ("husk", 4, false), ("archer", 2, false), ("ghoul", 2, false) },
            new[] { ("bone_crawler", 6, false), ("imp", 3, false), ("bog_troll", 1, false) },
            new[] { ("ember_wraith", 2, false), ("thrall", 4, false), ("tome_horror", 1, true) },
        };

        readonly List<EnemyBrain> _alive = new List<EnemyBrain>();
        MaterialPropertyBlock _mpb;
        float _glow = 0.35f, _glowTarget = 0.35f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Depth = 1; Current = null; }

        void Awake()
        {
            Current = this; _mpb = new MaterialPropertyBlock();
            GameData.Load();
            // the Abbot, sized for a single room instead of a whole dungeon
            NextBoss(HardRun.On ? Random.Range(1, 21) : Depth);
        }
        public static string BossName = "The Ashen Abbot";
        /// <summary>Who waits at the end: one of twenty, by depth (a hard run picks any).</summary>
        public static void NextBoss(int depth)
        {
            var boss = Bestiary.BossAt(depth); BossName = boss.Name; var a = EnemyDef.Defaults["warden_of_ash"];
            EnemyDef.Defaults[BossId] = new EnemyDef
            {
                Id = BossId, Name = BossName, Role = EnemyRole.Boss, Model = boss.Model, Fallback = "warden_of_ash", Health = 760f, Armor = 40f, Poise = 260f, Mass = a.Mass,
                MoveSpeed = a.MoveSpeed, AttackRange = a.AttackRange, Damage = 20f, Windup = a.Windup, Force = a.Force, SightRange = 40f, Xp = 200f, Height = 3.4f,
            };
        }

        void OnEnable() { EnemyBrain.Killed += OnKilled; }
        void OnDisable() { EnemyBrain.Killed -= OnKilled; if (Current == this) Current = null; }
        float _hunt;
        void OnKilled(EnemyBrain e) => _alive.Remove(e);

        IEnumerator Start()
        {
            while (PlayerController.Instance == null) yield return null;
            if (HardRun.On) { yield return HardRun.Loop(this); yield break; }
            if (DungeonRun.Current == null) Hud.Toast(Depth == 1 ? "The Drowned Crypt" : $"The Drowned Crypt - depth {Depth}");
            while (Flat(PlayerController.Instance.transform.position - Circle.position).magnitude > TriggerRadius) yield return null;
            for (int i = 0; i < Waves.Length; i++)
            {
                Wave = i + 1; Hud.Toast($"Wave {Wave} of {Waves.Length}");
                yield return Rise(Waves[i]);
                while (_alive.Count > 0) yield return null;
                yield return new WaitForSeconds(PauseBetweenWaves);
            }
            Wave = Waves.Length + 1;
            Hud.Banner(BossName); Efk.Arrive(Circle.position); CameraRig.Shake(0.6f); Sfx.Play("boss_phase", Circle.position, 1f, 0.6f);
            _glowTarget = 1.6f; yield return new WaitForSeconds(1.2f);
            Hud.Boss = Spawn(BossId, Circle.position, false);
            _glowTarget = 0.6f;
            while (_alive.Count > 0) yield return null;
            // what the Abbot summoned falls apart with him
            foreach (var b in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                if (b.State != AiState.Dead) { Particles.Puff(b.transform.position, 1.5f); Destroy(b.gameObject); }
            Cleared = true; _glowTarget = 0.08f; Efk.Fall(Circle.position);
            Hud.Toast("The crypt is silent. Take your reward.");
            LootDrop.Spawn(RewardSpot.position, true, true);
            Depth++; Hud.Banner("Floor cleared");
            Portal.Create(RewardSpot.position + new Vector3(3.5f, 0f, -1f), gameObject.scene.name, false, new Color(0.3f, 0.6f, 1f, 0.7f));
        }

        IEnumerator Rise((string id, int n, bool elite)[] groups)
        {
            _glowTarget = 1.4f; Sfx.Play("key", Circle.position, 0.8f, 0.6f);
            yield return new WaitForSeconds(0.7f);
            int total = 0, k = 0; foreach (var g in groups) total += g.n;
            foreach (var g in groups)
                for (int i = 0; i < g.n; i++, k++)
                {
                    float ang = k * 360f / total;
                    Spawn(g.id, Circle.position + Quaternion.Euler(0f, ang, 0f) * Vector3.forward * (3.2f + (k % 2) * 1.4f), g.elite);
                    yield return new WaitForSeconds(0.12f);
                }
            _glowTarget = 0.5f;
        }

        public EnemyBrain Spawn(string id, Vector3 pos, bool elite)
        {
            if (NavMesh.SamplePosition(pos, out var hit, 3f, NavMesh.AllAreas)) pos = hit.position;
            Fx.Ring(pos, 1.3f, new Color(1f, 0.35f, 0.1f, 0.8f)); Particles.Puff(pos, 1.5f);
            var e = Spawner.SpawnEnemy(id == BossId ? id : Realm.Who(id, Wave * 8 + _alive.Count % 3), pos, elite ? new[] { EliteAffix.Brutal } : new EliteAffix[0], null, Depth);
            _alive.Add(e); return e;
        }

        void Update()
        {
            _alive.RemoveAll(e => e == null);
            if (Time.time > _hunt && PlayerController.Instance != null) { _hunt = Time.time + 1.5f; foreach (var e in _alive) e.Hear(PlayerController.Instance.Actor); }   // what the circle calls always comes for the hero
            if (CircleGlow == null) return;
            _glow = Mathf.Lerp(_glow, _glowTarget, 1f - Mathf.Exp(-2.5f * Time.deltaTime));
            float pulse = _glow * (0.85f + 0.15f * Mathf.Sin(Time.time * 2.2f));
            _mpb.SetColor("_BaseColor", new Color(2.6f * pulse, 0.55f * pulse, 0.12f * pulse, 1f)); CircleGlow.SetPropertyBlock(_mpb);
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        /// <summary>Objective line for the HUD.</summary>
        public string Objective => HardRun.On ? $"Hard Run   wave {HardRun.Wave}   best {HardRun.Best}   left {_alive.Count}" : Cleared ? "Take the loot, then the portal" : Wave == 0 ? "Approach the ritual circle"
            : Wave > Waves.Length ? "Slay " + BossName : $"Survive wave {Wave} of {Waves.Length}  ({_alive.Count} left)";
    }
}
