using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace TypeO.Core
{
    /// <summary>
    /// Save system (guide 26.6): plain text, versioned, with a checksum. Writes save.tmp, keeps the previous file as
    /// save.bak, then swaps. Load validates the checksum and falls back to the backup, so a crash mid-write never loses
    /// a character. No engine types: tested in tests/CoreTests.
    /// </summary>
    public sealed class SaveData
    {
        public const int CurrentVersion = 2;
        public int Version = CurrentVersion, Level = 1, SkillPoints, Gold, Materials;
        public float Xp, HealthFraction = 1f;
        public string Map = "";
        /// <summary>Backpack, stash, worn gear, masteries (one text line each).</summary>
        public List<string> Pack = new List<string>();
        public Dictionary<string, int> Tree = new Dictionary<string, int>();
        public Dictionary<string, string> Quests = new Dictionary<string, string>();   // QuestLog.Snapshot

        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public string Serialize()
        {
            var sb = new StringBuilder();
            sb.Append("version=").Append(Version).Append('\n');
            sb.Append("level=").Append(Level).Append('\n');
            sb.Append("xp=").Append(Xp.ToString("R", Inv)).Append('\n');
            sb.Append("points=").Append(SkillPoints).Append('\n');
            sb.Append("gold=").Append(Gold).Append('\n');
            sb.Append("materials=").Append(Materials).Append('\n');
            sb.Append("health=").Append(HealthFraction.ToString("R", Inv)).Append('\n');
            sb.Append("map=").Append(Map.Replace("\n", "")).Append('\n');
            foreach (var kv in Tree) sb.Append("tree=").Append(kv.Key).Append(':').Append(kv.Value).Append('\n');
            foreach (var kv in Quests) sb.Append("quest=").Append(kv.Key).Append('|').Append(kv.Value).Append('\n');
            foreach (var l in Pack) sb.Append("pack=").Append(l).Append('\n');
            var body = sb.ToString();
            return body + "checksum=" + Checksum(body) + "\n";
        }

        /// <summary>FNV-1a 32 bit over the text before the checksum line.</summary>
        public static string Checksum(string body)
        {
            uint h = 2166136261;
            foreach (char c in body) { h ^= c; h *= 16777619; }
            return h.ToString("x8");
        }

        /// <summary>Parse + validate. Returns null (with the reason) for a corrupt, tampered or too-new file.</summary>
        public static SaveData Parse(string text, out string error)
        {
            error = "";
            if (string.IsNullOrEmpty(text)) { error = "empty"; return null; }
            int ci = text.LastIndexOf("checksum=", StringComparison.Ordinal);
            if (ci < 0) { error = "no checksum"; return null; }
            var body = text.Substring(0, ci);
            if (Checksum(body) != text.Substring(ci + 9).Trim()) { error = "checksum mismatch"; return null; }
            var d = new SaveData();
            try
            {
                foreach (var raw in body.Split('\n'))
                {
                    if (raw.Length == 0) continue;
                    int eq = raw.IndexOf('='); if (eq < 0) continue;
                    string k = raw.Substring(0, eq), v = raw.Substring(eq + 1);
                    switch (k)
                    {
                        case "version": d.Version = int.Parse(v, Inv); break;
                        case "level": d.Level = int.Parse(v, Inv); break;
                        case "xp": d.Xp = float.Parse(v, Inv); break;
                        case "points": d.SkillPoints = int.Parse(v, Inv); break;
                        case "gold": d.Gold = int.Parse(v, Inv); break;
                        case "materials": d.Materials = int.Parse(v, Inv); break;
                        case "health": d.HealthFraction = float.Parse(v, Inv); break;
                        case "map": d.Map = v; break;
                        case "tree": { var t = v.Split(':'); d.Tree[t[0]] = int.Parse(t[1], Inv); break; }
                        case "pack": d.Pack.Add(v); break;
                        case "quest": { int bar = v.IndexOf('|'); if (bar > 0) d.Quests[v.Substring(0, bar)] = v.Substring(bar + 1); break; }
                    }
                }
            }
            catch (Exception e) { error = "parse: " + e.Message; return null; }
            if (d.Version > CurrentVersion) { error = $"save version {d.Version} is newer than the game ({CurrentVersion})"; return null; }
            if (d.Level < 1 || d.Level > Progression.MaxLevel || d.Gold < 0 || d.SkillPoints < 0) { error = "values out of range"; return null; }
            return d;
        }

        /// <summary>Atomic write with one backup generation.</summary>
        public static void WriteFile(string path, SaveData d)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            var tmp = path + ".tmp"; var bak = path + ".bak";
            File.WriteAllText(tmp, d.Serialize(), Encoding.UTF8);
            if (File.Exists(path)) { if (File.Exists(bak)) File.Delete(bak); File.Move(path, bak); }
            File.Move(tmp, path);
        }

        /// <summary>Load the save, or the backup if the save is bad. source = "save" | "backup" | "none".</summary>
        public static SaveData ReadFile(string path, out string source, out string error)
        {
            source = "none"; error = "";
            if (File.Exists(path)) { var d = Parse(File.ReadAllText(path, Encoding.UTF8), out error); if (d != null) { source = "save"; return d; } }
            var bak = path + ".bak";
            if (File.Exists(bak)) { var d = Parse(File.ReadAllText(bak, Encoding.UTF8), out var e2); if (d != null) { source = "backup"; return d; } error += "; backup: " + e2; }
            return null;
        }
    }
}
