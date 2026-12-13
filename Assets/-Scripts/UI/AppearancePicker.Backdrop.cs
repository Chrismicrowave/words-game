using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Words.UiMockups.WordListHub;
using Layout = SettingsPanelController.SettingsLayout;

internal sealed partial class AppearancePicker
{
    private const float BackdropPreviewScale = .5f;
    private readonly Dictionary<BackdropMotion, Button> motionButtons = new();
    private readonly List<TMP_Text> largeLines = new();
    private readonly List<TMP_Text> smallLines = new();
    private RectTransform backdropPage, colorsPreviewRoot, backdropPreviewRoot;
    private Button colorsTab, backdropTab;
    private TMP_InputField largeText, smallText;
    private Image backdropSurface, largeUnderline, smallUnderline;
    private TMP_Text backgroundWord;
    private KeyboardPreview backdropKeyboard;
    private float largeWidth, smallWidth;
    private BackdropMotion mode;
    private double elapsed;

    private void BuildBackdropPage(RectTransform root, RectTransform preview, RectTransform colors)
    {
        colorsPreviewRoot = colors;
        colorsTab = Choice(root, "Colors", 51, 147, 206, 60);
        backdropTab = Choice(root, "Backdrop", 272, 147, 240, 60);
        colorsTab.onClick.AddListener(() => SwitchPage(false));
        backdropTab.onClick.AddListener(() => SwitchPage(true));
        backdropPage = Layout.Rect(root, "BackdropPage", 0, 0, 1130, 896);
        largeText = Field(true, 263, out largeUnderline);
        smallText = Field(false, 365, out smallUnderline);
        headings.Add(Caption(backdropPage, "Motion", 51, 465, 710, 44, 24, false, TextAlignmentOptions.Left));
        var modes = BackdropSettings.Modes;
        float pitch = 1051f / modes.Count;
        for (int i = 0; i < modes.Count; i++)
        {
            BackdropMotion motion = modes[i];
            var button = Choice(backdropPage, motion.ToString(), 51 + i * pitch, 511, pitch - 10, 59);
            button.onClick.AddListener(() => BackdropSettings.SetMode(motion));
            motionButtons.Add(motion, button);
        }
        BuildSwatchRow(backdropPage, SwatchKind.Background, 610, 685);

        backdropPreviewRoot = Layout.Rect(preview, "Backdrop preview", 0, 0, 424, 638);
        backdropSurface = Layout.Box(backdropPreviewRoot, "Backdrop canvas", 23, 83, 378, 521);
        backdropSurface.gameObject.AddComponent<Mask>();
        var bands = Layout.Rect(backdropSurface.transform, "Tilted backdrop layers", 0, 0, 378, 521);
        bands.localRotation = Quaternion.Euler(0, 0, 30);
        for (int i = 0; i < 6; i++)
        {
            largeLines.Add(PreviewLine(bands, -20 + i * 125, 31, new Color32(203, 215, 229, 214)));
            smallLines.Add(PreviewLine(bands, 20 + i * 125, 21, new Color32(235, 195, 214, 200)));
        }
        backgroundWord = Text(backdropSurface.transform, "Example word", 0, 142, 378, 88, 56, "parrot", true,
            TextAlignmentOptions.Center);
        backgroundWord.color = Color.white;
        backdropKeyboard = new KeyboardPreview(this, backdropSurface.transform, 17, 322, 32);
        backdropPage.gameObject.SetActive(false);
        backdropPreviewRoot.gameObject.SetActive(false);
    }

    private void SwitchPage(bool backdrop)
    {
        colorsPage.gameObject.SetActive(!backdrop);
        colorsPreviewRoot.gameObject.SetActive(!backdrop);
        backdropPage.gameObject.SetActive(backdrop);
        backdropPreviewRoot.gameObject.SetActive(backdrop);
        Refresh();
    }

    private Button Choice(Transform parent, string key, float x, float y, float width, float height)
    {
        var box = Layout.Box(parent, key, x, y, width, height);
        box.raycastTarget = true;
        var button = box.gameObject.AddComponent<Button>();
        button.targetGraphic = box;
        Caption(box.transform, key, 0, 0, width, height, 24, true);
        return button;
    }

