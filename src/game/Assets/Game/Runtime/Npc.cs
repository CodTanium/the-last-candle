using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>
    /// A villager (map-editor marker: place it, set Id/Name/Role). Walk up and press E (or click it) to talk:
    /// turn in a finished quest, take a new one, or hear a line. Role services: healer refills potions, smith buys junk.
    /// The body is spawned at runtime from the same character prefabs as enemies (no weapon), facing the player when near.
    /// </summary>
    public sealed class Npc : MonoBehaviour
    {
        public string Merchant = "", Service = "", Look = ""; /// <summary>How near the hero must stand to talk. Look "none" = this one has its own body (the dragon).</summary>
        public float Reach = 3f; /// <summary>Giants: the body to photograph for the talk window, the point to look at and where the camera stands (local).</summary>
        public Transform Big; public Vector3 FaceAt, FaceFrom; bool Own => Look == "none"; public string Id = "elder", DisplayName = "Elder Maren", Role = "elder";
        [TextArea] public string Idle = "These are dark days, traveller.";
        public static Npc Talking { get; private set; }
        public static readonly System.Collections.Generic.List<Npc> All = new System.Collections.Generic.List<Npc>();
        void OnEnable() => All.Add(this);
        void OnDisable() { All.Remove(this); if (Talking == this) Talking = null; }
        public static int Talks;
        Transform _body;
        CharacterVisual _visual;

        void Start()
        {
            if (Own) return;
            _body = new GameObject("Body").transform; _body.SetParent(transform, false);
            if (Look != "" || Citizens.Get(Id) is { Look: not "" }) _visual = Folk.Wear(_body, Look, Id); else _visual = CharacterVisual.Attach(_body, Role == "healer" ? "villager_f" : "villager_m", 1f, Role == "healer" ? new Color(0.5f, 0.7f, 0.5f) : Role == "smith" ? new Color(0.6f, 0.45f, 0.35f) : new Color(0.7f, 0.65f, 0.55f), false);   // villagers: no weapon
            if (_visual == null) { var c = GameObject.CreatePrimitive(PrimitiveType.Capsule); c.transform.SetParent(_body, false); c.transform.localPosition = Vector3.up; }
            var col = gameObject.AddComponent<CapsuleCollider>(); col.center = Vector3.up; col.height = 2f; col.radius = 0.4f;
            if (Village.Current != null) { var o = gameObject.AddComponent<UnityEngine.AI.NavMeshObstacle>(); o.shape = UnityEngine.AI.NavMeshObstacleShape.Capsule; o.center = Vector3.up; o.radius = 0.4f; o.height = 2f; o.carving = false; }   // villagers walk round, not through
        }

        void Update()
        {
            var pc = PlayerController.Instance; if (pc == null) return;
            var d = pc.transform.position - transform.position; if (Mathf.Abs(d.y) > (Own ? 9f : 1.8f)) { if (Talking == this) Talking = null; return; } d.y = 0f;   // not through a ceiling
            if (!Own && d.magnitude < 6f && d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), Time.deltaTime * 4f);
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (d.magnitude < Reach && ((kb != null && kb.eKey.wasPressedThisFrame) || Pad.Use) && !Hud.PanelOpen && !PauseMenu.Open) { if (Talking == this) { if (!Pad.Active) { if (Chat.Waiting) Chat.Next(); else Close(); } } else if (Talking == null) Talk(); }
            if (Talking == this && Pad.Back && !PauseMenu.Open) Close();
            if (Talking == this && d.magnitude > Reach + 2f) Close();
        }

        void OnMouseDown() { var pc = PlayerController.Instance; if (pc != null && Vector3.Distance(pc.transform.position, transform.position) < Reach + 1f) Talk(); }

        public void Talk() { Talking = this; Talks++; QuestBook.Event(ObjectiveKind.Talk, Id); Sfx.Play("ui", transform.position); }
        public static void Close() { Chat.Stop(); Talking = null; }

        /// <summary>The talk window (Profile.cs): portrait, life, quest line, three questions, what can be done. Drawn by Hud.</summary>
        public void DrawDialog() => Profile.Draw(this);
    }
}
