using System.Collections.Generic;
using System.Linq;
using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>A workplace of the farm. Kinds: thresh, quern, oven, hearth, still (make things), seeds (buy seeds), stand (sell on the square), board (contracts, hands, almanac), room, chest, well.</summary>
    public sealed class FarmStation : Place
    {
        public string Kind = "quern"; public static readonly List<FarmStation> All2 = new List<FarmStation>(); protected override void OnEnable() { base.OnEnable(); All2.Add(this); if (Reach > 1.55f || Reach < 1.45f) return; Reach = 1.5f; } protected override void OnDisable() { base.OnDisable(); All2.Remove(this); }
        public static string Title(string k) => k switch { "thresh" => "Threshing floor", "quern" => "Mill stones", "oven" => "Bread oven", "hearth" => "The hearth", "still" => "Copper still", "seeds" => "The seed chest", "stand" => "Your stand on the square", "board" => "The board of the farm", "auto" => "The farmin book", _ => k };
        public override string Prompt => Kind switch { "thresh" => "thresh the wheat", "quern" => "grind flour and oil", "oven" => "bake", "hearth" => "cook", "still" => "brew medicine and oils", "seeds" => "buy seeds", "stand" => FarmBook.S.Rented("stand") ? FarmBook.S.Till > 0 ? $"your stand: {FarmBook.S.Till} ashes in the box" : "your stand" : "a stand to let", "board" => "read the board of the farm", "room" => FarmBook.S.Rented("room") ? "sleep until the morning" : "a room to let: 50 ashes a month", "chest" => FarmBook.S.Rented("room") ? "open your stash" : "locked: it belongs to the room", _ => "wash your hands" };
        public override void Use()
        {
            var S = FarmBook.S; switch (Kind)
            {
                case "room": if (!S.Rented("room")) { FarmUi.Show("board"); break; } S.Rested = S.Clock + Farming.Month; var pc = PlayerController.Instance; pc.Actor.Health.Heal(99999f); if (Ambience.IsNight) DaySwitch.Flip(); Juice.Rise(pc.transform.position, new Color(0.7f, 0.8f, 1f), 20); Hud.Toast("You slept well. Rested: 20% more farmin experience for a month"); break;
                case "chest": if (S.Rented("room")) BackpackUi.Show(BackpackUi.Mode.Stash); else { Sfx.Play("key", transform.position, 0.6f, 0.6f); FarmUi.Show("board"); } break;
                case "well": Sfx.Play("coin_water", transform.position, 0.7f); WorkFx.Burst(transform.position + Vector3.up, WorkSpot.Fx.Water); Hud.Toast("Cold water, straight from the mountain. The beds drink from here."); break;
                default: FarmUi.Show(Kind, this); break;
            }
        }
        /// <summary>Makes a thing n times, one after the other.</summary>
        public void Make(FarmRecipe r, int n)
        {
            var S = FarmBook.S; if (n <= 0) return; if (!S.CanMake(r, FarmBook.Have, out var why)) { Hud.Toast(why); return; } var mate = FarmBook.Mate(transform.position); var (verb, clip, tool, fx, sound) = Kind switch { "thresh" => ("Thresh", "TreeChopping_Loop", "hammer", WorkSpot.Fx.Dust, "wood_hit"), "quern" => ("Grind", "Interact", "", WorkSpot.Fx.Dust, "stone"), "oven" => ("Bake", "PickUp_Table", "", WorkSpot.Fx.Sparks, ""), "hearth" => ("Cook", "Interact", "", WorkSpot.Fx.Sparks, ""), _ => ("Brew", "Interact", "mug", WorkSpot.Fx.Water, "potion") };
            FarmWork.Start($"{verb}: {ItemDb.Get(r.Out)?.name}", transform.position, clip, tool, fx, sound, S.Seconds(r) * (mate != null ? 0.85f : 1f), () =>
            {
                if (!S.CanMake(r, FarmBook.Have, out _)) return; bool keep = Random.value < S.Of("k_thrift"); var bag = PlayerController.Instance.Bag; if (!keep) foreach (var (item, k) in r.In) bag.Pay(item, k); int count = r.Count * (Random.value < S.Of("k_double") ? 2 : 1); FarmBook.Give(r.Out, count); var d = ItemDb.Get(r.Out); var at = transform.position + Vector3.up * 1.2f; var c = BackpackUi.Rar[d.rarity]; FloatingText.Say(at, $"+{count} {d.name}", c, 18); Juice.Rise(at, r.Moon ? new Color(0.6f, 0.8f, 1f) : c, 16 + d.rarity * 10, 0.6f, 1.8f); Sfx.Play(Kind == "still" ? "potion" : "loot", at, 0.7f, 1.1f); if (d.rarity >= 3) Juice.Pillar(transform.position, new Color(c.r, c.g, c.b, 0.8f), 1.4f, 6f, 1.4f); FarmAuto.Made(r); FarmBook.First(r.Out, d.name); FarmBook.Learned(r.Xp * (mate != null ? 1.15f : 1f), transform.position); QuestBook.Event(ObjectiveKind.Reach, "farm_make"); if (n > 1) Make(r, n - 1);
            });
        }
        /// <summary>Somebody buys: coins jump, a villager says something.</summary>
        public void Customer(string item, int money) { var pc = PlayerController.Instance; if (pc == null || (pc.transform.position - transform.position).sqrMagnitude > 500f) return; var at = transform.position + Vector3.up * 1.3f; Juice.Coins(at, Mathf.Clamp(money / 4, 3, 14)); Sfx.Play("coin_water", at, 0.4f, 1.4f); FloatingText.Say(at + Vector3.up * 0.7f, $"{ItemDb.Get(item)?.name}: +{money}", new Color(1f, 0.82f, 0.45f)); }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Clear2() => All2.Clear();
    }
}
