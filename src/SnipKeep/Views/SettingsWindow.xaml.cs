using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;

namespace SnipKeep.Views
{
    /// <summary>The settings window. Every change saves right away. Closing it keeps SnipKeep running.</summary>
    public partial class SettingsWindow : SnipKeepWindow
    {
        private const string RepoUrl = "https://github.com/asher-wertheim/SnipKeep";

        private readonly SnipKeepApp _app;

        // The example file name uses the time the window opened, so it doesn't tick while you watch.
        private readonly DateTime _exampleTime = DateTime.Now;
        private bool _loading;

        internal SettingsWindow(SnipKeepApp app)
        {
            _app = app;
            InitializeComponent();
            Theming.ApplyTitleBar(this);

            VersionText.Text = "SnipKeep • version " + SnipKeepApp.Version;
            MonthHint.Text = "Like " + DateTime.Now.ToString("yyyy-MM", CultureInfo.InvariantCulture) + "\\. Tidy people love this.";

            _app.StateChanged += OnAppStateChanged;
            Closed += (s, e) => _app.StateChanged -= OnAppStateChanged;
            KeyDown += (s, e) => { if (e.Key == Key.Escape) Close(); };

            LoadValues();
            ShowJoke(_app.NextJoke());
        }

        private void OnAppStateChanged(object sender, EventArgs e)
        {
            LoadValues();
        }

        private void LoadValues()
        {
            _loading = true;
            var s = _app.Settings;

            UpdateStatus();
            FolderBox.Text = s.Folder;
            UpdateCloudLine();

            if (!PatternBox.IsKeyboardFocusWithin && PatternBox.Text != s.NamePattern) PatternBox.Text = s.NamePattern;
            PngRadio.IsChecked = s.FileType == FileTypes.Png;
            JpgRadio.IsChecked = s.FileType == FileTypes.Jpg;
            MonthToggle.IsChecked = s.MonthFolders;
            UpdatePreview();

            ThemeSystem.IsChecked = s.Theme == Themes.System;
            ThemeLight.IsChecked = s.Theme == Themes.Light;
            ThemeDark.IsChecked = s.Theme == Themes.Dark;
            JokesToggle.IsChecked = s.Jokes;
            JokeNote.Visibility = s.Jokes ? Visibility.Visible : Visibility.Collapsed;
            TrayToggle.IsChecked = s.TrayIcon;

            SourceBoth.IsChecked = s.CaptureSource == CaptureSources.Both;
            SourceSnip.IsChecked = s.CaptureSource == CaptureSources.SnipTool;
            SourcePrint.IsChecked = s.CaptureSource == CaptureSources.PrintScreen;

            StartupToggle.IsChecked = s.StartWithWindows;
            PopupToggle.IsChecked = s.SavedPopup;
            SoundToggle.IsChecked = s.Sound;
            PinToggle.IsChecked = !string.IsNullOrEmpty(s.PinHash);

            _loading = false;
        }

        // ---- Status and pause ----

        private void UpdateStatus()
        {
            if (!_app.IsPaused)
            {
                StatusTitle.Text = "Saving your snips";
                StatusDot.Fill = (System.Windows.Media.Brush)FindResource("Brush.Brand");
                var last = _app.LastSaved;
                StatusText.Text = "Into " + ShortFolder(_app.Settings.Folder) + ". " +
                    (last.HasValue ? "Last one saved " + Ago(last.Value) + "." : "Press Win+Shift+S to try it.");
                PauseButton.Content = "❚❚  Pause";
                return;
            }

            StatusTitle.Text = "Taking a little break";
            StatusDot.Fill = (System.Windows.Media.Brush)FindResource("Brush.Warn");
            var until = _app.PausedUntil;
            StatusText.Text = _app.PausedUntilRestart ? "Paused until SnipKeep restarts. Snips are not saved."
                : until.HasValue ? "Paused until " + until.Value.ToString("t", CultureInfo.CurrentCulture) + ". Snips are not saved."
                : "Paused until you say so. Snips are not saved.";
            PauseButton.Content = "▶  Resume";
        }

        private static string ShortFolder(string folder)
        {
            var pictures = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
            if (folder.StartsWith(pictures + "\\", StringComparison.OrdinalIgnoreCase)) return "Pictures" + folder.Substring(pictures.Length);
            return folder;
        }

