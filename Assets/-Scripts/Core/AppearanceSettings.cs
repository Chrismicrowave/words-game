#if UNITY_EDITOR
using PlayerPrefs = FellowshipEditorPrefs;
#endif
using System;
using System.Collections.Generic;
using UnityEngine;

public static class AppearanceSettings
{
    // Persist stable ids, never swatch positions. Both settings can evolve independently.
    public const string InterfaceKey = "settings_interfacePalette";
    public const string KeyboardKey = "settings_keyboardSkin";
    public const string DefaultId = "blue";
    public const string DefaultKeyboardId = "original";
    public static readonly IReadOnlyList<string> Ids = MakeIds(DefaultId);
    public static readonly IReadOnlyList<string> KeyboardIds = MakeIds(DefaultKeyboardId);

    private static IReadOnlyList<string> MakeIds(string first) =>
        Array.AsReadOnly(new[] { first, "mint", "linen", "rose", "sage", "lavender", "graphite" });

    public static event Action Changed;
    public static string InterfaceId => Resolve(PlayerPrefs.GetString(InterfaceKey, DefaultId));
    public static string KeyboardId => ResolveKeyboard(PlayerPrefs.GetString(KeyboardKey, DefaultKeyboardId));

    public static string Resolve(string id) => Resolve(id, Ids);
    public static string ResolveKeyboard(string id) => Resolve(id, KeyboardIds);

    private static string Resolve(string id, IReadOnlyList<string> ids)
    {
        for (int i = 0; i < ids.Count; i++)
            if (ids[i] == id)
                return id;
        return ids[0];
    }

    public static void SelectInterface(string id) => Select(InterfaceKey, Resolve(id));
    public static void SelectKeyboard(string id) => Select(KeyboardKey, ResolveKeyboard(id));

    private static void Select(string key, string id)
    {
        if (PlayerPrefs.GetString(key, "") == id) return;
        PlayerPrefs.SetString(key, id);
        PlayerPrefs.Save();
        NotifyChanged();
    }

    public static void NotifyChanged() => Changed?.Invoke();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ClearSubscribers() => Changed = null;
}
