using System.Collections.Generic;
using System.Linq;
using TypeO.Core;
using UnityEngine;

namespace TypeO
{


    /// <summary>
    /// Flying: a window with the places, the ship comes, the hero steps aboard, the ship climbs, flies a wide bow over the realm with a flat camera, and lands. Space = land at once. Other maps are reached when you have been there on foot.
    /// </summary>
    public sealed class Flight : MonoBehaviour
    {
        public static readonly (string id, string name, string text, string map, int price)[] Stops =
        {
            ("bridge", "The Sky Bridge", "Behind the station, at the end of the long bridge.", "Village", 15), ("farm", "The Farmland", "Between the mill and the moon house.", "Village", 15), ("castle", "The Castle Ward", "Under the towers of the king.", "Village", 15),
            ("tour", "A round over the realm", "Castle, farmland, valley and back. For no reason at all.", "Village", 40), ("fortress", "Cinderhold", "Over the smoke. Only for those who have been there.", "Fortress", 60), ("jungle", "The Drowned Green", "Far down the river. Only for those who have been there.", "Jungle", 60)
        };
        public static (string id, string name, string text, string map, int price) Of(string id) => Stops.First(s => s.id == id); static Flight _i; static FlightStop _from; public static bool On => _i != null; public static int Flown; public static float SkipTo = -1f;
        public static bool Knows(string id) => id == "tour" || (id is "fortress" or "jungle" ? Ways.Known(Of(id).map) : LootChest.Taken.Contains("fly_" + id)); public static int Known => Stops.Count(s => s.id != "tour" && Knows(s.id)); public static Vector3? Home { get { var s = FlightStop.Get("bridge"); return s != null ? s.transform.position : null; } }
        public static void Show(FlightStop s) { _from = s; FarmUi.Show("fly"); }

        // ---------------------------------------------------------------- the window (drawn by FarmUi)
        public static bool Window(Rect w, PlayerController pc)
        {
            bool storm = Year.Here && Ambience.Now == Ambience.Sky.Storm; UiText.Label(new Rect(w.x + 30, w.y + 80, w.width - 60, 48), storm ? "\"In this wind? The swan has a wooden neck, I have not. Come back when the storm is over.\"" : "\"Hold on to the rail, not to me. The swan knows the way. She has only been wrong twice.\"", Kit.Text);
            for (int i = 0; i < Stops.Length; i++)
            {
                var s = Stops[i]; var r = new Rect(w.x + 30 + i % 2 * 494, w.y + 136 + i / 2 * 128, 484, 118); bool here = _from != null && s.id == _from.Id, known = Knows(s.id), can = !here && known && !storm && pc.Bag.Ashes >= s.price; Kit.Fill(r, new Color(0.04f, 0.03f, 0.026f, 0.88f)); Kit.Fill(new Rect(r.x, r.y, 4, r.height), here ? Kit.Gold : known ? new Color(0.45f, 0.75f, 1f) : new Color(0.3f, 0.26f, 0.22f)); var keep = Kit.Head.normal.textColor; Kit.Head.normal.textColor = known ? Kit.Gold : new Color(0.55f, 0.5f, 0.42f); UiText.Label(new Rect(r.x + 18, r.y + 8, 330, 30), known ? s.name : "Not found yet", Kit.Head); Kit.Head.normal.textColor = keep; UiText.Label(new Rect(r.x + 18, r.y + 44, 440, 44), s.text, Kit.Dim); UiText.Label(new Rect(r.x + 300, r.y + 12, 168, 22), $"{s.price} ashes", Kit.Right);
                if (Kit.Button(new Rect(r.xMax - 168, r.yMax - 42, 154, 34), here ? "You are here" : "Fly there", can)) { pc.Bag.Ashes -= s.price; pc.Bag.Touch(); FarmUi.Hide(); Go(_from, s.id); return true; }
            }
            return false;
        }

