using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

/// <summary>
/// Manages the fighting-game match flow: 3-second countdown, FIGHT! announcement,
/// round timer, Best-of-N round tracking, round/match victory, victory animation,
/// and clean Rematch / Main Menu transitions.
/// </summary>
public class BattleManager : MonoBehaviour
{
    public enum MatchState { Countdown, Fighting, RoundOver, MatchOver }

    [Header("Match Rules")]
    [SerializeField] private int roundsToWin = 2;
    [SerializeField] private float roundDurationSeconds = 99f;

    [Header("Opening Banner")]
    [SerializeField] private VideoClip openingBannerClip;

    [Header("Participants")]
    [SerializeField] private GameObject gojo;
    [SerializeField] private GameObject sukuna;

    [Header("Audio")]
    [SerializeField] private AudioClip victoryClip;
    [SerializeField] private AudioClip defeatClip;

    private ThirdPersonCamera _cam;
    private AudioSource _uiAudio;

    private CharacterHealth _gojoHealth;
    private CharacterHealth _sukunaHealth;
    private PlayerController _gojoController;
    private PlayerInput _gojoPlayerInput;
    private PlayerCombatInput _gojoInput;
    private MeleeCombat _gojoMelee;
    private CursedTechniqueController _gojoTech;
    private CharacterController _gojoCC;
    private CapsuleCollider _gojoCapsule;
    private NavMeshAgent _gojoAgent;
    private SukunaFollow _gojoFollow;
    private OpponentAbilityAI _gojoAI;
    private Animator _gojoAnim;

    private SukunaFollow _sukunaFollow;
    private SukunaBossController _sukunaBoss;
    private MeleeCombat _sukunaMelee;
    private NavMeshAgent _sukunaAgent;
    private CapsuleCollider _sukunaCapsule;
    private CharacterController _sukunaCC;
    private PlayerController _sukunaController;
    private PlayerInput _sukunaPlayerInput;
    private PlayerCombatInput _sukunaInput;
    private Animator _sukunaAnim;

    private bool _playerIsGojo = true;

    private Vector3 _gojoStartPos;
    private Quaternion _gojoStartRot;
    private Vector3 _sukunaStartPos;
    private Quaternion _sukunaStartRot;

    private MatchState _state = MatchState.Countdown;
    private int _currentRound = 1;
    private int _gojoWins;
    private int _sukunaWins;
    private float _roundTimer;
    private string _announcementText = "";
    private string _matchWinnerName = "";
    private Coroutine _flowRoutine;
    private bool _isPaused;

    public MatchState CurrentState => _state;
    public bool IsPaused => _isPaused;
    public int CurrentRound => _currentRound;
    public int RoundsToWin => roundsToWin;
    public int GojoWins => _gojoWins;
    public int SukunaWins => _sukunaWins;
    public float RoundTimerRemaining => _roundTimer;
    public string AnnouncementText => _announcementText;
    public string MatchWinnerName => _matchWinnerName;
    public bool IsPlayerGojo => _playerIsGojo;

    void Awake()
    {
        if (gojo == null) gojo = GameObject.Find("Gojo");
        if (sukuna == null) sukuna = GameObject.Find("Sukuna_ARP");

        if (gojo != null)
        {
            _gojoStartPos = gojo.transform.position;
            _gojoStartRot = gojo.transform.rotation;
            _gojoHealth = gojo.GetComponent<CharacterHealth>();
            _gojoController = gojo.GetComponent<PlayerController>();
            _gojoPlayerInput = gojo.GetComponent<PlayerInput>();
            _gojoInput = gojo.GetComponent<PlayerCombatInput>();
            _gojoMelee = gojo.GetComponent<MeleeCombat>();
            _gojoTech = gojo.GetComponent<CursedTechniqueController>();
            _gojoCC = gojo.GetComponent<CharacterController>();
            _gojoCapsule = gojo.GetComponent<CapsuleCollider>();
            _gojoAgent = gojo.GetComponent<NavMeshAgent>();
            _gojoFollow = gojo.GetComponent<SukunaFollow>();
            _gojoAI = gojo.GetComponent<OpponentAbilityAI>();
            _gojoAnim = gojo.GetComponentInChildren<Animator>();
        }

        if (sukuna != null)
        {
            _sukunaStartPos = sukuna.transform.position;
            _sukunaStartRot = sukuna.transform.rotation;
            _sukunaHealth = sukuna.GetComponent<CharacterHealth>();
            _sukunaFollow = sukuna.GetComponent<SukunaFollow>();
            _sukunaBoss = sukuna.GetComponent<SukunaBossController>();
            _sukunaMelee = sukuna.GetComponent<MeleeCombat>();
            _sukunaAgent = sukuna.GetComponent<NavMeshAgent>();
            _sukunaCapsule = sukuna.GetComponent<CapsuleCollider>();
            _sukunaCC = sukuna.GetComponent<CharacterController>();
            _sukunaController = sukuna.GetComponent<PlayerController>();
            _sukunaPlayerInput = sukuna.GetComponent<PlayerInput>();
            _sukunaInput = sukuna.GetComponent<PlayerCombatInput>();
            _sukunaAnim = sukuna.GetComponentInChildren<Animator>();
        }

        if (GameSessionData.RoundsToWin > 0)
        {
            roundsToWin = GameSessionData.RoundsToWin;
        }
    }

