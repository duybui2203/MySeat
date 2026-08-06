using UnityEngine;

public static class GameDataManager_V2
{
    private const string KEY_UNLOCKED_LEVEL_V2 = "UnlockedLevel_V2";
    private const string KEY_JUST_COMPLETED_LEVEL_V2 = "JustCompletedLevel_V2";
    private const string KEY_CURRENT_PLAYING_LEVEL_V2 = "CurrentPlayingLevel_V2";

    public static int UnlockedLevel
    {
        get { return PlayerPrefs.GetInt(KEY_UNLOCKED_LEVEL_V2, 1); }
        set { PlayerPrefs.SetInt(KEY_UNLOCKED_LEVEL_V2, value); PlayerPrefs.Save(); }
    }

    public static int JustCompletedLevel
    {
        get { return PlayerPrefs.GetInt(KEY_JUST_COMPLETED_LEVEL_V2, -1); }
        set { PlayerPrefs.SetInt(KEY_JUST_COMPLETED_LEVEL_V2, value); PlayerPrefs.Save(); }
    }

    public static int CurrentPlayingLevel
    {
        get { return PlayerPrefs.GetInt(KEY_CURRENT_PLAYING_LEVEL_V2, 1); }
        set { PlayerPrefs.SetInt(KEY_CURRENT_PLAYING_LEVEL_V2, value); PlayerPrefs.Save(); }
    }
}