        // ---------------------------------------------------------------- the flight
        FlightStop _a, _b; string _to; AirShip _ship; PlayerController _pc; CharacterController _cc; int _phase; float _t, _all; readonly List<Vector3> _way = new List<Vector3>(); Vector3 _start; Quaternion _face; float _sway; Vector3 _last;
        public static bool Go(FlightStop from, string to)
        {
            var pc = PlayerController.Instance; if (pc == null || On || from == null || AirShip.Now == null) return false; AutoRun.Stop(""); var f = _i = new GameObject("Flight").AddComponent<Flight>(); f._a = from; f._to = to; f._b = FlightStop.Get(to == "tour" ? from.Id : to); f._pc = pc; f._cc = pc.GetComponent<CharacterController>(); f._ship = AirShip.Now; f._start = pc.transform.position; Flown++; SkipTo = -1f;
            // the ship lies somewhere else: it comes down from above first
            bool here = (f._ship.transform.position - from.Berth.position).sqrMagnitude < 4f; f._phase = here ? 1 : 0; if (!here) { f._ship.transform.SetPositionAndRotation(from.Berth.position + Vector3.up * 34f, from.Berth.rotation); Hud.Toast("The airship is coming down"); } pc.Halt(); pc.enabled = false; f._cc.enabled = false; pc.Visual?.Stepping(Vector3.zero); Sfx.Play("bell_station", from.transform.position, 0.6f); return true;
        }
        Vector3 Deck => _ship.transform.TransformPoint(new Vector3(0, 0.05f, -0.9f));
        void Plan()
        {
            var a = _a.Berth.position; _way.Clear(); _way.Add(a); _way.Add(a + Vector3.up * 9f); if (_b == null) { _way.Add(a + new Vector3(34f, 24f, 34f)); _way.Add(a + new Vector3(90f, 34f, 96f)); _way.Add(a + new Vector3(150f, 40f, 170f)); return; } var b = _b.Berth.position; float high = Mathf.Max(a.y, b.y) + 21f;
            if (_to == "tour") foreach (var p in new[] { new Vector3(-6, 0, -6), new Vector3(-48, 0, -70), new Vector3(20, 0, -96), new Vector3(66, 0, -52), new Vector3(60, 0, 10) }) _way.Add(p + Vector3.up * high); else { var d = b - a; var side = Vector3.Cross(Vector3.up, d.normalized) * Mathf.Min(16f, d.magnitude * 0.12f); foreach (float k in new[] { 0.22f, 0.5f, 0.78f }) _way.Add(Vector3.Lerp(a, b, k).WithY(high + 4f * Mathf.Sin(k * Mathf.PI)) + side * Mathf.Sin(k * Mathf.PI)); }
            _way.Add(b + Vector3.up * 10f); _way.Add(b);
        }
        Vector3 At(float u) { int n = _way.Count - 1; float x = Mathf.Clamp01(u) * n; int i = Mathf.Min((int)x, n - 1); float k = x - i; Vector3 P(int j) => _way[Mathf.Clamp(j, 0, n)]; var p0 = P(i - 1); var p1 = P(i); var p2 = P(i + 1); var p3 = P(i + 2); return 0.5f * (2f * p1 + (p2 - p0) * k + (2f * p0 - 5f * p1 + 4f * p2 - p3) * k * k + (3f * p1 - p0 - 3f * p2 + p3) * k * k * k); }
        void LateUpdate()
        {
            if (_ship == null || _pc == null) { Destroy(gameObject); return; } float dt = Time.deltaTime; _t += dt; var kb = UnityEngine.InputSystem.Keyboard.current; bool skip = kb != null && kb.spaceKey.wasPressedThisFrame || Pad.Use || SkipTo > 0f;
            if (_phase == 0) { float k = Mathf.SmoothStep(0, 1, _t / 4.5f); _ship.transform.position = _a.Berth.position + Vector3.up * 34f * (1f - k); _ship.Beat = 1f - k * 0.7f; _ship.Heat = k > 0.6f ? 0.7f : 0f; if (_t >= 4.5f || skip) { _t = 0f; _phase = 1; } return; }
            if (_phase == 1)   // step aboard
            {
                CameraRig.Scenic(24f, 1.55f, 40f); float k = Mathf.Clamp01(_t / 1.8f); var to = Deck; _pc.transform.position = Vector3.Lerp(_start, to, k) + Vector3.up * 0.5f * Mathf.Sin(k * Mathf.PI); var d = (to - _start).WithY(0); if (d.sqrMagnitude > 0.1f) _pc.transform.rotation = Quaternion.LookRotation(d); _pc.Visual?.Stepping(k < 1f ? d / 1.8f : Vector3.zero); if (k < 1f) return; _pc.Visual?.Stepping(Vector3.zero); Plan(); float len = 0f; for (int i = 1; i < _way.Count; i++) len += (_way[i] - _way[i - 1]).magnitude; _all = Mathf.Clamp(len / 10.5f, 9f, 60f); _t = 0f; _phase = 2; _last = _ship.transform.position; Sfx.Play("train_steam", _last, 0.6f, 0.8f); return;
            }
            float u = Mathf.Clamp01(_t / _all); if (SkipTo > 0f) { _t = Mathf.Max(_t, SkipTo * _all); SkipTo = -1f; } else if (skip && u > 0.05f && u < 0.86f) _t = _all * 0.86f; u = Mathf.Clamp01(_t / _all); float e = u * u * (3f - 2f * u); e = Mathf.Lerp(u, e, 0.75f); var p = At(e); var v = (p - _last) / Mathf.Max(dt, 0.0001f); _last = p; var flat = v.WithY(0);
            if (flat.magnitude > 1.5f) { var want = Quaternion.LookRotation(flat); float turn = Mathf.DeltaAngle(_ship.transform.eulerAngles.y, want.eulerAngles.y); _sway = Mathf.Lerp(_sway, Mathf.Clamp(-turn * 0.35f, -9f, 9f), dt * 2f); _face = Quaternion.RotateTowards(Quaternion.Euler(0, _ship.transform.eulerAngles.y, 0), want, 42f * dt); } else { _sway = Mathf.Lerp(_sway, 0, dt * 2f); _face = Quaternion.Euler(0, _ship.transform.eulerAngles.y, 0); } if (_b != null && u > 0.86f) _face = Quaternion.RotateTowards(_face, _b.Berth.rotation, 60f * dt);
            _ship.transform.SetPositionAndRotation(p + Vector3.up * 0.12f * Mathf.Sin(Time.time * 1.1f) * Mathf.Sin(u * Mathf.PI), _face * Quaternion.Euler(1.6f * Mathf.Sin(Time.time * 0.8f), 0, _sway)); _ship.Beat = Mathf.MoveTowards(_ship.Beat, u > 0.93f ? 0.12f : 0.75f, dt * 0.6f); _ship.Heat = Mathf.MoveTowards(_ship.Heat, v.y > 0.6f ? 1f : 0.1f, dt * 2f); CameraRig.Scenic(Mathf.Lerp(30f, 20f, Mathf.Sin(u * Mathf.PI)), Mathf.Lerp(1.5f, 2.1f, Mathf.Sin(u * Mathf.PI)), 42f);
            _pc.transform.SetPositionAndRotation(Deck, _face); if (_t < _all) { if (_b == null && u > 0.82f) { Tidy(false); Session.Travel(Of(_to).map); } return; } Tidy(true);
        }
        void Tidy(bool land)
        {
            CameraRig.Scenic(0f, 1f, 0f); if (_ship != null) { _ship.Heat = 0f; _ship.Beat = 0.12f; if (_b != null) _ship.transform.SetPositionAndRotation(_b.Berth.position, _b.Berth.rotation); } _cc.enabled = true; _pc.enabled = true; if (land && _b != null) { _pc.Teleport(_b.Land.position); _pc.FaceTo(_b.Land.forward); LootChest.Taken.Add("fly_" + _b.Id); Hud.Toast(Of(_b.Id).name); Sfx.Play("bell_station", _b.transform.position, 0.6f, 1.1f); } if (_i == this) _i = null; Destroy(gameObject);
        }
        void OnDestroy() { if (_i == this) { _i = null; CameraRig.Scenic(0f, 1f, 0f); } }
        void OnGUI() { if (_phase != 2 || PauseMenu.Open) return; float s = Screen.height / 900f; var st = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = (int)(18 * s), normal = { textColor = new Color(0.96f, 0.91f, 0.8f) } }; UiText.Label(new Rect(0, Screen.height - 70 * s, Screen.width, 30 * s), $"To {Of(_to).name}     Space: land now", st); }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Clear() { _i = null; _from = null; }
    }
}
