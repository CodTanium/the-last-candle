using System.Collections.Generic;
using System.Linq;
using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>Two things done in the right order wake a third, stronger one. Blows, spells, dodges and parries report here; the list is shown under Skills (K), Combos. Found combos are kept in the save.</summary>
    public static class Combos
    {
        public sealed class Combo { public string Id, Name, First, Then, Text, Elem, Icon; }
        /// <summary>First and Then: blow, third (3rd blow), spin (5th blow), sunder, leap, dodge, parry, or an element or kind of a spell.</summary>
        public static readonly Combo[] All =
        {
            new Combo { Id = "star", Name = "Falling Star", First = "leap", Then = "fire", Text = "Leap, then a fire spell: a burning stone falls where you aim", Elem = "fire", Icon = "sp_explosion-orange-1" },
            new Combo { Id = "psalm", Name = "Threefold Psalm", First = "third", Then = "fireball", Text = "Third blow, then Ember Psalm: four more bolts fly", Elem = "fire", Icon = "sp_wild-orange-1" },
            new Combo { Id = "shatter", Name = "Shatter", First = "ice", Then = "sunder", Text = "An ice spell, then the heavy blow: everything chilled breaks", Elem = "ice", Icon = "sp_wind-blue-1" },
            new Combo { Id = "storm", Name = "Storm Step", First = "dodge", Then = "sunder", Text = "Dodge, then the heavy blow: lightning leaps from body to body", Elem = "energy", Icon = "sp_wind-sky-2" },
            new Combo { Id = "thorns", Name = "Ring of Thorns", First = "spikes", Then = "spin", Text = "Grave Thorns, then the fifth blow: thorns rise all round you", Elem = "earth", Icon = "sp_leaf-jade-1" },
            new Combo { Id = "answer", Name = "Holy Answer", First = "parry", Then = "holy", Text = "Parry, then a holy spell: light strikes everybody near you", Elem = "holy", Icon = "sp_runes-royal-1" },
            new Combo { Id = "harvest", Name = "Blood Harvest", First = "spin", Then = "dark", Text = "Fifth blow, then a dark spell: takes life from everybody near you", Elem = "bleed", Icon = "sp_horror-red-1" },
            new Combo { Id = "maelstrom", Name = "Maelstrom", First = "holy", Then = "spin", Text = "A holy spell, then the fifth blow: a whirl drags them in", Elem = "dark", Icon = "sp_runes-magenta-2" },
        };
        public const float Window = 2.6f; static readonly List<(string what, float at)> _did = new List<(string, float)>(); static readonly Dictionary<string, float> _ready = new Dictionary<string, float>(); public static int Made; public static string Last = "";
        public static bool Known(string id) => LootChest.Taken.Contains("combo_" + id);
        /// <summary>The combo that the last thing you did has opened, for the hint in the HUD.</summary>
        public static Combo Open => _did.Count == 0 ? null : All.FirstOrDefault(c => Known(c.Id) && Ready(c) && _did.Any(d => d.what == c.First && Time.time - d.at < Window));
        /// <summary>The words for the second half of a combo.</summary>
        public static string Way(string then) => then switch { "fire" => "a fire spell", "fireball" => "Ember Psalm", "sunder" => "the heavy blow", "spin" => "the fifth blow", "holy" => "a holy spell", "dark" => "a dark spell", _ => then };
        static bool Ready(Combo c) => !_ready.TryGetValue(c.Id, out var t) || Time.time > t; public static void Reset() { _did.Clear(); _ready.Clear(); Made = 0; Last = ""; }

        public static void Did(string what, string elem = "", string kind = "", Vector3 dir = default, float dist = 0f)
        {
            _did.RemoveAll(d => Time.time - d.at > Window || d.at > Time.time); if (elem == "frost") elem = "ice"; if (elem == "shadow") elem = "dark"; var now = new List<string> { what }; if (what == "spell") { now.Add(elem); now.Add(kind); }
            foreach (var c in All) if (now.Contains(c.Then) && Ready(c) && _did.Any(d => d.what == c.First)) { _did.Clear(); _ready[c.Id] = Time.time + 4f; Wake(c, dir, dist); return; }
            foreach (var n in now) if (n != "" && n != "spell") _did.Add((n, Time.time));
        }

        static void Wake(Combo c, Vector3 dir, float dist)
        {
            var pc = PlayerController.Instance; if (pc == null || !pc.Actor.Alive) return; Made++; Last = c.Id; var p = pc.Power; var at = pc.transform.position; if (dir.sqrMagnitude < 0.01f) dir = pc.transform.forward; var col = HeroPower.Glow(c.Elem); float b = SetPowers.Base(pc) * (1f + pc.Actor.Stats[StatId.SpellPower] * 0.5f); var h = new HitSpec { BaseDamage = b * 3f, PoiseDamage = 40f, Weight = 0.8f, Force = 5f }; p.Imbue(ref h, c.Elem, 1.5f);
            bool isNew = !Known(c.Id); if (isNew) { LootChest.Taken.Add("combo_" + c.Id); Hud.Toast("New combo: " + c.Name + "  (Skills, Combos)"); } QuestBook.Event(ObjectiveKind.Reach, "combo"); FloatingText.Say(at + Vector3.up * 3f, c.Name.ToUpper(), Color.Lerp(col, Color.white, 0.35f), 22); FlashLight.At(at + Vector3.up * 2f, col, 22f, 10f, 0.4f);
            switch (c.Id)
            {
                case "star": p.StartCoroutine(Spells.Meteor(at + dir * Mathf.Clamp(dist, 2f, 10f), h, 3.6f, col)); break;
                case "psalm": h.BaseDamage = b * 1.4f; foreach (var a in new[] { -24f, -12f, 12f, 24f }) SpellBolt.Fire(at + Vector3.up * 1.25f + dir * 0.7f, Quaternion.Euler(0, a, 0) * dir, 16f, h, pc.Actor, col, 1.8f, 0.24f, false); break;
                case "shatter": Strike.Shock(at + Vector3.up * 0.3f, 7f, new Color(col.r, col.g, col.b, 0.8f)); Sfx.Play("stone", at, 0.9f, 1.7f); foreach (var t in Actor.Query(at, dir, 7f, 360f, Team.Player)) { var k = h; k.BaseDamage *= t.Status.Frozen ? 2.2f : 1f; t.TakeHit(k, pc.Actor, at); Strike.Star4(t.transform.position + Vector3.up, 1.6f, col); } break;
                case "storm": { var t = Actor.Query(at, dir, 8f, 360f, Team.Player).OrderBy(x => (x.transform.position - at).sqrMagnitude).FirstOrDefault(); if (t != null) { Spells.Bolt(at + Vector3.up * 1.3f, t.transform.position + Vector3.up, col); h.BaseDamage = b * 2f; t.TakeHit(h, pc.Actor, at); Spells.Leap(t, b * 2f, 7, col, p); } } break;
                case "thorns": h.BaseDamage = b * 1.6f; for (int i = 0; i < 8; i++) { var d = Quaternion.Euler(0, i * 45f, 0) * dir; StoneThorns.Line(at + d * 1.6f, d, 3, h, pc.Actor, col); } Sfx.Play("stone", at, 1f, 0.6f); break;
                case "answer": { int n = 0; foreach (var t in Actor.Query(at, dir, 8f, 360f, Team.Player)) { if (n++ >= 7) break; Spells.Light(t.transform.position, b * 2.4f, 1.3f); t.Status.AddStun(0.8f); } } break;
                case "harvest": { int n = 0; h.BaseDamage = b * 2f; foreach (var t in Actor.Query(at, dir, 6f, 360f, Team.Player)) { t.TakeHit(h, pc.Actor, at); if (n++ < 6) SoulOrb.Rise(t.transform.position + Vector3.up, 0.2f + n * 0.05f); } pc.Actor.Health.Heal(pc.Actor.Health.Max * Mathf.Min(0.25f, 0.05f * n)); Strike.Shock(at + Vector3.up * 0.5f, 6f, new Color(col.r, col.g, col.b, 0.7f)); } break;
                case "maelstrom": p.StartCoroutine(Spells.Vortex(at + dir * 2.5f, h, col, 1.6f)); break;
            }
        }
    }
}
