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

        bool paused = !LevelManager.Instance.IsPlaying;
        if (paused != _paused)
        {
            _paused = paused;
            _aimA.Reset();
            _aimB.Reset();
        }
        if (paused) return;

        if (LevelManager.Instance.IsAlive(EnemyRoute.A))
            _aimA.Poll("left", "right", _launcher.AdjustHorizontal, _launcher.StartCycle);
        if (LevelManager.Instance.IsAlive(EnemyRoute.B))
            _aimB.Poll("down", "up", _launcher.AdjustVertical, _launcher.StartCycle);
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

        public void Poll(string negative, string positive, Action<int> adjust, Action start)
        {
            int available = _input.SamplesSince(_position);
            while (available >= ChunkSize)
            {
                if (!_input.ReadMono(_samples, _position)) return;

                _position = (_position + ChunkSize) % _input.Clip.samples;
                available -= ChunkSize;
                ConvertToPcm(_samples, _pcm);
                if (!_recognizer.AcceptWaveform(_pcm, ChunkSize)) continue;

                string word = ParseText(_recognizer.Result());
                if (word == "start") start();
                else if (word == negative) adjust(-1);
                else if (word == positive) adjust(1);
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
