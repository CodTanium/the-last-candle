using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TypeO
{
    /// <summary>
    /// The nine lights beside the great candle (the portal of this tale was taken away on 2026-12-30, the class keeps its name for old saves). Each light is one of the nine old things that stand on the maps (Relics, pages with the key "tale_...").
    /// With every one that is read the plate lights one more name and tells where the next one stands.
    /// </summary>
    public sealed class TomorrowGate : MonoBehaviour
    {
        /// <summary>key, name, map, where.</summary>
        public static readonly (string key, string name, string map, string where)[] Tales =
        {
            ("tale_warden", "The First Warden", "Village", "by the road to the old candle"), ("tale_ferry", "The Ferryman", "Village", "near the station"), ("tale_hour", "The Hour That Falls Up", "Fortress", "in the outer ward of Cinderhold"),
            ("tale_twins", "Day and Night", "Fortress", "in the upper ward of Cinderhold"), ("tale_hand", "The Hand", "Jungle", "by the great fig in the Drowned Green"), ("tale_listener", "The Listener", "Jungle", "on the near bank of the river in the Drowned Green"),
            ("tale_bell", "The Bell Without a Tongue", "Submarine", "in the Iron Wreck"), ("tale_queen", "The Queen of the Empty Throne", "Dungeon", "in the Drowned Halls"), ("tale_name", "The Name Cut Out", "Dungeon", "deep in the Drowned Halls")
        };
        public static bool Read(string key) => LootChest.Taken.Contains("read_" + key); public static int Lit => Tales.Count(t => Read(t.key)); public Light[] Lights = new Light[0]; public GameObject[] Flames = new GameObject[0]; public Transform Heart; public Light Glow; int _shown = -1; bool _near; float _told = -99f; Vector3 _size;
        Remnant _plate; void Start() { if (Heart != null) _size = Heart.localScale; var g = new GameObject("Plate"); g.SetActive(false); g.transform.SetParent(transform.parent); g.transform.position = transform.position; _plate = g.AddComponent<Remnant>(); _plate.Quiet = true; _plate.Key = "tomorrow_plate"; _plate.Title = "The Nine Lights"; g.SetActive(true); }
        void Update()
        {
            int n = Lit; if (_plate != null) _plate.Text = Plate; if (n != _shown) { _shown = n; for (int i = 0; i < 9; i++) { bool on = i < Tales.Length && Read(Tales[i].key); if (i < Lights.Length && Lights[i] != null) Lights[i].enabled = on; if (i < Flames.Length && Flames[i] != null) Flames[i].SetActive(on); } } var pc = PlayerController.Instance; if (pc == null) return; float t = Time.time;
            if (Glow != null) Glow.intensity = 2.5f + n * 1.4f + Mathf.Sin(t * 1.7f) * (0.6f + n * 0.15f); if (Heart != null) Heart.localScale = _size * (1f + 0.03f * (n + 1) * Mathf.Sin(t * (0.8f + n * 0.15f)));
            if (n == 9 && !LootChest.Taken.Contains("tomorrow_paid") && (pc.transform.position - transform.position).WithY(0).magnitude < 5f) { LootChest.Taken.Add("tomorrow_paid"); pc.Bag.Ashes += 3000; pc.Bag.Touch(); pc.Progress.AddXp(2500); Hud.Feed("+3000 ashes. Somebody on the other side says thank you.", new Color(1f, 0.85f, 0.45f)); } bool near = (pc.transform.position - transform.position).WithY(0).magnitude < 5f; if (near && !_near && t - _told > 25f) { _told = t; Hud.Banner("The Nine Lights"); Hud.Toast(n < 9 ? $"{n} of nine lights burn. {Hint}" : "Nine lights burn. Behind the glass somebody turns a page."); Sfx.Play("boss_phase", transform.position, 0.3f, 0.6f); QuestBook.Event(TypeO.Core.ObjectiveKind.Reach, "gate_tomorrow"); } _near = near;
        }
        public static string Hint { get { foreach (var q in Tales) if (!Read(q.key)) return $"The next one: {q.name}, {q.where}."; return "All nine are found."; } }
        /// <summary>The plate by the candle.</summary>
        public static string Plate => "THE NINE LIGHTS\nThe candle remembers, when nine lights tell what happened.\n\n" + string.Join("\n", Tales.Select(q => (Read(q.key) ? "lit    " : "dark  ") + q.name + (Read(q.key) ? "" : ", " + q.where)));
    }
}
