using System;
using System.Collections.Generic;
using UnityEngine;

namespace TypeO
{
    /// <summary>
    /// The chat of the online game, on the left side. Enter opens it, Enter sends, Escape closes. The website shows the same lines (homepage/server/src/lib/talk.js has the rules).
    /// While somebody writes no key reaches the game: every script asks Pad.Keys, and Pad.Keys has no keyboard then.
    /// </summary>
    public sealed class Talk : MonoBehaviour
    {
        [Serializable] public sealed class Line { public long Id; public string Name = "", Text = ""; public bool Web; [NonSerialized] public float At; }
        [Serializable] sealed class In { public Line[] list; public long[] gone; }

        /// <summary>The player writes right now.</summary>
        public static bool On { get; private set; } public static readonly List<Line> Lines = new List<Line>(); public static string Text = "";
        static float _shut; static bool _focus; static GameInput _held; static GUIStyle _line, _field; const int Keep = 60; const float Stay = 14f;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { On = false; Lines.Clear(); Text = ""; _shut = 0; _held = null; _line = _field = null; }

        public static void Clear() { Lines.Clear(); Text = ""; Close(); }
        /// <summary>What the server says: new lines and lines that an admin took away.</summary>
        public static void Hear(string json)
        {
            In m; try { m = JsonUtility.FromJson<In>(json); } catch (Exception) { return; }
            if (m.gone != null) foreach (var id in m.gone) Lines.RemoveAll(l => l.Id == id); bool first = Lines.Count == 0;
            if (m.list != null) foreach (var l in m.list) { if (Lines.Exists(o => o.Id == l.Id)) continue; l.At = Time.unscaledTime; Lines.Add(l); if (!first && l.Name != Online.Hero?.name) Sfx.Play("ui", Vector3.zero, 0.25f, 1.3f); }
            Lines.Sort((a, b) => a.Id.CompareTo(b.Id)); if (Lines.Count > Keep) Lines.RemoveRange(0, Lines.Count - Keep);
        }

        static bool Free => Online.Playing && !Hud.PanelOpen && !PauseMenu.Open && Npc.Talking == null && Remnant.Open == null && !Pad.Typing;
        public static void Open() { if (On || !Free) return; On = true; _focus = true; _held = PlayerController.Instance?.Input; _held?.Hold(true); }
        public static void Close() { if (!On) return; On = false; _shut = Time.unscaledTime; _held?.Hold(false); _held = null; }
        public static void Send() { var t = Text.Trim(); Text = ""; Close(); if (t != "") Online.Speak(t); }

        void OnDisable() => Close();
        void Update()
        {
            if (On) { if (!Free || PlayerController.Instance == null || PlayerController.Instance.Input != _held) Close(); return; }
            var kb = Pad.Keys; if (kb != null && Time.unscaledTime - _shut > 0.2f && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)) Open();
        }

        void OnGUI()
        {
            if (!Free && !On) return; GUI.depth = 2; Kit.Styles(); float sc = Mathf.Max(0.5f, Settings.UiScale); var was = GUI.matrix; GUI.matrix = Matrix4x4.Scale(new Vector3(sc, sc, 1f)); float H = Screen.height / sc; const float W = 430f;
            // richText is off: what people write is text and nothing else
            _line ??= new GUIStyle(Kit.Text) { richText = false, wordWrap = true, fontSize = 16, alignment = TextAnchor.UpperLeft, padding = new RectOffset(0, 0, 0, 0) };
            _field ??= new GUIStyle(GUI.skin.textField) { font = Kit.Plain, fontSize = 17, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(10, 10, 0, 0), normal = { textColor = Kit.Bone, background = Texture2D.blackTexture }, focused = { textColor = Color.white, background = Texture2D.blackTexture }, hover = { textColor = Color.white, background = Texture2D.blackTexture } };
            var box = new Rect(22f, H - 250f, W, 34f); float y = box.y - 8f, top = On ? H - 620f : H - 460f; if (On) Kit.Fill(new Rect(box.x - 10, top - 8, W + 20, box.yMax - top + 16), new Color(0.03f, 0.022f, 0.02f, 0.82f));
            for (int i = Lines.Count - 1; i >= 0; i--)
            {
                var l = Lines[i]; float a = On ? 1f : Mathf.Clamp01((Stay - (Time.unscaledTime - l.At)) / 2f); if (a <= 0f) break; string t = $"{l.Name}{(l.Web ? " (website)" : "")}: {l.Text}"; var c = new GUIContent(t); float h = _line.CalcHeight(c, W); y -= h + 3f; if (y < top) break; var r = new Rect(box.x, y, W, h);
                _line.normal.textColor = new Color(0f, 0f, 0f, a * 0.9f); GUI.Label(new Rect(r.x + 1.2f, r.y + 1.2f, r.width, r.height), c, _line); _line.normal.textColor = l.Web ? new Color(0.68f, 0.84f, 1f, a) : new Color(0.98f, 0.92f, 0.8f, a); GUI.Label(r, c, _line);
            }
            if (On)
            {
                var e = Event.current; if (e.type == EventType.KeyDown && e.keyCode is KeyCode.Return or KeyCode.KeypadEnter) { e.Use(); Send(); GUI.matrix = was; return; } if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { e.Use(); Close(); GUI.matrix = was; return; } if (e.type == EventType.MouseDown && !box.Contains(e.mousePosition)) Close();
                Kit.Fill(new Rect(box.x - 2, box.y - 2, box.width + 4, box.height + 4), Kit.Gold); Kit.Fill(box, new Color(0.05f, 0.045f, 0.04f, 1f)); GUI.SetNextControlName("talk"); Text = GUI.TextField(box, Text, 200, _field); if (_focus) { GUI.FocusControl("talk"); if (e.type == EventType.Repaint) _focus = false; }
            }
            GUI.matrix = was;
        }
    }
}
