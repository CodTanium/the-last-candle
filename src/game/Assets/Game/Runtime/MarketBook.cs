using System;
using System.Linq;
using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>The auction house in the running game: one market for all maps, its clock never stops (also with a window open), it is saved with the hero and goes on while the game is closed (at most two hours).</summary>
    public sealed class MarketBook : MonoBehaviour
    {
        public static readonly Market M = new Market(); public static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        void Awake() { M.Reset((uint)Now | 1u); Link(); }
        static void Link()
        {
            M.Level = () => PlayerController.Instance != null ? PlayerController.Instance.Progress.Level : 1; M.Say = t => { MarketUi.Note(t); if (PlayerController.Instance != null) { if (FarmUi.Mode != "auction") Hud.Toast("Auction house: " + t); Tidings.News(t); } };
            M.Pay = n => { var b = PlayerController.Instance != null ? PlayerController.Instance.Bag : null; if (b == null || n < 0 || b.Ashes < n) return false; b.Ashes -= n; b.Touch(); return true; };
        }
        void Update() { if (PlayerController.Instance == null || Title.Open || PauseMenu.Open) return; M.Season = Year.Day; M.Tick(Mathf.Min(Time.unscaledDeltaTime, 1f)); }

        /// <summary>Into the backpack, or the stash when it is full. False = no room anywhere.</summary>
        public static bool Give(ItemStack s)
        {
            var b = PlayerController.Instance?.Bag; if (b == null || s == null) return false; if (s.Plain && s.Def.stack > 1) { FarmBook.Give(s.Def.id, s.Count); return true; } if (b.AddStack(s)) return true; int i = Array.IndexOf(b.Stash, null); if (i < 0) return false; b.Stash[i] = s; b.Touch(); Hud.Toast($"Backpack full: {s.Name} went to the stash"); return true;
        }
        /// <summary>Takes everything that waits at the counter. Returns the ashes; what has no room stays there.</summary>
        public static int Collect() { int got = 0; var b = PlayerController.Instance.Bag; foreach (var m in M.Mail.ToList()) { if (m.Item != null && !Give(m.Item)) continue; got += m.Ashes; b.Ashes += m.Ashes; M.Mail.Remove(m); } b.Touch(); return got; }
    }
}
