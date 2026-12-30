using UnityEngine;

namespace TypeO
{
    /// <summary>
    /// The size of every part of the screen (Settings, "Size of the screen parts"). Settings.UiScale makes all of it bigger; here each part has its own factor.
    /// A part is drawn between Push and End: it grows from its own corner or edge, so it stays where it belongs.
    /// </summary>
    public static class UiSize
    {
        public enum Part { Globes, Bar, Spells, Map, Quests, Goal, Names, Bars, Numbers, Messages, Windows }
        public static readonly string[] Titles = { "Health and mana globes", "Skill bar, flask, dodge", "Spells", "Map", "Quests and goal line", "Goal marker", "Names, speech, loot", "Monster and boss bars", "Damage numbers", "Messages and help", "Windows and talk" };
        public const float Min = 0.5f, Max = 2f, Normal = 0.8f; static readonly float[] _k = Fresh();
        static float[] Fresh() { var a = new float[Titles.Length]; for (int i = 0; i < a.Length; i++) a[i] = 1f; return a; }
        public static float Get(Part p) => _k[(int)p];
        public static void Set(Part p, float v) => _k[(int)p] = Mathf.Clamp(v, Min, Max);
        /// <summary>Every part back to its own normal size (all = the size of everything too).</summary>
        public static void Reset(float everything = Normal) { for (int i = 0; i < _k.Length; i++) _k[i] = 1f; Settings.UiScale = everything; }
        public static void Load() { for (int i = 0; i < _k.Length; i++) _k[i] = Mathf.Clamp(PlayerPrefs.GetFloat("ui_" + (Part)i, 1f), Min, Max); }
        public static void Save() { for (int i = 0; i < _k.Length; i++) PlayerPrefs.SetFloat("ui_" + (Part)i, _k[i]); }

        /// <summary>From here on everything is drawn bigger or smaller around the point (x, y). Give the result back to End.</summary>
        public static Matrix4x4 Push(Part p, float x, float y, float limit = Max) { var keep = GUI.matrix; float k = Mathf.Min(Get(p), limit); if (!Mathf.Approximately(k, 1f)) GUI.matrix = keep * Matrix4x4.TRS(new Vector3(x * (1f - k), y * (1f - k), 0f), Quaternion.identity, new Vector3(k, k, 1f)); return keep; }
        public static void End(Matrix4x4 keep) => GUI.matrix = keep;
        /// <summary>The size the skill bar really gets: the bar with a globe on each side is never wider than the screen.</summary>
        public static float BarK(float W) => Mathf.Min(Get(Part.Bar), Mathf.Max(0.4f, (W - 20f - 2f * 178f * Get(Part.Globes)) / 570f));
        /// <summary>How much higher (or lower) than normal the skill bar with its spells reaches: lines above it move along.</summary>
        public static float BarRise(float W) { float k = BarK(W); return 112f * k + 74f * k * Get(Part.Spells) - 186f; }
        public static float GlobeRise => 213f * (Get(Part.Globes) - 1f);
    }
}
