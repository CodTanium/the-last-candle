using System.Collections.Generic;
using UnityEngine;

namespace TypeO
{
    /// <summary>
    /// The reward for level 50 (owner 2026-12-30): from then on a skill or a spell leaves a magic circle on the floor, in five levels: 1 the element glows in the stone, 2 a ring, 3 a turning band of signs, 4 a star and rising sparks, 5 a second band and a pillar of light.
    /// One box per mark, painted on whatever is below it (Shaders/Sigil.shader); at most 14 at once. Never in a protected zone.
    /// Before level 50 the ground itself breaks (Scars.cs), and it breaks under the circle too. Page: docs/GROUND-EFFECTS.md.
    /// </summary>
    public sealed class GroundMark : MonoBehaviour
    {
        static readonly List<GroundMark> _all = new List<GroundMark>(); static Material _mat; static Mesh _box; const int Most = 14; public static readonly int[] Made = new int[6]; public static int Refused;
        /// <summary>A monster strikes: its mark stays small, so the hero's own is always the bigger one.</summary>
        public static bool Foe;
        static readonly string[] Elems = { "earth", "fire", "ice", "holy", "dark", "energy", "poison", "bleed" }; static readonly int Look = Shader.PropertyToID("_Look"), Col = Shader.PropertyToID("_Color"), Age = Shader.PropertyToID("_Age");
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Clear() { _all.Clear(); System.Array.Clear(Made, 0, 6); Refused = 0; Foe = false; }

        public const int From = 50; public static bool Awake { get { var pc = PlayerController.Instance; return pc != null && pc.Progress.Level >= From; } }
        /// <summary>1 to 5 by how great the blow is: a hard cut 1, a skill 2 or 3, a great spell 4 or 5.</summary>
        public static int Level(float size, int more = 0) { int l = (size < 1f ? 1 : size < 1.45f ? 2 : size < 1.9f ? 3 : size < 2.6f ? 4 : 5) + more; return Foe ? Mathf.Min(2, l) : Mathf.Clamp(l, 1, 5); }
        /// <summary>The element that has this colour (Strike.Ground only knows the colour).</summary>
        public static int ElemOf(Color c) { float m = Mathf.Max(0.01f, c.maxColorComponent), best = 9f; int e = 0; for (int i = 0; i < Elems.Length; i++) { if (Elems[i] == "poison") continue; var g = HeroPower.Glow(Elems[i]); float d = (new Vector3(c.r, c.g, c.b) / m - new Vector3(g.r, g.g, g.b) / Mathf.Max(0.01f, g.maxColorComponent)).sqrMagnitude; if (d < best) { best = d; e = i; } } if (c.g > c.r * 1.3f && c.g > c.b * 1.3f) e = 6; return e; }

        float _t, _life; int _lvl; MeshRenderer _r; MaterialPropertyBlock _b; Color _c; float _rise;
        public static void At(Vector3 pos, float radius, Color c, int level)
        {
            if (Pz.On) { Refused++; return; } Scars.Hit(pos, radius / 1.45f); if (!Awake || Foe) return; if (_mat == null) { _mat = Resources.Load<Material>("Materials/FxSigil"); if (_mat == null) return; } if (level > 2 && FxPool.Share(0.5f) < 0.36f) level--;
            GroundMark m = null; _all.RemoveAll(x => x == null); foreach (var x in _all) { if (x.gameObject.activeSelf) { if (x._t < 0.35f && x._lvl >= level && (x.transform.position - pos).sqrMagnitude < 1.4f) return; } else m = x; }   // two marks on one spot in the same moment are one mark
            if (m == null) { if (_all.Count < Most) { var g = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(g.GetComponent<Collider>()); g.name = "ground mark"; DontDestroyOnLoad(g); m = g.AddComponent<GroundMark>(); m._r = g.GetComponent<MeshRenderer>(); m._r.sharedMaterial = _mat; m._r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; m._r.receiveShadows = false; m._b = new MaterialPropertyBlock(); _all.Add(m); } else { m = _all[0]; foreach (var x in _all) if (x._life - x._t < m._life - m._t) m = x; } }
            m.gameObject.SetActive(true); m._t = 0f; m._lvl = level; m._life = 1.3f + 0.65f * level; m._c = c; m._rise = 0f; radius *= 1f + 0.13f * (level - 1); m.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, Random.value * 360f, 0)); m.transform.localScale = new Vector3(radius * 2f, 1.1f, radius * 2f);
            m._b.SetVector(Look, new Vector4(ElemOf(c), level, Random.value * 50f, radius)); m._b.SetColor(Col, c); m.Show(); Made[level]++;
            if (level >= 4) Juice.Rise(pos, c, 6 + 4 * (level - 3), radius * 0.8f, 2.4f); if (level >= 5) Juice.Pillar(pos, c, radius * 0.35f, 7f, 0.6f);
        }
        void Show() { float grow = Mathf.Clamp01(_t / 0.22f), end = Mathf.Clamp01((_life - _t) / (_life * 0.55f)); _b.SetVector(Age, new Vector4(1f - (1f - grow) * (1f - grow), end * end, _t, 0)); _r.SetPropertyBlock(_b); }
        void Update() { _t += Time.deltaTime; if (_t >= _life) { gameObject.SetActive(false); return; } Show(); if (_lvl >= 4 && _t < _life * 0.5f && (_rise += Time.deltaTime) > 0.25f) { _rise = 0f; Juice.Rise(transform.position, _c, 2, transform.localScale.x * 0.45f, 1.8f); } }
    }
}
