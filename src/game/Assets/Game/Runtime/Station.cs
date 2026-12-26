using System.Collections.Generic;
using UnityEngine;

namespace TypeO
{
    /// <summary>A thing in the refuge to use with E: the stash chest or the anvil.</summary>
    public sealed class Station : MonoBehaviour
    {
        public string Kind = "stash"; public static readonly List<Station> All = new List<Station>(); void OnEnable() => All.Add(this); void OnDisable() => All.Remove(this);
        public string Prompt => Kind == "stash" ? "open the stash" : "enchant and forge"; public bool Near { get { var pc = PlayerController.Instance; return pc != null && (pc.transform.position - transform.position).WithY(0).sqrMagnitude < 5.5f; } }
        void Update() { var kb = UnityEngine.InputSystem.Keyboard.current; if (Near && !Hud.PanelOpen && ((kb != null && kb.eKey.wasPressedThisFrame) || Pad.Use)) BackpackUi.Show(Kind == "stash" ? BackpackUi.Mode.Stash : BackpackUi.Mode.Enchant); }
    }
}
