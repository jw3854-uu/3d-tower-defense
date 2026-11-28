using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class LevelManager : MonoBehaviour
{
    public static LevelManager Instance { get; private set; }

    [Header("Prefabs")]
    [SerializeField] GameObject PlayerAPrefab;
    [SerializeField] GameObject PlayerBPrefab;
    [SerializeField] Transform spawnPointA;
    [SerializeField] Transform spawnPointB;
    [SerializeField] GameObject launcherPrefab;
    [SerializeField] Transform launcherSpawnPoint;
    [SerializeField] EnemyManager enemyManager;
    LaunchManager _launcher;

    [Header("Player Stats")]
    [SerializeField, Min(1)] int startingHealth = 3;

    public int HealthA { get; private set; }
    public int HealthB { get; private set; }
    public bool IsPaused { get; private set; }
    bool IsDefeated => HealthA == 0 && HealthB == 0;
    public bool IsPlaying => !IsPaused && !IsDefeated;

    public bool IsAlive(EnemyRoute route) => (route == EnemyRoute.A ? HealthA : HealthB) > 0;

    [Header("HUD")]
    public TextMeshProUGUI healthUI;

    [Header("Game Over UI")]
    public GameObject gameOverPanel;
    public Button startOverButton;

    [Header("Pause UI")]
    public Button pauseButton;
    public GameObject pausePanel;
    public Button resumeButton;
    public Button quitButton;

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
        HealthA = HealthB = Mathf.Max(1, startingHealth);
        RefreshHealth();

        gameOverPanel.SetActive(false);
        startOverButton.onClick.AddListener(RestartLevel);

        pausePanel.SetActive(false);
        pauseButton.onClick.AddListener(() => SetPaused(true));
        resumeButton.onClick.AddListener(() => SetPaused(false));
        quitButton.onClick.AddListener(BackToLevelMenu);
    }

    void Start()
    {
        Instantiate(PlayerAPrefab, spawnPointA.position, spawnPointA.rotation);
        Instantiate(PlayerBPrefab, spawnPointB.position, spawnPointB.rotation);

        _launcher = Instantiate(launcherPrefab, launcherSpawnPoint.position, launcherSpawnPoint.rotation)
            .GetComponent<LaunchManager>();

        if (!MainMenuController.IsTestMode) InitializeVoice();
        enemyManager.BeginWaves();
    }

    void InitializeVoice()
    {
        var microphones = MicCaptureManager.Instance;
        if (microphones != null && microphones.HasPair)
        {
            var voice = gameObject.AddComponent<VoskRecognitionManager>();
            voice.Initialize(microphones, _launcher);
        }
        else
        {
            Debug.LogWarning("[LevelManager] Start from Menu Main to select the two microphones.");
        }
    }

    void Update()
    {
        if (!MainMenuController.IsTestMode || !IsPlaying) return;

        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (keyboard.aKey.wasPressedThisFrame) _launcher.AdjustHorizontal(-1);
        if (keyboard.dKey.wasPressedThisFrame) _launcher.AdjustHorizontal(1);
        if (keyboard.wKey.wasPressedThisFrame) _launcher.AdjustVertical(1);
        if (keyboard.sKey.wasPressedThisFrame) _launcher.AdjustVertical(-1);
        if (keyboard.spaceKey.wasPressedThisFrame) _launcher.StartCycle();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void EnemyReachedEnd(EnemyRoute route)
    {
        if (!IsAlive(route)) return;

        if (route == EnemyRoute.A) HealthA--;
        else HealthB--;
        RefreshHealth();

        if (!IsDefeated) return;

        enemyManager.StopWaves();
        gameOverPanel.SetActive(true);
        Time.timeScale = 0f;
    }

    void RefreshHealth() => healthUI.text = $"A Life: {HealthA}    B Life: {HealthB}";

    void RestartLevel()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    void SetPaused(bool paused)
    {
        if (IsDefeated) return;
        IsPaused = paused;
        Time.timeScale = paused ? 0f : 1f;
        pausePanel.SetActive(paused);
    }

    void BackToLevelMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("Level Menu");
    }
}
