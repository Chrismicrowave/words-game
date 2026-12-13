#if UNITY_EDITOR
using PlayerPrefs = FellowshipEditorPrefs;
#endif
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Words.UiMockups.WordListHub
{
    // Presentation only. The original scene bindings own input, access checks and persistence.
    public sealed partial class WordListHubMockupController
    {
        private const float PanelWidth = 1612f, PanelHeight = 896f;
        private const float PaneX = 992f, PaneWidth = 580f;
        private static readonly Color ActionOrange = new Color32(255, 145, 76, 255);
        private static readonly Color ActionInk = new Color32(39, 39, 39, 255);

        private bool UsesPanelLayout => productionMode && Application.isPlaying
            && sceneBindings != null && sceneBindings.card != null && sceneBindings.hubRoot != null
            && sceneBindings.navigationRoot != null && sceneBindings.hostRoot != null
            && sceneBindings.hubRoot.parent == sceneBindings.card;

        private static void Place(Component target, float x, float y, float w, float h)
        {
            if (target != null) SetTopLeftRect(target.transform as RectTransform, x, y, w, h);
        }

        private static void Inset(RectTransform r, float x, float y)
        {
            if (r == null) return;
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.pivot = Vector2.one * 0.5f;
            r.offsetMin = new Vector2(x, y);
            r.offsetMax = new Vector2(-x, -y);
        }

        private static void Face(Component obj, Color color)
        {
            if (obj && obj.TryGetComponent(out Image image))
            {
                image.sprite = null;
                image.color = color;
            }
        }

        private static void InkText(TMP_Text text, float size, Color color, bool bold = false,
            TextAlignmentOptions alignment = TextAlignmentOptions.Left, bool wrap = false)
        {
            if (!text) return;
            text.color = color;
            text.fontSize = size;
            text.fontSizeMax = size;
            text.fontSizeMin = Mathf.Min(size, Mathf.Max(14f, size * .66f));
            text.enableAutoSizing = true;
            text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            text.alignment = alignment;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            text.margin = Vector4.zero;
        }

        private static T PanelPart<T>(Transform parent, string key) where T : Graphic
        {
            var child = parent.Find(key);
            if (child) return child.GetComponent<T>();
            var go = new GameObject(key, typeof(RectTransform)) { layer = parent.gameObject.layer };
            go.transform.SetParent(parent, false);
            var graphic = go.AddComponent<T>();
            graphic.raycastTarget = false;
            return graphic;
        }

        private TMP_Text PanelCaption(Transform parent, string key, TMP_Text source)
        {
            var label = PanelPart<TextMeshProUGUI>(parent, key);
            if (source) label.font = source.font;
            label.richText = false;
            return label;
        }

        private void PanelButton(Button button, TMP_Text label, float x, float y, float w, float h,
            Color fill, Color ink, float size = 21f)
        {
            if (!button) return;
            Place(button, x, y, w, h);
            if (button.targetGraphic is Image face)
            {
                face.sprite = null;
                face.color = Color.white;
                button.colors = palette.ButtonColors(button.colors, fill);
            }
            if (!label) return;
            if (label.transform.parent == button.transform) Inset(label.rectTransform, 7, 3);
            InkText(label, size, ink, true, TextAlignmentOptions.Center, true);
        }

        private void ActionKey(WordListHubSceneBindings.ButtonBinding binding, float x, float y,
            float w, float h, bool primary = false, bool danger = false)
        {
            if (binding == null) return;
            PanelButton(binding.button, binding.label, x, y, w, h,
                primary ? ActionOrange : danger ? palette.Danger : palette.Control,
                primary ? ActionInk : danger ? palette.DangerInk : palette.Ink, primary ? 27f : 20f);
        }

        private void ApplyPanelLayout()
        {
            var b = sceneBindings;
            if (b.card.TryGetComponent(out VerticalLayoutGroup vertical)) vertical.enabled = false;
            if (b.navigationRoot.TryGetComponent(out HorizontalLayoutGroup horizontal)) horizontal.enabled = false;
            var card = b.card;
            card.anchorMin = card.anchorMax = card.pivot = Vector2.one * .5f;
            card.sizeDelta = new Vector2(PanelWidth, PanelHeight);
            card.anchoredPosition = Vector2.zero;
            Face(card, palette.Shell);
            Place(b.hubRoot, 0, 0, PanelWidth, PanelHeight);
            Place(b.navigationRoot, 0, 0, PanelWidth, 108);
            var header = PanelPart<Image>(b.navigationRoot, "TabStrip");
            header.color = palette.Pane;
            Inset(header.rectTransform, 0, 0);
            header.transform.SetAsFirstSibling();
            var dim = card.parent.Find("Dim");
            if (dim) Face(dim, palette.Shade);
            foreach (var entry in b.pages)
                if (entry?.root) Place(entry.root.transform, 0, 108, PanelWidth, PanelHeight-108);
            StylePanelTabs(currentPage);
            FitHubPanel();
            SetupChallengePanel(b.challenges);
            SetupLibraryPanel(b.library);
            SetupCommunityPanel(b.community);
            SetupAchievementPanel(b.achievements);
        }

        private void ShowAccessRequirement(WordListHubPage page, MockupHubPageAccess access)
        {
            bool library = page == WordListHubPage.Library;
            Transform detail = library ? sceneBindings.library.detailPane : sceneBindings.community.detailPane;
            if (!detail) return;
            var surface = detail.Find("AccessRequirement");
            if (access == null || access.IsUnlocked)
            {
                if (surface) surface.gameObject.SetActive(false);
                return;
            }
            var card = PanelPart<Image>(detail, "AccessRequirement");
            card.gameObject.SetActive(true);
            card.transform.SetAsLastSibling();
            card.color = palette.Paper;
            Inset(card.rectTransform, 0, 0);
            var caption = PanelCaption(card.transform, "Condition", sceneBindings.library.detailTitle);
            bool zh = PlayerPrefs.GetString(SettingsManager.KeyUILanguage, "en") == "zh-Hans";
            string track = zh ? (access.TrackLabel == "Chinese" ? "中文" : "英文") : access.TrackLabel;
            caption.text = !access.IsAvailable
                ? (zh ? "当前版本暂不开放此功能。" : "Unavailable in this profile.")
                : zh ? $"完成 {access.RequiredChallenges} 个{track}挑战后解锁。"
                : access.RequiredChallenges == 1 ? "Finish Level 1 to unlock this tab."
                : $"Complete {access.RequiredChallenges} {track} challenges to unlock this tab.";
            InkText(caption, 33, palette.Ink, true, TextAlignmentOptions.Left, true);
            Place(caption, 44, 133, 487, 145);
            var count = PanelCaption(card.transform, "Progress", sceneBindings.navChallenges.label);
            count.text = access.IsAvailable ? $"{access.CompletedChallenges} / {access.RequiredChallenges}" : "";
            InkText(count, 32, palette.Accent, true);
            Place(count, 44, 321, 487, 60);
            var bar = PanelPart<Image>(card.transform, "Track");
            Place(bar, 44, 401, 487, 13);
            bar.color = palette.Track;
            bar.gameObject.SetActive(access.IsAvailable);
            var fill = PanelPart<Image>(bar.transform, "Progress");
            Place(fill, 0, 0, 487 * Mathf.Clamp01((float)access.CompletedChallenges / Mathf.Max(1,access.RequiredChallenges)), 13);
            fill.color = palette.Accent;
        }

        private Vector2 panelViewport;
        private void FitHubPanel()
        {
            var card = sceneBindings.card;
            if (!(card.parent is RectTransform parent)) return;
            panelViewport = parent.rect.size;
            float scale = Mathf.Min(1f, parent.rect.width / 1770f, parent.rect.height / 990f);
            if (scale <= 0) return;
            card.localScale = Vector3.one * scale;
            var close = sceneBindings.closeHub?.button;
            if (!close) return;
            var rt = (RectTransform)close.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.one * .5f;
            rt.sizeDelta = new Vector2(74,74);
            rt.localScale = card.localScale;
            rt.anchoredPosition = new Vector2(PanelWidth/2 - 66, PanelHeight/2 - 54) * scale;
            if (close.targetGraphic is Image image)
            {
                image.color = Color.white;
                close.colors = palette.ButtonColors(close.colors, palette.Pane);
            }
            var text = sceneBindings.closeHub.label;
            if (text) { Inset(text.rectTransform, 4, 4); InkText(text, 37, palette.Ink, true, TextAlignmentOptions.Center); }
        }

        private void StylePanelTabs(Page page)
        {
            var s = sceneBindings;
            Tab(s.navChallenges, 0, page == Page.Challenges);
            Tab(s.navLibrary, 1, page == Page.Library);
            Tab(s.navCommunity, 2, page == Page.Community);
            const float tabWidth = 361;
            Tab(s.navAchievements, 3, page == Page.Achievements);

            void Tab(WordListHubSceneBindings.ButtonBinding binding, int i, bool selected)
            {
                if (binding?.button == null) return;
                PanelButton(binding.button, binding.label, 32+(tabWidth+2)*i, 19, tabWidth, 89,
                    selected ? palette.Shell : palette.Pane, selected ? palette.Ink : palette.Secondary, 28);
                var bar = PanelPart<Image>(binding.button.transform, "CurrentTabLine");
                Place(bar, 0, 0, tabWidth, 6);
                bar.color = ActionOrange;
                bar.enabled = selected;
            }
        }

        private void SearchBox(TMP_InputField input, float width)
        {
            if (!input) return;
            Place(input, 43, 24, width, 60);
            Face(input, palette.Paper);
            Inset(input.textViewport, 19, 7);
            if (input.textComponent) input.textComponent.fontSize = 24;
            if (input.placeholder is TMP_Text hint) hint.fontSize = 22;
        }

        private void BrowserPane(ScrollRect scroll, string headingName, float y, float height)
        {
            if (!scroll) return;
            var pane = scroll.transform.parent;
            Place(pane, 43, y, 912, height);
            Face(pane, palette.Shell);
            var heading = pane.Find(headingName)?.GetComponent<TMP_Text>();
            if (heading)
            {
                Place(heading, 0, 0, 670, 60);
                InkText(heading, 31, palette.Ink, true);
            }
            Place(scroll, 0, 72, 912, height-72);
            Face(scroll, palette.Shell);
            if (scroll.verticalScrollbar) Face(scroll.verticalScrollbar.handleRect, palette.Handle);
        }

        private void DetailPanel(Transform pane, TMP_Text title, TMP_Text meta, TMP_Text description,
            TMP_Text wordsLabel, TMP_Text status, bool challenge)
        {
            if (!pane || !title || !wordsLabel) return;
            Place(pane, PaneX, challenge ? 27 : 102, PaneWidth, challenge ? 718 : 642);
            Face(pane, palette.Paper);
            var header = title.transform.parent;
            bool nested = header != pane;
            if (nested) { Place(header, 24, 12, 532, 143); Face(header, palette.Paper); }
            int dx = nested ? 0 : 24, dy = nested ? 0 : 12;
            Place(title, dx, dy, 532, 60);
            InkText(title, challenge ? 42 : 34, palette.Ink, true, TextAlignmentOptions.Left, true);
            Place(meta, dx, dy+62, 532, 32);
            InkText(meta, 21, palette.Secondary);
            Place(description, dx, dy+95, 532, 46);
            InkText(description, 21, challenge ? palette.Reward : palette.Ink, false, TextAlignmentOptions.Left, true);
            var words = wordsLabel.transform.parent;
            Place(words, 24, 163, 532, challenge ? 449 : 356);
            Face(words, palette.Paper);
            var rule = PanelPart<Image>(words, "Divider");
            Place(rule, 0, 0, 532, 2);
            rule.color = palette.Track;
            Place(wordsLabel, 0, 7, 532, 31);
            InkText(wordsLabel, 18, palette.Secondary, true);
            var scroll = words.Find("DetailWordsScroll");
            if (scroll) { Place(scroll, 0, 41, 532, challenge ? 402 : 310); Face(scroll, palette.Paper); }
            if (status)
            {
                var panel = status.transform.parent;
                Place(panel, -949, challenge ? 681 : 576, 914, 62);
                Face(panel, palette.Shell);
                Inset(status.rectTransform, 3, 0);
                InkText(status, 20, palette.Secondary, false, TextAlignmentOptions.Left, true);
            }
        }

        private void SetupChallengePanel(WordListHubSceneBindings.ChallengesPageBinding p)
        {
            if (p?.root == null) return;
            BrowserPane(p.listScroll, "ListPaneTitle", 27, 651);
            DetailPanel(p.detailPane, p.detailTitle, p.detailMetadata, p.detailRecords, p.detailWordsLabel, p.status, true);
            Place(p.description, 43, 677, 914, 30);
            LayoutChallengeActions();
        }

        private void LayoutChallengeActions()
        {
            var p = sceneBindings.challenges;
            bool copy = p.copyToCustom?.button && p.copyToCustom.button.gameObject.activeSelf;
            ActionKey(p.copyToCustom, 24, 625, 198, 68);
            ActionKey(p.play, copy ? 236 : 24, 625, copy ? 320 : 532, 68, true);
        }

        private void SetupLibraryPanel(WordListHubSceneBindings.LibraryPageBinding p)
        {
            if (p?.root == null) return;
            BrowserPane(p.listScroll, "ListPaneTitle", 106, 565);
            SearchBox(p.searchInput, 686);
            PanelButton(p.filtersMenu.toggleButton, p.filtersMenu.toggleLabel, 743, 24, 212, 60, palette.Control, palette.Ink);
            SetButtonActive(p.allLists, false);
            SetButtonActive(p.favorites, false);
            LayoutLibraryActions(p);
            DetailPanel(p.detailPane, p.detailTitle, p.detailMetadata, p.detailDescription, p.detailWordsLabel, p.detailStatus, false);
            ActionKey(p.delete, 24, 548, 112, 68, false, true);
            ActionKey(p.copyEditWords, 148, 548, 99, 68);
            ActionKey(p.edit, 259, 548, 139, 68);
            if (p.edit?.label) p.edit.label.textWrappingMode = TextWrappingModes.NoWrap;
            ActionKey(p.play, 410, 548, 146, 68, true);
        }

        // Import, export and Workshop controls vary by profile, selection and publication state.
        private void LayoutLibraryActions(WordListHubSceneBindings.LibraryPageBinding p)
        {
            var actions = new[] { p.createList, p.importList, p.exportList, p.publish, p.unpublish };
            var visible = actions.Where(a => a?.button && a.button.gameObject.activeSelf).ToArray();
            if (visible.Length == 0) return;
            const float gap = 10;
            float Weight(WordListHubSceneBindings.ButtonBinding a) =>
                a.label && a.label.text.Length > 18 ? 1.7f : a == p.createList ? 1.28f : 1f;
            float unit = (PaneWidth - gap * (visible.Length - 1)) / visible.Sum(Weight);
            float x = PaneX;
            foreach (var action in visible)
            {
                float width = unit * Weight(action);
                bool create = action == p.createList;
                bool destructive = action == p.publish && action.label &&
                    action.label.text.IndexOf("delete", System.StringComparison.OrdinalIgnoreCase) >= 0;
                PanelButton(action.button, action.label, x, 24, width, 60,
                    create ? ActionOrange : destructive ? palette.Danger : palette.Control,
                    create ? ActionInk : destructive ? palette.DangerInk : palette.Ink, 21);
                if (action.label && action.label.text.Length <= 12)
                    action.label.textWrappingMode = TextWrappingModes.NoWrap;
                x += width + gap;
            }
        }

        private void SetupCommunityPanel(WordListHubSceneBindings.CommunityPageBinding p)
        {
            if (p?.root == null) return;
            BrowserPane(p.listScroll, "CommunityListTitle", 106, 565);
            SearchBox(p.searchInput, 686);
            PanelButton(p.connectionMenu.toggleButton, p.connectionMenu.toggleLabel, 743, 24, 212, 60, palette.Control, palette.Ink);
            DetailPanel(p.detailPane, p.detailTitle, p.detailAuthor, p.detailDescription, p.detailMetadata, null, false);
            if (p.detailTrustNote)
            {
                Place(p.detailTrustNote, -949, 581, 912, 72);
                InkText(p.detailTrustNote, 18, palette.Secondary, false, TextAlignmentOptions.Left, true);
            }
            if (p.detailSummary) Place(p.detailSummary, 0, 41, 532, 310);
            ActionKey(p.like, 24, 548, 112, 68);
            ActionKey(p.download, 148, 548, 143, 68);
#if UNITY_EDITOR || UNITY_WEBGL || FELLOWSHIP_REVIEW
            SetButtonActive(p.report, false);
            ActionKey(p.play, 303, 548, 253, 68, true);
#else
            ActionKey(p.report, 303, 548, 117, 68, false, true);
            ActionKey(p.play, 432, 548, 124, 68, true);
#endif
        }

        private void SetupAchievementPanel(WordListHubSceneBindings.AchievementsPageBinding p)
        {
            if (p?.root == null || !p.cardContent) return;
            var heading = p.root.transform.Find("AchievementsHeading")?.GetComponent<TMP_Text>();
            Place(heading, 48, 47, 949, 68);
            InkText(heading, 40, palette.Ink, true);
            PanelButton(p.filterMenu.toggleButton, p.filterMenu.toggleLabel, 1207, 48, 354, 65, palette.Control, palette.Ink, 23);
            var scroll = p.cardContent.GetComponentInParent<ScrollRect>(true);
            if (scroll) Place(scroll, 48, 239, 1516, 456);
            if (p.cardContent.TryGetComponent(out HorizontalLayoutGroup group))
            {
                group.spacing = 23;
                group.childControlWidth = group.childControlHeight = false;
                group.childForceExpandWidth = group.childForceExpandHeight = false;
                group.padding = new RectOffset(0,0,0,0);
                group.childAlignment = TextAnchor.UpperLeft;
            }
        }

        private void StyleAchievementCard(WordListHubAchievementCardView v)
        {
            ((RectTransform)v.transform).sizeDelta = new Vector2(489,420);
            Face(v, palette.Tile);
            Place(v.icon, 32, 45, 113, 113);
            Place(v.state, 167, 53, 289, 70);
            InkText(v.state, 23, palette.Accent, true, TextAlignmentOptions.Right, true);
            Place(v.title, 32, 175, 426, 85);
            InkText(v.title, 33, palette.Ink, true, TextAlignmentOptions.Left, true);
            Place(v.description, 32, 265, 426, 86);
            InkText(v.description, 24, palette.Secondary, false, TextAlignmentOptions.Left, true);
            Place(v.progress, 32, 358, 426, 48);
            InkText(v.progress, 21, palette.Reward, true);
        }

        private void ShowAchievementProgress()
        {
            var p = sceneBindings.achievements;
            int count = backend.Achievements.Count;
            int done = backend.Achievements.Count(t => t.Status == MockupAchievementStatus.Unlocked);
            var text = PanelCaption(p.root.transform, "AchievementCount", p.filterMenu.toggleLabel);
            text.text = done + " / " + count + " UNLOCKED";
            InkText(text, 24, palette.Accent);
            Place(text, 48, 128, 767, 42);
            var track = PanelPart<Image>(p.root.transform, "AchievementTrack");
            track.color = palette.Track;
            Place(track, 48, 187, 1516, 9);
            var progress = PanelPart<Image>(track.transform, "Progress");
            progress.color = palette.Accent;
            Place(progress, 0, 0, 1516f * done / Mathf.Max(1, count), 9);
            var empty = PanelCaption(p.root.transform, "NoMatchingAchievements", sceneBindings.library.detailTitle);
            empty.text = achievementFilter == AchievementFilter.InProgress && done == count && done > 0
                ? "All achievements unlocked." : "No matching achievements.";
            Place(empty, 48, 289, 1400, 104);
            InkText(empty, 31, palette.Secondary);
            empty.enabled = !p.cardContent.Cast<Transform>().Any(t => t.gameObject.activeSelf);
        }

        private void ShowLevelProgress(IReadOnlyList<MockupWordList> items)
        {
            var p = sceneBindings.challenges;
            var parent = p.listScroll.transform.parent;
            int done = items.Count(t => t.HasCompletedChallenge);
            var title = PanelCaption(parent, "CompletedCount", sceneBindings.navChallenges.label);
            title.text = done + " / " + items.Count + " CLEARED";
            Place(title, 552, 2, 337, 39);
            InkText(title, 22, palette.Secondary, true, TextAlignmentOptions.Right);
            var track = PanelPart<Image>(parent, "LevelTrack");
            track.color = palette.Track;
            Place(track, 553, 49, 337, 7);
            var fill = PanelPart<Image>(track.transform, "Progress");
            fill.color = palette.Accent;
            Place(fill, 0, 0, 337f * done / Mathf.Max(1,items.Count), 7);
        }

        private void ShowCommunityByline(Transform row, MockupDiscoveryItem item)
        {
            var byline = PanelCaption(row, "Byline", sceneBindings.community.detailTitle);
            byline.text = item.RemoteAuthor;
            var likes = PanelCaption(row, "CommunityLikes", sceneBindings.community.detailTitle);
            likes.text = item.LikeCount == 1 ? "1 like" : item.LikeCount + " likes";
        }

        private float LayoutPanelTiles(IReadOnlyList<RectTransform> tiles, float width, float top)
        {
            const float gap = 16f;
            int columns = Mathf.Clamp(Mathf.FloorToInt((width + gap) / (246f + gap)), 1, 3);
            float size = (width - gap * (columns - 1)) / columns;
            bool levels = currentPage == Page.Challenges;

            for (int i = 0; i < tiles.Count; i++)
            {
                RectTransform tile = tiles[i];
                SetTopLeftRect(tile, i % columns * (size + gap), top + i / columns * (size + gap), size, size);
                if (tile.TryGetComponent(out LayoutElement layout))
                {
                    layout.minWidth = layout.preferredWidth = size;
                    layout.minHeight = layout.preferredHeight = size;
                }

                if (levels && tile.TryGetComponent(out WordListHubLibraryRowView level))
                    LayoutLevelTile(level, size, i + 1);
                else
                    LayoutWordListTile(tile, size);
            }

            int rowCount = (tiles.Count + columns - 1) / columns;
            return rowCount * size + (rowCount - 1) * gap;
        }

        private void LayoutWordListTile(RectTransform tile, float size)
        {
            // Scene-authored and generated rows share these label names.
            foreach (TMP_Text label in tile.GetComponentsInChildren<TMP_Text>(true))
            {
                switch (label.name)
                {
                    case "ListTitle":
                    case "DiscoveryTitle":
                        LayoutCardTitle(label, size);
                        break;
                    case "ListMetadata":
                    case "DiscoveryMetadata":
                        LayoutCardMetadata(label, size);
                        break;
                    case "Byline":
                        Place(label, 18, size * .67f, size - 36, 31);
                        InkText(label, 19, palette.Secondary);
                        break;
                    case "CommunityLikes":
                        Place(label, 18, 10, size - 112, 31);
                        InkText(label, 19, palette.Secondary, true);
                        break;
                    case "FavoriteMark":
                        var favorite = label.GetComponentInParent<Button>(true);
                        if (favorite && favorite.transform != tile)
                        {
                            Place(favorite, size - 60, 6, 48, 46);
                            if (label.transform != favorite.transform)
                                Inset(label.rectTransform, 1, 1);
                        }
                        else
                            Place(label, size - 60, 6, 48, 46);
                        InkText(label, 34, FavoriteInk(label), false, TextAlignmentOptions.Center);
                        label.raycastTarget = true;
                        break;
                    case "BestTime":
                        LayoutCardTime(label, size);
                        break;
                    case "PersonalStars":
                        LayoutCardStars(label, size);
                        break;
                    case "DiscoveryStatus":
                        Place(label, size - 99, 10, 81, 31);
                        InkText(label, 16, palette.Accent, true, TextAlignmentOptions.Right);
                        break;
                }
            }

            if (tile.TryGetComponent(out WordListHubLibraryRowView item) && item.badgeRoot)
                LayoutCardBadge(item.badgeRoot, item.badge, size);
            else if (sceneBindings.library.authoredRows != null)
                foreach (var authored in sceneBindings.library.authoredRows)
                    if (authored?.root && authored.root.transform == tile)
                    {
                        LayoutCardBadge(authored.badgeRoot, authored.badge, size);
                        break;
                    }
        }

        private void LayoutCardTitle(TMP_Text label, float size)
        {
            Place(label, 18, size * .18f, size - 36, size * .29f);
            InkText(label, 32, palette.Ink, true, TextAlignmentOptions.MidlineLeft, true);
        }

        private void LayoutCardMetadata(TMP_Text label, float size)
        {
            Place(label, 18, size * .52f, size - 36, 32);
            InkText(label, 19, palette.Secondary);
        }

        private void LayoutCardTime(TMP_Text label, float size)
        {
            Place(label, size - 124, size - 52, 106, 35);
            InkText(label, 20, palette.Ink, true, TextAlignmentOptions.Right);
        }

        private void LayoutCardStars(TMP_Text label, float size)
        {
            Place(label, 18, size - 52, size - 148, 35);
            InkText(label, 22, palette.Reward);
        }

        private void LayoutCardBadge(GameObject root, TMP_Text label, float size)
        {
            if (!root) return;
            Place(root.transform, 18, 10, size - 84, 31);
            if (!label) return;
            if (label.transform != root.transform)
                Inset(label.rectTransform, 2, 0);
            InkText(label, 16, palette.Ink, true);
        }

        private void LayoutLevelTile(WordListHubLibraryRowView row, float size, int ordinal)
        {
            bool locked = string.IsNullOrEmpty(row.metadata?.text);
            var id = PanelCaption(row.transform, "LevelNumber", sceneBindings.navChallenges.label);
            id.text = locked ? string.Empty : "LEVEL  " + ordinal.ToString("00");
            Place(id, 18, 10, size - 36, 31);
            InkText(id, 19, palette.Secondary, true);
            LayoutCardTitle(row.title, size);
            LayoutCardMetadata(row.metadata, size);
            LayoutCardStars(row.recordStars, size);
            LayoutCardTime(row.bestTime, size);
            if (row.badgeRoot) Place(row.badgeRoot.transform, size - 115, 8, 100, 30);
            if (row.unlockRewardBanner)
            {
                Place(row.unlockRewardBanner, 18, locked ? size * .52f : 8, size - 36, 35);
                InkText(row.unlockRewardBanner, 18, palette.Accent, true,
                    locked ? TextAlignmentOptions.Left : TextAlignmentOptions.Right, true);
                if (!locked)
                {
                    Place(id, 18, 10, 98, 31);
                    Place(row.unlockRewardBanner, 119, 5, size - 137, 35);
                }
            }
            if (!locked) return;
            var shackle = PanelPart<Image>(row.transform, "LockShackle");
            Place(shackle, size - 49, 21, 17, 18);
            shackle.color = palette.Muted;
            var inset = PanelPart<Image>(shackle.transform, "Inside");
            Place(inset, 4, 4, 9, 11);
            inset.color = palette.Locked;
            var body = PanelPart<Image>(shackle.transform, "Body");
            Place(body, -4, 12, 25, 18);
            body.color = palette.Muted;
        }

        private Color FavoriteInk(TMP_Text mark) => mark.text == "♥" ? palette.DangerInk : palette.Secondary;

        private void TintPanelRow(GameObject active, bool selected)
        {
            if (active.TryGetComponent(out Image image)) image.color = palette.Selection;
            var row = active.transform.parent;
            if (selected)
            {
                var marker = PanelPart<Image>(active.transform, "SelectionBar");
                marker.color = ActionOrange;
                Place(marker, 0, 0, 7, ((RectTransform)row).rect.height);
            }
            foreach (var text in row.GetComponentsInChildren<TMP_Text>(true))
            {
                switch (text.name)
                {
                    case "FavoriteMark":
                        text.color = FavoriteInk(text);
                        break;
                    case "PersonalStars":
                        text.color = palette.Reward;
                        break;
                    case "ListMetadata":
                    case "DiscoveryMetadata":
                    case "Byline":
                    case "CommunityLikes":
                    case "LevelNumber":
                        text.color = palette.Secondary;
                        break;
                    case "DiscoveryStatus":
                    case "UnlockRewardBanner":
                        text.color = palette.Accent;
                        break;
                    default:
                        text.color = palette.Ink;
                        break;
                }
            }
        }
    }
}
