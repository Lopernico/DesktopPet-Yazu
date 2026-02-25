using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace DesktopCompanion.Audio;

/// <summary>
/// Captures system audio via WASAPI loopback and computes a simple FFT to provide
/// band levels (bass/mid/treble/total).
/// </summary>
public sealed class AudioSpectrumMonitor : IDisposable
{
    private readonly WasapiLoopbackCapture? _capture;
    private readonly int _fftSize = 2048; // power of two
    private readonly float[] _buffer;
    private int _bufferPos;
    private readonly object _lock = new();
    private bool _disposed;

    public event Action<float, float, float, float>? SpectralLevels; // bass, mid, treble, total

    public AudioSpectrumMonitor()
    {
        _buffer = new float[_fftSize];
        try
        {
            _capture = new WasapiLoopbackCapture();
            _capture.DataAvailable += OnDataAvailable;
            _capture.StartRecording();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Spectrum monitor init failed: {ex.Message}");
        }
    }

    private void OnDataAvailable(object? sender, WaveInEventArgs e)
    {
        if (_disposed || e.Buffer == null) return;

        var fmt = _capture?.WaveFormat;
        if (fmt == null) return;

        int bytesPerSample = fmt.BitsPerSample / 8;
        int sampleCount = e.BytesRecorded / bytesPerSample / fmt.Channels;
        // convert bytes to float samples (mono)
        for (int i = 0; i < sampleCount; i++)
        {
            float sample = 0f;
            for (int ch = 0; ch < fmt.Channels; ch++)
            {
                int idx = (i * fmt.Channels + ch) * bytesPerSample;
                if (fmt.BitsPerSample == 16)
                {
                    short s = BitConverter.ToInt16(e.Buffer, idx);
                    sample += s / 32768f;
                }
                else if (fmt.BitsPerSample == 32 && fmt.Encoding == WaveFormatEncoding.IeeeFloat)
                {
                    sample += BitConverter.ToSingle(e.Buffer, idx);
                }
                else if (fmt.BitsPerSample == 32)
                {
                    int s = BitConverter.ToInt32(e.Buffer, idx);
                    sample += s / (float)Int32.MaxValue;
                }
            }
            sample /= fmt.Channels;

            // push into circular buffer
            lock (_lock)
            {
                _buffer[_bufferPos++] = sample;
                if (_bufferPos >= _fftSize)
                {
                    // copy and run FFT on thread-pool to avoid blocking audio
                    var copy = new float[_fftSize];
                    Array.Copy(_buffer, copy, _fftSize);
                    _bufferPos = 0;
                    System.Threading.ThreadPool.QueueUserWorkItem(_ => ProcessFft(copy, fmt.SampleRate));
                }
            }
        }
    }

    private void ProcessFft(float[] samples, int sampleRate)
    {
        try
        {
            // Apply Hann window and create complex array
            var complex = new Complex[_fftSize];
            for (int i = 0; i < _fftSize; i++)
            {
                double w = 0.5 * (1 - Math.Cos(2 * Math.PI * i / (_fftSize - 1)));
                complex[i] = new Complex(samples[i] * w, 0);
            }

            FFT(complex);

            // magnitudes
            double[] mags = new double[_fftSize / 2];
            for (int i = 0; i < mags.Length; i++) mags[i] = complex[i].Magnitude;

            double freqResolution = sampleRate / (double)_fftSize;

            double bass = SumRange(mags, 20, 250, freqResolution);
            double mid = SumRange(mags, 250, 4000, freqResolution);
            double treble = SumRange(mags, 4000, 16000, freqResolution);
            double total = bass + mid + treble;

            // normalize
            double max = Math.Max(1e-6, mags.Max());
            float fbass = (float)Math.Min(1.0, bass / (max * 20));
            float fmid = (float)Math.Min(1.0, mid / (max * 20));
            float ftreb = (float)Math.Min(1.0, treble / (max * 20));
            float ftotal = (float)Math.Min(1.0, total / (max * 30));

            SpectralLevels?.Invoke(fbass, fmid, ftreb, ftotal);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"FFT processing failed: {ex.Message}");
        }
    }

    private static double SumRange(double[] mags, double lowHz, double highHz, double freqResolution)
    {
        int start = (int)Math.Floor(lowHz / freqResolution);
        int end = (int)Math.Ceiling(highHz / freqResolution);
        start = Math.Max(0, start);
        end = Math.Min(mags.Length - 1, end);
        double sum = 0;
        for (int i = start; i <= end; i++) sum += mags[i];
        return sum;
    }

    // In-place Cooley-Tukey FFT (radix-2)
    private static void FFT(Complex[] buffer)
    {
        int n = buffer.Length;
        int bits = (int)Math.Log(n, 2);
        for (int j = 1, i = 0; j < n - 1; j++)
        {
            int bit = n >> 1;
            for (; i >= bit; bit >>= 1) i -= bit;
            i += bit;
            if (j < i) (buffer[j], buffer[i]) = (buffer[i], buffer[j]);
        }

        for (int len = 2; len <= n; len <<= 1)
        {
            double ang = -2 * Math.PI / len;
            Complex wlen = new Complex(Math.Cos(ang), Math.Sin(ang));
            for (int i = 0; i < n; i += len)
            {
                Complex w = Complex.One;
                for (int j = 0; j < len / 2; j++)
                {
                    Complex u = buffer[i + j];
                    Complex v = buffer[i + j + len / 2] * w;
                    buffer[i + j] = u + v;
                    buffer[i + j + len / 2] = u - v;
                    w *= wlen;
                }
            }
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        try { _capture?.StopRecording(); } catch { }
        _capture?.Dispose();
        _disposed = true;
    }
}
