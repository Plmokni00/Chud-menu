namespace TMPro
{
    public enum FontStyles : int
    {
        Normal = 0,
        Bold = 1,
    }
    public class TMP_Asset : global::UnityEngine.ScriptableObject
    {
    }
    public class TMP_FontAsset : global::TMPro.TMP_Asset
    {
        public static global::TMPro.TMP_FontAsset CreateFontAsset(string familyName, string styleName, int pointSize = 90) => throw null;
    }
    public class TMP_Settings : global::UnityEngine.ScriptableObject
    {
        public static global::TMPro.TMP_FontAsset defaultFontAsset { get => throw null; set { } }
    }
    public class TMP_Text : global::UnityEngine.UI.MaskableGraphic
    {
        public global::UnityEngine.Vector2 GetPreferredValues(string text) => throw null;
        public global::TMPro.TextAlignmentOptions alignment { get => throw null; set { } }
        public override global::UnityEngine.Color color { get => throw null; set { } }
        public bool enableAutoSizing { get => throw null; set { } }
        public global::TMPro.TMP_FontAsset font { get => throw null; set { } }
        public float fontSize { get => throw null; set { } }
        public float fontSizeMax { get => throw null; set { } }
        public float fontSizeMin { get => throw null; set { } }
        public global::TMPro.FontStyles fontStyle { get => throw null; set { } }
        public float lineSpacing { get => throw null; set { } }
        public global::TMPro.TextOverflowModes overflowMode { get => throw null; set { } }
        public global::UnityEngine.RectTransform rectTransform { get => throw null; }
        public bool richText { get => throw null; set { } }
        public virtual string text { get => throw null; set { } }
        public global::UnityEngine.Bounds textBounds { get => throw null; }
        public virtual void ForceMeshUpdate(bool ignoreActiveState = false, bool forceTextReparsing = false) => throw null;
        public global::TMPro.TextWrappingModes textWrappingMode { get => throw null; set { } }
        public new global::UnityEngine.Transform transform { get => throw null; }
    }
    public enum TextAlignmentOptions : int
    {
        Bottom = 1026,
        MidlineLeft = 4097,
        Midline = 4098,
        MidlineRight = 4100,
    }
    public class TextMeshPro : global::TMPro.TMP_Text
    {
        public global::UnityEngine.Transform transform { get => throw null; }
    }
    public class TextMeshProUGUI : global::TMPro.TMP_Text
    {
    }
    public enum TextOverflowModes : int
    {
        Overflow = 0,
        Ellipsis = 1,
    }
    public enum TextWrappingModes : int
    {
        NoWrap = 0,
    }
}
