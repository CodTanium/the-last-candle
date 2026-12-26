using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace TypeO
{
    /// <summary>Someone with their own day: walks from place to place, stops to look or to chat with a neighbour, greets the hero, steps aside.</summary>
    public sealed class Villager : MonoBehaviour
    {
        public string Look = "villager_m"; public bool Child; public static readonly List<Villager> All = new List<Villager>(); void OnEnable() => All.Add(this); void OnDisable() => All.Remove(this);
        NavMeshAgent _a; CharacterVisual _v; float _wait, _say, _chat; Villager _with; public string Words { get; private set; } = ""; public float WordsUntil { get; private set; } public float Moved { get; private set; }
        static readonly string[] Hello = { "Light keep you.", "You are the one who goes down there?", "Morning, stranger.", "Mind the edge. It is a long way.", "Smell that? Hald is baking.", "Tell the dead we said no.", "Nice blade.", "The gates hummed again last night.", "My cousin lives down there. See the smoke?", "Watch out for the hens. They remember." };
        static readonly string[] Kids = { "Are you a real hero?", "Can I hold the sword?", "I saw a dragon! It was a cloud.", "Catch me!", "I am not scared of the crypt. Much." };
        static readonly string[] Gossip = { "...and then the goat just stood there.", "Rain by evening, I say.", "She sold it for HOW much?", "The candle burned blue on Sunday.", "Did you see the lights in the valley?", "No, no. Two spoons of salt.", "Rurik is sleeping on duty again.", "He proposed at the lookout. In the wind!" };
        static readonly Vector3[] Places = { new Vector3(6, 0, 5), new Vector3(-6, 0, 5), new Vector3(7, 0, -5), new Vector3(-7, 0, -4), new Vector3(12, 0, -8), new Vector3(16, 0, 2), new Vector3(13, 0, 11), new Vector3(24, 0, 24), new Vector3(27, 0, 27), new Vector3(28, 0, 3), new Vector3(-9, 0, 18), new Vector3(-9, 0, 30), new Vector3(-20, 0, 4), new Vector3(-16, 0, -16), new Vector3(3, 0, -22), new Vector3(16, 0, -17), new Vector3(19, 0, -22), new Vector3(-20, 0, -8), new Vector3(-6, 0, 12), new Vector3(1, 0, -9) };
        void Start()
        {
            var body = new GameObject("Body").transform; body.SetParent(transform, false); _v = Folk.Wear(body, Look); if (NavMesh.SamplePosition(transform.position, out var h, 6f, NavMesh.AllAreas)) transform.position = h.position; _a = gameObject.AddComponent<NavMeshAgent>(); _a.radius = 0.35f; _a.height = 1.8f; _a.speed = Child ? 2.6f : Random.Range(1.15f, 1.6f); _a.angularSpeed = 300f; _a.acceleration = 5f; _a.avoidancePriority = Random.Range(30, 80); _wait = Random.Range(0f, 5f);
            var c = gameObject.AddComponent<CapsuleCollider>(); c.center = Vector3.up * 0.9f; c.height = 1.8f; c.radius = 0.32f; c.isTrigger = true;
        }
        void Say(string t, float time = 3.2f) { Words = t; WordsUntil = Time.time + time; _say = Time.time + Random.Range(9f, 20f); }
        void Update()
        {
            if (_a == null || !_a.isOnNavMesh) return; if (_v != null) _v.Stepping(_a.velocity); Moved += _a.velocity.magnitude * Time.deltaTime; var pc = PlayerController.Instance;
            if (pc != null) { var d = (pc.transform.position - transform.position).WithY(0); if (d.magnitude < 2.4f) { _a.isStopped = true; Turn(d); if (Time.time > _say) Say(Child ? Kids[Random.Range(0, Kids.Length)] : Hello[Random.Range(0, Hello.Length)]); _wait = Mathf.Max(_wait, 1f); return; } }
            if (_chat > 0f) { _chat -= Time.deltaTime; if (_with != null) Turn((_with.transform.position - transform.position).WithY(0)); if (Time.time > _say) Say(Gossip[Random.Range(0, Gossip.Length)], 3.8f); if (_chat <= 0f) _with = null; return; }
            if (_wait > 0f) { _a.isStopped = true; _wait -= Time.deltaTime; if (!Child && Random.value < 0.4f * Time.deltaTime) foreach (var o in All) if (o != this && !o.Child && o._chat <= 0f && (o.transform.position - transform.position).sqrMagnitude < 9f) { _with = o; o._with = this; _chat = o._chat = Random.Range(7f, 13f); _say = Time.time; o._say = Time.time + 3.5f; o._a.isStopped = true; break; } if (_wait <= 0f) Go(); return; }
            if (!_a.pathPending && _a.remainingDistance < 0.7f) _wait = Child ? Random.Range(0.3f, 2f) : Random.Range(2f, 9f);
        }
        void Go() { var p = Places[Random.Range(0, Places.Length)] + new Vector3(Random.Range(-2f, 2f), 0, Random.Range(-2f, 2f)); if (NavMesh.SamplePosition(p, out var h, 4f, NavMesh.AllAreas)) { _a.isStopped = false; _a.SetDestination(h.position); } }
        void Turn(Vector3 d) { if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), 5f * Time.deltaTime); }
    }
}
