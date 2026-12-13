using System.Collections.Generic;
using UnityEngine.Localization.Settings;

/// <summary>
/// Synchronous localization helper. Safe to call after LocalizationSettings.InitializationOperation completes.
/// String tables used here must have Preload enabled in Localization Settings.
/// </summary>
public static class LocalizationService
{
#if UNITY_WEBGL && !UNITY_EDITOR
    // The web review is in English. Input prompts must also work before the
    // asynchronous addressable tables finish loading on a cold connection.
    public static string Get(string table, string key)
    {
        switch (key)
        {
            case "Gameplay.VerbHold": return "Hold";
            case "Gameplay.VerbRelease": return "Release";
            case "Gameplay.VerbHoldLower": return "hold";
            case "Gameplay.VerbReleaseLower": return "release";
            case "Gameplay.PhaseComplete": return "Well done! Press Enter for the next word.";
            case "Gameplay.AllPhasesComplete": return "Challenge complete!";
            case "Gameplay.FailureSuffix": return "  Press Backspace to retry.";
        }
        var op = LocalizationSettings.StringDatabase.GetLocalizedStringAsync(table, key);
        return op.IsDone ? op.Result ?? key : key;
    }
    public static string GetSmart(string table, string key, Dictionary<string, object> args)
    {
        if (key == "Gameplay.ExpectedTo")
            return $"Expected you to {args["action"]} '{args["key"]}'.";
        return $"{args["action"]} '{args["key"]}'";
    }
#else
    public static string Get(string table, string key)
    {
        var op = LocalizationSettings.StringDatabase.GetLocalizedStringAsync(table, key);
        op.WaitForCompletion();
        return op.Result ?? key;
    }

    public static string GetSmart(string table, string key, Dictionary<string, object> args)
    {
        var op = LocalizationSettings.StringDatabase.GetLocalizedStringAsync(
            table, key, arguments: new object[] { args });
        op.WaitForCompletion();
        return op.Result ?? key;
    }
#endif
}
