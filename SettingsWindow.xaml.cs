using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Media.Imaging;
using DesktopCompanion.Config;

namespace DesktopCompanion
{
    public partial class SettingsWindow : Window
    {
        private Settings _settings;
        private Action<Settings>? _onSave;
        private MainWindow? _mainWindow;
        private double _lastBass, _lastMid, _lastTreble, _lastTotal, _lastVocal;

        public SettingsWindow(Settings settings, Action<Settings> onSave, MainWindow? mainWindow = null)
        {
            InitializeComponent();

            _settings = settings;
            _onSave = onSave;
            _mainWindow = mainWindow;

            // Load PNG file paths
            IdlePngTextBox.Text = _settings.IdlePng ?? "";
            WalkingPngTextBox.Text = _settings.WalkingPng ?? "";
            SleepingPngTextBox.Text = _settings.SleepingPng ?? "";
            AudioClosedPngTextBox.Text = _settings.AudioClosedMouthPng ?? "";
            AudioOpenPngTextBox.Text = _settings.AudioOpenMouthPng ?? "";

            // Load initial previews
            UpdatePNGPreviews();

            // Load audio settings
            ThresholdSlider.Value = _settings.AudioThreshold;
            FrameRateSlider.Value = _settings.FrameRateMs;
            TalkingRateSlider.Value = _settings.TalkingAlternateRateMs;

            // Load movement settings
            EnableMovementCheckBox.IsChecked = _settings.EnableAutoMovement;
            MovementSpeedSlider.Value = _settings.MovementSpeed;
            MovementDistanceSlider.Value = _settings.MovementDistance;

            // Wire slider feedback labels
            ThresholdSlider.ValueChanged += (_, _) => UpdateThresholdLabel();
            FrameRateSlider.ValueChanged += (_, _) => UpdateFrameRateLabel();
            TalkingRateSlider.ValueChanged += (_, _) => UpdateTalkingRateLabel();
            PetScaleSlider.ValueChanged += (_, _) => {
                UpdatePetScaleLabel();
                UpdatePetSizePreview();
            };
            MovementSpeedSlider.ValueChanged += (_, _) => UpdateMovementSpeedLabel();
            MovementDistanceSlider.ValueChanged += (_, _) => UpdateMovementDistanceLabel();

            // Pet scale
            PetScaleSlider.Value = _settings.PetScale;
            UpdatePetScaleLabel();
            UpdatePetSizePreview();

            // Detection target
            switch (_settings.DetectionTarget?.ToLowerInvariant())
            {
                case "bass": DetectionTargetCombo.SelectedIndex = 1; break;
                case "mid": DetectionTargetCombo.SelectedIndex = 2; break;
                case "treble": DetectionTargetCombo.SelectedIndex = 3; break;
                case "vocal": DetectionTargetCombo.SelectedIndex = 4; break;
                default: DetectionTargetCombo.SelectedIndex = 0; break;
            }

            // Audio app filter - replace with running apps dropdown
            PopulateAudioAppFilter();

            // Band sensitivities
            BassSensitivitySlider.Value = _settings.BassSensitivity;
            MidSensitivitySlider.Value = _settings.MidSensitivity;
            TrebleSensitivitySlider.Value = _settings.TrebleSensitivity;

            BassSensitivitySlider.ValueChanged += (_, _) => UpdateAudioPreviewBars();
            MidSensitivitySlider.ValueChanged += (_, _) => UpdateAudioPreviewBars();
            TrebleSensitivitySlider.ValueChanged += (_, _) => UpdateAudioPreviewBars();

            // Load presets
            PopulatePresetDropdown();

            // Wire main window spectrum updates for real-time preview
            if (_mainWindow != null)
            {
                _mainWindow.SpectrumUpdated += OnSpectrumUpdated;
            }

            // Wire PNG textbox changes to auto-update previews
            IdlePngTextBox.TextChanged += (_, _) => {
                UpdatePreviewImage(IdlePngTextBox.Text, IdlePreview);
                UpdatePetSizePreview();  // Refresh size preview too
            };
            WalkingPngTextBox.TextChanged += (_, _) => UpdatePreviewImage(WalkingPngTextBox.Text, WalkingPreview);
            SleepingPngTextBox.TextChanged += (_, _) => UpdatePreviewImage(SleepingPngTextBox.Text, SleepingPreview);
            AudioClosedPngTextBox.TextChanged += (_, _) => UpdatePreviewImage(AudioClosedPngTextBox.Text, ClosedPreview);
            AudioOpenPngTextBox.TextChanged += (_, _) => UpdatePreviewImage(AudioOpenPngTextBox.Text, OpenPreview);
        }

