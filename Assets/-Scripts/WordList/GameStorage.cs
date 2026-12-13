using System.IO;
using UnityEngine;

/// <summary>Keep review Play sessions separate from desktop saves and other project copies.</summary>
public static class GameStorage
{
    public static string Root
    {
        get
        {
#if UNITY_EDITOR
            if (Application.isPlaying)
                return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Library", "FellowshipReview"));
#endif
            return Application.persistentDataPath;
        }
    }
}