    void Start()
    {
        if (Camera.main != null) _cam = Camera.main.GetComponent<ThirdPersonCamera>();
        _uiAudio = gameObject.AddComponent<AudioSource>();
        _uiAudio.playOnAwake = false;
        GameSettingsManager.ApplyAll();
        ApplyFighterRoles();
        StartNewMatch(playBanner: true);
    }

    public void ApplyFighterRoles()
    {
        _playerIsGojo = GameSessionData.SelectedCharacter == GameSessionData.FighterChoice.GojoSatoru;

        // Configure Gojo
        if (gojo != null)
        {
            if (_gojoAnim != null) _gojoAnim.applyRootMotion = false;
            if (_gojoController != null) _gojoController.AllowFloat = true;
            if (_gojoCC != null) _gojoCC.enabled = _playerIsGojo;
            if (_gojoCapsule != null) _gojoCapsule.enabled = !_playerIsGojo;
            if (_gojoAgent != null) _gojoAgent.enabled = !_playerIsGojo;
            if (_gojoFollow != null)
            {
                _gojoFollow.enabled = !_playerIsGojo;
                _gojoFollow.SetTarget(sukuna != null ? sukuna.transform : null);
            }
            if (_gojoAI != null) _gojoAI.enabled = !_playerIsGojo;
            if (_gojoTech != null)
            {
                _gojoTech.PlayerControlsEnabled = _playerIsGojo;
                _gojoTech.AiTarget = sukuna != null ? sukuna.transform : null;
            }
            if (_gojoPlayerInput != null) _gojoPlayerInput.enabled = _playerIsGojo;
            if (_gojoInput != null) _gojoInput.enabled = _playerIsGojo;
            if (_gojoController != null) _gojoController.enabled = _playerIsGojo;
        }

        // Configure Sukuna
        if (sukuna != null)
        {
            if (_sukunaAnim != null) _sukunaAnim.applyRootMotion = false;
            if (_sukunaController != null) _sukunaController.AllowFloat = false;
            if (_sukunaCC != null) _sukunaCC.enabled = !_playerIsGojo;
            if (_sukunaCapsule != null) _sukunaCapsule.enabled = _playerIsGojo;
            if (_sukunaAgent != null) _sukunaAgent.enabled = _playerIsGojo;
            if (_sukunaFollow != null)
            {
                _sukunaFollow.enabled = _playerIsGojo;
                _sukunaFollow.SetTarget(gojo != null ? gojo.transform : null);
            }
            if (_sukunaBoss != null)
            {
                _sukunaBoss.AiEnabled = _playerIsGojo;
                _sukunaBoss.PlayerControlsEnabled = !_playerIsGojo;
                _sukunaBoss.DebugControlsEnabled = false;
            }
            if (_sukunaPlayerInput != null) _sukunaPlayerInput.enabled = !_playerIsGojo;
            if (_sukunaInput != null) _sukunaInput.enabled = !_playerIsGojo;
            if (_sukunaController != null) _sukunaController.enabled = !_playerIsGojo;
        }

        if (_cam != null)
        {
            Transform playerTf = _playerIsGojo ? gojo?.transform : sukuna?.transform;
            if (playerTf != null) _cam.SetTarget(playerTf);
        }

        CombatUIManager ui = Object.FindAnyObjectByType<CombatUIManager>();
        ui?.ApplyRoleLayout();
    }

    void Update()
    {
        if (CutsceneManager.IsCutsceneActive) return;

        if (_state == MatchState.Fighting && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (Time.unscaledTime - CutsceneManager.LastEndedUnscaledTime > 0.25f)
            {
                TogglePause();
                return;
            }
        }

        if (_isPaused || _state != MatchState.Fighting) return;

        _roundTimer = Mathf.Max(0f, _roundTimer - Time.deltaTime);

        bool gojoDown = _gojoHealth != null && _gojoHealth.IsDefeated;
        bool sukunaDown = _sukunaHealth != null && _sukunaHealth.IsDefeated;

        if (gojoDown || sukunaDown || _roundTimer <= 0f)
        {
            ResolveRound(gojoDown, sukunaDown);
        }
    }