        private void UpdateThresholdLabel()
        {
            ThresholdLabel.Text = $"Value: {ThresholdSlider.Value:F2} " +
                (ThresholdSlider.Value < 0.03 ? "(very sensitive)" :
                 ThresholdSlider.Value < 0.08 ? "(recommended)" :
                 ThresholdSlider.Value < 0.15 ? "(normal)" : "(low sensitivity)");
            UpdateAudioPreviewBars();
        }

        private void UpdateFrameRateLabel()
        {
            FrameRateLabel.Text = $"Value: {(int)FrameRateSlider.Value} ms " +
                (FrameRateSlider.Value < 80 ? "(fast)" :
                 FrameRateSlider.Value < 150 ? "(normal)" : "(slow)");
        }

        private void UpdateTalkingRateLabel()
        {
            TalkingRateLabel.Text = $"Value: {(int)TalkingRateSlider.Value} ms " +
                (TalkingRateSlider.Value < 100 ? "(fast talking)" :
                 TalkingRateSlider.Value < 200 ? "(normal)" : "(slow talking)");
        }

        private void UpdatePetScaleLabel()
        {
            // Guard against calls during XAML initialization
            if (PetScaleValueLabel == null) return;
            PetScaleValueLabel.Text = $"{PetScaleSlider.Value:F1}x";
        }

        private void UpdateMovementSpeedLabel()
        {
            MovementSpeedLabel.Text = $"Value: {(int)MovementSpeedSlider.Value} " +
                (MovementSpeedSlider.Value < 3 ? "(slow and smooth)" :
                 MovementSpeedSlider.Value < 6 ? "(normal)" : "(fast)");
        }

        private void UpdateMovementDistanceLabel()
        {
            MovementDistanceLabel.Text = $"Value: {(int)MovementDistanceSlider.Value} pixels " +
                (MovementDistanceSlider.Value < 40 ? "(short walks)" :
                 MovementDistanceSlider.Value < 100 ? "(normal)" : "(long walks)");
        }

        private void PopulateAudioAppFilter()
        {
            AudioAppFilterCombo.Items.Clear();
            AudioAppFilterCombo.Items.Add("(All Apps - Detect All Audio)");

            try
            {
                // Get running processes with audio
                var processes = Process.GetProcesses();
                var appNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                foreach (var proc in processes)
                {
                    try
                    {
                        if (!string.IsNullOrEmpty(proc.ProcessName))
                        {
                            appNames.Add(proc.ProcessName);
                        }
                    }
                    catch { }
                }

                // Sort and add
                foreach (var app in appNames.OrderBy(x => x))
                {
                    AudioAppFilterCombo.Items.Add(app);
                }
            }
            catch { }

            // Select current filter or default
            int selectedIndex = 0;
            if (!string.IsNullOrEmpty(_settings.AudioAppFilter))
            {
                for (int i = 0; i < AudioAppFilterCombo.Items.Count; i++)
                {
                    if (AudioAppFilterCombo.Items[i].ToString()?.Equals(_settings.AudioAppFilter, StringComparison.OrdinalIgnoreCase) == true)
                    {
                        selectedIndex = i;
                        break;
                    }
                }
            }
            AudioAppFilterCombo.SelectedIndex = selectedIndex;
        }

        private void PopulatePresetDropdown()
        {
            PresetCombo.Items.Clear();
            var presets = SettingsPreset.ListPresets();
            foreach (var preset in presets)
            {
                PresetCombo.Items.Add(preset);
            }
            if (PresetCombo.Items.Count > 0)
            {
                PresetCombo.SelectedIndex = 0;
            }
        }

        private void OnSpectrumUpdated(double bass, double mid, double treble, double total, double vocal)
        {
            _lastBass = bass;
            _lastMid = mid;
            _lastTreble = treble;
            _lastTotal = total;
            _lastVocal = vocal;

            // Update live spectrum display
            Dispatcher.Invoke(() => {
                SpectralBass.Text = $"Bass: {bass:F3}";
                SpectralMid.Text = $"Mid: {mid:F3}";
                SpectralTreble.Text = $"Treble: {treble:F3}";
                SpectralTotal.Text = $"Total: {total:F3}";
                SpectralVocal.Text = $"Vocal Score: {vocal:F3}";

                // Update threshold preview based on detection target
                var target = DetectionTargetCombo.SelectedIndex switch
                {
                    1 => bass,
                    2 => mid,
                    3 => treble,
                    4 => vocal,
                    _ => total
                };
                ThresholdPreview.Value = Math.Min(1.0, target / Math.Max(0.001, _settings.AudioThreshold));

                // Update reactive bars with live audio data
                UpdateAudioPreviewBars();
            });
        }

