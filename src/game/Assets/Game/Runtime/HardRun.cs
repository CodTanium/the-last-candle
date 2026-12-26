using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>MasimousII's Hard Run: a fresh hero in the sealed crypt, dressed as the rift. Step on the circle: every wave brings more and stronger monsters, a champion every fifth.</summary>
    public static class HardRun
    {
        public static bool On; public static int Wave; public static int Best { get => Session.NoFiles ? _test : PlayerPrefs.GetInt("hardrun", 0); private set { if (Session.NoFiles) { _test = value; return; } PlayerPrefs.SetInt("hardrun", value); PlayerPrefs.Save(); } }
        static int _test; [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { On = false; Wave = 0; }
        public static readonly Vector3 Start = new Vector3(0f, 0f, -7.5f); static readonly (string id, int cost, int from)[] Pool = { ("thrall", 1, 1), ("bone_crawler", 1, 1), ("imp", 1, 2), ("husk", 2, 1), ("archer", 2, 2), ("ghoul", 3, 3), ("ember_wraith", 3, 4), ("flayed_one", 3, 5), ("tome_horror", 4, 5), ("bog_troll", 6, 7), ("cyclops", 7, 9) };

        public static IEnumerator Loop(CryptRoom room)
        {
            Wave = 0; Hud.Banner("Hard Run"); var pc = PlayerController.Instance; var npc = new GameObject("Unit Q-7").AddComponent<Npc>(); npc.transform.position = new Vector3(-6.5f, 0, -8f); npc.Id = "q7"; npc.DisplayName = "Unit Q-7"; npc.Role = "smith"; npc.Merchant = "Unit Q-7"; npc.Service = "smith"; npc.Idle = "Probability of survival: improving. Buy something.";
            while (true)
            {
                Hud.Toast(Wave == 0 ? "Step on the circle to begin" : "Rest, trade, then step on the circle"); yield return new WaitForSeconds(1f); while ((pc.transform.position - room.Circle.position).WithY(0).magnitude > 2.6f) yield return null;
                Wave++; Hud.Banner("Wave " + Wave); float money = 6f + Wave * 3.8f; int cap = 34; var foes = new List<(string, bool)>(); if (Wave % 10 == 0) CryptRoom.NextBoss(Random.Range(1, 21)); if (Wave % 5 == 0) { foes.Add((Wave % 10 == 0 ? CryptRoom.BossId : Wave % 15 == 0 ? "cyclops" : "bog_troll", true)); money *= Wave % 10 == 0 ? 0.35f : 0.6f; }
                while (money > 0.9f && foes.Count < cap) { var can = Pool.Where(p => p.from <= Wave && p.cost <= money + 0.5f).ToArray(); if (can.Length == 0) break; var k = can[Random.Range(0, can.Length)]; foes.Add((Bestiary.Pick(Bestiary.Realms[Random.Range(0, 5)], k.id, Random.Range(0, 9999)), Random.value < 0.03f * Wave)); money -= k.cost; }
                int at = 0; foreach (var (id, elite) in foes) { while (room.AliveCount > 9 + Wave / 2) yield return null; var e = room.Spawn(id, room.Circle.position + Quaternion.Euler(0, at++ * 137f, 0) * Vector3.forward * Random.Range(4f, 7f), elite && id != CryptRoom.BossId); if (id == CryptRoom.BossId) Hud.Boss = e; yield return new WaitForSeconds(0.18f); }
                while (room.AliveCount > 0) yield return null; if (!pc.Actor.Alive) yield break; if (Wave > Best) { Best = Wave; Hud.Feed("New best: wave " + Wave, new Color(1f, 0.85f, 0.4f)); }
                int pay = 40 + Wave * 35; pc.Bag.Ashes += pay; Hud.Feed($"+{pay} ashes for the wave", new Color(1f, 0.8f, 0.45f)); LootDrop.Spawn(room.Circle.position + Vector3.back * 2f, Wave % 5 == 0, true, room.Circle.position + Vector3.up); pc.Actor.Health.Heal(pc.Actor.Health.Max * 0.35f); pc.Potions.Refill(1);
            }
        }
    }
}
