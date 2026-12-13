using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using static SecondaryPanelStyle;

/// <summary>
/// Popup shown when the user adds a phase containing Chinese characters.
/// Displays a preview row (TargetCell prefabs), a readonly character field,
/// and an editable pinyin field. OK validates and returns ChineseWordEntry or
/// MixedWordEntry depending on content.
/// </summary>
public class ChinesePinyinPopup : MonoBehaviour
{
    [Header("Prefab")]
    [SerializeField] private GameObject targetCellPrefab;
    [SerializeField] private GameObject englishTargetCellPrefab;  // same prefab as ChineseTargetDisplay uses
    [SerializeField] private TMP_FontAsset chineseFontAsset;      // NotoSansSC — for non-ASCII segments (Chinese punctuation)

    [Header("UI References")]
    [SerializeField] private Transform previewContainer;      // HorizontalLayoutGroup row
    [SerializeField] private TMP_InputField charField;        // readonly, shows "你 好"
    [SerializeField] private TMP_InputField pinyinField;      // editable, shows "ni hao"
    [SerializeField] private TextMeshProUGUI errorLabel;      // validation message
    [SerializeField] private Button okBtn;
    [SerializeField] private Button cancelBtn;

    // Segments from the input text: (isChinese, text)
    private List<(bool isChinese, string text)> _segments;
    // Flat list of only the Chinese characters (for validation)
    private List<char> _chineseChars;

    private Action<MixedWordEntry> _onConfirm;
    private Action _onCancel;

    // Spawned preview cells — refreshed each BuildPreview() call
    private readonly List<TargetCell>  _previewChineseCells  = new List<TargetCell>();
    private readonly List<EnglishCell> _previewEnglishCells  = new List<EnglishCell>();

    void Awake()
    {
        StylePopup();
        okBtn.onClick.AddListener(OnOK);
        cancelBtn.onClick.AddListener(OnCancel);
        // Bug 5: do NOT call SetActive(false) here — if the GO starts disabled in the Editor,
        // Awake fires on first activation (triggered by Show()), and SetActive(false) would
        // immediately re-hide the popup before it is ever displayed.

        // Set Chinese font on pinyinField so Chinese punctuation (，。、etc.) renders correctly
        if (chineseFontAsset != null && pinyinField != null && pinyinField.textComponent != null)
            pinyinField.textComponent.font = chineseFontAsset;
    }

    private void StylePopup()
    {
        if (transform is not RectTransform root || root.Find("Card") is not RectTransform card) return;
        Paint(root.Find("Dim")?.GetComponent<Image>(), Dim, true);
        if (card.TryGetComponent(out VerticalLayoutGroup cardLayout)) cardLayout.enabled = false;
        Card(root, card, 990, 704);

        if (card.Find("Title") is RectTransform title)
        {
            Position(title, 44, 34, 812, 61);
            var titleLabel = title.GetComponent<TextMeshProUGUI>();
            if (titleLabel != null) titleLabel.font = BodyFont ?? titleLabel.font;
            Text(titleLabel, 43, Ink, FontStyles.Bold);
            Fit(titleLabel, 25, 43);
        }

        var preview = previewContainer as RectTransform;
        Position(preview, 44, 118, 902, 156);
        Paint(preview?.GetComponent<Image>(), Secondary, false);
        if (preview != null && preview.TryGetComponent(out ContentSizeFitter fitter)) fitter.enabled = false;
        if (preview != null && preview.TryGetComponent(out HorizontalLayoutGroup layout))
        {
            layout.spacing = 10;
            layout.padding = new RectOffset(4, 4, 4, 4);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
        }

        StyleField(card.Find("CharRow"), charField, 296);
        StyleField(card.Find("PinyinRow"), pinyinField, 407);
        if (errorLabel != null)
        {
            Position(errorLabel.rectTransform, 44, 513, 902, 56);
            Text(errorLabel, 23, Error, wrap: true);
            Fit(errorLabel, 14, 23);
        }

        if (okBtn != null && okBtn.transform.parent is RectTransform footer)
        {
            if (footer.TryGetComponent(out HorizontalLayoutGroup controls)) controls.enabled = false;
            Position(footer, 44, 586, 902, 68);
            Position(cancelBtn.transform as RectTransform, 0, 0, 225, 68);
            Position(okBtn.transform as RectTransform, 609, 0, 293, 68);
            Key(cancelBtn, background: Secondary, fontSize: 25);
            Key(okBtn, true, fontSize: 27);
        }

        var close = CreateRect(card, "Close");
        Position(close, 889, 36, 58, 56);
        var closeImage = close.gameObject.AddComponent<Image>();
        Paint(closeImage, Surface, true);
        var closeButton = close.gameObject.AddComponent<Button>();
        closeButton.targetGraphic = closeImage;
        closeButton.navigation = new Navigation { mode = Navigation.Mode.None };
        Label(close, "Close label", "×", 0, 0, 58, 54, 41, Muted, FontStyles.Bold,
            TextAlignmentOptions.Center, BodyFont);
        closeButton.onClick.AddListener(OnCancel);
    }

