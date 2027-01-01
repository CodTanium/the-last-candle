using System;
using System.Collections.Generic;
using System.Linq;

namespace TypeO.Core
{
    /// <summary>What auto farmin works on: "seed" = this seed on every free bed until no seed is left, "make" = this product, Left times. Mark = the step that was interrupted, Part = how far it was, Items = the farm things at that moment. Saved with the hero.</summary>
    public sealed class FarmGoal
    {
        public string Kind = "seed", Id = "", Mark = ""; public int Left, Total, Items; public float Part;
        public string Line() => string.Join("|", "f", "g", Kind, Id, Left.ToString(), Total.ToString(), Mark, Part.ToString("0.##", Farming.Inv), Items.ToString());
        public static FarmGoal Read(string[] p) => p.Length < 9 || (p[2] == "seed" ? Farming.Seed(p[3]) == null : FarmPlan.Recipe(p[3]) == null) ? null : new FarmGoal { Kind = p[2], Id = p[3], Left = int.Parse(p[4]), Total = int.Parse(p[5]), Mark = p[6], Part = float.Parse(p[7], Farming.Inv), Items = int.Parse(p[8]) };
    }
    public enum FarmJob { Bed, Make, Wait, Stop, Done }
    /// <summary>The next thing to do. Key names it, so that an interrupted step is found again.</summary>
    public struct FarmTask { public FarmJob Job; public int Bed; public BedStep Step; public string Seed, Text; public FarmRecipe Recipe; public string Key => Job == FarmJob.Bed ? $"b{Bed}:{Step}" : Job == FarmJob.Make ? "m:" + Recipe.Id : ""; }

    /// <summary>
    /// Thinks for the farmer: what can be made of what is there, what is missing, what comes next. Counts backwards from the product to the seed (pie: flour: grain: wheat), and looks at the beds every time anew:
    /// so it always goes on from where things are, also after a pause or when somebody else has watered. It never buys anything.
    /// </summary>
    public sealed class FarmPlan
    {
        public readonly List<(FarmRecipe r, int n)> Crafts = new List<(FarmRecipe, int)>(); /// <summary>Seed id: pieces of the crop that are missing.</summary>
        public readonly Dictionary<string, int> Short = new Dictionary<string, int>(); /// <summary>Levels and skills that are missing.</summary>
        public readonly List<string> Blocks = new List<string>(); public bool Now => Short.Count == 0 && Blocks.Count == 0; public int Missing => Short.Values.Sum();
        readonly Dictionary<string, int> _stock = new Dictionary<string, int>(); FarmState _s; Func<string, int> _have;
        public static FarmRecipe Recipe(string id) => Farming.Recipes.FirstOrDefault(r => r.Out == id);

        public static FarmPlan For(FarmState s, Func<string, int> have, FarmRecipe r, int times = 1) { var p = new FarmPlan { _s = s, _have = have }; p.Craft(r, times); return p; }
        void Craft(FarmRecipe r, int n)
        {
            if (_s.Level < r.Level) Block($"{ItemDb.Get(r.Out)?.name}: farmin level {r.Level}"); else if (r.Needs != "" && _s.Rank(r.Needs) == 0) Block("needs " + Farming.Node(r.Needs).Name); foreach (var (item, k) in r.In) Need(item, k * n); Crafts.Add((r, n));
        }
        void Block(string s) { if (!Blocks.Contains(s)) Blocks.Add(s); }
        void Need(string item, int n)
        {
            if (!_stock.TryGetValue(item, out int have)) have = _have(item); int use = Math.Min(have, n); _stock[item] = have - use; n -= use; if (n <= 0) return; var r = Recipe(item);
            if (r == null) { var id = item.StartsWith("crop_") ? item.Substring(5) : item; Short[id] = (Short.TryGetValue(id, out var v) ? v : 0) + n; return; } int times = (n + r.Count - 1) / r.Count; Craft(r, times); _stock[item] += times * r.Count - n;
        }
        /// <summary>How many can be made at once, without growing anything.</summary>
        public static int Most(FarmState s, Func<string, int> have, FarmRecipe r, int top = 20) { int n = 0; while (n < top && For(s, have, r, n + 1).Now) n++; return n; }
        /// <summary>"2 carrot, 1 cabbage"</summary>
        public string Lacks => Blocks.Count > 0 ? Blocks[0] : string.Join(", ", Short.Select(k => $"{k.Value} {Farming.Seed(k.Key)?.Name}"));
        /// <summary>Why the missing crops cannot be grown either; "" = they grow already or the seeds are there.</summary>
        public string Trouble { get { if (Blocks.Count > 0) return Blocks[0]; foreach (var k in Short) if (Growing(_s, k.Key) < k.Value) { var t = Plant(_s, _have, k.Key); if (t.Job == FarmJob.Stop) return t.Text; } return ""; } }