        private void UpdateAudioPreviewBars()
        {
            // Show live frequency bars
            BassPreview.Value = Math.Min(1.0, _lastBass * _settings.BassSensitivity);
            MidPreview.Value = Math.Min(1.0, _lastMid * _settings.MidSensitivity);
            TreblePreview.Value = Math.Min(1.0, _lastTreble * _settings.TrebleSensitivity);

            // The slider values represent sensitivity multipliers
            BassSensitivityLabel.Text = $"Bass: {BassSensitivitySlider.Value:F2}x (actual: {(BassSensitivitySlider.Value * _lastBass):F3})";
            MidSensitivityLabel.Text = $"Mid: {MidSensitivitySlider.Value:F2}x (actual: {(MidSensitivitySlider.Value * _lastMid):F3})";
            TrebleSensitivityLabel.Text = $"Treble: {TrebleSensitivitySlider.Value:F2}x (actual: {(TrebleSensitivitySlider.Value * _lastTreble):F3})";
        }

        private void UpdatePetSizePreview()
        {
            try
            {
                // Guard against calls during XAML initialization
                if (PetSizePreviewScaled == null || PetSizePreviewNormal == null) return;

                var idlePath = _settings.GetFullSpritePath(IdlePngTextBox.Text);
                if (File.Exists(idlePath))
                {
                    // Load normal size
                    var bitmapNormal = new BitmapImage(new Uri(idlePath, UriKind.Absolute));
                    bitmapNormal.Freeze();
                    PetSizePreviewNormal.Source = bitmapNormal;

                    // Load scaled version
                    var bitmapScaled = new BitmapImage(new Uri(idlePath, UriKind.Absolute));
                    bitmapScaled.Freeze();
                    PetSizePreviewScaled.Source = bitmapScaled;

                    // Update label to show current scale
                    if (PetScalePreviewLabel != null)
                    {
                        PetScalePreviewLabel.Text = $"Scaled ({PetScaleSlider.Value:F1}x)";
                    }
                    
                    // Apply scale transform to the scaled preview
                    if (PetScaleSlider.Value != 1.0)
                    {
                        var scaleTransform = new System.Windows.Media.ScaleTransform(PetScaleSlider.Value, PetScaleSlider.Value);
                        PetSizePreviewScaled.RenderTransform = scaleTransform;
                        PetSizePreviewScaled.RenderTransformOrigin = new System.Windows.Point(0.5, 0.5);
                    }
                }
            }
            catch { }
        }

        private void UpdatePNGPreviews()
        {
            UpdatePreviewImage(IdlePngTextBox.Text, IdlePreview);
            UpdatePreviewImage(WalkingPngTextBox.Text, WalkingPreview);
            UpdatePreviewImage(SleepingPngTextBox.Text, SleepingPreview);
            UpdatePreviewImage(AudioClosedPngTextBox.Text, ClosedPreview);
            UpdatePreviewImage(AudioOpenPngTextBox.Text, OpenPreview);
        }

        // PNG file picker for each animation state
        private void OnBrowseIdlePng(object sender, RoutedEventArgs e)
        {
            BrowsePngFile((path) => IdlePngTextBox.Text = path, "Select Idle Animation PNG");
        }

        private void OnBrowseWalkingPng(object sender, RoutedEventArgs e)
        {
            BrowsePngFile((path) => WalkingPngTextBox.Text = path, "Select Walking Animation PNG");
        }

        private void OnBrowseSleepingPng(object sender, RoutedEventArgs e)
        {
            BrowsePngFile((path) => SleepingPngTextBox.Text = path, "Select Sleeping Animation PNG");
        }

        private void OnBrowseClosedMouthPng(object sender, RoutedEventArgs e)
        {
            BrowsePngFile((path) => AudioClosedPngTextBox.Text = path, "Select Closed Mouth PNG");
        }

        private void OnBrowseOpenMouthPng(object sender, RoutedEventArgs e)
        {
            BrowsePngFile((path) => AudioOpenPngTextBox.Text = path, "Select Open Mouth PNG");
        }

        private void BrowsePngFile(Action<string> callback, string title)
        {
            var dlg = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "PNG files|*.png|Image files|*.jpg;*.jpeg;*.bmp|All files|*.*",
                Title = title
            };

