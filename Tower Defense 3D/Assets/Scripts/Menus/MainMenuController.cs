using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    [SerializeField] bool testMode;
    [SerializeField] bool showCutscene = true;
    [SerializeField] Button startButton;
    [SerializeField] Button playerAMicButton;
    [SerializeField] Button playerBMicButton;
    [SerializeField] TextMeshProUGUI statusText;

    string[] _devices = Array.Empty<string>();
    string _deviceA;
    string _deviceB;
    bool _showingTestMode;

    public static bool IsTestMode { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSessionMode() => IsTestMode = false;

    void Start()
    {
        startButton.onClick.AddListener(StartGame);
        playerAMicButton.onClick.AddListener(() => ChangeDevice(ref _deviceA));
        playerBMicButton.onClick.AddListener(() => ChangeDevice(ref _deviceB));
        RefreshInputOptions();
    }

    void Update()
    {
        if (_showingTestMode != testMode) RefreshInputOptions();
    }

    void OnApplicationFocus(bool focused)
    {
        if (focused && isActiveAndEnabled) RefreshInputOptions();
    }

    void RefreshInputOptions()
    {
        _showingTestMode = testMode;
        playerAMicButton.gameObject.SetActive(!testMode);
        playerBMicButton.gameObject.SetActive(!testMode);

        if (testMode)
        {
            startButton.interactable = true;
            statusText.text = "Test Mode\nWASD to aim · Space to start";
            return;
        }

        RefreshDevices();
    }

    void RefreshDevices()
    {
        _devices = Microphone.devices.Distinct().ToArray();
        if (!_devices.Contains(_deviceA)) _deviceA = _devices.FirstOrDefault();
        if (!_devices.Contains(_deviceB)) _deviceB = _devices.FirstOrDefault(device => device != _deviceA);
        DrawSelection();
    }

    void ChangeDevice(ref string device)
    {
        RefreshDevices();
        if (_devices.Length == 0) return;

        device = _devices[(Array.IndexOf(_devices, device) + 1) % _devices.Length];
        DrawSelection();
    }

    void DrawSelection()
    {
        playerAMicButton.GetComponentInChildren<TMP_Text>().text = $"A · Left / Right\n{_deviceA ?? "No microphone"}";
        playerBMicButton.GetComponentInChildren<TMP_Text>().text = $"B · Up / Down\n{_deviceB ?? "No microphone"}";
        startButton.interactable = _devices.Length >= 2 && _deviceA != _deviceB;

        if (_devices.Length < 2)
            statusText.text = "Connect two separate microphones, then return to this window.";
        else if (_deviceA == _deviceB)
            statusText.text = "Choose a different microphone for each player.";
        else
            statusText.text = "Click a microphone to switch devices.";
    }

    void StartGame()
    {
        if (testMode)
        {
            IsTestMode = true;
            MicCaptureManager.Instance?.StopCapture();
            LoadGameScene();
            return;
        }

        RefreshDevices();
        if (!startButton.interactable) return;

        if (!VoskRecognitionManager.ModelAvailable)
        {
            statusText.text = $"Missing the Vosk model in StreamingAssets/{VoskRecognitionManager.ModelFolder}.";
            return;
        }

        if (!MicCaptureManager.Instance.TryStartPair(_deviceA, _deviceB, out string error))
        {
            statusText.text = error;
            return;
        }

        IsTestMode = false;
        LoadGameScene();
    }

    void LoadGameScene() => SceneManager.LoadScene(showCutscene ? "Cutscene" : "Level1 New");
}
