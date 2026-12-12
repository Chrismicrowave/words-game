using System;
using System.Collections.Generic;
using UnityEngine;

public static class AppearanceSettings
{
    // Persist stable ids, never swatch positions. Both settings can evolve independently.
    public const string InterfaceKey = "settings_interfacePalette";
    public const string KeyboardKey = "settings_keyboardSkin";
    public const string DefaultId = "blue";
    public static readonly IReadOnlyList<string> Ids =
        Array.AsReadOnly(new[] { DefaultId, "mint", "linen", "rose", "sage", "lavender", "graphite" });

    public static event Action Changed;
    public static string InterfaceId => Resolve(PlayerPrefs.GetString(InterfaceKey, DefaultId));
    public static string KeyboardId => Resolve(PlayerPrefs.GetString(KeyboardKey, DefaultId));

    public static string Resolve(string id)
    {
        for (int i = 0; i < Ids.Count; i++)
            if (Ids[i] == id)
                return id;
        return DefaultId;
    }

    public static void SelectInterface(string id) => Select(InterfaceKey, id);
    public static void SelectKeyboard(string id) => Select(KeyboardKey, id);

    private static void Select(string key, string id)
    {
        id = Resolve(id);
        if (PlayerPrefs.GetString(key, "") == id) return;
        PlayerPrefs.SetString(key, id);
        PlayerPrefs.Save();
        NotifyChanged();
    }

    public static void NotifyChanged() => Changed?.Invoke();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ClearSubscribers() => Changed = null;
}
