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
            if (Look != "") _visual = Folk.Wear(_body, Look); else _visual = CharacterVisual.Attach(_body, Role == "healer" ? "villager_f" : "villager_m", 1f, Role == "healer" ? new Color(0.5f, 0.7f, 0.5f) : Role == "smith" ? new Color(0.6f, 0.45f, 0.35f) : new Color(0.7f, 0.65f, 0.55f), false);   // villagers: no weapon
            if (_visual == null) { var c = GameObject.CreatePrimitive(PrimitiveType.Capsule); c.transform.SetParent(_body, false); c.transform.localPosition = Vector3.up; }
            var col = gameObject.AddComponent<CapsuleCollider>(); col.center = Vector3.up; col.height = 2f; col.radius = 0.4f;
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

        static Npc _said; static string _text = ""; static float _saidAt;
        /// <summary>The talk window: a face, a name, the words written out, and what can be done (drawn by Hud).</summary>
        public void DrawDialog()
        {
            var keep = Kit.Begin(0.28f, new Rect(250, 520, 1100, 350)); var log = QuestBook.Log; var pc = PlayerController.Instance; var turnIn = log?.TurnInAt(Id); var offer = turnIn == null ? log?.OfferFrom(Id) : null; string text = turnIn != null ? turnIn.Outro : offer != null ? offer.Intro : Idle; bool chat = Chat.On; if (chat) { text = Chat.Text; turnIn = offer = null; } if (_said != this || _text != text) { _said = this; _text = text; _saidAt = Time.unscaledTime; }
            var w = new Rect(250, 520, 1100, 350); Kit.Window(w, null); var face = new Rect(w.x + 26, w.y + 26, 226, 298); Kit.Fill(new Rect(face.x - 3, face.y - 3, face.width + 6, face.height + 6), Kit.Bronze); Kit.Fill(face, new Color(0.05f, 0.04f, 0.035f)); var pic = HeroPortrait.Picture; if (pic != null) GUI.DrawTexture(face, pic, ScaleMode.ScaleAndCrop); UiArt.Draw(face, Kit.Edge, new Color(0, 0, 0, 0.8f));
            float x = face.xMax + 28, ww = w.xMax - x - 32; UiText.Label(new Rect(x, w.y + 22, ww, 36), DisplayName, Kit.Head); Kit.Right.normal.textColor = Kit.Soft; UiText.Label(new Rect(x, w.y + 28, ww, 24), Merchant != "" ? "Trader" : Service == "smith" ? "Smith" : Role == "healer" ? "Healer" : "", Kit.Right); Kit.Right.normal.textColor = Kit.Bone; Kit.Fill(new Rect(x, w.y + 62, ww, 1), Kit.Bronze); int n = Mathf.Min(text.Length, (int)((Time.unscaledTime - _saidAt) * 110f)); Kit.Text.fontSize = 19; UiText.Label(new Rect(x, w.y + 76, ww, 120), text.Substring(0, n), Kit.Text); Kit.Text.fontSize = 17;
            var q = turnIn ?? offer; if (q != null) { var b = new Rect(x, w.y + 196, ww, 72); Kit.Fill(b, new Color(0.03f, 0.022f, 0.018f, 0.6f)); Kit.Fill(new Rect(b.x, b.y, 3, b.height), turnIn != null ? new Color(0.45f, 1f, 0.5f) : Kit.Gold); Kit.Right.alignment = TextAnchor.MiddleLeft; UiText.Label(new Rect(b.x + 14, b.y + 6, ww, 22), (turnIn != null ? "Quest done: " : "Quest: ") + q.Title, Kit.Right); Kit.Right.alignment = TextAnchor.MiddleRight; UiText.Label(new Rect(b.x + 14, b.y + 28, ww - 24, 20), string.Join("   ", q.Objectives.ConvertAll(o => o.Text)), Kit.Dim); Kit.Dim.normal.textColor = new Color(1f, 0.8f, 0.4f); UiText.Label(new Rect(b.x + 14, b.y + 48, ww, 20), $"Reward: {q.Xp} xp, {q.Gold} ashes", Kit.Dim); Kit.Dim.normal.textColor = Kit.Soft; }
            float bx = x, by = w.yMax - 66; bool B(string t, float bw) { var r = new Rect(bx, by, bw, 40); bx += bw + 12; return Kit.Button(r, t); }
            if (chat) { var c = Chat.Choices; if (Chat.Waiting) { if (B(Pad.Active ? "Go on" : "Go on (E)", 150)) Chat.Next(); } else for (int i = 0; i < c.Count; i++) if (Kit.Button(new Rect(x, w.y + 158 + i * 42, ww - 170, 36), c[i].Line.TextWithoutCharacterName.Text)) { Chat.Pick(i); break; } }
            else if (Chat.Knows(Id) && B("Talk", 110)) Chat.Begin(Id);
            if (chat) { if (Kit.Button(new Rect(w.xMax - 162, by, 130, 40), "Leave")) Close(); Kit.End(keep); return; }
            if (turnIn != null) { if (B("Complete quest", 190)) QuestBook.TurnIn(turnIn.Id); } else if (offer != null && B("Accept", 150)) { QuestBook.Accept(offer.Id); Juice.Quest(false); Hud.Toast("New quest: " + offer.Title); }
            if (Merchant != "" && B("Trade", 120)) { Close(); BackpackUi.Show(BackpackUi.Mode.Shop, Merchant); } else if (Service == "smith" && B("Enchant", 140)) { Close(); BackpackUi.Show(BackpackUi.Mode.Enchant); }
            if (Merchant == "" && !Own && turnIn == null && B("Sell", 90)) { Close(); BackpackUi.Buyer(DisplayName); }
            if (Role == "healer" && pc != null && B("Heal and refill", 180)) { pc.Potions.Refill(pc.Potions.Max); pc.Actor.Health.Heal(9999f); Hud.Toast("Healed, flasks refilled"); }
            if (Kit.Button(new Rect(w.xMax - 162, by, 130, 40), Pad.Active ? "Leave (B)" : "Leave (E)")) Close(); Kit.End(keep);
        }
    }
}
