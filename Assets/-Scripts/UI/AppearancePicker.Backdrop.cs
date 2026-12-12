using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Words.UiMockups.WordListHub;

internal sealed partial class AppearancePicker
{
    private RectTransform colorsPage, backdropPage;
    private Button colorsTab, backdropTab;
    private TMP_InputField largeText, smallText;
    private readonly Dictionary<BackdropMotion, Button> motionButtons = new();
    private readonly Dictionary<string, Button> colorButtons = new();
    private Image preview;
    private TMP_Text largeLine, smallLine;
    private float largeWidth, smallWidth;
    private BackdropMotion mode;
    private double elapsed;

    private void BuildBackdropPage(RectTransform root)
    {
        colorsTab = Choice(root, "Colors", -143, 290, 278);
        backdropTab = Choice(root, "Backdrop", 143, 290, 278);
        colorsTab.onClick.AddListener(() => SwitchPage(false));
        backdropTab.onClick.AddListener(() => SwitchPage(true));
        backdropPage = Rect(root, "BackdropPage", 0, 0, 1160, 620);
        largeText = Field(true, 186);
        smallText = Field(false, 98);
        preview = Box(backdropPage, "Preview", 383, 142, 394, 158, Color.white);
        // RectMask2D can cull a long rotated TMP line even when it crosses the preview.
        preview.gameObject.AddComponent<Mask>();
        var band = Rect(preview.transform, "Tilt", 0, 0, 400, 160);
        band.localRotation = Quaternion.Euler(0, 0, 30);
        largeLine = PreviewLine(band, 33);
        smallLine = PreviewLine(band, 20);

        Heading("Motion", 10);
        int count = BackdropSettings.Modes.Count;
        float pitch = 1160f / count;
        for (int i = 0; i < count; i++)
        {
            var motion = BackdropSettings.Modes[i];
            var button = Choice(backdropPage, motion.ToString(), (i - (count - 1) * 0.5f) * pitch, -51, pitch - 9);
            button.onClick.AddListener(() => BackdropSettings.SetMode(motion));
            motionButtons.Add(motion, button);
        }

        Heading("BackgroundColor", -138);
        var ids = AppearanceSettings.Ids;
        for (int i = 0; i < ids.Count; i++)
        {
            string id = ids[i];
            float x = (i - (ids.Count - 1) * 0.5f) * (1160f / ids.Count);
            var box = Box(backdropPage, id, x, -233, 144, 98, Color.white);
            box.raycastTarget = true;
            var button = box.gameObject.AddComponent<Button>();
            button.targetGraphic = box;
            Box(box.transform, "Color", 0, 0, 132, 86, BackdropController.BackgroundColor(id));
            Caption(box.transform, id, 0, -73, 160, 21).raycastTarget = true;
            button.onClick.AddListener(() => BackdropSettings.SetColor(id));
            colorButtons.Add(id, button);
        }
        backdropPage.gameObject.SetActive(false);
    }

    private void SwitchPage(bool backdrop)
    {
        colorsPage.gameObject.SetActive(!backdrop);
        backdropPage.gameObject.SetActive(backdrop);
        Refresh();
    }

    private void Heading(string key, float y)
    {
        var header = Caption(backdropPage, key, -390, y, 380, 26);
        header.alignment = TextAlignmentOptions.Left;
        headings.Add(header);
        rules.Add(Box(backdropPage, "Rule", 192, y, 765, 2, Color.white));
    }

    private Button Choice(Transform parent, string key, float x, float y, float width)
    {
        var box = Box(parent, key, x, y, width, 56, Color.white);
        box.raycastTarget = true;
        var button = box.gameObject.AddComponent<Button>();
        button.targetGraphic = box;
        Caption(box.transform, key, 0, 0, width - 8, 22);
        return button;
    }

