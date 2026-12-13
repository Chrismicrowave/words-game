using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Localization.Settings;
using static SecondaryPanelStyle;

public class DailyPickerPanelController : MonoBehaviour
{
    [SerializeField] private Transform listContent;       // date buttons
    [SerializeField] private Transform wordContent;       // word preview buttons
    [SerializeField] private GameObject listItemPrefab;
    [SerializeField] private TMP_InputField searchField;
    [SerializeField] private Button loadBtn;
    [SerializeField] private Color dateSelectedColor   = new Color(1f, 0.5f, 0f, 1f);
    [SerializeField] private Color dateUnselectedColor = Color.white;
    [SerializeField] private TMP_FontAsset chineseFontAsset; // NotoSansSC — for Chinese/Mixed word labels

    public System.Action<DailyWordListProvider> OnListSelected;

    private List<DailyWordListProvider> allProviders = new List<DailyWordListProvider>();
    private DailyWordListProvider selectedProvider;
    private Image selectedDateImage;
    private GameObject emptyState;
    private TextMeshProUGUI emptyTitle;
    private TextMeshProUGUI emptyExplanation;
    private TextMeshProUGUI cancelLabel;
    private GameObject[] listColumns;

    private void Awake()
    {
        if (transform is not RectTransform root || root.Find("Card") is not RectTransform card) return;
        Paint(root.GetComponent<Image>(), Dim, true);
        Card(root, card, 1052, 667);
        PositionText(card.Find("Title"), 44, 30, 861, 64, 42, FontStyles.Bold);
        PositionText(card.Find("LabelDates"), 54, 207, 440, 36, 24, FontStyles.Bold);
        PositionText(card.Find("LabelWords"), 560, 207, 440, 36, 24, FontStyles.Bold);

        if (searchField != null)
        {
            Position(searchField.transform as RectTransform, 53, 130, 946, 62);
            Input(searchField, 27);
            Plate(card, "Search underline", Edge, 53, 190, 946, 3);
        }
        if (loadBtn != null)
        {
            Position(loadBtn.transform as RectTransform, 720, 528, 279, 70);
            Key(loadBtn, true, fontSize: 27);
        }

        var close = card.Find("CloseBtn")?.GetComponent<Button>();
        if (close != null)
        {
            Position(close.transform as RectTransform, 940, 31, 60, 60);
            Key(close, background: Surface, fontSize: 35);
        }

        var cancel = CreateRect(card, "Cancel");
        Position(cancel, 53, 528, 223, 70);
        cancel.gameObject.AddComponent<Image>();
        var cancelButton = cancel.gameObject.AddComponent<Button>();
        cancelLabel = Label(cancel, "Cancel label", "", 0, 0, 223, 70, 25, Ink, font: chineseFontAsset);
        Key(cancelButton);
        cancelButton.onClick.AddListener(Close);

        var dateScroll = card.Find("DateScrollView");
        var wordScroll = card.Find("WordScrollView");
        StyleScroll(dateScroll, 53);
        StyleScroll(wordScroll, 536);
        listColumns = new[] { card.Find("LabelDates")?.gameObject, card.Find("LabelWords")?.gameObject,
            dateScroll?.gameObject, wordScroll?.gameObject };

        emptyState = Plate(card, "Empty daily lists", Paper, 53, 227, 946, 232).gameObject;
        emptyTitle = Label(emptyState.transform, "Empty heading", "", 20, 42, 906, 64, 38, Ink,
            FontStyles.Bold, TextAlignmentOptions.Center, chineseFontAsset);
        emptyExplanation = Label(emptyState.transform, "Empty message", "", 20, 113, 906, 59, 27, Muted,
            FontStyles.Normal, TextAlignmentOptions.Center, chineseFontAsset);
        emptyState.SetActive(false);
        dateSelectedColor = Accent;
        dateUnselectedColor = Secondary;
    }

    private static void PositionText(Transform element, float x, float y, float width, float height,
        float size, FontStyles style)
    {
        if (element is not RectTransform rect) return;
        Position(rect, x, y, width, height);
        var label = rect.GetComponent<TextMeshProUGUI>();
        if (label != null) label.font = BodyFont ?? label.font;
        Text(label, size, Ink, style);
        Fit(label, 14, size);
    }

    private static void StyleScroll(Transform scroll, float x)
    {
        if (scroll is not RectTransform rect) return;
        Position(rect, x, 244, 463, 243);
        Paint(rect.GetComponent<Image>(), Paper, true);
        if (!rect.TryGetComponent(out ScrollRect scrollRect)) return;
        if (scrollRect.viewport != null)
            Paint(scrollRect.viewport.GetComponent<Image>(), Paper, true);
        var layout = scrollRect.content?.GetComponent<VerticalLayoutGroup>();
        if (layout != null)
        {
            layout.padding = new RectOffset(9, 9, 8, 8);
            layout.spacing = 5;
        }
    }