    private static void StyleField(Transform row, TMP_InputField field, float y)
    {
        if (row is not RectTransform rowRect || field == null) return;
        if (row.TryGetComponent(out HorizontalLayoutGroup controls)) controls.enabled = false;
        Position(rowRect, 44, y, 902, 100);
        var label = row.GetComponentInChildren<TextMeshProUGUI>(true);
        if (label != null && !label.transform.IsChildOf(field.transform))
        {
            Position(label.rectTransform, 0, 0, 902, 32);
            label.font = BodyFont ?? label.font;
            Text(label, 22, Muted, FontStyles.Bold);
        }
        Position(field.transform as RectTransform, 0, 37, 902, 60);
        Input(field, 30);
        var underline = Plate(row, "Input underline", Edge, 0, 96, 902, 3);
        underline.raycastTarget = false;
    }

    private static void StylePreviewCell(GameObject cell, bool chinese)
    {
        var image = cell.GetComponent<Image>() ?? cell.AddComponent<Image>();
        Paint(image, Paper, false);
        var layout = cell.GetComponent<LayoutElement>() ?? cell.AddComponent<LayoutElement>();
        layout.minWidth = 0;
        layout.preferredWidth = 26;
        layout.flexibleWidth = 1;

        if (cell.TryGetComponent(out VerticalLayoutGroup vertical))
        {
            vertical.padding = new RectOffset(5, 5, 10, 12);
            vertical.spacing = 0;
        }

        foreach (var label in cell.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            bool reading = chinese && label.gameObject.name == "PinyinLabel";
            Text(label, reading ? 28 : 57, reading ? Muted : Ink,
                reading ? FontStyles.Normal : FontStyles.Bold, TextAlignmentOptions.Center);
            Fit(label, 11, reading ? 28 : 57);
        }
    }

    /// <summary>
    /// Opens the popup for the given input text.
    /// Auto-detects Chinese/English segments, auto-fills pinyin for known characters.
    /// onConfirm receives a MixedWordEntry ready to save.
    /// </summary>
    public void Show(string inputText, Action<MixedWordEntry> onConfirm, Action onCancel)
    {
        _onConfirm = onConfirm;
        _onCancel  = onCancel;
        // ExpandSegments splits non-Chinese runs at letter/non-letter boundaries,
        // so "，good?" becomes ["，", "good", "?"] — each gets its own preview cell.
        _segments  = ExpandSegments(PinyinLookup.Segment(inputText));
        _chineseChars = new List<char>();

        // Build character display and auto-pinyin
        var charParts   = new List<string>();
        var pinyinParts = new List<string>();

        foreach (var (isChinese, text) in _segments)
        {
            if (isChinese)
            {
                foreach (char c in text)
                {
                    _chineseChars.Add(c);
                    charParts.Add(c.ToString());
                    pinyinParts.Add(PinyinLookup.Get(c)); // "" if unknown
                }
            }
            else
            {
                // All non-Chinese segments go into both char field and pinyin field
                // (punctuation like ， renders via chineseFontAsset set on pinyinField)
                charParts.Add(text);
                pinyinParts.Add(text);
            }
        }

        // Populate fields
        charField.text   = string.Join(" ", charParts);
        pinyinField.text = string.Join(" ", pinyinParts).Trim();

        if (errorLabel != null) errorLabel.text = "";

        // Build preview cells (only Chinese characters get TargetCells)
        BuildPreview();

        gameObject.SetActive(true);
        StartCoroutine(SyncPreviewFontNextFrame());
        pinyinField.Select();
    }

