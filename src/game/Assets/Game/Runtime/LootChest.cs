using System.Collections.Generic;
using System.Linq;
using TypeO.Core;
using UnityEngine;
using UnityEngine.AI;

namespace TypeO
{
    /// <summary>Chest: bursts open when the hero reaches it, loot flies out in arcs.</summary>
    public sealed class LootChest : MonoBehaviour
    {
        /// <summary>The one legendary thing that lies in this chest and nowhere else.</summary>
        static string Relic(string key) => key switch { "fort_d" => "lg_wyrm", "jungle_c" => "lg_crown", "jungle_f" => "lg_fang", "wreck_f" => "lg_bell", _ => null };
        public string Key = ""; public static readonly System.Collections.Generic.HashSet<string> Taken = new System.Collections.Generic.HashSet<string>();
        void Start() { if (Key != "" && Taken.Contains(Key)) { _open = true; if (Glow != null) Glow.intensity = 0f; } }
        public bool Rich; public Light Glow; public static int Opened; bool _open; float _t;
        void Update()
        {
            var pc = PlayerController.Instance; if (pc == null) return;
            if (_open) { _t += Time.deltaTime; if (Glow != null) Glow.intensity = Mathf.Lerp(12f, 0f, _t / 1.5f); return; }
            if (Glow != null) Glow.intensity = 1.6f + 0.6f * Mathf.Sin(Time.time * 2f); if ((pc.transform.position - transform.position).WithY(0f).magnitude > 1.9f || Mathf.Abs(pc.transform.position.y - transform.position.y) > 2f) return;
            _open = true; Opened++; if (Relic(Key) is { } relic && ItemDb.Get(relic) != null) LootDrop.Drop(new ItemStack(ItemDb.Get(relic), 1), transform.position + transform.forward * 1.6f, transform.position + Vector3.up * 0.8f); if (Key != "") { Taken.Add(Key); QuestBook.CountChests(); } Sfx.Play("key", transform.position, 0.9f, 0.8f); Particles.Puff(transform.position + Vector3.up * 0.5f, 2f); CameraRig.Shake(0.2f); Juice.Chest(transform.position + Vector3.up * 0.7f, Rich); LootDrop.Spawn(transform.position + transform.forward * 1.4f, Rich, true, transform.position + Vector3.up * 0.8f); pc.Potions.Refill(); Hud.Toast(Rich ? "A lord's hoard!" : "Chest opened, potion refilled");
        }
    }
}
