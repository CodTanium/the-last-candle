using UnityEngine;

namespace TypeO
{
    /// <summary>
    /// Set on character prefabs by the rig builder (2026-12-03, owner's packs). Textured models (Quaternius outfits, Asset
    /// Store monsters) keep their own colours: the region/role tint is only mixed in by TintStrength (0 = none, 1 = full,
    /// like the grey mannequins). YawFix turns models that were authored facing another way. Source = pack, for the tests.
    /// </summary>
    public sealed class ModelInfo : MonoBehaviour
    {
        public float TintStrength = 1f;
        public float YawFix;
        public string Source = "";
        /// <summary>Measured by AgentScripts/Gait.cs: metres per second one walk / run cycle really covers, for a body 1 m high; and the blend positions of the two clips.</summary>
        public float Walk, Run, WalkAt = 1.6f, RunAt = 4.6f;
        /// <summary>Real ground speed at five mixes from pure walk to pure run (same unit), measured by Gait.Table on the running Animator.</summary>
        public float[] Steps = new float[0];
        /// <summary>Hip bone to hold over the body when the clips carry it away (empty = clips stay in place).</summary>
        public string Pin = "";
        /// <summary>The model already wears its armour: do not put the loose helmet and shoulder pieces on top (set by Editor/RemodelBuilder.cs).</summary>
        public bool OwnArmour;
    }
}
