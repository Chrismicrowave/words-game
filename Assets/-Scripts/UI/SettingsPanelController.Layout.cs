#if UNITY_EDITOR
using PlayerPrefs = FellowshipEditorPrefs;
#endif
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;
using Words.UiMockups.WordListHub;

public partial class SettingsPanelController
{
    private SettingsLayout settingsLayout;

    internal sealed class SettingsLayout
    {
        internal static readonly Color Orange = new Color32(255, 145, 76, 255);
        private readonly SettingsPanelController owner;
        private readonly RectTransform card;
        private readonly TMP_FontAsset font;
        private readonly TMP_FontAsset boldFont;
        private readonly List<(TMP_Text Label, FontStyles Style)> formattedLabels = new();
        internal TMP_FontAsset Font => font;
        private readonly List<Action<InterfacePalette>> palettes = new();
        private readonly List<(TMP_Text Label, string English, string Chinese)> translations = new();
        private readonly List<Action<InterfacePalette>> values = new();
        private readonly Dictionary<Image, Image> tabBars = new();
        private readonly Button reset;
        private InterfacePalette palette;
        private bool chinese;

        internal SettingsLayout(SettingsPanelController owner)
        {
            this.owner = owner;
            card = (RectTransform)owner.settingsCardCanvasGroup.transform;
            var title = card.Find("Title").GetComponent<TMP_Text>();
            font = TMP_Settings.defaultFontAsset ?? owner.displayTabBtn.GetComponentInChildren<TMP_Text>(true).font;
            boldFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/Roboto-Bold SDF") ?? font;
            Center(card, 0, -2, 1612, 896);
            var dim = owner.transform.Find("Dim").GetComponent<Image>();
            palettes.Add(p => dim.color = p.Shade);
            var edge = card.GetComponent<Image>();
            Face(edge);
            palettes.Add(p => edge.color = p.Pane);
            var field = Box(card, "Settings surface", 4, 108, 1604, 784);
            field.transform.SetAsFirstSibling();
            palettes.Add(p => field.color = p.Shell);

            Put(title.rectTransform, 47, 19, 220, 66);
            SetTextStyle(title, 35, FontStyles.Normal, keepFont: true);
            palettes.Add(p => title.color = p.Ink);

            var sidebar = card.Find("Sidebar");
            DisableLayout(sidebar);
            Put(sidebar, 291, 23, 1146, 86);
            var tabs = new[] { owner.audioTabBtn, owner.displayTabBtn, owner.gameplayTabBtn, owner.customTabBtn };
            for (int i = 0; i < tabs.Length; i++)
            {
                Image tab = tabs[i];
                Put(tab.rectTransform, 287 * i, 0, 285, 86);
                Face(tab);
                var label = tab.GetComponentInChildren<TMP_Text>(true);
                Put(label.rectTransform, 0, 7, 285, 68);
                SetTextStyle(label, 31, FontStyles.Bold, TextAlignmentOptions.Center);
                tabBars.Add(tab, Box(tab.transform, "Selected accent", 0, 0, 285, 7, Orange));
            }
            Translate(tabs[2].GetComponentInChildren<TMP_Text>(true), "Player", "玩家");

            var header = card.Find("Header");
            DisableLayout(header);
            Put(header, 0, 0, 1612, 896);
            reset = header.Find("ResetDefaultsBtn").GetComponent<Button>();
            StyleButton(reset, 23, p => p.Control, p => p.Ink);
            var close = header.Find("CloseBtn").GetComponent<Button>();
            Put(close.transform, 1500, 23, 83, 74);
            StyleButton(close, 47, p => p.Pane, p => p.Ink);
            close.GetComponentInChildren<TMP_Text>(true).enabled = false;
            DrawCloseIcon(close.transform, 41, 35, p => p.Ink);
            var content = card.Find("ContentArea");
            Put(content, 0, 0, 1612, 896);
            foreach (var panel in new[] { owner.audioPanel, owner.displayPanel, owner.gameplayPanel, owner.customPanel })
                Put(panel.transform, 0, 0, 1612, 896);

            BuildAudio(owner.audioPanel.transform);
            BuildDisplay(owner.displayPanel.transform);
            BuildPlayer(owner.gameplayPanel.transform);
            BuildDelete();
            header.SetAsLastSibling();
        }

