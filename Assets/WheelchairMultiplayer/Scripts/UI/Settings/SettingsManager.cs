using UnityEngine;

[System.Serializable]
public class GameSettingsData
{
    public float masterVolume = 1f;
    public float musicVolume = 1f;
    public float sfxVolume = 1f;
    public float mouseSensitivity = 1f;
    public bool vsync = true;
}

public static class SettingsManager
{
    const string KEY = "GameSettings_v1";

    public static GameSettingsData Data { get; private set; } = new GameSettingsData();

    public static void Load()
    {
        if (PlayerPrefs.HasKey(KEY))
        {
            string json = PlayerPrefs.GetString(KEY);
            Data = JsonUtility.FromJson<GameSettingsData>(json) ?? new GameSettingsData();
        }
        else
        {
            Data = new GameSettingsData();
        }
        Apply();
    }

    public static void Save()
    {
        PlayerPrefs.SetString(KEY, JsonUtility.ToJson(Data));
        PlayerPrefs.Save();
    }

    public static void Apply()
    {
        AudioListener.volume = Data.masterVolume;
        QualitySettings.vSyncCount = Data.vsync ? 1 : 0;
        // Music/SFX — если есть отдельные AudioMixer, тут их и настраивать
        // MouseSensitivity — читается из Data в скрипте игрока
    }
}