using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace TypeO
{
    /// <summary>Plays one clip of everyday life over the normal walking animation, softly in and out, and tells the moment of each blow (once in every round).</summary>
    public sealed class ActPlayer : MonoBehaviour
    {
        PlayableGraph _g; AnimationPlayableOutput _out; AnimationClipPlayable _p; Animator _a; float _w, _want, _t, _len = 1f, _speed = 1f; bool _hold, _hit; public string Now { get; private set; } = ""; /// <summary>True in the one frame in which the tool lands.</summary>
        public bool Beat { get; private set; } public float BeatAt = 0.5f;
        public void Play(string clip, float speed = 1f, float holdAt = -1f)
        {
            if (Now == clip) return; var c = ActSet.Get(clip); if (c == null) { Now = clip; return; } if (_a == null) _a = GetComponentInChildren<Animator>(); if (_a == null) return; Now = clip; _want = 1f; _len = Mathf.Max(0.1f, c.length); _t = holdAt >= 0f ? holdAt : Random.value * _len; _hold = holdAt >= 0f; _speed = speed;
            if (!_g.IsValid()) { _g = PlayableGraph.Create("Everyday"); _g.SetTimeUpdateMode(DirectorUpdateMode.GameTime); _out = AnimationPlayableOutput.Create(_g, "Act", _a); _g.Play(); } if (_p.IsValid()) _p.Destroy(); _p = AnimationClipPlayable.Create(_g, c); _p.SetApplyFootIK(false); _p.SetSpeed(0); _p.SetTime(_t); _out.SetSourcePlayable(_p); _out.SetWeight(_w);
        }
        public void Stop(bool now = false) { Now = ""; _want = 0f; if (now) { _w = 0f; if (_g.IsValid()) _out.SetWeight(0f); } }
        void Update()
        {
            Beat = false; if (!_g.IsValid()) return; _w = Mathf.MoveTowards(_w, _want, Time.deltaTime * 3f); _out.SetWeight(_w); if (!_p.IsValid()) return;
            if (!_hold) { float was = _t; _t += Time.deltaTime * _speed; if (was < _len * BeatAt && _t >= _len * BeatAt) Beat = _w > 0.8f; if (_t >= _len) _t -= _len; } _p.SetTime(_t);
        }
        void OnDestroy() { if (_g.IsValid()) _g.Destroy(); }
    }
}
