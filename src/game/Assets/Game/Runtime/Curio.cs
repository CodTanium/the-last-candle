using TypeO.Core;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TypeO
{
    /// <summary>
    /// A thing in the city that answers when you press E: bells to ring, water to drink, a wish for ashes, candles to light, a lute, a fortune, a view through the glass, a dummy to hit, an animal to pet.
    /// Each has a Key, tells the quest book "curio_kind", and can carry a later quest. Placed by the editor builders.
    /// </summary>
    public sealed class Curio : MonoBehaviour
    {
        public string Kind = "bell", Key = "", Title = ""; [TextArea] public string Text = ""; public Transform Part; public GameObject Shows; public float Reach = 2.2f; public static readonly List<Curio> All = new List<Curio>(); void OnEnable() => All.Add(this); void OnDisable() => All.Remove(this); public static int Used;
        /// <summary>Other scripts may lend this their own words and deed (the gong, the levers and the well of the colosseum). No words = nothing to do here now.</summary>
        public System.Func<string> Ask; public System.Action Do;
        float _swing, _next; int _step; Quaternion _rest; bool Lit => LootChest.Taken.Contains("candle_" + Key);
        public bool Near { get { var pc = PlayerController.Instance; return pc != null && !(Ask != null && Ask() == "") && !(Kind == "candle" && Lit) && (pc.transform.position - transform.position).WithY(0).sqrMagnitude < Reach * Reach && Mathf.Abs(pc.transform.position.y - transform.position.y) < 2.5f; } }
        public string Prompt => Ask != null ? Ask() : Kind switch { "bell" => "ring the bell", "drink" => "drink", "wish" => "throw 20 ashes and wish", "scope" => "look through the glass", "dummy" => "hit the dummy", "pet" => "pet " + Title, "eat" => "eat something warm", "fortune" => "hear your fortune (50 ashes)", "door" => Title, "lute" => "play a chord", "candle" => "light the candle", "board" => "read: " + Title, "terminal" => "type a command", _ => Title };
        void Start() { if (Part != null) _rest = Part.localRotation; if (Shows != null) Shows.SetActive(Kind != "candle" || Lit); }
        void Update()
        {
            if (_swing > 0.001f && Part != null) { _swing *= Mathf.Exp(-(Kind == "bell" ? 0.7f : 2.6f) * Time.deltaTime); Part.localRotation = _rest * Quaternion.Euler(Mathf.Sin(Time.time * (Kind == "bell" ? 4.2f : 15f)) * _swing, 0, Kind == "dummy" ? Mathf.Cos(Time.time * 13f) * _swing * 0.5f : 0); }
            var kb = UnityEngine.InputSystem.Keyboard.current; if (((kb != null && kb.eKey.wasPressedThisFrame) || Pad.Use) && Near && !Hud.PanelOpen && !PauseMenu.Open && Npc.Talking == null && Remnant.Open == null && First()) Use();
        }
        bool First() { var p = PlayerController.Instance.transform.position; foreach (var c in All) if (c != this && c.Near && (c.transform.position - p).sqrMagnitude < (transform.position - p).sqrMagnitude) return false; foreach (var n in Npc.All) if ((n.transform.position - p).WithY(0).magnitude < Mathf.Min(n.Reach, (transform.position - p).magnitude)) return false; return true; }
        static readonly string[] Sights = { "Far below, the river bends round a wood that is far too green for this time of year. Something in it shines, long and rusty, like a whale made of iron.", "A black tooth of a mountain with a red crack in it. Cinderhold. The smoke stands straight up, as if it were listening.", "Lights in the valley. One, two, three... they go out one after another, from left to right. Then all of them come back at once.", "The rails run over the last arch and into the clouds. For a moment there is a second train on them, going the other way. Then there is not.", "On the roof of the castle somebody waves. You look without the glass: nobody. You look again: they are still waving." };
        static readonly string[] Futures = { "\"I see iron under water, and a captain who never left his ship.\"", "\"A cat will save you. Or a hat. The smoke is not clear on this.\"", "\"Nine lanterns went into the mountain. You will carry the tenth. Do not count aloud.\"", "\"You will open a green door and be sorry, and then you will be glad, and then very wet.\"", "\"The one who sold you your boots is not who they say they are. Good boots, though.\"" };
        static readonly (string k, float a, string n, string i)[] Gifts = { ("speed", 0.12f, "Tailwind", "rm_axe2"), ("crit", 0.08f, "Lucky star", "rm_gemBlue"), ("def", 12f, "Thick skin", "rm_shieldSmall"), ("regen", 2f, "Warm belly", "rm_heart") };
        static void Give(PlayerController pc, int i, float time) { var g = Gifts[i % Gifts.Length]; if (pc.Power == null) return; pc.Power.Boost(g.k, g.a, time, g.n, g.i); Hud.Toast($"{g.n}: {g.k switch { "speed" => "12% faster", "crit" => "+8% crit chance", "def" => "+24 armour", _ => "+2 health a second" }} for {time / 60f:0} minutes"); }
        public void Use()
        {
            var pc = PlayerController.Instance; if (pc == null || Time.time < _next) return; _next = Time.time + 0.6f; Used++; if (Do != null) { pc.FaceTo((transform.position - pc.transform.position).WithY(0f).normalized); Do(); return; } QuestBook.Event(TypeO.Core.ObjectiveKind.Reach, "curio_" + Kind); var at = transform.position; pc.FaceTo((at - pc.transform.position).WithY(0f).normalized); var gold = new Color(1f, 0.8f, 0.4f);
            switch (Kind)
            {
                case "bell": _swing = 26f; Sfx.Play("bell_big", at, 0.7f); Fx.Ring(at, 5f, new Color(1f, 0.8f, 0.4f, 0.5f)); _next = Time.time + 2.5f; break;
                case "drink": Sfx.Play("potion", at, 0.8f, 0.9f); if (pc.Actor.Health.Fraction < 0.999f) { FloatingText.Heal(pc.transform.position + Vector3.up * 2f, pc.Actor.Health.Max - pc.Actor.Health.Health); pc.Actor.Health.Heal(99999f); } pc.Potions.Refill(3); Juice.Rise(pc.transform.position, new Color(0.4f, 0.85f, 1f), 14); Hud.Toast("Cold, clear, and a little like candle wax. Your flasks are full."); _next = Time.time + 6f; break;
                case "wish": if (pc.Bag.Ashes < 20) { Hud.Toast("A wish costs 20 ashes."); Sfx.Play("ui", at, 0.7f, 0.6f); break; } pc.Bag.Ashes -= 20; Sfx.Play("coin_water", at, 0.8f); { float r = Random.value; if (r < 0.12f) { pc.Bag.Ashes += 160; Juice.Coins(at + Vector3.up, 30); Hud.Toast("The water throws back 160 ashes. It seems to be in a good mood."); } else if (r < 0.4f) Give(pc, Random.Range(0, 4), 300f); else if (r < 0.6f) { pc.Progress.AddXp(40); Hud.Toast("For a moment you remember somebody else's life. +40 experience"); } else Hud.Toast(new[] { "A ring on the water. Nothing else. Yet.", "The coin sinks. Something moves aside to let it pass.", "You wished aloud. That is not how it works." }[Random.Range(0, 3)]); } _next = Time.time + 1.4f; break;
                case "scope": if (Part != null) _swing = 6f; Remnant.Tell("Through the glass", Sights[(int)(Time.time * 7f) % Sights.Length], at); break;
                case "fortune": if (pc.Bag.Ashes < 50) { Hud.Toast("The cards want 50 ashes."); break; } pc.Bag.Ashes -= 50; Give(pc, Random.Range(0, 4), 600f); Remnant.Tell("What the cards say", Futures[Random.Range(0, Futures.Length)], at); break;
                case "board": Remnant.Tell(Title, Text, at); break;
                case "dummy": _swing = 22f; pc.Visual?.Act(CharacterVisual.Move.Cast, 0.12f); Sfx.Play("wood_hit", at, 0.9f); Particles.Puff(at + Vector3.up * 1.2f, 0.6f); FloatingText.Say(at + Vector3.up * 2f, new[] { "ow", "again!", "harder", "rude", "9999" }[Random.Range(0, 5)], gold); break;
                case "pet": Juice.Rise(at + Vector3.up * 0.8f, new Color(1f, 0.45f, 0.6f), 9, 0.5f, 1.4f); Sfx.Play(Title.Contains("camel") ? "camel" : "ui", at, 0.5f); FloatingText.Say(at + Vector3.up * 2.4f, "\u2665", new Color(1f, 0.4f, 0.55f), 26); break;
                case "eat": pc.Actor.Health.Heal(pc.Actor.Health.Max * 0.4f); Give(pc, 3, 180f); Sfx.Play("potion", at, 0.6f, 1.2f); _next = Time.time + 8f; break;
                case "door": Sfx.Play("train_steam", at, 0.5f, 0.7f); Outland.From = Key; Session.Travel(Text); break;
                case "terminal":   // every press is the next command; the last answer is a gift, once
                    {
                        var steps = Text.Split('|'); int k = Mathf.Min(_step++, steps.Length - 1); var two = steps[k].Split('~'); Sfx.Play("ui", at, 0.6f, 0.7f + 0.06f * k); Remnant.Tell(two[0], two.Length > 1 ? two[1] : "", at); Fx.Ring(pc.transform.position, 1.6f, new Color(0.3f, 1f, 0.6f, 0.4f));
                        if (k == steps.Length - 1 && LootChest.Taken.Add("terminal_" + Key)) { if (Shows != null) Shows.SetActive(true); Juice.Quest(true); pc.Progress.AddXp(300); var gift = ItemDb.Get(Title); if (gift != null) LootDrop.Drop(new ItemStack(gift, 1), at + (pc.transform.position - at).WithY(0).normalized * 1.6f, at + Vector3.up); QuestBook.Event(TypeO.Core.ObjectiveKind.Reach, "terminal"); }
                    }
                    break;
                case "lute": Sfx.Play("lute", at, 0.8f); Juice.Rise(at + Vector3.up, gold, 8, 0.4f, 1.2f); break;
                case "candle": LootChest.Taken.Add("candle_" + Key); if (Shows != null) Shows.SetActive(true); Sfx.Play("key", at, 0.7f, 1.5f); Juice.Rise(at + Vector3.up * 0.8f, gold, 16, 0.4f, 1.6f); { int all = All.Count(c => c.Kind == "candle"), lit = All.Count(c => c.Kind == "candle" && c.Lit); if (lit < all) Hud.Toast($"The candle catches. {lit} of {all} are lit."); else { Hud.Toast("Every candle in the city burns. +400 ashes, +300 experience"); pc.Bag.Ashes += 400; pc.Progress.AddXp(300); if (ItemDb.Get("lg_eventide") != null) LootDrop.Drop(new ItemStack(ItemDb.Get("lg_eventide"), 1), at + (pc.transform.position - at).normalized, at + Vector3.up); Juice.Quest(true); QuestBook.Event(TypeO.Core.ObjectiveKind.Reach, "all_candles"); } } break;
            }
        }
    }
}
