using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace TypeO
{
    /// <summary>Puts the realm's clothes on the finished dungeon when the floor starts: stone, water, fire, growth and drifting air.</summary>
    public sealed class RealmDresser : MonoBehaviour
    {
        ParticleSystem _air; Realm _r; public static int Grown, Retinted; readonly List<Transform> _turn = new List<Transform>();
        public static void Dress() { Grown = Retinted = 0; var d = new GameObject("Realm").AddComponent<RealmDresser>(); d._r = Realm.Now; if (Realm.Index > 0) { d.Tint(); d.Grow(); d.Trader(); } d.Things(); d.Air(); }

        void Tint()
        {
            var copy = new Dictionary<Material, Material>(); var level = GameObject.Find("Level"); if (level == null) return;
            Material Dressed(Material m)
            {
                if (m == null) return m; if (copy.TryGetValue(m, out var c)) return c; c = m; string sh = m.shader.name;
                if (sh == "NewGame/Water") { c = new Material(m); c.SetColor("_Deep", _r.Deep); c.SetColor("_Light", _r.Water); } else if (sh == "NewGame/Lava") { c = new Material(m); c.SetColor("_Hot", _r.Hot); c.SetColor("_Crust", _r.Crust); }
                else if (sh.EndsWith("/Lit") && m.HasProperty("_BaseColor")) { c = new Material(m); var b = m.GetColor("_BaseColor"); var t = Color.Lerp(b, b.maxColorComponent * 1.15f * _r.Stone, _r.Tint * 1.2f); t.a = b.a; c.SetColor("_BaseColor", t); if (_r.Key == "frost") c.SetFloat("_Smoothness", Mathf.Max(m.GetFloat("_Smoothness"), 0.72f)); if (_r.Key == "brass") c.SetFloat("_Metallic", 0.35f); }
                else if (sh == "NewGame/Carved")
                {
                    c = new Material(m); foreach (var id in new[] { "_Tint", "_Tint2" }) { var b = m.GetColor(id); c.SetColor(id, m.GetColor("_Glow").a > 0 ? Color.Lerp(b, _r.Flame, 0.8f) : Color.Lerp(b, b.maxColorComponent * 1.1f * _r.Stone, _r.Tint)); }
                    if (_r.Key != "elder") c.SetFloat("_Moss", 0f); if (_r.Key == "frost") c.SetFloat("_Smooth", Mathf.Max(m.GetFloat("_Smooth"), 0.5f)); if (_r.Key == "brass" && m.GetTexture("_Map") != null) c.SetFloat("_Smooth", 0.4f);
                }
                if (c != m) Retinted++; return copy[m] = c;
            }
            foreach (var r in level.GetComponentsInChildren<Renderer>(true)) if (!(r is ParticleSystemRenderer) && r.GetComponentInParent<Npc>() == null) r.sharedMaterials = r.sharedMaterials.Select(Dressed).ToArray();
        }

        // ---------------------------------------------------------------- growth along the walls
        static Mesh Spike(int sides, float tip) { var v = new List<Vector3>(); var t = new List<int>(); for (int i = 0; i < sides; i++) { float a = i * Mathf.PI * 2 / sides, b = (i + 1) * Mathf.PI * 2 / sides; Vector3 A = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.2f, B = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)) * 0.2f, C = A * 1.15f + Vector3.up * tip, D = B * 1.15f + Vector3.up * tip, T = Vector3.up; int n = v.Count; v.AddRange(new[] { A, C, D, B, C, T, D }); t.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3, n + 4, n + 5, n + 6 }); } var m = new Mesh(); m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m; }
        static Mesh Gear(int teeth) { var v = new List<Vector3>(); var t = new List<int>(); int n = teeth * 4; float R(int i) => i % 4 < 2 ? 0.5f : 0.4f; for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n, b = (i + 1) * Mathf.PI * 2 / n; Vector3 P(float an, float r, float z) => new Vector3(Mathf.Cos(an) * r, Mathf.Sin(an) * r, z); float ra = R(i), rb = R(i + 1), h = 0.17f; foreach (var q in new[] { new[] { P(a, h, -.06f), P(a, ra, -.06f), P(b, rb, -.06f), P(b, h, -.06f) }, new[] { P(b, h, .06f), P(b, rb, .06f), P(a, ra, .06f), P(a, h, .06f) }, new[] { P(a, ra, -.06f), P(a, ra, .06f), P(b, rb, .06f), P(b, rb, -.06f) } }) { int k = v.Count; v.AddRange(q); t.AddRange(new[] { k, k + 2, k + 1, k, k + 3, k + 2 }); } } var m = new Mesh(); m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m; }
        void Piece(Mesh m, Material mat, Vector3 at, Quaternion q, Vector3 s, Transform root) { var g = new GameObject("growth"); g.transform.SetParent(root, false); g.transform.SetPositionAndRotation(at, q); g.transform.localScale = s; g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterial = mat; Grown++; }

        void Grow()
        {
            var root = new GameObject("Growth").transform; root.SetParent(transform); var rnd = new System.Random(CryptRoom.Depth * 77); float F(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            var lit = new Material(Shader.Find("Universal Render Pipeline/Lit")); lit.EnableKeyword("_EMISSION"); var glow = new Material(lit); Mesh spike = Spike(6, 0.72f), thin = Spike(5, 0.5f), gear = Gear(10), ball = null; { var tmp = GameObject.CreatePrimitive(PrimitiveType.Sphere); ball = tmp.GetComponent<MeshFilter>().sharedMesh; Destroy(tmp); }
            switch (_r.Key) { case "frost": lit.SetColor("_BaseColor", new Color(0.55f, 0.8f, 0.95f)); lit.SetColor("_EmissionColor", new Color(0.03f, 0.1f, 0.16f)); lit.SetFloat("_Smoothness", 0.95f); break; case "elder": lit.SetColor("_BaseColor", new Color(0.1f, 0.17f, 0.04f)); lit.SetColor("_EmissionColor", Color.black); glow.SetColor("_BaseColor", new Color(0.4f, 0.7f, 0.2f)); glow.SetColor("_EmissionColor", new Color(0.5f, 1.5f, 0.2f)); break; case "rift": lit.SetColor("_BaseColor", new Color(0.1f, 0.03f, 0.2f)); lit.SetColor("_EmissionColor", new Color(0.22f, 0.03f, 0.42f)); lit.SetFloat("_Smoothness", 0.9f); glow.SetColor("_BaseColor", Color.black); glow.SetColor("_EmissionColor", new Color(0.05f, 0.9f, 1.05f)); break; default: lit.SetColor("_BaseColor", new Color(0.75f, 0.47f, 0.18f)); lit.SetFloat("_Metallic", 0.9f); lit.SetFloat("_Smoothness", 0.62f); lit.SetColor("_EmissionColor", Color.black); break; }
            foreach (var z in RoomZone.All)
            {
                if (z.Title == "The Last Candle") continue; int lights = 0; int want = Mathf.RoundToInt((z.Size.x + z.Size.y) * 0.8f);
                for (int i = 0; i < want; i++)
                {
                    var p = z.transform.position + new Vector3(F(-0.5f, 0.5f) * z.Size.x, 0, F(-0.5f, 0.5f) * z.Size.y); if (!NavMesh.SamplePosition(p, out var h, 2f, NavMesh.AllAreas) || !NavMesh.FindClosestEdge(h.position, out var e, NavMesh.AllAreas) || e.distance > 6f || DeathPit.At(e.position, 1.4f) != null) continue;
                    var at = e.position - e.normal * 0.25f; at.y = h.position.y; int kind = _r.Key == "frost" ? 0 : _r.Key == "elder" ? 1 : _r.Key == "rift" ? 2 : 3;
                    if (kind == 0 || kind == 2) { int n = rnd.Next(3, 6); float big = F(0.6f, 1.7f); for (int k = 0; k < n; k++) { var q = Quaternion.Euler(F(-32, 32), F(0, 360), F(-32, 32)); float s = big * (k == 0 ? 1f : F(0.35f, 0.7f)); Piece(k % 2 == 0 ? spike : thin, kind == 2 && k == n - 1 ? glow : lit, at + new Vector3(F(-0.35f, 0.35f), -0.05f, F(-0.35f, 0.35f)), q, new Vector3(s, s * 1.3f, s), root); } }
                    else if (kind == 1) { if (i % 3 == 0) { for (int k = 0; k < 4; k++) { float s = F(0.12f, 0.34f); var m = at + new Vector3(F(-0.5f, 0.5f), 0, F(-0.5f, 0.5f)); Piece(ball, lit, m + Vector3.up * s * 0.9f, Quaternion.identity, new Vector3(s * 0.35f, s * 1.9f, s * 0.35f), root); Piece(ball, glow, m + Vector3.up * s * 1.8f, Quaternion.Euler(F(-12, 12), 0, F(-12, 12)), new Vector3(s * 1.7f, s * 0.8f, s * 1.7f), root); } } else for (int k = 0; k < 9; k++) Piece(thin, lit, at + new Vector3(F(-0.5f, 0.5f), -0.05f, F(-0.5f, 0.5f)), Quaternion.Euler(F(-55, 55), F(0, 360), F(-55, 55)), new Vector3(0.22f, F(0.5f, 1.3f), 0.4f), root); }
                    else { var back = Quaternion.LookRotation(-e.normal.sqrMagnitude > 0 ? -e.normal : Vector3.forward); float s = F(0.7f, 2.1f); var g = at - e.normal * 0.15f + Vector3.up * F(0.3f, 2.2f); Piece(gear, lit, g, back, new Vector3(s, s, 1f), root); _turn.Add(root.GetChild(root.childCount - 1)); if (i % 2 == 0) { Piece(gear, lit, g + back * new Vector3(s * 0.46f + 0.2f, 0.2f, 0), back, new Vector3(0.5f, 0.5f, 1f), root); _turn.Add(root.GetChild(root.childCount - 1)); } }
                    if (kind != 3 && i % 7 == 0 && lights < 3) { lights++; var l = new GameObject("growth light").AddComponent<Light>(); l.transform.SetParent(root); l.transform.position = at + Vector3.up * 0.9f; l.type = LightType.Point; l.color = kind == 0 ? new Color(0.4f, 0.8f, 1f) : kind == 1 ? new Color(0.6f, 1f, 0.3f) : new Color(0.8f, 0.3f, 1f); l.range = 5f; l.intensity = 5f; }
                }
            }
        }

        // ---------------------------------------------------------------- objects of the realm (tools/blender/objects.py) along the walls
        public static int Placed;
        /// <summary>Four to eight things per room, back to a straight piece of wall, never in a doorway: three and a half metres of free floor must stay in front.</summary>
        void Things()
        {
            Placed = 0; string key = (_r.Key == "" ? "crypt" : _r.Key) + "_"; var kinds = Resources.LoadAll<GameObject>("Props").Where(g => g.name.StartsWith(key)).OrderBy(g => g.name).ToArray(); if (kinds.Length == 0) return; var root = new GameObject("Things").transform; root.SetParent(transform); var rnd = new System.Random(CryptRoom.Depth * 131 + 7); float F(float a, float b) => a + (float)rnd.NextDouble() * (b - a); int next = rnd.Next(kinds.Length);
            foreach (var z in RoomZone.All)
            {
                if (z.Title == "The Last Candle") continue; int want = Mathf.Clamp(Mathf.RoundToInt((z.Size.x + z.Size.y) * 0.25f), 4, 13), made = 0, lights = 0; var put = new List<Vector3>();
                for (int i = 0; i < 90 && made < want; i++)
                {
                    var p = z.transform.position + new Vector3(F(-0.5f, 0.5f) * z.Size.x, 0, F(-0.5f, 0.5f) * z.Size.y); if (!NavMesh.SamplePosition(p, out var h, 1f, NavMesh.AllAreas) || !NavMesh.FindClosestEdge(h.position, out var e, NavMesh.AllAreas) || e.normal.sqrMagnitude < 0.5f) continue; var n = new Vector3(e.normal.x, 0, e.normal.z).normalized; var side = new Vector3(n.z, 0, -n.x); if (!z.Inside(e.position, -0.3f)) continue;
                    bool Flat(float s) => NavMesh.FindClosestEdge(e.position + n * 0.5f + side * s, out var o, NavMesh.AllAreas) && Vector3.Dot(o.normal, n) > 0.95f && Mathf.Abs(o.distance - 0.5f) < 0.2f;
                    var kind = kinds[next % kinds.Length]; var size = kind.GetComponentInChildren<Renderer>().bounds.size; float deep = size.z * 0.5f, wide = size.x * 0.5f; if (!Flat(-wide - 0.9f) || !Flat(wide + 0.9f) || NavMesh.Raycast(e.position + n * 0.1f, e.position + n * (deep * 2f + 3.2f), out _, NavMesh.AllAreas)) continue;
                    var at = e.position + n * Mathf.Max(0f, deep - 0.35f); at.y = h.position.y; if (DeathPit.At(at, 2f) != null || put.Any(q => (q - at).sqrMagnitude < 9.5f) || Physics.CheckBox(at + Vector3.up * (size.y * 0.5f + 0.25f), new Vector3(wide * 0.8f, size.y * 0.45f, deep * 0.7f), Quaternion.LookRotation(n), ~0, QueryTriggerInteraction.Ignore)) continue;
                    var g = Instantiate(kind, at, Quaternion.LookRotation(n) * Quaternion.Euler(0, F(-9f, 9f), 0), root); g.name = kind.name; put.Add(at); made++; next += 1 + rnd.Next(3); Placed++; var l = g.GetComponentInChildren<Light>(); if (l != null) { l.enabled = lights++ < 3; } var ob = g.AddComponent<NavMeshObstacle>(); ob.shape = NavMeshObstacleShape.Box; ob.size = new Vector3(size.x * 0.9f, size.y, size.z * 0.9f); ob.center = Vector3.up * size.y * 0.5f; ob.carving = true;
                }
            }
        }

        void Trader() { var g = new GameObject(_r.Merchant); g.transform.SetPositionAndRotation(new Vector3(-30.6f, 0, -77.2f), Quaternion.Euler(0, 230, 0)); var n = g.AddComponent<Npc>(); n.Id = "trader_" + _r.Key; n.DisplayName = _r.Merchant; n.Role = "smith"; n.Merchant = _r.Merchant; n.Idle = _r.Key switch { "frost" => "The cold came up from below. I came down to meet it, with furs to sell.", "elder" => "The roots were here before your king. Walk softly.", "rift" => "Greeting. Local time is broken. Prices are not.", _ => "Hear that ticking? That is not my watch." }; }

        // ---------------------------------------------------------------- air
        void Air()
        {
            if (_r.Air == Realm.Drift.None) return; var go = new GameObject("Air"); go.transform.SetParent(transform); _air = go.AddComponent<ParticleSystem>(); _air.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var m = _air.main; m.loop = true; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 900; m.startLifetime = 6f; bool snow = _r.Air == Realm.Drift.Snow; m.gravityModifier = snow ? 0.03f : -0.012f; m.startSpeed = snow ? 1.2f : 0.2f; m.startSize = new ParticleSystem.MinMaxCurve(0.03f, snow ? 0.09f : 0.075f); var c = _r.Air switch { Realm.Drift.Snow => new Color(0.85f, 0.93f, 1f, 0.75f), Realm.Drift.Spores => new Color(0.75f, 1f, 0.35f, 0.6f), Realm.Drift.Rift => new Color(0.9f, 0.4f, 1f, 0.8f), _ => new Color(1f, 0.55f, 0.15f, 0.9f) }; m.startColor = c;
            var s = _air.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(34, snow ? 1 : 5, 34); if (snow) s.rotation = Vector3.zero; var e = _air.emission; e.rateOverTime = (snow ? 130f : 55f) * Settings.WeatherAmount; var n = _air.noise; n.enabled = true; n.strength = 0.5f; n.frequency = 0.25f; var a = _air.colorOverLifetime; a.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.2f), new GradientAlphaKey(1, 0.75f), new GradientAlphaKey(0, 1) }); a.color = g; var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Resources.Load<Material>("Materials/FxSpark"); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; _air.Play();
        }
        void Update() { var pc = PlayerController.Instance; if (_air != null && pc != null) _air.transform.position = pc.transform.position + Vector3.up * (_r.Air == Realm.Drift.Snow ? 8f : 2f); for (int i = 0; i < _turn.Count; i++) _turn[i].Rotate(0, 0, (i % 2 == 0 ? 14f : -22f) * Time.deltaTime, Space.Self); }
    }
}
