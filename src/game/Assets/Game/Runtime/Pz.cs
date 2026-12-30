using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>pz = protected zone: nobody can hurt anybody there, no monster, no animal, no player. The town is one. All damage asks here (Actor.TakeHit), so a new place only needs a line in On.</summary>
    public static class Pz
    {
        /// <summary>Tests that fight in the village switch the protection off.</summary>
        public static bool Off; static float _said;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { Off = false; _said = -99f; }
        /// <summary>The hero stands in a protected zone now.</summary>
        public static bool On => !Off && Village.Current != null;
        /// <summary>True = this blow does nothing. Falls and traps (nobody did it) still hurt.</summary>
        public static bool Stops(Actor by) { if (by == null || !On) return false; if (by.Team == Team.Player) Say(); return true; }
        public static void Say() { if (Time.unscaledTime - _said < 8f && _said > 0f) return; _said = Time.unscaledTime; Hud.Toast("Protected zone: nobody can be hurt here"); }
    }
}
