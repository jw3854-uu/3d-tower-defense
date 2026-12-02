using System;
using System.IO;
using UnityEngine;
using Vosk;

public class VoskRecognitionManager : MonoBehaviour
{
    public const string ModelFolder = "vosk-model-small-en-us-0.15";
    static string ModelPath => Path.Combine(Application.streamingAssetsPath, ModelFolder);
    public static bool ModelAvailable => File.Exists(Path.Combine(ModelPath, "am", "final.mdl"));

    // Keep the opposite directions as alternatives so Vosk can distinguish them
    // from the allowed words. Both players can start the machine.
    const string CommandGrammar = "[\"start\",\"left\",\"right\",\"up\",\"down\",\"[unk]\"]";

    Model _model;
    CommandInput _aimA;
    CommandInput _aimB;
    LaunchManager _launcher;
    bool _paused;
    bool _acceptedInput;

    [Serializable]
    class RecognitionResult
    {
        public string text;
    }

    public void Initialize(MicCaptureManager microphones, LaunchManager launcher)
    {
        _launcher = launcher;

        try
        {
            Vosk.Vosk.SetLogLevel(-1);
            _model = new Model(ModelPath);
            _aimA = new CommandInput(_model, microphones.PlayerA);
            _aimB = new CommandInput(_model, microphones.PlayerB);
        }
        catch (Exception ex)
        {
            ReleaseModel();
            Debug.LogError($"[Vosk] Could not start the game recognizers: {ex.Message}", this);
        }
    }

    void Update()
    {
        if (_model == null) return;

        var level = LevelManager.Instance;
        bool paused = !level.IsPlaying;
        bool clearBufferedAudio = level.CanAcceptInput && !_acceptedInput;
        if (paused != _paused || clearBufferedAudio)
        {
            _aimA.Reset();
            _aimB.Reset();
        }
        _paused = paused;
        _acceptedInput = level.CanAcceptInput;
        if (paused) return;

        _aimA.Poll(word => HandleInput(EnemyRoute.A, word));
        _aimB.Poll(word => HandleInput(EnemyRoute.B, word));
    }

    void HandleInput(EnemyRoute player, string word)
    {
        if (word != "start" && word != "left" && word != "right" && word != "up" && word != "down")
            return;

        var level = LevelManager.Instance;
        level.ShowRecognizedInput(player, word);
        if (!level.CanAcceptInput || !level.IsAlive(player)) return;

        if (word == "start") _launcher.StartCycle();
        else if (player == EnemyRoute.A && word == "left") _launcher.AdjustHorizontal(-1);
        else if (player == EnemyRoute.A && word == "right") _launcher.AdjustHorizontal(1);
        else if (player == EnemyRoute.B && word == "down") _launcher.AdjustVertical(-1);
        else if (player == EnemyRoute.B && word == "up") _launcher.AdjustVertical(1);
    }

    void OnDestroy() => ReleaseModel();

    void ReleaseModel()
    {
        _aimA?.Dispose();
        _aimB?.Dispose();
        _model?.Dispose();
        _aimA = null;
        _aimB = null;
        _model = null;
    }

    static void ConvertToPcm(float[] samples, short[] pcm)
    {
        for (int i = 0; i < samples.Length; i++)
            pcm[i] = (short)(Mathf.Clamp(samples[i], -1f, 1f) * short.MaxValue);
    }

    static string ParseText(string json) => JsonUtility.FromJson<RecognitionResult>(json)?.text;

    sealed class CommandInput : IDisposable
    {
        const int ChunkSize = 1024;
        readonly float[] _samples = new float[ChunkSize];
        readonly short[] _pcm = new short[ChunkSize];
        readonly MicCaptureManager.Input _input;
        readonly VoskRecognizer _recognizer;
        int _position;

        public CommandInput(Model model, MicCaptureManager.Input input)
        {
            _input = input;
            _recognizer = new VoskRecognizer(model, input.SampleRate, CommandGrammar);
            _position = input.Position;
        }

        public void Poll(Action<string> recognized)
        {
            int available = _input.SamplesSince(_position);
            while (available >= ChunkSize)
            {
                if (!_input.ReadMono(_samples, _position)) return;

                _position = (_position + ChunkSize) % _input.Clip.samples;
                available -= ChunkSize;
                ConvertToPcm(_samples, _pcm);
                if (!_recognizer.AcceptWaveform(_pcm, ChunkSize)) continue;

                recognized(ParseText(_recognizer.Result()));
            }
        }

        public void Reset()
        {
            _recognizer.Reset();
            _position = _input.Position;
        }

        public void Dispose() => _recognizer.Dispose();
    }
}
