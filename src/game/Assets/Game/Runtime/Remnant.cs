using System.Collections.Generic;
using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>Something the dead left behind that can be read: come near, press E, a page opens. Remembered in the save (LootChest.Taken "read_..."), told to the quest book as Reach "remnant". For any level.</summary>
    public sealed class Remnant : MonoBehaviour
    {
        public string Key = "", Title = ""; [TextArea] public string Text = ""; public static readonly List<Remnant> All = new List<Remnant>(); public static Remnant Open { get; private set; } void OnEnable() => All.Add(this); void OnDisable() { All.Remove(this); if (Open == this) Close(); }
        public bool Read => LootChest.Taken.Contains("read_" + Key); public string Prompt => (Read ? "read again: " : "read: ") + Title; float _at; ParticleSystem _glint;
        public bool Near { get { var pc = PlayerController.Instance; return pc != null && (pc.transform.position - transform.position).WithY(0).sqrMagnitude < 4.8f && Mathf.Abs(pc.transform.position.y - transform.position.y) < 2.5f; } }
        void Start()
        {   // a slow cold glint, so the eye finds it
            var g = new GameObject("Glint"); g.transform.SetParent(transform, false); g.transform.localPosition = Vector3.up * 0.5f; _glint = g.AddComponent<ParticleSystem>(); _glint.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var c = new Color(0.45f, 0.85f, 1f, 1f); var m = _glint.main; m.loop = true; m.startLifetime = 1.9f; m.startSpeed = 0.35f; m.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.09f); m.startColor = c; m.maxParticles = 30; m.simulationSpace = ParticleSystemSimulationSpace.World; var e = _glint.emission; e.rateOverTime = 9f; var s = _glint.shape; s.shapeType = ParticleSystemShapeType.Cone; s.rotation = new Vector3(-90, 0, 0); s.angle = 6f; s.radius = 0.35f; _glint.GetComponent<ParticleSystemRenderer>().sharedMaterial = Weather.SoftMaterial(c); _glint.Play();
        }
        void Update()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current; bool use = (kb != null && kb.eKey.wasPressedThisFrame) || Pad.Use; if (Open == this) { if (use && Time.unscaledTime - _at > 0.2f || Pad.Back || !Near) Close(); return; }
            if (use && Open == null && Near && !Hud.PanelOpen && !PauseMenu.Open && Npc.Talking == null) Show();
        }
        public void Show() { Open = this; _at = Time.unscaledTime; Sfx.Play("ui", transform.position); if (!Read) { LootChest.Taken.Add("read_" + Key); QuestBook.Event(ObjectiveKind.Reach, "remnant"); PlayerController.Instance?.Progress.AddXp(15); } var e = _glint.emission; e.rateOverTime = 2f; }
        public static void Close() => Open = null;
        /// <summary>The page (drawn by Hud).</summary>
        public static void Draw()
        {
            var o = Open; if (o == null) return; var w = new Rect(480, 250, 640, 400); var keep = Kit.Begin(0.35f, w); Kit.Window(w, null); UiText.Label(new Rect(w.x + 40, w.y + 30, w.width - 80, 36), o.Title, Kit.Head); Kit.Fill(new Rect(w.x + 40, w.y + 74, w.width - 80, 1), Kit.Bronze); int n = Mathf.Min(o.Text.Length, (int)((Time.unscaledTime - o._at) * 130f)); UiText.Label(new Rect(w.x + 40, w.y + 92, w.width - 80, 230), o.Text.Substring(0, n), Kit.Text);
            if (Kit.Button(new Rect(w.xMax - 190, w.yMax - 62, 150, 40), Pad.Active ? "Close" : "Close (E)")) Close(); Kit.End(keep);
        }
    }
}
