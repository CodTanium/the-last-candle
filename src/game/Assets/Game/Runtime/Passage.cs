using UnityEngine;

namespace TypeO
{
    /// <summary>Scroll of Passage: opens a gate to the refuge; the refuge side brings the hero back once.</summary>
    public sealed class Passage : MonoBehaviour
    {
        public static readonly Vector3 Refuge = new Vector3(-37.5f, 0f, -78f); Vector3 _to; bool _back; float _arm = 1.2f; static Passage _home;
        public static bool Read(PlayerController pc) { if (Village.Current != null || Fortress.Current != null || Outland.Current != null) { Hud.Toast("The scroll only works below the mountain"); return false; } if ((pc.transform.position - Refuge).magnitude < 14f) { Hud.Toast("You are already at the refuge"); return false; } if (HardRun.On) { Hud.Toast("There is no way out of a Hard Run"); return false; } if (Hud.Boss != null && Hud.Boss.Actor.Alive) { Hud.Toast("The Abbot holds the way shut"); return false; } var at = pc.transform.position + pc.transform.forward * 1.8f; if (UnityEngine.AI.NavMesh.SamplePosition(at, out var h, 2f, UnityEngine.AI.NavMesh.AllAreas)) at = h.position; Make(at, Refuge, false, at); return true; }
        static Passage Make(Vector3 at, Vector3 to, bool back, Vector3 origin)
        {
            var p = new GameObject("Passage").AddComponent<Passage>(); p.transform.position = at; p._to = to; p._back = back; p._origin = origin; var c = new Color(0.65f, 0.4f, 1f); for (int i = 0; i < 2; i++) { var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(g.GetComponent<Collider>()); g.transform.SetParent(p.transform, false); g.transform.localPosition = Vector3.up * 1.4f; g.transform.localScale = new Vector3(1.5f, 2.7f, 0.12f) * (1f - i * 0.25f); g.transform.rotation = Quaternion.Euler(0, 45, 0); var r = g.GetComponent<Renderer>(); r.sharedMaterial = Strike.GhostMat; var b = new MaterialPropertyBlock(); b.SetColor("_Color", c * (i == 0 ? 2.5f : 1.2f)); r.SetPropertyBlock(b); }
            var l = p.gameObject.AddComponent<Light>(); l.type = LightType.Point; l.color = c; l.intensity = 18f; l.range = 9f; Strike.Shock(at, 3f, new Color(c.r, c.g, c.b, 0.9f), 0.07f, 0.7f); Sfx.Play("boss_phase", at, 0.5f, 1.6f); return p;
        }
        Vector3 _origin;
        void Update() { transform.Rotate(0, Mathf.Sin(Time.time * 2f) * 0.15f, 0); _arm -= Time.deltaTime; var pc = PlayerController.Instance; if (pc == null || _arm > 0f || (pc.transform.position - transform.position).WithY(0).magnitude > 1f) return; pc.Teleport(_to); if (!_back) { if (_home != null) Destroy(_home.gameObject); _home = Make(Refuge + new Vector3(-2.5f, 0, 1.5f), _origin + Vector3.right * 1.6f, true, _origin); } Destroy(gameObject); }
    }
}
