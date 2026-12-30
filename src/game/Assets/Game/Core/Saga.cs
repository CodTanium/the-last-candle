using System;
using System.Collections.Generic;
using System.Linq;

namespace TypeO.Core
{
    /// <summary>The long quest lines that give the legendary sets, read from Resources/Data/saga.txt. Each part needs the one before and pays with one piece.</summary>
    public static class Saga
    {
        public sealed class Line { public string Set = "", Name = "", Giver = ""; public readonly List<QuestDef> Parts = new List<QuestDef>(); }
        public static List<Line> Read(string text)
        {
            var all = new List<Line>(); foreach (var raw in (text ?? "").Split('\n'))
            {
                var l = raw.Trim(); if (l == "" || l[0] == '#') continue; var p = l.Split('|'); if (p[0] == "S" && p.Length >= 4) { all.Add(new Line { Set = p[1], Name = p[2], Giver = p[3] }); continue; }
                if (p[0] != "Q" || p.Length < 7 || all.Count == 0) continue; var s = all[all.Count - 1]; int xp = int.Parse(p[3]);
                var q = new QuestDef { Id = $"saga_{s.Set}_{s.Parts.Count + 1}", Title = p[1], Reward = p[2], Giver = s.Giver, Requires = s.Parts.Count > 0 ? s.Parts[s.Parts.Count - 1].Id : "", Xp = xp, Gold = xp, Intro = p[5], Outro = p[6] };
                foreach (var g in p[4].Split(';')) { var o = g.Split(new[] { ',' }, 4).Select(x => x.Trim()).ToArray(); q.Objectives.Add(new Objective { Kind = o[0] switch { "kill" => ObjectiveKind.Kill, "clear" => ObjectiveKind.ClearCamp, "talk" => ObjectiveKind.Talk, _ => ObjectiveKind.Reach }, Target = o[1], Need = int.Parse(o[2]), Text = o[3] }); } s.Parts.Add(q);
            }
            return all;
        }
    }
}
