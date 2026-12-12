using System.Text;
using TMPro;
using UnityEngine;

/// <summary>Keep the authored type, spacing, 30 degree tilt and independent row timings.</summary>
public sealed class BackdropController : MonoBehaviour
{
    [SerializeField] private Camera targetCamera;
    [SerializeField] private RectTransform largeRows;
    [SerializeField] private RectTransform smallRows;

    private Band large;
    private Band small;
    private BackdropMotion motion;
    private double elapsed;

    private void Awake()
    {
        large = new Band(largeRows, true);
        small = new Band(smallRows, false);
    }

    private void OnEnable()
    {
        AppearanceSettings.Changed += Refresh;
        Refresh();
    }

    private void OnDisable() => AppearanceSettings.Changed -= Refresh;

    private void Refresh()
    {
        var next = BackdropSettings.Motion;
        if (motion != next) elapsed = 0;
        motion = next;
        var color = BackgroundColor(BackdropSettings.ColorId);
        color.a = targetCamera.backgroundColor.a;
        targetCamera.backgroundColor = color;
        large.SetText(BackdropSettings.Large, motion);
        small.SetText(BackdropSettings.Small, motion);
        ApplyPosition();
    }

    public static Color BackgroundColor(string id) => id switch
    {
        "mint" => new Color32(115, 153, 155, 255),
        "linen" => new Color32(164, 150, 130, 255),
        "rose" => new Color32(163, 128, 146, 255),
        "sage" => new Color32(123, 146, 122, 255),
        "lavender" => new Color32(137, 129, 166, 255),
        "graphite" => new Color32(61, 70, 84, 255),
        _ => new Color(0.491456f, 0.56414896f, 0.6226415f, 1f)
    };

    private void Update()
    {
        if (motion == BackdropMotion.Still || motion == BackdropMotion.Off) return;
        elapsed += Time.deltaTime;
        ApplyPosition();
    }

    private void ApplyPosition()
    {
        large.Position(motion, elapsed);
        small.Position(motion, elapsed);
    }

    // Only move two group transforms per frame. Rebuild a line only when its phrase changes.
    private sealed class Band
    {
        private readonly RectTransform root;
        private readonly Vector2 origin;
        private readonly TMP_Text[] lines;
        private readonly bool large;
        private string phrase;
        private float advance;

        public Band(RectTransform root, bool large)
        {
            this.root = root;
            this.large = large;
            origin = root.anchoredPosition;
            lines = root.GetComponentsInChildren<TMP_Text>(true);
            foreach (var line in lines)
            {
                if (line.TryGetComponent(out Animator legacy)) legacy.enabled = false;
                var pos = line.rectTransform.anchoredPosition;
                line.rectTransform.anchoredPosition = new Vector2(0, pos.y);
                line.richText = false;
                line.parseCtrlCharacters = false;
                line.raycastTarget = false;
            }
        }

        public void SetText(string value, BackdropMotion mode)
        {
            bool visible = value.Length > 0 && mode != BackdropMotion.Off;
            root.gameObject.SetActive(visible);
            if (!visible || phrase == value || lines.Length == 0) return;
            phrase = value;
            string row = Repeat(lines[0], value, 7200f, out advance);
            foreach (var line in lines) line.text = row;
        }

        public void Position(BackdropMotion mode, double time)
        {
            if (!root.gameObject.activeSelf) return;
            float x = BackdropSettings.Offset(mode, large, time, advance);
            root.anchoredPosition = origin + Vector2.right * x;
        }
    }

    // Measure the advance including the gap and side bearings, so wrapping lands on the same glyph.
    public static string Repeat(TMP_Text sample, string phrase, float span, out float advance)
    {
        advance = 0;
        if (string.IsNullOrWhiteSpace(phrase)) return string.Empty;
        string unit = phrase + " ";
        float Width(string value) => sample.GetPreferredValues(value, Mathf.Infinity, Mathf.Infinity).x;
        advance = Mathf.Max(1f, Width(unit + phrase) - Width(phrase));
        int count = Mathf.Clamp(Mathf.CeilToInt(span / advance) + 2, 2, 8192 / unit.Length);
        var text = new StringBuilder(unit.Length * count);
        for (int i = 0; i < count; i++) text.Append(unit);
        return text.ToString();
    }
}
