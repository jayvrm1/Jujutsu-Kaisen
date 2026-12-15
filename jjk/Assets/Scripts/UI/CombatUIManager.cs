using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Synchronizes the Gojo and Sukuna UI health bars and numeric labels
/// with their respective CharacterHealth components.
/// </summary>
public class CombatUIManager : MonoBehaviour
{
    [Header("Characters")]
    [SerializeField] private CharacterHealth gojoHealth;
    [SerializeField] private CharacterHealth sukunaHealth;

    [Header("Health Sliders")]
    [SerializeField] private Slider gojoHealthSlider;
    [SerializeField] private Slider sukunaHealthSlider;

    [Header("Health Value Texts")]
    [SerializeField] private Text gojoHealthText;
    [SerializeField] private Text sukunaHealthText;

    [Header("Defeat State")]
    [SerializeField] private Text defeatBannerText;

    [Header("Cursed Technique Cooldowns")]
    [SerializeField] private CursedTechniqueController gojoTechniques;

    [Header("Sukuna Boss UI")]
    [SerializeField] private SukunaBossController sukunaBoss;

    [Header("Battle Manager")]
    [SerializeField] private BattleManager battleManager;

    private OpponentAbilityAI _gojoAI;
    private Text _leftLabelText;
    private Text _rightLabelText;
    private Image _leftFillImage;
    private Image _rightFillImage;

    private Text _sukunaStatusText;
    private Text _sukunaWarningText;
    private Text _sukunaDebugText;
    private Text _matchTimerText;
    private Text _roundIndicatorText;
    private Text _announcementText;
    private Text _sharedGapText;
    private GameObject _matchEndPanel;
    private GameObject _pausePanel;
    private GameObject _controlsPanel;
    private Text[] _controlRows;

    private Text[] _abilityTexts;
    private Image[] _abilityBgs;
    private static readonly string[] GojoAbilityLabels = { "[Z] BLUE", "[X] RED", "[C] PURPLE", "[V] INFINITY", "[B] VOID" };
    private static readonly Color[] GojoAbilityColors =
    {
        new Color(0.10f, 0.55f, 1.0f, 0.90f),
        new Color(0.90f, 0.16f, 0.14f, 0.90f),
        new Color(0.62f, 0.16f, 0.92f, 0.90f),
        new Color(0.15f, 0.80f, 0.95f, 0.90f),
        new Color(0.22f, 0.35f, 0.85f, 0.90f)
    };
    private static readonly string[] SukunaAbilityLabels = { "[Q] DISMANTLE", "[E] CLEAVE", "[R] FUGA", "[T] WCS", "[Y] SHRINE" };
    private static readonly Color[] SukunaAbilityColors =
    {
        new Color(0.85f, 0.16f, 0.18f, 0.90f),
        new Color(0.95f, 0.25f, 0.12f, 0.90f),
        new Color(0.95f, 0.45f, 0.10f, 0.90f),
        new Color(0.70f, 0.08f, 0.22f, 0.90f),
        new Color(0.50f, 0.05f, 0.10f, 0.90f)
    };
    private static readonly Color GojoBarColor = new Color(0.10f, 0.72f, 1.00f, 1.00f);
    private static readonly Color SukunaBarColor = new Color(0.65f, 0.06f, 0.08f, 1.00f);

    private float _lastGojoHealth = -1f;
    private float _lastGojoMaxHealth = -1f;
    private float _lastSukunaHealth = -1f;
    private float _lastSukunaMaxHealth = -1f;
    private bool _defeatShown;

    void Start()
    {
        if (gojoTechniques == null && gojoHealth != null)
        {
            gojoTechniques = gojoHealth.GetComponent<CursedTechniqueController>();
        }
        if (_gojoAI == null && gojoHealth != null)
        {
            _gojoAI = gojoHealth.GetComponent<OpponentAbilityAI>();
        }
        if (sukunaBoss == null && sukunaHealth != null)
        {
            sukunaBoss = sukunaHealth.GetComponent<SukunaBossController>();
        }
        if (battleManager == null)
        {
            battleManager = Object.FindAnyObjectByType<BattleManager>();
        }
        CacheBarVisuals();
        EnsureDefeatBanner();
        EnsureAbilityBar();
        EnsureControlsGuide();
        EnsureSukunaBossUI();
        EnsureBattleHUD();
        ApplyRoleLayout();
        RefreshAll(force: true);
        UpdateAbilityCooldowns();
        UpdateSukunaBossUI();
        UpdateBattleHUD();
    }