    private TMP_InputField Field(bool large, float y)
    {
        string key = large ? "LargeText" : "SmallText";
        var label = Caption(backdropPage, key, -481, y, 198, 22);
        label.alignment = TextAlignmentOptions.Left;
        headings.Add(label);
        var box = Box(backdropPage, key, -119, y, 548, 64, Color.white);
        box.raycastTarget = true;
        var view = Rect(box.transform, "Viewport", 0, 0, 518, 52);
        view.gameObject.AddComponent<RectMask2D>();
        var text = Text(view, "Text", 0, 0, 518, 21);
        text.alignment = TextAlignmentOptions.Left;
        text.richText = false;
        text.parseCtrlCharacters = false;
        var input = box.gameObject.AddComponent<TMP_InputField>();
        input.targetGraphic = box;
        input.textViewport = view;
        input.textComponent = text;
        input.richText = false;
        input.lineType = TMP_InputField.LineType.SingleLine;
        input.characterLimit = BackdropSettings.MaxLength;
        input.onValueChanged.AddListener(value => UpdatePreviewText(large, value));
        input.onEndEdit.AddListener(value =>
        {
            string cleaned = BackdropSettings.Clean(value);
            input.SetTextWithoutNotify(cleaned);
            BackdropSettings.SetText(large, cleaned);
        });
        return input;
    }

    private TMP_Text PreviewLine(Transform parent, float size)
    {
        var line = Text(parent, "Line", 0, 0, 2400, size);
        line.rectTransform.pivot = new Vector2(0f, 0.5f);
        line.alignment = TextAlignmentOptions.Left;
        line.richText = false;
        line.parseCtrlCharacters = false;
        line.color = new Color(1, 0.84f, 0.95f, 0.8f);
        return line;
    }

    private void UpdatePreviewText(bool large, string value)
    {
        var line = large ? largeLine : smallLine;
        line.text = BackdropController.Repeat(line, BackdropSettings.Clean(value), 1460, out float advance);
        if (large) largeWidth = advance;
        else smallWidth = advance;
    }

    public void TickPreview()
    {
        if (!backdropPage.gameObject.activeInHierarchy || mode == BackdropMotion.Off) return;
        elapsed += Time.unscaledDeltaTime;
        float X(bool large, float width) =>
            -240 + 0.4f * BackdropSettings.Offset(mode, large, elapsed, width / 0.4f);
        largeLine.rectTransform.anchoredPosition = new Vector2(X(true, largeWidth), 16);
        smallLine.rectTransform.anchoredPosition = new Vector2(X(false, smallWidth), -18);
    }

    private void RefreshBackdrop(InterfacePalette palette)
    {
        void Select(Button button, bool active)
        {
            button.colors = palette.ButtonColors(button.colors, active ? palette.Tab : palette.Tile);
            button.GetComponentInChildren<TMP_Text>(true).color = active ? palette.TabInk : palette.Ink;
        }
        Select(colorsTab, colorsPage.gameObject.activeSelf);
        Select(backdropTab, backdropPage.gameObject.activeSelf);
        var next = BackdropSettings.Motion;
        if (mode != next) elapsed = 0;
        mode = next;
        foreach (var entry in motionButtons) Select(entry.Value, entry.Key == mode);
        string id = BackdropSettings.ColorId;
        foreach (var entry in colorButtons)
        {
            var button = entry.Value;
            bool selected = entry.Key == id;
            button.colors = palette.ButtonColors(button.colors, selected ? palette.Ink : palette.Track);
            var label = button.GetComponentInChildren<TMP_Text>(true);
            label.color = selected ? palette.Ink : palette.Secondary;
            label.fontStyle = selected ? FontStyles.Bold : FontStyles.Normal;
        }
        preview.color = BackdropController.BackgroundColor(id);
        largeLine.enabled = smallLine.enabled = mode != BackdropMotion.Off;
        void Populate(TMP_InputField field, bool large, string value)
        {
            field.colors = palette.ButtonColors(field.colors, palette.Paper);
            field.textComponent.color = palette.Ink;
            if (field.isFocused) return;
            field.SetTextWithoutNotify(value);
            UpdatePreviewText(large, value);
        }
        Populate(largeText, true, BackdropSettings.Large);
        Populate(smallText, false, BackdropSettings.Small);
    }
}
