using System.Collections.Generic;
using TypeO.Core;
using UnityEngine;
using UnityEngine.AI;

namespace TypeO
{
    /// <summary>An item on the floor: its picture stands up in a beam of its rarity colour, its name floats over it, and it flies to the hero when close.</summary>
    public sealed class LootDrop : MonoBehaviour
    {
        public ItemStack Item; public static int PickedUp; public static readonly List<LootDrop> All = new List<LootDrop>(); void OnEnable() => All.Add(this); void OnDisable() => All.Remove(this);
        static Material _pic; static float _fullAt;

        public static void Spawn(Vector3 pos, bool boss, bool elite, Vector3? from = null)
        {
            var rng = new Rng((uint)Random.Range(1, int.MaxValue)); int lvl = (PlayerController.Instance?.Progress.Level ?? 1) + CryptRoom.Depth - 1; float find = boss ? 6f : elite ? 2f : 0.15f * CryptRoom.Depth;
            int gear = boss ? 4 : elite ? 1 + (Random.value < 0.5f ? 1 : 0) : Random.value < 0.16f ? 1 : 0, common = boss ? 4 : elite ? 1 : Random.value < 0.24f ? 1 : 0;
            for (int i = 0; i < gear + common; i++) { var s = i < gear ? LootTable.Gear(rng, lvl, find, Realm.Now.Key) : LootTable.Common(rng, lvl); if (s != null) Drop(s, pos, from); }
        }

        public static void Drop(ItemStack item, Vector3 pos, Vector3? from = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.Destroy(go.GetComponent<Collider>()); go.name = "Loot " + item.Name;
            var to = pos + new Vector3(Random.Range(-1.8f, 1.8f), 0f, Random.Range(-1.8f, 1.8f)); if (NavMesh.SamplePosition(to, out var nm, 2.5f, NavMesh.AllAreas)) to = nm.position; to.y += 0.45f; go.transform.position = from ?? to; go.transform.localScale = Vector3.one * 0.62f;
            var c = BackpackUi.Rar[item.Def.rarity]; if (_pic == null) _pic = new Material(Shader.Find("Sprites/Default")); var r = go.GetComponent<MeshRenderer>(); r.sharedMaterial = _pic; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; var ic = BackpackUi.Icon(item.Def.icon); if (ic != null) { var b = new MaterialPropertyBlock(); b.SetTexture("_MainTex", ic); r.SetPropertyBlock(b); }
            if (item.Def.rarity > 0) Beam(go.transform, to, c, item.Def.rarity); var ld = go.AddComponent<LootDrop>(); ld.Item = item; if (from.HasValue) { ld._from = from.Value; ld._to = to; ld._fly = 0f; ld._high = Random.Range(1.2f, 2.2f); } if (item.Def.rarity >= 3) { Strike.Shock(to, 2.5f, new Color(c.r, c.g, c.b, 0.8f), 0.04f, 0.8f); Sfx.Play("key", to, 0.9f, 1.4f); }
        }

        static void Beam(Transform item, Vector3 at, Color c, int rarity)
        {
            var root = new GameObject("Beam").transform; root.SetParent(item, false); root.gameObject.AddComponent<Upright>(); float h = 0.8f + 0.7f * rarity, k = 1f / item.localScale.x;
            for (int i = 0; i < 2; i++) { var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.Destroy(q.GetComponent<Collider>()); q.transform.SetParent(root, false); q.transform.localRotation = Quaternion.Euler(0f, i * 90f, 0f); q.transform.localPosition = Vector3.up * h * 0.5f * k; q.transform.localScale = new Vector3(0.3f, h * 1.6f, 1f) * k; var r = q.GetComponent<MeshRenderer>(); r.sharedMaterial = Weather.SoftMaterial(new Color(c.r, c.g, c.b, 0.7f)); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            var l = root.gameObject.AddComponent<Light>(); l.type = LightType.Point; l.color = c; l.range = 2f + rarity * 0.4f; l.intensity = 1.2f * rarity; l.shadows = LightShadows.None;
        }

        Vector3 _from, _to; float _fly = 1f, _high; int _bounce; float _pull;
        void Update()
        {
            if (Camera.main != null) transform.rotation = Camera.main.transform.rotation;
            if (_fly < 1f)
            {
                _fly = Mathf.Min(1f, _fly + Time.deltaTime / (_bounce == 0 ? 0.55f : 0.25f)); transform.position = Vector3.Lerp(_from, _to, _fly) + Vector3.up * _high * 4f * _fly * (1f - _fly);
                if (_fly >= 1f && _bounce++ == 0) { _fly = 0f; _from = _to; _high *= 0.22f; } return;
            }
            var pc = PlayerController.Instance; if (pc == null || !pc.Actor.Alive) return; var d = pc.transform.position + Vector3.up * 0.9f - transform.position; if (d.WithY(0).magnitude > 2.2f && _pull <= 0f) return; if (_fullAt > Time.time) return;
            _pull += Time.deltaTime; transform.position += d.normalized * Mathf.Min(d.magnitude, (3f + _pull * 22f) * Time.deltaTime); if (d.magnitude > 0.6f) return;
            if (!pc.Bag.AddStack(Item)) { _fullAt = Time.time + 3f; _pull = 0f; Hud.Toast("Backpack is full (I: mark and salvage)"); return; }
            PickedUp++; Juice.Pick(transform.position, BackpackUi.Rar[Item.Def.rarity], Item.Def.rarity); Sfx.Play("loot", transform.position, 0.7f); float up = Item.Def.Gear ? pc.Bag.Compare(Item) : 0f; Hud.Feed("+ " + Item.Name + (Item.Count > 1 ? " x" + Item.Count : "") + (up > 0f && Item.Def.lvl <= pc.Progress.Level ? "   (better!)" : ""), BackpackUi.Rar[Item.Def.rarity]); Destroy(gameObject);
        }
    }
}