        internal void Show(GameObject page)
        {
            var rect = reset.transform;
            if (page == owner.gameplayPanel)
                Put(rect, 1133, 636, 308, 63);
            else if (page == owner.customPanel)
                Put(rect, 1194, 814, 366, 48);
            else
                Put(rect, 1178, 766, 263, 64);
            SizeButtonLabel(reset);
        }

        internal void Refresh(InterfacePalette next, Image active)
        {
            palette = next;
            foreach (var apply in palettes)
                apply(palette);
            ApplyTabs(active);
            UpdateValues();
        }

        internal void ApplyTabs(Image active)
        {
            if (palette == null)
                return;
            foreach (var entry in tabBars)
            {
                bool selected = entry.Key == active;
                entry.Value.enabled = selected;
                var button = entry.Key.GetComponent<Button>();
                PaintButton(button, selected ? palette.Shell : palette.Pane, palette);
                entry.Key.GetComponentInChildren<TMP_Text>(true).color = selected ? palette.Ink : palette.Secondary;
            }
        }

        internal void Localize(Locale locale)
        {
            chinese = locale != null && locale.Identifier.Code.StartsWith("zh", StringComparison.Ordinal);
            foreach (var style in formattedLabels)
                ApplyFont(style.Label, style.Style);
            UpdateValues();
        }

        internal void UpdateValues()
        {
            if (palette == null)
                return;
            foreach (var entry in translations)
            {
                string copy = chinese ? entry.Chinese : entry.English;
                if (entry.Label.text != copy)
                    entry.Label.text = copy;
            }
            foreach (var update in values)
                update(palette);
        }

        private void BuildAudio(Transform page)
        {
            DisableLayout(page);
            Bilingual(page, "Heading", "Audio", "音频", 161, 161, 940, 86, 49, true);
            string[] rowNames = { "MasterRow", "SFXRow", "BGMRow" };
            string[] english = { "Master volume", "Sound effects", "Music" };
            string[] chineseLabels = { "主音量", "音效", "音乐" };
            for (int i = 0; i < rowNames.Length; i++)
            {
                var row = page.Find(rowNames[i]);
                DisableLayout(row);
                Put(row, 161, 293 + i * 135, 1280, 112);
                var face = Box(row, "Audio row surface", 0, 0, 1280, 112);
                face.transform.SetAsFirstSibling();
                palettes.Add(p => face.color = p.Paper);
                var label = row.Find("Label").GetComponent<TMP_Text>();
                Put(label.rectTransform, 39, 0, 380, 112);
                SetTextStyle(label, 33, FontStyles.Bold);
                Translate(label, english[i], chineseLabels[i]);
                palettes.Add(p => label.color = p.Ink);

                var slider = row.GetComponentInChildren<Slider>(true);
                Put(slider.transform, 414, 17, 686, 78);
                slider.fillRect = null;
                foreach (Transform child in slider.transform)
                    if (child.name != "Handle Slide Area")
                        child.gameObject.SetActive(false);
                var slideArea = slider.handleRect.parent as RectTransform;
                Put(slideArea, 13, 0, 660, 78);
                var handle = slider.handleRect;
                handle.anchorMin = handle.anchorMax = new Vector2(0, .5f);
                handle.pivot = new Vector2(.5f, .5f);
                // Slider stretches the handle along the cross axis of its container.
                handle.sizeDelta = new Vector2(14, -20);
                handle.anchoredPosition = Vector2.zero;
                Face(slider.targetGraphic as Image);

                var hit = Box(slider.transform, "Volume drag target", 0, 0, 686, 78, Color.clear);
                hit.raycastTarget = true;
                hit.transform.SetAsFirstSibling();
                var blocks = new Image[20];
                for (int k = 0; k < blocks.Length; k++)
                {
                    blocks[k] = Box(slider.transform, "Volume segment", 22 + 33 * k, 19, 26, 39);
                    blocks[k].transform.SetSiblingIndex(slideArea.GetSiblingIndex());
                }
                var percentage = Label(row, "Volume percentage", 1086, 0, 157, 112, 34, true,
                    TextAlignmentOptions.Right);
                float last = -1;
                InterfacePalette lastPalette = null;
                values.Add(p =>
                {
                    if (!page.gameObject.activeInHierarchy || (last == slider.normalizedValue && lastPalette == p))
                        return;
                    last = slider.normalizedValue;
                    lastPalette = p;
                    for (int k = 0; k < blocks.Length; k++)
                        blocks[k].color = last * blocks.Length > k ? Dark(p) : p.Control;
                    percentage.text = Mathf.RoundToInt(last * 100).ToString() + "%";
                    percentage.color = p.Ink;
                });
                palettes.Add(p => PaintButton(slider, Orange, p));
            }
        }

