#if UNITY_EDITOR || UNITY_WEBGL || FELLOWSHIP_REVIEW
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

// Numbers and custom IDs stay stable when the text of an approved list changes.
internal static class FellowshipCatalogue
{
    [Serializable]
    private sealed class ListData
    {
        public string name;
        public List<string> words = new List<string>();
        [NonSerialized] public string id;
        [NonSerialized] public bool custom;
    }

    private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);
    private static List<ListData> entries;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() => entries = null;

    private static List<ListData> Load()
    {
        if (entries != null) return entries;
#if UNITY_WEBGL && !UNITY_EDITOR
        string text = LevelWordListProvider.FellowshipRead(4);
#elif UNITY_EDITOR
        string text = null; // Read the project's source asset on every new Play session.
#else
        string path = Path.Combine(Application.dataPath, "..", "Lists", "Approved.txt");
        string text = File.Exists(path) ? File.ReadAllText(path, Encoding.UTF8) : null;
#endif
        if (text != null)
        {
            try { return entries = Parse(text); }
            catch (FormatException ex) { Debug.LogWarning("Approved.txt: " + ex.Message); }
        }
        return entries = Parse(Resources.Load<TextAsset>("Approved").text);
    }

    private static List<ListData> Parse(string text)
    {
        var result = new List<ListData>();
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        ListData item = null;
        foreach (string raw in text.Split('\n'))
        {
            string line = raw.Trim().TrimStart('\uFEFF');
            if (line.Length == 0) continue;
            if (line.StartsWith("#"))
            {
                var fields = line.Substring(1).Trim().Split(new[] { ' ' }, 3, StringSplitOptions.RemoveEmptyEntries);
                if (fields.Length != 3 || !ids.Add(fields[1])) throw new FormatException(line);
                bool custom = fields[0] == "custom";
                if (custom ? !Guid.TryParseExact(fields[1], "N", out _) :
                    fields[0] != "challenge" || fields[1].Length != 2 || !int.TryParse(fields[1], out int n) || n < 3 || n > 99)
                    throw new FormatException(line);
                item = new ListData { name = fields[2], id = fields[1], custom = custom };
                result.Add(item);
            }
            else
            {
                if (item == null || !WordListInputRules.HasPlayableInput(line) || line.Length > DisplayWidthUtil.MaxEnglishLetters)
                    throw new FormatException(line);
                item.words.Add(line);
            }
        }
        if (result.Count == 0 || result.Exists(x => x.words.Count == 0))
            throw new FormatException("Empty list");
        return result;
    }

    internal static void WriteChallenges(string directory)
    {
        foreach (var item in Load())
            if (!item.custom)
                File.WriteAllText(Path.Combine(directory, "challenge_" + item.id + ".txt"), JsonUtility.ToJson(item), Utf8);
    }

    internal static void SeedCustom(string directory)
    {
        Directory.CreateDirectory(directory);
        const string pinyinId = "314a93737d8f49c88b04531e9fd9b873";
        SeedOnce(directory, pinyinId, () => LevelWordListProvider.FellowshipRead(1)
            ?? Resources.Load<TextAsset>("ReviewLevels/challenge_02").text);
        foreach (var item in Load())
            if (item.custom)
                SeedOnce(directory, item.id, () => JsonUtility.ToJson(item));
    }

    private static void SeedOnce(string directory, string id, Func<string> content)
    {
        // Keep edits, renames and intentional deletions across restarts.
        string marker = Path.Combine(directory, ".seed-" + id);
        if (File.Exists(marker)) return;
        string path = Path.Combine(directory, id + ".txt");
        if (!File.Exists(path))
            File.WriteAllText(path, "// u:" + id + "\n" + content(), Utf8);
        File.WriteAllText(marker, "1", Utf8);
    }
}
#endif