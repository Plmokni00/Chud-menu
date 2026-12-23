// Declarations only: just what the menu uses, so it can be compiled without the game installed.
// The real code comes from the game when the menu runs.

namespace UnityEngine.EventSystems
{
    public class UIBehaviour : global::UnityEngine.MonoBehaviour
    {
    }
}

namespace UnityEngine.UI
{
    public class Graphic : global::UnityEngine.EventSystems.UIBehaviour
    {
        public virtual global::UnityEngine.Color color { get => throw null; set { } }
    }
    public class MaskableGraphic : global::UnityEngine.UI.Graphic
    {
    }
}
