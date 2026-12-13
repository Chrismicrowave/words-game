#if UNITY_EDITOR || UNITY_WEBGL || FELLOWSHIP_REVIEW
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Words.UiMockups.WordListHub;
using static SecondaryPanelStyle;

// A single, non-interactive title above the puzzle. It never changes input ownership or the timer.
internal sealed class ReviewChallengeTitle : MonoBehaviour
{
    private CanvasGroup group;
    private RectTransform plate;
    private TextMeshProUGUI title;
    private Image paper;
    private float started;

    internal static void Present(UIController ui, string name)
    {
        if (!ui || string.IsNullOrWhiteSpace(name)) return;
        var banner = ui.GetComponentInChildren<ReviewChallengeTitle>(true);
        if (!banner)
        {
            var rect = CreateRect(ui.transform, "Challenge title");
            banner = rect.gameObject.AddComponent<ReviewChallengeTitle>();
            banner.Initialise(rect);
        }
        banner.Show(name);
    }

    private void Initialise(RectTransform root)
    {
        plate = root;
        plate.anchorMin = plate.anchorMax = new Vector2(.5f, .925f);
        group = gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = group.interactable = false;
        paper = gameObject.AddComponent<Image>();
        paper.raycastTarget = false;
        var stripe = Plate(root, "Accent", Accent, 0, 0, 0, 0).rectTransform;
        stripe.anchorMin = Vector2.zero;
        stripe.anchorMax = Vector2.up;
        stripe.sizeDelta = new Vector2(9, 0);
        title = Label(root, "Title", "", 0, 0, 0, 0, 54, Ink,
            FontStyles.Bold, TextAlignmentOptions.Center, BodyFont);
        title.richText = false;
        title.overflowMode = TextOverflowModes.Ellipsis;
    }

    private void Show(string name)
    {
        gameObject.SetActive(true);
        paper.color = InterfacePalette.Current.Paper;
        title.color = InterfacePalette.Current.Ink;
        title.text = name;
        var area = ((RectTransform)plate.parent).rect.size;
        // Use the live canvas dimensions, including when the WebGL host changes size.
        float height = area.y * .076f;
        float fontSize = height * .64f;
        Fit(title, fontSize * .45f, fontSize);
        title.fontSize = fontSize;
        float pad = height * .42f;
        Stretch(title.rectTransform, pad, 0, pad, 0);
        plate.sizeDelta = new Vector2(Mathf.Clamp(title.GetPreferredValues(name).x + 2 * pad,
            area.x * .14f, area.x * .30f), height);
        started = Time.unscaledTime;
        Update();
    }

    private void Update()
    {
        float t = Time.unscaledTime - started;
        if (t >= 1.85f)
        {
            gameObject.SetActive(false);
            return;
        }
        float enter = Mathf.SmoothStep(0, 1, t / .23f);
        float exit = Mathf.SmoothStep(0, 1, (t - 1.52f) / .33f);
        plate.anchoredPosition = Vector2.up * plate.rect.height * (.22f * (1 - enter) + .14f * exit);
        group.alpha = (1 - exit) * (.3f + .7f * enter);
    }
}
#endif
