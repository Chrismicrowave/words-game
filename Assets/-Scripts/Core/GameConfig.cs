using UnityEngine;

[CreateAssetMenu(fileName = "GameConfig", menuName = "Words/Game Config")]
public class GameConfig : ScriptableObject
{
    [Header("Active Profile")]
    public GameConfigProfile activeProfile;

#if UNITY_EDITOR
    [System.NonSerialized] private GameConfigProfile reviewProfile;
#endif
    // Keep the serialized profile, build tools and inspector untouched during the preview.
    public GameConfigProfile RuntimeProfile
    {
        get
        {
#if UNITY_EDITOR
            if (Application.isPlaying && activeProfile != null)
            {
                if (reviewProfile == null)
                {
                    reviewProfile = Instantiate(activeProfile);
                    reviewProfile.hideFlags = HideFlags.HideAndDontSave;
                    reviewProfile.ApplyReviewDefaults();
                    reviewProfile.resetLocalDataOnFirstRun = false;
                    reviewProfile.resetAllLocalDataOnNextEditorPlay = false;
                    reviewProfile.allowEditorSteamTestTools = false;
                }
                return reviewProfile;
            }
#endif
            return activeProfile;
        }
    }
}
