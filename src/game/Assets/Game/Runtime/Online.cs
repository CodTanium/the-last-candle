using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>
    /// Playing online (server: homepage/server). Log in over HTTP and get a token, then one open line (WebSocket) to the game server:
    /// heroes, the save of the hero, and where the other players stand. While a hero is played online, Session saves here and never into the file of the offline hero.
    /// The words that go over the line stand in homepage/server/src/hub.js.
    /// </summary>
    public sealed class Online : MonoBehaviour
    {
        [Serializable] public sealed class HeroRow { public string id = "", name = "", calling = "", look = "0,0,0,1", map = ""; public int level = 1, played; }
        [Serializable] sealed class Seen { public string Id = "", Name = "", Look = "", Weapon = ""; public int Level, Blows; public float X, Y, Z, Yaw, Life; }
        [Serializable] sealed class In { public string t = "", name = "", message = "", save = ""; public int code; public HeroRow hero; public HeroRow[] heroes; public Seen[] list; }
        [Serializable] sealed class Say { public string t = "", token = "", id = "", name = "", calling = "", look = "", text = ""; }
        [Serializable] sealed class Step { public string t = "step", place = "", weapon = ""; public float x, y, z, yaw, life; public int blows; }
        [Serializable] sealed class Login { public string login = "", password = ""; }
        [Serializable] sealed class Answer { public string token = "", name = "", error = ""; }

        public static Online I { get; private set; }
        public static string Word { get; private set; } = ""; public static bool Bad { get; private set; }
        /// <summary>Logged in and the line is open.</summary>
        public static bool In_ => I != null && I._welcome && I.Line;
        public static bool Busy => I != null && I._busy; public static string Account => I?._account ?? "";
        public static readonly List<HeroRow> Heroes = new List<HeroRow>();
        /// <summary>The hero that is played online right now (null = the game is offline).</summary>
        public static HeroRow Hero { get; private set; } public static bool Playing => Hero != null;
        public static float SavedAt { get; private set; } = -1f; public static int Saves { get; private set; }
        public static event Action<HeroRow, SaveData> Go;

        const string Here = "http://localhost:8090"; const float Every = 60f; const int Patience = 90;   // seconds: a free server sleeps and needs about a minute to wake up
        /// <summary>The address of the game server: one line in the file server.txt beside TheLastCandle.exe. Without the file it is this PC. So a new address needs no new game.</summary>
        public static string Home { get { try { var f = System.IO.Path.Combine(Application.dataPath, "..", "server.txt"); if (!Application.isEditor && System.IO.File.Exists(f)) { var t = System.IO.File.ReadAllText(f).Trim(); if (t.Length is > 0 and < 200) return t; } } catch (Exception) { } return Here; } }
        static string _server; public static string Server { get { if (_server == null) { _server = PlayerPrefs.GetString("online_server", Home); if (_server == Here) _server = Home; } return _server; } set => _server = value; }
        public static string Name { get => PlayerPrefs.GetString("online_name", ""); private set => PlayerPrefs.SetString("online_name", value); }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { I = null; Hero = null; Heroes.Clear(); Word = ""; Bad = false; SavedAt = -1f; Saves = 0; Go = null; _server = null; }

        ClientWebSocket _ws; CancellationTokenSource _stop; readonly ConcurrentQueue<Action> _main = new ConcurrentQueue<Action>(); readonly SemaphoreSlim _pen = new SemaphoreSlim(1, 1);
        string _token = "", _account = "", _late; Uri _base; volatile bool _welcome, _busy, _waiting; volatile int _savedCount; bool _again; volatile int _knock; float _next, _nextSave, _retry; int _tries;
        bool Line => _ws != null && _ws.State == WebSocketState.Open;
        static void Tell(string t, bool bad = false) { Word = t; Bad = bad; }

        // ---------------------------------------------------------------- log in
        /// <summary>A password may only travel over https, or stay on this PC or in the home network.</summary>
        public static bool Safe(string text, out Uri uri, out string why)
        {
            why = ""; text = (text ?? "").Trim(); if (!text.Contains("://")) text = "https://" + text;
            if (!Uri.TryCreate(text, UriKind.Absolute, out uri) || uri.Scheme != "http" && uri.Scheme != "https" || uri.UserInfo != "") { why = "This is not an address."; return false; }
            if (uri.Scheme == "https" || Near(uri.Host)) return true; why = "This address must begin with https://. Without it anybody on the way can read your password."; return false;
        }
        static bool Near(string host)
        {
            if (host == "localhost") return true; if (!System.Net.IPAddress.TryParse(host.Trim('[', ']'), out var ip)) return false; if (System.Net.IPAddress.IsLoopback(ip)) return true; var b = ip.GetAddressBytes();
            return b.Length == 4 && (b[0] == 10 || b[0] == 192 && b[1] == 168 || b[0] == 172 && b[1] >= 16 && b[1] < 32);
        }

        public static void Enter(string name, string password)
        {
            if (Busy) return; Leave(); if (!Safe(Server, out var uri, out var why)) { Tell(why, true); return; } if (name.Trim() == "" || password == "") { Tell("Write your name and your password.", true); return; }
            if (I == null) { var g = new GameObject("Online"); DontDestroyOnLoad(g); I = g.AddComponent<Online>(); g.AddComponent<Talk>(); } PlayerPrefs.SetString("online_server", Server.Trim()); Name = name.Trim(); Application.runInBackground = true; I._base = uri; I._busy = true; Tell("Knocking at " + uri.Host + " ..."); _ = I.LogIn(name.Trim(), password);
        }
        async Task LogIn(string name, string password)
        {
            string word; int knock = ++_knock; _ = Task.Delay(6000).ContinueWith(_ => _main.Enqueue(() => { if (knock == _knock && _busy && !_welcome) Tell("The server is waking up. This can take a minute ..."); })); var clock = System.Diagnostics.Stopwatch.StartNew(); try
            {
                using var http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(Patience), MaxResponseContentBufferSize = 64 * 1024 };   // no redirect: the password goes to this address and to no other
                for (; ; )
                {
                    using var body = new StringContent(JsonUtility.ToJson(new Login { login = name, password = password }), Encoding.UTF8, "application/json");
                    using var r = await http.PostAsync(new Uri(_base, "/api/game/login"), body).ConfigureAwait(false); var text = await r.Content.ReadAsStringAsync().ConfigureAwait(false); if (knock != _knock) return;   // the player went away
                    if ((int)r.StatusCode is 502 or 503 or 504 && clock.Elapsed.TotalSeconds < Patience) { await Task.Delay(3000).ConfigureAwait(false); if (knock != _knock) return; continue; }   // the door of the host is there, the game server not yet
                    Answer a = null; try { a = JsonUtility.FromJson<Answer>(text); } catch (Exception) { }
                    if (r.IsSuccessStatusCode && !string.IsNullOrEmpty(a?.token)) { _token = a.token; _account = a.name; await Open().ConfigureAwait(false); return; }
                    word = !string.IsNullOrEmpty(a?.error) ? a.error : "There is no game server at this address."; break;
                }
            }
            catch (Exception) { word = "The server does not answer. Is it running?"; }
            _main.Enqueue(() => { if (knock != _knock) return; _busy = false; Tell(word, true); });
        }

        // ---------------------------------------------------------------- the line
        async Task Open()
        {
            _stop?.Cancel(); var stop = _stop = new CancellationTokenSource(); var ws = _ws = new ClientWebSocket(); ws.Options.KeepAliveInterval = TimeSpan.FromSeconds(20); _welcome = false; _waiting = false;
            var at = new UriBuilder(_base) { Scheme = _base.Scheme == "https" ? "wss" : "ws", Path = "/ws", Query = "" }.Uri;
            using (var late = CancellationTokenSource.CreateLinkedTokenSource(stop.Token)) { late.CancelAfter(15000); await ws.ConnectAsync(at, late.Token).ConfigureAwait(false); }
            _ = Listen(ws, stop.Token); await Send(JsonUtility.ToJson(new Say { t = "hello", token = _token })).ConfigureAwait(false);
        }
        async Task Listen(ClientWebSocket ws, CancellationToken stop)
        {
            var part = new byte[16384]; var all = new System.IO.MemoryStream();
            try
            {
                while (ws.State == WebSocketState.Open)
                {
                    all.SetLength(0); WebSocketReceiveResult r; do { r = await ws.ReceiveAsync(new ArraySegment<byte>(part), stop).ConfigureAwait(false); if (r.MessageType == WebSocketMessageType.Close) break; all.Write(part, 0, r.Count); if (all.Length > 2_000_000) throw new Exception("too big"); } while (!r.EndOfMessage);
                    if (r.MessageType == WebSocketMessageType.Close) break; var text = Encoding.UTF8.GetString(all.GetBuffer(), 0, (int)all.Length);
                    if (text.StartsWith("{\"t\":\"saved\"")) { _savedCount++; _waiting = false; } _main.Enqueue(() => { if (_ws == ws) Hear(text); });
                }
            }
            catch (Exception) { }
            int code = (int)(ws.CloseStatus ?? 0); _main.Enqueue(() => { if (_ws == ws) Closed(code); });
        }
        async Task Send(string text)
        {
            var ws = _ws; if (ws == null || ws.State != WebSocketState.Open) return; await _pen.WaitAsync().ConfigureAwait(false);   // one pen: only one message at a time may go out
            try { using var late = new CancellationTokenSource(10000); await ws.SendAsync(new ArraySegment<byte>(Encoding.UTF8.GetBytes(text)), WebSocketMessageType.Text, true, late.Token).ConfigureAwait(false); } catch (Exception) { } finally { _pen.Release(); }
        }
        void Post(Say s) => _ = Send(JsonUtility.ToJson(s));

        void Hear(string text)
        {
            if (text.StartsWith("{\"t\":\"talk\"")) { if (Hero != null) Talk.Hear(text); return; }
            In m; try { m = JsonUtility.FromJson<In>(text); } catch (Exception) { return; }
            switch (m.t)
            {
                case "welcome":
                    _welcome = true; _busy = false; _tries = 0; Heroes.Clear(); if (m.heroes != null) Heroes.AddRange(m.heroes);
                    if (Hero != null) { _again = true; Post(new Say { t = "play", id = Hero.id }); } else Tell(Heroes.Count == 0 ? "Welcome, " + m.name + ". Make your first hero." : "Welcome, " + m.name + "."); break;
                case "play":
                    if (_again && Hero != null && m.hero.id == Hero.id) { _again = false; Hud.Toast("Online again."); if (_late != null) Store(_late); break; }   // the line was gone for a moment: the game here is newer than the server
                    _busy = false; SaveData d = null; if (!string.IsNullOrEmpty(m.save)) { d = SaveData.Parse(m.save, out var why); if (d == null) { Tell("This hero cannot be read (" + why + "). Is your game the newest version?", true); Post(new Say { t = "leave" }); break; } }
                    Hero = m.hero; Talk.Clear(); _late = null; _waiting = false; SavedAt = -1f; _nextSave = Time.unscaledTime + Every; Together.Stop(); Tell(""); Go?.Invoke(m.hero, d); break;
                case "bye": { var ws = _ws; _ws = null; try { ws?.Dispose(); } catch (Exception) { } Closed(m.code); break; }   // the reason as a message: some hosts swallow the number of the goodbye
                case "saved": Saves++; SavedAt = Time.unscaledTime; _late = null; break;
                case "error": _busy = false; _waiting = false; Tell(m.message, true); if (Hero != null) Hud.Toast(m.message); break;
                case "steps":
                    if (Hero == null || m.list == null) break; var on = new HashSet<string>();
                    foreach (var s in m.list) { on.Add(s.Id); Together.Hear(s.Id, new StepNote { Name = $"{s.Name} ({s.Level})", Place = Together.Place, Weapon = s.Weapon ?? "", Look = s.Look, At = new Vector3(s.X, s.Y, s.Z), Yaw = s.Yaw, Life = s.Life, Blows = s.Blows }); }
                    Together.Only(on); break;
            }
        }
        void Closed(int code)
        {
            _welcome = false; _busy = false;
            if (code == 4010) { Out("This hero is now played in another place."); return; } if (code == 4001) { Out("Your login has ended. Log in again."); return; }
            if (Hero == null) { if (!Bad) Tell("The line to the server is gone. Log in again.", true); return; }
            if (_tries++ == 0) Hud.Toast("The line to the server is gone. Trying again ..."); _retry = Time.unscaledTime + Mathf.Min(30f, 2f * _tries);
        }
        /// <summary>The server ended it: back to the first page.</summary>
        void Out(string why) { bool was = Hero != null; Leave(); Tell(why, true); if (was) { Hud.Toast(why); Title.Back(); } }

        // ---------------------------------------------------------------- heroes
        public static void Create(string name, string calling, string look) { if (!In_) return; I._busy = true; Tell("Writing the name into the book ..."); I.Post(new Say { t = "create", name = name, calling = calling, look = look }); }
        public static void Drop(HeroRow h, string name) { if (!In_) return; I._busy = true; I.Post(new Say { t = "drop", id = h.id, name = name }); }
        public static void Play(HeroRow h) { if (!In_ || Busy) return; I._busy = true; Tell("Waking " + h.name + " ..."); I.Post(new Say { t = "play", id = h.id }); }

        /// <summary>One line for the chat. The server answers with the line itself or says why not.</summary>
        public static void Speak(string line) { if (Playing && In_) I.Post(new Say { t = "talk", text = line }); else Hud.Toast("The line to the server is gone. Nobody hears you."); }

        // ---------------------------------------------------------------- saves
        /// <summary>The save goes to the server. When the line is gone it waits here and goes out later.</summary>
        public static bool Store(SaveData d) { if (I == null || Hero == null) return false; I.Store(d.Serialize()); return I.Line; }
        void Store(string text) { _late = text; _nextSave = Time.unscaledTime + Every; if (!Line || !_welcome || _again) return; _waiting = true; Post(new Say { t = "save", text = text }); }

        /// <summary>Back to the list of heroes; the line stays open.</summary>
        public static void Rest() { if (I == null || Hero == null) return; Hero = null; Talk.Clear(); I._late = null; I._again = false; Together.Only(null); if (I.Line) I.Post(new Say { t = "leave" }); else Leave(); }
        public static void Leave()
        {
            Hero = null; Talk.Clear(); Heroes.Clear(); Tell(""); Together.Only(null); if (I == null) return; I._knock++; var ws = I._ws; I._ws = null; I._token = ""; I._welcome = I._busy = I._again = false; I._late = null; I._stop?.Cancel(); if (ws != null) try { ws.Dispose(); } catch (Exception) { }
        }
        /// <summary>The game closes: the last save, and at most two seconds to get it there.</summary>
        void OnApplicationQuit() { var pc = PlayerController.Instance; if (Hero != null && Line && pc != null && !Title.Open) { Store(pc.ToSave(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name)); for (int i = 0; i < 40 && _waiting; i++) Thread.Sleep(50); } Leave(); }
        void OnDestroy() { if (I == this) { Leave(); I = null; } }

        void Update()
        {
            while (_main.TryDequeue(out var a)) a(); float now = Time.unscaledTime; if (Hero == null) return;
            if (!Line) { if (_retry > 0f && now > _retry) { _retry = 0f; _ = Again(); } return; }
            var pc = PlayerController.Instance; if (!_welcome || pc == null || Title.Open) return; if (now > _nextSave && pc.Actor.Alive) Store(pc.ToSave(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name));
            if (now < _next) return; _next = now + 1f / 12f; var p = pc.transform.position; if (!float.IsFinite(p.x + p.y + p.z)) return;
            _ = Send(JsonUtility.ToJson(new Step { place = Together.Place, weapon = pc.Bag.Weapon?.Def?.@class ?? "", x = p.x, y = p.y, z = p.z, yaw = pc.transform.eulerAngles.y, life = pc.Actor.Health.Health / Mathf.Max(1f, pc.Actor.Health.Max), blows = Together.Blows }));
        }
        async Task Again() { try { await Open().ConfigureAwait(false); } catch (Exception) { var ws = _ws; _main.Enqueue(() => { if (_ws == ws) Closed(0); }); } }
    }
}