        private void BuildDisplay(Transform page)
        {
            DisableLayout(page);
            Bilingual(page, "Heading", "Display", "显示", 161, 161, 940, 86, 49, true);
            string[] rows = { "ResolutionRow", "FullscreenRow", "CRTRow", "ScreenShakeRow", "ShowPinyinRow", "LanguageRow" };
            var language = page.Find("LanguageRow/LanguageDropdown").GetComponent<Dropdown>();
            var resolutionRow = page.Find(rows[0]);
            var resolution = UnityEngine.Object.Instantiate(language, resolutionRow);
            resolution.name = "ResolutionDropdown";
            resolution.onValueChanged = new Dropdown.DropdownEvent();
            var display = page.GetComponent<DisplaySettingsController>();
            resolution.ClearOptions();
            resolution.AddOptions(new List<string> { "1280 × 720", "1920 × 1080", "2560 × 1440" });
            resolution.onValueChanged.AddListener(index =>
            {
                int current = CurrentResolution();
                if (index == (current + 1) % resolution.options.Count) display.OnNextResolution();
                else if (index != current) display.OnPrevResolution();
            });
            resolutionRow.Find("PrevResolutionBtn").gameObject.SetActive(false);
            resolutionRow.Find("NextResolutionBtn").gameObject.SetActive(false);
            resolutionRow.Find("ResolutionLabel").gameObject.SetActive(false);
            for (int i = 0; i < rows.Length; i++)
            {
                var row = page.Find(rows[i]);
                if (row == null)
                    continue;
                DisableLayout(row);
                Put(row, 161, 263 + 80 * i, 1280, 77);
                var face = row.GetComponent<Image>() ?? Box(row, "Display row surface", 0, 0, 1280, 77);
                Face(face);
                face.enabled = true;
                face.raycastTarget = false;
                if (face.transform != row)
                    face.transform.SetAsFirstSibling();
                palettes.Add(p => face.color = p.Paper);
                var label = row.Find("Label").GetComponent<TMP_Text>();
                Put(label.rectTransform, 37, 0, 670, 77);
                SetTextStyle(label, 30, FontStyles.Bold);
                palettes.Add(p => label.color = p.Ink);
                var toggle = row.GetComponentInChildren<Toggle>(true);
                if (i > 0 && i < 5 && toggle != null)
                {
                    if (rows[i] == "ShowPinyinRow")
                        for (int listener = 0; listener < toggle.onValueChanged.GetPersistentEventCount(); listener++)
                            if (toggle.onValueChanged.GetPersistentMethodName(listener) == nameof(DisplaySettingsController.OnScreenShakeChanged))
                                toggle.onValueChanged.SetPersistentListenerState(listener, UnityEventCallState.Off);
                    StyleToggle(toggle);
                }
            }
            StyleDropdown(language, null);
            StyleDropdown(resolution, CurrentResolution);
#if UNITY_WEBGL && !UNITY_EDITOR
            // Keep the desktop controls visible, but do not let them resize an embedded player.
            resolution.gameObject.SetActive(false);
            page.Find("FullscreenRow").GetComponentInChildren<Toggle>(true)?.gameObject.SetActive(false);
            foreach (var row in new[] {resolutionRow, page.Find("FullscreenRow")})
                Bilingual(row, "BrowserDisplay", "PC only", "仅限 PC 版", 906, 0, 330, 77, 26, false,
                    p => p.Secondary).alignment = TextAlignmentOptions.Right;
#endif
        }

