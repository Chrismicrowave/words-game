using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// <summary>Shares the key mapping used by authored-content validation and gameplay.</summary>
public static class WordListInputRules
{
    /// <summary>
    /// Maps one letter/digit target character exactly as WordEngine does. Characters that
    /// are punctuation, whitespace, or have no corresponding KeyCode are not playable steps.
    /// </summary>
    public static bool TryGetInputKey(char character, out string normalizedLetter, out KeyCode key)
    {
        normalizedLetter = character.ToString().ToUpper();
        key = KeyCode.None;
        if (!char.IsLetterOrDigit(character))
            return false;

        key = ParseKeyCode(normalizedLetter);
        return key != KeyCode.None;
    }

    /// <summary>Maps the normalized target letter using WordEngine's existing rules.</summary>
    public static KeyCode ParseKeyCode(string letter)
    {
        if (letter != null && letter.Length == 1 && char.IsDigit(letter[0]))
            return KeyCode.Alpha0 + (letter[0] - '0');

        return Enum.TryParse(letter, out KeyCode key) ? key : KeyCode.None;
    }

    /// <summary>Returns whether a target contains any key that the player can enter.</summary>
    public static bool HasPlayableInput(string target)
    {
        if (string.IsNullOrEmpty(target))
            return false;

        foreach (char character in target)
            if (TryGetInputKey(character, out _, out _))
                return true;
        return false;
    }

    /// <summary>Builds the exact text target supplied to WordEngine for a displayed entry.</summary>
    public static string BuildTypeTarget(string display, LanguageMode mode,
        ChineseWordEntry chineseWord = null, MixedWordEntry mixedWord = null)
    {
        var target = new StringBuilder();
        if (mode == LanguageMode.Chinese && chineseWord?.entries != null)
        {
            foreach (ChinesePhaseEntry entry in chineseWord.entries)
                if (entry != null) target.Append(entry.pinyin);
            return target.ToString();
        }

        if (mode == LanguageMode.Mixed && mixedWord?.segments != null)
        {
            foreach (MixedSegmentData segment in mixedWord.segments)
            {
                if (segment == null) continue;
                if (segment.type == "english")
                    target.Append(segment.text);
                else if (segment.type == "chinese" && segment.entries != null)
                    foreach (ChinesePhaseEntry entry in segment.entries)
                        if (entry != null) target.Append(entry.pinyin);
            }
            return target.ToString();
        }

        return display ?? string.Empty;
    }

    public static bool TryValidatePlayableRow(string display, string typeTarget,
        LanguageMode mode, int rowNumber, out string error)
    {
        if (DisplayWidthUtil.IsOverLimit(display, mode))
        {
            string limit = mode == LanguageMode.English
                ? DisplayWidthUtil.MaxEnglishLetters + " characters"
                : DisplayWidthUtil.MaxDisplayUnits + " display units";
            error = "Word " + rowNumber + " exceeds the " + limit + " limit.";
            return false;
        }

        if (!HasPlayableInput(typeTarget))
        {
            error = "Word " + rowNumber + " has no letter or digit that can be entered as a game key.";
            return false;
        }

        error = null;
        return true;
    }

    public static bool TryValidatePlainWords(IEnumerable<string> words, LanguageMode mode, out string error)
    {
        if (words == null)
        {
            error = "Add at least one playable word.";
            return false;
        }

        int row = 0;
        foreach (string word in words)
        {
            row++;
            if (!TryValidatePlayableRow(word, word, mode, row, out error))
                return false;
        }

        if (row == 0)
        {
            error = "Add at least one playable word.";
            return false;
        }

        error = null;
        return true;
    }
}
