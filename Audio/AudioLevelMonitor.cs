using System;
using System.Threading;
using NAudio.CoreAudioApi;

namespace DesktopCompanion.Audio;

/// <summary>
/// Monitors the system's master audio output level.
/// Safe: runs on a background timer, very low CPU impact.
/// </summary>
public sealed class AudioLevelMonitor : IDisposable
{
    private readonly MMDeviceEnumerator? _enumerator;
    private Timer? _timer;
    private bool _disposed;

    public event Action<float>? AudioLevelChanged;

    public AudioLevelMonitor()
    {
        try
        {
            _enumerator = new MMDeviceEnumerator();

            // Poll every 100ms - low CPU impact
            _timer = new Timer(CheckLevel, null, 0, 100);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Audio monitor init failed: {ex.Message}");
        }
    }

    private void CheckLevel(object? state)
    {
        if (_disposed || _enumerator == null) return;

        try
        {
            // Get all active render endpoints and take the maximum peak value so we detect audio
            var devices = _enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active);
            float max = 0f;
            foreach (var dev in devices)
            {
                try
                {
                    var val = dev.AudioMeterInformation.MasterPeakValue;
                    if (val > max) max = val;
                }
                catch { }
                finally
                {
                    dev.Dispose();
                }
            }

            AudioLevelChanged?.Invoke(max);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Audio level check failed: {ex.Message}");
        }
    }

    public void Dispose()
    {
        if (_disposed) return;

        _timer?.Dispose();
        _enumerator?.Dispose();
        _disposed = true;
    }
}
