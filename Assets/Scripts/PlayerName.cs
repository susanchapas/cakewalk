using UnityEngine;

/// <summary>The name the player gave their dog. Saved with PlayerPrefs, so it stays between scenes and sessions.</summary>
public static class PlayerName
{
    const string Key = "PlayerName";

    public static string Value
    {
        get => PlayerPrefs.GetString(Key, "Pup");
        set
        {
            PlayerPrefs.SetString(Key, value);
            PlayerPrefs.Save();
        }
    }
}