    private void RefreshEmptyState(int count)
    {
        if (emptyState == null) return;
        bool showEmpty = count == 0 && selectedProvider == null;
        emptyState.SetActive(showEmpty);
        foreach (var column in listColumns)
            if (column != null) column.SetActive(!showEmpty);

        if (!showEmpty) return;
        bool chinese = LocalizationSettings.SelectedLocale?.Identifier.Code.StartsWith("zh") == true;
        emptyTitle.text = chinese
            ? (allProviders.Count == 0 ? "没有每日词表" : "没有匹配的词表")
            : (allProviders.Count == 0 ? "No lists available" : "No matching lists");
        emptyExplanation.text = chinese
            ? (allProviders.Count == 0 ? "此设备上没有每日词表。" : "试试其他搜索词。")
            : (allProviders.Count == 0 ? "There are no daily lists on this device." : "Try another search term.");
    }

    private static void StyleItem(GameObject item, bool selectable)
    {
        if (item.TryGetComponent(out LayoutElement layout))
            layout.preferredHeight = 46;
        Paint(item.GetComponent<Image>(), selectable ? Secondary : Paper, selectable);
        var label = item.GetComponentInChildren<TextMeshProUGUI>();
        if (label != null) label.font = BodyFont ?? label.font;
        Text(label, 26, Ink, selectable ? FontStyles.Bold : FontStyles.Normal);
        Fit(label, 13, 26);
        if (label != null) label.margin = new Vector4(12, 0, 12, 0);
        if (item.TryGetComponent(out Button button) && selectable)
        {
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.selectedColor = Color.white;
            colors.highlightedColor = new Color32(234, 241, 248, 255);
            colors.pressedColor = new Color32(210, 223, 236, 255);
            colors.colorMultiplier = 1f;
            button.colors = colors;
        }
    }

    void OnEnable()
    {
        if (Services.Get<InputHandler>() != null) Services.Get<InputHandler>().SetGameplayBlocked(this, true);
        selectedProvider = null;
        selectedDateImage = null;
        if (loadBtn != null) loadBtn.interactable = false;
        if (cancelLabel != null)
            cancelLabel.text = LocalizationService.Get("UI", "UI.PinyinPopup.CancelBtn");

        LoadAllLists();
        if (searchField != null)
        {
            searchField.text = "";
            searchField.onValueChanged.RemoveAllListeners();
            searchField.onValueChanged.AddListener(OnSearchChanged);
        }
        RefreshDateList(allProviders);
        ClearWordPreview();
    }

    void OnDisable()
    {
        if (Services.Get<InputHandler>() != null)
            Services.Get<InputHandler>().SetGameplayBlocked(this, false);
    }

    private void LoadAllLists()
    {
        allProviders.Clear();
        string dir = Path.Combine(Application.streamingAssetsPath, "DailyLists");
        if (!Directory.Exists(dir)) return;

        foreach (var file in Directory.GetFiles(dir, "*.json").OrderByDescending(f => f))
            allProviders.Add(new DailyWordListProvider(file));
    }

    private void OnSearchChanged(string query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            RefreshDateList(allProviders);
            return;
        }

        string lower = query.ToLower().Trim();
        var filtered = allProviders
            .Where(p => p.GetWords().Any(w => w.ToLower().Contains(lower)))
            .ToList();
        RefreshDateList(filtered);
    }

    private void RefreshDateList(List<DailyWordListProvider> providers)
    {
        foreach (Transform child in listContent)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }

        foreach (var provider in providers)
        {
            var item = Instantiate(listItemPrefab, listContent);
            StyleItem(item, true);
            var label = item.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null) label.text = provider.DisplayName;

            var btn = item.GetComponent<Button>();
            var img = item.GetComponent<Image>();
            var captured = provider;
            if (btn != null)
                btn.onClick.AddListener(() => OnDateClicked(captured, img));
            if (provider == selectedProvider)
            {
                selectedDateImage = img;
                if (img != null) img.color = dateSelectedColor;
            }
        }
        RefreshEmptyState(providers.Count);
    }

    private void OnDateClicked(DailyWordListProvider provider, Image btnImage)
    {
        // Deselect previous
        if (selectedDateImage != null) selectedDateImage.color = dateUnselectedColor;

        selectedProvider = provider;
        selectedDateImage = btnImage;
        if (selectedDateImage != null) selectedDateImage.color = dateSelectedColor;
        if (loadBtn != null) loadBtn.interactable = true;

        // Populate word preview
        ClearWordPreview();
        bool needsChineseFont = chineseFontAsset != null &&
            (provider.LanguageMode == LanguageMode.Chinese || provider.LanguageMode == LanguageMode.Mixed);
        foreach (var word in provider.GetWords())
        {
            var item = Instantiate(listItemPrefab, wordContent);
            StyleItem(item, false);
            var label = item.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null)
            {
                label.text = word;
                if (needsChineseFont) label.font = chineseFontAsset;
            }

            // Word items are display-only — remove button interaction
            var btn = item.GetComponent<Button>();
            if (btn != null) btn.interactable = false;
        }
    }

    private void ClearWordPreview()
    {
        if (wordContent == null) return;
        foreach (Transform child in wordContent)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
    }

    public void OnLoadClicked()
    {
        if (selectedProvider == null) return;
        OnListSelected?.Invoke(selectedProvider);
        gameObject.SetActive(false);
    }

    public void Close()
    {
        gameObject.SetActive(false);
    }
}
