using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>
/// Reusable VideoPlayer-based cutscene manager for Gojo and Sukuna ability cinematics.
/// Pauses combat/AI during playback, supports Space/Escape skip, prevents overlapping playback,
/// frames a cinematic camera angle on the caster, and restores camera + controls cleanly.
/// </summary>
public class CutsceneManager : MonoBehaviour
{
    public static CutsceneManager Instance { get; private set; }
    public static bool IsCutsceneActive => Instance != null && Instance.IsPlaying;
    public static float LastEndedUnscaledTime { get; private set; }

    [Header("Playback Settings")]
    [SerializeField] private float skipGraceSeconds = 0.15f;
    [SerializeField] private float maxPrepareWaitSeconds = 3.0f;
    [SerializeField] private float voiceGainBoost = 2.2f;

    private VideoPlayer _videoPlayer;
    private AudioSource _audioSource;
    private RenderTexture _renderTexture;
    private GameObject _overlayCanvas;
    private RawImage _videoSurface;
    private Text _skipHintText;
    private ThirdPersonCamera _cam;

    private float _playStartUnscaledTime;
    private bool _skipRequested;
    private bool _clipEnded;
    private Coroutine _activeRoutine;

    public bool IsPlaying { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatic()
    {
        Instance = null;
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        EnsureComponents();
    }

    void Start()
    {
        if (Camera.main != null) _cam = Camera.main.GetComponent<ThirdPersonCamera>();
    }

    void OnDestroy()
    {
        ForceStop();
        if (_renderTexture != null)
        {
            _renderTexture.Release();
            Destroy(_renderTexture);
            _renderTexture = null;
        }
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        if (!IsPlaying) return;

        if (Time.unscaledTime - _playStartUnscaledTime >= skipGraceSeconds && Keyboard.current != null)
        {
            if (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                SkipCutscene();
            }
        }
    }

    public bool TryPlayCutscene(VideoClip clip, Transform caster = null)
    {
        if (clip == null || IsPlaying) return false;
        if (_activeRoutine != null) StopCoroutine(_activeRoutine);
        _activeRoutine = StartCoroutine(PlayCutsceneRoutine(clip, caster));
        return true;
    }

    public IEnumerator PlayCutsceneRoutine(VideoClip clip, Transform caster = null)
    {
        if (clip == null || IsPlaying) yield break;

        EnsureComponents();
        if (_cam == null && Camera.main != null) _cam = Camera.main.GetComponent<ThirdPersonCamera>();

        IsPlaying = true;
        _skipRequested = false;
        _clipEnded = false;
        _playStartUnscaledTime = Time.unscaledTime;

        float prevTimeScale = Time.timeScale;
        Time.timeScale = 0f;

        if (_cam != null && caster != null)
        {
            Vector3 lookAt = caster.position + Vector3.up * 1.1f;
            Vector3 camPos = caster.position + caster.forward * 2.8f + caster.right * 0.9f + Vector3.up * 1.4f;
            _cam.SetCinematicOverride(camPos, lookAt);
        }

        _audioSource.volume = Mathf.Clamp01(GameSettingsManager.MasterVolume * GameSettingsManager.SfxVolume);
        _audioSource.mute = false;
        if (GameMusicPlayer.Instance != null) GameMusicPlayer.Instance.SetCutsceneDuck(true, 0.20f);
        _videoPlayer.clip = clip;
        _videoPlayer.Prepare();

        float prepDeadline = Time.unscaledTime + maxPrepareWaitSeconds;
        while (!_videoPlayer.isPrepared && !_skipRequested && Time.unscaledTime < prepDeadline)
        {
            yield return null;
        }

        if (!_skipRequested && _videoPlayer.isPrepared)
        {
            _overlayCanvas.SetActive(true);
            _videoPlayer.Play();

            float maxPlayDeadline = Time.unscaledTime + (float)clip.length + 1.5f;
            while (!_skipRequested && !_clipEnded && Time.unscaledTime < maxPlayDeadline)
            {
                yield return null;
            }
        }

        RestoreAfterCutscene(prevTimeScale);
        _activeRoutine = null;
    }

    public void SkipCutscene()
    {
        if (!IsPlaying) return;
        _skipRequested = true;
    }

    public void ForceStop()
    {
        if (_activeRoutine != null)
        {
            StopCoroutine(_activeRoutine);
            _activeRoutine = null;
        }
        if (IsPlaying)
        {
            RestoreAfterCutscene(1f);
        }
    }

    private void RestoreAfterCutscene(float restoreTimeScale)
    {
        if (_videoPlayer != null && _videoPlayer.isPlaying)
        {
            _videoPlayer.Stop();
        }
        if (_overlayCanvas != null)
        {
            _overlayCanvas.SetActive(false);
        }
        if (_cam != null) _cam.ClearCinematicOverride();
        if (GameMusicPlayer.Instance != null) GameMusicPlayer.Instance.SetCutsceneDuck(false, 0.35f);
        Time.timeScale = restoreTimeScale <= 0f ? 1f : restoreTimeScale;
        IsPlaying = false;
        LastEndedUnscaledTime = Time.unscaledTime;
        _skipRequested = false;
        _clipEnded = false;
    }

    void OnAudioFilterRead(float[] data, int channels)
    {
        if (!IsPlaying || voiceGainBoost <= 1.01f) return;
        for (int i = 0; i < data.Length; i++)
        {
            float amplified = data[i] * voiceGainBoost;
            // Soft limiter (tanh approximation) prevents harsh digital clipping
            data[i] = amplified / (1f + Mathf.Abs(amplified) * 0.35f);
        }
    }

    private void OnLoopPointReached(VideoPlayer source)
    {
        _clipEnded = true;
    }

    private void EnsureComponents()
    {
        if (_renderTexture == null)
        {
            _renderTexture = new RenderTexture(1920, 1080, 0, RenderTextureFormat.ARGB32);
            _renderTexture.Create();
        }

        if (_audioSource == null)
        {
            _audioSource = gameObject.GetComponent<AudioSource>();
            if (_audioSource == null) _audioSource = gameObject.AddComponent<AudioSource>();
            _audioSource.playOnAwake = false;
            _audioSource.ignoreListenerPause = true;
            _audioSource.spatialBlend = 0f;
            _audioSource.priority = 0;
            _audioSource.bypassListenerEffects = true;
            _audioSource.bypassReverbZones = true;
        }

        if (_videoPlayer == null)
        {
            _videoPlayer = gameObject.GetComponent<VideoPlayer>();
            if (_videoPlayer == null) _videoPlayer = gameObject.AddComponent<VideoPlayer>();
            _videoPlayer.playOnAwake = false;
            _videoPlayer.isLooping = false;
            _videoPlayer.waitForFirstFrame = true;
            _videoPlayer.renderMode = VideoRenderMode.RenderTexture;
            _videoPlayer.targetTexture = _renderTexture;
            _videoPlayer.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
            _videoPlayer.audioOutputMode = VideoAudioOutputMode.AudioSource;
            _videoPlayer.SetTargetAudioSource(0, _audioSource);
            _videoPlayer.SetDirectAudioMute(0, false);
            _videoPlayer.loopPointReached += OnLoopPointReached;
        }

        if (_overlayCanvas == null)
        {
            _overlayCanvas = new GameObject("CutsceneOverlayCanvas");
            _overlayCanvas.transform.SetParent(transform, false);

            Canvas canvas = _overlayCanvas.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;

            CanvasScaler scaler = _overlayCanvas.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            GameObject bgObj = new GameObject("BlackBackdrop");
            bgObj.transform.SetParent(_overlayCanvas.transform, false);
            RectTransform bgRt = bgObj.AddComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            Image bgImg = bgObj.AddComponent<Image>();
            bgImg.color = Color.black;
            bgImg.raycastTarget = true;

            GameObject vidObj = new GameObject("VideoSurface");
            vidObj.transform.SetParent(_overlayCanvas.transform, false);
            RectTransform vidRt = vidObj.AddComponent<RectTransform>();
            vidRt.anchorMin = Vector2.zero;
            vidRt.anchorMax = Vector2.one;
            vidRt.offsetMin = Vector2.zero;
            vidRt.offsetMax = Vector2.zero;
            _videoSurface = vidObj.AddComponent<RawImage>();
            _videoSurface.texture = _renderTexture;
            _videoSurface.raycastTarget = false;

            GameObject hintObj = new GameObject("SkipHint");
            hintObj.transform.SetParent(_overlayCanvas.transform, false);
            RectTransform hintRt = hintObj.AddComponent<RectTransform>();
            hintRt.anchorMin = new Vector2(1f, 0f);
            hintRt.anchorMax = new Vector2(1f, 0f);
            hintRt.pivot = new Vector2(1f, 0f);
            hintRt.anchoredPosition = new Vector2(-36f, 28f);
            hintRt.sizeDelta = new Vector2(380f, 40f);

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Font.CreateDynamicFontFromOSFont("Arial", 18);
            _skipHintText = hintObj.AddComponent<Text>();
            _skipHintText.font = font;
            _skipHintText.fontSize = 18;
            _skipHintText.fontStyle = FontStyle.Bold;
            _skipHintText.alignment = TextAnchor.MiddleRight;
            _skipHintText.color = new Color(1f, 1f, 1f, 0.85f);
            _skipHintText.text = "PRESS [SPACE] OR [ESC] TO SKIP";
            _skipHintText.raycastTarget = false;

            Outline outline = hintObj.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            _overlayCanvas.SetActive(false);
        }
    }
}
