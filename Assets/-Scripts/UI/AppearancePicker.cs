using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;
using Words.UiMockups.WordListHub;

/// <summary>Two independent rows, built once under the existing Settings custom panel.</summary>
internal sealed partial class AppearancePicker
{
    private sealed class Swatch
    {
        public string Id;
        public bool Keyboard;
        public Button Button;
        public Image Inset;
        public TMP_Text Caption;
    }

    private readonly List<Swatch> swatches = new();
    private readonly List<TMP_Text> headings = new();
    private readonly List<Image> rules = new();
    private readonly TMP_FontAsset font;

    public AppearancePicker(Transform parent, TMP_FontAsset font)
    {
        this.font = font;
        var root = Rect(parent, "Appearance", 0, 0, 1160, 620);
        // LocalizeText needs its string before Awake even if Settings is already open.
        root.gameObject.SetActive(false);
        colorsPage = Rect(root, "ColorsPage", 0, -44, 1160, 620);
        BuildRow(colorsPage, false, 136);
        BuildRow(colorsPage, true, -171);
        BuildBackdropPage(root);
        Refresh();
        root.gameObject.SetActive(true);
    }

    private void BuildRow(RectTransform root, bool keyboard, float y)
    {
        string group = keyboard ? "Keyboard" : "Interface";
        var row = Rect(root, group, 0, y, 1160, 280);
        var label = Caption(row, group, -400, 125, 360, 32);
        label.alignment = TextAlignmentOptions.Left;
        headings.Add(label);
        rules.Add(Box(row, "Rule", 164, 125, 826, 2, Color.white));
        var ids = keyboard ? AppearanceSettings.KeyboardIds : AppearanceSettings.Ids;
        float pitch = 1160f / ids.Count;
        for (int i = 0; i < ids.Count; i++)
        {
            string id = ids[i];
            float x = pitch * (i - (ids.Count - 1) / 2f);
            var border = Box(row, id, x, 0, 148, 148, Color.white);
            border.raycastTarget = true;
            var button = border.gameObject.AddComponent<Button>();
            button.targetGraphic = border;
            button.onClick.AddListener(() =>
            {
                if (keyboard) AppearanceSettings.SelectKeyboard(id);
                else AppearanceSettings.SelectInterface(id);
            });
            var inset = Box(border.transform, "Inset", 0, 0, 138, 138, Color.white);
            if (keyboard) DrawKeys(inset.transform, KeyboardSkin.For(id));
            else DrawWindow(inset.transform, InterfacePalette.For(id));
            var caption = Caption(border.transform, id, 0, -101, 161, 21);
            caption.raycastTarget = true;
            swatches.Add(new Swatch { Id = id, Keyboard = keyboard, Button = button, Inset = inset, Caption = caption });
        }
    }

    private static void DrawWindow(Transform parent, InterfacePalette p)
    {
        var face = Box(parent, "Window", 0, 0, 128, 128, p.Pane);
        Box(face.transform, "Tab", 0, 46, 128, 36, p.Tab);
        for (int i = 0; i < 3; ++i)
            Box(face.transform, "Dot", -47 + 13 * i, 46, 7, 7, p.TabInk);
        Box(face.transform, "Paper", 0, -18, 128, 92, p.Paper);
        Box(face.transform, "Title", -13, 7, 74, 7, p.Ink);
        Box(face.transform, "Text", -24, -10, 52, 5, p.Handle);
        Box(face.transform, "Play", 27, -38, 48, 24, p.Primary);
    }

    private void DrawKeys(Transform parent, KeyboardSkin skin)
    {
        var body = Box(parent, "Body", 0, 0, 128, 128, skin.Body);
        for (int i = 0; i < 4; ++i)
        {
            bool held = i == 0;
            float x = (i % 2 == 0 ? -1 : 1) * 28;
            float y = (i < 2 ? 1 : -1) * 28;
            Box(body.transform, "Shadow", x, y - 3, 49, 50, skin.Unused);
            var cap = Box(body.transform, "Cap", x, y + 1, 49, 48, held ? skin.Held : skin.Key);
            var legend = Text(cap.transform, "Legend", 0, 0, 48, 24);
            legend.text = "WORD"[i].ToString();
            legend.color = held ? skin.HeldLegend : skin.Legend;
        }
    }

    public void Refresh()
    {
        var palette = InterfacePalette.Current;
        string ui = AppearanceSettings.InterfaceId, keyboard = AppearanceSettings.KeyboardId;
        RefreshBackdrop(palette);
        foreach (var heading in headings) heading.color = palette.Ink;
        foreach (var rule in rules) rule.color = palette.Track;
        foreach (var item in swatches)
        {
            bool selected = (item.Keyboard ? keyboard : ui) == item.Id;
            item.Inset.color = palette.Shell;
            item.Caption.color = selected ? palette.Ink : palette.Secondary;
            item.Caption.fontStyle = selected ? FontStyles.Bold : FontStyles.Normal;
            var block = item.Button.colors;
            block.normalColor = selected ? palette.Ink : palette.Track;
            block.highlightedColor = selected ? palette.Ink : palette.Handle;
            block.selectedColor = block.highlightedColor;
            block.pressedColor = palette.Accent;
            block.fadeDuration = 0.06f;
            item.Button.colors = block;
        }
    }

    private TMP_Text Caption(Transform parent, string key, float x, float y, float width, float size)
    {
        var label = Text(parent, "Caption", x, y, width, size);
        label.gameObject.AddComponent<LocalizeText>().localizedString =
            new LocalizedString("UI", "UI.Settings.Appearance." + key);
        return label;
    }

    private TMP_Text Text(Transform parent, string name, float x, float y, float width, float size)
    {
        var label = Rect(parent, name, x, y, width, 42).gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.fontSize = size;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.raycastTarget = false;
        return label;
    }

    private static Image Box(Transform parent, string name, float x, float y, float w, float h, Color color)
    {
        var image = Rect(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.sizeDelta = new Vector2(w, h);
        rect.anchoredPosition = new Vector2(x, y);
        return rect;
    }
}
