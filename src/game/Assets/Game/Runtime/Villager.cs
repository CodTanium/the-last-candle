using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace TypeO
{
    /// <summary>
    /// Someone with a life of their own: a bed, a chair at the table, a job. Sleeps, gets up, eats, works, walks about, talks with a neighbour, eats, sleeps.
    /// Everyone lives by the clock of the village plus their own shift, so no two do the same thing at the same time.
    /// </summary>
    public sealed class Villager : MonoBehaviour
    {
        public string Look = "villager_m"; public bool Child; public House Home; /// <summary>Where the hips rest: middle of the bed and of the seat; the way they look when they lie (feet to head) or sit.</summary>
        public Vector3 Bed, BedSide, Seat, SeatSide; public float BedYaw, SeatYaw, Shift; public string Job = "";
        public enum Doing { Stroll, Sleep, Eat, Work } public Doing Now { get; private set; } public bool There { get; private set; }
        public static readonly List<Villager> All = new List<Villager>(); void OnEnable() => All.Add(this); void OnDisable() { All.Remove(this); Free(); }
        NavMeshAgent _a; CharacterVisual _v; ActPlayer _act; FootLock _feet; Animator _anim; Transform _body, _hips, _head; Renderer[] _skin; float _wait, _say, _chat, _j, _workTill, _stuck; Villager _with; WorkSpot _spot; int _step; bool _seen = true; GameObject _held; string _heldId = ""; int _settle; public string Words { get; private set; } = ""; public float WordsUntil { get; private set; } public float Moved { get; private set; }
        static readonly string[] Hello = { "Light keep you.", "You are the one who goes down there?", "Morning, stranger.", "Mind the edge. It is a long way.", "Smell that? Hald is baking.", "Tell the dead we said no.", "Nice blade.", "The gates hummed again last night.", "My cousin lives down there. See the smoke?", "Watch out for the hens. They remember." };
        static readonly string[] Kids = { "Are you a real hero?", "Can I hold the sword?", "I saw a dragon! It was a cloud.", "Catch me!", "I am not scared of the crypt. Much." };
        static readonly string[] Gossip = { "...and then the goat just stood there.", "Rain by evening, I say.", "She sold it for HOW much?", "The candle burned blue on Sunday.", "Did you see the lights in the valley?", "No, no. Two spoons of salt.", "Rurik is sleeping on duty again.", "He proposed at the lookout. In the wind!" };
        static readonly string[] Asleep = { "Zzz...", "Mmh... five more minutes.", "Zzz... not the hens...", "Zzz" }, Eating = { "Sit down, there is soup.", "Mmm. Milo's bread.", "Do you always walk into houses?", "Eat first, talk later." }, Busy = { "Can't stop, daylight is short.", "Hand me that, will you? No? Fine.", "Honest work. Try it.", "Almost done. I said that yesterday too.", "Mind your feet!" };
        static readonly Vector3[] Places = { new Vector3(6, 0, 5), new Vector3(-6, 0, 5), new Vector3(7, 0, -5), new Vector3(-7, 0, -4), new Vector3(12, 0, -8), new Vector3(16, 0, 2), new Vector3(13, 0, 11), new Vector3(24, 0, 24), new Vector3(27, 0, 27), new Vector3(28, 0, 3), new Vector3(-9, 0, 18), new Vector3(-9, 0, 30), new Vector3(-20, 0, 4), new Vector3(-16, 0, -16), new Vector3(3, 0, -22), new Vector3(16, 0, -17), new Vector3(19, 0, -22), new Vector3(-20, 0, -8), new Vector3(-6, 0, 12), new Vector3(1, 0, -9) };

        void Start()
        {
            _body = new GameObject("Body").transform; _body.SetParent(transform, false); _v = Folk.Wear(_body, Look); _act = _body.gameObject.AddComponent<ActPlayer>(); _anim = _body.GetComponentInChildren<Animator>(); _feet = _body.GetComponentInChildren<FootLock>(); if (_anim != null && _anim.isHuman) { _hips = _anim.GetBoneTransform(HumanBodyBones.LeftUpperLeg).parent;   // in this rig "Hips" is the root between the feet
                _head = _anim.GetBoneTransform(HumanBodyBones.Head); } _skin = _body.GetComponentsInChildren<Renderer>(true); _j = Mathf.Repeat(Shift * 3.7f, 1f);
            Now = Wish(); if (Home != null) { if (Now == Doing.Sleep) transform.position = BedSide; else if (Now == Doing.Eat) transform.position = SeatSide; } if (NavMesh.SamplePosition(transform.position, out var h, 6f, NavMesh.AllAreas)) transform.position = h.position; _a = gameObject.AddComponent<NavMeshAgent>(); _a.radius = 0.3f; _a.height = 1.8f; _pace = Random.Range(1.25f, 1.65f); _a.speed = _pace; _a.angularSpeed = 300f; _a.acceleration = 5f; _a.avoidancePriority = Random.Range(30, 80); _wait = Random.Range(0.1f, 4f);
            var c = gameObject.AddComponent<CapsuleCollider>(); c.center = Vector3.up * 0.9f; c.height = 1.8f; c.radius = 0.32f; c.isTrigger = true; Begin();
        }

        /// <summary>What the village knows about the time: half a minute after it got dark or light, everyone goes by it.</summary>
        static bool _dark, _new; static float _since = -99f; public const float Notice = 30f; public static bool Bedtime { get; private set; }
        static void Clock() { bool d = Ambience.IsNight; if (Time.timeSinceLevelLoad < 1f) { _dark = _new = Bedtime = d; return; } if (d != _new) { _new = d; _since = Time.time; } if (_new != _dark && Time.time - _since >= Notice) _dark = Bedtime = _new; }
        /// <summary>Night: to bed. Storm: inside, at the table. By day everyone goes round table, work, walk, work on their own clock.</summary>
        Doing Wish()
        {
            Clock(); if (Home == null) return Doing.Stroll; if (_dark) { _upAt = Time.time + _j * 14f; return Now == Doing.Sleep || Time.timeSinceLevelLoad < 1f || Time.time - _since > Notice + _j * 9f ? Doing.Sleep : Now; } if (Time.time < _upAt && Now == Doing.Sleep) return Doing.Sleep; if (Now == Doing.Sleep && Time.timeSinceLevelLoad > 1f) _breakfast = Time.time + 25f + 20f * _j; if (Time.time < _breakfast || Ambience.Now == Ambience.Sky.Storm) return Doing.Eat;
            float h = Mathf.Repeat(Ambience.Hour + Shift, 7f); var work = Job != "" ? Doing.Work : Doing.Stroll; return h < 1.1f ? Doing.Eat : h < 3.6f ? work : h < 4.6f ? Doing.Stroll : work;
        }
        float _met, _upAt, _breakfast, _pace = 1.4f;

        void Say(string t, float time = 3.2f) { if (!_seen) return; Words = t; WordsUntil = Time.time + time; _say = Time.time + Random.Range(9f, 20f); }
        static string One(string[] a) => a[Random.Range(0, a.Length)];
        void Free() { if (_spot != null && _spot.By == this) _spot.By = null; _spot = null; }

        void Begin() { There = false; _stuck = 0f; Free(); if (Now == Doing.Sleep) To(BedSide); else if (Now == Doing.Eat) To(SeatSide); else if (Now == Doing.Work) NextJob(); }
        void Change(Doing d) { Up(); Hold(""); Now = d; Begin(); }

        /// <summary>Gets off the bed or the chair, back onto the floor.</summary>
        void Up() { _act.Stop(); if (_feet != null) _feet.enabled = true; if (_a.enabled) return; var side = Now == Doing.Sleep ? BedSide : SeatSide; if (NavMesh.SamplePosition(side, out var h, 1.5f, NavMesh.AllAreas)) side = h.position; transform.position = side; _body.localPosition = Vector3.zero; _body.localRotation = Quaternion.identity; _a.enabled = true; _a.Warp(side); }
        void To(Vector3 p) { _a.speed = Child ? 2.6f : _pace * (Now == Doing.Sleep ? 1.45f : 1f); if (!_a.isOnNavMesh) return; if (NavMesh.SamplePosition(p, out var h, 1.2f, NavMesh.AllAreas) || NavMesh.SamplePosition(p, out h, 4f, NavMesh.AllAreas)) { _a.isStopped = false; _a.SetDestination(h.position); } }

        void NextJob()
        {
            Free(); var mine = WorkSpot.All.Where(w => w.Job == Job).ToArray(); if (mine.Length == 0) return; int steps = mine.Max(w => w.Step); var pick = steps > 0 ? mine.Where(w => w.Step == _step % steps + 1 && w.By == null).ToArray() : mine.Where(w => w.By == null).ToArray(); if (pick.Length == 0) { _workTill = Time.time + 3f; There = false; return; } _step++;
            _spot = pick[Random.Range(0, pick.Length)]; _spot.By = this; There = false; To(_spot.transform.position);
        }

        void Update()
        {
            if (_a == null) return; Look3(); var pc = PlayerController.Instance; var d = pc != null ? (pc.transform.position - transform.position) : Vector3.one * 99f; bool near = Mathf.Abs(d.y) < 1.5f && d.WithY(0).magnitude < 2.4f; d.y = 0;
            var wish = Wish(); if (wish != Now && _chat <= 0f && !(Now == Doing.Work && There && Time.time < _workTill)) { Change(wish); return; }
            if (!_a.enabled) { Rest(near); return; } if (!_a.isOnNavMesh) return; if (_v != null && _seen) _v.Stepping(_a.velocity); Moved += _a.velocity.magnitude * Time.deltaTime;
            if (Now == Doing.Work && There) { Work(near); return; }
            _met = Mathf.Clamp(_met + (near ? 1f : -0.3f) * Time.deltaTime, 0f, 5f); if (near && _act.Now == "" && (_met < 3f || Now == Doing.Stroll && _met < 4.9f)) { _a.isStopped = true; Turn(d); if (Time.time > _say) Say(Child ? One(Kids) : One(Hello)); _wait = Mathf.Max(_wait, 1f); _stuck = 0f; return; }
            if (Now != Doing.Stroll) { Travel(); return; }
            if (_chat > 0f) { _chat -= Time.deltaTime; if (_with != null) Turn((_with.transform.position - transform.position).WithY(0)); _act.Play("Idle_Talking_Loop"); if (Time.time > _say) Say(One(Gossip), 3.8f); if (_chat <= 0f) { _with = null; _act.Stop(); } return; }
            if (_wait > 0f)
            {
                _a.isStopped = true; _wait -= Time.deltaTime; if (!Child && Random.value < 0.4f * Time.deltaTime) foreach (var o in All) if (o != this && !o.Child && o.Now == Doing.Stroll && o._chat <= 0f && o._a != null && o._a.enabled && o._a.isOnNavMesh && (o.transform.position - transform.position).sqrMagnitude < 9f) { _with = o; o._with = this; _chat = o._chat = Random.Range(7f, 13f); _say = Time.time; o._say = Time.time + 3.5f; o._a.isStopped = true; break; }
                if (Child && _act.Now == "" && _wait > 2f && Random.value < 0.5f * Time.deltaTime) { _act.Play("Dance_Loop"); _wait = Random.Range(5f, 9f); } if (_wait <= 0f) { _act.Stop(); Go(); } return;
            }
            if (!_a.pathPending && _a.remainingDistance < 0.7f) _wait = Child ? Random.Range(0.3f, 4f) : Random.Range(2f, 9f);
        }

        /// <summary>On the way to the bed, the table or the job.</summary>
        void Travel()
        {
            if (Now == Doing.Work && _spot == null) { if (Time.time > _workTill) NextJob(); return; } if (_wait > 0f) { _wait -= Time.deltaTime; return; } if (_a.isStopped) { _a.isStopped = false; if (!_a.hasPath) To(Goal); }
            if (_heldId != "" && _a.velocity.sqrMagnitude > 0.1f) _act.Play("Walk_Carry_Loop", 1.1f); else if (_heldId != "") _act.Play("Walk_Carry_Loop", 0.05f);
            if (_a.velocity.sqrMagnitude < 0.02f) _stuck += Time.deltaTime; else _stuck = Mathf.Max(0f, _stuck - Time.deltaTime); if (_stuck > 6f) { _stuck = 0f; To(Goal); } var left = Goal - transform.position; if (_a.pathPending || left.WithY(0).magnitude > 1.15f || Mathf.Abs(left.y) > 1.2f) return;
            There = true; _a.isStopped = true; if (Now == Doing.Work) { Hold(_spot.Tool); _workTill = Time.time + _spot.Seconds * Random.Range(0.8f, 1.25f); _act.Stop(); return; }
            _a.enabled = false; if (_feet != null) _feet.enabled = false; _settle = 8; _act.Stop(true); if (Now == Doing.Sleep) { transform.position = Bed; _act.Play("LayToIdle", 0f, 0.02f); } else { transform.SetPositionAndRotation(Seat, Quaternion.Euler(0, SeatYaw, 0)); _act.Play("Sitting_Idle_Loop"); Hold(Child ? "bread" : _j > 0.5f ? "mug" : "bread"); }
        }
        Vector3 Goal => Now == Doing.Sleep ? BedSide : Now == Doing.Eat ? SeatSide : _spot != null ? _spot.transform.position : transform.position;

        /// <summary>In bed or at the table.</summary>
        void Rest(bool near) { if (_v != null && _seen) _v.Stepping(Vector3.zero); if (Time.time < _say) return; if (Now == Doing.Sleep) { Say(near ? One(Asleep) : "Zzz...", 3f); _say = Time.time + Random.Range(4f, 8f); return; } bool other = All.Any(o => o != this && o.Home == Home && o.Now == Doing.Eat && !o._a.enabled); _act.Play(other && Random.value < 0.6f ? "Sitting_Talking_Loop" : "Sitting_Idle_Loop"); if (near) Say(One(Eating)); else if (other) Say(One(Gossip), 3.6f); else _say = Time.time + 6f; }

        void Work(bool near)
        {
            if (_spot == null) { There = false; return; } var to = _spot.transform.position - transform.position; to.y = 0; if (to.magnitude > 0.12f) _a.Move(to.normalized * Mathf.Min(to.magnitude, Time.deltaTime * 0.9f)); Turn(_spot.transform.forward); _act.Play(_spot.Clip, _spot.Speed); if (_act.Beat) _spot.Hit(_seen); if (near && Time.time > _say) Say(One(Busy));
            if (Time.time < _workTill) return; var carry = _spot.Carry; _act.Stop(); Hold(carry); NextJob();
        }

        /// <summary>Puts a thing into the right hand (tools, bread) or before the chest (crates, sacks).</summary>
        void Hold(string id)
        {
            if (id == _heldId) return; if (_held != null) Destroy(_held); _heldId = id; if (id == "" || _anim == null || !_anim.isHuman) { if (_act.Now.StartsWith("Walk_Carry")) _act.Stop(); return; } var pf = Resources.Load<GameObject>("Folk/Things/" + id); if (pf == null) return; _held = Instantiate(pf); foreach (var r in _held.GetComponentsInChildren<Renderer>()) { r.renderingLayerMask |= 2u; r.enabled = _seen; } var info = _held.GetComponent<HeldThing>();
            if (info != null && info.Big) { _held.transform.SetParent(_body, false); _held.transform.localPosition = new Vector3(0, Child ? 0.75f : 1.05f, 0.42f); } else CharacterVisual.Grip(_anim, _anim.GetBoneTransform(HumanBodyBones.RightHand), _held, info != null ? info.Length : 0.8f);
        }

        /// <summary>The hips go exactly onto the bed or the seat, whatever the clip does.</summary>
        void LateUpdate()
        {
            if (_a == null || _a.enabled || _hips == null || _settle <= 0) return; if (!_seen) return; _settle--; if (Now == Doing.Sleep) { var dir = (_head.position - _hips.position).WithY(0); if (dir.sqrMagnitude > 0.01f) _body.rotation = Quaternion.FromToRotation(dir.normalized, Quaternion.Euler(0, BedYaw, 0) * Vector3.forward) * _body.rotation; } var off = transform.position - _hips.position; _body.position += off;
        }

        /// <summary>In a house you see people only on the floor you are on (Runtime/House.cs).</summary>
        void Look3() { bool on = true; foreach (var h in House.All) if (h.Holds(transform.position, 0.1f)) { int f = h.FloorOf(transform.position + Vector3.up * 0.2f); on = h.State == f || h.State == -8 && f == 0; break; } if (on == _seen) return; _seen = on; foreach (var r in _skin) if (r != null) r.enabled = on; if (_held != null) foreach (var r in _held.GetComponentsInChildren<Renderer>()) r.enabled = on; if (!on) WordsUntil = 0f; }
        void Go() { var p = Places[Random.Range(0, Places.Length)] + new Vector3(Random.Range(-2f, 2f), 0, Random.Range(-2f, 2f)); To(p); }
        void Turn(Vector3 d) { if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), 5f * Time.deltaTime); }
    }
}
