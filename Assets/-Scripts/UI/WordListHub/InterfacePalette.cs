using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Words.UiMockups.WordListHub
{
    // Named roles keep the scene, recycled cards and the Settings preview in sync.
    public sealed class InterfacePalette
    {
        public Color Shell, Pane, Detail, Tile, Selection, Tab, Control, Group, Track, Paper, Primary;
        public Color Danger, Ink, Secondary, Accent, TabInk, Reward, DangerInk, Muted, Handle, Shade;

        private static Color Rgb(uint rgb) =>
            new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        private static Color Scrim(uint rgba) =>
            new Color32((byte)(rgba >> 24), (byte)(rgba >> 16), (byte)(rgba >> 8), (byte)rgba);

        private static readonly Dictionary<string, InterfacePalette> Schemes = new()
        {
            // Keep the original saved ID for the neutral default panel theme.
            ["blue"] = new InterfacePalette
            {
                Shell = Rgb(0xEEEFF0), Pane = Rgb(0xD6D7D9), Detail = Rgb(0xF2F2F2),
                Tile = Rgb(0xFBFBFB), Selection = Rgb(0xD6D7D9), Tab = Rgb(0xDBDCDE),
                Control = Rgb(0xE3E4E5), Group = Rgb(0xE6E7E8), Track = Rgb(0xC9CACC),
                Paper = Rgb(0xFFFFFF), Primary = Rgb(0xF8C29D), Danger = Rgb(0xE6D1D6),
                Ink = Rgb(0x2B2B2C), Secondary = Rgb(0x505153), Accent = Rgb(0x444547),
                TabInk = Rgb(0x28292B), Reward = Rgb(0x73502F), DangerInk = Rgb(0x75384B),
                Muted = Rgb(0x666769), Handle = Rgb(0x828385), Shade = Scrim(0x28282970),
            },
            ["mint"] = new InterfacePalette
            {
                Shell = Rgb(0xDFE4E4), Pane = Rgb(0xC7CFD1), Detail = Rgb(0xE5E9E8),
                Tile = Rgb(0xF4F6F4), Selection = Rgb(0xB9D9D7), Tab = Rgb(0xA6CECD),
                Control = Rgb(0xDCE3E3), Group = Rgb(0xDAE2E3), Track = Rgb(0xB8C6C8),
                Paper = Rgb(0xF7F9F8), Primary = Rgb(0xE6BAB0), Danger = Rgb(0xDCCAC9),
                Ink = Rgb(0x293C42), Secondary = Rgb(0x43565D), Accent = Rgb(0x2D5B5F),
                TabInk = Rgb(0x1D393F), Reward = Rgb(0x705129), DangerInk = Rgb(0x763C3C),
                Muted = Rgb(0x67777C), Handle = Rgb(0x789798), Shade = Scrim(0x35444E73),
            },
            ["linen"] = new InterfacePalette
            {
                Shell = Rgb(0xE6E3DC), Pane = Rgb(0xCBCBC5), Detail = Rgb(0xECEAE4),
                Tile = Rgb(0xFAF9F4), Selection = Rgb(0xD0D2C4), Tab = Rgb(0x505753),
                Control = Rgb(0xE6E2D9), Group = Rgb(0xDEDDD5), Track = Rgb(0xBEC0B9),
                Paper = Rgb(0xFBF9F2), Primary = Rgb(0xC2CFBE), Danger = Rgb(0xE0CFC7),
                Ink = Rgb(0x302F2B), Secondary = Rgb(0x50524D), Accent = Rgb(0x424F45),
                TabInk = Rgb(0xFFFEF8), Reward = Rgb(0x745829), DangerInk = Rgb(0x793F37),
                Muted = Rgb(0x70706B), Handle = Rgb(0x7F8479), Shade = Scrim(0x403F3E75),
            },
            ["rose"] = new InterfacePalette
            {
                Shell = Rgb(0xEDE4E4), Pane = Rgb(0xD9C9C8), Detail = Rgb(0xF0E8E7),
                Tile = Rgb(0xFBF7F5), Selection = Rgb(0xE9C6C7), Tab = Rgb(0xDCAFB4),
                Control = Rgb(0xE6DAD9), Group = Rgb(0xE7DADB), Track = Rgb(0xCEBBBB),
                Paper = Rgb(0xFFFBFA), Primary = Rgb(0xBBD4D0), Danger = Rgb(0xE8BFC0),
                Ink = Rgb(0x402D34), Secondary = Rgb(0x634752), Accent = Rgb(0x77404E),
                TabInk = Rgb(0x46232B), Reward = Rgb(0x72502C), DangerInk = Rgb(0x6E202B),
                Muted = Rgb(0x806B71), Handle = Rgb(0xAE858E), Shade = Scrim(0x50394075),
            },
            ["sage"] = new InterfacePalette
            {
                Shell = Rgb(0xE3E9E1), Pane = Rgb(0xC7D0C5), Detail = Rgb(0xE8ECE5),
                Tile = Rgb(0xF7F9F4), Selection = Rgb(0xC4DABF), Tab = Rgb(0xACCBA9),
                Control = Rgb(0xDBE4D8), Group = Rgb(0xDAE2D6), Track = Rgb(0xB7C4B5),
                Paper = Rgb(0xFBFCF9), Primary = Rgb(0xE4C9A8), Danger = Rgb(0xE6CECA),
                Ink = Rgb(0x2B3B31), Secondary = Rgb(0x47594B), Accent = Rgb(0x395E45),
                TabInk = Rgb(0x213C2C), Reward = Rgb(0x704C25), DangerInk = Rgb(0x793E39),
                Muted = Rgb(0x65766A), Handle = Rgb(0x799984), Shade = Scrim(0x34473975),
            },
            ["lavender"] = new InterfacePalette
            {
                Shell = Rgb(0xE9E4EF), Pane = Rgb(0xD1C9DB), Detail = Rgb(0xEEE9F4),
                Tile = Rgb(0xFAF8FC), Selection = Rgb(0xD9C9EA), Tab = Rgb(0xC4B1D9),
                Control = Rgb(0xE1DBEB), Group = Rgb(0xE3DDEC), Track = Rgb(0xC4BAD1),
                Paper = Rgb(0xFFFBFF), Primary = Rgb(0xBEDBD7), Danger = Rgb(0xE6CDD5),
                Ink = Rgb(0x382E46), Secondary = Rgb(0x524661), Accent = Rgb(0x594573),
                TabInk = Rgb(0x32223F), Reward = Rgb(0x795023), DangerInk = Rgb(0x77364C),
                Muted = Rgb(0x756880), Handle = Rgb(0x9786AC), Shade = Scrim(0x40375075),
            },
            ["graphite"] = new InterfacePalette
            {
                Shell = Rgb(0x43494F), Pane = Rgb(0x30363C), Detail = Rgb(0x494F56),
                Tile = Rgb(0x555D63), Selection = Rgb(0x436E79), Tab = Rgb(0x9FC6CE),
                Control = Rgb(0x5C656D), Group = Rgb(0x47545B), Track = Rgb(0x30383F),
                Paper = Rgb(0x343A40), Primary = Rgb(0x864E3F), Danger = Rgb(0x76434D),
                Ink = Rgb(0xF9FAFC), Secondary = Rgb(0xE4E9ED), Accent = Rgb(0xD2F5F4),
                TabInk = Rgb(0x203538), Reward = Rgb(0xFFE09C), DangerInk = Rgb(0xFFE4E4),
                Muted = Rgb(0xC3CCD1), Handle = Rgb(0x9DB9BE), Shade = Scrim(0x232A32A8),
            },
        };

        public static InterfacePalette For(string id) =>
            id != null && Schemes.TryGetValue(id, out var palette) ? palette : Schemes[AppearanceSettings.DefaultId];

        public static InterfacePalette Current => For(AppearanceSettings.InterfaceId);
        public Color Locked => Color.Lerp(Pane, Tile, 0.32f);
        public Color Hover => Color.Lerp(Tile, Selection, 0.55f);

        public ColorBlock ButtonColors(ColorBlock colors, Color face)
        {
            colors.colorMultiplier = 1f;
            colors.normalColor = face;
            colors.highlightedColor = Color.Lerp(face, Ink, 0.12f);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = Color.Lerp(face, Ink, 0.22f);
            colors.disabledColor = Color.Lerp(face, Pane, 0.7f);
            return colors;
        }
    }

    // Authored targets only. Dynamic rows inherit their template or use the same roles on bind.
    [Serializable]
    public sealed class PaletteTargets
    {
        public Graphic[] Shell;
        public Graphic[] Pane;
        public Graphic[] Detail;
        public Graphic[] Tile;
        public Graphic[] Selection;
        public Graphic[] Tab;
        public Graphic[] Control;
        public Graphic[] Group;
        public Graphic[] Track;
        public Graphic[] Paper;
        public Graphic[] Primary;
        public Graphic[] Danger;
        public Graphic[] Ink;
        public Graphic[] Secondary;
        public Graphic[] Accent;
        public Graphic[] TabInk;
        public Graphic[] Reward;
        public Graphic[] DangerInk;
        public Graphic[] Muted;
        public Graphic[] Handle;
        public Graphic[] Shade;

        public void Apply(InterfacePalette palette)
        {
            Tint(Shell, palette.Shell, palette);
            Tint(Pane, palette.Pane, palette);
            Tint(Detail, palette.Detail, palette);
            Tint(Tile, palette.Tile, palette);
            Tint(Selection, palette.Selection, palette);
            Tint(Tab, palette.Tab, palette);
            Tint(Control, palette.Control, palette);
            Tint(Group, palette.Group, palette);
            Tint(Track, palette.Track, palette);
            Tint(Paper, palette.Paper, palette);
            Tint(Primary, palette.Primary, palette);
            Tint(Danger, palette.Danger, palette);
            Tint(Ink, palette.Ink, palette);
            Tint(Secondary, palette.Secondary, palette);
            Tint(Accent, palette.Accent, palette);
            Tint(TabInk, palette.TabInk, palette);
            Tint(Reward, palette.Reward, palette);
            Tint(DangerInk, palette.DangerInk, palette);
            Tint(Muted, palette.Muted, palette);
            Tint(Handle, palette.Handle, palette);
            Tint(Shade, palette.Shade, palette);
        }

        private static void Tint(Graphic[] targets, Color color, InterfacePalette palette)
        {
            if (targets == null) return;
            foreach (Graphic target in targets)
            {
                if (!target) continue;
                if (target is Image && target.TryGetComponent(out Selectable control)
                    && control.targetGraphic == target && control.transition == Selectable.Transition.ColorTint)
                {
                    target.color = Color.white;
                    control.colors = palette.ButtonColors(control.colors, color);
                }
                else target.color = color;
            }
        }
    }
}