        private static int CurrentResolution()
        {
            return Mathf.Clamp(Services.Get<SettingsManager>()?.ResolutionIndex
                ?? PlayerPrefs.GetInt(SettingsManager.KeyResolution, 1), 0, 2);
        }

        private void StyleDropdown(Dropdown dropdown, Func<int> selected)
        {
            Put(dropdown.transform, 984, 0, 260, 77);
            Face(dropdown.targetGraphic as Image);
            var caption = dropdown.GetComponent<DropdownTMPBridge>().captionTMP;
            Put(caption.rectTransform, 0, 0, 189, 77);
            SetTextStyle(caption, 29, FontStyles.Normal, TextAlignmentOptions.Right);
            var arrow = dropdown.transform.Find("Arrow")?.GetComponent<Image>();
            if (arrow != null) arrow.enabled = false;
            DrawStroke(dropdown.transform, "Dropdown left stroke", 221, 38, 14, 4, -45, p => p.Accent);
            DrawStroke(dropdown.transform, "Dropdown right stroke", 229, 38, 14, 4, 45, p => p.Accent);
            var template = dropdown.template;
            template.sizeDelta = new Vector2(0, 170);
            var backdrop = template.GetComponent<Image>();
            var option = dropdown.itemText;
            option.fontSize = 26;
            var item = (RectTransform)option.transform.parent;
            item.sizeDelta = new Vector2(item.sizeDelta.x, 52);
            palettes.Add(p =>
            {
                PaintButton(dropdown, p.Paper, p);
                caption.color = p.Ink;
                if (backdrop != null) backdrop.color = p.Tile;
                option.color = p.Ink;
            });
            values.Add(_ =>
            {
                if (!dropdown.gameObject.activeInHierarchy)
                    return;
                if (selected != null) dropdown.SetValueWithoutNotify(selected());
                string text = dropdown.options[dropdown.value].text;
                if (caption.text != text) caption.text = text;
            });
        }

        private void StyleToggle(Toggle toggle)
        {
            Put(toggle.transform, 1023, 0, 230, 77);
            var hit = Box(toggle.transform, "Toggle hit area", 0, 0, 230, 77, Color.clear);
            hit.raycastTarget = true;
            var track = toggle.targetGraphic as Image;
            if (track == null)
                return;
            Face(track);
            Put(track.rectTransform, 131, 18, 86, 41);
            if (toggle.graphic != null)
                toggle.graphic.enabled = false;
            var handle = Box(track.transform, "Switch handle", 7, 6, 30, 29);
            var state = Label(toggle.transform, "Current value", 0, 0, 105, 77, 26, false,
                TextAlignmentOptions.Right);
            bool? previous = null;
            InterfacePalette lastPalette = null;
            bool? lastLocale = null;
            values.Add(p =>
            {
                if (!toggle.gameObject.activeInHierarchy
                    || (previous == toggle.isOn && lastPalette == p && lastLocale == chinese))
                    return;
                bool on = toggle.isOn;
                previous = on;
                lastPalette = p;
                lastLocale = chinese;
                Put(handle.rectTransform, on ? 49 : 7, 6, 30, 29);
                handle.color = on ? Orange : p.Paper;
                PaintButton(toggle, on ? Dark(p) : p.Track, p);
                state.text = chinese ? (on ? "开" : "关") : (on ? "On" : "Off");
                state.color = on ? p.Ink : p.Secondary;
            });
        }