        private static string Ago(DateTime time)
        {
            var span = DateTime.Now - time;
            if (span.TotalSeconds < 60) return "just now";
            if (span.TotalMinutes < 2) return "a minute ago";
            if (span.TotalMinutes < 60) return (int)span.TotalMinutes + " minutes ago";
            if (span.TotalHours < 2) return "an hour ago";
            if (span.TotalHours < 24) return (int)span.TotalHours + " hours ago";
            return "on " + time.ToString("d", CultureInfo.CurrentCulture);
        }

        private void PauseButton_Click(object sender, RoutedEventArgs e)
        {
            if (_app.IsPaused)
            {
                _app.Resume();
                Mascot.Wave();
                return;
            }
            PauseMenu.PlacementTarget = PauseButton;
            PauseMenu.IsOpen = true;
        }

        private void Pause15_Click(object sender, RoutedEventArgs e) { _app.PauseFor(TimeSpan.FromMinutes(15)); }
        private void Pause60_Click(object sender, RoutedEventArgs e) { _app.PauseFor(TimeSpan.FromHours(1)); }
        private void PauseRestart_Click(object sender, RoutedEventArgs e) { _app.PauseUntilRestart(); }
        private void PauseForever_Click(object sender, RoutedEventArgs e) { _app.PauseUntilResumed(); }

        private void Mascot_Click(object sender, MouseButtonEventArgs e)
        {
            Mascot.Wave();
        }

        // ---- Where ----

        private void UpdateCloudLine()
        {
            var service = _app.CloudSyncName();
            if (service == null)
            {
                CloudIcon.Source = (System.Windows.Media.ImageSource)FindResource("Image.Shield");
                CloudText.Foreground = (System.Windows.Media.Brush)FindResource("Brush.BrandText");
                CloudText.Text = "Not synced to the cloud. Your snips stay home.";
            }
            else
            {
                CloudIcon.Source = (System.Windows.Media.ImageSource)FindResource("Image.Warning");
                CloudText.Foreground = (System.Windows.Media.Brush)FindResource("Brush.Text");
                CloudText.Text = "Heads up: " + service + " syncs this folder, so your snips leave this PC.";
            }
        }

        private void ChangeFolder_Click(object sender, RoutedEventArgs e)
        {
            var picked = FolderPicker.Pick(this, _app.Settings.Folder);
            if (picked != null) _app.Change(s => s.Folder = picked);
        }

        private void OpenFolder_Click(object sender, RoutedEventArgs e)
        {
            _app.OpenFolder(this);
        }

        // ---- Name and type ----

        private void PatternBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            UpdatePreview();
            if (_loading) return;
            var pattern = PatternBox.Text;
            if (pattern != _app.Settings.NamePattern) _app.Change(s => s.NamePattern = pattern);
        }

        private void UpdatePreview()
        {
            if (PreviewText == null) return;
            var s = _app.Settings;
            var name = NamePattern.Format(PatternBox.Text, _exampleTime) + s.Extension;
            var folder = s.MonthFolders ? _exampleTime.ToString("yyyy-MM", CultureInfo.InvariantCulture) + "\\" : "";
            PreviewText.Text = "Example: " + folder + name;
            if (!NamePattern.HasDateParts(PatternBox.Text)) PreviewText.Text += "  (no date, so files get (2), (3) and so on)";
        }

        private void FileType_Checked(object sender, RoutedEventArgs e)
        {
            if (_loading) return;
            var type = JpgRadio.IsChecked == true ? FileTypes.Jpg : FileTypes.Png;
            _app.Change(s => s.FileType = type);
        }

        private void MonthToggle_Click(object sender, RoutedEventArgs e)
        {
            var on = MonthToggle.IsChecked == true;
            _app.Change(s => s.MonthFolders = on);
        }

        // ---- Look and feel ----

        private void Theme_Checked(object sender, RoutedEventArgs e)
        {
            if (_loading) return;
            var theme = ThemeDark.IsChecked == true ? Themes.Dark : ThemeLight.IsChecked == true ? Themes.Light : Themes.System;
            _app.Change(s => s.Theme = theme);
        }

