using System.Collections;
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

    [Header("Opening")]
    [SerializeField, Min(0)] int countdownTime = 3;
    [SerializeField, Min(0f)] float firstWaveDelay = 5f;
    [SerializeField] TextMeshProUGUI resultUI;

    public bool CanAcceptInput => IsPlaying && !_countingDown;

    public int HealthA { get; private set; }
    public int HealthB { get; private set; }
    public bool IsPaused { get; private set; }
    bool _countingDown;
    bool _finished;
    TextMeshProUGUI _statusUI;
    float _openingUntil;
    string _recognizedWord;
    float _recognizedUntil;

    bool IsDefeated => HealthA == 0 && HealthB == 0;
    public bool IsPlaying => !IsPaused && !_finished;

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
        _countingDown = countdownTime > 0;
        CreateStatusUI();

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
        StartCoroutine(OpenLevel());
    }

    IEnumerator OpenLevel()
    {
        _openingUntil = Time.time + countdownTime;
        while (Time.time < _openingUntil)
            yield return null;

        _countingDown = false;
        _openingUntil = Time.time + firstWaveDelay;
        enemyManager.BeginWaves(firstWaveDelay);
    }

    void CreateStatusUI()
    {
        var status = new GameObject("Gameplay Status", typeof(RectTransform));
        status.transform.SetParent(healthUI.canvas.transform, false);
        var rect = (RectTransform)status.transform;
        rect.anchorMin = new Vector2(0f, 0.15f);
        rect.anchorMax = new Vector2(1f, 0.15f);
        rect.sizeDelta = new Vector2(0f, 100f);
        _statusUI = status.AddComponent<TextMeshProUGUI>();
        _statusUI.font = healthUI.font;
        _statusUI.fontSize = 28f;
        _statusUI.alignment = TextAlignmentOptions.Center;
        _statusUI.raycastTarget = false;
    }

    public void ShowRecognizedInput(EnemyRoute player, string word)
    {
        _recognizedWord = $"{player}: {word}";
        _recognizedUntil = Time.time + 1.25f;
    }

    void LateUpdate()
    {
        if (_launcher == null || _statusUI == null) return;

        string status = _launcher.StatusText;
        if (Time.time < _openingUntil)
        {
            int seconds = Mathf.CeilToInt(_openingUntil - Time.time);
            string opening = _countingDown ? seconds.ToString() : $"Prepare  {seconds}";
            status = string.IsNullOrEmpty(status) ? opening : $"{opening}\n{status}";
        }
        if (Time.time < _recognizedUntil)
            status = string.IsNullOrEmpty(status) ? _recognizedWord : $"{status}\n{_recognizedWord}";

        _statusUI.text = IsPlaying ? status : "";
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

        if (IsDefeated) FinishLevel();
    }

    public void FinishLevel()
    {
        if (_finished) return;
        _finished = true;

        if (resultUI != null)
        {
            resultUI.text = IsDefeated ? "Defeat" :
                HealthA == 0 || HealthB == 0 ? "One Lost" :
                HealthA < startingHealth || HealthB < startingHealth ? "Injured" : "Perfect";
        }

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
        if (_finished) return;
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
