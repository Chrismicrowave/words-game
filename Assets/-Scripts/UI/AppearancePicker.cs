using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;
using Words.UiMockups.WordListHub;
using Layout = SettingsPanelController.SettingsLayout;

internal sealed partial class AppearancePicker
{
    private enum SwatchKind { Interface, Keyboard, Background }

    private sealed class Swatch
    {
        public string Id;
        public SwatchKind Kind;
        public Button Button;
        public Image Edge;
        public TMP_Text Caption;
        public TMP_Text Check;
    }

    private sealed class KeyboardPreview
    {
        private readonly Image body;
        private readonly List<(Image Shadow, Image Cap, TMP_Text Legend, bool Held)> keys = new();

        public KeyboardPreview(AppearancePicker picker, Transform parent, float x, float y, float unit)
        {
            body = Layout.Box(parent, "Keyboard preview", x, y, unit * 10 + 26, unit * 3 + 29);
            string[] rows = { "QWERTYUIOP", "ASDFGHJKL", "ZXCVBNM" };
            for (int row = 0; row < rows.Length; row++)
            {
                for (int column = 0; column < rows[row].Length; column++)
                {
                    float keyX = 13 + (10 - rows[row].Length) * unit / 2 + column * unit;
                    float keyY = 13 + row * unit;
                    char letter = rows[row][column];
                    var shadow = Layout.Box(body.transform, "Key shadow", keyX, keyY + 4, unit - 4, unit - 5);
                    var cap = Layout.Box(body.transform, letter.ToString(), keyX, keyY, unit - 4, unit - 6);
                    var legend = picker.Text(cap.transform, "Legend", 0, 0, unit - 4, unit - 6, unit * .55f,
                        letter.ToString(), true, TextAlignmentOptions.Center);
                    keys.Add((shadow, cap, legend, letter == 'P' || letter == 'A'));
                }
            }
        }

        public void Apply(KeyboardSkin skin)
        {
            body.color = skin.Body;
            foreach (var key in keys)
            {
                key.Shadow.color = skin.Unused;
                key.Cap.color = key.Held ? skin.Held : skin.Key;
                key.Legend.color = key.Held ? skin.HeldLegend : skin.Legend;
            }
        }
    }

    private readonly List<Swatch> swatches = new();
    private readonly List<TMP_Text> headings = new();
    private readonly TMP_FontAsset font;
    private readonly RectTransform colorsPage;
    private readonly Image previewSurface, previewShadow, exampleWindow, exampleHeader, examplePlay, exampleWordArea;
    private readonly TMP_Text previewHeading, exampleSection, exampleList, exampleCount, exampleAction, exampleWord;
    private readonly KeyboardPreview colorsKeyboard;
    private string previewLanguage;

    public AppearancePicker(Transform parent, TMP_FontAsset font)
    {
        this.font = font;
        var root = Layout.Rect(parent, "Appearance", 0, 0, 1612, 896);
        // LocalizeText reads its assigned LocalizedString in Awake.
        root.gameObject.SetActive(false);
        var preview = Layout.Rect(root, "Appearance preview", 1136, 138, 424, 638);
        previewShadow = Layout.Box(preview, "Preview shadow", 0, 6, 424, 638);
        previewSurface = Layout.Box(preview, "Preview surface", 0, 0, 424, 638);
        previewHeading = Text(preview, "Preview heading", 25, 18, 376, 48, 26, "PREVIEW");
        colorsPage = Layout.Rect(root, "ColorsPage", 0, 0, 1130, 896);
        BuildSwatchRow(colorsPage, SwatchKind.Interface, 237, 318);
        BuildSwatchRow(colorsPage, SwatchKind.Keyboard, 504, 584);

        var colorsPreview = Layout.Rect(preview, "Colors preview", 0, 0, 424, 638);
        exampleWindow = Layout.Box(colorsPreview, "Example interface", 23, 83, 378, 219);
        exampleHeader = Layout.Box(exampleWindow.transform, "Example tab", 0, 0, 378, 51);
        exampleSection = Text(exampleHeader.transform, "Example section", 20, 0, 325, 51, 23);
        Localized(exampleSection, "UI.Level.TabChallenges");
        exampleList = Text(exampleWindow.transform, "Example list name", 20, 68, 330, 55, 35, "Foodie", true);
        exampleCount = Text(exampleWindow.transform, "Example word count", 20, 136, 163, 48, 24, "6 words");
        examplePlay = Layout.Box(exampleWindow.transform, "Example action surface", 220, 130, 135, 58);
        exampleAction = Text(examplePlay.transform, "Example action", 0, 0, 135, 58, 26, "", true,
            TextAlignmentOptions.Center);

        exampleWordArea = Layout.Box(colorsPreview, "Example word and keyboard", 23, 317, 378, 292);
        exampleWord = Text(exampleWordArea.transform, "Example word", 0, 26, 378, 66, 47, "parrot", true,
            TextAlignmentOptions.Center);
        colorsKeyboard = new KeyboardPreview(this, exampleWordArea.transform, 16, 127, 32);
        BuildBackdropPage(root, preview, colorsPreview);
        Refresh();
        root.gameObject.SetActive(true);
    }

