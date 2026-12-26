using System.Collections;
using System.Collections.Generic;
using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    public sealed class Ripple : MonoBehaviour
    {
        static Material _mat; float _t, _r; Material _m; MaterialPropertyBlock _b; Renderer _rr;
        static Mesh _quad;
        public static void At(Vector3 p, float r)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(go.GetComponent<Collider>()); go.name = "ripple"; go.transform.SetPositionAndRotation(p, Quaternion.Euler(90f, 0f, 0f));
            if (_mat == null) { _mat = new Material(Fx.AddMat); var t = new Texture2D(64, 64, TextureFormat.RGBA32, true); for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) { float d = new Vector2(x - 31.5f, y - 31.5f).magnitude / 32f; t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(1f - Mathf.Abs(d - 0.82f) / 0.12f) + 0.4f * Mathf.Clamp01(1f - Mathf.Abs(d - 0.5f) / 0.08f))); } t.Apply(); _mat.mainTexture = t; _mat.SetTexture("_BaseMap", t); }
            var x2 = go.AddComponent<Ripple>(); x2._r = r; x2._rr = go.GetComponent<Renderer>(); x2._rr.sharedMaterial = _mat; x2._rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; x2._b = new MaterialPropertyBlock(); x2.Update();
        }
        void Update() { _t += Time.deltaTime / 0.9f; if (_t >= 1f) { Destroy(gameObject); return; } transform.localScale = Vector3.one * _r * (0.6f + 2.2f * _t); _b.SetColor("_BaseColor", new Color(0.5f, 0.75f, 0.8f, 0.28f * (1f - _t))); _rr.SetPropertyBlock(_b); }
    }
}
