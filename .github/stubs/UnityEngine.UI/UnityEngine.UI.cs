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
    public class Text : global::UnityEngine.UI.MaskableGraphic
    {
    }
}
