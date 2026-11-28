using System;
using UnityEngine;

public class MicCaptureManager : MonoBehaviour
{
    public static MicCaptureManager Instance { get; private set; }

    [SerializeField] int sampleRate = 16000;
    [SerializeField] int bufferLengthSec = 30;

    public Input PlayerA { get; private set; }
    public Input PlayerB { get; private set; }
    public bool HasPair => PlayerA != null && PlayerB != null;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public bool TryStartPair(string deviceA, string deviceB, out string error)
    {
        if (string.IsNullOrWhiteSpace(deviceA) || string.IsNullOrWhiteSpace(deviceB) || deviceA == deviceB)
        {
            error = "Choose two different microphones.";
            return false;
        }

        StopCapture();
        try
        {
            PlayerA = StartInput(deviceA);
            PlayerB = StartInput(deviceB);
            error = null;
            return true;
        }
        catch (Exception ex)
        {
            StopCapture();
            error = ex.Message;
            return false;
        }
    }

    Input StartInput(string device)
    {
        var clip = Microphone.Start(device, true, bufferLengthSec, sampleRate);
        if (clip == null)
            throw new InvalidOperationException($"Could not start {device}. Check its connection and microphone permission.");

        return new Input(device, clip);
    }

    public void StopCapture()
    {
        PlayerA?.Dispose();
        PlayerB?.Dispose();
        PlayerA = null;
        PlayerB = null;
    }

    void OnDestroy()
    {
        if (Instance != this) return;

        StopCapture();
        Instance = null;
    }

    public sealed class Input : IDisposable
    {
        public string Device { get; }
        public AudioClip Clip { get; }
        public int SampleRate => Clip.frequency;
        public int Position => Mathf.Max(0, Microphone.GetPosition(Device));

        float[] _interleaved;

        public Input(string device, AudioClip clip)
        {
            Device = device;
            Clip = clip;
        }

        public int SamplesSince(int position)
        {
            int length = Position - position;
            return length < 0 ? length + Clip.samples : length;
        }

        public bool ReadMono(float[] samples, int position)
        {
            if (Clip.channels == 1) return Clip.GetData(samples, position);

            int size = samples.Length * Clip.channels;
            if (_interleaved == null || _interleaved.Length != size)
                _interleaved = new float[size];

            if (!Clip.GetData(_interleaved, position)) return false;

            for (int i = 0; i < samples.Length; i++)
            {
                float sum = 0f;
                for (int channel = 0; channel < Clip.channels; channel++)
                    sum += _interleaved[i * Clip.channels + channel];

                samples[i] = sum / Clip.channels;
            }
            return true;
        }

        public void Dispose()
        {
            Microphone.End(Device);
            UnityEngine.Object.Destroy(Clip);
        }
    }
}
