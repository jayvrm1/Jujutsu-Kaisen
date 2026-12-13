using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD do personagem — canto superior esquerdo.
/// Design inspirado em jogos AAA (Genshin Impact, Naruto Storm, etc.)
/// Foto real do personagem, barras estilizadas, layout limpo.
/// </summary>
public class PlayerHUD : MonoBehaviour
{
    [Header("Status")]
    public float maxHP = 100f;
    public float currentHP = 100f;
    public float maxCursedEnergy = 100f;
    public float currentCursedEnergy = 100f;
    public int level = 1;
    public string characterName = "Gojo Satoru";
    public string characterTitle = "Feiticeiro Especial";

    [Header("Retrato")]
    public string portraitPath = "UI/Portraits/Gojo_Portrait";

    // Referências internas
    private Image _hpFill;
    private Image _hpDamageFill; // Barra de dano atrasado (efeito visual)
    private Image _energyFill;
    private Text _hpText;
    private Text _energyText;
    private Text _levelText;
    private Text _nameText;

    // Animação suave das barras
    private float _displayHP;
    private float _displayEnergy;
    private float _damageLagHP; // HP atrasado para efeito de dano
    private float _damageLagTimer;

    void Awake()
    {
        _displayHP = currentHP;
        _displayEnergy = currentCursedEnergy;
        _damageLagHP = currentHP;
        CreateHUD();
    }

    void Update()
    {
        // HP com efeito de dano atrasado
        _displayHP = Mathf.Lerp(_displayHP, currentHP, Time.deltaTime * 8f);

        // Barra vermelha de dano — atrasa antes de diminuir
        if (Mathf.Abs(_damageLagHP - currentHP) > 0.5f)
        {
            _damageLagTimer += Time.deltaTime;
            if (_damageLagTimer > 0.6f)
                _damageLagHP = Mathf.Lerp(_damageLagHP, currentHP, Time.deltaTime * 3f);
        }
        else
        {
            _damageLagHP = currentHP;
            _damageLagTimer = 0f;
        }

        _displayEnergy = Mathf.Lerp(_displayEnergy, currentCursedEnergy, Time.deltaTime * 8f);

        if (_hpFill != null)
            _hpFill.fillAmount = _displayHP / maxHP;
        if (_hpDamageFill != null)
            _hpDamageFill.fillAmount = _damageLagHP / maxHP;
        if (_energyFill != null)
            _energyFill.fillAmount = _displayEnergy / maxCursedEnergy;

        if (_hpText != null)
            _hpText.text = $"{Mathf.CeilToInt(_displayHP)}/{Mathf.CeilToInt(maxHP)}";
        if (_energyText != null)
            _energyText.text = $"{Mathf.CeilToInt(_displayEnergy)}/{Mathf.CeilToInt(maxCursedEnergy)}";
    }

    // =========================================================
    // CRIACAO DA HUD
    // =========================================================

    private void CreateHUD()
    {
        // Canvas
        GameObject canvasObj = new GameObject("PlayerHUD_Canvas");
        canvasObj.transform.SetParent(transform, false);
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObj.AddComponent<GraphicRaycaster>();

        // ======== CONTAINER — canto superior ESQUERDO ========
        float containerW = 540f;
        float containerH = 160f;
        GameObject container = MakeRect(canvasObj.transform, "HUD_Container",
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(30f, -30f), new Vector2(containerW, containerH));

        // ---- FUNDO PRINCIPAL ----
        GameObject bg = MakeImage(container.transform, "BG",
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
            Vector2.zero, Vector2.zero,
            new Color(0.02f, 0.02f, 0.06f, 0.75f));
        AddOutline(bg, new Color(0.25f, 0.15f, 0.45f, 0.5f), new Vector2(2f, -2f));

        // Linha de acento esquerda (vertical roxa brilhante)
        MakeImage(container.transform, "LeftAccent",
            new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f),
            Vector2.zero, new Vector2(4f, 0),
            new Color(0.45f, 0.2f, 0.85f, 1f));

        // ======== RETRATO DO PERSONAGEM ========
        float portraitSize = 120f;
        float portraitPad = 16f;

