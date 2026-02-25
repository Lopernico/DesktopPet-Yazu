using System;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Threading;
using DesktopCompanion.Animation;
using DesktopCompanion.Audio;
using DesktopCompanion.Config;
using DesktopCompanion.Tray;

namespace DesktopCompanion;

/// <summary>
/// Main window for the Desktop Companion.
/// - Transparent, always-on-top, movable
/// - Multiple animation states (idle, walking, talking)
/// - Reacts to audio with talking animation
/// - Auto-movement system
/// - Right-click for settings
/// </summary>
public partial class MainWindow : Window
{
    private SpriteAnimator? _animator;
    private AudioLevelMonitor? _audioMonitor;
    private AudioSpectrumMonitor? _spectrumMonitor;
    private WindowMovement? _movement;
    private Settings _settings;
    private float _prevMid = 0f;
    private float _smoothedVocal = 0f;

    private DispatcherTimer? _audioReactionTimer;
    private bool _isInAudioReaction;

    // Event for real-time spectrum updates (for settings preview)
    public event Action<double, double, double, double, double>? SpectrumUpdated;

    public MainWindow()
    {
        InitializeComponent();

        _settings = Settings.Load();

        // Position from saved settings (with defaults if off-screen)
        Left = _settings.WindowX > 0 ? _settings.WindowX : 100;
        Top = _settings.WindowY > 0 ? _settings.WindowY : 100;
        Width = _settings.WindowWidth > 0 ? _settings.WindowWidth : 300;
        Height = _settings.WindowHeight > 0 ? _settings.WindowHeight : 300;

        // Ensure window is visible
        ShowInTaskbar = true;
        Visibility = Visibility.Visible;
        WindowState = WindowState.Normal;

        // Initialize animation system
        _animator = new SpriteAnimator(SpriteImage);
        _animator.SetFrameRate(_settings.FrameRateMs);
        _animator.SetAlternateRate(_settings.TalkingAlternateRateMs);

        // Apply saved pet scale
        ApplyPetScale();

        // Start with idle animation
        PlayIdleAnimation();

        // Initialize movement system
        _movement = new WindowMovement(this);
        if (_settings.EnableAutoMovement && File.Exists(_settings.GetFullSpritePath(_settings.WalkingPng)))
        {
            _movement.Start(_settings.MovementSpeed, _settings.MovementDistance);
        }

        // Initialize audio monitoring (spectrum)
        try
        {
            _spectrumMonitor = new DesktopCompanion.Audio.AudioSpectrumMonitor();
            _spectrumMonitor.SpectralLevels += (bass, mid, treble, total) =>
            {
                // Store raw levels for event
                double rawBass = bass;
                double rawMid = mid;
                double rawTreble = treble;
                double rawTotal = total;

                // Apply band sensitivities
                bass *= _settings.BassSensitivity;
                mid *= _settings.MidSensitivity;
                treble *= _settings.TrebleSensitivity;

                // choose target based on settings
                var target = _settings.DetectionTarget?.ToLowerInvariant() ?? "total";
                float val = total;

                if (target == "bass") val = bass;
                else if (target == "mid") val = mid;
                else if (target == "treble") val = treble;
                else if (target == "vocal")
                {
                    // Vocal heuristic: focus on midrange (approx 300Hz-3kHz)
                    float delta = Math.Abs(mid - _prevMid);
                    _prevMid = mid;
                    _smoothedVocal = 0.7f * _smoothedVocal + 0.3f * mid;
                    float stability = 1f - Math.Min(1f, delta * 10f);
                    val = _smoothedVocal * stability;
                }

                // Fire spectrum event for settings preview (use raw levels for display accuracy)
                SpectrumUpdated?.Invoke(rawBass, rawMid, rawTreble, rawTotal, _smoothedVocal);

                // Gate by app filter if set
                if (!string.IsNullOrEmpty(_settings.AudioAppFilter))
                {
                    try
                    {
                        var name = _settings.AudioAppFilter.ToLowerInvariant();
                        var procs = System.Diagnostics.Process.GetProcessesByName(name);
                        if (procs == null || procs.Length == 0)
                        {
                            // target app not running - suppress
                            return;
                        }
                    }
                    catch { }
                }

                OnAudioLevel(val);
            };
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Spectrum init failed: {ex.Message}");
            _audioMonitor = new AudioLevelMonitor();
            _audioMonitor.AudioLevelChanged += OnAudioLevel;
        }

        // Initialize system tray
        TrayIcon.Initialize(this);

        Closing += MainWindow_Closing;
    }

    private void PlayIdleAnimation()
    {
        string idlePath = _settings.GetFullSpritePath(_settings.IdlePng);
        if (!string.IsNullOrEmpty(idlePath) && (File.Exists(idlePath) || Directory.Exists(idlePath)))
        {
            _animator?.PlaySingleFrame(idlePath);
        }
    }

