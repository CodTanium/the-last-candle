using System.Collections.Generic;
using System.Linq;
using TypeO.Core;
using UnityEngine;
using UnityEngine.AI;

namespace TypeO
{
    /// <summary>The whole expedition: rooms, two seals, the gate to the crypt, mood of light, and which lights are awake.</summary>
    public sealed class DungeonRun : MonoBehaviour
    {
        public static DungeonRun Current { get; private set; }
        public RoomZone Room { get; private set; } public int Seals { get; private set; } public int SealsNeeded = 2; public Gate Gate; public Light Moon; public int Found => RoomZone.All.Count(r => r.Entered);
        Light[] _lights = new Light[0]; bool[] _shadow; float _nextLights; float _moonAt = -1f; Color _sky, _fog;
        void Awake() { Current = this; } void OnDestroy() { if (Current == this) Current = null; }

        public void Enter(RoomZone r) { Hud.Banner(Realm.Room(r.Title)); QuestBook.Event(ObjectiveKind.Reach, r.Title); Sfx.Play("key", r.transform.position, 0.35f, 0.5f); }
        public void BreakSeal(RoomZone r)
        {
            Seals++; QuestBook.Event(ObjectiveKind.ClearCamp, "seal"); Hud.Toast(Seals >= SealsNeeded ? "The last seal breaks. The crypt gate opens!" : "A seal breaks. One remains."); CameraRig.Shake(0.5f); Sfx.Play("boss_phase", r.transform.position, 0.8f, 1.2f);
            if (Gate != null) { Gate.Lit = Seals; if (Seals >= SealsNeeded) Gate.Open = true; }
        }

        static Color Sky(RoomZone r) => Color.Lerp(r.Sky * 1.9f, Realm.Now.Sky * 1.5f, Realm.Now.Blend); static Color Fog(RoomZone r) => Color.Lerp(r.Fog, Realm.Now.Fog, Realm.Now.Blend);
        public string Objective
        {
            get
            {
                if (HardRun.On && CryptRoom.Current != null) return CryptRoom.Current.Objective;
                if (CryptRoom.Current != null && (CryptRoom.Current.Wave > 0 || CryptRoom.Current.Cleared || (Room != null && Room.Title == "The Drowned Crypt"))) return CryptRoom.Current.Objective;
                if (Seals >= SealsNeeded) return "Enter the crypt through the open gate";
                var left = RoomZone.All.Where(r => r.HasSeal && !r.SealBroken).Select(r => Realm.Room(r.Title)).OrderBy(x => x).ToArray(); return $"Break the seals {Seals}/{SealsNeeded}: slay the guardian in {string.Join(" and ", left)}";
            }
        }

        void Update()
        {
            var pc = PlayerController.Instance; if (pc == null) return; var p = pc.transform.position;
            foreach (var r in RoomZone.All) if (r.Inside(p)) Room = r;
            if (Room != null)
            {
                if (_moonAt < 0f) { _moonAt = Room.Moon; _sky = Sky(Room); _fog = Fog(Room); }
                float k = 1f - Mathf.Exp(-1.6f * Time.deltaTime); _moonAt = Mathf.Lerp(_moonAt, Room.Moon, k); _sky = Color.Lerp(_sky, Sky(Room), k); _fog = Color.Lerp(_fog, Fog(Room), k);
                if (Moon != null) Moon.intensity = _moonAt; RenderSettings.ambientSkyColor = _sky * 1.15f; RenderSettings.ambientEquatorColor = _sky * 0.85f; RenderSettings.ambientGroundColor = _sky * 0.5f; RenderSettings.fogColor = _fog; if (Camera.main != null) Camera.main.backgroundColor = _fog * 0.4f;
            }
            if (Time.time > _nextLights)
            {
                // far lights sleep: only what the camera can see costs anything
                if (_lights.Length == 0) { _lights = FindObjectsByType<Flame>(FindObjectsSortMode.None).Select(f => f.GetComponent<Light>()).ToArray(); _shadow = _lights.Select(l => l.shadows != LightShadows.None).ToArray(); }
                _nextLights = Time.time + 0.25f; int budget = 5; var near = Enumerable.Range(0, _lights.Length).Where(i => _lights[i] != null).OrderBy(i => (_lights[i].transform.position - p).sqrMagnitude);
                foreach (var i in near) { float d = (_lights[i].transform.position - p).magnitude; bool on = d < 27f; if (_lights[i].gameObject.activeSelf != on) _lights[i].gameObject.SetActive(on); if (_shadow[i]) _lights[i].shadows = on && d < 17f && budget-- > 0 ? LightShadows.Soft : LightShadows.None; }
            }
        }
    }
}
