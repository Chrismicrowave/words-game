using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Words.UiMockups.WordListHub
{
    public sealed partial class WordListHubMockupController
    {
        private readonly HashSet<Button> productionFilterOptions = new();
        private static TMP_FontAsset productionDialogTitleFont;
        private Button productionAllListsFilter;
        private Button productionFavouritesFilter;

        private enum DialogKey
        {
            Paper,
            Secondary,
            Primary,
            Dark,
            Danger
        }

        private bool CanStyleProductionDialog =>
            productionMode && sceneBindings?.card != null
            && sceneBindings.modal?.title?.transform.parent?.name == "DialogPanel";

        private static bool UsesDefaultDialogColors => AppearanceSettings.InterfaceId == AppearanceSettings.DefaultId;

        private static Color DialogAccent => UsesDefaultDialogColors
            ? new Color32(255, 145, 76, 255) : InterfacePalette.Current.Primary;

        private static Color DialogShell => UsesDefaultDialogColors
            ? new Color32(240, 240, 240, 255) : InterfacePalette.Current.Shell;

        private static Color DialogScrim => UsesDefaultDialogColors
            ? new Color32(35, 35, 35, 140)
            : Color.Lerp(InterfacePalette.Current.Shade, new Color(0, 0, 0, .68f), .48f);

        private void ApplyProductionListForm(WordListHubSceneBindings.FormBinding form, bool editing)
        {
            if (!CanStyleProductionDialog || form?.root?.transform is not RectTransform root
                || form.wordsInput == null || form.titleInput == null || form.descriptionInput == null)
                return;

            bool importing = !editing && !string.IsNullOrEmpty(pendingImportToken);
            var colors = InterfacePalette.Current;
            if (ApplyProductionModalFrame(1360, 820, CloseDialog) == null)
                return;

            DialogPlace(root, 0, 0, 1360, 820);
            root.localScale = Vector3.one;
            DialogBlock(root, "FormDivider", 616, 123, 2, 551, colors.Track);
            DialogBlock(root, "FormFooter", 53, 695, 1254, 2, colors.Track);

            DialogFieldLabel(root, form.root.name + "NameLabel", 53, 124, "LIST NAME");
            DialogFieldLabel(root, form.root.name + "DescriptionLabel", 53, 269, "DESCRIPTION (OPTIONAL)");
            DialogFieldLabel(root, form.root.name + "LanguageLabel", 53, 444, "LANGUAGE · DETECTED");
            LayoutDialogInput(form.titleInput, 53, 172, 508, 64, false, "Name your list");
            LayoutDialogInput(form.descriptionInput, 53, 317, 508, 101, true, "Add a short description…");

            if (form.languageDropdown != null)
            {
                TMP_Dropdown language = form.languageDropdown;
                language.gameObject.SetActive(true);
                DialogPlace(language.transform as RectTransform, 53, 487, 508, 57);
                StyleDialogSelectable(language, colors.Paper);
                if (language.captionText != null)
                {
                    DialogPlace(language.captionText.rectTransform, 19, 0, 470, 57);
                    DialogText(language.captionText, 26, colors.Ink, TextAlignmentOptions.MidlineLeft);
                }
                PrepareNativeDropdownArrow(language, readOnly: true);
            }

            if (form.wordsLabel != null)
            {
                form.wordsLabel.gameObject.SetActive(true);
                DialogPlace(form.wordsLabel.rectTransform, 670, 124, 638, 44);
                DialogText(form.wordsLabel, 23, colors.Secondary, TextAlignmentOptions.MidlineLeft, true);
                if (!editing)
                    form.wordsLabel.text = "WORDS · ONE PER LINE";
            }
            if (editing)
            {
                LayoutDialogInput(form.wordsInput, 670, 506, 638, 61, false);
                ApplyProductionWordPicker(form.wordEditorLayout);
                editWordEditorView?.UseProductionRows();
            }
            else
            {
                LayoutDialogInput(form.wordsInput, 670, 184, 638, 471, true,
                    "Type or paste one word per line");
                if (form.saveButtonLabel != null)
                    form.saveButtonLabel.text = importing ? "Import list" : "Create list";
            }

            TMP_Text guide = DialogLabel(root, "FormInputGuide");
            guide.text = editing
                ? "For a Chinese word, add its pinyin after |."
                : "Blank lines are ignored. For a Chinese word, add its pinyin after |.";
            TMP_Text bodyStyle = form.descriptionInput.textComponent;
            if (bodyStyle != null)
            {
                guide.font = bodyStyle.font;
                guide.fontSharedMaterial = bodyStyle.fontSharedMaterial;
            }
            DialogPlace(guide.rectTransform, 53, 557, 508, editing ? 31 : 48);
            DialogText(guide, 21, colors.Secondary, TextAlignmentOptions.TopLeft, wrap: true);
            if (form.validationText != null)
            {
                TMP_Text validation = form.validationText;
                if (bodyStyle != null)
                {
                    validation.font = bodyStyle.font;
                    validation.fontSharedMaterial = bodyStyle.fontSharedMaterial;
                }
                float statusTop = editing ? 596 : 614;
                DialogPlace(validation.rectTransform, 53, statusTop, 540, 686 - statusTop);
                DialogText(validation, 21, colors.DangerInk, TextAlignmentOptions.TopLeft, bold: true, wrap: true);
                validation.enableAutoSizing = true;
                validation.fontSizeMin = 17;
                validation.fontSizeMax = 21;
            }
            if (form.saveHintText != null)
            {
                DialogPlace(form.saveHintText.rectTransform, 286, 713, 670, 69);
                DialogText(form.saveHintText, 20, colors.Secondary, TextAlignmentOptions.MidlineLeft, wrap: true);
            }
            LayoutDialogButton(form.cancelButton, null, 53, 719, 210, 62, DialogKey.Secondary);
            LayoutDialogButton(form.saveButton, form.saveButtonLabel, 984, 719, 324, 62, DialogKey.Primary);
        }

        private void ApplyProductionWordPicker(WordListHubSceneBindings.WordEditorLayoutBinding layout)
        {
            if (layout?.root?.transform is not RectTransform root || layout.viewport == null
                || layout.content == null || layout.scrollRect == null)
                return;

            var colors = InterfacePalette.Current;
            DialogPlace(root, 670, 184, 638, 465);
            DialogBlock(root, "WordPaper", 0, 0, 638, 306, colors.Paper).transform.SetAsFirstSibling();
            DialogPlace(layout.viewport, 10, 8, 603, 290);

            if (layout.emptyNotice != null)
            {
                DialogPlace(layout.emptyNotice.rectTransform, 11, 104, 580, 68);
                DialogText(layout.emptyNotice, 24, colors.Secondary, TextAlignmentOptions.Center);
            }

            Scrollbar scrollbar = layout.scrollRect.verticalScrollbar;
            if (scrollbar == null)
            {
                var track = DialogBlock(root, "WordScrollTrack", 621, 11, 6, 284, colors.Track);
                scrollbar = track.gameObject.AddComponent<Scrollbar>();
                var handle = DialogBlock(track.rectTransform, "Thumb", 0, 0, 6, 90, colors.Handle);
                scrollbar.handleRect = handle.rectTransform;
                scrollbar.targetGraphic = handle;
                scrollbar.direction = Scrollbar.Direction.BottomToTop;
                scrollbar.navigation = new Navigation { mode = Navigation.Mode.None };
                scrollbar.transition = Selectable.Transition.None;
                track.raycastTarget = true;
                layout.scrollRect.verticalScrollbar = scrollbar;
                layout.scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            }
            if (scrollbar.gameObject.name == "WordScrollTrack")
            {
                scrollbar.GetComponent<Image>().color = colors.Track;
                scrollbar.targetGraphic.color = colors.Handle;
            }

            LayoutDialogButton(layout.moveUpButton, null, 0, 407, 108, 56, DialogKey.Secondary, "Up");
            LayoutDialogButton(layout.moveDownButton, null, 120, 407, 108, 56, DialogKey.Secondary, "Down");
            LayoutDialogButton(layout.deleteButton, null, 240, 407, 146, 56, DialogKey.Danger);
            LayoutDialogButton(layout.addButton, null, 398, 407, 240, 56, DialogKey.Dark);
        }

        private void ApplyProductionConfirmation(WordListHubSceneBindings.ConfirmationBinding confirmation,
            string confirmLabel, string cancelLabel)
        {
            if (!CanStyleProductionDialog || confirmation?.root?.transform is not RectTransform root
                || confirmation.message == null)
                return;

            var modal = sceneBindings.modal;
            var colors = InterfacePalette.Current;
            bool deleting = confirmation == modal.deleteList;
            bool editing = confirmation == modal.contentChange;
            string subject = editing ? editDraft?.Title
                : deleting && !string.IsNullOrEmpty(pendingDeleteListId) ? backend?.FindById(pendingDeleteListId)?.Title
                : null;
            bool hasSubject = !string.IsNullOrWhiteSpace(subject);
            const int width = 1006;
            const int height = 470;
            ApplyProductionModalFrame(width, height, () =>
            {
                if (confirmation.cancelButton != null && !string.IsNullOrEmpty(cancelLabel))
                    confirmation.cancelButton.onClick.Invoke();
                else
                    CloseDialog();
            });

            DialogPlace(root, 0, 0, width, height);
            TMP_Text subjectLabel = DialogLabel(root, "ConfirmationSubject");
            subjectLabel.gameObject.SetActive(hasSubject);
            subjectLabel.text = subject ?? string.Empty;
            DialogPlace(subjectLabel.rectTransform, 53, 120, 900, 56);
            TMP_Text localizedText = modal.editList?.titleInput?.textComponent;
            if (localizedText != null)
            {
                subjectLabel.font = localizedText.font;
                subjectLabel.fontSharedMaterial = localizedText.fontSharedMaterial;
            }
            DialogText(subjectLabel, 32, colors.Ink, TextAlignmentOptions.MidlineLeft, true);
            DialogPlace(confirmation.message.rectTransform, 53, hasSubject ? 185 : 125, 900, hasSubject ? 132 : 192);
            DialogText(confirmation.message, 27, colors.Secondary, TextAlignmentOptions.TopLeft, wrap: true);
            DialogBlock(root, "ConfirmationFooter", 53, 328, 900, 2, colors.Track);
            LayoutDialogButton(confirmation.cancelButton, confirmation.cancelLabel, 53, 361, 255, 67, DialogKey.Secondary);
            LayoutDialogButton(confirmation.confirmButton, confirmation.confirmLabel, 587, 361, 366, 67,
                deleting ? DialogKey.Danger : DialogKey.Primary, confirmLabel);
        }

        private RectTransform ApplyProductionModalFrame(float width, float height, UnityAction close)
        {
            WordListHubSceneBindings.ModalBinding modal = sceneBindings.modal;
            RectTransform panel = modal.title.transform.parent as RectTransform;
            RectTransform overlay = modal.root?.transform as RectTransform;
            if (panel == null || overlay == null)
                return null;

            Transform host = sceneBindings.card.parent;
            if (overlay.parent != host)
                overlay.SetParent(host, false);
            overlay.SetAsLastSibling();
            overlay.anchorMin = Vector2.zero;
            overlay.anchorMax = Vector2.one;
            overlay.offsetMin = Vector2.zero;
            overlay.offsetMax = Vector2.zero;
            if (overlay.TryGetComponent(out Image scrim))
            {
                SetDialogImage(scrim, DialogScrim);
                scrim.raycastTarget = true;
            }

            CenterProductionPanel(panel, width, height);
            if (panel.TryGetComponent(out Image background))
                SetDialogImage(background, Color.clear);
            LayoutDialogFrame(panel, width, height);
            DialogPlace(modal.title.rectTransform, 53, 29, width - 170, 67);
            DialogHeading(modal.title);
            Button closeButton = DialogControl(panel, "ProductionClose", "×", width - 102, 30, 51, 53, DialogKey.Secondary);
            BindButton(closeButton, close);
            closeButton.transform.SetAsLastSibling();
            return panel;
        }

        private void ApplyProductionDialogPalette()
        {
            if (!CanStyleProductionDialog)
                return;

            var modal = sceneBindings.modal;
            PrepareNativeDropdownArrow(modal.newList?.languageDropdown, readOnly: true);
            PrepareNativeDropdownArrow(modal.editList?.languageDropdown, readOnly: true);
            PrepareNativeDropdownArrow(sceneBindings.library?.languageFilter);
            PrepareNativeDropdownArrow(sceneBindings.library?.playedFilter);
            PrepareNativeDropdownArrow(sceneBindings.library?.sortFilter);
            PrepareNativeDropdownArrow(sceneBindings.library?.directionFilter);
            PrepareNativeDropdownArrow(sceneBindings.community?.connectionState);
            PrepareNativeDropdownArrow(sceneBindings.achievements?.filter);
            if (openFilterMenu != null)
                ApplyProductionFilterLayout(openFilterMenu);
            if (modal.root == null || !modal.root.activeSelf)
                return;

            if (modal.newList?.root != null && modal.newList.root.activeSelf)
                ApplyProductionListForm(modal.newList, false);
            else if (modal.editList?.root != null && modal.editList.root.activeSelf)
                ApplyProductionListForm(modal.editList, true);
            else
            {
                foreach (var confirmation in new[] { modal.contentChange, modal.deleteList, modal.playResult })
                {
                    if (confirmation?.root != null && confirmation.root.activeSelf)
                        ApplyProductionConfirmation(confirmation, confirmation.confirmLabel?.text, confirmation.cancelLabel?.text);
                }
            }
        }

        private static void PrepareNativeDropdownArrow(TMP_Dropdown dropdown, bool readOnly = false)
        {
            TMP_Text arrow = dropdown?.transform.Find("Arrow")?.GetComponent<TMP_Text>();
            if (arrow == null)
                return;
            if (readOnly)
                arrow.gameObject.SetActive(false);
            else if (arrow.text == "\u25BE" && (arrow.font == null || !arrow.font.HasCharacter('\u25BE')))
                arrow.text = "v";
        }

        private void ApplyProductionFilterLayout(WordListHubSceneBindings.FilterMenuBinding menu)
        {
            if (!CanStyleProductionDialog || menu?.panel?.transform is not RectTransform panel
                || menu.scrollRect?.viewport == null || menu.content is not RectTransform content
                || menu.sections == null || menu.sections.Count == 0)
                return;

            bool achievements = menu == sceneBindings.achievements?.filterMenu;
            bool community = menu == sceneBindings.community?.connectionMenu;
            bool library = menu == sceneBindings.library?.filtersMenu;
            var colors = InterfacePalette.Current;
            if (menu.panel.TryGetComponent(out Image backing))
                SetDialogImage(backing, Color.clear);

            var viewport = menu.scrollRect.viewport;
            if (content.TryGetComponent(out LayoutGroup layout))
                layout.enabled = false;
            if (content.TryGetComponent(out ContentSizeFitter fitter))
                fitter.enabled = false;
            menu.scrollRect.vertical = false;
            menu.scrollRect.horizontal = false;
            if (achievements)
            {
                panel.SetAsLastSibling();
                if (menu.toggleButton?.transform is RectTransform trigger && panel.parent is RectTransform page)
                {
                    Vector3 lowerRight = page.InverseTransformPoint(trigger.TransformPoint(
                        new Vector3(trigger.rect.xMax, trigger.rect.yMin)));
                    DialogPlace(panel, lowerRight.x - page.rect.xMin - 385,
                        page.rect.yMax - lowerRight.y + 9, 385, 226);
                }
                DialogBlock(panel, "FilterSurface", 0, 0, 385, 226, colors.Paper).transform.SetAsFirstSibling();
                DialogPlace(viewport, 0, 0, 385, 226);
                DialogPlace(content, 0, 0, 385, 226);
                int index = 0;
                foreach (var section in menu.sections)
                {
                    if (section?.heading != null)
                        section.heading.gameObject.SetActive(false);
                    if (section?.options == null)
                        continue;
                    foreach (var option in section.options)
                        LayoutFilterOption(option, 10, 10 + 69 * index++, 365, 64);
                }
                return;
            }

            const int width = 980;
            int height = library ? 832 : 612;
            Transform host = sceneBindings.card.parent;
            if (panel.parent != host)
                panel.SetParent(host, false);
            panel.SetAsLastSibling();
            CenterProductionPanel(panel, width, height);
            LayoutDialogFrame(panel, width, height);
            var scrim = DialogBlock(panel, "FilterScrim", 0, 0, 10000, 10000, DialogScrim);
            scrim.rectTransform.anchorMin = scrim.rectTransform.anchorMax = scrim.rectTransform.pivot
                = new Vector2(.5f, .5f);
            scrim.rectTransform.anchoredPosition = Vector2.zero;
            scrim.raycastTarget = true;
            scrim.transform.SetAsFirstSibling();

            TMP_Text title = DialogLabel(panel, "ProductionFilterTitle");
            title.text = "Filters";
            DialogPlace(title.rectTransform, 51, 29, 760, 57);
            DialogHeading(title);

            BindButton(DialogControl(panel, "ProductionFilterClose", "×", 884, 30, 46, 53, DialogKey.Secondary),
                () => SetFilterMenuOpen(menu, false));

            DialogPlace(viewport, 51, 105, 878, height - 211);
            DialogPlace(content, 0, 0, 878, height - 211);
            int top = 0;
            if (library)
            {
                LayoutProductionFavoriteFilter(content);
                top = 107;
            }
            string[] sectionTitles = community
                ? new[] { "LANGUAGE", "DOWNLOADS", "SORT BY" }
                : new[] { "LANGUAGE", "PLAYED", "SORT BY", "ORDER" };
            var sectionKinds = community
                ? new[] { WordListHubSceneBindings.LibraryFilterKind.CommunityLanguage,
                    WordListHubSceneBindings.LibraryFilterKind.CommunityDownloadState,
                    WordListHubSceneBindings.LibraryFilterKind.CommunitySort }
                : new[] { WordListHubSceneBindings.LibraryFilterKind.Language,
                    WordListHubSceneBindings.LibraryFilterKind.Played, WordListHubSceneBindings.LibraryFilterKind.Sort,
                    WordListHubSceneBindings.LibraryFilterKind.Order };

            for (int sectionIndex = 0; sectionIndex < sectionKinds.Length; ++sectionIndex)
            {
                var section = menu.sections.Find(value => value?.kind == sectionKinds[sectionIndex]);
                if (section?.options == null)
                    continue;

                if (section.heading != null)
                {
                    section.heading.text = sectionTitles[sectionIndex];
                    DialogPlace(section.heading.rectTransform, 0, top, 878, 30);
                    DialogText(section.heading, 23, colors.Secondary, TextAlignmentOptions.MidlineLeft, true);
                }

                var visible = section.options.FindAll(option => option?.button != null && option.button.gameObject.activeSelf);
                int columns = Mathf.Max(1, visible.Count > 4 ? 3 : visible.Count);
                float pitch = 890f / columns;
                const int rowStep = 56;
                for (int index = 0; index < visible.Count; ++index)
                    LayoutFilterOption(visible[index], (index % columns) * pitch, top + 36 + rowStep * (index / columns),
                        pitch - 12, 48);
                int rows = Mathf.Max(1, Mathf.CeilToInt(visible.Count / (float)columns));
                top += 51 + rows * rowStep;
            }

            BindButton(DialogControl(panel, "ProductionFilterReset", "Reset", 51, height - 83, 210, 58, DialogKey.Secondary),
                () => ResetProductionFilters(community));
            BindButton(DialogControl(panel, "ProductionFilterDone", "Done", 659, height - 83, 270, 58, DialogKey.Primary),
                () => SetFilterMenuOpen(menu, false));
        }

        private void LayoutProductionFavoriteFilter(RectTransform content)
        {
            TMP_Text heading = DialogLabel(content, "ProductionLibraryViewHeading");
            heading.text = "SHOW LISTS";
            DialogPlace(heading.rectTransform, 0, 0, 878, 30);
            DialogText(heading, 23, InterfacePalette.Current.Secondary, TextAlignmentOptions.MidlineLeft, true);
            productionAllListsFilter = DialogControl(content, "ProductionFilterAllLists", "All",
                0, 36, 433, 48, DialogKey.Paper);
            productionFavouritesFilter = DialogControl(content, "ProductionFilterFavourites", "Favourites",
                445, 36, 433, 48, DialogKey.Paper);
            BindButton(productionAllListsFilter, () => SetLibraryView(MockupLibraryView.All));
            BindButton(productionFavouritesFilter, () => SetLibraryView(MockupLibraryView.Favorites));
            SyncProductionFavoriteFilter();
        }

        private void SyncProductionFavoriteFilter()
        {
            if (query == null || productionAllListsFilter == null || productionFavouritesFilter == null)
                return;

            bool favourites = query.View == MockupLibraryView.Favorites;
            StyleProductionFilterButton(productionAllListsFilter,
                productionAllListsFilter.GetComponentInChildren<TMP_Text>(true), !favourites);
            StyleProductionFilterButton(productionFavouritesFilter,
                productionFavouritesFilter.GetComponentInChildren<TMP_Text>(true), favourites);
        }

        private void LayoutFilterOption(WordListHubSceneBindings.FilterOptionBinding option,
            float x, float top, float width, float height)
        {
            if (option?.button == null)
                return;

            productionFilterOptions.Add(option.button);
            bool selected = option.selectedVisual != null
                ? option.selectedVisual.activeSelf
                : option.label != null && option.label.text.StartsWith("✓", StringComparison.Ordinal);
            LayoutDialogButton(option.button, option.label, x, top, width, height,
                selected ? DialogKey.Dark : DialogKey.Paper, option.optionLabel);
            StyleProductionFilterSelection(option, selected);
        }

        private void StyleProductionFilterSelection(WordListHubSceneBindings.FilterOptionBinding option, bool selected)
        {
            if (!productionMode || option?.button == null || !productionFilterOptions.Contains(option.button))
                return;

            if (option.selectedVisual != null && option.selectedVisual.TryGetComponent(out Graphic oldSelection))
                oldSelection.color = Color.clear;
            if (option.label != null)
                option.label.text = option.optionLabel;
            StyleProductionFilterButton(option.button, option.label, selected);
        }

        private static void StyleProductionFilterButton(Button button, TMP_Text label, bool selected)
        {
            var colors = InterfacePalette.Current;
            StyleDialogSelectable(button, selected ? colors.Ink : colors.Paper);
            if (label != null)
                label.color = selected ? colors.Shell : colors.Ink;
        }

        private void ResetProductionFilters(bool community)
        {
            if (community)
            {
                var defaults = new MockupDiscoveryQuery();
                communityQuery.LanguageFilter = defaults.LanguageFilter;
                communityQuery.DownloadFilter = defaults.DownloadFilter;
                communityQuery.SortMode = defaults.SortMode;
                communityQuery.SortDirection = defaults.SortDirection;
                RequestCommunityRefresh();
            }
            else
            {
                var defaults = new MockupLibraryQuery();
                query.LanguageFilter = defaults.LanguageFilter;
                query.PlayedFilter = defaults.PlayedFilter;
                query.SortMode = defaults.SortMode;
                query.SortDirection = defaults.SortDirection;
                SetLibraryView(defaults.View);
            }
        }

        private void CenterProductionPanel(RectTransform panel, float width, float height)
        {
            var stage = sceneBindings.card;
            var parent = (RectTransform)panel.parent;
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(.5f, .5f);
            panel.sizeDelta = new Vector2(width, height);
            panel.anchoredPosition =
                (Vector2)parent.InverseTransformPoint(stage.TransformPoint(stage.rect.center)) - parent.rect.center;
            float scale = Mathf.Clamp(Mathf.Min((stage.rect.width - 48) / width, (stage.rect.height - 36) / height), .25f, 1f);
            scale *= parent.InverseTransformVector(stage.TransformVector(Vector3.right)).magnitude;
            panel.localScale = new Vector3(scale, scale, 1f);
        }

        private static void LayoutDialogFrame(RectTransform panel, float width, float height)
        {
            var colors = InterfacePalette.Current;
            Image shadow = DialogBlock(panel, "ProductionShadow", 0, 10, width, height, colors.Ink);
            Image surface = DialogBlock(panel, "ProductionSurface", 0, 0, width, height, DialogShell);
            Image accent = DialogBlock(panel, "ProductionAccent", 0, 0, width, 9, DialogAccent);
            accent.transform.SetAsFirstSibling();
            surface.transform.SetAsFirstSibling();
            shadow.transform.SetAsFirstSibling();
        }

        private void DialogFieldLabel(RectTransform root, string name, float x, float top, string text)
        {
            TMP_Text label = root.Find(name)?.GetComponent<TMP_Text>();
            if (label == null)
                return;
            label.gameObject.SetActive(true);
            label.text = text;
            DialogPlace(label.rectTransform, x, top, 508, 37);
            DialogText(label, 23, InterfacePalette.Current.Secondary, TextAlignmentOptions.MidlineLeft, true);
        }

        private static void LayoutDialogInput(TMP_InputField input, float x, float top, float width, float height,
            bool multiline, string placeholder = null)
        {
            var colors = InterfacePalette.Current;
            DialogPlace(input.transform as RectTransform, x, top, width, height);
            StyleDialogSelectable(input, colors.Paper);

            if (input.textViewport != null)
            {
                input.textViewport.anchorMin = Vector2.zero;
                input.textViewport.anchorMax = Vector2.one;
                input.textViewport.offsetMin = new Vector2(19, multiline ? 12 : 3);
                input.textViewport.offsetMax = new Vector2(-19, multiline ? -14 : -3);
            }

            var align = multiline ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.MidlineLeft;
            if (input.textComponent != null)
                DialogText(input.textComponent, 27, colors.Ink, align, wrap: multiline, inputText: true);
            if (input.placeholder is TMP_Text hint)
            {
                DialogText(hint, 25, colors.Muted, align, wrap: multiline);
                if (placeholder != null)
                    hint.text = placeholder;
            }
            input.customCaretColor = true;
            input.caretColor = colors.Ink;
            input.selectionColor = colors.Selection;
            DialogBlock((RectTransform)input.transform, "InputEdge", 0, height - 3, width, 3, colors.Track);
        }

        private static void LayoutDialogButton(Button button, TMP_Text label, float x, float top, float width,
            float height, DialogKey kind, string caption = null)
        {
            if (button == null)
                return;

            var colors = InterfacePalette.Current;
            Color face = kind switch
            {
                DialogKey.Primary => DialogAccent,
                DialogKey.Dark => colors.Ink,
                DialogKey.Danger => colors.Danger,
                DialogKey.Secondary => colors.Control,
                _ => colors.Paper
            };
            Color ink = kind switch
            {
                DialogKey.Dark => colors.Shell,
                DialogKey.Danger => colors.DangerInk,
                _ => colors.Ink
            };
            DialogPlace(button.transform as RectTransform, x, top, width, height);
            Image shadow = DialogBlock((RectTransform)button.transform, "KeyEdge", 0, height - 4, width, 4,
                kind == DialogKey.Primary ? Color.Lerp(face, colors.Ink, .45f) : colors.Track);
            shadow.transform.SetAsFirstSibling();
            StyleDialogSelectable(button, face);
            label ??= button.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                DialogPlace(label.rectTransform, 4, 0, width - 8, height - 3);
                DialogText(label, kind == DialogKey.Primary ? 28 : 23, ink, TextAlignmentOptions.Center, true);
                if (caption != null)
                    label.text = caption;
            }
        }

        private Button DialogControl(RectTransform parent, string name, string label, float x, float top,
            float width, float height, DialogKey kind)
        {
            RectTransform rect = DialogChild(parent, name);
            if (!rect.TryGetComponent(out Button button))
            {
                var image = rect.gameObject.AddComponent<Image>();
                button = rect.gameObject.AddComponent<Button>();
                button.targetGraphic = image;
                button.navigation = new Navigation { mode = Navigation.Mode.None };
            }
            TMP_Text text = DialogLabel(rect, "Label");
            LayoutDialogButton(button, text, x, top, width, height, kind, label);
            if (label == "×")
            {
                text.font = TMP_Settings.defaultFontAsset;
                if (text.font != null)
                    text.fontSharedMaterial = text.font.material;
                text.fontSize = 38;
            }
            return button;
        }

        private TMP_Text DialogLabel(RectTransform parent, string name)
        {
            RectTransform rect = DialogChild(parent, name);
            if (!rect.TryGetComponent(out TMP_Text label))
            {
                label = rect.gameObject.AddComponent<TextMeshProUGUI>();
                TMP_Text template = sceneBindings.modal.title;
                if (template != null)
                {
                    label.font = template.font;
                    label.fontSharedMaterial = template.fontSharedMaterial;
                }
            }
            return label;
        }

        private static void StyleDialogSelectable(Selectable selectable, Color face)
        {
            if (selectable.targetGraphic is Image image)
            {
                SetDialogImage(image, Color.white);
                image.raycastTarget = true;
            }
            selectable.transition = Selectable.Transition.ColorTint;
            selectable.colors = InterfacePalette.Current.ButtonColors(selectable.colors, face);
        }

        private static Image DialogBlock(RectTransform parent, string name, float x, float top, float width,
            float height, Color color)
        {
            RectTransform rect = DialogChild(parent, name);
            if (!rect.TryGetComponent(out Image image))
                image = rect.gameObject.AddComponent<Image>();
            DialogPlace(rect, x, top, width, height);
            SetDialogImage(image, color);
            image.raycastTarget = false;
            return image;
        }

        private static RectTransform DialogChild(RectTransform parent, string name)
        {
            if (parent.Find(name) is RectTransform existing)
                return existing;
            var child = new GameObject(name, typeof(RectTransform), typeof(WordListHubRuntimeInstance));
            child.layer = parent.gameObject.layer;
            var rect = (RectTransform)child.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        private static void SetDialogImage(Image image, Color color)
        {
            image.sprite = null;
            image.type = Image.Type.Simple;
            image.color = color;
        }

        private static void DialogPlace(RectTransform rect, float x, float top, float width, float height)
        {
            if (rect == null)
                return;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -top);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void DialogHeading(TMP_Text text)
        {
            if (productionDialogTitleFont == null)
                productionDialogTitleFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/Roboto-Bold SDF");
            if (productionDialogTitleFont != null && text.font != productionDialogTitleFont)
            {
                text.font = productionDialogTitleFont;
                text.fontSharedMaterial = productionDialogTitleFont.material;
            }
            DialogText(text, 42, InterfacePalette.Current.Ink, TextAlignmentOptions.MidlineLeft,
                productionDialogTitleFont == null);
        }

        private static void DialogText(TMP_Text text, float size, Color color, TextAlignmentOptions alignment,
            bool bold = false, bool wrap = false, bool inputText = false)
        {
            text.enableAutoSizing = false;
            text.fontSize = size;
            text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            text.color = color;
            text.alignment = alignment;
            text.margin = Vector4.zero;
            text.textWrappingMode = inputText
                ? (wrap ? TextWrappingModes.PreserveWhitespace : TextWrappingModes.PreserveWhitespaceNoWrap)
                : (wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap);
            if (!inputText)
            {
                text.overflowMode = wrap ? TextOverflowModes.Overflow : TextOverflowModes.Ellipsis;
                text.raycastTarget = false;
            }
        }
    }
}

