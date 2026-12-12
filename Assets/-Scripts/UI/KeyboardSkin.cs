using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Keyboard colors selected independently from the interface palette.</summary>
public sealed class KeyboardSkin
{
    private static readonly Dictionary<string, KeyboardSkin> Skins = new(StringComparer.Ordinal)
    {
        [AppearanceSettings.DefaultKeyboardId] = new(),
        ["mint"] = new(0xAFC4BC, 0xEFF5EF, 0x93AA9D, 0x2A463F, 0xE7AA73, 0x3B251B),
        ["linen"] = new(0xCAC0AB, 0xF8F0DC, 0xA99D84, 0x453928, 0xDEA174, 0x38251A),
        ["rose"] = new(0xC8ACB3, 0xFAEFF0, 0xAF959F, 0x513644, 0xE6B276, 0x38271D),
        ["sage"] = new(0xADB59F, 0xEFF1DC, 0x929B7D, 0x3E4732, 0xDEAA7C, 0x392718),
        ["lavender"] = new(0xBBB0CA, 0xF1ECF8, 0xA094B1, 0x43374F, 0xE4AC79, 0x3B281B),
        ["graphite"] = new(0x3B4350, 0x576675, 0x333B46, 0xF3F5F1, 0xE5AD79, 0x2C201C),
    };

    // Original mainGame colors, including the translucent held key and unchanged legend.
    private KeyboardSkin()
    {
        Body = Rgb(0xFFFFFF, 125);
        Key = Color.white;
        Unused = Rgb(0x809898, 95);
        Legend = HeldLegend = new Color(0.1355365f, 0.5404661f, 0.5597484f, 1f);
        Held = new Color(1f, 0.5713f, 0.3553f, 0.3725f);
    }

    private KeyboardSkin(int body, int key, int unused, int legend, int held, int heldLegend)
    {
        Body = Rgb(body, 224);
        Key = Rgb(key);
        Unused = Rgb(unused);
        Legend = Rgb(legend);
        Held = Rgb(held);
        HeldLegend = Rgb(heldLegend);
    }

    public Color Body { get; }
    public Color Key { get; }
    public Color Unused { get; }
    public Color Legend { get; }
    public Color Held { get; }
    public Color HeldLegend { get; }

    public static KeyboardSkin For(string id) =>
        id != null && Skins.TryGetValue(id, out KeyboardSkin skin) ? skin : Skins[AppearanceSettings.DefaultKeyboardId];

    private static Color32 Rgb(int hex, byte alpha = 255) =>
        new((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, alpha);
}