        /// <summary>What the beds will give of this crop, counted carefully.</summary>
        static int Growing(FarmState s, string seed) { int n = 0; for (int i = 0; i < s.Beds.Length; i++) if (s.Beds[i].Seed == seed && s.Shut(i) == "") n += Math.Max(1, (int)(s.Beds[i].Def.Yield * 0.8f)); return n; }
        public static string BedName(int i) => i == Farming.Dome ? "the moon bed" : $"bed {i + 1}"; static string Verb(BedStep s) => s switch { BedStep.Plough => "Plough", BedStep.Feed => "Compost on", BedStep.Sow => "Sow", BedStep.Water => "Water", BedStep.Weed => "Weed", _ => "Harvest" };
        static FarmTask Bed(FarmState s, int i, string seed = "") { var step = s.Next(i); return new FarmTask { Job = FarmJob.Bed, Bed = i, Step = step, Seed = seed, Text = $"{Verb(step)} {BedName(i)}" }; }
        static FarmTask Say(FarmJob j, string t) => new FarmTask { Job = j, Bed = -1, Text = t };

        /// <summary>The next step to get this seed into the ground.</summary>
        static FarmTask Plant(FarmState s, Func<string, int> have, string seed, Func<int, float> far = null)
        {
            var d = Farming.Seed(seed); string why = ""; int best = -1; float at = float.MaxValue; bool full = false; for (int i = 0; i < s.Beds.Length; i++)
            {
                if (s.Shut(i) != "") continue; if (!s.CanSow(i, d, out var w)) { if (why == "" || i == 0) why = w; continue; } var n = s.Next(i); if (n is not (BedStep.Plough or BedStep.Feed or BedStep.Sow)) { full = true; continue; }
                float f = (far?.Invoke(i) ?? i) + (n == BedStep.Plough ? 1000f : 0f) - (s.Goal != null && s.Goal.Mark == $"b{i}:{n}" ? 5000f : 0f); if (f < at) { at = f; best = i; }   // a bed that is begun is finished first
            }
            if (best < 0 && !full) return Say(FarmJob.Stop, $"{d.Name}: {(why == "" ? "no bed for it" : why)}"); if (have(d.SeedItem) < 1) return Say(FarmJob.Stop, $"No {d.Name} seed left. The seed chest sells it for {d.SeedPrice} ashes"); return best < 0 ? Say(FarmJob.Wait, "All beds are full") : Bed(s, best, seed);
        }
        /// <summary>What the goal itself wants next, without the care of the other beds.</summary>
        static FarmTask Aim(FarmState s, Func<string, int> have, Func<int, float> far)
        {
            var g = s.Goal; if (g.Kind == "seed") { var t = Plant(s, have, g.Id, far); if (t.Job == FarmJob.Stop && have("seed_" + g.Id) < 1 && Growing(s, g.Id) > 0) return Say(FarmJob.Wait, "All seeds are in the ground"); return t.Job == FarmJob.Stop && g.Left > 0 && have("seed_" + g.Id) < 1 ? Say(FarmJob.Done, $"All {Farming.Seed(g.Id).Name} seeds are farmed") : t; }
            if (g.Left <= 0) return Say(FarmJob.Done, $"{ItemDb.Get(g.Id)?.name}: done"); var p = For(s, have, Recipe(g.Id), g.Left); if (p.Blocks.Count > 0) return Say(FarmJob.Stop, p.Blocks[0]); FarmTask? wait = null;
            foreach (var k in p.Short) { if (Growing(s, k.Key) >= k.Value) { wait ??= Say(FarmJob.Wait, $"{Farming.Seed(k.Key).Name} is growing"); continue; } var t = Plant(s, have, k.Key, far); if (t.Job != FarmJob.Wait) return t; wait ??= t; }
            foreach (var (r, _) in p.Crafts) if (s.CanMake(r, have, out _)) return new FarmTask { Job = FarmJob.Make, Bed = -1, Recipe = r, Text = $"Make {ItemDb.Get(r.Out)?.name}" }; return wait ?? Say(FarmJob.Stop, "Something is missing: " + p.Lacks);
        }
        /// <summary>The next thing to do: first what was interrupted, then what the beds need, then the goal.</summary>
        public static FarmTask Next(FarmState s, Func<string, int> have, Func<int, float> far)
        {
            var g = s.Goal; if (g == null) return Say(FarmJob.Done, ""); var aim = Aim(s, have, far); if (g.Mark != "" && aim.Key == g.Mark || aim.Job == FarmJob.Done && g.Kind == "make") return aim; int best = -1; float at = float.MaxValue;
            for (int i = 0; i < s.Beds.Length; i++) { var n = s.Next(i); if (n is not (BedStep.Harvest or BedStep.Water or BedStep.Weed)) continue; float f = far(i) - (g.Mark == $"b{i}:{n}" ? 5000f : 0f); if (f < at) { at = f; best = i; } } return best >= 0 ? Bed(s, best) : aim;
        }
        /// <summary>One number for all farm things: another number = something changed.</summary>
        public static int Sum(Func<string, int> have) { unchecked { int h = 17; foreach (var s in Farming.Seeds) h = h * 31 * 31 + have(s.SeedItem) * 31 + have(s.CropItem); foreach (var k in Farming.Made.Keys) h = h * 31 + have(k); return h; } }
    }
}