    public void StartNewMatch(bool playBanner = true)
    {
        SetPaused(false);
        _currentRound = 1;
        _gojoWins = 0;
        _sukunaWins = 0;
        _matchWinnerName = "";

        if (_flowRoutine != null) StopCoroutine(_flowRoutine);
        _flowRoutine = StartCoroutine(BeginRoundRoutine(playBanner));
    }

    public void OnRematchClicked()
    {
        StartNewMatch(playBanner: false);
    }

    public void OnMainMenuClicked()
    {
        _isPaused = false;
        CutsceneManager.Instance?.ForceStop();
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        GameSessionData.SelectedCharacter = GameSessionData.FighterChoice.GojoSatoru;
        SceneManager.LoadScene(GameSessionData.SceneMainMenu);
    }

    public void TogglePause() => SetPaused(!_isPaused);

    public void SetPaused(bool paused)
    {
        if (_isPaused == paused) return;
        _isPaused = paused;
        if (paused)
        {
            Time.timeScale = 0f;
            SetCombatEnabled(false);
            if (_cam != null) _cam.enabled = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else
        {
            if (!CutsceneManager.IsCutsceneActive) Time.timeScale = 1f;
            if (_cam != null) _cam.enabled = true;
            if (_state == MatchState.Fighting)
            {
                SetCombatEnabled(true);
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }
    }

    public void OnQuitClicked()
    {
        Time.timeScale = 1f;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private IEnumerator BeginRoundRoutine(bool playBanner)
    {
        ResetArenaAndFighters();
        _state = MatchState.Countdown;
        _roundTimer = roundDurationSeconds;
        SetCombatEnabled(false);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (playBanner && openingBannerClip != null && CutsceneManager.Instance != null)
        {
            _announcementText = "";
            yield return CutsceneManager.Instance.PlayCutsceneRoutine(openingBannerClip, null);
        }
        else
        {
            if (_cam != null && gojo != null && sukuna != null)
            {
                Vector3 mid = (gojo.transform.position + sukuna.transform.position) * 0.5f + Vector3.up * 0.8f;
                Vector3 side = Vector3.Cross((sukuna.transform.position - gojo.transform.position).normalized, Vector3.up);
                _cam.SetCinematicOverride(mid + side * 4.5f + Vector3.up * 0.8f, mid);
            }
            _announcementText = $"GOJO SATORU  VS  RYOMEN SUKUNA\nROUND {_currentRound}";
            yield return new WaitForSeconds(0.9f);
            _cam?.ClearCinematicOverride();
        }

        _announcementText = "FIGHT!";
        _state = MatchState.Fighting;
        SetCombatEnabled(true);

        yield return new WaitForSeconds(0.85f);
        if (_state == MatchState.Fighting)
        {
            _announcementText = "";
        }
    }

    private void ResolveRound(bool gojoDown, bool sukunaDown)
    {
        _state = MatchState.RoundOver;
        SetCombatEnabled(false);

        bool gojoWonRound;
        if (sukunaDown && !gojoDown) gojoWonRound = true;
        else if (gojoDown && !sukunaDown) gojoWonRound = false;
        else
        {
            float gojoPct = _gojoHealth != null ? _gojoHealth.currentHealth / Mathf.Max(1f, _gojoHealth.maxHealth) : 0f;
            float sukPct = _sukunaHealth != null ? _sukunaHealth.currentHealth / Mathf.Max(1f, _sukunaHealth.maxHealth) : 0f;
            gojoWonRound = gojoPct >= sukPct;
        }

        if (gojoWonRound) _gojoWins++;
        else _sukunaWins++;

        if (_gojoWins >= roundsToWin || _sukunaWins >= roundsToWin)
        {
            _state = MatchState.MatchOver;
            bool gojoWonMatch = _gojoWins >= roundsToWin;
            _matchWinnerName = gojoWonMatch ? "GOJO SATORU" : "RYOMEN SUKUNA";
            _announcementText = $"{_matchWinnerName} WINS!";

            Transform winnerTf = gojoWonMatch ? gojo?.transform : sukuna?.transform;
            if (gojoWonMatch) _gojoAnim?.SetTrigger("CastInfinity");
            else _sukunaAnim?.SetTrigger("CastDomain");

            if (_cam != null && winnerTf != null)
            {
                Vector3 lookAt = winnerTf.position + Vector3.up * 0.9f;
                Vector3 camPos = winnerTf.position + winnerTf.forward * 2.6f + winnerTf.right * 0.8f + Vector3.up * 1.3f;
                _cam.SetCinematicOverride(camPos, lookAt);
            }

            bool playerWonMatch = _playerIsGojo ? gojoWonMatch : !gojoWonMatch;
            AudioClip sting = playerWonMatch ? victoryClip : defeatClip;
            if (_uiAudio != null && sting != null) _uiAudio.PlayOneShot(sting, 0.85f);

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else
        {
            string roundWinner = gojoWonRound ? "GOJO SATORU" : "RYOMEN SUKUNA";
            _announcementText = $"{roundWinner} TAKES ROUND {_currentRound}!";
            _currentRound++;
            if (_flowRoutine != null) StopCoroutine(_flowRoutine);
            _flowRoutine = StartCoroutine(NextRoundDelayRoutine());
        }
    }

    private IEnumerator NextRoundDelayRoutine()
    {
        yield return new WaitForSeconds(2.0f);
        _flowRoutine = StartCoroutine(BeginRoundRoutine(playBanner: false));
    }

    public void ResetArenaAndFighters()
    {
        CutsceneManager.Instance?.ForceStop();
        ApplyFighterRoles();
        _cam?.ClearCinematicOverride();
        if (gojo != null)
        {
            if (_gojoCC != null) _gojoCC.enabled = false;
            if (_gojoAgent != null && _gojoAgent.enabled && _gojoAgent.isOnNavMesh)
            {
                _gojoAgent.Warp(_gojoStartPos);
                _gojoAgent.isStopped = false;
            }
            gojo.transform.SetPositionAndRotation(_gojoStartPos, _gojoStartRot);
            if (_gojoCC != null && _playerIsGojo) _gojoCC.enabled = true;
            _gojoHealth?.ResetHealth();
            _gojoTech?.ResetAllCooldowns();
            _gojoInput?.ResetInput();
            _gojoAI?.ResetAI();
            if (_gojoFollow != null) _gojoFollow.IsDomainStunned = false;
        }

        if (sukuna != null)
        {
            if (_sukunaCC != null) _sukunaCC.enabled = false;
            if (_sukunaAgent != null && _sukunaAgent.enabled && _sukunaAgent.isOnNavMesh)
            {
                _sukunaAgent.Warp(_sukunaStartPos);
                _sukunaAgent.isStopped = false;
            }
            sukuna.transform.SetPositionAndRotation(_sukunaStartPos, _sukunaStartRot);
            if (_sukunaCC != null && !_playerIsGojo) _sukunaCC.enabled = true;
            _sukunaHealth?.ResetHealth();
            _sukunaBoss?.ResetAllCooldowns();
            _sukunaInput?.ResetInput();
            if (_sukunaFollow != null) _sukunaFollow.IsDomainStunned = false;
        }

        if (_cam != null)
        {
            Transform playerTf = _playerIsGojo ? gojo?.transform : sukuna?.transform;
            if (playerTf != null) _cam.SetTarget(playerTf);
        }

        CombatUIManager ui = Object.FindAnyObjectByType<CombatUIManager>();
        ui?.ResetDefeatBanner();
    }

    private void SetCombatEnabled(bool enabled)
    {
        if (gojo != null)
        {
            bool gojoAlive = _gojoHealth == null || !_gojoHealth.IsDefeated;
            if (_gojoController != null) _gojoController.enabled = enabled && _playerIsGojo;
            if (_gojoPlayerInput != null) _gojoPlayerInput.enabled = enabled && _playerIsGojo;
            if (_gojoInput != null) _gojoInput.enabled = enabled && _playerIsGojo && gojoAlive;
            if (_gojoMelee != null) _gojoMelee.IsExternallyDisabled = !enabled;
            if (_gojoTech != null)
            {
                _gojoTech.enabled = enabled;
                _gojoTech.PlayerControlsEnabled = enabled && _playerIsGojo;
            }
            if (_gojoFollow != null)
            {
                _gojoFollow.enabled = enabled && !_playerIsGojo;
                _gojoFollow.IsDomainStunned = !enabled;
            }
            if (_gojoAI != null) _gojoAI.enabled = enabled && !_playerIsGojo;
        }

        if (sukuna != null)
        {
            bool sukunaAlive = _sukunaHealth == null || !_sukunaHealth.IsDefeated;
            if (_sukunaController != null) _sukunaController.enabled = enabled && !_playerIsGojo;
            if (_sukunaPlayerInput != null) _sukunaPlayerInput.enabled = enabled && !_playerIsGojo;
            if (_sukunaInput != null) _sukunaInput.enabled = enabled && !_playerIsGojo && sukunaAlive;
            if (_sukunaMelee != null) _sukunaMelee.IsExternallyDisabled = !enabled;
            if (_sukunaFollow != null)
            {
                _sukunaFollow.enabled = enabled && _playerIsGojo;
                _sukunaFollow.IsDomainStunned = !enabled;
            }
            if (_sukunaBoss != null)
            {
                _sukunaBoss.enabled = enabled;
                _sukunaBoss.AiEnabled = enabled && _playerIsGojo;
                _sukunaBoss.PlayerControlsEnabled = enabled && !_playerIsGojo;
                _sukunaBoss.DebugControlsEnabled = false;
            }
        }
    }
}
