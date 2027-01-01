using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace TypeO
{
    /// <summary>
    /// Someone with a life of their own: a bed, a chair at the table, a job. Sleeps, gets up, eats, works, walks about, talks with a neighbour, eats, sleeps.
    /// Everyone lives by the clock of the village plus their own shift, so no two do the same thing at the same time. Who they are, their family and their work in each part of the year: Citizens.cs.
    /// </summary>
    public sealed class Villager : MonoBehaviour
    {
        public string Look = "villager_m"; public bool Child; public House Home; /// <summary>Where the hips rest: middle of the bed and of the seat; the way they look when they lie (feet to head) or sit.</summary>
        public Vector3 Bed, BedSide, Seat, SeatSide; public float BedYaw, SeatYaw, Shift; public string Id = ""; /// <summary>A job that is not of the families: every day the same, at night the job with "_night" behind it.</summary>
        public string Always = ""; Citizen _who; public Citizen Who => _who ??= Citizens.Get(Id); /// <summary>The work of this part of the year; "" = free, "home" = indoors.</summary>
        public string Job => Always != "" ? Ambience.IsNight ? Always + "_night" : Always : Who == null || Child ? "" : Citizens.Job(Who.Trade, Year.Day);
        public enum Doing { Stroll, Sleep, Eat, Work } public Doing Now { get; private set; } public bool There { get; private set; }
        public static readonly List<Villager> All = new List<Villager>(); void OnEnable() => All.Add(this); void OnDisable() { All.Remove(this); Free(); }
        NavMeshAgent _a; CharacterVisual _v; ActPlayer _act; FootLock _feet; Animator _anim; Wardrobe _wear; Transform _body, _hips, _head; Renderer[] _skin; float _wait, _say, _chat, _j, _workTill, _stuck; Villager _with; WorkSpot _spot; int _step; bool _seen = true; GameObject _held; string _heldId = ""; int _settle; public string Words { get; private set; } = ""; public float WordsUntil { get; private set; } public float Moved { get; private set; }
        static readonly string[] Hello = { "Light keep you.", "You are the one who goes down there?", "Morning, stranger.", "Mind the edge. It is a long way.", "Smell that? Hald is baking.", "Tell the dead we said no.", "Nice blade.", "The gates hummed again last night.", "My cousin lives down there. See the smoke?", "Watch out for the hens. They remember." };
        static readonly string[] Kids = { "Are you a real hero?", "Can I hold the sword?", "I saw a dragon! It was a cloud.", "Catch me!", "I am not scared of the crypt. Much." };
        static readonly string[] Gossip = { "...and then the goat just stood there.", "Rain by evening, I say.", "She sold it for HOW much?", "The candle burned blue on Sunday.", "Did you see the lights in the valley?", "No, no. Two spoons of salt.", "Rurik is sleeping on duty again.", "He proposed at the lookout. In the wind!" };
        static readonly string[] Asleep = { "Zzz...", "Mmh... five more minutes.", "Zzz... not the hens...", "Zzz" }, Eating = { "Sit down, there is soup.", "Mmm. Milo's bread.", "Do you always walk into houses?", "Eat first, talk later." }, Busy = { "Can't stop, daylight is short.", "Hand me that, will you? No? Fine.", "Honest work. Try it.", "Almost done. I said that yesterday too.", "Mind your feet!" };
        static readonly Vector3[] Places = { new Vector3(6, 0, 5), new Vector3(-6, 0, 5), new Vector3(7, 0, -5), new Vector3(-7, 0, -4), new Vector3(12, 0, -8), new Vector3(16, 0, 2), new Vector3(13, 0, 11), new Vector3(24, 0, 24), new Vector3(27, 0, 27), new Vector3(28, 0, 3), new Vector3(-9, 0, 18), new Vector3(-9, 0, 30), new Vector3(-20, 0, 4), new Vector3(-16, 0, -16), new Vector3(3, 0, -22), new Vector3(16, 0, -17), new Vector3(19, 0, -22), new Vector3(-20, 0, -8), new Vector3(-6, 0, 12), new Vector3(1, 0, -9) };

        void Start()
        {
            _body = new GameObject("Body").transform; _body.SetParent(transform, false); _v = Folk.Wear(_body, Look, Id); _wear = _body.GetComponentInChildren<Wardrobe>(); _act = _body.gameObject.AddComponent<ActPlayer>(); _anim = _body.GetComponentInChildren<Animator>(); _feet = _body.GetComponentInChildren<FootLock>(); if (_anim != null && _anim.isHuman) { _hips = _anim.GetBoneTransform(HumanBodyBones.LeftUpperLeg).parent;   // in this rig "Hips" is the root between the feet
                _head = _anim.GetBoneTransform(HumanBodyBones.Head); } _skin = _body.GetComponentsInChildren<Renderer>(true); _j = Mathf.Repeat(Shift * 3.7f, 1f);
            Now = Wish(); if (Home != null) { if (Now == Doing.Sleep) transform.position = BedSide; else if (Now == Doing.Eat) transform.position = SeatSide; } if (NavMesh.SamplePosition(transform.position, out var h, 6f, NavMesh.AllAreas)) transform.position = h.position; _a = gameObject.AddComponent<NavMeshAgent>(); _a.radius = 0.36f; _a.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance; _a.height = 1.8f; _pace = Random.Range(1.25f, 1.65f); _a.speed = _pace; _a.angularSpeed = 300f; _a.acceleration = 5f; _a.avoidancePriority = Random.Range(30, 80); _wait = Random.Range(0.1f, 4f);
            var c = _col = gameObject.AddComponent<CapsuleCollider>(); c.center = Vector3.up * 0.9f; c.height = 1.8f; c.radius = 0.3f; Begin();
        }

        /// <summary>What the village knows about the time: half a minute after it got dark or light, everyone goes by it.</summary>
        static bool _dark, _new; static float _since = -99f; public const float Notice = 30f; public static bool Bedtime { get; private set; }
        static void Clock() { bool d = Ambience.IsNight; if (Time.timeSinceLevelLoad < 1f) { _dark = _new = Bedtime = d; return; } if (d != _new) { _new = d; _since = Time.time; } if (_new != _dark && Time.time - _since >= Notice) _dark = Bedtime = _new; }
        /// <summary>Night: to bed. Storm: inside, at the table. By day everyone goes round table, work, walk, work on their own clock.</summary>
        Doing Wish()
        {
            Clock(); if (Always != "") return Doing.Work; if (Home == null) return Doing.Stroll; if (_dark) { _upAt = Time.time + _j * 14f; return Now == Doing.Sleep || Time.timeSinceLevelLoad < 1f || Time.time - _since > Notice + _j * 9f ? Doing.Sleep : Now; } if (Time.time < _upAt && Now == Doing.Sleep) return Doing.Sleep; if (Now == Doing.Sleep && Time.timeSinceLevelLoad > 1f) _breakfast = Time.time + 25f + 20f * _j; if (Time.time < _breakfast || Ambience.Now == Ambience.Sky.Storm) return Doing.Eat; bool cold = Year.Now.Cold > 0.9f; if (Child && (Ambience.Hour > 17.2f || cold && Mathf.Repeat(Ambience.Hour + Shift, 4f) < 1.4f)) return Doing.Eat;   // children are in before dark, and warm up between two snowballs
            float h = Mathf.Repeat(Ambience.Hour + Shift, 7f); var work = Job == "home" ? Doing.Eat : Job != "" ? Doing.Work : Doing.Stroll; if (Job == "feast") return h < 5.6f ? Doing.Work : Doing.Stroll; return h < (cold ? 2f : 1.1f) ? Doing.Eat : h < 3.6f ? work : h < 4.6f ? Doing.Stroll : work;
        }
        float _met, _upAt, _breakfast, _pace = 1.4f;

        CapsuleCollider _col; float _press, _thin;
        /// <summary>Nobody walks through anybody. People step aside for the hero, go round them when they stand in the way, and keep an arm's length from each other. Whoever is cornered (a door, a stair) lets the hero squeeze past after half a second, so that nobody can lock the way.</summary>
        void GiveWay(PlayerController pc, Vector3 d)
        {
            bool walks = _a.enabled && _a.isOnNavMesh; float dt = Time.deltaTime; if (_col != null) { bool soft = !walks || Time.time < _thin; if (_col.isTrigger != soft) _col.isTrigger = soft; } if (!walks || pc == null) return; var push = Vector3.zero; bool same = Mathf.Abs(pc.transform.position.y - transform.position.y) < 1.4f; float gap = d.magnitude; const float Arm = 0.82f;
            if (same && gap < Arm) { var away = gap > 0.02f ? -d / gap : transform.right; push += (away + Vector3.Cross(Vector3.up, away) * 0.5f) * (Arm - gap) * 9f; _press += dt; if (_press > 0.55f) { _thin = Time.time + 1.2f; _press = 0f; } }
            else { _press = Mathf.Max(0f, _press - dt * 2f); var v = _a.velocity.WithY(0); if (same && gap < 2f && v.sqrMagnitude > 0.2f) { var ahead = v.normalized; if (Vector3.Dot(ahead, d / gap) > 0.75f) { var side = Vector3.Cross(Vector3.up, ahead); push += side * (Vector3.Dot(side, d) > 0f ? -1f : 1f) * 1.1f; } } }
            foreach (var o in All) { if (o == this || o._a == null || !o._a.enabled) continue; var e = transform.position - o.transform.position; if (Mathf.Abs(e.y) > 1.4f) continue; e.y = 0f; float m = e.magnitude; if (m > 0.68f) continue; push += (m > 0.02f ? e / m : (GetInstanceID() < o.GetInstanceID() ? Vector3.right : Vector3.left)) * (0.68f - m) * 4f; }
            if (push != Vector3.zero) _a.Move(Vector3.ClampMagnitude(push, 3.5f) * dt);
        }

        void Say(string t, float time = 3.2f) { if (!_seen) return; Words = t; WordsUntil = Time.time + time; _say = Time.time + Random.Range(9f, 20f); }
        static string One(string[] a) => a[Random.Range(0, a.Length)];
        void Free() { if (_spot != null && _spot.By == this) _spot.By = null; _spot = null; }

        void Begin() { There = false; _stuck = 0f; Free(); if (Now == Doing.Sleep) To(BedSide); else if (Now == Doing.Eat) To(SeatSide); else if (Now == Doing.Work) NextJob(); }
        void Change(Doing d) { Up(); Hold(""); Now = d; _teacher = null; if (_wear != null) _wear.Bed = false; Begin(); }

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
            if (_a == null) return; Look3(); var pc = PlayerController.Instance; var d = pc != null ? (pc.transform.position - transform.position) : Vector3.one * 99f; bool near = Mathf.Abs(d.y) < 1.5f && d.WithY(0).magnitude < 2.4f; d.y = 0; GiveWay(pc, d);
            var wish = Wish(); if (wish != Now && _chat <= 0f && !(Now == Doing.Work && There && Time.time < _workTill)) { Change(wish); return; }
            if (!_a.enabled) { Rest(near); return; } if (!_a.isOnNavMesh) return; if (_v != null && _seen) _v.Stepping(_a.velocity); Moved += _a.velocity.magnitude * Time.deltaTime;
            if (Now == Doing.Work && There) { Work(near); return; }
            _met = Mathf.Clamp(_met + (near ? 1f : -0.3f) * Time.deltaTime, 0f, 5f); if (near && _act.Now == "" && (_met < 3f || Now == Doing.Stroll && _met < 4.9f)) { _a.isStopped = true; Turn(d); if (Time.time > _say) Say(Greet()); _wait = Mathf.Max(_wait, 1f); _stuck = 0f; return; }
            if (Now != Doing.Stroll) { Travel(); return; }
            if (_chat > 0f) { _chat -= Time.deltaTime; if (_with != null) Turn((_with.transform.position - transform.position).WithY(0)); _act.Play("Idle_Talking_Loop"); if (Time.time > _say) Say(Random.value < 0.5f ? One(Year.Now.Talk) : One(Gossip), 3.8f); if (_chat <= 0f) { _with = null; _act.Stop(); } return; }
            if (_wait > 0f)
            {
                _a.isStopped = true; _wait -= Time.deltaTime; if (Child && Learn()) return; if (!Child && Random.value < 0.4f * Time.deltaTime) foreach (var o in All) if (o != this && !o.Child && o.Now == Doing.Stroll && o._chat <= 0f && o._a != null && o._a.enabled && o._a.isOnNavMesh && (o.transform.position - transform.position).sqrMagnitude < 9f) { _with = o; o._with = this; _chat = o._chat = Random.Range(7f, 13f); _say = Time.time; o._say = Time.time + 3.5f; o._a.isStopped = true; break; }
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
            _a.enabled = false; if (_feet != null) _feet.enabled = false; _settle = 8; _act.Stop(true); if (Now == Doing.Sleep) { if (_wear != null) _wear.Bed = true; transform.position = Bed; _act.Play("LayToIdle", 0f, 0.02f); } else { transform.SetPositionAndRotation(Seat, Quaternion.Euler(0, SeatYaw, 0)); _act.Play("Sitting_Idle_Loop"); Hold(Child ? "bread" : _j > 0.5f ? "mug" : "bread"); }
        }
        Vector3 Goal => Now == Doing.Sleep ? BedSide : Now == Doing.Eat ? SeatSide : _spot != null ? _spot.transform.position : transform.position;

        /// <summary>In bed or at the table.</summary>
        void Rest(bool near) { if (_v != null && _seen) _v.Stepping(Vector3.zero); if (Time.time < _say) return; if (Now == Doing.Sleep) { Say(near ? One(Asleep) : "Zzz...", 3f); _say = Time.time + Random.Range(4f, 8f); return; } bool other = All.Any(o => o != this && o.Home == Home && o.Now == Doing.Eat && !o._a.enabled); _act.Play(other && Random.value < 0.6f ? "Sitting_Talking_Loop" : "Sitting_Idle_Loop"); if (near) Say(One(Eating)); else if (other) Say(One(Gossip), 3.6f); else _say = Time.time + 6f; }

        void Work(bool near)
        {
            if (_spot == null) { There = false; return; } var to = _spot.transform.position - transform.position; to.y = 0; if (to.magnitude > 0.12f) _a.Move(to.normalized * Mathf.Min(to.magnitude, Time.deltaTime * 0.9f)); Turn(_spot.transform.forward); _act.Play(_spot.Clip, _spot.Speed); if (_act.Beat) _spot.Hit(_seen); if (near && Time.time > _say) Say(Random.value < 0.5f ? Greet() : One(Busy)); if (_spot.Job == "feast" && _spot.Clip == "Idle_Talking_Loop" && Time.time > _say) Say(One(Year.Now.Talk));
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
        /// <summary>First the name and what they do, then what is on their mind: the season, the family, or an old line.</summary>
        string Greet()
        {
            float r = Random.value; string t; if (Child) t = r < 0.4f && Who != null ? $"{One(Who.Parents)} teaches me. I broke only one thing." : r < 0.6f && Year.Snow > 0.4f ? "Snowball! Run!" : One(Kids); else t = r < 0.5f ? One(Year.Now.Talk) : r < 0.68f && Who != null ? $"{Who.Mate} says I work too much. {Who.Mate} works more." : r < 0.8f && Who != null && Who.Kids.Length > 0 ? $"Have you seen {One(Who.Kids)}? Home before dark, I said." : One(Hello); return Who == null ? t : Who.Title + "\n" + t;
        }

        // ---------------------------------------------------------------- children: they learn from their parents in the morning and play in the afternoon
        Villager _teacher, _friend; float _throw; static readonly string[] Lesson = { "Like this?", "Can I hold it? Please?", "I can do that. Almost.", "Why is it called that?", "I will do it alone tomorrow." };
        static Villager Find(string name) { foreach (var v in All) if (v.Who != null && v.Who.Name == name) return v; return null; }
        bool Learn()
        {
            if (_teacher != null && _teacher.Now == Doing.Work && _teacher.There && (_teacher.transform.position - transform.position).sqrMagnitude < 9f) { Turn((_teacher.transform.position - transform.position).WithY(0)); _act.Play(_teacher.Job == "farm" || _teacher.Job == "herbs" ? "Farm_PlantSeed" : "Idle_FoldArms_Loop"); if (Time.time > _say) Say(One(Lesson)); if (_wait <= 0f) { _teacher = null; _act.Stop(); Go(); } return true; }
            if (Year.Snow > 0.4f && Time.time > _throw) foreach (var o in All) if (o != this && o.Child && o.Now == Doing.Stroll && (o.transform.position - transform.position).sqrMagnitude is > 6f and < 90f) { _throw = Time.time + Random.Range(2.5f, 6f); Turn((o.transform.position - transform.position).WithY(0) * 9f); if (_seen) Snowball.Throw(transform.position + Vector3.up * 1f, o); return false; } return false;
        }
        Vector3? Child_() { if (Who == null) return null; float h = Ambience.Hour; if (h is > 7f and < 12.5f) { var p = Find(One(Who.Parents)); if (p != null && p.Now == Doing.Work && p.There) { _teacher = p; return p.transform.position + Quaternion.Euler(0, 70f + 60f * _j, 0) * p.transform.forward * 1.5f; } } _teacher = null; if (Random.value < 0.6f) { var kids = All.Where(o => o != this && o.Child && o.Now == Doing.Stroll).ToArray(); if (kids.Length > 0) { _friend = kids[Random.Range(0, kids.Length)]; var q = Random.insideUnitSphere.WithY(0) * 4f; return _friend.transform.position + q; } } return null; }
        void Go() { if (Child && Child_() is Vector3 c) { To(c); return; } var p = Places[Random.Range(0, Places.Length)] + new Vector3(Random.Range(-2f, 2f), 0, Random.Range(-2f, 2f)); To(p); }
        void Turn(Vector3 d) { if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), 5f * Time.deltaTime); }
    }

    /// <summary>A snowball between two children. It never hurts and never hits the hero.</summary>
    public sealed class Snowball : MonoBehaviour
    {
        Vector3 _a, _b; float _t, _len; public static int Thrown; static Material _m;
        public static void Throw(Vector3 from, Villager to)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(g.GetComponent<Collider>()); g.name = "Snowball"; g.transform.localScale = Vector3.one * 0.13f; g.transform.position = from; if (_m == null) _m = Weather.SoftMaterial(new Color(0.9f, 0.94f, 1f)); var r = g.GetComponent<Renderer>(); r.sharedMaterial = _m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var s = g.AddComponent<Snowball>(); s._a = from; s._b = to.transform.position + Vector3.up * 0.8f + Random.insideUnitSphere * 0.4f; s._len = Mathf.Max(0.35f, (s._b - from).magnitude / 9f); Thrown++;
        }
        void Update() { _t += Time.deltaTime / _len; if (_t >= 1f) { WorkFx.Burst(_b, WorkSpot.Fx.Dust); Destroy(gameObject); return; } transform.position = Vector3.Lerp(_a, _b, _t) + Vector3.up * (Mathf.Sin(_t * Mathf.PI) * (_b - _a).magnitude * 0.18f); }
    }
}
