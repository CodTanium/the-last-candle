using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>A measured fight as a player fights it: three packs of 40 that really die, every spell and blow without a pause. Writes down each slow picture and what happened in it. Used by the .exe ("-fighttest FOLDER", SelfTest.cs) and by AgentScripts/FightReal.cs.</summary>
    public sealed class FightRun : MonoBehaviour
    {
        public static string Result = ""; public static bool Done; const int Pack = 40; readonly List<(float ms, string what)> _f = new List<(float, string)>(); string _doing = ""; int _alive, _col; bool _rec; static PlayerController P => PlayerController.Instance;
        public static FightRun Go() { Done = false; Result = ""; var g = new GameObject("FightRun"); return g.AddComponent<FightRun>(); }
        void Update()
        {
            if (!_rec) return; int now = CryptRoom.Current == null ? 0 : Alive(); int gc = System.GC.CollectionCount(0); string w = _doing; if (now < _alive) w += $" +{_alive - now} died"; if (gc != _col) w += " +memory sweep"; _f.Add((Time.unscaledDeltaTime * 1000f, w)); _alive = now; _col = gc; if (_doing != "" && _doing[0] != '(') _doing = "(" + _doing + ")";
        }
        static int Alive() { int n = 0; foreach (var a in Actor.All) if (a != null && a.Alive && a.Team == Team.Enemy) n++; return n; }
        IEnumerator Start()
        {
            Session.NoFiles = true; Pz.Off = true; Hud.Help(false); while (P == null || CryptRoom.Current == null || Time.timeSinceLevelLoad < 3f) yield return null; var room = CryptRoom.Current; room.StopAllCoroutines(); foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None)) Destroy(e.gameObject);
            var c = room.Circle.position; P.Teleport(c); P.Actor.Stats.Add(new StatMod(StatId.Damage, 60f, 1f, "fightrun")); Random.InitState(9); var o = new StringBuilder(); var kinds = ItemDb.Items.Values.Where(d => d.type == "skill").Select(d => d.id).OrderBy(x => x).ToArray(); string[] homes = Bestiary.Homes.Keys.ToArray();
            for (int round = 0; round < 4; round++)
            {   // rounds 1 and 2 are the same fight: what is only slow in the first is made ready for the first time
                var ids = Bestiary.Homes[homes[(round == 0 ? 0 : round - 1) % homes.Length]]; for (int i = 0; i < Pack; i++) { float a = i * 0.6f; Spawner.SpawnEnemy(ids[i % ids.Count], c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (3f + i * 0.12f), null); if (i % 2 == 1) yield return null; }
                yield return new WaitForSeconds(1f); _f.Clear(); _alive = Alive(); _col = System.GC.CollectionCount(0); _rec = true; int start = _alive; float end = Time.time + 11f; int k = 0;
                while (Time.time < end)
                {
                    var pc = P; pc.Actor.Health.InvulnerableTime = 99f; pc.Power.Restore(9999f, 9999f); pc.Cooldowns.Tick(99f); var foe = Actor.All.Where(x => x != null && x.Alive && x.Team == Team.Enemy).OrderBy(x => (x.transform.position - pc.transform.position).sqrMagnitude).Skip(k % 5).FirstOrDefault(); var at = foe != null ? foe.transform.position : c;
                    int q = k++ % (kinds.Length + 4); if (q < kinds.Length) { pc.Bag.Worn["skill1"] = new ItemStack(ItemDb.Get(kinds[q])); _doing = kinds[q]; pc.Power.Cast(0, at); } else if (q == kinds.Length) { _doing = "leap"; pc.TryAbility(pc.Leap, at); } else if (q == kinds.Length + 1) { _doing = "sunder"; pc.TryAbility(pc.Sunder, at); } else if (q == kinds.Length + 2) { _doing = "shout"; pc.TryAbility(pc.Shout, at); } else { _doing = "blow"; pc.TryAbility(pc.Cleave, at); }
                    yield return new WaitForSeconds(0.17f); if ((pc.transform.position - c).magnitude > 9f) pc.Teleport(c);
                }
                _rec = false; var s = _f.Select(x => x.ms).OrderBy(x => x).ToArray(); o.AppendLine($"round {round + 1} ({homes[(round == 0 ? 0 : round - 1) % homes.Length]}): {start} foes, {start - Alive()} died, fps {s.Length / s.Sum() * 1000f:F0}, typical {s[s.Length / 2]:F1} ms, over 25 ms: {s.Count(x => x > 25f)}, over 50 ms: {s.Count(x => x > 50f)}, worst {s[^1]:F0} ms");
                foreach (var (ms, what) in _f.OrderByDescending(x => x.ms).Take(7)) o.AppendLine($"     {ms:F0} ms  {what}"); foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None)) Destroy(e.gameObject); yield return new WaitForSeconds(1.5f);
            }
            Result = o.ToString(); Done = true;
        }
    }
}
