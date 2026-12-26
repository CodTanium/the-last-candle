using System.Collections.Generic;
using UnityEngine;

namespace TypeO
{
    /// <summary>The sacrificial stone beside a portal: lay one candle coin on it (E, click or pad B). Two coins wake the portal.</summary>
    public sealed class Altar : MonoBehaviour
    {
        public const string CoinId = "candle_coin"; public CandlePortal Portal; public int Side; public Transform Coin; public Light Glow; public Renderer[] Neon = new Renderer[0]; public static readonly List<Altar> All = new List<Altar>(); void OnEnable() => All.Add(this); void OnDisable() => All.Remove(this);
        public bool Full { get; private set; } float _drop = 1f; Vector3 _rest; MaterialPropertyBlock _b;
        string Key => $"coin_{Portal.Key}_{Side}"; public bool Near { get { var pc = PlayerController.Instance; return pc != null && !Full && !Portal.Lit && (pc.transform.position - transform.position).WithY(0f).sqrMagnitude < 5.3f; } }
        public string Prompt { get { int n = PlayerController.Instance != null ? PlayerController.Instance.Bag.Count(CoinId) : 0; return n > 0 ? $"lay a candle coin on the stone (you have {n})" : "the stone wants a candle coin (you have none)"; } }

        void Start() { _b = new MaterialPropertyBlock(); if (Coin != null) _rest = Coin.localPosition; Full = Portal.OpenFromStart || LootChest.Taken.Contains(Key); Show(); }
        void Show() { if (Coin != null) Coin.gameObject.SetActive(Full); }

        /// <summary>One coin from the backpack goes onto the stone.</summary>
        public bool Offer()
        {
            var pc = PlayerController.Instance; if (pc == null || Full || Portal.Lit) return false; if (!pc.Bag.Pay(CoinId, 1)) { Hud.Toast("You need a candle coin. Bosses carry them, Odile sells them."); Sfx.Play("ui", transform.position, 0.7f, 0.6f); return false; }
            Full = true; LootChest.Taken.Add(Key); _drop = 0f; Show(); pc.FaceTo((transform.position - pc.transform.position).WithY(0f).normalized); pc.Visual?.Act(CharacterVisual.Move.Cast, 0.2f); Sfx.Play("key", transform.position, 1f, 1.3f); Portal.CoinLaid(this); return true;
        }

        void Update()
        {
            float t = Time.time; if (Full && Coin != null) { _drop = Mathf.Min(1f, _drop + Time.deltaTime * 1.3f); float fall = 1f - _drop; Coin.localPosition = _rest + Vector3.up * (fall * fall * 1.6f + 0.05f + 0.03f * Mathf.Sin(t * 1.7f + Side)); Coin.localRotation = Quaternion.Euler(0f, t * 40f + fall * 900f, 0f); if (_drop >= 1f && fall < 1f && !_rang) { _rang = true; } }
            float k = Full ? 1f : Near ? 0.35f + 0.2f * Mathf.Sin(t * 5f) : 0.1f; if (Glow != null) Glow.intensity = 5f * k * (0.9f + 0.1f * Mathf.Sin(t * 7f)); var c = Portal.Glow * k; c.a = 1f; foreach (var r in Neon) if (r != null) { _b.SetColor("_Glow", c); r.SetPropertyBlock(_b); }
            var kb = UnityEngine.InputSystem.Keyboard.current; if (Near && !Hud.PanelOpen && !PauseMenu.Open && Npc.Talking == null && ((kb != null && kb.eKey.wasPressedThisFrame) || Pad.Use)) Offer();
        }
        bool _rang;
    }
}
