using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using kcp2k;
using Mirror;
using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>Where a player stands and what they do, twelve times a second (Mirror packs and unpacks it).</summary>
    public struct StepNote : NetworkMessage { public int Id; public string Name, Place, Weapon, Look; public Vector3 At; public float Yaw, Life; public int Blows; }
    public struct GoneNote : NetworkMessage { public int Id; }

    /// <summary>Play together on the home network, made with Mirror: you see each other walk and fight in the same place. Everybody keeps their own monsters, quests and treasure, so nobody can break another one's game. One player opens, the others join with the address; nothing listens before that.</summary>
    public sealed class Together : MonoBehaviour
    {
        public const ushort Port = 7788; public const int Seats = 7; static Together _i; static string _word = ""; public static string Word => _word; public static bool Hosting => NetworkServer.active; public static bool On => NetworkServer.active || NetworkClient.active; public static int Others => _i == null ? 0 : _i._seen.Count; public static int Blows;
        sealed class Other { public StepNote To; public float Heard; public GameObject Body; public CharacterVisual Look; public string Weapon = ""; public int Blows; }
        readonly Dictionary<int, Other> _seen = new Dictionary<int, Other>(); float _next; public static string MyName = "";

        static void Ready() { if (_i != null) return; var g = new GameObject("Together (Mirror)"); DontDestroyOnLoad(g); _i = g.AddComponent<Together>(); var k = g.AddComponent<KcpTransport>(); k.port = Port; Transport.active = k; Application.runInBackground = true; }
        /// <summary>The address the others type in.</summary>
        public static string Address() { try { using var s = new System.Net.Sockets.Socket(AddressFamily.InterNetwork, SocketType.Dgram, 0); s.Connect("10.255.255.255", 9); return ((IPEndPoint)s.LocalEndPoint).Address.ToString(); } catch { return "127.0.0.1"; } }

        public static void Host()
        {
            Stop(); Ready(); try { NetworkServer.Listen(Seats); } catch (System.Exception e) { _word = "Could not open: " + e.Message; Stop(); return; }
            NetworkServer.RegisterHandler<StepNote>((c, n) => { if (!Good(n)) return; n.Id = c.connectionId; _i.Heard(n); foreach (var o in NetworkServer.connections.Values) if (o != c) o.Send(n, Channels.Unreliable); }, false);
            NetworkServer.OnDisconnectedEvent = c => { _i.Gone(c.connectionId); NetworkServer.SendToAll(new GoneNote { Id = c.connectionId }); }; _word = "Open. The others join with " + Address();
        }
        public static void Join(string address)
        {
            Stop(); Ready(); address = address.Trim(); if (address == "") return; NetworkClient.RegisterHandler<StepNote>(n => { if (Good(n)) _i.Heard(n); }, false); NetworkClient.RegisterHandler<GoneNote>(n => _i.Gone(n.Id), false);
            NetworkClient.OnConnectedEvent = () => { _word = "Joined " + address; Hud.Toast(_word); }; NetworkClient.OnDisconnectedEvent = () => { _word = "Not connected"; _i.Clear(); }; _word = "Looking for " + address + " ..."; NetworkClient.Connect(address);
        }
        public static void Stop() { if (NetworkClient.active) { NetworkClient.Disconnect(); NetworkClient.Shutdown(); } if (NetworkServer.active) NetworkServer.Shutdown(); _word = ""; if (_i != null) _i.Clear(); }

        /// <summary>A note from outside is never trusted: sizes and numbers are checked before use.</summary>
        static bool Good(StepNote n) => n.Name != null && n.Name.Length <= 24 && n.Place != null && n.Place.Length <= 40 && n.Weapon is "" or "sword" or "axe" or "club" or "dagger" or "spear" && float.IsFinite(n.At.x + n.At.y + n.At.z + n.Yaw + n.Life) && n.At.sqrMagnitude < 4e6f;
        public static string Place => UnityEngine.SceneManagement.SceneManager.GetActiveScene().name + (Village.Current != null ? "" : ":" + CryptRoom.Depth);
        void Heard(StepNote n) { if (!_seen.TryGetValue(n.Id, out var o)) { if (_seen.Count > (Online.Playing ? 40 : Seats)) return; _seen[n.Id] = o = new Other { Blows = n.Blows }; Hud.Toast(n.Name + " is here"); } o.To = n; o.Heard = Time.unscaledTime; }
        static readonly Dictionary<string, int> _far = new Dictionary<string, int>();
        /// <summary>Somebody on the game server (Online.cs) stands here now.</summary>
        public static void Hear(string id, StepNote n) { Ready(); if (!_far.TryGetValue(id, out var k)) _far[id] = k = 100000 + _far.Count; if (!float.IsFinite(n.At.x + n.At.y + n.At.z + n.Yaw + n.Life) || n.Name == null || n.Name.Length > 40) return; n.Id = k; _i.Heard(n); }
        /// <summary>The others of the game server are gone, except these (null = all).</summary>
        public static void Only(HashSet<string> stay) { if (_i == null) return; foreach (var f in _far) if (stay == null || !stay.Contains(f.Key)) _i.Gone(f.Value); }
        void Gone(int id) { if (!_seen.TryGetValue(id, out var o)) return; if (o.Body != null) Destroy(o.Body); _seen.Remove(id); }
        void Clear() { foreach (var id in _seen.Keys.ToArray()) Gone(id); }

        void Update()
        {
            if (!On && !Online.Playing) return; var pc = PlayerController.Instance;
            if (On && pc != null && !Title.Open && Time.unscaledTime >= _next && (NetworkServer.active || NetworkClient.isConnected))
            {
                _next = Time.unscaledTime + 1f / 12f; var n = new StepNote { Id = 0, Name = MyName == "" ? "Traveller" : MyName, Place = Place, Weapon = pc.Bag.Weapon?.Def?.@class ?? "", Look = HeroLook.Key, At = pc.transform.position, Yaw = pc.transform.eulerAngles.y, Life = pc.Actor.Health.Health / Mathf.Max(1f, pc.Actor.Health.Max), Blows = Blows };
                if (NetworkServer.active) NetworkServer.SendToAll(n, Channels.Unreliable); else NetworkClient.Send(n, Channels.Unreliable);
            }
            foreach (var id in _seen.Keys.ToArray())
            {
                var o = _seen[id]; if (Time.unscaledTime - o.Heard > 6f) { Gone(id); continue; } if (o.To.Place != Place) { if (o.Body != null) Destroy(o.Body); o.Body = null; continue; }
                if (o.Body == null) { o.Body = new GameObject("Friend " + o.To.Name); o.Body.transform.SetPositionAndRotation(o.To.At, Quaternion.Euler(0, o.To.Yaw, 0)); var b = new GameObject("Body").transform; b.SetParent(o.Body.transform, false); o.Look = HeroLook.Make(b, o.To.Look ?? ""); o.Weapon = ""; Efk.Play("v16/Aura01", o.To.At, 0.4f); }
                var was = o.Body.transform.position; float dt = Mathf.Max(Time.deltaTime, 1e-4f); var now = (o.To.At - was).sqrMagnitude > 36f ? o.To.At : Vector3.Lerp(was, o.To.At, 1f - Mathf.Exp(-12f * dt)); o.Body.transform.SetPositionAndRotation(now, Quaternion.Slerp(o.Body.transform.rotation, Quaternion.Euler(0, o.To.Yaw, 0), 1f - Mathf.Exp(-14f * dt)));
                if (o.Look == null) continue; o.Look.Stepping((now - was) / dt); o.Look.Dead(o.To.Life <= 0f); if (o.Weapon != o.To.Weapon) { o.Weapon = o.To.Weapon; o.Look.Wield(o.Weapon == "" ? null : o.Weapon, new Color(0.6f, 0.8f, 1f), 1, 76f); } if (o.Blows != o.To.Blows) { o.Blows = o.To.Blows; o.Look.Swing(o.Blows % 3, 0.2f); }
            }
        }
        static GUIStyle _tag;
        void OnGUI()
        {
            if (!On && !Online.Playing || Camera.main == null || PauseMenu.Open) return; _tag ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 14, fontStyle = FontStyle.Bold, richText = false };
            foreach (var o in _seen.Values) { if (o.Body == null) continue; var p = Camera.main.WorldToScreenPoint(o.Body.transform.position + Vector3.up * 2.25f); if (p.z < 0) continue; var r = new Rect(p.x - 90, Screen.height - p.y - 12, 180, 22); _tag.normal.textColor = Color.black; GUI.Label(new Rect(r.x + 1, r.y + 1, r.width, r.height), o.To.Name, _tag); _tag.normal.textColor = new Color(0.65f, 0.85f, 1f); GUI.Label(r, o.To.Name, _tag); }
        }
        void OnDestroy() { if (_i == this) { Stop(); _i = null; } }
        void OnApplicationQuit() => Stop();
    }
}