        // Moldura do retrato
        GameObject portraitFrame = MakeImage(container.transform, "PortraitFrame",
            new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1),
            new Vector2(portraitPad, -((containerH - portraitSize) / 2f)),
            new Vector2(portraitSize, portraitSize),
            new Color(0.3f, 0.15f, 0.55f, 1f));
        AddOutline(portraitFrame, new Color(0.5f, 0.3f, 0.9f, 0.7f), new Vector2(2f, -2f));

        // Foto real do personagem
        GameObject portrait = MakeImage(portraitFrame.transform, "Portrait",
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(-6f, -6f),
            Color.white);
        Image portraitImg = portrait.GetComponent<Image>();
        portraitImg.preserveAspect = true;

        // Carrega a foto do personagem
        Sprite portraitSprite = LoadPortraitSprite();
        if (portraitSprite != null)
        {
            portraitImg.sprite = portraitSprite;
            portraitImg.type = Image.Type.Simple;
        }
        else
        {
            portraitImg.color = new Color(0.15f, 0.1f, 0.25f, 1f);
            MakeText(portrait.transform, "Fallback", "\u4E94", 48,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero,
                new Color(1f, 1f, 1f, 0.6f), TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        // Badge de nivel — canto inferior direito do retrato
        GameObject lvlBadge = MakeImage(portraitFrame.transform, "LvlBadge",
            new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0),
            new Vector2(6f, -6f), new Vector2(48f, 26f),
            new Color(0.35f, 0.15f, 0.6f, 0.95f));
        AddOutline(lvlBadge, new Color(0.5f, 0.3f, 0.8f, 0.6f), new Vector2(1, -1));

        _levelText = MakeText(lvlBadge.transform, "LvlText", $"Lv {level}", 15,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
            Vector2.zero, Vector2.zero,
            Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);

        // ======== INFO — lado direito do retrato ========
        float infoX = portraitPad + portraitSize + 16f;
        float infoW = containerW - infoX - 14f;

        // Nome do personagem
        _nameText = MakeText(container.transform, "Name", characterName, 24,
            new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1),
            new Vector2(infoX, -14f), new Vector2(infoW, 30f),
            new Color(1f, 0.97f, 0.9f, 1f), TextAnchor.MiddleLeft, FontStyle.Bold);

        // Titulo/classe
        MakeText(container.transform, "Title", characterTitle, 15,
            new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1),
            new Vector2(infoX, -42f), new Vector2(infoW, 22f),
            new Color(0.55f, 0.45f, 0.75f, 0.85f), TextAnchor.MiddleLeft, FontStyle.Italic);

        // ======== BARRA DE HP ========
        float barX = infoX;
        float barW = infoW;
        float barH = 22f;
        float hpY = -72f;

        // Label HP
        MakeText(container.transform, "HP_Label", "HP", 13,
            new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1),
            new Vector2(barX, hpY + 17f), new Vector2(30f, 18f),
            new Color(0.4f, 0.85f, 0.45f, 0.85f), TextAnchor.MiddleLeft, FontStyle.Bold);

        // Valor HP (direita)
        _hpText = MakeText(container.transform, "HP_Value", $"{Mathf.CeilToInt(currentHP)}/{Mathf.CeilToInt(maxHP)}", 13,
            new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1),
            new Vector2(barX + barW - 80f, hpY + 17f), new Vector2(80f, 18f),
            new Color(0.8f, 0.8f, 0.8f, 0.7f), TextAnchor.MiddleRight, FontStyle.Normal);

        // Fundo da barra HP
        GameObject hpBG = MakeImage(container.transform, "HP_BG",
            new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1),
            new Vector2(barX, hpY), new Vector2(barW, barH),
            new Color(0.08f, 0.08f, 0.12f, 0.9f));
        AddOutline(hpBG, new Color(0.2f, 0.2f, 0.25f, 0.4f), new Vector2(1, -1));

        // Barra de dano atrasado (vermelha)
        _hpDamageFill = MakeFillBar(hpBG.transform, "HP_Damage",
            new Color(0.8f, 0.15f, 0.1f, 0.7f));

        // Barra HP principal (verde)
        _hpFill = MakeFillBar(hpBG.transform, "HP_Fill",
            new Color(0.2f, 0.78f, 0.35f, 1f));

        // Brilho sutil no topo da barra
        MakeImage(hpBG.transform, "HP_Shine",
            new Vector2(0, 0.6f), new Vector2(1, 1), new Vector2(0.5f, 0.5f),
            Vector2.zero, Vector2.zero,
            new Color(1f, 1f, 1f, 0.08f));

        // ======== BARRA DE ENERGIA AMALDICOADA ========
        float ceY = hpY - barH - 8f;

        // Label
        MakeText(container.transform, "CE_Label", "\u546A\u529B", 13,
            new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1),
            new Vector2(barX, ceY + 17f), new Vector2(30f, 18f),
            new Color(0.5f, 0.35f, 0.9f, 0.85f), TextAnchor.MiddleLeft, FontStyle.Bold);

        // Valor
        _energyText = MakeText(container.transform, "CE_Value",
            $"{Mathf.CeilToInt(currentCursedEnergy)}/{Mathf.CeilToInt(maxCursedEnergy)}", 13,
            new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1),
            new Vector2(barX + barW - 80f, ceY + 17f), new Vector2(80f, 18f),
            new Color(0.8f, 0.8f, 0.8f, 0.7f), TextAnchor.MiddleRight, FontStyle.Normal);

        // Fundo
        GameObject ceBG = MakeImage(container.transform, "CE_BG",
            new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1),
            new Vector2(barX, ceY), new Vector2(barW, barH),
            new Color(0.08f, 0.08f, 0.12f, 0.9f));
        AddOutline(ceBG, new Color(0.2f, 0.2f, 0.25f, 0.4f), new Vector2(1, -1));

        // Barra energia (roxo)
        _energyFill = MakeFillBar(ceBG.transform, "CE_Fill",
            new Color(0.4f, 0.2f, 0.85f, 1f));

        // Brilho
        MakeImage(ceBG.transform, "CE_Shine",
            new Vector2(0, 0.6f), new Vector2(1, 1), new Vector2(0.5f, 0.5f),
            Vector2.zero, Vector2.zero,
            new Color(1f, 1f, 1f, 0.08f));
    }

    // =========================================================
    // CARREGAMENTO DO RETRATO
    // =========================================================

    private Sprite LoadPortraitSprite()
    {
        // Tenta carregar de Resources primeiro
        Sprite sprite = Resources.Load<Sprite>(portraitPath);
        if (sprite != null) return sprite;

        // Tenta carregar a Texture2D e criar Sprite
        Texture2D tex = Resources.Load<Texture2D>(portraitPath);
        if (tex != null)
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));

