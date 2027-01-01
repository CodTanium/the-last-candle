using System.Collections.Generic;
using TypeO.Core;
using UnityEngine;
using UnityEngine.AI;

namespace TypeO
{
    /// <summary>An item on the floor: it lies there in a beam of its rarity colour with its name over it. A click picks it up; with Auto loot on it flies to the hero when close.</summary>
    public sealed class LootDrop : MonoBehaviour
    {
        public ItemStack Item; public static int PickedUp; public static readonly List<LootDrop> All = new List<LootDrop>(); void OnEnable() => All.Add(this); void OnDisable() => All.Remove(this);
        static Material _pic; static float _fullAt;

        public static void Spawn(Vector3 pos, bool boss, bool elite, Vector3? from = null)
        {
            var rng = new Rng((uint)Random.Range(1, int.MaxValue)); int lvl = (PlayerController.Instance?.Progress.Level ?? 1) + CryptRoom.Depth - 1; float find = boss ? 6f : elite ? 2f : 0.15f * CryptRoom.Depth;
            int gear = boss ? 4 : elite ? 1 + (Random.value < 0.5f ? 1 : 0) : Random.value < 0.16f ? 1 : 0, common = boss ? 4 : elite ? 1 : Random.value < 0.24f ? 1 : 0;
            for (int i = 0; i < gear + common; i++) { var s = i < gear ? LootTable.Gear(rng, lvl, find, Realm.Now.Key) : LootTable.Common(rng, lvl); if (s != null) Drop(s, pos, from); } if (boss && ItemDb.Get(Altar.CoinId) != null) Drop(new ItemStack(ItemDb.Get(Altar.CoinId), 2), pos, from);   // the two coins of a portal
        }

        /// <summary>The body of a thing: a real model lying on the floor, or its picture when there is no model for it.</summary>
        static GameObject Body(ItemDef d, out bool flat)
        {
            flat = false; string key = d.id == Altar.CoinId ? "Loot/coins" : d.type switch { "weapon" => "Characters/W_" + CharacterVisual.ModelOf(d), "potion" => d.id.StartsWith("food") ? "Loot/bread" : d.heal > 0f ? "Loot/potion_red" : d.mana > 0f ? "Loot/potion_blue" : "Loot/potion_green", "ring" => "Loot/ring", "shield" => "Characters/W_" + (d.id.StartsWith("lg_") ? d.id : "shield" + (d.rarity >= 2 ? "2" : "1")), _ => "Loot/" + d.type }; var pf = Resources.Load<GameObject>(key); if (pf == null && d.type == "weapon") pf = Resources.Load<GameObject>("Characters/Warden_Weapon"); if (pf == null) return null;
            var root = new GameObject("Loot"); var m = Object.Instantiate(pf, root.transform); m.transform.localPosition = Vector3.zero; foreach (var k in m.GetComponentsInChildren<Collider>()) Object.Destroy(k); var rs = m.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) { Object.Destroy(root); return null; }
            Bounds B() { var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b; } if (d.type == "weapon") { var q = B().size; m.transform.localRotation = (q.y >= q.x && q.y >= q.z ? Quaternion.Euler(90f, 0f, 0f) : Quaternion.identity) * m.transform.localRotation; q = B().size; if (Mathf.Min(q.x, q.z) < q.y) m.transform.localRotation = (q.x > q.z ? Quaternion.Euler(90f, 0f, 0f) : Quaternion.Euler(0f, 0f, 90f)) * m.transform.localRotation; }
            var z = B(); float big = Mathf.Max(z.size.x, z.size.y, z.size.z), want = d.type switch { "weapon" => 1.25f, "ring" or "amulet" => 0.34f, "potion" => 0.5f, "chest" or "shield" => 0.8f, "skill" or "scroll" => 0.6f, _ => 0.6f }; m.transform.localScale *= want / Mathf.Max(0.001f, big); z = B(); m.transform.position += root.transform.position - new Vector3(z.center.x, z.min.y, z.center.z);
            foreach (var r in rs) r.renderingLayerMask |= 2u; flat = true; return root;
        }

        public static LootDrop Drop(ItemStack item, Vector3 pos, Vector3? from = null, bool byHand = false)
        {
            var go = Body(item.Def, out bool real); if (go == null) { go = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.Destroy(go.GetComponent<Collider>()); go.transform.localScale = Vector3.one * 0.62f; } go.name = "Loot " + item.Name; float wide = byHand ? 0.3f : 1.8f;
            var to = pos + new Vector3(Random.Range(-wide, wide), 0f, Random.Range(-wide, wide)); if (NavMesh.SamplePosition(to, out var nm, 2.5f, NavMesh.AllAreas)) to = nm.position; to.y += real ? 0.04f : 0.45f; go.transform.position = from ?? to; if (real) go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            var c = BackpackUi.Rar[item.Def.rarity]; if (!real) { if (_pic == null) _pic = new Material(Shader.Find("Sprites/Default")); var r = go.GetComponent<MeshRenderer>(); r.sharedMaterial = _pic; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; var ic = BackpackUi.Icon(item.Def.icon); if (ic != null) { var b = new MaterialPropertyBlock(); b.SetTexture("_MainTex", ic); r.SetPropertyBlock(b); } }
            if (item.Def.rarity > 0) Beam(go.transform, to, c, item.Def.rarity); var ld = go.AddComponent<LootDrop>(); ld.Item = item; ld._real = real; ld._to = to; ld._mine = byHand; if (from.HasValue) { ld._from = from.Value; ld._fly = 0f; ld._high = Random.Range(1.2f, 2.2f); } if (item.Def.rarity >= 3 && !byHand) { Strike.Shock(to, 2.5f, new Color(c.r, c.g, c.b, 0.8f), 0.04f, 0.8f); Sfx.Play("key", to, 0.9f, 1.4f); }
            return ld;
        }

