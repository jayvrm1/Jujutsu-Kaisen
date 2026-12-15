using UnityEngine;

/// <summary>
/// Persists and applies audio volumes, mouse sensitivity, graphics quality, and screen resolution.
/// </summary>
public static class GameSettingsManager
{
    private const string KeyMasterVol = "JJK_MasterVol";
    private const string KeyMusicVol = "JJK_MusicVol";
    private const string KeySfxVol = "JJK_SfxVol";
    private const string KeyMouseSens = "JJK_MouseSens";
    private const string KeyQuality = "JJK_Quality";
    private const string KeyResIndex = "JJK_ResIndex";

    public static float MasterVolume
    {
        get => PlayerPrefs.GetFloat(KeyMasterVol, 1.0f);
        set { PlayerPrefs.SetFloat(KeyMasterVol, Mathf.Clamp01(value)); ApplyAll(); }
    }

    public static float MusicVolume
    {
        get => PlayerPrefs.GetFloat(KeyMusicVol, 0.7f);
        set { PlayerPrefs.SetFloat(KeyMusicVol, Mathf.Clamp01(value)); ApplyAll(); }
    }

    public static float SfxVolume
    {
        get => PlayerPrefs.GetFloat(KeySfxVol, 1.0f);
        set { PlayerPrefs.SetFloat(KeySfxVol, Mathf.Clamp01(value)); ApplyAll(); }
    }

    public static float MouseSensitivity
    {
        get => PlayerPrefs.GetFloat(KeyMouseSens, 0.15f);
        set { PlayerPrefs.SetFloat(KeyMouseSens, Mathf.Clamp(value, 0.03f, 0.6f)); ApplyAll(); }
    }

    public static int QualityLevel
    {
        get => PlayerPrefs.GetInt(KeyQuality, QualitySettings.GetQualityLevel());
        set { PlayerPrefs.SetInt(KeyQuality, Mathf.Clamp(value, 0, Mathf.Max(0, QualitySettings.names.Length - 1))); ApplyAll(); }
    }

    public static int ResolutionIndex
    {
        get => PlayerPrefs.GetInt(KeyResIndex, Mathf.Max(0, Screen.resolutions.Length - 1));
        set { PlayerPrefs.SetInt(KeyResIndex, Mathf.Max(0, value)); ApplyResolution(); }
    }

    public static void Save()
    {
        PlayerPrefs.Save();
    }

    public static void ApplyAll()
    {
        AudioListener.volume = MasterVolume * SfxVolume;

        if (QualitySettings.names.Length > 0)
        {
            int q = Mathf.Clamp(QualityLevel, 0, QualitySettings.names.Length - 1);
            if (QualitySettings.GetQualityLevel() != q)
            {
                QualitySettings.SetQualityLevel(q, true);
            }
        }

        if (Camera.main != null)
        {
            ThirdPersonCamera cam = Camera.main.GetComponent<ThirdPersonCamera>();
            if (cam != null)
            {
                cam.mouseSensitivity = MouseSensitivity;
            }
        }

        GameMusicPlayer.Instance?.ApplyVolume();
    }

    public static void ApplyResolution()
    {
        Resolution[] res = Screen.resolutions;
        if (res != null && res.Length > 0)
        {
            int idx = Mathf.Clamp(ResolutionIndex, 0, res.Length - 1);
            Resolution r = res[idx];
            Screen.SetResolution(r.width, r.height, Screen.fullScreenMode);
        }
    }
}