    private void OnAudioLevel(float level)
    {
        // Marshal to UI thread to ensure animator and timers are accessed safely
        Dispatcher.BeginInvoke(new Action(() =>
        {
            if (_animator == null) return;

            if (level > _settings.AudioThreshold)
            {
                // Audio detected - show talking animation
                if (!_isInAudioReaction)
                {
                    TriggerAudioReaction();
                }
            }
            else if (_isInAudioReaction)
            {
                // Audio stopped - return to idle
                _audioReactionTimer?.Stop();
                _isInAudioReaction = false;
                PlayIdleAnimation();
            }
        }));
    }

    private void TriggerAudioReaction()
    {
        _isInAudioReaction = true;

        string closedMouthPath = _settings.GetFullSpritePath(_settings.AudioClosedMouthPng);
        string openMouthPath = _settings.GetFullSpritePath(_settings.AudioOpenMouthPng);

        try
        {
            // Prefer to show open frame (mouth open on sound peaks)
            _animator?.PlaySingleFrame(openMouthPath);
        }
        catch { }

        // Watchdog to return to idle after silence
        _audioReactionTimer?.Stop();
        _audioReactionTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        _audioReactionTimer.Tick += (_, _) =>
        {
            _audioReactionTimer.Stop();
            if (!_isInAudioReaction) return;
            _isInAudioReaction = false;
            PlayIdleAnimation();
        };
        _audioReactionTimer.Start();
    }

    private int GetFileCount(string path)
    {
        try
        {
            if (!Directory.Exists(path)) return 0;
            return Directory.GetFiles(path, "*.png").Length;
        }
        catch
        {
            return 0;
        }
    }

    private void OnMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left)
        {
            // Stop movement while dragging
            _movement?.Stop();
            DragMove();
            // Resume movement after drag
            if (_settings.EnableAutoMovement && File.Exists(_settings.GetFullSpritePath(_settings.WalkingPng)))
            {
                _movement?.Start(_settings.MovementSpeed, _settings.MovementDistance);
            }
        }
    }

    private void OnRightClick(object sender, MouseButtonEventArgs e)
    {
        var contextMenu = new ContextMenu();

        var settingsItem = new MenuItem { Header = "⚙️ Settings" };
        settingsItem.Click += (_, _) => OpenSettings();
        contextMenu.Items.Add(settingsItem);

        contextMenu.Items.Add(new Separator());

        var exitItem = new MenuItem { Header = "❌ Exit" };
        exitItem.Click += (_, _) => System.Windows.Application.Current.Shutdown();
        contextMenu.Items.Add(exitItem);

        contextMenu.IsOpen = true;
    }

    public void OpenSettingsPublic() => OpenSettings();

    private void OpenSettings()
    {
        var settingsWindow = new SettingsWindow(_settings, (newSettings) =>
        {
            try
            {
                _settings = newSettings;
                _settings.Save(); // Explicitly save

                // Update animator settings
                if (_animator != null)
                {
                    _animator.SetFrameRate(_settings.FrameRateMs);
                    _animator.SetAlternateRate(_settings.TalkingAlternateRateMs);
                }

                // Update movement
                _movement?.Stop();
                if (_settings.EnableAutoMovement && File.Exists(_settings.GetFullSpritePath(_settings.WalkingPng)))
                {
                    _movement?.Start(_settings.MovementSpeed, _settings.MovementDistance);
                }

                // Reload idle animation
                PlayIdleAnimation();
                // Apply pet scale immediately
                ApplyPetScale();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Settings update failed: {ex.Message}");
            }
        }, this);  // Pass this MainWindow instance for real-time spectrum updates
        settingsWindow.ShowDialog();
    }

    private void ApplyPetScale()
    {
        try
        {
            var s = Math.Max(0.1, _settings.PetScale);
            // Apply scaling via transform - this doesn't affect layout
            SpriteImage.RenderTransform = new System.Windows.Media.ScaleTransform(s, s);
            SpriteImage.RenderTransformOrigin = new System.Windows.Point(0.5, 0.5);

            // IMPORTANT: Do NOT resize the window based on scale
            // The window should stay fixed at a reasonable size instead
            // Let the scaled image overflow naturally (it's centered and transparent background)
        }
        catch { }
    }

    private void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        // Save position
        _settings.WindowX = Left;
        _settings.WindowY = Top;
        _settings.WindowWidth = Width;
        _settings.WindowHeight = Height;
        _settings.Save();

        // Cleanup
        _audioReactionTimer?.Stop();
        _animator?.Dispose();
        _audioMonitor?.Dispose();
        _movement?.Dispose();
        TrayIcon.Cleanup();
    }

    private bool DirectoryExists(string path)
    {
        return !string.IsNullOrEmpty(path) && Directory.Exists(path);
    }
}