    private void BuildPreview()
    {
        foreach (Transform child in previewContainer)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }

        _previewChineseCells.Clear();
        _previewEnglishCells.Clear();

        // Walk all segments: English segments get an EnglishCell, Chinese chars get a TargetCell.
        // Every non-Chinese segment now has exactly one token in pinyinField (ExpandSegments
        // split them at letter/non-letter boundaries, no spaces within a segment).
        var pinyinTokens = pinyinField.text.Split(new[] {' '}, StringSplitOptions.RemoveEmptyEntries);
        int tokenIdx = 0;

        foreach (var (isChinese, text) in _segments)
        {
            if (!isChinese)
            {
                // Show English / punctuation segment as an EnglishCell in the preview row
                if (englishTargetCellPrefab != null)
                {
                    GameObject go = Instantiate(englishTargetCellPrefab, previewContainer);
                    var cell = go.GetComponent<EnglishCell>();
                    if (cell != null)
                    {
                        cell.SetText(text.Trim());
                        // Apply Chinese font for non-ASCII characters (Chinese punctuation, fullwidth)
                        if (chineseFontAsset != null && HasNonAscii(text) && cell.Label != null)
                            cell.Label.font = chineseFontAsset;
                        StylePreviewCell(go, false);
                        _previewEnglishCells.Add(cell);
                    }
                }
                // Every non-Chinese segment has exactly one token in pinyinField
                int skipCount = text.Trim().Split(new[] {' '}, StringSplitOptions.RemoveEmptyEntries).Length;
                tokenIdx += skipCount;
            }
            else
            {
                // One TargetCell per Chinese character, consuming one pinyin token each
                foreach (char c in text)
                {
                    string pinyin = (tokenIdx < pinyinTokens.Length) ? pinyinTokens[tokenIdx] : "";
                    tokenIdx++;
                    GameObject go = Instantiate(targetCellPrefab, previewContainer);
                    var cell = go.GetComponent<TargetCell>();
                    if (cell != null)
                    {
                        cell.Init(c.ToString(), pinyin, true);
                        StylePreviewCell(go, true);
                        _previewChineseCells.Add(cell);
                    }
                }
            }
        }
    }

    // Called when pinyin field changes — refresh preview and re-sync font size
    public void OnPinyinFieldChanged(string _)
    {
        BuildPreview();
        if (gameObject.activeInHierarchy)
            StartCoroutine(SyncPreviewFontNextFrame());
    }

    /// <summary>
    /// After end-of-frame (TMP auto-size fully resolves), sync English cell font size to the
    /// Chinese TargetCell char size and resize each cell so text fits on one line.
    /// Uses LayoutElement.preferredWidth so HorizontalLayoutGroup respects the width,
    /// then force-rebuilds the layout so cells reflow immediately.
    /// </summary>
    private IEnumerator SyncPreviewFontNextFrame()
    {
        yield return new WaitForEndOfFrame();
        Canvas.ForceUpdateCanvases();
        if (_previewEnglishCells.Count == 0) yield break;

        // Read resolved auto-size from first Chinese cell; fall back if no Chinese cells present
        float size = _previewChineseCells.Count > 0 ? _previewChineseCells[0].CharFontSize : 36f;

        foreach (var ec in _previewEnglishCells)
        {
            if (ec == null || ec.Label == null) continue;
            ec.Label.fontSize = size;
            float w = ec.Label.GetPreferredValues(ec.Label.text, float.MaxValue, 200f).x;
            Fit(ec.Label, 11, size);

            // LayoutElement.preferredWidth is respected by HorizontalLayoutGroup;
            // sizeDelta alone gets overridden when childControlWidth is true.
            var le = ec.GetComponent<LayoutElement>() ?? ec.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = w + 12f;
        }

        // Force the container to reflow so new widths take effect immediately
        LayoutRebuilder.ForceRebuildLayoutImmediate(previewContainer as RectTransform);
    }

    /// <summary>
    /// Splits non-Chinese runs at letter/non-letter boundaries, dropping pure-whitespace chunks.
    /// "，good?" → [(false,"，"), (false,"good"), (false,"?")]
    /// Each expanded segment maps 1:1 to a pinyinField token and a preview EnglishCell.
    /// </summary>
    private static List<(bool isChinese, string text)> ExpandSegments(List<(bool isChinese, string text)> raw)
    {
        var result = new List<(bool, string)>();
        foreach (var (isChinese, text) in raw)
        {
            if (isChinese) { result.Add((true, text)); continue; }
            if (string.IsNullOrEmpty(text)) continue;
            var sb = new System.Text.StringBuilder();
            bool curIsLetter = char.IsLetterOrDigit(text[0]);
            foreach (char c in text)
            {
                bool isLetter = char.IsLetterOrDigit(c);
                if (isLetter != curIsLetter)
                {
                    string chunk = sb.ToString();
                    if (!string.IsNullOrWhiteSpace(chunk)) result.Add((false, chunk));
                    sb.Clear();
                    curIsLetter = isLetter;
                }
                sb.Append(c);
            }
            string last = sb.ToString();
            if (!string.IsNullOrWhiteSpace(last)) result.Add((false, last));
        }
        return result;
    }

    private static bool HasLetterOrDigit(string text)
    {
        foreach (char c in text) if (char.IsLetterOrDigit(c)) return true;
        return false;
    }

    private static bool HasNonAscii(string text)
    {
        foreach (char c in text) if (c > 127) return true;
        return false;
    }

    private void OnOK()
    {
        if (errorLabel != null) errorLabel.text = "";

        // pinyinField now contains both English words and Chinese pinyin (interspersed).
        // Walk _segments to extract only the Chinese pinyin tokens, skipping English ones.
        var allTokens = pinyinField.text.Trim()
            .Split(new[] {' '}, StringSplitOptions.RemoveEmptyEntries);

        int tokenIdx = 0;
        var chinesePinyinWords = new List<string>();

        foreach (var (isChinese, text) in _segments)
        {
            if (!isChinese)
            {
                // Every non-Chinese segment has exactly one token in pinyinField — always skip it
                int skipCount = text.Trim().Split(new[] {' '}, StringSplitOptions.RemoveEmptyEntries).Length;
                tokenIdx += skipCount;
            }
            else
            {
                foreach (char c in text)
                {
                    if (tokenIdx < allTokens.Length)
                        chinesePinyinWords.Add(allTokens[tokenIdx++]);
                }
            }
        }

        if (chinesePinyinWords.Count != _chineseChars.Count)
        {
            if (errorLabel != null)
                errorLabel.text = $"Need {_chineseChars.Count} pinyin word(s), got {chinesePinyinWords.Count}.";
            return;
        }

        // Validate: only a-z allowed in each pinyin syllable
        foreach (var p in chinesePinyinWords)
        {
            foreach (char c in p)
            {
                if (c < 'a' || c > 'z')
                {
                    if (errorLabel != null)
                        errorLabel.text = $"Pinyin must be lowercase a-z only (no tones). Got: {p}";
                    return;
                }
            }
        }

        // Build MixedWordEntry from segments
        var mixedSegments = new List<MixedSegmentData>();
        int pinyinIdx = 0;

        foreach (var (isChinese, text) in _segments)
        {
            if (!isChinese)
            {
                mixedSegments.Add(new MixedSegmentData { type = "english", text = text });
            }
            else
            {
                var entries = new List<ChinesePhaseEntry>();
                foreach (char c in text)
                {
                    entries.Add(new ChinesePhaseEntry
                    {
                        character = c.ToString(),
                        pinyin    = chinesePinyinWords[pinyinIdx++]
                    });
                }
                mixedSegments.Add(new MixedSegmentData { type = "chinese", entries = entries });
            }
        }

        var result = new MixedWordEntry { segments = mixedSegments };
        gameObject.SetActive(false);
        _onConfirm?.Invoke(result);
    }

    private void OnCancel()
    {
        gameObject.SetActive(false);
        _onCancel?.Invoke();
    }
}
