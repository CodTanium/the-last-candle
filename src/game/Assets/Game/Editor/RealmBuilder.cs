using System.Collections.Generic;
using System.IO;
using System.Linq;
using TypeO;
using TypeO.Core;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace TypeO.EditorTools
{
    /// <summary>
    /// The auction stage, the carriage trader at the train, the gate of tomorrow, the old statues and things on every map (Relics), the floors to let, and the arena.
    /// The pieces are made by tools/blender/realm.py (Models/Realm).
    /// </summary>
    public static partial class CryptBuilder
    {
        public const string SceneArena = "Assets/Game/Generated/Arena.unity"; static readonly Color Warm = new Color(1f, 0.68f, 0.36f);

        // ------------------------------------------------------------------ the square: gate and auction, before the smaller things take their places
        static void SquareNew() { Tomorrow(); AuctionStage(); foreach (var g in new[] { "Nine lights", "Old ah_stage" }) if (GameObject.Find(g) is { } o) Debug.Log($"[square] {g} {o.transform.position}"); }
        /// <summary>The nearest place to the candle for something wide that looks at it: middle at this angle or as close to it as there is room.</summary>
        static Vector3? Rim(float want, float half, float rad, int turn = 72)
        {
            for (float d = 10.4f; d < 24f; d += 0.4f) for (int i = 0; i < turn; i++) { float a = (want + (i % 2 == 0 ? 1 : -1) * (i + 1) / 2 * 5f) * Mathf.Deg2Rad; var o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var t = new Vector3(-o.z, 0, o.x); bool ok = !new[] { new Vector3(14.1f, 0, -3.5f), new Vector3(2.5f, 0, -15.2f), new Vector3(1.4f, 0, 14.1f), new Vector3(-14.1f, 0, 1.4f) }.Any(m => (m - o * d).magnitude < half + 2.6f); for (int k = -2; k <= 2 && ok; k++) { var p = o * d + t * (half * k / 2f); ok = Free(p.x, p.z, rad); } if (ok) return o * d; }
            Debug.LogWarning("[square] no room at the rim"); return null;
        }
        static float ToMiddle(Vector3 p) => Quaternion.LookRotation(-p.WithY(0).normalized).eulerAngles.y;
        /// <summary>The gate of tomorrow is gone (owner 2026-12-30: one portal too many in the north). Its tale stays: a small plate by the candle counts the nine lights.</summary>
        static void Tomorrow()
        {
            for (float d = 3.6f; d < 9f; d += 0.4f) for (int i = 0; i < 24; i++) { float a = (-45f + (i % 2 == 0 ? 1 : -1) * (i + 1) / 2 * 15f) * Mathf.Deg2Rad; var p = new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d); if (!Free(p.x, p.z, 0.8f)) continue; Take(p.x, p.z, 0.8f); var g = new GameObject("Nine lights"); g.transform.SetParent(_lv.transform); g.transform.SetPositionAndRotation(p, Quaternion.Euler(0, ToMiddle(p), 0)); g.AddComponent<TomorrowGate>(); return; }
            Debug.LogWarning("[square] no room for the nine lights");
        }
        static void AuctionStage()
        {
            if (Rim(200f, 1.9f, 1.3f, 21) is not Vector3 p) return; Take(p.x, p.z, 2.7f); _castling = true; float yaw = 225f; var q = Quaternion.Euler(0, yaw, 0); var g = Old("ah_stage", p, yaw, 1f, 1); if (g == null) { _castling = false; return; } Physics.SyncTransforms();
            float Up(Vector3 at) => Physics.Raycast(at + Vector3.up * 2.2f, Vector3.down, out var h, 3f) ? h.point.y : 0f; var stand = p + q * new Vector3(0.55f, 0, 0.55f); var n = Who("lysander", "Lysander the Auctioneer", "villager_m|7A2A4A|1.05|2", stand.x, stand.z, yaw, "Going once, going twice! Forgive me. I say it in my sleep as well."); n.transform.position = stand.WithY(Up(stand));
            foreach (var s in new[] { -1.9f, 1.9f }) Point(_lv, "Stage lamp", p + q * new Vector3(s, 2.5f, 0.6f), Warm, 6f, 7f, false, 0f); _castling = false;
        }

        // ------------------------------------------------------------------ the station: the trader of the carriage and the man who opens the arena
        static void PlatformPeople()
        {
            var root = new GameObject("Carriage trader"); root.transform.SetParent(_lv.transform); root.transform.position = W3(37.6f, 54.2f); var z = SWho("zelie", "Zelie of the Velvet Carriage", "villager_f|5A2A7A|1.03|2", 36.4f, 53.7f, 190, "Look with your eyes, darling. Hands cost extra.", "", "folk"); z.transform.SetParent(root.transform, true); var tk = Rw("tr_trunk", 37.9f, 54.4f, 180); if (tk != null) tk.transform.SetParent(root.transform, true); var b = root.AddComponent<BoxCollider>(); b.center = Quaternion.Inverse(root.transform.rotation) * (W3(37.9f, 54.4f, 0.6f) - root.transform.position); b.size = new Vector3(1.4f, 1.2f, 1.4f); var l = Point(_lv, "Carriage lamp", W3(37.2f, 53.6f, 2.2f), new Color(0.9f, 0.6f, 1f), 5f, 5f, false, 0f); l.transform.SetParent(root.transform, true); var c = new GameObject("Carriage stop").AddComponent<CarriageStop>(); c.transform.SetParent(_lv.transform); c.Box = root;
            var k = SWho("corvo", "Corvo of the Ring", "Warden|5A1E1E|1.07|2", 29.2f, 46.4f, 185, "One ticket. No return on it. I am joking. There is a door.", "", "guard"); k.gameObject.AddComponent<ArenaKeeper>(); foreach (var s in new[] { -1.5f, 1.5f }) { Thing("crypt_weapon_rack", W3(29.2f + s * 1.1f, 47.4f), 225f, 0.8f); } Point(_lv, "Ring lamp", W3(29.2f, 45.8f, 2.6f), new Color(1f, 0.35f, 0.15f), 7f, 6f, false, 0.4f);
        }

        // ------------------------------------------------------------------ floors to let
        static readonly List<Collider> _let = new List<Collider>();
        static void Lets()
        {
            _let.Clear(); foreach (var h in _homes) { int i = System.Array.IndexOf(HouseNames, h.Title); foreach (int k in new[] { 2, 1 }) { if (k == 1 && Residents.Any(r => r.house == i && r.floor == 1)) continue; var f = h.gameObject.AddComponent<RentFloor>(); f.Home = h; f.Floor = k; f.Key = $"h{i}_{k}"; f.Title = $"{h.Title}, {(k == 2 ? "top floor" : "first floor")}"; f.Rent = 30 + (int)h.Size.y * 4 + (i == 0 ? 25 : 0) + (k == 1 ? 12 : 0); foreach (var c in h.Levels[k + 1].In.GetComponentsInChildren<Collider>(true)) if (c.enabled && !c.isTrigger) { c.enabled = false; _let.Add(c); } } }
        }
        /// <summary>After the walking floor is made: the furniture of these rooms cuts its own holes, so they close when the room is empty.</summary>
        static void LetsBack() { foreach (var c in _let) { if (c == null) continue; c.enabled = true; if (c is BoxCollider b && c.GetComponent<NavMeshObstacle>() == null) { var o = c.gameObject.AddComponent<NavMeshObstacle>(); o.carving = true; o.shape = NavMeshObstacleShape.Box; o.center = b.center; o.size = b.size; } } _let.Clear(); }

        // ------------------------------------------------------------------ old statues and things with a page, on every map
        static readonly (string map, string id, string key, string title, float size, float rad, Vector2 at, float y, string text)[] Old9 =
        {
            ("Village", "st_warden", "tale_warden", "The First Warden", 1f, 1f, new Vector2(20, 24), 0, "He carried the first candle up here when it was as tall as a thumb. For a hundred winters he stood beside it, so that nobody would blow it out.\n\nThe mason asked him what to write. He said: \"Write that I did not light it. It was awake when I came. It was grown, and somebody had watered it.\""),
            ("Village", "st_ferryman", "tale_ferry", "The Ferryman", 1f, 1f, new Vector2(-4, 52.4f), 0, "Before the rails there was a boat. He took the dead down to the valley and brought their names back up.\n\nThere are sixty-one notches on his oar. He cut them forty years before the Ninth Lantern was born.\n\n\"I only row,\" he said. \"The list is older than I am.\""),
            ("Fortress", "af_hourglass", "tale_hour", "The Hour That Falls Up", 1.5f, 0.8f, new Vector2(-12, 46), 0, "The sand rises. Every grain is an evening that has not happened yet.\n\nA guard wrote under it: \"I sat here for one night and watched a single grain. It showed me a gate beside a candle, and somebody who reads this. I waved.\""),
            ("Fortress", "st_twins", "tale_twins", "Day and Night", 1f, 1.1f, new Vector2(12, 86), 3, "Two sisters with one lamp. One carried it while the other slept.\n\nThen people came up the mountain, and wanted light all the time, and Day was too kind to say no.\n\nNight is not angry. She only asks, every evening, a little closer to the door, if she may have it back for an hour."),
            ("Jungle", "st_hand", "tale_hand", "The Hand", 1f, 1.2f, new Vector2(8, 102), 0, "The people of the green city built a hand, and nothing in it. They were asked why.\n\n\"Everything that is grown is harvested,\" they said. \"When the candle has burned down, somebody must hold out a hand for what is left. We will not be here. So we made one that will.\""),
            ("Jungle", "st_listener", "tale_listener", "The Listener", 1f, 1f, new Vector2(-34, 158), 0, "He hears the wick burn, through a whole mountain.\n\nHe also heard somebody count the lights in the valley, every night, for years. Two hundred and twelve. Then the counting stopped, and a voice said, quite close, and rather pleased:\n\n\"Nine more.\""),
            ("Submarine", "af_bell", "tale_bell", "The Bell Without a Tongue", 1.2f, 0.7f, new Vector2(38, 1.5f), 0, "It rang before it was cast. The whole crew heard it, out at sea, and steered for it.\n\nLast line of the log: \"There is no sea where it rings. There is a square, and a candle that has just gone out, and a gate with nine lights. Somebody stands in front of it. We ring to say: we are nearly there.\""),
            ("DungeonA", "st_queen", "tale_queen", "The Queen of the Empty Throne", 1f, 1.1f, Vector2.zero, 0, "She had sixty-one people weighed. They call it cruel. It was only a sum.\n\nA light goes out. A new one must be grown. To grow it takes nine gardeners who are so light that they leave no footprints in the bed.\n\n\"I was not one of them,\" says the stone. \"I was too heavy. I had a crown.\""),
            ("DungeonB", "af_tablet", "tale_name", "The Name Cut Out", 1.3f, 0.8f, Vector2.zero, 0, "The builders of the Gate of Tomorrow. Eight names, and a gap.\n\nThe edges of the gap are sharp. There is no dust in it. A chisel lies beside it and the handle is still warm.\n\nIt is not a name that was cut out. It is one that has not been cut in.\n\nThe gap is exactly as wide as yours."),
            // four more that belong to no light
            ("Village", "af_orrery", "relic_orrery", "The Clock of Other Skies", 1.2f, 0.9f, new Vector2(30, 22), 0, "Quill found it, cleaned it, and has not slept well since. It shows a sun with six worlds.\n\nFour of them have a door here. One is the one you stand on.\n\nThe sixth has no name on it, only a little glass bead for a sea. It moves a hair closer every year. It started to when you came."),
            ("Village", "st_empty", "relic_empty", "The Empty One", 1f, 0.9f, new Vector2(-24, -24), 0, "A stone for a statue, and no statue.\n\nThe village paid for it in advance, in the year of the first frost. The receipt still hangs at the inn: \"One hero, to be delivered. Do not hurry.\"\n\nThere are two worn places on the stone, the size of your boots."),
            ("Jungle", "af_mask", "relic_mask", "The Mask That Breathes", 1.3f, 0.8f, new Vector2(-80, 101), 0, "It is warm, and it fogs in the morning.\n\nThe priests wore it one at a time and each one said the same words in it, in a language nobody spoke. The last priest learned that language, much later, from a traveller.\n\nThe words were: \"Is it my turn already?\""),
            ("Fortress", "af_heart", "relic_heart", "The Heart Under Glass", 1.3f, 0.8f, new Vector2(38, 60), 0, "It beats once for every fire that is lit in Cinderhold, and it has never been wrong.\n\nVharoth lies with his ear to the wall behind it. He says it helps him sleep. He says his mother's sounded the same.")
        };
        static void Relics(string map)
        {
            bool castle = _castling; _castling = true; Physics.SyncTransforms(); var busy = Object.FindObjectsByType<Curio>(FindObjectsSortMode.None).Select(c => c.transform.position).Concat(Object.FindObjectsByType<Remnant>(FindObjectsSortMode.None).Select(c => c.transform.position)).Concat(Object.FindObjectsByType<Npc>(FindObjectsSortMode.None).Select(c => c.transform.position)).Concat(Object.FindObjectsByType<LootChest>(FindObjectsSortMode.None).Select(c => c.transform.position)).Concat(Object.FindObjectsByType<PlayerStart>(FindObjectsSortMode.None).Select(c => c.transform.position)).Concat(Object.FindObjectsByType<WorldGate>(FindObjectsSortMode.None).Select(c => c.transform.position)).Concat(Object.FindObjectsByType<Station>(FindObjectsSortMode.None).Select(c => c.transform.position)).ToList();
            foreach (var r in Old9)
            {
                if (r.map != map) continue; var want = map.StartsWith("Dungeon") ? HallSpot(r.key) : map == "Village" && r.key != "tale_ferry" ? new Vector3(r.at.x, 0, r.at.y) : W3(r.at.x, r.at.y, r.y); float yaw = 225f, far = map == "Village" && r.key != "tale_ferry" ? 40f : 16f; Vector3? got = null; var fw = Quaternion.Euler(0, yaw, 0) * Vector3.forward; var side = Quaternion.Euler(0, yaw, 0) * Vector3.right;
                for (int i = 0; i < far * 100 && got == null; i++) { float a = i * 137.5f * Mathf.Deg2Rad, d = far * Mathf.Sqrt(i / (far * 100f)); var p = want + new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d); if (map == "Village" && r.key != "tale_ferry" && !Free(p.x, p.z, r.rad + 0.5f)) continue; if (busy.Any(b => (b - p).WithY(0).magnitude < r.rad + 2.2f)) continue; if (Clear(p, r.rad, out var foot) && Clear(foot + fw * (r.rad + 1f), 0.55f, out _) && Clear(foot + side * (r.rad + 0.9f), 0.45f, out _) && Clear(foot - side * (r.rad + 0.9f), 0.45f, out _)) got = foot; }
                if (got is not Vector3 at) { Debug.LogWarning($"[relic] no place for {r.key} in {map}"); continue; }
                Old(r.id, at, yaw, r.size, 0); var box = new GameObject("Relic " + r.key); box.transform.SetParent(_lv.transform); box.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); var c = box.AddComponent<BoxCollider>(); c.center = Vector3.up; c.size = new Vector3(r.rad * 1.6f, 2f, r.rad * 1.6f); CPageAt(r.key, r.title, at + fw * (r.rad + 0.35f) + Vector3.up * 0.05f, r.text); Point(_lv, "Relic light", at + fw * 0.9f + Vector3.up * 2.1f, r.key.StartsWith("tale") ? new Color(0.6f, 0.75f, 1f) : Warm, 5f, 5.5f, false, 0f); busy.Add(at); Take(at.x, at.z, r.rad + 0.8f); Physics.SyncTransforms(); Debug.Log($"[relic] {r.key} {at.x:0.0} {at.y:0.0} {at.z:0.0}");
            }
            _castling = castle;
        }
        /// <summary>A flat dry piece of floor with nothing on it.</summary>
        static bool Clear(Vector3 p, float rad, out Vector3 foot)
        {
            foot = p; if (!Physics.Raycast(p + Vector3.up * 1.6f, Vector3.down, out var h, 3f) || h.normal.y < 0.97f) return false; foot = h.point; for (int i = 0; i < 8; i++) { var o = Quaternion.Euler(0, i * 45, 0) * Vector3.forward * rad; if (!Physics.Raycast(foot + o + Vector3.up * 1f, Vector3.down, out var g, 1.5f) || Mathf.Abs(g.point.y - foot.y) > 0.14f) return false; } return !Physics.CheckCapsule(foot + Vector3.up * (rad + 0.2f), foot + Vector3.up * (rad + 1.6f), rad) && !Physics.Raycast(foot + Vector3.up * 0.3f, Vector3.up, 3f);
        }
        static Vector3 HallSpot(string key) { var z = Object.FindObjectsByType<RoomZone>(FindObjectsSortMode.None).Where(r => r.Title != "" && r.Title != "The Last Candle" && r.Title != "The Drowned Crypt").OrderByDescending(r => r.Size.x * r.Size.y).ToList(); return z.Count == 0 ? Vector3.zero : z[Mathf.Min(z.Count - 1, 1)].transform.position.WithY(0); }

        // ------------------------------------------------------------------ the arena: one ring, six coats
        [MenuItem("NewGame/Build the arena")]
        public static void ArenaLevel()
        {
            _castling = true; _dry = false; _rng = new System.Random(606); _taken.Clear(); _vm.Clear(); _old.Clear(); _jglow.Clear(); Directory.CreateDirectory(VArt); var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var level = _lv = new GameObject("Level");
            var sun = new GameObject("Sun").AddComponent<Light>(); sun.transform.SetParent(level.transform); sun.type = LightType.Directional; sun.intensity = 1.6f; sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.9f; sun.transform.rotation = Quaternion.Euler(44f, 95f, 0f); RenderSettings.sun = sun; RenderSettings.skybox = null; RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(0.3f, 0.32f, 0.36f); RenderSettings.ambientEquatorColor = new Color(0.22f, 0.22f, 0.24f); RenderSettings.ambientGroundColor = new Color(0.14f, 0.12f, 0.11f); RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 24f; RenderSettings.fogEndDistance = 70f;
            FBox("Ring floor", 0, 0, -0.5f, 30, 1, 30); foreach (var s in new[] { -1, 1 }) { FBox("Ring wall", s * 12.6f, 0, 2, 1.6f, 5, 26); FBox("Ring wall", 0, s * 12.6f, 2, 26, 5, 1.6f); foreach (var q in new[] { -1, 1 }) FBox("Pillar", s * 6.4f, q * 6.4f, 1.5f, 1.5f, 3, 1.5f); }
            var a = new GameObject("Arena").AddComponent<Arena>(); a.Sun = sun; a.Stand = new GameObject("Stand").transform; a.Stand.SetParent(a.transform); a.Stand.SetPositionAndRotation(W3(-3.2f, 9.6f), Quaternion.Euler(0, 225, 0));
            Color C(float r, float g, float b) => new Color(r, g, b); var K = Weather.Kind.Clear;
            Coat(a, "The Old Court", "Judges sat here once. They have come down to join in.", "crypt", "Floor", "Stone", "Trim", "Rock", C(1f, 0.86f, 0.68f), 1.7f, C(0.30f, 0.32f, 0.40f), C(0.10f, 0.11f, 0.15f), Warm, new[] { "crypt_gargoyle", "crypt_gravestone_cross", "crypt_tomb_knight", "crypt_open_coffin", "crypt_skull_totem", "crypt_iron_maiden", "crypt_candle_altar", "crypt_hanging_cage", "crypt_broken_statue" }, "column_broken", K, Weather.Kind.Rain, Weather.Kind.Rain);
            Coat(a, "The Ember Floor", "The boards are iron, and somebody has lit the oven.", "brass", "Basalt", "Basalt", "Copper", "LAsh", C(1f, 0.55f, 0.30f), 1.5f, C(0.34f, 0.20f, 0.15f), C(0.12f, 0.045f, 0.025f), C(1f, 0.4f, 0.12f), new[] { "brass_boiler", "brass_furnace", "brass_piston_engine", "brass_gear_pile", "brass_clock_man", "brass_great_anvil", "brass_steam_pipe", "brass_spark_coil", "brass_coal_cart" }, "pillar_carved", Weather.Kind.Embers, Weather.Kind.Embers);
            Coat(a, "The Root Ring", "The trees bet on you. They have never lost.", "elder", "Moss", "JBark", "Moss", "Moss", C(0.86f, 1f, 0.70f), 1.8f, C(0.24f, 0.34f, 0.24f), C(0.06f, 0.11f, 0.075f), C(0.45f, 1f, 0.55f), new[] { "elder_giant_mushroom", "elder_owl_totem", "elder_root_arch", "elder_glow_mushrooms", "elder_standing_stone", "elder_man_trap", "elder_spirit_lantern", "elder_stone_faces", "elder_antler_rack" }, "jg_pillar", K, Weather.Kind.Rain);
            Coat(a, "The White Ring", "The ice is thick here. It was not always.", "frost", "Frost", "Ice", "Slate", "Frost", C(0.78f, 0.90f, 1f), 1.5f, C(0.36f, 0.44f, 0.56f), C(0.30f, 0.38f, 0.48f), C(0.5f, 0.8f, 1f), new[] { "frost_ice_spire", "frost_frozen_knight", "frost_mammoth_skull", "frost_snow_idol", "frost_rune_stone", "frost_ice_throne", "frost_war_banner", "frost_brazier", "frost_tusk_arch" }, "column_broken", Weather.Kind.Snow, Weather.Kind.Snow, K);
            Coat(a, "The Torn Sky", "There is no ground under this ground. Do not think about it.", "rift", "Enamel", "Enamel", "Gold", "Void", C(0.76f, 0.66f, 1f), 1.6f, C(0.28f, 0.22f, 0.42f), C(0.035f, 0.02f, 0.075f), C(0.7f, 0.4f, 1f), new[] { "rift_crystal_cluster", "rift_eye_statue", "rift_astronaut_statue", "rift_gate_ring", "rift_star_globe", "rift_obelisk", "rift_pylon", "rift_book_spiral", "rift_broken_console" }, "pillar_carved", K, Weather.Kind.Embers);
            Coat(a, "The Golden Yard", "Sand drinks everything. That is why they used it.", "crypt", "Sandstone", "Sandstone", "Gold", "Sandstone", C(1f, 0.84f, 0.58f), 2.1f, C(0.42f, 0.36f, 0.28f), C(0.42f, 0.30f, 0.18f), C(1f, 0.7f, 0.3f), new[] { "crypt_urn", "crypt_broken_statue", "hall_pots", "crypt_shrine_window", "hall_banner", "brass_throne", "crypt_tomb_knight", "hall_weapons", "village_camel" }, "jg_pillar_broken", K, Weather.Kind.Embers, K);

            Odd("door", "arena_door", W3(9.4f, -10f, 0.05f), "leave the arena", "Village", reach: 2.1f); Point(level, "Door light", W3(9.4f, -10f, 1.6f), new Color(0.5f, 0.8f, 1f), 6f, 5f, false, 0f); foreach (var s in new[] { -1, 1 }) Point(level, "Ring fire", W3(s * 10.4f, 10.4f, 2.6f), Warm, 11f, 12f, false, 0.6f);
            new GameObject("PlayerStart").AddComponent<PlayerStart>().transform.position = W3(0, -8.4f); var o = new GameObject("Outland").AddComponent<Outland>(); o.Kind = "Arena"; o.Title = "-"; o.Sun = sun; o.Shadows = 55f; o.Plain = new Outland.View { Pitch = 48f, Dist = 1.55f, Fov = 32f };
            new GameObject("GameDirector").AddComponent<GameDirector>(); var cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.farClipPlane = 300f; cam.gameObject.AddComponent<AudioListener>(); cam.fieldOfView = 34f; cam.transform.rotation = Quaternion.Euler(48f, 45f, 0f); cam.transform.position = new Vector3(0, 1, 0) - cam.transform.forward * 24f;
            var surface = level.AddComponent<NavMeshSurface>(); surface.collectObjects = CollectObjects.Children; surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders; surface.BuildNavMesh(); SolidFit.Fit(surface); Overwrite(surface.navMeshData, $"{VArt}/Arena NavMesh.asset", d => surface.navMeshData = d); EditorSceneManager.SaveScene(scene, SceneArena); Scenes(); AssetDatabase.SaveAssets(); Debug.Log($"[arena] renderers {Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length}");
        }
        /// <summary>One theme: floor with a pattern, a wall all round (high behind, low in front), four pillars, and things along the walls. Nothing here has a body; the ring itself is the same for all.</summary>
        static void Coat(Arena a, string name, string line, string realm, string floor, string wall, string trim, string land, Color sun, float power, Color sky, Color fog, Color glow, string[] things, string pillar, params Weather.Kind[] falls)
        {
            var keep = _lv; var root = _lv = new GameObject("Coat " + name); root.transform.SetParent(keep.transform); var f = new Mesher(); var w = new Mesher(); var t = new Mesher(); var l = new Mesher(); Vector3 P(float x, float z, float y) => W3(x, z, y); void B(Mesher m, float x, float z, float y, float sx, float sy, float sz, float bevel = 0.05f, float yaw = 0f) => m.Block(P(x, z, y), new Vector3(sx, sy, sz), bevel, Turn45 * Quaternion.Euler(0, yaw, 0));
            for (float x = -11.25f; x < 12; x += 2.5f) for (float z = -11.25f; z < 12; z += 2.5f) { float r = Mathf.Sqrt(x * x + z * z); B(r > 4.2f && r < 6.2f ? t : f, x, z, -0.13f + R(-0.006f, 0.006f), 2.46f, 0.26f, 2.46f, 0.03f); } l.Quad(P(-70, -70, -0.2f), P(-70, 70, -0.2f), P(70, 70, -0.2f), P(70, -70, -0.2f), Vector3.up);
            for (int i = 0; i < 13; i++) { float x = -12f + i * 2f; foreach (var (sx, sz, h) in new[] { (x, 12.9f, 3.1f), (12.9f, x, 1.05f), (-12.9f, x, 3.1f), (x, -12.9f, 0.7f) }) { bool along = Mathf.Abs(sz) == 12.9f; float hh = h * R(0.93f, 1.04f); B(w, sx, sz, hh / 2, along ? 1.98f : 0.9f, hh, along ? 0.9f : 1.98f, 0.06f); if (h > 2f && i % 2 == 0) B(w, sx, sz, hh + 0.3f, along ? 1f : 0.8f, 0.6f, along ? 0.8f : 1f, 0.06f); B(t, sx, sz, hh + 0.05f, along ? 1.99f : 1.02f, 0.12f, along ? 1.02f : 1.99f, 0.03f); } }
            foreach (var sx in new[] { -1, 1 }) foreach (var sz in new[] { -1, 1 }) { float px = sx * 6.4f, pz = sz * 6.4f; bool low = sz < 0; B(t, px, pz, 0.14f, 1.7f, 0.28f, 1.7f, 0.04f); w.Prism(P(px, pz, 0.28f), 0.62f, 0.52f, low ? 0.8f : 2.5f, 10); B(t, px, pz, low ? 1.14f : 2.86f, 1.3f, 0.2f, 1.3f, 0.04f); var gl = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.DestroyImmediate(gl.GetComponent<Collider>()); gl.transform.SetParent(root.transform); gl.transform.position = P(px, pz, low ? 1.42f : 3.14f); gl.transform.localScale = Vector3.one * 0.38f; gl.GetComponent<Renderer>().sharedMaterial = Glow("Arena " + name, null, glow * 3f, false); Point(root, "Pillar light", P(px, pz, low ? 1.9f : 3.4f), glow, low ? 6f : 9f, 8f, false, 0.35f); }
            f.Save(root, "Arena floor " + name, Kind(floor)); w.Save(root, "Arena wall " + name, Kind(wall)); t.Save(root, "Arena trim " + name, Kind(trim)); l.Save(root, "Arena land " + name, Kind(land), false);
            for (int i = 0; i < things.Length; i++) { float u = -9.6f + i * 2.4f; bool back = i % 2 == 0; var at = back ? P(u * 0.96f, 11.7f, 0) : P(-11.7f, u * 0.9f, 0); var g = Thing(things[i], at, back ? 225f : 135f, 1f, false); if (g == null) continue; var m = Measure(g); float big = Mathf.Max(m.size.x, m.size.z); if (big > 2.1f) { g.transform.localScale *= 2.1f / big; m = Measure(g); } g.transform.position += at - m.center.WithY(m.min.y); foreach (var c in g.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c); foreach (var x in g.GetComponentsInChildren<Light>()) { x.intensity *= 0.6f; x.range = Mathf.Min(x.range, 5f); } }
            for (int i = 0; i < 26; i++) { float an = R(0, 6.28f), d = R(16, 34); var at = P(Mathf.Cos(an) * d, Mathf.Sin(an) * d, 0); if ((Quaternion.Inverse(Turn45) * at).z < -11f) continue; Old(i % 3 == 0 ? pillar : "moss_rock_" + (1 + i % 5), at.WithY(-0.3f), R(0, 360), R(1f, 2.2f), 0); }
            a.Looks.Add(new Arena.Look { Name = name, Line = line, Realm = realm, Root = root, Sun = sun, Power = power, Sky = sky, Side = Color.Lerp(sky, fog, 0.4f), Ground = Color.Lerp(sky, Color.black, 0.5f), Fog = fog, Near = 24f, Far = 62f, Falls = falls }); _lv = keep;
        }
    }
}