            if (dlg.ShowDialog() == true)
            {
                callback(dlg.FileName);
            }
        }

        private void OnPreviewIdle(object sender, RoutedEventArgs e) => PreviewImage(IdlePngTextBox.Text, IdlePreview);
        private void OnPreviewWalking(object sender, RoutedEventArgs e) => PreviewImage(WalkingPngTextBox.Text, WalkingPreview);
        private void OnPreviewSleeping(object sender, RoutedEventArgs e) => PreviewImage(SleepingPngTextBox.Text, SleepingPreview);
        private void OnPreviewClosed(object sender, RoutedEventArgs e) => PreviewImage(AudioClosedPngTextBox.Text, ClosedPreview);
        private void OnPreviewOpen(object sender, RoutedEventArgs e) => PreviewImage(AudioOpenPngTextBox.Text, OpenPreview);

        private void UpdatePreviewImage(string pngPath, System.Windows.Controls.Image previewControl)
        {
            try
            {
                if (string.IsNullOrEmpty(pngPath))
                {
                    previewControl.Source = null;
                    return;
                }

                var fullPath = _settings.GetFullSpritePath(pngPath);
                if (File.Exists(fullPath))
                {
                    var bitmap = new BitmapImage(new Uri(fullPath, UriKind.Absolute));
                    bitmap.Freeze();
                    previewControl.Source = bitmap;
                }
            }
            catch { }
        }

        private void PreviewImage(string pngPath, System.Windows.Controls.Image previewControl)
        {
            try
            {
                var fullPath = _settings.GetFullSpritePath(pngPath);
                if (File.Exists(fullPath))
                {
                    var bitmap = new BitmapImage(new Uri(fullPath, UriKind.Absolute));
                    bitmap.Freeze();
                    previewControl.Source = bitmap;
                }
                else
                {
                    System.Windows.MessageBox.Show("Could not find PNG file: " + fullPath);
                }
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show("Error loading preview: " + ex.Message);
            }
        }

        private void OnLoadPreset(object sender, RoutedEventArgs e)
        {
            var preset = PresetCombo.SelectedItem as string;
            if (!string.IsNullOrEmpty(preset))
            {
                try
                {
                    var loaded = SettingsPreset.Load(preset);
                    _settings = loaded.Settings;
                    RefreshUIFromSettings();
                    System.Windows.MessageBox.Show($"Loaded preset: {preset}");
                }
                catch (Exception ex)
                {
                    System.Windows.MessageBox.Show($"Error loading preset: {ex.Message}");
                }
            }
        }

        private void OnSavePreset(object sender, RoutedEventArgs e)
        {
            var dlg = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "Preset files|*.json|All files|*.*",
                DefaultExt = ".json",
                InitialDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DesktopCompanion", "Presets"),
                Title = "Save Preset As"
            };

