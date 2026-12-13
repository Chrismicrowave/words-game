using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal static class SecondaryPanelStyle
{
    internal static readonly Color Ink = new Color32(40, 40, 40, 255);
    internal static readonly Color Muted = new Color32(83, 83, 83, 255);
    internal static readonly Color Surface = new Color32(241, 241, 241, 255);
    internal static readonly Color Paper = new Color32(252, 252, 251, 255);
    internal static readonly Color Edge = new Color32(181, 181, 181, 255);
    internal static readonly Color Secondary = new Color32(224, 224, 224, 255);
    internal static readonly Color Accent = new Color32(255, 145, 76, 255);
    internal static readonly Color AccentEdge = new Color32(171, 67, 11, 255);
    internal static readonly Color Error = new Color32(148, 53, 68, 255);
    internal static readonly Color Dim = new Color32(35, 35, 35, 130);

    internal static void Position(RectTransform rect, float x, float y, float width, float height)
    {
        if (rect == null) return;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
    }

    internal static void Center(RectTransform rect, float width, float height, float y = 0f)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = new Vector2(0f, y);
        rect.sizeDelta = new Vector2(width, height);
    }

    internal static void Stretch(RectTransform rect, float left = 0, float top = 0, float right = 0, float bottom = 0)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
    }

    internal static RectTransform CreateRect(Transform parent, string name)
    {
        var element = new GameObject(name, typeof(RectTransform));
        element.layer = parent.gameObject.layer;
        var rect = (RectTransform)element.transform;
        rect.SetParent(parent, false);
        return rect;
    }

    internal static Image Plate(Transform parent, string name, Color color, float x, float y, float width, float height)
    {
        var rect = CreateRect(parent, name);
        Position(rect, x, y, width, height);
        var image = rect.gameObject.AddComponent<Image>();
        Paint(image, color, false);
        return image;
    }

    internal static void Paint(Image image, Color color, bool raycast)
    {
        if (image == null) return;
        image.sprite = null;
        image.overrideSprite = null;
        image.type = Image.Type.Simple;
        image.material = null;
        image.color = color;
        image.raycastTarget = raycast;
    }

    internal static void Card(Transform root, RectTransform card, float width, float height, bool accent = true)
    {
        var shadow = Plate(root, "Panel shadow", Ink, 0, 0, width, height);
        Center(shadow.rectTransform, width, height, -10);
        shadow.transform.SetSiblingIndex(card.GetSiblingIndex());
        Center(card, width, height);
        Paint(card.GetComponent<Image>(), Surface, false);
        if (accent)
            Plate(card, "Accent", Accent, 0, 0, width, 8).transform.SetAsFirstSibling();
    }

    internal static TextMeshProUGUI Label(Transform parent, string name, string content, float x, float y,
        float width, float height, float size, Color color, FontStyles style = FontStyles.Normal,
        TextAlignmentOptions align = TextAlignmentOptions.Left, TMP_FontAsset font = null)
    {
        var rect = CreateRect(parent, name);
        Position(rect, x, y, width, height);
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.text = content;
        if (font != null) label.font = font;
        Text(label, size, color, style, align);
        return label;
    }

    internal static void Text(TMP_Text label, float size, Color color, FontStyles style = FontStyles.Normal,
        TextAlignmentOptions align = TextAlignmentOptions.Left, bool wrap = false)
    {
        if (label == null) return;
        label.fontSize = size;
        label.enableAutoSizing = false;
        label.color = color;
        label.fontStyle = style;
        label.alignment = align;
        label.margin = Vector4.zero;
        label.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        label.raycastTarget = false;
    }

    internal static void Fit(TMP_Text label, float min, float max)
    {
        if (label == null) return;
        label.enableAutoSizing = true;
        label.fontSizeMin = min;
        label.fontSizeMax = max;
    }

    internal static void Key(Button button, bool primary = false, Color? background = null, float fontSize = 25f)
    {
        if (button == null) return;
        Color face = background ?? (primary ? Accent : Paper);
        var image = button.GetComponent<Image>();
        Paint(image, Color.white, true);
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;

        ColorBlock colors = button.colors;
        colors.normalColor = face;
        colors.highlightedColor = Color.Lerp(face, primary ? Paper : Accent, .21f);
        colors.selectedColor = colors.highlightedColor;
        colors.pressedColor = Color.Lerp(face, Ink, .18f);
        colors.disabledColor = Secondary;
        colors.colorMultiplier = 1;
        button.colors = colors;

        var shadow = Plate(button.transform, "Key shadow", primary ? AccentEdge : Edge, 0, 0, 0, 0);
        // The edge below the face leaves the button's own target graphic unobstructed.
        shadow.rectTransform.anchorMin = new Vector2(0, 0);
        shadow.rectTransform.anchorMax = new Vector2(1, 0);
        shadow.rectTransform.offsetMin = new Vector2(0, -5);
        shadow.rectTransform.offsetMax = Vector2.zero;
        shadow.transform.SetAsFirstSibling();

        var label = button.GetComponentInChildren<TextMeshProUGUI>(true);
        if (label == null) return;
        Stretch(label.rectTransform, 5, 1, 5, 1);
        label.font = BodyFont ?? label.font;
        Text(label, fontSize, Ink, FontStyles.Bold, TextAlignmentOptions.Center);
        Fit(label, Mathf.Min(10, fontSize), fontSize);
    }

    internal static void Input(TMP_InputField field, float fontSize, bool onDark = false)
    {
        if (field == null) return;
        Paint(field.GetComponent<Image>(), onDark ? Ink : Paper, true);
        field.transition = Selectable.Transition.None;
        field.customCaretColor = true;
        field.caretColor = onDark ? Paper : Ink;
        field.selectionColor = new Color32(255, 145, 76, 126);
        if (field.textViewport != null)
            Stretch(field.textViewport, 14, 2, 14, 2);
        Text(field.textComponent, fontSize, onDark ? Paper : Ink, wrap: field.lineType != TMP_InputField.LineType.SingleLine);
        if (field.textComponent != null) field.textComponent.raycastTarget = true;
        if (field.placeholder is TMP_Text placeholder)
            Text(placeholder, fontSize, onDark ? Secondary : Muted, wrap: field.lineType != TMP_InputField.LineType.SingleLine);
    }

    internal static TMP_FontAsset BodyFont => TMP_Settings.defaultFontAsset;
    internal static TMP_FontAsset PixelFont => Resources.Load<TMP_FontAsset>("Fonts & Materials/Electronic Highway Sign SDF");
}