    private void BuildSwatchRow(RectTransform parent, SwatchKind kind, float headingY, float swatchY)
    {
        string title = kind == SwatchKind.Background ? "BackgroundColor" : kind.ToString();
        headings.Add(Caption(parent, title, 51, headingY, 710, 56, 35, true, TextAlignmentOptions.Left));
        var ids = kind == SwatchKind.Keyboard ? AppearanceSettings.KeyboardIds : AppearanceSettings.Ids;
        for (int i = 0; i < ids.Count; i++)
        {
            string id = ids[i];
            float x = 51 + i * 152;
            bool background = kind == SwatchKind.Background;
            float height = background ? 120 : 174;
            var edge = Layout.Box(parent, id + " accent", x, swatchY + 5, 136, height);
            var surface = Layout.Box(parent, id, x, swatchY, 136, height);
            surface.raycastTarget = true;
            var button = surface.gameObject.AddComponent<Button>();
            button.targetGraphic = surface;
            button.onClick.AddListener(() =>
            {
                switch (kind)
                {
                    case SwatchKind.Interface: AppearanceSettings.SelectInterface(id); break;
                    case SwatchKind.Keyboard: AppearanceSettings.SelectKeyboard(id); break;
                    case SwatchKind.Background: BackdropSettings.SetColor(id); break;
                }
            });
            var captionKey = kind == SwatchKind.Interface && id == AppearanceSettings.DefaultId ? "original" : id;
            var caption = Caption(surface.transform, captionKey, 0, height - 51, 136, 49, 23, true);
            var check = Text(surface.transform, "Selected", 11, height - 48, 22, 43, 22, "✓", true,
                TextAlignmentOptions.Center);
            if (background)
                Layout.Box(surface.transform, "Background sample", 9, 9, 118, 60, BackdropController.BackgroundColor(id));
            else if (kind == SwatchKind.Keyboard)
                DrawKeys(surface.transform, KeyboardSkin.For(id));
            else
                DrawWindow(surface.transform, InterfacePalette.For(id));
            swatches.Add(new Swatch { Id = id, Kind = kind, Button = button, Edge = edge, Caption = caption, Check = check });
        }
    }

    private static void DrawWindow(Transform parent, InterfacePalette p)
    {
        Layout.Box(parent, "Window", 10, 10, 116, 109, p.Shell);
        Layout.Box(parent, "Tab", 10, 10, 116, 28, p.Tab);
        for (int i = 0; i < 3; ++i)
            Layout.Box(parent, "Tab dot", 19 + 11 * i, 21, 6, 6, p.TabInk);
        Layout.Box(parent, "Title", 21, 54, 69, 7, p.Ink);
        Layout.Box(parent, "Text", 21, 70, 46, 5, p.Secondary);
        Layout.Box(parent, "Button", 65, 88, 49, 21, p.Primary);
    }

