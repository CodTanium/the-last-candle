using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TypeO.Core;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.SceneManagement;

namespace TypeO
{
    /// <summary>
    /// Everything a fight needs is ready before the fight. Without this a big fight stopped for 50 to 140 ms again and again (measured by FightRun.cs), because the first monster, spell or sound of a kind was read from the disk at that moment.
    /// 1. Disk: when a map opens, the monsters that live there, their weapons, all effects and all short sounds are read, one after the other, and kept. 2. Code: our functions are compiled at the start, on a thread of their own.
    /// 3. Graphics card: the list of pipeline states (StreamingAssets/ready.graphicsstate, written by a development build started with "-trace") is made ready during the title. How: docs/SPEED.md.
    /// </summary>
    public sealed class Ready : MonoBehaviour
    {
        /// <summary>False: the old way, for a test before / after.</summary>
        public static bool On = true; public static bool Busy { get; private set; } public static int Count { get; private set; } public static float Seconds { get; private set; } public static int States { get; private set; }
        static Ready _i; readonly Dictionary<string, Object> _place = new Dictionary<string, Object>(); readonly List<Object> _always = new List<Object>(); GraphicsStateCollection _pso; Unity.Jobs.JobHandle _warm; Coroutine _run; static string _trace;
        static readonly string[] Sounds = "block boss_phase break_wood chain coin_water explode footstep gong hit_heavy hit_light hit_player ice key loot parry potion step_snow stone swing ui wood_hit horn crowd_clap crowd_ooh crowd_roar".Split(' ');
        static string StatesFile => Path.Combine(Application.streamingAssetsPath, "ready.graphicsstate");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (_i != null) return; var g = new GameObject("Ready"); DontDestroyOnLoad(g); _i = g.AddComponent<Ready>(); if (Application.isEditor) return;
            var a = System.Environment.GetCommandLineArgs(); if (System.Array.IndexOf(a, "-notready") >= 0) { On = false; return; } int t = System.Array.IndexOf(a, "-trace"); if (t >= 0 && t + 1 < a.Length) { _trace = a[t + 1]; _i._pso = new GraphicsStateCollection(); if (File.Exists(_trace)) _i._pso.LoadFromFile(_trace); Debug.Log("[ready] trace " + _i._pso.BeginTrace()); Application.quitting += Traced; return; }
            var th = new System.Threading.Thread(Compile) { IsBackground = true, Priority = System.Threading.ThreadPriority.BelowNormal, Name = "Ready" }; th.Start();
            try { if (File.Exists(StatesFile)) { _i._pso = new GraphicsStateCollection(); if (_i._pso.LoadFromFile(StatesFile)) { States = _i._pso.totalGraphicsStateCount; _i._warm = _i._pso.WarmUp(); } } } catch (System.Exception e) { Debug.LogWarning("[ready] graphics states: " + e.Message); }   // only slower without it
        }
        static void Traced() { _i._pso.EndTrace(); Debug.Log($"[ready] trace saved {_i._pso.SaveToFile(_trace)} states {_i._pso.totalGraphicsStateCount} variants {_i._pso.variantCount}"); }

        /// <summary>The first call of a function costs milliseconds while the computer translates it. All of ours are translated here.</summary>
        static void Compile()
        {
            foreach (var asm in new[] { typeof(Ready).Assembly, typeof(ItemDb).Assembly }.Distinct()) foreach (var t in asm.GetTypes())
            {
                if (t.ContainsGenericParameters) continue; foreach (var m in t.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static)) { if (m.IsAbstract || m.ContainsGenericParameters || (m.GetMethodImplementationFlags() & MethodImplAttributes.InternalCall) != 0) continue; try { System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(m.MethodHandle); } catch { } }
            }
        }

        void OnEnable() => SceneManager.sceneLoaded += Opened; void OnDisable() => SceneManager.sceneLoaded -= Opened;
        void Opened(Scene s, LoadSceneMode m) { if (!On || m != LoadSceneMode.Single) return; if (_run != null) StopCoroutine(_run); _run = StartCoroutine(Open(s.name)); }

        IEnumerator Open(string map)
        {
            Busy = true; float t0 = Time.realtimeSinceStartup; yield return null; GameData.Load();
            if (_always.Count == 0)
            {
                _always.AddRange(Resources.LoadAll<Effekseer.EffekseerEffectAsset>("Effekseer")); _always.AddRange(Resources.LoadAll<Material>("Materials")); yield return null; foreach (var e in Sounds) { Sfx.Load(e); yield return null; }
                foreach (var w in ItemDb.Items.Values.Where(d => d.type == "weapon" || d.id.StartsWith("lg_")).Select(CharacterVisual.ModelOf).Append("shield1").Append("shield2").Where(x => !string.IsNullOrEmpty(x)).Distinct().ToArray()) { var q = Resources.LoadAsync<GameObject>("Characters/W_" + w); yield return q; if (q.asset != null) _always.Add(q.asset); }
            }
            var want = new HashSet<string>(); foreach (var id in Living(map)) { if (!EnemyDef.Defaults.TryGetValue(id, out var d)) continue; want.Add(d.ModelId); if (!string.IsNullOrEmpty(d.Fallback)) want.Add(d.Fallback); }
            foreach (var old in _place.Keys.Where(k => !want.Contains(k.Split('+')[0])).ToArray()) _place.Remove(old);
            foreach (var id in want) foreach (var part in new[] { "", "_Weapon", "_Helmet", "_Shoulders" }) { if (_place.ContainsKey(id + "+" + part)) continue; var q = Resources.LoadAsync<GameObject>("Characters/" + id + part); yield return q; _place[id + "+" + part] = q.asset; if (part == "" && q.asset == null) break; }
            Count = _place.Values.Count(x => x != null) + _always.Count; Seconds = Time.realtimeSinceStartup - t0; Busy = false; _run = null;
        }

        /// <summary>Who can come out in this map: the packs that were placed there, and for the halls and the rings everybody of that world with its boss.</summary>
        static IEnumerable<string> Living(string map)
        {
            var l = new HashSet<string>(); foreach (var z in RoomZone.All) foreach (var k in z.Packs.Concat(z.Later).Concat(z.Night)) l.Add(k.Id); foreach (var s in FindObjectsByType<SpawnPoint>(FindObjectsSortMode.None)) l.Add(s.EnemyId);
            bool halls = map.StartsWith("Dungeon"), ring = map is "Arena" or "Colosseum" || HardRun.On; if (halls || ring) { l.Add(CryptRoom.BossId); l.Add("thrall"); bool all = ring && SystemInfo.graphicsMemorySize > 7000; foreach (var h in Bestiary.Homes) if (all || h.Key == Bestiary.Realms[Mathf.Clamp(Realm.Index, 0, Bestiary.Realms.Length - 1)]) foreach (var id in h.Value) l.Add(id); } return l;
        }
    }
}
