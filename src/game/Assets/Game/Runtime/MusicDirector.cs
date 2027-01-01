using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TypeO
{
    /// <summary>
    /// Music + ambience. Every place has its own list of music (folders Resources/Audio/music_*): the title, the village by day and by night, each kind of halls, the jungle, the wreck, the fortress, the arena.
    /// The tracks of a list are played one after the other, all the time, mixed anew every round; 2.5 s crossfades. A fight has its own music; afterwards the music of the place goes on where it was, not from the start.
    /// Below it lies a bed of ambience (wind, forest, rain). Survives scene changes.
    /// </summary>
    public sealed class MusicDirector : MonoBehaviour
    {
        /// <summary>One list: its tracks in the order of this round, where it is and how loud it is.</summary>
        sealed class Tape { public List<AudioClip> Clips = new List<AudioClip>(); public int At; public float Time, Left; public AudioClip Now => Clips.Count > 0 ? Clips[At] : null; }
        static MusicDirector _inst; AudioSource _a, _b, _amb; string _current = "", _ambCurrent = ""; float _fade = 1f, _check, _hot, _gainA = 1f, _gainB = 1f; string _hotName = "", _map = "";
        readonly Dictionary<string, Tape> _tapes = new Dictionary<string, Tape>(); const float Cross = 2.5f, FightHold = 6f;
        public static string Playing => _inst != null ? _inst._current : ""; public static string AmbPlaying = ""; /// <summary>The track that plays now, as a person reads it.</summary>
        public static string Track => _inst != null && _inst._a.clip != null ? Title_(_inst._a.clip.name) : ""; public static int Tracks(string list) => _inst != null ? _inst.Get(list).Clips.Count : 0; static string Title_(string n) => n.Replace("_", " ").Replace("  ", " ");
        /// <summary>The next track of this list now (tests, and the button in the settings).</summary>
        public static void Skip() { if (_inst != null) _inst.Next(); }
        /// <summary>Which folders a list is made of (own names for the five kinds of halls, in the order of Realm.All).</summary>
        static readonly string[] Halls = { "music_crypt", "music_frost", "music_root", "music_void", "music_ember" }; static string[] Folders(string list) => list switch { "music_crypt" => new[] { "music_crypt", "music_dungeon" }, _ => new[] { list } };
        /// <summary>How loud: the new tracks were all made equally loud, the first five are louder by themselves.</summary>
        static float Gain(AudioClip c, string list) { if (c == null) return 0f; float g = c.name switch { "Shakkar" => 0.5f, "boss" => 0.55f, "nave" => 0.5f, "The_Old_Tower_Inn" => 0.75f, _ => 1f }; return g * (list switch { "music_menu" => 0.62f, "music_battle" or "music_boss" => 0.62f, "music_night" => 0.4f, "music_village" => 0.44f, _ => 0.5f }); }

        public static void Ensure() { if (_inst != null) return; var go = new GameObject("MusicDirector"); DontDestroyOnLoad(go); _inst = go.AddComponent<MusicDirector>(); }
        void Awake()
        {
            AudioSource Src(bool loop) { var s = gameObject.AddComponent<AudioSource>(); s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f; s.volume = 0f; s.priority = 0; s.ignoreListenerPause = true; return s; }
            _a = Src(false); _b = Src(false); _amb = Src(true);
        }
        static AudioClip Clip(string folder) { var all = Resources.LoadAll<AudioClip>("Audio/" + folder); return all.Length > 0 ? all[Random.Range(0, all.Length)] : null; }
        Tape Get(string list) { if (_tapes.TryGetValue(list, out var t)) return t; t = new Tape(); foreach (var f in Folders(list)) t.Clips.AddRange(Resources.LoadAll<AudioClip>("Audio/" + f)); Mix(t, null); return _tapes[list] = t; }
        /// <summary>A new order for the next round; the track that was just heard never comes first again.</summary>
        static void Mix(Tape t, AudioClip last) { t.Clips = t.Clips.OrderBy(_ => Random.value).ToList(); if (t.Clips.Count > 1 && t.Clips[0] == last) { t.Clips.RemoveAt(0); t.Clips.Add(last); } t.At = 0; t.Time = 0f; }

        void Update()
        {
            float dt = Time.unscaledDeltaTime; if ((_check -= dt) <= 0f) { _check = 0.5f; Decide(); } _fade = Mathf.MoveTowards(_fade, 1f, dt / Cross); float vol = Settings.Volume * Settings.Music; _a.volume = vol * _gainA * Mathf.Sin(_fade * Mathf.PI * 0.5f); _b.volume = vol * _gainB * Mathf.Cos(_fade * Mathf.PI * 0.5f); if (_fade >= 1f && _b.isPlaying) _b.Stop();
            if (_current != "" && _a.clip != null && _fade >= 1f && (!_a.isPlaying || _a.clip.length - _a.time < Cross + 0.2f)) Next();
            _amb.volume = Mathf.MoveTowards(_amb.volume, string.IsNullOrEmpty(_ambCurrent) ? 0f : Settings.Volume * 0.25f, dt * 0.5f);
        }
        void Next() { if (_current == "") return; var t = Get(_current); if (t.Clips.Count == 0) return; var was = t.Now; t.At++; t.Time = 0f; if (t.At >= t.Clips.Count) Mix(t, was); Start_(t, 0f); }

        void Decide()
        {
            var pc = PlayerController.Instance; string map = SceneManager.GetActiveScene().name; if (map != _map) { _map = map; _hot = 0f; } bool dungeon = map.StartsWith("Dungeon"); string want = "", amb = dungeon ? "" : "amb_wind"; bool rain = Weather.Current == Weather.Kind.Rain;
            if (Title.Open) { want = "music_menu"; amb = Village.Current != null ? "amb_forest" : amb; }
            else if (pc != null)
            {
                bool boss = Hud.Boss != null && Hud.Boss.Actor.Alive && (Hud.Boss.transform.position - pc.transform.position).sqrMagnitude < 30f * 30f; int hunting = 0;
                foreach (var a in Actor.All) { if (a == null || !a.Alive || a.Team != TypeO.Core.Team.Enemy) continue; var b = a.GetComponent<EnemyBrain>(); if (b != null && b.State != AiState.Idle && b.State != AiState.Patrol && (a.transform.position - pc.transform.position).sqrMagnitude < 22f * 22f) hunting++; }
                if (boss) { _hot = Time.unscaledTime + FightHold; _hotName = "music_boss"; } else if (hunting >= 3) { _hot = Time.unscaledTime + FightHold; if (_hotName != "music_boss" || _current != "music_boss") _hotName = "music_battle"; }
                if (dungeon && DungeonRun.Current != null && DungeonRun.Current.Room != null && DungeonRun.Current.Room.Title == "The Last Candle") want = "music_refuge";
                else if (Village.Current != null) { want = Ambience.IsNight ? "music_night" : "music_village"; amb = rain ? "amb_rain" : Weather.Current == Weather.Kind.Snow || pc.transform.position.magnitude > 27f ? "amb_wind" : "amb_forest"; }
                else if (Outland.Jungle) { want = "music_jungle"; amb = Ambience.IsNight ? "amb_jungle_night" : "amb_jungle_day"; }
                else if (Outland.Ring) { want = "music_arena"; amb = rain ? "amb_rain" : "amb_wind"; if (Arena.Current != null && !Arena.Current.Resting && !boss) { _hot = Time.unscaledTime + 1f; _hotName = "music_battle"; } }
                else if (Outland.Games) { want = "music_arena"; amb = "amb_crowd"; if (Colosseum.Current != null && !Colosseum.Current.Resting && !boss) { _hot = Time.unscaledTime + 1f; _hotName = "music_battle"; } }
                else if (Outland.Wreck) { want = "music_wreck"; amb = "amb_wreck"; }
                else if (Fortress.Current != null) want = "music_fortress";
                else if (dungeon) want = Halls[Mathf.Clamp(Realm.Index, 0, Halls.Length - 1)];
                else if (WorldInfo.Layout != null) { want = Ambience.IsNight ? "music_night" : "music_village"; amb = rain ? "amb_rain" : Weather.Current == Weather.Kind.Snow || Weather.Current == Weather.Kind.Embers ? "amb_wind" : "amb_forest"; }
                if (Time.unscaledTime < _hot) want = _hotName;
            }
            if (want != _current) Play(want); if (amb != _ambCurrent) { _ambCurrent = amb; var c = string.IsNullOrEmpty(amb) ? null : Clip(amb); if (c != null) { _amb.clip = c; _amb.Play(); } AmbPlaying = amb; }
        }

        void Play(string list)
        {
            if (_current != "" && _a.clip != null) { var old = Get(_current); old.Time = _a.time; old.Left = Time.unscaledTime; } _current = list; if (list == "") { Swap(); _a.Stop(); _a.clip = null; return; }
            var t = Get(list); if (t.Clips.Count == 0) { Swap(); _a.Stop(); _a.clip = null; return; } if (t.Now == null) Mix(t, null); if (list is "music_battle" or "music_boss" && t.Time > 0f) { var was = t.Now; t.At++; t.Time = 0f; if (t.At >= t.Clips.Count) Mix(t, was); } Start_(t, t.Now.length - t.Time > 12f ? t.Time : 0f);   // a fight begins with the next fight track, a place goes on where it was
        }
        void Swap() { (_a, _b) = (_b, _a); _gainB = _gainA; _fade = 0f; }
        void Start_(Tape t, float from) { Swap(); _a.clip = t.Now; _gainA = Gain(t.Now, _current); _a.volume = 0f; _a.Play(); if (from > 0f) _a.time = from; }
    }
}
