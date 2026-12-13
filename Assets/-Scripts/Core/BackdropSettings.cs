#if UNITY_EDITOR
using PlayerPrefs = FellowshipEditorPrefs;
#endif
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public enum BackdropMotion { Classic, Left, Right, Counter, Still, Off }

public static class BackdropSettings
{
    public const string MotionKey = "settings_backdropMotion";
    public const string ColorKey = "settings_backdropColor";
    public const string LargeKey = "settings_backdropLarge";
    public const string SmallKey = "settings_backdropSmall";
    public const string DefaultText = "No Food and Drinks in the lab!";
    public const int MaxLength = 48;

    public static readonly IReadOnlyList<BackdropMotion> Modes =
        Array.AsReadOnly((BackdropMotion[])Enum.GetValues(typeof(BackdropMotion)));
    public static string ColorId => AppearanceSettings.Resolve(PlayerPrefs.GetString(ColorKey, AppearanceSettings.DefaultId));
    public static string Large => Clean(PlayerPrefs.GetString(LargeKey, DefaultText));
    public static string Small => Clean(PlayerPrefs.GetString(SmallKey, DefaultText));
    public static BackdropMotion Motion => DecodeMotion(PlayerPrefs.GetString(MotionKey));

    public static BackdropMotion DecodeMotion(string value)
    {
        foreach (var mode in Modes)
            if (mode.ToString() == value) return mode;
        return BackdropMotion.Classic;
    }

    public static void SetMode(BackdropMotion mode) => Save(MotionKey, mode.ToString());
    public static void SetColor(string id) => Save(ColorKey, AppearanceSettings.Resolve(id));
    public static void SetText(bool large, string text) => Save(large ? LargeKey : SmallKey, Clean(text));

    private static void Save(string key, string value)
    {
        if (PlayerPrefs.HasKey(key) && PlayerPrefs.GetString(key) == value) return;
        PlayerPrefs.SetString(key, value);
        PlayerPrefs.Save();
        AppearanceSettings.NotifyChanged();
    }

    public static string Clean(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        var result = new StringBuilder(MaxLength);
        for (int i = 0; i < value.Length && result.Length < MaxLength; i++)
        {
            char c = value[i];
            if (char.IsSurrogatePair(value, i))
            {
                if (result.Length + 2 > MaxLength) break;
                result.Append(c).Append(value[++i]);
            }
            else if (!char.IsSurrogate(c))
                result.Append(char.IsControl(c) || c == '\u2028' || c == '\u2029' ? ' ' : c);
        }
        return result.ToString().Trim();
    }

    // Original TextA and TextB clips run at 0.1 speed. Both have zero slopes at their keys.
    public static float Offset(BackdropMotion motion, bool large, double seconds, float repeatWidth)
    {
        if (motion == BackdropMotion.Classic)
        {
            double duration = large ? 40.0 : 40.8333333333333;
            double t = seconds % duration;
            float fraction = (float)(t <= 20 ? t / 20 : (duration - t) / (duration - 20));
            float delta = Mathf.SmoothStep(0f, 1920f, fraction);
            return large ? -delta : delta - 1920f;
        }
        if (motion == BackdropMotion.Still || motion == BackdropMotion.Off || repeatWidth <= 0f) return 0f;
        bool right = motion == BackdropMotion.Right || (motion == BackdropMotion.Counter && !large);
        float distance = (float)((seconds * 80.0) % repeatWidth);
        return right ? distance - repeatWidth : -distance;
    }
}