    private void DrawKeys(Transform parent, KeyboardSkin skin)
    {
        Layout.Box(parent, "Body", 10, 10, 116, 109, skin.Body);
        for (int i = 0; i < 4; ++i)
        {
            bool held = i == 0;
            float x = 16 + 53 * (i % 2);
            float y = 15 + 50 * (i / 2);
            Layout.Box(parent, "Shadow", x, y + 4, 49, 45, skin.Unused);
            var cap = Layout.Box(parent, "Cap", x, y, 49, 44, held ? skin.Held : skin.Key);
            Text(cap.transform, "Legend", 0, 0, 49, 44, 25, "WORD"[i].ToString(), true,
                TextAlignmentOptions.Center).color = held ? skin.HeldLegend : skin.Legend;
        }
    }

    public void Refresh()
    {
        var palette = InterfacePalette.Current;
        string ui = AppearanceSettings.InterfaceId;
        string keyboard = AppearanceSettings.KeyboardId;
        string background = BackdropSettings.ColorId;
        foreach (var heading in headings) heading.color = palette.Ink;
        foreach (var item in swatches)
        {
            bool selected = item.Id == (item.Kind == SwatchKind.Keyboard ? keyboard
                : item.Kind == SwatchKind.Background ? background : ui);
            Layout.PaintButton(item.Button, selected ? Layout.Dark(palette) : palette.Paper, palette);
            item.Edge.color = selected ? Layout.Orange : palette.Handle;
            item.Caption.color = selected ? palette.Tile : palette.Ink;
            Layout.Put(item.Caption.rectTransform, selected ? 19 : 0,
                item.Kind == SwatchKind.Background ? 69 : 123, selected ? 115 : 136, 49);
            item.Check.enabled = selected;
            item.Check.color = Layout.Orange;
        }
        previewSurface.color = palette.Paper;
        previewShadow.color = palette.Handle;
        previewHeading.color = palette.Secondary;
        exampleWindow.color = palette.Shell;
        exampleHeader.color = palette.Tab;
        exampleSection.color = palette.TabInk;
        exampleList.color = exampleWord.color = palette.Ink;
        exampleCount.color = palette.Secondary;
        exampleAction.color = palette.Ink;
        examplePlay.color = palette.Primary;
        exampleWordArea.color = palette.Control;
        colorsKeyboard.Apply(KeyboardSkin.For(keyboard));
        RefreshPreviewLanguage();
        RefreshBackdrop(palette);
    }

    private void RefreshPreviewLanguage()
    {
        string language = LocalizationSettings.SelectedLocale?.Identifier.Code ?? "en";
        if (language == previewLanguage)
            return;
        previewLanguage = language;
        bool chinese = language.StartsWith("zh", System.StringComparison.Ordinal);
        previewHeading.text = chinese ? "预览" : "PREVIEW";
        exampleList.text = chinese ? "美食家" : "Foodie";
        exampleCount.text = chinese ? "6 个单词" : "6 words";
        exampleAction.text = chinese ? "开始" : "Play";
        exampleWord.text = backgroundWord.text = chinese ? "鹦鹉" : "parrot";
    }

    private TMP_Text Caption(Transform parent, string key, float x, float y, float width, float height, float size,
        bool bold = false, TextAlignmentOptions alignment = TextAlignmentOptions.Center)
    {
        var label = Text(parent, "Caption", x, y, width, height, size, "", bold, alignment);
        Localized(label, "UI.Settings.Appearance." + key);
        return label;
    }

    private static void Localized(TMP_Text label, string key)
    {
        label.gameObject.AddComponent<LocalizeText>().localizedString = new LocalizedString("UI", key);
    }

    private TMP_Text Text(Transform parent, string name, float x, float y, float width, float height, float size,
        string value = "", bool bold = false, TextAlignmentOptions alignment = TextAlignmentOptions.Left)
    {
        var label = Layout.Rect(parent, name, x, y, width, height).gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.fontSize = size;
        label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        label.alignment = alignment;
        label.text = value;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.raycastTarget = false;
        return label;
    }
}