            if (dlg.ShowDialog() == true)
            {
                var presetName = Path.GetFileNameWithoutExtension(dlg.FileName);
                try
                {
                    UpdateSettingsFromUI();
                    var preset = new SettingsPreset(presetName, _settings);
                    preset.Save();
                    PopulatePresetDropdown();
                    System.Windows.MessageBox.Show($"Preset saved: {presetName}");
                }
                catch (Exception ex)
                {
                    System.Windows.MessageBox.Show($"Error saving preset: {ex.Message}");
                }
            }
        }

        private void OnImportPreset(object sender, RoutedEventArgs e)
        {
            var dlg = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "Preset files|*.json|All files|*.*",
                Title = "Import Preset File",
                Multiselect = false
            };

            if (dlg.ShowDialog() == true)
            {
                try
                {
                    var presetName = Path.GetFileNameWithoutExtension(dlg.FileName);
                    var destPath = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                        "DesktopCompanion", "Presets", Path.GetFileName(dlg.FileName));

                    Directory.CreateDirectory(Path.GetDirectoryName(destPath));
                    File.Copy(dlg.FileName, destPath, true);

                    PopulatePresetDropdown();
                    System.Windows.MessageBox.Show($"Preset imported: {presetName}");
                }
                catch (Exception ex)
                {
                    System.Windows.MessageBox.Show($"Error importing preset: {ex.Message}");
                }
            }
        }

        private void OnDeletePreset(object sender, RoutedEventArgs e)
        {
            var preset = PresetCombo.SelectedItem as string;
            if (!string.IsNullOrEmpty(preset))
            {
                if (System.Windows.MessageBox.Show($"Delete preset '{preset}'?", "Confirm", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                {
                    try
                    {
                        var presetPath = Path.Combine(
                            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                            "DesktopCompanion",
                            "Presets",
                            $"{preset}.json");

                        if (File.Exists(presetPath))
                        {
                            File.Delete(presetPath);
                        }

                        PopulatePresetDropdown();
                        System.Windows.MessageBox.Show($"Preset deleted: {preset}");
                    }
                    catch (Exception ex)
                    {
                        System.Windows.MessageBox.Show($"Error deleting preset: {ex.Message}");
                    }
                }
            }
        }

        private void RefreshUIFromSettings()
        {
            IdlePngTextBox.Text = _settings.IdlePng ?? "";
            WalkingPngTextBox.Text = _settings.WalkingPng ?? "";
            SleepingPngTextBox.Text = _settings.SleepingPng ?? "";
            AudioClosedPngTextBox.Text = _settings.AudioClosedMouthPng ?? "";
            AudioOpenPngTextBox.Text = _settings.AudioOpenMouthPng ?? "";

            UpdatePNGPreviews();

            ThresholdSlider.Value = _settings.AudioThreshold;
            FrameRateSlider.Value = _settings.FrameRateMs;
            TalkingRateSlider.Value = _settings.TalkingAlternateRateMs;
            PetScaleSlider.Value = _settings.PetScale;
            PopulateAudioAppFilter();

            switch (_settings.DetectionTarget?.ToLowerInvariant())
            {
                case "bass": DetectionTargetCombo.SelectedIndex = 1; break;
                case "mid": DetectionTargetCombo.SelectedIndex = 2; break;
                case "treble": DetectionTargetCombo.SelectedIndex = 3; break;
                case "vocal": DetectionTargetCombo.SelectedIndex = 4; break;
                default: DetectionTargetCombo.SelectedIndex = 0; break;
            }

            BassSensitivitySlider.Value = _settings.BassSensitivity;
            MidSensitivitySlider.Value = _settings.MidSensitivity;
            TrebleSensitivitySlider.Value = _settings.TrebleSensitivity;

            EnableMovementCheckBox.IsChecked = _settings.EnableAutoMovement;
            MovementSpeedSlider.Value = _settings.MovementSpeed;
            MovementDistanceSlider.Value = _settings.MovementDistance;
        }

        private void UpdateSettingsFromUI()
        {
            _settings.IdlePng = IdlePngTextBox.Text;
            _settings.WalkingPng = WalkingPngTextBox.Text;
            _settings.SleepingPng = SleepingPngTextBox.Text;
            _settings.AudioClosedMouthPng = AudioClosedPngTextBox.Text;
            _settings.AudioOpenMouthPng = AudioOpenPngTextBox.Text;

            _settings.AudioThreshold = (float)ThresholdSlider.Value;
            _settings.FrameRateMs = (int)FrameRateSlider.Value;
            _settings.TalkingAlternateRateMs = (int)TalkingRateSlider.Value;
            _settings.PetScale = PetScaleSlider.Value;

            var selItem = DetectionTargetCombo.SelectedItem as System.Windows.Controls.ComboBoxItem;
            var sel = selItem?.Content?.ToString();
            if (!string.IsNullOrEmpty(sel)) _settings.DetectionTarget = sel;

            // Get app filter from combo
            var appItem = AudioAppFilterCombo.SelectedItem as string;
            _settings.AudioAppFilter = appItem?.StartsWith("(All Apps") == true ? "" : (appItem ?? "");

            _settings.BassSensitivity = (float)BassSensitivitySlider.Value;
            _settings.MidSensitivity = (float)MidSensitivitySlider.Value;
            _settings.TrebleSensitivity = (float)TrebleSensitivitySlider.Value;

            _settings.EnableAutoMovement = EnableMovementCheckBox.IsChecked == true;
            _settings.MovementSpeed = (int)MovementSpeedSlider.Value;
            _settings.MovementDistance = (int)MovementDistanceSlider.Value;
        }

        private void OnSaveSettings(object sender, RoutedEventArgs e)
        {
            UpdateSettingsFromUI();
            _settings.Save();
            _onSave?.Invoke(_settings);
        }

        private void OnCancel(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void OnPetScaleChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            // Guard against calls during XAML initialization before _settings is ready
            if (_settings == null) return;
            
            UpdatePetScaleLabel();
            UpdatePetSizePreview();
            _settings.PetScale = PetScaleSlider.Value;
        }

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            if (_mainWindow != null)
            {
                _mainWindow.SpectrumUpdated -= OnSpectrumUpdated;
            }
        }
    }
}