        // ---- picking up: with a click, with the pad (B), or by itself when Auto loot is on
        [System.NonSerialized] public Rect Label; [System.NonSerialized] public int LabelAt = -9; bool _real, _mine, _called; public Vector3 Spot => _to;
        /// <summary>The thing under the mouse now (its name lights up).</summary>
        public static LootDrop Pointed { get; private set; }
        /// <summary>The thing under this point of the screen (pixels, y up): its name or its body.</summary>
        public static LootDrop Under(Camera cam, Vector2 at)
        {
            if (cam == null) return null; var gui = new Vector2(at.x, Screen.height - at.y); LootDrop best = null; float near = Screen.height * 0.035f;
            foreach (var l in All) { if (l._fly < 1f || l._called) continue; if (Time.frameCount - l.LabelAt < 3 && l.Label.Contains(gui)) return l; var p = cam.WorldToScreenPoint(l.transform.position + Vector3.up * 0.15f); if (p.z < 0f) continue; float d = ((Vector2)p - at).magnitude; if (d < near) { near = d; best = l; } }
            return best;
        }
        /// <summary>The nearest thing in reach, when no monster is around (the pad's B button).</summary>
        public static LootDrop Nearest(PlayerController pc)
        {
            LootDrop best = null; float m = 2.4f; foreach (var l in All) { if (l._fly < 1f || l._called) continue; float d = (l._to - pc.transform.position).WithY(0f).magnitude; if (d < m) { m = d; best = l; } } if (best == null) return null;
            foreach (var a in Actor.All) if (a != null && a.Alive && a.Team == Team.Enemy && (a.transform.position - pc.transform.position).sqrMagnitude < 49f) return null; return best;
        }
        /// <summary>Flies to the hero and into the backpack.</summary>
        public void Take() { if (_fly >= 1f) { _called = true; _fullAt = 0f; } }

        static void Beam(Transform item, Vector3 at, Color c, int rarity)
        {
            var root = new GameObject("Beam").transform; root.SetParent(item, false); root.gameObject.AddComponent<Upright>(); float h = 0.8f + 0.7f * rarity, k = 1f / item.localScale.x;
            for (int i = 0; i < 2; i++) { var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.Destroy(q.GetComponent<Collider>()); q.transform.SetParent(root, false); q.transform.localRotation = Quaternion.Euler(0f, i * 90f, 0f); q.transform.localPosition = Vector3.up * h * 0.5f * k; q.transform.localScale = new Vector3(0.3f, h * 1.6f, 1f) * k; var r = q.GetComponent<MeshRenderer>(); r.sharedMaterial = Weather.SoftMaterial(new Color(c.r, c.g, c.b, 0.7f)); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            var l = root.gameObject.AddComponent<Light>(); l.type = LightType.Point; l.color = c; l.range = 2f + rarity * 0.4f; l.intensity = 1.2f * rarity; l.shadows = LightShadows.None;
        }

        Vector3 _from, _to; float _fly = 1f, _high; int _bounce; float _pull;
        void Update()
        {
            float dt = Time.unscaledDeltaTime; if (PauseMenu.Open) return; if (!_real && Camera.main != null) transform.rotation = Camera.main.transform.rotation; if (All.Count > 0 && All[0] == this) { var ms = UnityEngine.InputSystem.Mouse.current; Pointed = ms == null || Pad.Active ? (PlayerController.Instance != null && Pad.Active ? Nearest(PlayerController.Instance) : null) : Under(Camera.main, ms.position.ReadValue()); if (Pad.Use && !Hud.PanelOpen && Npc.Talking == null && PlayerController.Instance != null) Nearest(PlayerController.Instance)?.Take(); }
            if (_fly < 1f)
            {
                _fly = Mathf.Min(1f, _fly + dt / (_bounce == 0 ? 0.55f : 0.25f)); transform.position = Vector3.Lerp(_from, _to, _fly) + Vector3.up * _high * 4f * _fly * (1f - _fly);
                if (_fly >= 1f && _bounce++ == 0) { _fly = 0f; _from = _to; _high *= 0.22f; } return;
            }
            var pc = PlayerController.Instance; if (pc == null || !pc.Actor.Alive) return; var d = pc.transform.position + Vector3.up * 0.9f - transform.position; float far = d.WithY(0).magnitude; if (_mine && far > 4f) _mine = false; if (!_called && (!Settings.AutoLoot || _mine || far > 2.2f && _pull <= 0f || _fullAt > Time.time)) return;
            _pull += dt; transform.position += d.normalized * Mathf.Min(d.magnitude, (3f + _pull * 22f) * dt); if (d.magnitude > 0.6f) return;
            if (!pc.Bag.AddStack(Item)) { _fullAt = Time.time + 3f; _pull = 0f; _called = false; transform.position = _to; Hud.Toast("Backpack is full (I: mark and salvage)"); return; }
            PickedUp++; Juice.Pick(transform.position, BackpackUi.Rar[Item.Def.rarity], Item.Def.rarity); Sfx.Play("loot", transform.position, 0.7f); float up = Item.Def.Gear ? pc.Bag.Compare(Item) : 0f; Hud.Feed("+ " + Item.Name + (Item.Count > 1 ? " x" + Item.Count : "") + (up > 0f && Item.Def.lvl <= pc.Progress.Level ? "   (better!)" : ""), BackpackUi.Rar[Item.Def.rarity]); Destroy(gameObject);
        }
    }
}
