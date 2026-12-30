using System.Collections.Generic;
using System.Linq;
using TypeO.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TypeO
{
    /// <summary>
    /// Decorating a rented floor (key B there). Choose a thing below, it follows the mouse; click puts it down. R or the wheel turns it by 15 degrees, G = grid on or off, F = free placing (things may touch, any height with Page Up and Down).
    /// A click on something that stands there picks it up again, the right button puts it into the store. Also the window with all floors that are to let.
    /// </summary>
    public sealed class HomeEdit : MonoBehaviour
    {
        public static bool On { get; private set; } static HomeEdit _i; static RentFloor _f; public static string Holding = ""; public static float Yaw, Lift; public static bool Grid = true, Free; static int _group, _page, _side; static string _msg = ""; static float _msgAt = -9f; GameObject _ghost; LineRenderer _box; static HomeBook.Item _at = new HomeBook.Item(); static bool _ok, _in; static Rect _bar, _right; Vector2 _down;
        void Awake() { _i = this; FarmUi.Extra["lets"] = (new Rect(200, 70, 1200, 760), "Rooms to let", Lets); }
        static void Note(string s) { _msg = s; _msgAt = Time.unscaledTime; } static void L(float x, float y, float w, string t, GUIStyle st, Color? c = null, int size = 0) => FarmUi.Write(x, y, w, t, st, c, size);
        static readonly Color Good = new Color(0.62f, 0.95f, 0.45f), Bad = new Color(1f, 0.42f, 0.3f);

        public static bool Begin(RentFloor f) { if (f == null || f.Lease == null || f.Lease.Shut || !f.Here) return false; _f = f; On = true; Holding = ""; FarmUi.Hide(); Sfx.Play("ui", Vector3.zero, 0.6f); return true; }
        public static void End() { if (!On) return; if (Holding != "") { HomeBook.Put(Holding, 1); } On = false; Holding = ""; _i.Drop(); _f?.Refresh(); if (_f != null && _f.Lease != null) Hud.Toast($"Comfort {_f.Lease.Comfort}. Come home and you are rested."); }
        void Drop() { if (_ghost != null) Destroy(_ghost); _ghost = null; if (_box != null) _box.enabled = false; }
        /// <summary>Takes one piece in the hand (out of the store, or bought).</summary>
        public static bool Take(string id) { if (Holding != "") HomeBook.Put(Holding, 1); Holding = ""; _i.Drop(); if (!HomeBook.Get(id)) { Note("Not enough ashes."); return false; } Holding = id; Lift = 0f; return true; }

        /// <summary>Where the thing would stand for this point on the floor (house measures), and whether it may.</summary>
        public static bool Fit(RentFloor f, string id, float x, float z, float yaw, HomeBook.Item to)
        {
            var d = DecorSet.Get(id); if (d == null) return false; float k = f.Home.transform.lossyScale.x, W = RentFloor.Wide - 0.17f, D = f.Half - 0.17f; if (Grid && !Free) { x = Mathf.Round(x * 4f) / 4f; z = Mathf.Round(z * 4f) / 4f; } float y = Mathf.Max(0f, Lift); to.Id = id;
            if (d.Kind == "wall")
            {   // slides along the nearest wall, its back to it
                float gx = W - Mathf.Abs(x), gz = D - Mathf.Abs(z); if (gx < gz) { yaw = x > 0 ? 270f : 90f; x = Mathf.Sign(x) * (W - d.Size.z / 2f / k); } else { yaw = z > 0 ? 180f : 0f; z = Mathf.Sign(z) * (D - d.Size.z / 2f / k); } y = 1.05f + Lift; if (d.Size.y / k > 1.7f) y = 0.5f + Lift;
            }
            var q = Quaternion.Euler(0, yaw, 0); float hx = (Mathf.Abs((q * Vector3.right).x) * d.Size.x + Mathf.Abs((q * Vector3.forward).x) * d.Size.z) / 2f / k, hz = (Mathf.Abs((q * Vector3.right).z) * d.Size.x + Mathf.Abs((q * Vector3.forward).z) * d.Size.z) / 2f / k; if (hx > W || hz > D) return false; x = Mathf.Clamp(x, -W + hx, W - hx); z = Mathf.Clamp(z, -D + hz, D - hz);
            bool ok = d.Kind == "wall" || !(x + hx > RentFloor.HoleX - 0.05f && Mathf.Abs(z) < RentFloor.HoleZ + hz + 0.05f);   // nothing on the stairs
            if (d.Kind == "small" && Lift <= 0f) { var from = f.World(x, z, 1.9f); foreach (var h in Physics.RaycastAll(from, Vector3.down, 2.4f * k)) if (h.collider.transform.IsChildOf(f.Box) && (_i == null || _i._ghost == null || !h.collider.transform.IsChildOf(_i._ghost.transform))) y = Mathf.Max(y, f.Local(h.point).y); }
            to.X = x; to.Y = y; to.Z = z; to.Yaw = Mathf.Repeat(yaw, 360f); if (!ok || Free || d.Kind == "rug") return ok;
            // may not stand in something else
            var mid = f.World(x, z, y) + f.Home.transform.rotation * q * new Vector3(d.Middle.x, 0, d.Middle.z) + Vector3.up * (d.Size.y / 2f + 0.02f); foreach (var c in Physics.OverlapBox(mid, new Vector3(d.Size.x * 0.46f, Mathf.Max(0.01f, d.Size.y * 0.47f), d.Size.z * 0.46f), f.Home.transform.rotation * q)) { if (!c.transform.IsChildOf(f.Box) || _i != null && _i._ghost != null && c.transform.IsChildOf(_i._ghost.transform)) continue; var other = DecorSet.Get(c.gameObject.name.Replace("Home ", "")); if (other != null && other.Kind == "rug") continue; return false; }
            return true;
        }
        public static bool Place(RentFloor f, string id, float x, float z, float yaw) { var o = new HomeBook.Item(); if (!Fit(f, id, x, z, yaw, o)) return false; f.Lease.Things.Add(o); f.Make(o); return true; }

        void Update()
        {
            var kb = Keyboard.current; var ms = Mouse.current; var pc = PlayerController.Instance; if (kb == null || pc == null || Title.Open || PauseMenu.Open) return; var here = RentFloor.Now;
            if (kb.bKey.wasPressedThisFrame && !Pad.Typing && Npc.Talking == null && Remnant.Open == null) { if (On) { End(); return; } if (here != null && !Hud.PanelOpen) { if (here.Lease == null || here.Lease.Shut) FarmUi.Show("lets"); else Begin(here); return; } }
            if (!On) return; if (here != _f || _f.Lease == null || Hud.PanelOpen) { End(); return; } if (kb.gKey.wasPressedThisFrame) Grid = !Grid; if (kb.fKey.wasPressedThisFrame) Free = !Free; if (kb.pageUpKey.wasPressedThisFrame) Lift = Mathf.Min(2.2f, Lift + 0.1f); if (kb.pageDownKey.wasPressedThisFrame) Lift = Mathf.Max(-0.8f, Lift - 0.1f);
            if (kb.rKey.wasPressedThisFrame) Yaw += kb.shiftKey.isPressed ? -15f : 15f; if (ms == null || Camera.main == null) return; var m = ms.position.ReadValue(); bool over = Over(m); float wheel = ms.scroll.ReadValue().y; if (Holding != "" && !over && Mathf.Abs(wheel) > 0.1f) Yaw += wheel > 0 ? 15f : -15f;
            var ray = Camera.main.ScreenPointToRay(m); var plane = new Plane(Vector3.up, _f.World(0, 0)); _in = plane.Raycast(ray, out float t); if (!_in) return; var p = _f.Local(ray.GetPoint(t)); bool click = ms.leftButton.wasPressedThisFrame && !over, right = ms.rightButton.wasPressedThisFrame && !over;
            if (Holding != "")
            {
                if (_ghost == null) { var d = DecorSet.Get(Holding); _ghost = Instantiate(d.Prefab, _f.Box); foreach (var c in _ghost.GetComponentsInChildren<Collider>()) c.enabled = false; } _ok = Fit(_f, Holding, p.x, p.z, Yaw, _at); _f.Set(_ghost, _at); Outline(_ghost, DecorSet.Get(Holding), _ok);
                if (right) { HomeBook.Put(Holding, 1); Holding = ""; Drop(); return; } if (!click) return; if (!_ok) { Note("Not here: something is in the way."); Sfx.Play("ui", Vector3.zero, 0.6f, 0.6f); return; }
                string id = Holding; var o = new HomeBook.Item { Id = _at.Id, X = _at.X, Y = _at.Y, Z = _at.Z, Yaw = _at.Yaw }; _f.Lease.Things.Add(o); _f.Make(o); Sfx.Play("wood_hit", _ghost.transform.position, 0.6f); Drop(); Holding = ""; if (kb.shiftKey.isPressed && HomeBook.Get(id)) Holding = id; return;   // shift = another one of the same
            }
            if (!click && !right) return; int hit = -1; float near = 1e9f; for (int i = 0; i < _f.Placed.Count; i++) { var g = _f.Placed[i]; var c = g != null ? g.GetComponent<BoxCollider>() : null; if (c == null) continue; var a = c.transform.InverseTransformPoint(ray.origin); var b = c.transform.InverseTransformDirection(ray.direction); if (new Bounds(c.center, c.size + Vector3.one * 0.05f).IntersectRay(new Ray(a, b), out float far) && far < near) { near = far; hit = i; } }
            if (hit < 0) return; var thing = _f.Lease.Things[hit]; _f.Lease.Things.RemoveAt(hit); Destroy(_f.Placed[hit]); _f.Placed.RemoveAt(hit); if (right) { HomeBook.Put(thing.Id, 1); Note("Into the store."); } else { Holding = thing.Id; Yaw = thing.Yaw; Lift = 0f; } Sfx.Play("ui", Vector3.zero, 0.5f);
        }
        void Outline(GameObject g, DecorSet.Thing d, bool ok)
        {
            if (_box == null) { _box = new GameObject("Outline").AddComponent<LineRenderer>(); _box.transform.SetParent(transform); _box.sharedMaterial = Weather.SoftMaterial(Color.white); _box.widthMultiplier = 0.07f; _box.loop = true; _box.positionCount = 4; _box.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            _box.enabled = true; _box.startColor = _box.endColor = ok ? Good : Bad; for (int i = 0; i < 4; i++) _box.SetPosition(i, g.transform.TransformPoint(new Vector3(d.Middle.x + (i is 0 or 3 ? -1 : 1) * d.Size.x / 2f, 0.04f, d.Middle.z + (i < 2 ? -1 : 1) * d.Size.z / 2f)));
        }
        static bool Over(Vector2 m) { var g = new Vector2(m.x, Screen.height - m.y); return _bar.Contains(g) || _right.Contains(g); }
        static Rect Px(Rect r) { var a = GUI.matrix.MultiplyPoint(new Vector3(r.x, r.y)); var b = GUI.matrix.MultiplyPoint(new Vector3(r.xMax, r.yMax)); return Rect.MinMaxRect(a.x, a.y, b.x, b.y); }

        // ------------------------------------------------------------------ the bar while decorating, and the small plate in a room that is to let
        void OnGUI()
        {
            var pc = PlayerController.Instance; if (pc == null || Title.Open || PauseMenu.Open) return; var here = RentFloor.Now;
            if (!On) { if (here == null || Hud.PanelOpen || Npc.Talking != null || Remnant.Open != null) return; var k0 = Kit.Begin(0f); var r = new Rect(560, 704, 480, 40); Kit.Fill(r, new Color(0.04f, 0.03f, 0.026f, 0.82f)); L(r.x, r.y + 10, r.width, here.Lease == null ? $"This floor is to let: {here.Rent} ashes a day   (B)" : here.Lease.Shut ? $"Shut: {HomeBook.Debt(here.Lease, here)} ashes to pay   (B)" : $"Your home, comfort {here.Lease.Comfort}.   Decorate   (B)", Kit.Mid, Kit.Gold, 17); Kit.End(k0); return; }
            GUI.depth = -6; var keep = Kit.Begin(0f); var set = DecorSet.All; var w = new Rect(20, 662, 1330, 226); _bar = Px(w); Kit.Window(w, null, false); for (int i = 0; i < DecorSet.Groups.Length; i++) { var r = new Rect(w.x + 14 + i * 122, w.y + 12, 118, 30); if (Kit.Button(r, DecorSet.Groups[i])) { _group = i; _page = 0; } if (_group == i) Kit.Fill(new Rect(r.x + 3, r.yMax - 2, r.width - 6, 2), Kit.Gold); }
            L(w.xMax - 210, w.y + 18, 190, $"{pc.Bag.Ashes:N0} ashes", Kit.Right, Kit.Gold); var list = set.Things.Where(t => t.Group == DecorSet.Groups[_group]).ToList(); const int Per = 10; int pages = Mathf.Max(1, (list.Count + Per - 1) / Per); _page = Mathf.Clamp(_page, 0, pages - 1);
            for (int i = 0; i < Per && _page * Per + i < list.Count; i++)
            {
                var t = list[_page * Per + i]; var r = new Rect(w.x + 14 + i * 122, w.y + 50, 118, 136); bool hot = r.Contains(Pad.Mouse), on = Holding == t.Id; int have = HomeBook.Have(t.Id); bool can = have > 0 || pc.Bag.Ashes >= t.Price; Kit.Fill(r, on ? new Color(0.24f, 0.15f, 0.06f, 0.95f) : hot ? new Color(0.14f, 0.1f, 0.06f, 0.95f) : new Color(0.03f, 0.024f, 0.02f, 0.9f)); if (t.Icon != null) UiArt.Draw(new Rect(r.x + 14, r.y + 4, 90, 90), t.Icon, new Color(1, 1, 1, can ? 1f : 0.35f)); L(r.x + 4, r.y + 94, 110, t.Name, Kit.Mid, Kit.Bone, t.Name.Length > 17 ? 11 : 13); L(r.x, r.y + 112, r.width, have > 0 ? $"{have} in store" : $"{t.Price} ashes", Kit.Mid, have > 0 ? Good : can ? Kit.Gold : Bad, 13); if (have > 0 && Kit.Button(new Rect(r.xMax - 36, r.y + 3, 33, 22), "sell")) { HomeBook.Sell(t.Id); Sfx.Play("coin_water", Vector3.zero, 0.6f); } else if (can && Pad.Hit(r)) Take(t.Id);
            }
            if (Kit.Button(new Rect(w.xMax - 92, w.y + 50, 78, 64), "Next", pages > 1)) _page = (_page + 1) % pages; if (Kit.Button(new Rect(w.xMax - 92, w.y + 122, 78, 64), "Done (B)")) { Kit.End(keep); End(); return; }
            L(w.x + 16, w.y + 197, 1290, Time.unscaledTime - _msgAt < 3f ? _msg : $"Click: put down or pick up     Right click: into the store     R or wheel: turn     Shift: one more     G: grid {(Grid ? "on" : "off")}     F: free {(Free ? "on" : "off")}     Page Up/Down: height", Kit.Dim, Time.unscaledTime - _msgAt < 3f ? Kit.Gold : Kit.Soft, 14);
            // floor, walls, light
            var s = new Rect(1364, 560, 220, 328); _right = Px(s); Kit.Window(s, null, false); string[] tabs = { "Floor", "Walls", "Light" }; for (int i = 0; i < 3; i++) { var r = new Rect(s.x + 12 + i * 66, s.y + 12, 63, 28); if (Kit.Button(r, tabs[i])) _side = i; if (_side == i) Kit.Fill(new Rect(r.x + 3, r.yMax - 2, r.width - 6, 2), Kit.Gold); } var le = _f.Lease; float y = s.y + 48;
            if (_side == 2) for (int i = 0; i < HomeBook.Lights.Length; i++) { var (n, c, _) = HomeBook.Lights[i]; var r = new Rect(s.x + 12, y, 196, 30); y += 33; if (Row(r, n, c, le.Light == i, "")) { le.Light = i; _f.Refresh(); } }
            else { var ps = _side == 0 ? set.Floors : set.Walls; string cur = _side == 0 ? le.Floor : le.Wall; { var r = new Rect(s.x + 12, y, 196, 30); y += 33; if (Row(r, "As it was", new Color(0.5f, 0.4f, 0.3f), cur == "", "")) { if (_side == 0) le.Floor = ""; else le.Wall = ""; _f.Refresh(); } } foreach (var q in ps) { var r = new Rect(s.x + 12, y, 196, 30); y += 33; if (Row(r, q.Name, q.Show, cur == q.Id, q.Price.ToString()) && cur != q.Id) { if (pc.Bag.Ashes < q.Price) { Note("Not enough ashes."); continue; } pc.Bag.Ashes -= q.Price; pc.Bag.Touch(); if (_side == 0) le.Floor = q.Id; else le.Wall = q.Id; _f.Refresh(); Drop(); } } }
            Kit.End(keep);
        }
        static bool Row(Rect r, string n, Color c, bool on, string price) { bool hot = r.Contains(Pad.Mouse); Kit.Fill(r, on ? new Color(0.24f, 0.15f, 0.06f, 0.95f) : hot ? new Color(0.14f, 0.1f, 0.06f, 0.95f) : new Color(0.03f, 0.024f, 0.02f, 0.9f)); Kit.Fill(new Rect(r.x + 5, r.y + 5, 20, 20), c); L(r.x + 32, r.y + 6, 120, n, Kit.Dim, on ? Color.white : Kit.Bone, 14); if (price != "") L(r.x + 120, r.y + 6, 70, price, Kit.Right, Kit.Gold, 13); return Pad.Hit(r); }

        // ------------------------------------------------------------------ all floors to let
        static bool Lets(Rect w, PlayerController pc)
        {
            L(w.x + 30, w.y + 76, 1100, "A floor of your own: empty, warm and dry. The rent is paid every day. Fill it as you like: many different things make a home, and who sleeps well is hard to kill.", Kit.Text, Kit.Bone, 16); int i = 0; bool close = false; foreach (var f in RentFloor.All.OrderBy(q => q.Rent))
            {
                var r = new Rect(w.x + 28 + i % 2 * 576, w.y + 134 + i / 2 * 104, 566, 96); i++; var l = f.Lease; Kit.Fill(r, l != null ? new Color(0.16f, 0.11f, 0.05f, 0.95f) : new Color(0.04f, 0.03f, 0.026f, 0.88f)); Kit.Fill(new Rect(r.x, r.y, 3, r.height), l != null ? Kit.Gold : Kit.Bronze); L(r.x + 16, r.y + 8, 350, f.Title, Kit.Text, Kit.Gold, 17); float m2 = f.Home.Size.x * f.Home.Size.y * 1.44f; L(r.x + 16, r.y + 34, 350, $"{(f.Floor == 2 ? "Top floor" : "First floor")}, {m2:0} square metres, {f.Rent} ashes a day", Kit.Dim, null, 14); L(r.x + 16, r.y + 58, 350, l == null ? "To let" : l.Shut ? $"Shut: {HomeBook.Debt(l, f)} ashes to pay" : $"Yours. {l.Things.Count} things, comfort {l.Comfort}", Kit.Dim, l == null ? Good : l.Shut ? Bad : Kit.Bone, 15);
                if (l == null) { if (Kit.Button(new Rect(r.xMax - 176, r.y + 10, 162, 34), $"Rent: {f.Rent} a day", pc.Bag.Ashes >= f.Rent)) { if (HomeBook.Rent(f)) Note($"{f.Title} is yours. Go there and press B."); } } else if (l.Shut) { if (Kit.Button(new Rect(r.xMax - 176, r.y + 10, 162, 34), "Pay the rent", pc.Bag.Ashes >= HomeBook.Debt(l, f))) HomeBook.PayDebt(f); } else if (f.Here) { if (Kit.Button(new Rect(r.xMax - 176, r.y + 10, 162, 34), "Decorate")) { close = true; Begin(f); return false; } } else if (Kit.Button(new Rect(r.xMax - 176, r.y + 10, 162, 34), "Give it back")) { HomeBook.Leave(f); Note("Given back. Your things lie in the store."); }
                if (Kit.Button(new Rect(r.xMax - 176, r.y + 52, 162, 34), "Show me the way")) { Guide.SetPin(f.World(-1f, 0f), f.Title); Hud.Toast("Marked: " + f.Title); close = true; }
            }
            if (Time.unscaledTime - _msgAt < 4f) L(w.x + 30, w.yMax - 56, 800, _msg, Kit.Text, Kit.Gold); return close;
        }
    }
}