    private TMP_InputField Field(bool large, float y, out Image underline)
    {
        string key = large ? "LargeText" : "SmallText";
        var label = Caption(backdropPage, key, 51, y, 205, 71, 29, true, TextAlignmentOptions.Left);
        headings.Add(label);
        var box = Layout.Box(backdropPage, key, 266, y, 835, 70);
        box.raycastTarget = true;
        underline = Layout.Box(box.transform, "Input underline", 0, 67, 835, 3);
        var view = Layout.Rect(box.transform, "Viewport", 20, 0, 795, 65);
        view.gameObject.AddComponent<RectMask2D>();
        var editable = Text(view, "Text", 0, 0, 795, 65, 28);
        editable.richText = false;
        editable.parseCtrlCharacters = false;
        var input = box.gameObject.AddComponent<TMP_InputField>();
        input.targetGraphic = box;
        input.textViewport = view;
        input.textComponent = editable;
        input.richText = false;
        input.lineType = TMP_InputField.LineType.SingleLine;
        input.characterLimit = BackdropSettings.MaxLength;
        input.onValueChanged.AddListener(value => UpdatePreviewText(large, value));
        input.onEndEdit.AddListener(value =>
        {
            string cleaned = BackdropSettings.Clean(value);
            input.SetTextWithoutNotify(cleaned);
            UpdatePreviewText(large, cleaned);
            BackdropSettings.SetText(large, cleaned);
        });
        return input;
    }

    private TMP_Text PreviewLine(Transform parent, float y, float size, Color color)
    {
        var line = Text(parent, "Repeated text", -700, y, 2300, 42, size);
        line.richText = false;
        line.parseCtrlCharacters = false;
        line.color = color;
        return line;
    }

    private void UpdatePreviewText(bool large, string value)
    {
        var lines = large ? largeLines : smallLines;
        string repeated = BackdropController.Repeat(lines[0], BackdropSettings.Clean(value), 1700, out float advance);
        foreach (var line in lines)
            line.text = repeated;
        if (large) largeWidth = advance;
        else smallWidth = advance;
    }

    public void TickPreview()
    {
        if (!backdropPage.gameObject.activeInHierarchy || mode == BackdropMotion.Off)
            return;
        elapsed += Time.unscaledDeltaTime;
        PositionPreviewLines(largeLines, true, largeWidth);
        PositionPreviewLines(smallLines, false, smallWidth);
    }

    private void PositionPreviewLines(List<TMP_Text> lines, bool large, float width)
    {
        float offset = BackdropPreviewScale
            * BackdropSettings.Offset(mode, large, elapsed, width / BackdropPreviewScale);
        foreach (var line in lines)
        {
            var position = line.rectTransform.anchoredPosition;
            line.rectTransform.anchoredPosition = new Vector2(-370 + offset, position.y);
        }
    }

    private void RefreshBackdrop(InterfacePalette palette)
    {
        void Select(Button button, bool selected)
        {
            Layout.PaintButton(button, selected ? Layout.Dark(palette) : palette.Paper, palette);
            button.GetComponentInChildren<TMP_Text>(true).color = selected ? palette.Tile : palette.Ink;
        }

        Select(colorsTab, colorsPage.gameObject.activeSelf);
        Select(backdropTab, backdropPage.gameObject.activeSelf);
        var next = BackdropSettings.Motion;
        if (mode != next) elapsed = 0;
        mode = next;
        foreach (var entry in motionButtons) Select(entry.Value, entry.Key == mode);
        backdropSurface.color = BackdropController.BackgroundColor(BackdropSettings.ColorId);
        backdropKeyboard.Apply(KeyboardSkin.For(AppearanceSettings.KeyboardId));
        foreach (var line in largeLines) line.enabled = mode != BackdropMotion.Off;
        foreach (var line in smallLines) line.enabled = mode != BackdropMotion.Off;

        void Populate(TMP_InputField field, Image underline, bool large, string value)
        {
            Layout.PaintButton(field, palette.Paper, palette);
            underline.color = palette.Handle;
            field.textComponent.color = palette.Ink;
            if (field.isFocused) return;
            field.SetTextWithoutNotify(value);
            UpdatePreviewText(large, value);
        }

        Populate(largeText, largeUnderline, true, BackdropSettings.Large);
        Populate(smallText, smallUnderline, false, BackdropSettings.Small);
        PositionPreviewLines(largeLines, true, largeWidth);
        PositionPreviewLines(smallLines, false, smallWidth);
    }
}
