using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds and controls the Main Menu and Settings UI.
/// </summary>
public class MainMenuUI : MonoBehaviour
{
    private GameObject _mainPanel;
    private GameObject _settingsPanel;
    private Font _font;

    void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        GameSettingsManager.ApplyAll();

        _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (_font == null) _font = Font.CreateDynamicFontFromOSFont("Arial", 20);

        BuildUI();
    }

    public void OnPlayClicked() => SceneManager.LoadScene(GameSessionData.SceneBattleArena);
    public void OnCharacterSelectClicked() => SceneManager.LoadScene(GameSessionData.SceneCharacterSelect);
    public void OnSettingsClicked() { _mainPanel.SetActive(false); _settingsPanel.SetActive(true); }
    public void OnBackFromSettings() { GameSettingsManager.Save(); _settingsPanel.SetActive(false); _mainPanel.SetActive(true); }
    public void OnQuitClicked()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void BuildUI()
    {
        // Translucent left-side gradient vignette so 3D Gojo & Sukuna showcase is prominently visible
        GameObject bg = MakeRect(transform, "Background", new Vector2(0f, 0f), new Vector2(0.45f, 1f), Vector2.zero, Vector2.zero);
        bg.AddComponent<Image>().color = new Color(0.03f, 0.04f, 0.09f, 0.72f);

        // Main Panel
        _mainPanel = MakeRect(transform, "MainPanel", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        MakeLabel(_mainPanel.transform, "Title", "JUJUTSU KAISEN", 52, new Vector2(-420, 230), new Vector2(700, 80), new Color(0.25f, 0.85f, 1f, 1f));
        MakeLabel(_mainPanel.transform, "Subtitle", "CURSED CLASH — GOJO vs SUKUNA", 20, new Vector2(-420, 175), new Vector2(650, 40), new Color(0.95f, 0.25f, 0.30f, 1f));

        MakeButton(_mainPanel.transform, "PlayButton", "PLAY", new Vector2(-420, 60), new Vector2(320, 56), new Color(0.10f, 0.55f, 0.95f, 0.95f), OnPlayClicked);
        MakeButton(_mainPanel.transform, "CharacterSelectButton", "CHARACTER SELECTION", new Vector2(-420, -15), new Vector2(320, 56), new Color(0.20f, 0.26f, 0.42f, 0.95f), OnCharacterSelectClicked);
        MakeButton(_mainPanel.transform, "SettingsButton", "SETTINGS", new Vector2(-420, -90), new Vector2(320, 56), new Color(0.20f, 0.26f, 0.42f, 0.95f), OnSettingsClicked);
        MakeButton(_mainPanel.transform, "QuitButton", "QUIT", new Vector2(-420, -165), new Vector2(320, 56), new Color(0.65f, 0.14f, 0.18f, 0.95f), OnQuitClicked);

        // Settings Panel
        _settingsPanel = MakeRect(transform, "SettingsPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640, 540));
        _settingsPanel.AddComponent<Image>().color = new Color(0.06f, 0.08f, 0.16f, 0.96f);
        MakeLabel(_settingsPanel.transform, "SettingsTitle", "SETTINGS", 34, new Vector2(0, 225), new Vector2(400, 50), new Color(0.25f, 0.85f, 1f, 1f));

        MakeSliderRow(_settingsPanel.transform, "Master Volume", 150, 0f, 1f, GameSettingsManager.MasterVolume, v => GameSettingsManager.MasterVolume = v);
        MakeSliderRow(_settingsPanel.transform, "Music Volume", 90, 0f, 1f, GameSettingsManager.MusicVolume, v => GameSettingsManager.MusicVolume = v);
        MakeSliderRow(_settingsPanel.transform, "SFX Volume", 30, 0f, 1f, GameSettingsManager.SfxVolume, v => GameSettingsManager.SfxVolume = v);
        MakeSliderRow(_settingsPanel.transform, "Mouse Sensitivity", -30, 0.03f, 0.6f, GameSettingsManager.MouseSensitivity, v => GameSettingsManager.MouseSensitivity = v);

        MakeDropdownRow(_settingsPanel.transform, "Graphics Quality", -95, new List<string>(QualitySettings.names), GameSettingsManager.QualityLevel, idx => GameSettingsManager.QualityLevel = idx);

        List<string> resOptions = new List<string>();
        foreach (var r in Screen.resolutions) resOptions.Add($"{r.width} x {r.height}");
        if (resOptions.Count == 0) resOptions.Add($"{Screen.width} x {Screen.height}");
        MakeDropdownRow(_settingsPanel.transform, "Resolution", -155, resOptions, Mathf.Clamp(GameSettingsManager.ResolutionIndex, 0, resOptions.Count - 1), idx => GameSettingsManager.ResolutionIndex = idx);

        MakeButton(_settingsPanel.transform, "BackButton", "SAVE & BACK", new Vector2(0, -220), new Vector2(240, 50), new Color(0.10f, 0.55f, 0.95f, 1f), OnBackFromSettings);
        _settingsPanel.SetActive(false);
    }

    private GameObject MakeRect(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = aMin;
        rt.anchorMax = aMax;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return obj;
    }

    private Text MakeLabel(Transform parent, string name, string text, int size, Vector2 pos, Vector2 rectSize, Color color)
    {
        GameObject obj = MakeRect(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, rectSize);
        Text t = obj.AddComponent<Text>();
        t.text = text;
        t.font = _font;
        t.fontSize = size;
        t.fontStyle = FontStyle.Bold;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = color;
        return t;
    }

    private Button MakeButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, Color bgColor, UnityEngine.Events.UnityAction onClick)
    {
        GameObject obj = MakeRect(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
        Image img = obj.AddComponent<Image>();
        img.color = bgColor;
        Button btn = obj.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);
        MakeLabel(obj.transform, "Label", label, 20, Vector2.zero, size, Color.white);
        return btn;
    }

    private void MakeSliderRow(Transform parent, string label, float y, float min, float max, float initial, UnityEngine.Events.UnityAction<float> onChanged)
    {
        MakeLabel(parent, label + "_Label", label, 18, new Vector2(-150, y), new Vector2(220, 32), Color.white).alignment = TextAnchor.MiddleLeft;
        GameObject sObj = MakeRect(parent, label + "_Slider", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(110, y), new Vector2(260, 24));
        sObj.AddComponent<Image>().color = new Color(0.15f, 0.18f, 0.25f, 1f);
        GameObject fill = MakeRect(sObj.transform, "Fill", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        fill.AddComponent<Image>().color = new Color(0.20f, 0.75f, 1f, 1f);

        Slider s = sObj.AddComponent<Slider>();
        s.minValue = min;
        s.maxValue = max;
        s.fillRect = fill.GetComponent<RectTransform>();
        s.value = initial;
        s.onValueChanged.AddListener(onChanged);
    }

    private void MakeDropdownRow(Transform parent, string label, float y, List<string> options, int initial, UnityEngine.Events.UnityAction<int> onChanged)
    {
        MakeLabel(parent, label + "_Label", label, 18, new Vector2(-150, y), new Vector2(220, 32), Color.white).alignment = TextAnchor.MiddleLeft;
        GameObject dObj = MakeRect(parent, label + "_Dropdown", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(110, y), new Vector2(260, 34));
        dObj.AddComponent<Image>().color = new Color(0.15f, 0.18f, 0.25f, 1f);
        Text cap = MakeLabel(dObj.transform, "Caption", options[Mathf.Clamp(initial, 0, options.Count - 1)], 15, Vector2.zero, new Vector2(240, 30), Color.white);

        Dropdown dd = dObj.AddComponent<Dropdown>();
        dd.captionText = cap;
        dd.ClearOptions();
        dd.AddOptions(options);
        dd.value = initial;
        dd.onValueChanged.AddListener(onChanged);
    }
}