        private void BuildPlayer(Transform page)
        {
            Bilingual(page, "Heading", "Player", "玩家", 161, 161, 940, 86, 49, true);
            var row = page.Find("Username");
            DisableLayout(row);
            Put(row, 161, 288, 1280, 77);
            var label = row.Find("UsernameLabel").GetComponent<TMP_Text>();
            Put(label.rectTransform, 0, 0, 354, 77);
            SetTextStyle(label, 34, FontStyles.Bold);
            Translate(label, "Player name", "玩家名称");
            palettes.Add(p => label.color = p.Ink);
            var username = owner.usernameInput;
            Put(username.transform, 370, 0, 700, 77);
            Face(username.targetGraphic as Image);
            SetTextStyle(username.textComponent, 30, FontStyles.Normal);
            if (username.placeholder is TMP_Text hint)
            {
                SetTextStyle(hint, 30, FontStyles.Normal);
                Translate(hint, "Enter name…", "输入名称…");
                palettes.Add(p => hint.color = p.Secondary);
            }
            var line = Box(username.transform, "Input underline", 0, 73, 700, 4);
            palettes.Add(p =>
            {
                PaintButton(username, p.Paper, p);
                line.color = p.Handle;
            });
            Put(owner.usernameOkBtn.transform, 1090, 0, 190, 77);
            StyleButton(owner.usernameOkBtn, 26, Dark, p => p.Tile);
            Translate(owner.usernameOkBtn.GetComponentInChildren<TMP_Text>(true), "Save", "保存");
            Put(owner.usernameBackBtn.transform, 1090, 90, 190, 54);
            StyleButton(owner.usernameBackBtn, 25, p => p.Control, p => p.Ink);
            Translate(owner.usernameBackBtn.GetComponentInChildren<TMP_Text>(true), "Cancel", "取消");

            var divider = Box(page, "Local data separator", 161, 511, 1280, 2);
            palettes.Add(p => divider.color = p.Handle);
            Bilingual(page, "Local data heading", "Local data", "本地数据", 161, 540, 660, 65, 34, true);
            Bilingual(page, "Reset caption", "Reset settings", "重置设置", 161, 620, 488, 59, 28, true);
            Bilingual(page, "Reset explanation", "Keep your name and progress.", "保留玩家名称和游戏进度。",
                161, 669, 805, 51, 25, false, p => p.Secondary);
            Bilingual(page, "Deletion caption", "Delete player data", "删除玩家数据", 161, 724, 659, 50, 28, true);
            Bilingual(page, "Deletion explanation", "Review what will be removed before you confirm.",
                "确认前可查看将要删除的数据。", 161, 768, 932, 48, 25, false, p => p.Secondary);
            var delete = owner.deletePlayerDataButton;
            delete.transform.SetParent(page, false);
            Put(delete.transform, 1133, 750, 308, 63);
            StyleButton(delete, 25, p => p.Danger, p => p.DangerInk);
            Translate(delete.GetComponentInChildren<TMP_Text>(true), "Review deletion", "查看删除详情");
        }