        private void JokesToggle_Click(object sender, RoutedEventArgs e)
        {
            var on = JokesToggle.IsChecked == true;
            _app.Change(s => s.Jokes = on);
            if (on) ShowJoke(_app.NextJoke());
        }

        private void TrayToggle_Click(object sender, RoutedEventArgs e)
        {
            var on = TrayToggle.IsChecked == true;
            _app.Change(s => s.TrayIcon = on);
        }

        // ---- What to save ----

        private void Source_Checked(object sender, RoutedEventArgs e)
        {
            if (_loading) return;
            var source = SourceSnip.IsChecked == true ? CaptureSources.SnipTool
                : SourcePrint.IsChecked == true ? CaptureSources.PrintScreen
                : CaptureSources.Both;
            _app.Change(s => s.CaptureSource = source);
        }

        // ---- Extras ----

        private void StartupToggle_Click(object sender, RoutedEventArgs e)
        {
            var on = StartupToggle.IsChecked == true;
            _app.Change(s => s.StartWithWindows = on);
        }

        private void PopupToggle_Click(object sender, RoutedEventArgs e)
        {
            var on = PopupToggle.IsChecked == true;
            _app.Change(s => s.SavedPopup = on);
        }

        private void SoundToggle_Click(object sender, RoutedEventArgs e)
        {
            var on = SoundToggle.IsChecked == true;
            _app.Change(s => s.Sound = on);
            if (on) Sounds.PlaySaved();
        }

        private void PinToggle_Click(object sender, RoutedEventArgs e)
        {
            if (PinToggle.IsChecked == true)
            {
                var pin = PinWindow.AskNew(this);
                if (pin == null) PinToggle.IsChecked = false;
                else _app.Change(s => s.PinHash = Pin.Hash(pin));
            }
            else
            {
                if (PinWindow.Check(this, _app.Settings.PinHash, "Enter your PIN to turn it off.")) _app.Change(s => s.PinHash = "");
                else PinToggle.IsChecked = true;
            }
        }

        // ---- Footer ----

        private void Quit_Click(object sender, RoutedEventArgs e)
        {
            _app.Quit();
        }

        private void GitHub_Click(object sender, RoutedEventArgs e)
        {
            Shell.Open(RepoUrl);
        }

        // ---- Jokes ----

        private void JokeNote_Click(object sender, MouseButtonEventArgs e)
        {
            ShowJoke(_app.NextJoke());

            // A little bounce so the click feels alive.
            var bounce = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(320) };
            bounce.KeyFrames.Add(new EasingDoubleKeyFrame(0.94, KeyTime.FromPercent(0.3)));
            bounce.KeyFrames.Add(new EasingDoubleKeyFrame(1.03, KeyTime.FromPercent(0.65)));
            bounce.KeyFrames.Add(new EasingDoubleKeyFrame(1, KeyTime.FromPercent(1)));
            NoteScale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleXProperty, bounce);
            NoteScale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleYProperty, bounce);

            var wiggle = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(420) };
            wiggle.KeyFrames.Add(new EasingDoubleKeyFrame(-11, KeyTime.FromPercent(0.3)));
            wiggle.KeyFrames.Add(new EasingDoubleKeyFrame(-6, KeyTime.FromPercent(0.65)));
            wiggle.KeyFrames.Add(new EasingDoubleKeyFrame(-8, KeyTime.FromPercent(1)));
            NoteTilt.BeginAnimation(System.Windows.Media.RotateTransform.AngleProperty, wiggle);
        }

        private void ShowJoke(JokePick pick)
        {
            if (pick == null)
            {
                JokeNote.Visibility = Visibility.Collapsed;
                return;
            }

            JokeText.Text = pick.Joke.Text;
            JokeComment.Text = pick.StartedOver
                ? "You've read all " + pick.Total.ToString("N0", CultureInfo.CurrentCulture) + " jokes. I'm out, so I shuffled the deck. Act surprised."
                : JokeBank.CommentFor(pick.Joke);
            JokeComment.Visibility = string.IsNullOrEmpty(JokeComment.Text) ? Visibility.Collapsed : Visibility.Visible;
            JokeCounter.Text = ("Click for another • " + pick.SeenCount.ToString("N0", CultureInfo.CurrentCulture) +
                " of " + pick.Total.ToString("N0", CultureInfo.CurrentCulture) + " seen").ToUpperInvariant();
        }
    }
}
