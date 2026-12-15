using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Persistent background music manager that switches between Menu BGM and Battle BGM
/// while respecting GameSettingsManager volume settings.
/// </summary>
public class GameMusicPlayer : MonoBehaviour
{
    public static GameMusicPlayer Instance { get; private set; }

    [SerializeField] private AudioClip menuBgm;
    [SerializeField] private AudioClip battleBgm;

    private AudioSource _source;
    private float _duckMultiplier = 1f;
    private Coroutine _duckRoutine;

    public float CurrentDuckMultiplier => _duckMultiplier;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        _source = GetComponent<AudioSource>();
        if (_source == null) _source = gameObject.AddComponent<AudioSource>();
        _source.loop = true;
        _source.playOnAwake = false;

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void Start()
    {
        UpdateTrackForScene(SceneManager.GetActiveScene().name);
        ApplyVolume();
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Instance = null;
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        UpdateTrackForScene(scene.name);
        ApplyVolume();
    }

    public void ApplyVolume()
    {
        if (_source != null)
        {
            float baseVol = GameSettingsManager.MasterVolume * GameSettingsManager.MusicVolume * 0.45f;
            _source.volume = baseVol * _duckMultiplier;
        }
    }

    public void SetCutsceneDuck(bool ducked, float fadeDuration = 0.25f)
    {
        if (this == null || !isActiveAndEnabled) return;
        float targetMultiplier = ducked ? 0.15f : 1.0f;
        if (_duckRoutine != null) StopCoroutine(_duckRoutine);
        _duckRoutine = StartCoroutine(FadeDuckRoutine(targetMultiplier, Mathf.Max(0.05f, fadeDuration)));
    }

    private System.Collections.IEnumerator FadeDuckRoutine(float targetMultiplier, float duration)
    {
        float start = _duckMultiplier;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            _duckMultiplier = Mathf.Lerp(start, targetMultiplier, Mathf.Clamp01(elapsed / duration));
            ApplyVolume();
            yield return null;
        }
        _duckMultiplier = targetMultiplier;
        ApplyVolume();
        _duckRoutine = null;
    }

    private void UpdateTrackForScene(string sceneName)
    {
        if (_source == null) return;
        AudioClip target = (sceneName == GameSessionData.SceneBattleArena || sceneName == "GojoSukunaArena")
            ? battleBgm
            : menuBgm;

        if (target != null && _source.clip != target)
        {
            _source.clip = target;
            _source.Play();
        }
    }
}
