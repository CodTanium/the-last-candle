using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using Yarn.Unity;

namespace TypeO
{
    /// <summary>Longer talks with villagers, written in Yarn Spinner (Resources/Dialogue/*.yarn, node = the villager's id). The words appear in our own talk window; the choices are its buttons.</summary>
    public sealed class Chat : DialoguePresenterBase
    {
        static Chat _i; static YarnProject _book; DialogueRunner _run; string _line = ""; readonly List<DialogueOption> _opts = new List<DialogueOption>(); int _pick = -1; bool _next; string _who = "", _want = "";
        public static int Lines, Picks; public static bool On => _i != null && _i._run != null && _i._run.IsDialogueRunning; public static string Text => On ? _i._line : ""; public static IReadOnlyList<DialogueOption> Choices => _i != null ? _i._opts : null; public static bool Waiting => On && _i._opts.Count == 0;
        static YarnProject Book => _book != null ? _book : (_book = Resources.Load<YarnProject>("Dialogue/Candlepeak"));
        public static bool Knows(string id) => Book != null && System.Array.IndexOf(Book.NodeNames, id) >= 0;

        public static void Begin(string id)
        {
            if (!Knows(id)) return; if (_i == null) { var g = new GameObject("Chat (Yarn Spinner)"); g.SetActive(false); _i = g.AddComponent<Chat>(); _i._run = g.AddComponent<DialogueRunner>(); _i._run.autoStart = false; _i._run.DialoguePresenters = new DialoguePresenterBase[] { _i }; _i._run.SetProject(Book); g.SetActive(true); _i.Words(); }
            _i._who = id; _i._line = ""; _i._opts.Clear(); _i._pick = -1; _i._next = false; if (On) { _ = _i._run.Stop(); _i._want = id; } else _i._run.StartDialogue(id);
        }
        void Update() { if (_want != "" && !_run.IsDialogueRunning) { var id = _want; _want = ""; _run.StartDialogue(id); } }   // the last talk needs a moment to end
        public static void Stop() { if (On) _ = _i._run.Stop(); if (_i != null) _i._want = ""; if (_i != null) { _i._opts.Clear(); _i._line = ""; } }
        public static void Next() { if (_i != null) _i._next = true; }
        public static void Pick(int i) { if (_i != null) { _i._pick = i; Picks++; } }

        void Words()
        {
            _run.AddCommandHandler<int>("gold", n => { var pc = PlayerController.Instance; if (pc == null) return; pc.Bag.Ashes = Mathf.Max(0, pc.Bag.Ashes + n); Hud.Toast(n > 0 ? $"+{n} gold" : $"{n} gold"); });
            _run.AddCommandHandler("drink", () => { var pc = PlayerController.Instance; if (pc == null) return; pc.Actor.Health.Heal(60f); Efk.Play("tktk/Light", pc.transform.position + Vector3.up, 0.5f); });
            _run.AddCommandHandler<string>("remember", k => LootChest.Taken.Add(k)); _run.AddFunction<string, bool>("knows", k => LootChest.Taken.Contains(k));
            _run.AddCommandHandler<string, int>("give", (id, n) => { var pc = PlayerController.Instance; var def = TypeO.Core.ItemDb.Get(id); if (pc == null || def == null) return; pc.Bag.Add(id, n); Hud.Toast($"You got {n} x {def.name}"); Sfx.Play("key", pc.transform.position, 1f, 1.2f); });
            _run.AddFunction("gold", () => PlayerController.Instance != null ? PlayerController.Instance.Bag.Ashes : 0);
        }
        public override async YarnTask RunLineAsync(LocalizedLine line, LineCancellationToken token) { _line = line.TextWithoutCharacterName.Text; Lines++; _next = false; while (!_next && !token.IsNextContentRequested) await YarnTask.Yield(); }
        public override async YarnTask<DialogueOption> RunOptionsAsync(DialogueOption[] options, LineCancellationToken token) { _opts.Clear(); foreach (var o in options) if (o.IsAvailable) _opts.Add(o); _pick = -1; while ((_pick < 0 || _pick >= _opts.Count) && !token.IsNextContentRequested) await YarnTask.Yield(); var got = _pick >= 0 && _pick < _opts.Count ? _opts[_pick] : null; _opts.Clear(); return got; }
    }
}
