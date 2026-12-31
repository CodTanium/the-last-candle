using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TypeO
{
    /// <summary>
    /// Waypoints and checkpoints, in the way of Path of Exile 2. One waypoint a map (blue rings on the floor): it is woken by walking to it, is kept in the save, and links the maps.
    /// Checkpoints (small gold rings) are woken in the same way and lead only to other checkpoints of the same map, until you leave it.
    /// You travel from the map (M) while you stand on any of them, never with monsters close by. Put here when a map starts: no scene has to be built again.
    /// </summary>
    public sealed class Ways : MonoBehaviour
    {
        public sealed class Stone { public string Name = "", Key = ""; public Vector3 At; public bool Big, Lit; public Transform Body; public LineRenderer[] Rings; public Light Lamp; }
        public static readonly List<Stone> All = new List<Stone>(); static readonly HashSet<string> _woken = new HashSet<string>(); static string _map = ""; static string _landing = ""; float _next;
        static readonly Color Blue = new Color(0.25f, 0.65f, 1f), Gold = new Color(1f, 0.74f, 0.3f);

        public static bool Known(string map) => LootChest.Taken.Contains("way_" + map);
        /// <summary>The stone the hero stands on now.</summary>
        public static Stone On { get { var pc = PlayerController.Instance; if (pc == null) return null; var p = pc.transform.position; return All.FirstOrDefault(s => s.Lit && (s.At - p).WithY(0).sqrMagnitude < 12f && Mathf.Abs(s.At.y - p.y) < 2.5f); } }

        static readonly (string name, float x, float z)[] Town = { ("The bridge to the halls", -9f, 21f), ("The four gates", 22f, 5f), ("The smithy", -14f, -7f) };

        void Start()
        {
            All.Clear(); var map = Guide.Map; if (map != _map) { _map = map; _woken.Clear(); } if (HardRun.On || map == "") return; var start = FindFirstObjectByType<PlayerStart>(); if (start == null) return;
            // beside the place where one arrives, so nobody has to stand on it by accident
            Put(Guide.MapName(map), "way", map == "Dungeon" ? Passage.Refuge : start.transform.position, true);
            if (map == "Village") { foreach (var t in Town) Put(t.name, "cp_" + t.name, new Vector3(t.x, 0f, t.z), false); foreach (var c in Curio.All.Where(c => c.Kind is "bell" or "scope")) Put(c.Kind == "bell" ? "The bell" : "The look-out", "cp_" + c.Kind + c.Key, c.transform.position, false); foreach (var p in FindObjectsByType<Npc>(FindObjectsSortMode.None).Where(p => p.Id is "halvard" or "osric" or "siv" or "milo")) Put(p.Id switch { "halvard" => "The train station", "osric" => "Highcandle, outer ward", "siv" => "Highcandle, garden of the guardians", _ => "Highcandle, the royal court" }, "cp_" + p.Id, p.transform.position + p.transform.forward * 1.6f, false); }
            else foreach (var r in RoomZone.All.OrderByDescending(r => r.Size.x * r.Size.y)) if (r.Title != "") Put(Realm.Room(r.Title), "cp_" + r.Title, r.transform.position, false);
            if (_landing != "") { var to = All.Find(s => s.Key == _landing); _landing = ""; if (to != null) Land(to); }
        }

        void Put(string name, string key, Vector3 at, bool big)
        {
            if (!Guide.Ground(at, out var p)) return; if ((p - at).WithY(0).magnitude > 6f || All.Any(s => (s.At - p).sqrMagnitude < (big || s.Big ? 100f : 256f))) return;   // never two close together
            var s = new Stone { Name = name, Key = key, At = p, Big = big, Lit = _woken.Contains(key) || big && Known(Guide.Map) }; var g = new GameObject((big ? "Waypoint " : "Checkpoint ") + name); g.transform.position = p + Vector3.up * 0.05f; s.Body = g.transform; int n = big ? 3 : 2; s.Rings = new LineRenderer[n]; var m = Weather.SoftMaterial(big ? Blue : Gold);
            for (int i = 0; i < n; i++) { var o = new GameObject("Ring"); o.transform.SetParent(g.transform, false); var l = o.AddComponent<LineRenderer>(); l.useWorldSpace = false; l.loop = true; l.sharedMaterial = m; l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.alignment = LineAlignment.TransformZ; o.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); int c = i == 1 ? (big ? 8 : 4) : 48; l.positionCount = c; float r = (big ? 1.5f : 0.75f) * (1f - i * 0.26f); for (int j = 0; j < c; j++) { float a = j * Mathf.PI * 2f / c; l.SetPosition(j, new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, -0.01f * i)); } l.widthMultiplier = big ? 0.13f : 0.08f; s.Rings[i] = l; }
            if (big) { s.Lamp = g.AddComponent<Light>(); s.Lamp.type = LightType.Point; s.Lamp.color = Blue; s.Lamp.range = 6f; s.Lamp.shadows = LightShadows.None; } All.Add(s);
        }

        void Update()
        {
            var pc = PlayerController.Instance; if (pc == null) return; var p = pc.transform.position; float t = Time.time;
            foreach (var s in All)
            {
                float d = (s.At - p).sqrMagnitude; bool show = d < 2500f; if (s.Body.gameObject.activeSelf != show) s.Body.gameObject.SetActive(show); if (!show) continue;
                float k = s.Lit ? 0.85f + 0.15f * Mathf.Sin(t * 2f) : 0.22f; var c = s.Big ? Blue : Gold; for (int i = 0; i < s.Rings.Length; i++) { var col = new Color(c.r * k, c.g * k, c.b * k, k); s.Rings[i].startColor = s.Rings[i].endColor = col; s.Rings[i].transform.localRotation = Quaternion.Euler(90f, 0f, t * (i % 2 == 0 ? 8f : -14f) * (s.Lit ? 1f : 0.2f)); } if (s.Lamp != null) s.Lamp.intensity = 7f * k;
                if (!s.Lit && d < (s.Big ? 9f : 7f)) Wake(s);
            }
        }

        static void Wake(Stone s) { s.Lit = true; _woken.Add(s.Key); if (s.Big) LootChest.Taken.Add("way_" + Guide.Map); var c = s.Big ? Blue : Gold; Strike.Shock(s.At + Vector3.up * 0.1f, s.Big ? 4f : 2f, new Color(c.r, c.g, c.b, 0.8f), 0.05f, 0.7f); Sfx.Play("key", s.At, s.Big ? 0.7f : 0.35f, s.Big ? 0.9f : 1.4f); Hud.Feed((s.Big ? "Waypoint: " : "Checkpoint: ") + s.Name, c); }

        /// <summary>Why the hero cannot travel now ("" = he can).</summary>
        public static string Stop { get { var why = Danger; return why != "" ? why : On == null ? "Stand on a waypoint or a checkpoint to travel" : ""; } }
        /// <summary>The same without the stone: a fight, a Hard Run.</summary>
        public static string Danger
        {
            get
            {
                var pc = PlayerController.Instance; if (pc == null || !pc.Actor.Alive) return "Not now"; if (HardRun.On) return "There is no way out of a Hard Run"; if (Hud.Boss != null && Hud.Boss.Actor.Alive && (Hud.Boss.transform.position - pc.transform.position).sqrMagnitude < 900f) return "Not in a fight";
                foreach (var r in RoomZone.All) foreach (var e in r.Alive) if (e != null && (e.transform.position - pc.transform.position).sqrMagnitude < 196f) return "Not with monsters close by"; return "";
            }
        }
        /// <summary>To a waypoint of another map.</summary>
        public static bool To(string map)
        {
            if (map == Guide.Map) { var w = All.Find(s => s.Big); return w != null && To(w); } if (!Known(map)) { Hud.Toast("You have not been there yet"); return false; } var why = Stop; if (why == "" && On.Big == false) why = "Only a waypoint leads to another map"; if (why != "") { Hud.Toast(why); return false; }
            Atlas.Hide(); AutoRun.Stop(""); Glow(On.At, Blue); _landing = "way"; Outland.From = ""; Session.Travel(map); return true;
        }
        /// <summary>To a waypoint or checkpoint of this map.</summary>
        public static bool To(Stone s) { if (!s.Lit) { Hud.Toast("You have not been there yet"); return false; } var why = Stop; if (why != "") { Hud.Toast(why); return false; } Atlas.Hide(); AutoRun.Stop(""); Glow(On.At, s.Big ? Blue : Gold); Land(s); return true; }
        static void Land(Stone s) { var pc = PlayerController.Instance; if (pc == null) return; pc.Teleport(s.At); CameraRig.Snap(); Glow(s.At, s.Big ? Blue : Gold); Guide.Refresh(); }
        static void Glow(Vector3 at, Color c) { for (int i = 0; i < 3; i++) Strike.Shock(at + Vector3.up * (0.1f + i * 0.6f), 3f - i * 0.6f, new Color(c.r, c.g, c.b, 0.9f), 0.05f, 0.5f + i * 0.12f); FlashLight.At(at + Vector3.up, c, 30f, 9f, 0.6f); Sfx.Play("boss_phase", at, 0.4f, 1.7f); }
    }
}
