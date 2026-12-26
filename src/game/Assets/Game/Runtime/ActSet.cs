using UnityEngine;

namespace TypeO
{
    /// <summary>The clips of everyday life (sit, lie, chop, plant, carry...) that villagers play over their walk. Made by the village builder: Resources/Folk/Acts.</summary>
    public sealed class ActSet : ScriptableObject
    {
        public string[] Names = new string[0]; public AnimationClip[] Clips = new AnimationClip[0]; static ActSet _i;
        public static AnimationClip Get(string n) { if (_i == null) _i = Resources.Load<ActSet>("Folk/Acts"); if (_i == null) return null; int k = System.Array.IndexOf(_i.Names, n); return k < 0 ? null : _i.Clips[k]; }
    }
}