    private void CacheBarVisuals()
    {
        if (gojoHealthSlider != null)
        {
            Transform lbl = gojoHealthSlider.transform.Find("GOJO_Label");
            if (lbl != null) _leftLabelText = lbl.GetComponent<Text>();
            if (gojoHealthSlider.fillRect != null) _leftFillImage = gojoHealthSlider.fillRect.GetComponent<Image>();
        }
        if (sukunaHealthSlider != null)
        {
            Transform lbl = sukunaHealthSlider.transform.Find("SUKUNA_Label");
            if (lbl != null) _rightLabelText = lbl.GetComponent<Text>();
            if (sukunaHealthSlider.fillRect != null) _rightFillImage = sukunaHealthSlider.fillRect.GetComponent<Image>();
        }
    }

    public void ApplyRoleLayout()
    {
        bool playerIsGojo = GameSessionData.SelectedCharacter == GameSessionData.FighterChoice.GojoSatoru;
        if (_leftLabelText != null) _leftLabelText.text = playerIsGojo ? "GOJO (YOU)" : "SUKUNA (YOU)";
        if (_rightLabelText != null) _rightLabelText.text = playerIsGojo ? "SUKUNA (AI)" : "GOJO (AI)";
        if (_leftFillImage != null) _leftFillImage.color = playerIsGojo ? GojoBarColor : SukunaBarColor;
        if (_rightFillImage != null) _rightFillImage.color = playerIsGojo ? SukunaBarColor : GojoBarColor;

        RefreshControlsGuide(playerIsGojo, null);
        _lastGojoHealth = -1f;
        _lastSukunaHealth = -1f;
        RefreshAll(force: true);
    }

    void LateUpdate()
    {
        RefreshAll(force: false);
        UpdateDefeatState();
        UpdateAbilityCooldowns();
        UpdateSukunaBossUI();
        UpdateBattleHUD();
    }

    private void RefreshAll(bool force)
    {
        bool playerIsGojo = GameSessionData.SelectedCharacter == GameSessionData.FighterChoice.GojoSatoru;
        CharacterHealth leftHealth = playerIsGojo ? gojoHealth : sukunaHealth;
        CharacterHealth rightHealth = playerIsGojo ? sukunaHealth : gojoHealth;

        UpdateBar(
            leftHealth,
            gojoHealthSlider,
            gojoHealthText,
            ref _lastGojoHealth,
            ref _lastGojoMaxHealth,
            force);

        UpdateBar(
            rightHealth,
            sukunaHealthSlider,
            sukunaHealthText,
            ref _lastSukunaHealth,
            ref _lastSukunaMaxHealth,
            force);
    }

    private static void UpdateBar(
        CharacterHealth health,
        Slider slider,
        Text valueText,
        ref float lastHealth,
        ref float lastMaxHealth,
        bool force)
    {
        if (health == null)
        {
            return;
        }

        float current = Mathf.Max(0f, health.currentHealth);
        float max = Mathf.Max(1f, health.maxHealth);

        if (!force && Mathf.Approximately(current, lastHealth) && Mathf.Approximately(max, lastMaxHealth))
        {
            return;
        }

        lastHealth = current;
        lastMaxHealth = max;

        if (slider != null)
        {
            slider.minValue = 0f;
            slider.maxValue = max;
            slider.value = current;
        }

        if (valueText != null)
        {
            valueText.text = $"{Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
        }
    }