        private void BuildDelete()
        {
            var dialog = owner.deletePlayerDataDialogCard;
            if (dialog == null)
                return;
            var scrim = owner.deletePlayerDataConfirmationRoot.GetComponent<Image>();
            if (scrim != null)
                palettes.Add(p => scrim.color = Alpha(Dark(p), 0.57f));
            Center(dialog, 0, -16, 1050, 640);
            var fill = dialog.GetComponent<Image>();
            Face(fill);
            palettes.Add(p => fill.color = p.Shell);
            Box(dialog, "Dialog accent", 0, 0, 1050, 7, Orange);
            var title = dialog.Find("DeletePlayerDataTitle").GetComponent<TMP_Text>();
            Put(title.rectTransform, 42, 34, 890, 64);
            SetTextStyle(title, 42, FontStyles.Bold);
            palettes.Add(p => title.color = p.Ink);
            var body = owner.deletePlayerDataBodyText;
            Put(body.rectTransform, 42, 125, 960, 385);
            body.enabled = false;
            Bilingual(body.transform, "Removal heading", "THIS WILL REMOVE", "将删除", 0, 0, 940, 44, 27, true, p => p.DangerInk);
            var remove = Bilingual(body.transform, "Removal details",
                "Your player name, challenge progress, local word-list records and all custom or imported lists. The name is shared by Steam accounts that use this Windows profile.",
                "玩家名称、挑战进度、本地词表记录以及所有自定义或导入的词表。使用同一 Windows 用户配置的 Steam 帐户共享此玩家名称。",
                0, 54, 947, 130, 30, false);
            remove.textWrappingMode = TextWrappingModes.Normal;
            remove.alignment = TextAlignmentOptions.TopLeft;
            Bilingual(body.transform, "Retention heading", "THIS WILL KEEP", "将保留", 0, 211, 940, 44, 27, true, p => p.Accent);
            var keep = Bilingual(body.transform, "Retention details",
                "Settings, Steam Community records and Workshop downloads.",
                "设置、Steam 社区记录以及创意工坊下载。", 0, 267, 947, 53, 30, false);
            keep.textWrappingMode = TextWrappingModes.Normal;
            Bilingual(body.transform, "Undo limit", "You can’t undo this in the game.", "此操作无法在游戏内撤销。",
                0, 331, 947, 46, 30, true);
            var status = owner.deletePlayerDataStatusText;
            if (status != null)
            {
                Put(status.rectTransform, 42, 140, 956, 360);
                SetTextStyle(status, 30, FontStyles.Normal, TextAlignmentOptions.TopLeft);
                status.textWrappingMode = TextWrappingModes.Normal;
                palettes.Add(p => status.color = p.Ink);
            }
            var cancel = owner.deletePlayerDataCancelButton;
            Put(cancel.transform, 42, 528, 225, 68);
            StyleButton(cancel, 25, Dark, p => p.Tile);
            var confirm = owner.deletePlayerDataConfirmButton;
            Put(confirm.transform, 685, 528, 323, 68);
            StyleButton(confirm, 25, p => p.Danger, p => p.DangerInk);
            Translate(confirm.GetComponentInChildren<TMP_Text>(true), "Delete player data", "删除玩家数据");

            var close = Box(dialog, "Cancel deletion", 952, 22, 77, 74);
            var button = close.gameObject.AddComponent<Button>();
            button.targetGraphic = close;
            close.raycastTarget = true;
            StyleButton(button, 49, p => p.Shell, p => p.Accent);
            DrawCloseIcon(close.transform, 38, 37, p => p.Accent);
            button.onClick.AddListener(() =>
            {
                if (owner.deletePlayerDataConfirmationOpen)
                    owner.CancelDeletePlayerDataConfirmation();
                else if (owner.deletePlayerDataOperationStarted && !owner.deletePlayerDataTransitioning)
                    owner.Close();
            });
        }

        private void StyleButton(Button button, float size, Func<InterfacePalette, Color> fill,
            Func<InterfacePalette, Color> ink)
        {
            Face(button.targetGraphic as Image);
            var label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                SetTextStyle(label, size, FontStyles.Bold, TextAlignmentOptions.Center);
                SizeButtonLabel(button);
            }
            palettes.Add(p =>
            {
                PaintButton(button, fill(p), p);
                if (label != null) label.color = ink(p);
            });
        }

        private void DrawCloseIcon(Transform parent, float x, float y, Func<InterfacePalette, Color> color)
        {
            DrawStroke(parent, "Close diagonal one", x, y, 34, 8, 45, color);
            DrawStroke(parent, "Close diagonal two", x, y, 34, 8, -45, color);
        }

