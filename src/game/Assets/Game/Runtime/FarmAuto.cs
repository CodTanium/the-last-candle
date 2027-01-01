using System.Collections.Generic;
using System.Linq;
using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>
    /// Auto farmin: the hero does the whole line by himself, from the plough to the product on the table. Any key, a click, a dodge or a blow stops it; "Continue farmin" stays on the screen and goes on from the same step.
    /// The thinking is in Core/FarmPlan.cs; here are the legs, the hands and the plate on the screen. The goal is saved with the hero.
    /// </summary>
    public sealed class FarmAuto : MonoBehaviour
    {
        public static bool On { get; private set; } public static string Doing { get; private set; } = ""; public static string Why { get; private set; } = ""; static float _since, _health, _part; static bool _skip; static int _tries; static string _last = ""; float _next, _stuck; Vector3 _was; static Rect _hot;
        static FarmState S => FarmBook.S; public static FarmGoal Goal => S.Goal; public static bool Here => FarmBed.Beds.Count > 0;
        static float Far(int i) { var pc = PlayerController.Instance; foreach (var b in FarmBed.Beds) if (b.Index == i) return (b.transform.position - pc.transform.position).magnitude; return 500f; }

        // ---------------------------------------------------------------- start, stop, continue
        public static void Farm(string seed) => Begin(new FarmGoal { Kind = "seed", Id = seed }); public static void Make(string product, int times) => Begin(new FarmGoal { Kind = "make", Id = product, Left = times, Total = times });
        static void Begin(FarmGoal g) { S.Goal = g; _part = 0f; g.Items = FarmPlan.Sum(FarmBook.Have); Go($"Auto farmin: {Name(g)}. Any key stops it"); }
        public static string Name(FarmGoal g) => g.Kind == "seed" ? Farming.Seed(g.Id).Name : ItemDb.Get(g.Id)?.name + (g.Total > 1 ? $", {g.Total - g.Left} of {g.Total} made" : "");
        static void Go(string say)
        {
            var pc = PlayerController.Instance; if (pc == null || !pc.Actor.Alive) return; if (!Here) { Hud.Toast("The farm is in Candlepeak. Go home first"); return; } if (AutoRun.On) AutoRun.Stop(""); FarmWork.Halt(); FarmUi.Hide(); BackpackUi.Hide(); On = true; Why = ""; _since = Time.unscaledTime; _health = pc.Actor.Health.Health; _tries = 0; _last = ""; Hud.Toast(say);
        }
        /// <summary>Goes on from the interrupted step. When the things of the farm changed meanwhile, it says so and thinks again.</summary>
        public static void Continue()
        {
            var g = Goal; if (g == null || On) return; bool same = g.Items == FarmPlan.Sum(FarmBook.Have); _part = same ? g.Part : 0f; _skip = _part > 0f; if (!Here || PlayerController.Instance == null) { Go(""); return; } var t = FarmPlan.Next(S, FarmBook.Have, Far); string lack = Lack(g);
            Go((same ? "Farmin goes on: " : "Your farm things changed. Now: ") + t.Text + (lack != "" ? $". Mind: {lack}" : ""));
        }
        /// <summary>What will be missing later, "" = nothing.</summary>
        public static string Lack(FarmGoal g) { if (g.Kind == "seed") return FarmBook.Have("seed_" + g.Id) > 0 ? "" : $"no {Farming.Seed(g.Id).Name} seed left"; return g.Left <= 0 ? "" : FarmPlan.For(S, FarmBook.Have, FarmPlan.Recipe(g.Id), g.Left).Trouble; }
        public static void Stop(string why, bool forget = false)
        {
            if (!On) return; On = false; Why = why; FarmWork.Halt(); var g = Goal; if (g != null) { g.Part = FarmWork.Left; g.Items = FarmPlan.Sum(FarmBook.Have); } if (forget) S.Goal = null; PlayerController.Instance?.Halt(); if (why != "") Hud.Toast(why);
        }
        public static void Forget() { Stop(""); S.Goal = null; }
        /// <summary>A product is finished (called by the workplace).</summary>
        public static void Made(FarmRecipe r) { if (On && Goal is { Kind: "make" } g && g.Id == r.Out) g.Left--; }

        // ---------------------------------------------------------------- legs and hands
        void Update()
        {
            var pc = PlayerController.Instance; if (!On || pc == null) return; if (Time.unscaledTime - _since > 0.2f && AutoRun.Pressed()) { Stop("Auto farmin stopped"); return; } if (!pc.Actor.Alive) { Stop(""); return; } if (pc.Actor.Health.Health < _health - 0.5f) { Stop("You are hit! Auto farmin stopped"); return; } _health = pc.Actor.Health.Health;
            if (!Here) { Stop("You left the farm. It goes on when you are back"); return; } if (pc.Dodging || Hud.PanelOpen || Npc.Talking != null || PauseMenu.Open || Flight.On) { Stop("Auto farmin stopped"); return; } if (FarmWork.On) { _stuck = 0f; return; } if (Time.time < _next) return; _next = Time.time + 0.2f;
            var g = Goal; var t = FarmPlan.Next(S, FarmBook.Have, Far); Doing = t.Text; if (t.Job == FarmJob.Done) { Stop(t.Text, true); Sfx.Play("bell_station", pc.transform.position, 0.5f, 1.4f); return; } if (t.Job == FarmJob.Stop) { Stop(t.Text); return; }
            if (t.Job == FarmJob.Wait) { pc.Halt(); g.Mark = ""; _stuck = 0f; Doing = t.Text + Soon(); return; } if (t.Key != g.Mark) { g.Mark = t.Key; _skip = false; }
            Vector3 to; bool there; System.Action work; if (t.Job == FarmJob.Bed) { var b = FarmBed.Beds.First(x => x.Index == t.Bed); to = b.Stand(pc.transform.position); there = b.Gap(pc.transform.position) < 0.85f; work = () => { if (g.Kind == "seed" && t.Step == BedStep.Sow) g.Left++; b.Work(t.Step, t.Seed, false); }; }
            else { var st = FarmStation.All2.FirstOrDefault(x => x.Kind == t.Recipe.Station); if (st == null) { Stop("The workplace is not here"); return; } to = st.Stand(st.transform.position + st.transform.forward * 3f); there = st.Gap(pc.transform.position) < 0.95f && (pc.transform.position - to).WithY(0f).magnitude < 1.3f; work = () => st.Make(t.Recipe, 1); }
            if (there)
            {
                pc.Halt(); if (pc.PlanarVelocity.magnitude > 0.3f) return; if (_last == t.Key + S.Harvests + FarmWork.Done) { if (++_tries > 3) { Stop("This does not work: " + t.Text); return; } } else _tries = 0; _last = t.Key + S.Harvests + FarmWork.Done; work(); if (_skip && FarmWork.On) FarmWork.Skip(_part); _skip = false; return;
            }
            if (Guide.Ground(to, out var end)) pc.SetMoveTarget(end); else pc.WalkStraight(to); if ((pc.transform.position - _was).sqrMagnitude < 0.04f) { _stuck += 0.2f; if (_stuck > 4f) { _stuck = 0f; Stop("Something is in the way"); } } else { _stuck = 0f; _was = pc.transform.position; }
        }
        /// <summary>", ripe in about 3 min" for the bed that is first.</summary>
        static string Soon() { float best = 9999f; for (int i = 0; i < S.Beds.Length; i++) { var b = S.Beds[i]; if (b.Seed == "" || b.Ripe) continue; float v = S.Speed(i, Year.Day, FarmBook.Dark); if (v > 0.001f) best = Mathf.Min(best, (1f - b.Grown) * b.Def.Minutes / v); } return best > 900f ? ": they wait for the night" : best < 1f ? ": ripe in less than a minute" : $": ripe in about {Mathf.CeilToInt(best)} min"; }

        // ---------------------------------------------------------------- what can be made
        public sealed class Idea { public FarmRecipe R; public ItemDef D; public FarmPlan P; public int Most; public string Trouble = ""; public bool Now => P.Now; }
        static List<Idea> _ideas = new List<Idea>(); static float _ideasAt = -9f; static int _sum;
        /// <summary>Every product with what is there and what is missing: first what can be made now (the best on top), then what lacks the least, then what needs a higher level.</summary>
        public static List<Idea> Ideas
        {
            get
            {
                if (Time.unscaledTime - _ideasAt < 0.4f && _ideasAt >= 0f && Event.current?.type != EventType.Layout || Time.unscaledTime - _ideasAt < 0.25f && _ideasAt >= 0f) return _ideas; _ideasAt = Time.unscaledTime; int sum = FarmPlan.Sum(FarmBook.Have) * 31 + S.Level * 7 + S.Points + S.Beds.Count(b => b.Seed != ""); if (sum == _sum && _ideas.Count > 0) return _ideas; _sum = sum;
                return _ideas = Farming.Recipes.Select(r => { var p = FarmPlan.For(S, FarmBook.Have, r); return new Idea { R = r, D = ItemDb.Get(r.Out), P = p, Most = p.Now ? FarmPlan.Most(S, FarmBook.Have, r) : 0, Trouble = p.Now ? "" : p.Trouble }; }).OrderBy(i => i.Now ? 0 : i.P.Blocks.Count == 0 ? 1 : 2).ThenBy(i => i.Now ? -i.D.value * i.R.Count : i.P.Blocks.Count == 0 ? (i.Trouble == "" ? 0 : 100) + i.P.Missing : i.R.Level).ToList();
            }
        }

        // ---------------------------------------------------------------- the plate on the screen
        public static bool Covers(Vector2 mouse) => _hot.width > 0f && _hot.Contains(new Vector2(mouse.x, Screen.height - mouse.y)); static GUIStyle _h, _t;
        void OnGUI()
        {
            var pc = PlayerController.Instance; var g = Goal; if (g == null || !Here || pc == null || Title.Open || PauseMenu.Open || Hud.PanelOpen || Npc.Talking != null || Flight.On || Remnant.Open != null) { if (Event.current.type == EventType.Repaint) _hot = default; return; }
            UiArt.Skin(); _h ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, fontSize = 15, fontStyle = FontStyle.Bold, normal = { textColor = Kit.Gold } }; _t ??= new GUIStyle(GUI.skin.label) { font = Kit.Plain, alignment = TextAnchor.UpperLeft, fontSize = 13, wordWrap = true, normal = { textColor = Kit.Bone } };
            float s = Mathf.Max(0.5f, Settings.UiScale); var keep = GUI.matrix; GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1)); float H = Screen.height / s, w = 300, h = On ? 84 : 104; var r = new Rect(14, H * 0.36f, w, h); if (Event.current.type == EventType.Repaint) _hot = new Rect(r.x * s, r.y * s, r.width * s, r.height * s);
            Kit.Fill(r, new Color(0.03f, 0.024f, 0.022f, 0.74f)); Kit.Fill(new Rect(r.x, r.y, 4, h), On ? new Color(0.62f, 0.95f, 0.45f) : Kit.Gold); var pic = BackpackUi.Icon(g.Kind == "seed" ? "farm_crop_" + g.Id : ItemDb.Get(g.Id)?.icon); if (pic != null) UiArt.Draw(new Rect(r.x + 10, r.y + 8, 44, 44), pic, Color.white);
            UiText.Label(new Rect(r.x + 62, r.y + 4, w - 90, 22), On ? "Auto farmin" : "Farmin is waiting", _h); UiText.Label(new Rect(r.x + 62, r.y + 25, w - 70, 20), Name(g), _t); UiText.Label(new Rect(r.x + 62, r.y + 42, w - 70, 34), On ? Doing : Why, _t);
            if (On) { if (FarmWork.On) { Kit.Fill(new Rect(r.x + 10, r.y + 76, w - 20, 4), new Color(0, 0, 0, 0.7f)); Kit.Fill(new Rect(r.x + 10, r.y + 76, (w - 20) * FarmWork.Part, 4), Kit.Gold); } }
            else { if (Kit.Button(new Rect(r.x + 10, r.y + 70, 206, 28), "Continue farmin")) Continue(); else if (Kit.Button(new Rect(r.x + 222, r.y + 70, 70, 28), "Forget")) Forget(); } GUI.matrix = keep;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Clear() { On = false; Doing = Why = ""; _ideas.Clear(); _ideasAt = -9f; _hot = default; _part = 0f; _skip = false; }
    }
}
