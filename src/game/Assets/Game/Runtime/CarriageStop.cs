using UnityEngine;

namespace TypeO
{
    /// <summary>The trader of the velvet carriage stands on the platform as long as the train does. Every train brings new goods (Carriage).</summary>
    public sealed class CarriageStop : MonoBehaviour
    {
        public GameObject Box; bool _was; float _look;
        void Start() { _was = Train.Line != null && Train.Line.Here && Carriage.Visit > 0; }
        void Update()
        {
            bool here = Train.Line != null && Train.Line.Here && Train.Clock > Train.Come + 2f; if (here && !_was) { Carriage.Arrive(); } _was = here; if (Box == null || Box.activeSelf == here) return; Box.SetActive(here); if (!here && FarmUi.Open && FarmUi.Mode == "carriage") FarmUi.Hide();
        }
    }
}