    private void EnsureDefeatBanner()
    {
        if (defeatBannerText != null)
        {
            defeatBannerText.gameObject.SetActive(false);
            return;
        }

        GameObject bannerObj = new GameObject("DefeatBanner");
        bannerObj.transform.SetParent(transform, false);
        RectTransform rt = bannerObj.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, 120f);
        rt.sizeDelta = new Vector2(800f, 90f);

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) font = Font.CreateDynamicFontFromOSFont("Arial", 44);

        defeatBannerText = bannerObj.AddComponent<Text>();
        defeatBannerText.font = font;
        defeatBannerText.fontSize = 44;
        defeatBannerText.fontStyle = FontStyle.Bold;
        defeatBannerText.alignment = TextAnchor.MiddleCenter;
        defeatBannerText.color = new Color(1f, 0.85f, 0.25f, 1f);
        defeatBannerText.raycastTarget = false;

        Outline outline = bannerObj.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.95f);
        outline.effectDistance = new Vector2(2.5f, -2.5f);

        bannerObj.SetActive(false);
    }

    private void UpdateDefeatState()
    {
        if (_defeatShown || defeatBannerText == null)
        {
            return;
        }

        bool gojoDead = gojoHealth != null && gojoHealth.IsDefeated;
        bool sukunaDead = sukunaHealth != null && sukunaHealth.IsDefeated;
        if (!gojoDead && !sukunaDead)
        {
            return;
        }

        _defeatShown = true;
        defeatBannerText.gameObject.SetActive(true);
        if (sukunaDead && !gojoDead)
        {
            defeatBannerText.text = "SUKUNA DEFEATED - GOJO WINS!";
            defeatBannerText.color = new Color(0.25f, 0.82f, 1f, 1f);
        }
        else if (gojoDead && !sukunaDead)
        {
            defeatBannerText.text = "GOJO DEFEATED - SUKUNA WINS!";
            defeatBannerText.color = new Color(0.95f, 0.2f, 0.22f, 1f);
        }
        else
        {
            defeatBannerText.text = "DOUBLE KO!";
        }
    }

    private void EnsureAbilityBar()
    {
        Transform existing = transform.Find("AbilityCooldownBar");
        if (existing != null)
        {
            _abilityTexts = new Text[5];
            _abilityBgs = new Image[5];
            for (int i = 0; i < 5; i++)
            {
                Transform slot = existing.Find("Slot_" + i);
                if (slot != null)
                {
                    _abilityBgs[i] = slot.GetComponent<Image>();
                    _abilityTexts[i] = slot.GetComponentInChildren<Text>(true);
                }
            }
            return;
        }

        GameObject bar = new GameObject("AbilityCooldownBar");
        bar.transform.SetParent(transform, false);
        RectTransform barRT = bar.AddComponent<RectTransform>();
        barRT.anchorMin = new Vector2(0.5f, 0f);
        barRT.anchorMax = new Vector2(0.5f, 0f);
        barRT.pivot = new Vector2(0.5f, 0f);
        barRT.anchoredPosition = new Vector2(0f, 24f);
        barRT.sizeDelta = new Vector2(760f, 52f);

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) font = Font.CreateDynamicFontFromOSFont("Arial", 14);

        _abilityTexts = new Text[5];
        _abilityBgs = new Image[5];
        float slotW = 140f;
        float spacing = 12f;
        float startX = -((5 * slotW + 4 * spacing) * 0.5f) + slotW * 0.5f;

        for (int i = 0; i < 5; i++)
        {
            GameObject slot = new GameObject("Slot_" + i);
            slot.transform.SetParent(bar.transform, false);
            RectTransform rt = slot.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(startX + i * (slotW + spacing), 0f);
            rt.sizeDelta = new Vector2(slotW, 46f);

            Image bg = slot.AddComponent<Image>();
            bg.color = GojoAbilityColors[i];
            Outline outline = slot.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            _abilityBgs[i] = bg;

            GameObject txtObj = new GameObject("Label");
            txtObj.transform.SetParent(slot.transform, false);
            RectTransform txtRT = txtObj.AddComponent<RectTransform>();
            txtRT.anchorMin = Vector2.zero;
            txtRT.anchorMax = Vector2.one;
            txtRT.offsetMin = Vector2.zero;
            txtRT.offsetMax = Vector2.zero;

            Text txt = txtObj.AddComponent<Text>();
            txt.font = font;
            txt.fontSize = 13;
            txt.fontStyle = FontStyle.Bold;
            txt.color = Color.white;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.raycastTarget = false;
            txt.text = GojoAbilityLabels[i] + "\nREADY";
            _abilityTexts[i] = txt;
        }
    }

    private void UpdateAbilityCooldowns()
    {
        if (_abilityTexts == null) return;
        bool playerIsGojo = GameSessionData.SelectedCharacter == GameSessionData.FighterChoice.GojoSatoru;

        if (playerIsGojo)
        {
            if (gojoTechniques == null) return;
            float[] cds = {
                gojoTechniques.BlueCooldownRemaining,
                gojoTechniques.RedCooldownRemaining,
                gojoTechniques.PurpleCooldownRemaining,
                gojoTechniques.InfinityCooldownRemaining,
                gojoTechniques.VoidCooldownRemaining
            };
            bool[] actives = { false, false, false, gojoTechniques.IsInfinityActive, gojoTechniques.IsVoidActive };
            ApplyAbilitySlotState(GojoAbilityLabels, GojoAbilityColors, cds, actives);
            UpdateSharedGapText(gojoTechniques.SharedCooldownRemaining);
            RefreshControlsGuide(true, cds);
        }
        else
        {
            if (sukunaBoss == null) return;
            float[] cds = {
                sukunaBoss.DismantleCooldownRemaining,
                sukunaBoss.CleaveCooldownRemaining,
                sukunaBoss.FugaCooldownRemaining,
                sukunaBoss.WcsCooldownRemaining,
                sukunaBoss.ShrineCooldownRemaining
            };
            bool[] actives = { false, false, false, false, sukunaBoss.IsShrineActive };
            ApplyAbilitySlotState(SukunaAbilityLabels, SukunaAbilityColors, cds, actives);
            UpdateSharedGapText(sukunaBoss.SharedCooldownRemaining);
            RefreshControlsGuide(false, cds);
        }
    }

    private void UpdateSharedGapText(float remaining)
    {
        if (_sharedGapText == null) return;
        if (remaining > 0.05f)
        {
            _sharedGapText.text = $"SPECIAL LOCK: {remaining:F1}s";
            _sharedGapText.color = new Color(1f, 0.65f, 0.22f, 1f);
        }
        else
        {
            _sharedGapText.text = "SPECIALS READY";
            _sharedGapText.color = new Color(0.75f, 0.95f, 1f, 0.9f);
        }
    }

    private void EnsureControlsGuide()
    {
        if (_controlsPanel == null)
        {
            Transform existing = transform.Find("ControlsGuidePanel");
            if (existing != null)
            {
                _controlsPanel = existing.gameObject;
                _controlRows = new Text[10];
                for (int i = 0; i < 10; i++)
                {
                    Transform r = existing.Find("Row_" + i);
                    if (r != null) _controlRows[i] = r.GetComponent<Text>();
                }
            }
            else
            {
                _controlsPanel = new GameObject("ControlsGuidePanel");
                _controlsPanel.transform.SetParent(transform, false);
                RectTransform rt = _controlsPanel.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(1f, 0.5f);
                rt.anchorMax = new Vector2(1f, 0.5f);
                rt.pivot = new Vector2(1f, 0.5f);
                rt.anchoredPosition = new Vector2(-20f, -20f);
                rt.sizeDelta = new Vector2(280f, 326f);

                Image bg = _controlsPanel.AddComponent<Image>();
                bg.color = new Color(0.04f, 0.06f, 0.12f, 0.80f);
                Outline ol = _controlsPanel.AddComponent<Outline>();
                ol.effectColor = new Color(0.25f, 0.35f, 0.55f, 0.75f);
                ol.effectDistance = new Vector2(1.5f, -1.5f);

                Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (font == null) font = Font.CreateDynamicFontFromOSFont("Arial", 14);

                GameObject hdrObj = new GameObject("Header");
                hdrObj.transform.SetParent(_controlsPanel.transform, false);
                RectTransform hdrRt = hdrObj.AddComponent<RectTransform>();
                hdrRt.anchorMin = new Vector2(0f, 1f);
                hdrRt.anchorMax = new Vector2(1f, 1f);
                hdrRt.pivot = new Vector2(0.5f, 1f);
                hdrRt.anchoredPosition = new Vector2(0f, -8f);
                hdrRt.sizeDelta = new Vector2(-16f, 26f);
                Text hdr = hdrObj.AddComponent<Text>();
                hdr.font = font;
                hdr.fontSize = 15;
                hdr.fontStyle = FontStyle.Bold;
                hdr.alignment = TextAnchor.MiddleCenter;
                hdr.color = new Color(0.85f, 0.92f, 1f, 1f);
                hdr.text = "CONTROLS";
                hdr.raycastTarget = false;

                _controlRows = new Text[10];
                for (int i = 0; i < 10; i++)
                {
                    GameObject rowObj = new GameObject("Row_" + i);
                    rowObj.transform.SetParent(_controlsPanel.transform, false);
                    RectTransform rRt = rowObj.AddComponent<RectTransform>();
                    rRt.anchorMin = new Vector2(0f, 1f);
                    rRt.anchorMax = new Vector2(1f, 1f);
                    rRt.pivot = new Vector2(0.5f, 1f);
                    rRt.anchoredPosition = new Vector2(0f, -38f - i * 28f);
                    rRt.sizeDelta = new Vector2(-22f, 24f);

                    Text row = rowObj.AddComponent<Text>();
                    row.font = font;
                    row.fontSize = 13;
                    row.fontStyle = FontStyle.Bold;
                    row.alignment = TextAnchor.MiddleLeft;
                    row.color = Color.white;
                    row.raycastTarget = false;
                    _controlRows[i] = row;
                }
            }
        }

        if (_sharedGapText == null)
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Font.CreateDynamicFontFromOSFont("Arial", 14);
            _sharedGapText = MakeBossText("SharedGapIndicator", new Vector2(0.5f, 0f), new Vector2(0f, 82f), new Vector2(280f, 24f), 14, TextAnchor.MiddleCenter, new Color(0.75f, 0.95f, 1f, 0.9f), font);
        }
    }

    private void RefreshControlsGuide(bool playerIsGojo, float[] specialCds)
    {
        if (_controlRows == null || _controlRows.Length < 10) return;

        string[] baseLines =
        {
            "WASD: Move",
            "Mouse: Rotate Camera",
            "Space: Jump",
            "Left Click: Punch"
        };
        string[] specialLines = playerIsGojo
            ? new[] { "Z: Blue", "X: Red", "C: Hollow Purple", "V: Infinity", "B: Unlimited Void" }
            : new[] { "Q: Dismantle", "E: Cleave", "R: Divine Flame / Fuga", "T: World Cutting Slash", "Y: Malevolent Shrine" };

        Color readyColor = playerIsGojo ? new Color(0.45f, 0.88f, 1f, 1f) : new Color(1f, 0.45f, 0.45f, 1f);
        Color cdColor = new Color(1f, 0.65f, 0.25f, 1f);

        for (int i = 0; i < 4; i++)
        {
            if (_controlRows[i] == null) continue;
            _controlRows[i].text = baseLines[i];
            _controlRows[i].color = new Color(0.92f, 0.94f, 0.98f, 1f);
        }

        for (int i = 0; i < 5; i++)
        {
            Text row = _controlRows[4 + i];
            if (row == null) continue;
            float cd = (specialCds != null && i < specialCds.Length) ? specialCds[i] : 0f;
            if (cd > 0.05f)
            {
                row.text = $"{specialLines[i]}  ({cd:F1}s)";
                row.color = cdColor;
            }
            else
            {
                row.text = specialLines[i];
                row.color = readyColor;
            }
        }

        if (_controlRows[9] != null)
        {
            _controlRows[9].text = "Escape: Pause";
            _controlRows[9].color = new Color(0.80f, 0.82f, 0.88f, 1f);
        }
    }

    private void ApplyAbilitySlotState(string[] labels, Color[] colors, float[] cds, bool[] actives)
    {
        for (int i = 0; i < 5; i++)
        {
            if (_abilityTexts[i] == null || _abilityBgs[i] == null) continue;

            if (actives[i])
            {
                _abilityTexts[i].text = labels[i] + "\nACTIVE";
                _abilityBgs[i].color = colors[i];
            }
            else if (cds[i] > 0.05f)
            {
                _abilityTexts[i].text = $"{labels[i]}\n{cds[i]:F1}s";
                Color dim = colors[i];
                dim.r *= 0.35f;
                dim.g *= 0.35f;
                dim.b *= 0.35f;
                dim.a = 0.85f;
                _abilityBgs[i].color = dim;
            }
            else
            {
                _abilityTexts[i].text = labels[i] + "\nREADY";
                _abilityBgs[i].color = colors[i];
            }
        }
    }

    private void EnsureSukunaBossUI()
    {
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) font = Font.CreateDynamicFontFromOSFont("Arial", 16);

        if (_sukunaStatusText == null)
        {
            _sukunaStatusText = MakeBossText("SukunaBossStatus", new Vector2(1f, 1f), new Vector2(-30f, -92f), new Vector2(460f, 28f), 16, TextAnchor.MiddleRight, new Color(1f, 0.45f, 0.45f, 1f), font);
        }
        if (_sukunaDebugText == null)
        {
            _sukunaDebugText = MakeBossText("SukunaDebugCooldowns", new Vector2(1f, 1f), new Vector2(-30f, -120f), new Vector2(540f, 24f), 13, TextAnchor.MiddleRight, new Color(0.9f, 0.85f, 0.85f, 0.9f), font);
        }
        if (_sukunaWarningText == null)
        {
            _sukunaWarningText = MakeBossText("SukunaWarningBanner", new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(800f, 44f), 26, TextAnchor.MiddleCenter, new Color(1f, 0.25f, 0.2f, 1f), font);
            _sukunaWarningText.gameObject.SetActive(false);
        }
    }

    private Text MakeBossText(string objName, Vector2 anchorAndPivot, Vector2 pos, Vector2 size, int fontSize, TextAnchor align, Color color, Font font)
    {
        Transform existing = transform.Find(objName);
        if (existing != null) return existing.GetComponent<Text>();

        GameObject obj = new GameObject(objName);
        obj.transform.SetParent(transform, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = anchorAndPivot;
        rt.anchorMax = anchorAndPivot;
        rt.pivot = anchorAndPivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Text t = obj.AddComponent<Text>();
        t.font = font;
        t.fontSize = fontSize;
        t.fontStyle = FontStyle.Bold;
        t.alignment = align;
        t.color = color;
        t.raycastTarget = false;

        Outline ol = obj.AddComponent<Outline>();
        ol.effectColor = new Color(0f, 0f, 0f, 0.9f);
        ol.effectDistance = new Vector2(1.5f, -1.5f);
        return t;
    }

    private void UpdateSukunaBossUI()
    {
        bool playerIsGojo = GameSessionData.SelectedCharacter == GameSessionData.FighterChoice.GojoSatoru;

        if (playerIsGojo)
        {
            if (sukunaBoss == null) return;

            if (_sukunaStatusText != null)
            {
                _sukunaStatusText.color = new Color(1f, 0.45f, 0.45f, 1f);
                string domainInfo = sukunaBoss.IsShrineActive ? $" | DOMAIN: {sukunaBoss.ShrineDurationRemaining:F1}s" : "";
                _sukunaStatusText.text = $"SUKUNA AI: {sukunaBoss.ActiveTechniqueLabel}{domainInfo}";
            }

            if (_sukunaDebugText != null)
            {
                _sukunaDebugText.gameObject.SetActive(false);
            }

            if (_sukunaWarningText != null)
            {
                string warn = sukunaBoss.ActiveWarningMessage;
                bool hasWarn = !string.IsNullOrEmpty(warn);
                if (_sukunaWarningText.gameObject.activeSelf != hasWarn) _sukunaWarningText.gameObject.SetActive(hasWarn);
                if (hasWarn)
                {
                    _sukunaWarningText.color = new Color(1f, 0.25f, 0.2f, 1f);
                    _sukunaWarningText.text = warn;
                }
            }
        }
        else
        {
            if (_gojoAI == null) return;

            if (_sukunaStatusText != null)
            {
                _sukunaStatusText.color = new Color(0.35f, 0.85f, 1f, 1f);
                string domainInfo = _gojoAI.IsVoidActive ? $" | DOMAIN: {_gojoAI.VoidDurationRemaining:F1}s" : "";
                _sukunaStatusText.text = $"GOJO AI: {_gojoAI.ActiveTechniqueLabel}{domainInfo}";
            }

            if (_sukunaDebugText != null)
            {
                _sukunaDebugText.gameObject.SetActive(false);
            }

            if (_sukunaWarningText != null)
            {
                string warn = _gojoAI.ActiveWarningMessage;
                bool hasWarn = !string.IsNullOrEmpty(warn);
                if (_sukunaWarningText.gameObject.activeSelf != hasWarn) _sukunaWarningText.gameObject.SetActive(hasWarn);
                if (hasWarn)
                {
                    _sukunaWarningText.color = new Color(0.35f, 0.85f, 1f, 1f);
                    _sukunaWarningText.text = warn;
                }
            }
        }
    }

    private static string FormatCd(float cd)
    {
        return cd > 0.05f ? $"{cd:F1}s" : "RDY";
    }

    public void ResetDefeatBanner()
    {
        _defeatShown = false;
        _lastGojoHealth = -1f;
        _lastSukunaHealth = -1f;
        if (defeatBannerText != null) defeatBannerText.gameObject.SetActive(false);
        if (_matchEndPanel != null) _matchEndPanel.SetActive(false);
        RefreshAll(force: true);
    }

    private void EnsureBattleHUD()
    {
        if (battleManager == null) return;

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) font = Font.CreateDynamicFontFromOSFont("Arial", 20);

        if (_matchTimerText == null)
        {
            _matchTimerText = MakeBossText("MatchTimer", new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(140f, 52f), 38, TextAnchor.MiddleCenter, Color.white, font);
        }
        if (_roundIndicatorText == null)
        {
            _roundIndicatorText = MakeBossText("RoundIndicator", new Vector2(0.5f, 1f), new Vector2(0f, -72f), new Vector2(440f, 28f), 16, TextAnchor.MiddleCenter, new Color(0.9f, 0.92f, 1f, 0.95f), font);
        }
        if (_announcementText == null)
        {
            _announcementText = MakeBossText("BattleAnnouncement", new Vector2(0.5f, 0.5f), new Vector2(0f, 110f), new Vector2(820f, 120f), 46, TextAnchor.MiddleCenter, new Color(1f, 0.88f, 0.28f, 1f), font);
            _announcementText.gameObject.SetActive(false);
        }

        if (_matchEndPanel == null)
        {
            Transform existing = transform.Find("MatchEndPanel");
            if (existing != null)
            {
                _matchEndPanel = existing.gameObject;
                return;
            }

            _matchEndPanel = new GameObject("MatchEndPanel");
            _matchEndPanel.transform.SetParent(transform, false);
            RectTransform rt = _matchEndPanel.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, -20f);
            rt.sizeDelta = new Vector2(420f, 140f);

            Image panelBg = _matchEndPanel.AddComponent<Image>();
            panelBg.color = new Color(0.05f, 0.06f, 0.12f, 0.88f);

            CreateHUDButton(_matchEndPanel.transform, "RematchButton", "REMATCH", new Vector2(-95f, 0f), new Color(0.12f, 0.58f, 0.95f, 1f), font, () => battleManager.OnRematchClicked());
            CreateHUDButton(_matchEndPanel.transform, "MainMenuButton", "MAIN MENU", new Vector2(95f, 0f), new Color(0.65f, 0.14f, 0.18f, 1f), font, () => battleManager.OnMainMenuClicked());
            _matchEndPanel.SetActive(false);
        }

        if (_pausePanel == null)
        {
            Transform existingPause = transform.Find("PauseMenuPanel");
            if (existingPause != null)
            {
                _pausePanel = existingPause.gameObject;
            }
            else
            {
                _pausePanel = new GameObject("PauseMenuPanel");
                _pausePanel.transform.SetParent(transform, false);
                RectTransform prt = _pausePanel.AddComponent<RectTransform>();
                prt.anchorMin = new Vector2(0.5f, 0.5f);
                prt.anchorMax = new Vector2(0.5f, 0.5f);
                prt.pivot = new Vector2(0.5f, 0.5f);
                prt.anchoredPosition = Vector2.zero;
                prt.sizeDelta = new Vector2(340f, 290f);

                Image pBg = _pausePanel.AddComponent<Image>();
                pBg.color = new Color(0.04f, 0.05f, 0.11f, 0.94f);
                Outline pOl = _pausePanel.AddComponent<Outline>();
                pOl.effectColor = new Color(0.25f, 0.65f, 1f, 0.85f);
                pOl.effectDistance = new Vector2(2f, -2f);

                Text title = MakeBossText("PauseTitle", new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(300f, 40f), 28, TextAnchor.MiddleCenter, Color.white, font);
                title.transform.SetParent(_pausePanel.transform, false);
                title.rectTransform.anchoredPosition = new Vector2(0f, -24f);
                title.text = "PAUSED";

                CreateHUDButton(_pausePanel.transform, "ResumeButton", "RESUME", new Vector2(0f, 30f), new Color(0.12f, 0.58f, 0.95f, 1f), font, () => battleManager.SetPaused(false));
                CreateHUDButton(_pausePanel.transform, "PauseMainMenuButton", "MAIN MENU", new Vector2(0f, -35f), new Color(0.25f, 0.30f, 0.45f, 1f), font, () => battleManager.OnMainMenuClicked());
                CreateHUDButton(_pausePanel.transform, "PauseQuitButton", "QUIT GAME", new Vector2(0f, -100f), new Color(0.65f, 0.14f, 0.18f, 1f), font, () => battleManager.OnQuitClicked());
                _pausePanel.SetActive(false);
            }
        }
    }

    private static void CreateHUDButton(Transform parent, string name, string label, Vector2 pos, Color color, Font font, UnityEngine.Events.UnityAction onClick)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(165f, 52f);

        Image img = obj.AddComponent<Image>();
        img.color = color;
        Button btn = obj.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);

        GameObject txtObj = new GameObject("Text");
        txtObj.transform.SetParent(obj.transform, false);
        RectTransform trt = txtObj.AddComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero;
        trt.offsetMax = Vector2.zero;

        Text txt = txtObj.AddComponent<Text>();
        txt.text = label;
        txt.font = font;
        txt.fontSize = 18;
        txt.fontStyle = FontStyle.Bold;
        txt.color = Color.white;
        txt.alignment = TextAnchor.MiddleCenter;
    }

    private void UpdateBattleHUD()
    {
        if (battleManager == null) return;

        if (_matchTimerText != null)
        {
            _matchTimerText.text = Mathf.CeilToInt(battleManager.RoundTimerRemaining).ToString();
        }
        if (_roundIndicatorText != null)
        {
            _roundIndicatorText.text = $"ROUND {battleManager.CurrentRound}  |  GOJO {battleManager.GojoWins}/{battleManager.RoundsToWin}  -  {battleManager.SukunaWins}/{battleManager.RoundsToWin} SUKUNA";
        }
        if (_announcementText != null)
        {
            string msg = battleManager.AnnouncementText;
            bool show = !string.IsNullOrEmpty(msg);
            if (_announcementText.gameObject.activeSelf != show) _announcementText.gameObject.SetActive(show);
            if (show) _announcementText.text = msg;
        }
        if (_matchEndPanel != null)
        {
            bool isOver = battleManager.CurrentState == BattleManager.MatchState.MatchOver;
            if (_matchEndPanel.activeSelf != isOver) _matchEndPanel.SetActive(isOver);
            if (isOver && defeatBannerText != null && defeatBannerText.gameObject.activeSelf)
            {
                defeatBannerText.gameObject.SetActive(false);
            }
        }
        if (_pausePanel != null)
        {
            bool paused = battleManager.IsPaused;
            if (_pausePanel.activeSelf != paused) _pausePanel.SetActive(paused);
        }
    }
}