#if UNITY_EDITOR
        // No editor: carrega direto do AssetDatabase
        string assetPath = "Assets/" + portraitPath + ".png";
        tex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        if (tex != null)
        {
            // Configura o import como Sprite se necessario
            var importer = UnityEditor.AssetImporter.GetAtPath(assetPath) as UnityEditor.TextureImporter;
            if (importer != null && importer.textureType != UnityEditor.TextureImporterType.Sprite)
            {
                importer.textureType = UnityEditor.TextureImporterType.Sprite;
                importer.SaveAndReimport();
                // Recarrega apos reimport
                tex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
            }

            if (tex != null)
                return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
        }
#endif

        Debug.LogWarning($"[PlayerHUD] Retrato nao encontrado: {portraitPath}");
        return null;
    }

    // =========================================================
    // HELPERS
    // =========================================================

    private GameObject MakeRect(Transform parent, string name,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
        Vector2 pos, Vector2 size)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return obj;
    }

    private GameObject MakeImage(Transform parent, string name,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
        Vector2 pos, Vector2 size, Color color)
    {
        GameObject obj = MakeRect(parent, name, anchorMin, anchorMax, pivot, pos, size);
        Image img = obj.AddComponent<Image>();
        img.color = color;
        return obj;
    }

    private Text MakeText(Transform parent, string name, string content, int fontSize,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
        Vector2 pos, Vector2 size,
        Color color, TextAnchor alignment, FontStyle style)
    {
        GameObject obj = MakeRect(parent, name, anchorMin, anchorMax, pivot, pos, size);
        Text text = obj.AddComponent<Text>();
        text.text = content;
        text.fontSize = fontSize;
        text.font = Font.CreateDynamicFontFromOSFont("Arial", fontSize);
        text.color = color;
        text.alignment = alignment;
        text.fontStyle = style;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;

        Shadow shadow = obj.AddComponent<Shadow>();
        shadow.effectColor = new Color(0, 0, 0, 0.6f);
        shadow.effectDistance = new Vector2(1, -1);

        return text;
    }

    private Image MakeFillBar(Transform parent, string name, Color color)
    {
        GameObject obj = MakeImage(parent, name,
            new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f),
            new Vector2(2f, 0), new Vector2(-4f, -3f),
            color);
        Image img = obj.GetComponent<Image>();
        img.type = Image.Type.Filled;
        img.fillMethod = Image.FillMethod.Horizontal;
        return img;
    }

    private void AddOutline(GameObject panel, Color color, Vector2 dist)
    {
        Outline outline = panel.AddComponent<Outline>();
        outline.effectColor = color;
        outline.effectDistance = dist;
    }

    // =========================================================
    // API PUBLICA
    // =========================================================

    public void SetHP(float hp)
    {
        float oldHP = currentHP;
        currentHP = Mathf.Clamp(hp, 0, maxHP);
        if (currentHP < oldHP)
            _damageLagTimer = 0f; // Reset do timer de dano atrasado
    }

    public void SetCursedEnergy(float energy)
    {
        currentCursedEnergy = Mathf.Clamp(energy, 0, maxCursedEnergy);
    }

    public void SetLevel(int lvl)
    {
        level = lvl;
        if (_levelText != null)
            _levelText.text = $"Lv {level}";
    }

    public void TakeDamage(float damage)
    {
        SetHP(currentHP - damage);
    }

    public void UseCursedEnergy(float amount)
    {
        SetCursedEnergy(currentCursedEnergy - amount);
    }
}
