using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace DesktopCompanion.Animation;

/// <summary>
/// Handles sprite animation safely. 
/// - Pre-loads all frames once
/// - Caps frame rate
/// - No dynamic bitmap spawning
/// - Stops timer when idle
/// </summary>
public sealed class SpriteAnimator : IDisposable
{
    private readonly Image _image;
    private readonly DispatcherTimer _timer;
    private DispatcherTimer? _alternateTimer;
    private List<BitmapImage> _frames = new();
    private List<BitmapImage>? _alternateFrames; // For talking mouth effect
    private int _frameIndex;
    private string _currentPath = "";
    private bool _disposed;
    private bool _isAlternating;

    // Configuration
    private const int MaxFramesPerAnimation = 100; // Safety limit
    private int _frameIntervalMs = 120;
    private int _alternateIntervalMs = 150;

    public SpriteAnimator(Image image)
    {
        _image = image ?? throw new ArgumentNullException(nameof(image));

        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(_frameIntervalMs)
        };
        _timer.Tick += NextFrame;
    }

    /// <summary>
    /// Set frame rate for normal animations (milliseconds).
    /// </summary>
    public void SetFrameRate(int intervalMs)
    {
        _frameIntervalMs = Math.Max(10, intervalMs);
        if (!_isAlternating)
        {
            _timer.Interval = TimeSpan.FromMilliseconds(_frameIntervalMs);
        }
    }

    /// <summary>
    /// Set frame rate for talking/alternating animations (milliseconds).
    /// </summary>
    public void SetAlternateRate(int intervalMs)
    {
        _alternateIntervalMs = Math.Max(10, intervalMs);
    }

    /// <summary>
    /// Play animation from folder. Safe to call repeatedly.
    /// </summary>
    public void Play(string folderPath)
    {
        if (_disposed) return;
        if (_currentPath == folderPath && !_isAlternating) return; // Already playing this

        StopAlternating();

        try
        {
            var newFrames = LoadFrames(folderPath);

            if (newFrames.Count > 0)
            {
                _frames = newFrames;
                _frameIndex = 0;
                _currentPath = folderPath;
                _image.Source = _frames[0];
                _timer.Start();
            }
            else
            {
                _timer.Stop();
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Play animation failed: {ex.Message}");
            _timer.Stop();
        }
    }

    /// <summary>
    /// Play talking animation - alternates between mouth closed and open frames rapidly.
    /// </summary>
    public void PlayTalkingAnimation(string mouthClosedPath, string mouthOpenPath, int durationMs = 500)
    {
        if (_disposed) return;

        try
        {
            var closedFrames = LoadFrames(mouthClosedPath);
            var openFrames = LoadFrames(mouthOpenPath);

            if (closedFrames.Count == 0 || openFrames.Count == 0)
            {
                return;
            }

            _frames = closedFrames;
            _alternateFrames = openFrames;
            _frameIndex = 0;
            _currentPath = "talking";
            _timer.Stop();

            // Start alternating
            _isAlternating = true;
            _alternateTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(_alternateIntervalMs)
            };
            _alternateTimer.Tick += (_, _) =>
            {
                if (_image.Dispatcher.Thread == System.Threading.Thread.CurrentThread)
                {
                    // Toggle between mouth closed and open
                    if (_image.Source == _frames.FirstOrDefault())
                    {
                        _image.Source = _alternateFrames[_frameIndex % _alternateFrames.Count];
                    }
                    else
                    {
                        _frameIndex = (_frameIndex + 1) % _frames.Count;
                        _image.Source = _frames[_frameIndex];
                    }
                }
            };
            _alternateTimer.Start();

            if (durationMs > 0)
            {
                // Stop after duration
                var stopTimer = new DispatcherTimer
                {
                    Interval = TimeSpan.FromMilliseconds(durationMs)
                };
                stopTimer.Tick += (_, _) =>
                {
                    StopAlternating();
                    stopTimer.Stop();
                };
                stopTimer.Start();
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Play talking animation failed: {ex.Message}");
        }
    }

    /// <summary>
    /// Stop alternating animation and return to normal.
    /// </summary>
    private void StopAlternating()
    {
        if (_isAlternating)
        {
            _isAlternating = false;
            _alternateTimer?.Stop();
            _alternateTimer?.Dispatcher.Invoke(() => _alternateTimer.Stop());
            _alternateFrames?.Clear();
            _timer.Interval = TimeSpan.FromMilliseconds(_frameIntervalMs);
        }
    }

    /// <summary>
    /// Display a single frame from a folder or file (first frame) and stop animation.
    /// </summary>
    public void PlaySingleFrame(string path)
    {
        if (_disposed) return;
        StopAlternating();
        try
        {
            var frames = LoadFrames(path);
            if (frames.Count > 0)
            {
                _frames = frames;
                _frameIndex = 0;
                _currentPath = path;
                _timer.Stop();
                _image.Source = _frames[0];
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Play single frame failed: {ex.Message}");
        }
    }

    /// <summary>
    /// Stop animation and clear memory.
    /// </summary>
    public void Stop()
    {
        _timer.Stop();
        _frames.Clear();
        _currentPath = "";
        _frameIndex = 0;
    }

    private void NextFrame(object? sender, EventArgs e)
    {
        if (_frames.Count == 0 || _isAlternating)
        {
            if (_frames.Count == 0)
                _timer.Stop();
            return;
        }

        _frameIndex = (_frameIndex + 1) % _frames.Count;
        _image.Source = _frames[_frameIndex];
    }

    private static List<BitmapImage> LoadFrames(string path)
    {
        try
        {
            var files = new List<string>();

            if (File.Exists(path))
            {
                files.Add(path);
            }
            else if (Directory.Exists(path))
            {
                files.AddRange(Directory.GetFiles(path, "*.png"));
            }
            else
            {
                return new();
            }

            var frames = files
                .OrderBy(f => f)
                .Take(MaxFramesPerAnimation)
                .Select(LoadBitmapImage)
                .Where(b => b != null)
                .Cast<BitmapImage>()
                .ToList();

            return frames;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Load frames failed: {ex.Message}");
            return new();
        }
    }

    private static BitmapImage? LoadBitmapImage(string filePath)
    {
        try
        {
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.UriSource = new Uri(Path.GetFullPath(filePath));
            bmp.EndInit();
            bmp.Freeze(); // Prevents memory leaks
            return bmp;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Load bitmap failed: {ex.Message}");
            return null;
        }
    }

    public void Dispose()
    {
        if (_disposed) return;

        _timer.Stop();
        _alternateTimer?.Stop();
        _frames.Clear();
        _alternateFrames?.Clear();
        _disposed = true;
    }
}