        private void DrawStroke(Transform parent, string name, float x, float y, float w, float h, float angle,
            Func<InterfacePalette, Color> color)
        {
            var stroke = Box(parent, name, x, y, w, h);
            stroke.rectTransform.pivot = new Vector2(.5f, .5f);
            stroke.rectTransform.localRotation = Quaternion.Euler(0, 0, angle);
            palettes.Add(p => stroke.color = color(p));
        }

        private static void SizeButtonLabel(Button button)
        {
            var label = button.GetComponentInChildren<TMP_Text>(true);
            if (label == null)
                return;
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(4, 0);
            label.rectTransform.offsetMax = new Vector2(-4, 0);
        }

        private TMP_Text Bilingual(Transform parent, string name, string en, string zh,
            float x, float y, float w, float h, float size, bool bold, Func<InterfacePalette, Color> color = null)
        {
            var label = Label(parent, name, x, y, w, h, size, bold);
            Translate(label, en, zh);
            palettes.Add(p => label.color = color == null ? p.Ink : color(p));
            return label;
        }

        private TMP_Text Label(Transform parent, string name, float x, float y, float w, float h, float size,
            bool bold, TextAlignmentOptions alignment = TextAlignmentOptions.Left)
        {
            var label = Rect(parent, name, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            SetTextStyle(label, size, bold ? FontStyles.Bold : FontStyles.Normal, alignment);
            return label;
        }

        private void Translate(TMP_Text label, string en, string zh)
        {
            label.text = chinese ? zh : en;
            translations.Add((label, en, zh));
        }

        private void SetTextStyle(TMP_Text label, float size, FontStyles style,
            TextAlignmentOptions alignment = TextAlignmentOptions.Left, bool keepFont = false)
        {
            label.fontSize = size;
            label.enableAutoSizing = false;
            label.fontStyle = style;
            if (!keepFont)
            {
                formattedLabels.Add((label, style));
                ApplyFont(label, style);
            }
            label.alignment = alignment;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
        }

        private void ApplyFont(TMP_Text label, FontStyles style)
        {
            bool useBoldFace = !chinese && style == FontStyles.Bold && boldFont != font;
            label.font = useBoldFace ? boldFont : font;
            label.fontStyle = useBoldFace ? FontStyles.Normal : style;
        }

        internal static Color Dark(InterfacePalette p)
        {
            Color role = p.Ink.grayscale < .46f ? p.Ink : p.Pane;
            return role;
        }

        internal static void PaintButton(Selectable button, Color color, InterfacePalette p)
        {
            if (button.targetGraphic != null)
                button.targetGraphic.color = Color.white;
            button.transition = Selectable.Transition.ColorTint;
            var states = p.ButtonColors(button.colors, color);
            states.highlightedColor = Color.Lerp(color, color.grayscale < .35f ? Color.white : Dark(p), .12f);
            states.selectedColor = states.highlightedColor;
            states.pressedColor = Color.Lerp(color, Orange, .32f);
            states.fadeDuration = .08f;
            button.colors = states;
        }

        private static void DisableLayout(Transform target)
        {
            foreach (var layout in target.GetComponents<LayoutGroup>())
                layout.enabled = false;
        }

        private static void Face(Image image)
        {
            if (image == null)
                return;
            image.sprite = null;
            image.overrideSprite = null;
            image.type = Image.Type.Simple;
        }

        internal static Image Box(Transform parent, string name, float x, float y, float w, float h, Color color = default)
        {
            var image = Rect(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        internal static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.gameObject.layer = parent.gameObject.layer;
            rect.SetParent(parent, false);
            Put(rect, x, y, w, h);
            return rect;
        }

        internal static void Put(Transform target, float x, float y, float w, float h)
        {
            var rect = (RectTransform)target;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
        }

        private static void Center(RectTransform rect, float x, float y, float w, float h)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(w, h);
        }

        private static Color Alpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }
    }
}
