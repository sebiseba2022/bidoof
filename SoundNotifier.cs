using System;
using System.IO;
using System.Media;
using System.Threading;
using System.Threading.Tasks;

namespace Bidoof;

internal sealed class SoundNotifier : IDisposable
{
    private const int SampleRate = 44100;
    private const double DurationSeconds = 3.0;
    private static readonly TimeSpan DebounceWindow = TimeSpan.FromSeconds(2.5);

    private readonly byte[] _defaultWavBytes;
    private readonly string _customWavPath;
    private readonly object _sync = new();
    private DateTime _lastPlayedUtc = DateTime.MinValue;
    private bool _disposed;

    public SoundNotifier()
    {
        _defaultWavBytes = BuildThreeSecondChimeWav();
        _customWavPath = Path.Combine(AppContext.BaseDirectory, "sound.wav");
    }

    public void PlayAsync(bool ignoreDebounce = false)
    {
        lock (_sync)
        {
            if (_disposed)
            {
                return;
            }

            DateTime now = DateTime.UtcNow;
            if (!ignoreDebounce && (now - _lastPlayedUtc) < DebounceWindow)
            {
                return;
            }

            _lastPlayedUtc = now;
        }

        Task.Run(() =>
        {
            try
            {
                if (File.Exists(_customWavPath))
                {
                    using var player = new SoundPlayer(_customWavPath);
                    player.PlaySync();
                }
                else
                {
                    using var stream = new MemoryStream(_defaultWavBytes, writable: false);
                    using var player = new SoundPlayer(stream);
                    player.PlaySync();
                }
            }
            catch
            {
                // Ignore audio playback errors if no audio device is available.
            }
        });
    }

    /// <summary>
    /// Synthesizes a pleasant, clear 3.0-second harmonic chime (16-bit PCM mono WAV).
    /// Two gentle ascending arpeggio phrases (C5-E5-G5-C6) with warm resonance so it
    /// is unmistakably audible for 3 full seconds without being harsh.
    /// </summary>
    private static byte[] BuildThreeSecondChimeWav()
    {
        int totalSamples = (int)(SampleRate * DurationSeconds);
        short[] samples = new short[totalSamples];

        // (startTimeSec, durationSec, frequencyHz, amplitude)
        (double Start, double Length, double Freq, double Amp)[] notes =
        {
            // First chime phrase (0.00s - 1.50s)
            (0.00, 0.90, 523.25, 0.28), // C5
            (0.18, 0.95, 659.25, 0.28), // E5
            (0.36, 1.05, 783.99, 0.30), // G5
            (0.54, 1.25, 1046.50, 0.32), // C6

            // Second confirmation phrase (1.35s - 3.00s)
            (1.35, 1.15, 659.25, 0.24), // E5
            (1.55, 1.25, 783.99, 0.26), // G5
            (1.75, 1.25, 1046.50, 0.32), // C6
            (1.75, 1.25, 523.25, 0.16), // C5 warm undertone
        };

        for (int i = 0; i < totalSamples; i++)
        {
            double t = (double)i / SampleRate;
            double value = 0.0;

            foreach (var note in notes)
            {
                double localT = t - note.Start;
                if (localT < 0.0 || localT > note.Length)
                {
                    continue;
                }

                // Smooth 12ms attack + exponential decay + smooth fade out at end of note
                double attack = Math.Min(1.0, localT / 0.012);
                double decay = Math.Exp(-3.2 * localT);
                double tailFade = Math.Min(1.0, (note.Length - localT) / 0.08);
                double env = attack * decay * tailFade;

                double fundamental = Math.Sin(2.0 * Math.PI * note.Freq * localT);
                double overtone2 = 0.25 * Math.Sin(2.0 * Math.PI * note.Freq * 2.0 * localT) * Math.Exp(-5.0 * localT);
                double overtone3 = 0.10 * Math.Sin(2.0 * Math.PI * note.Freq * 3.0 * localT) * Math.Exp(-7.0 * localT);

                value += note.Amp * env * (fundamental + overtone2 + overtone3);
            }

            // Global smooth fade-out in final 120ms to guarantee zero click
            double endFade = Math.Min(1.0, (DurationSeconds - t) / 0.12);
            value *= endFade;

            // Soft clip
            value = Math.Tanh(value);
            samples[i] = (short)(value * short.MaxValue * 0.90);
        }

        return EncodePcm16MonoWav(samples, SampleRate);
    }

    private static byte[] EncodePcm16MonoWav(short[] samples, int sampleRate)
    {
        int dataSize = samples.Length * sizeof(short);
        using var ms = new MemoryStream(44 + dataSize);
        using var writer = new BinaryWriter(ms);

        // RIFF header
        writer.Write("RIFF"u8);
        writer.Write(36 + dataSize);
        writer.Write("WAVE"u8);

        // fmt chunk
        writer.Write("fmt "u8);
        writer.Write(16); // PCM chunk size
        writer.Write((short)1); // AudioFormat = PCM
        writer.Write((short)1); // NumChannels = Mono
        writer.Write(sampleRate);
        writer.Write(sampleRate * sizeof(short)); // ByteRate
        writer.Write((short)sizeof(short)); // BlockAlign
        writer.Write((short)16); // BitsPerSample

        // data chunk
        writer.Write("data"u8);
        writer.Write(dataSize);
        foreach (short sample in samples)
        {
            writer.Write(sample);
        }

        return ms.ToArray();
    }

    public void Dispose()
    {
        lock (_sync)
        {
            _disposed = true;
        }
    }
}
