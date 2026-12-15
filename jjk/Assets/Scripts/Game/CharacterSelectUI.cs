using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds and controls the Character Selection screen (Gojo Satoru vs Ryomen Sukuna).
/// </summary>
public class CharacterSelectUI : MonoBehaviour
{
    private Text _selectedNameText;
    private Text _selectedDescText;
    private Image _gojoCardBorder;
    private Image _sukunaCardBorder;
    private ShowcaseCameraRig _rig;
    private Font _font;

    void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        _rig = Object.FindAnyObjectByType<ShowcaseCameraRig>();

        _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (_font == null) _font = Font.CreateDynamicFontFromOSFont("Arial", 20);

        BuildUI();
        SelectCharacter(GameSessionData.SelectedCharacter);
    }

    public void SelectGojo() => SelectCharacter(GameSessionData.FighterChoice.GojoSatoru);
    public void SelectSukuna() => SelectCharacter(GameSessionData.FighterChoice.RyomenSukuna);
    public void OnStartBattleClicked() => SceneManager.LoadScene(GameSessionData.SceneBattleArena);
    public void OnBackClicked() => SceneManager.LoadScene(GameSessionData.SceneMainMenu);

    private void SelectCharacter(GameSessionData.FighterChoice choice)
    {
        GameSessionData.SelectedCharacter = choice;
        bool isGojo = choice == GameSessionData.FighterChoice.GojoSatoru;
        _rig?.ShowCharacter(isGojo);

        if (_gojoCardBorder != null)
            _gojoCardBorder.color = isGojo ? new Color(0.20f, 0.85f, 1f, 1f) : new Color(0.22f, 0.25f, 0.35f, 1f);
        if (_sukunaCardBorder != null)
            _sukunaCardBorder.color = !isGojo ? new Color(0.95f, 0.20f, 0.22f, 1f) : new Color(0.22f, 0.25f, 0.35f, 1f);

        if (_selectedNameText != null)
        {
            _selectedNameText.text = isGojo ? "GOJO SATORU — THE STRONGEST" : "RYOMEN SUKUNA — KING OF CURSES";
            _selectedNameText.color = isGojo ? new Color(0.25f, 0.85f, 1f, 1f) : new Color(0.95f, 0.25f, 0.28f, 1f);
        }

        if (_selectedDescText != null)
        {
            _selectedDescText.text = isGojo
                ? "Techniques: Limitless (Blue [Z], Red [X], Hollow Purple [C], Infinity [V], Unlimited Void [B]).\nOpponent: Ryomen Sukuna (Boss AI)."
                : "Techniques: Shrine (Dismantle [Q], Cleave [E], Divine Flame [R], World Cutting Slash [T], Malevolent Shrine [Y]).\nOpponent: Gojo Satoru (Boss AI).";
        }
    }

    private void BuildUI()
    {
        // Translucent bottom/left UI so the 3D rotating Gojo/Sukuna model is clearly visible
        GameObject bg = MakeRect(transform, "Background", new Vector2(0f, 0f), new Vector2(1f, 0.34f), Vector2.zero, Vector2.zero);
        bg.AddComponent<Image>().color = new Color(0.04f, 0.05f, 0.11f, 0.80f);

        MakeLabel(transform, "Header", "SELECT FIGHTER", 40, new Vector2(0, 310), new Vector2(700, 60), Color.white);

        _gojoCardBorder = CreateCard(transform, "GojoCard", "GOJO SATORU", "Limitless & Six Eyes",
            new Vector2(-430, 80), new Color(0.10f, 0.45f, 0.85f, 0.92f), SelectGojo);

        _sukunaCardBorder = CreateCard(transform, "SukunaCard", "RYOMEN SUKUNA", "King of Curses",
            new Vector2(-430, -100), new Color(0.68f, 0.12f, 0.16f, 0.92f), SelectSukuna);

        _selectedNameText = MakeLabel(transform, "SelectedName", "", 24, new Vector2(120, -205), new Vector2(820, 36), Color.white);
        _selectedDescText = MakeLabel(transform, "SelectedDesc", "", 16, new Vector2(120, -255), new Vector2(860, 62), new Color(0.88f, 0.90f, 0.96f, 1f));

        MakeButton(transform, "StartBattleButton", "START BATTLE", new Vector2(260, -320), new Vector2(240, 50), new Color(0.10f, 0.58f, 0.95f, 1f), OnStartBattleClicked);
        MakeButton(transform, "BackButton", "BACK", new Vector2(-10, -320), new Vector2(200, 50), new Color(0.22f, 0.26f, 0.38f, 1f), OnBackClicked);
    }

    private Image CreateCard(Transform parent, string name, string title, string sub, Vector2 pos, Color accent, UnityEngine.Events.UnityAction onClick)
    {
        GameObject borderObj = MakeRect(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(300, 150));
        Image borderImg = borderObj.AddComponent<Image>();
        borderImg.color = accent;

        GameObject inner = MakeRect(borderObj.transform, "Inner", Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-8, -8));
        inner.AddComponent<Image>().color = new Color(0.08f, 0.10f, 0.18f, 0.92f);

        MakeLabel(inner.transform, "CardTitle", title, 22, new Vector2(0, 20), new Vector2(270, 36), Color.white);
        MakeLabel(inner.transform, "CardSub", sub, 14, new Vector2(0, -24), new Vector2(270, 40), new Color(0.78f, 0.82f, 0.92f, 1f));

        Button btn = borderObj.AddComponent<Button>();
        btn.targetGraphic = borderImg;
        btn.onClick.AddListener(onClick);
        return borderImg;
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

    private void MakeButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, Color bgColor, UnityEngine.Events.UnityAction onClick)
    {
        GameObject obj = MakeRect(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
        Image img = obj.AddComponent<Image>();
        img.color = bgColor;
        Button btn = obj.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);
        MakeLabel(obj.transform, "Label", label, 20, Vector2.zero, size, Color.white);
    }
}
