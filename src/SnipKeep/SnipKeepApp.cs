using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using SnipKeep.Views;
using Forms = System.Windows.Forms;

namespace SnipKeep
{
    /// <summary>
    /// The running app. Owns the clipboard watcher, the settings, the jokes and the windows.
    /// Runs with no visible window until the user opens SnipKeep.
    /// </summary>
    internal sealed class SnipKeepApp
    {
        // Snip tools can update the clipboard more than once per snip. Wait briefly, then read it once.
        private const int SettleDelayMs = 150;
        private const int MaxClipboardAttempts = 4;

        private readonly Application _wpf;
        private readonly SettingsStore _store;
        private readonly Settings _settings;
        private readonly ClipboardWatcher _watcher;
        private readonly HotkeyListener _hotkey;
        private readonly ImageWriter _writer = new ImageWriter();
        private readonly Notifier _notifier;
        private readonly DispatcherTimer _settle;
        private readonly DispatcherTimer _resume;
        private readonly RegisteredWaitHandle _showWait;
        private readonly RegisteredWaitHandle _quitWait;
        private readonly Icon _icon;

        private JokeBank _jokes;
        private TrayIcon _tray;
        private Task _saveQueue = Task.FromResult(0);
        private int _clipboardAttempts;
        private bool _ready;
        private bool _pausedUntilRestart;
        private Window _window;

        public event EventHandler StateChanged;

        public SnipKeepApp(Application wpf, bool background, bool afterInstall, WaitHandle showSignal, WaitHandle quitSignal)
        {
            _wpf = wpf;
            _icon = LoadIcon();
            _notifier = new Notifier(_icon);
            _store = SettingsStore.ForCurrentUser();
            _ready = _store.Exists;
            _settings = _store.Load();

            Theming.Initialize(_settings.Theme);

            // Keep the startup entry pointing at this exe, for example after the portable exe was moved.
            if (_ready) StartupRegistry.Apply(_settings.StartWithWindows, ExePath);

            _settle = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(SettleDelayMs) };
            _settle.Tick += (s, e) => ReadClipboard();

            _resume = new DispatcherTimer();
            _resume.Tick += (s, e) => CheckPauseExpired();
            UpdateResumeTimer();

            _watcher = new ClipboardWatcher();
            _watcher.ClipboardChanged += (s, e) => OnClipboardChanged();

            _hotkey = new HotkeyListener();
            _hotkey.Pressed += (s, e) => OpenLatest();
            _hotkey.Register(_settings.LatestHotkey);

            UpdateTray();

            var dispatcher = _wpf.Dispatcher;
            _showWait = ThreadPool.RegisterWaitForSingleObject(showSignal, (s, t) => dispatcher.BeginInvoke(new Action(ShowWindow)), null, Timeout.Infinite, false);
            _quitWait = ThreadPool.RegisterWaitForSingleObject(quitSignal, (s, t) => dispatcher.BeginInvoke(new Action(Quit)), null, Timeout.Infinite, true);

            if (afterInstall && _ready)
            {
                // Setup already asked everything. Say hi and stay out of the way.
                _notifier.Show("SnipKeep is on!", "Press Win+Shift+S to try it.", Forms.ToolTipIcon.None, ShowWindow);
            }
            else if (!_ready || !background)
            {
                ShowWindow();
            }
        }

        public Settings Settings
        {
            get { return _settings; }
        }

        public bool IsQuitting { get; private set; }

        public DateTime? LastSaved { get; private set; }

        private string LastSavedPath { get; set; }

        public static string ExePath
        {
            get { return Assembly.GetExecutingAssembly().Location; }
        }

        public static string Version
        {
            get
            {
                var v = typeof(SnipKeepApp).Assembly.GetName().Version;
                return v.Major + "." + v.Minor + "." + v.Build;
            }
        }

        // ---- Windows ----

        public void ShowWindow()
        {
            if (IsQuitting) return;

            if (_window != null)
            {
                if (_window.WindowState == WindowState.Minimized) _window.WindowState = WindowState.Normal;
                _window.Activate();
                return;
            }

            if (_ready && !PinWindow.Check(null, _settings.PinHash, "Enter your PIN to open SnipKeep.")) return;

            _window = _ready ? (Window)new SettingsWindow(this) : new WelcomeWindow(this);
            _window.Closed += (s, e) => _window = null;
            _window.Show();
            _window.Activate();
        }

        /// <summary>Called by the welcome window. Returns an error message, or null on success.</summary>
        public string CompleteWelcome(string folder)
        {
            try
            {
                Directory.CreateDirectory(folder);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is NotSupportedException)
            {
                return "I couldn't use that folder. " + ex.Message;
            }

            _settings.Folder = folder;
            if (!SaveSettings()) return "I couldn't save my settings. Is your user folder read-only?";

            _ready = true;
            StartupRegistry.Apply(_settings.StartWithWindows, ExePath);
            _notifier.Show("SnipKeep is on!", "Press Win+Shift+S to try it.", Forms.ToolTipIcon.None, null);
            return null;
        }

        // ---- Settings ----

        public void Change(Action<Settings> change)
        {
            var before = new
            {
                _settings.StartWithWindows,
                _settings.Theme,
                _settings.TrayIcon,
                _settings.LatestHotkey,
            };

            change(_settings);
            SaveSettings();

            if (_settings.StartWithWindows != before.StartWithWindows) StartupRegistry.Apply(_settings.StartWithWindows, ExePath);
            if (_settings.Theme != before.Theme) Theming.Apply(_settings.Theme);
            if (_settings.TrayIcon != before.TrayIcon) UpdateTray();
            if (_settings.LatestHotkey != before.LatestHotkey) _hotkey.Register(_settings.LatestHotkey);
            OnStateChanged();
        }

        private bool SaveSettings()
        {
            try
            {
                _store.Save(_settings);
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                _notifier.Show("I couldn't save your settings", ex.Message, Forms.ToolTipIcon.Error, null);
                return false;
            }
        }

        /// <summary>Name of the cloud service that syncs the folder, or null when it is a local folder.</summary>
        public string CloudSyncName()
        {
            return CloudGuard.SyncedBy(_settings.Folder, CloudGuard.KnownSyncRoots());
        }

        private void UpdateTray()
        {
            if (_settings.TrayIcon && _tray == null) _tray = new TrayIcon(this, _icon);
            if (!_settings.TrayIcon && _tray != null)
            {
                _tray.Dispose();
                _tray = null;
            }
        }

        public void ChangeFolderFromTray()
        {
            var picked = FolderPicker.Pick(_window, _settings.Folder);
            if (picked != null) Change(s => s.Folder = picked);
        }

        // ---- Jokes ----

        public JokePick NextJoke()
        {
            if (!_settings.Jokes) return null;
            if (_jokes == null) _jokes = LoadJokes();
            var pick = _jokes.Next();
            SaveSeenJokes();
            return pick;
        }

        private static string SeenJokesPath
        {
            get { return Path.Combine(SettingsStore.AppDataFolder, "jokes-seen.json"); }
        }

        private static JokeBank LoadJokes()
        {
            IList<Joke> jokes;
            using (var stream = typeof(SnipKeepApp).Assembly.GetManifestResourceStream("jokes.json"))
            {
                jokes = stream == null ? new List<Joke>() : JokeBank.Parse(stream);
            }

            IList<string> seen = new List<string>();
            try
            {
                if (File.Exists(SeenJokesPath)) seen = JokeBank.ParseSeen(File.ReadAllText(SeenJokesPath));
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is System.Runtime.Serialization.SerializationException)
            {
                // A damaged list only means some jokes may show again.
            }
            return new JokeBank(jokes, seen, new Random());
        }

        private void SaveSeenJokes()
        {
            try
            {
                AtomicFile.WriteAllText(SeenJokesPath, JokeBank.SerializeSeen(_jokes.SeenIds));
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                // Not worth bothering the user about.
            }
        }

        // ---- Pause ----

        public bool IsPaused
        {
            get
            {
                if (_pausedUntilRestart) return true;
                if (!_settings.Paused) return false;
                var until = _settings.PausedUntilTime;
                return !until.HasValue || until.Value > DateTime.Now;
            }
        }

        /// <summary>The time saving resumes, or null when the pause has no end time.</summary>
        public DateTime? PausedUntil
        {
            get { return _pausedUntilRestart ? null : _settings.PausedUntilTime; }
        }

        public bool PausedUntilRestart
        {
            get { return _pausedUntilRestart; }
        }

        public void PauseFor(TimeSpan duration)
        {
            SetPause(false, true, DateTime.Now + duration);
        }

        /// <summary>Pauses until SnipKeep restarts, for example after signing out or restarting Windows.</summary>
        public void PauseUntilRestart()
        {
            SetPause(true, false, null);
        }

        public void PauseUntilResumed()
        {
            SetPause(false, true, null);
        }

        public void Resume()
        {
            SetPause(false, false, null);
        }

        private void SetPause(bool untilRestart, bool paused, DateTime? until)
        {
            _pausedUntilRestart = untilRestart;
            Change(s =>
            {
                s.Paused = paused;
                s.PausedUntilTime = until;
            });
            UpdateResumeTimer();
            if (_tray != null) _tray.Refresh();
        }

        private void CheckPauseExpired()
        {
            if (_settings.Paused && !IsPaused) Resume();
            else UpdateResumeTimer();
        }

        private void UpdateResumeTimer()
        {
            _resume.Stop();
            var until = _settings.Paused ? _settings.PausedUntilTime : null;
            if (!until.HasValue) return;

            var ms = (until.Value - DateTime.Now).TotalMilliseconds;
            _resume.Interval = TimeSpan.FromMilliseconds(Math.Max(1000, Math.Min(ms + 500, int.MaxValue)));
            _resume.Start();
        }

        // ---- Saving ----

        private void OnClipboardChanged()
        {
            _clipboardAttempts = 0;
            _settle.Stop();
            _settle.Start();
        }

        private void ReadClipboard()
        {
            _settle.Stop();
            if (!_ready || IsPaused) return;

            Image image;
            try
            {
                image = TryGetScreenshot();
            }
            catch (ExternalException)
            {
                // Another app has the clipboard open. Try again shortly.
                if (++_clipboardAttempts < MaxClipboardAttempts) _settle.Start();
                return;
            }
            if (image == null) return;

            var request = new SaveRequest
            {
                Folder = _settings.Folder,
                NamePattern = _settings.NamePattern,
                FileType = _settings.FileType,
                MonthFolders = _settings.MonthFolders,
                Time = DateTime.Now,
            };
            var dispatcher = _wpf.Dispatcher;
            _saveQueue = _saveQueue.ContinueWith(
                _ =>
                {
                    var result = _writer.Save(image, request);
                    dispatcher.BeginInvoke(new Action(() => OnSaved(result)));
                },
                TaskScheduler.Default);
        }

        private Image TryGetScreenshot()
        {
            // Read the owner first: it tells us who put this content on the clipboard.
            var owner = ClipboardOwner.ProcessName();
            var data = Forms.Clipboard.GetDataObject();
            if (data == null) return null;

            var formats = data.GetFormats(false);
            var source = CaptureRule.Classify(formats, owner);
            var save = CaptureRule.ShouldSave(source, _settings.CaptureSource);
            CaptureLog.Write(owner, formats, source, save);
            if (!save) return null;

            var image = data.GetDataPresent(Forms.DataFormats.Bitmap) ? data.GetData(Forms.DataFormats.Bitmap, true) as Image : null;
            if (image != null) return image;

            if (formats.Contains("PNG"))
            {
                var stream = data.GetData("PNG") as Stream;
                if (stream != null)
                {
                    using (stream)
                    using (var decoded = Image.FromStream(stream))
                    {
                        return new Bitmap(decoded);
                    }
                }
            }
            return null;
        }

        private void OnSaved(SaveResult result)
        {
            if (result.Status == SaveStatus.Failed)
            {
                var missing = result.Error is DirectoryNotFoundException;
                _notifier.Show(missing ? "Your folder vanished. Spooky." : "I couldn't save that snip",
                    missing ? "Click to pick a new folder." : "Click to check your folder in settings.",
                    Forms.ToolTipIcon.Error, ShowWindow);
                return;
            }
            if (result.Status != SaveStatus.Saved) return;

            LastSaved = DateTime.Now;
            LastSavedPath = result.Path;
            if (_settings.Sound) Sounds.PlaySaved();

            var path = result.Path;
            if (!_settings.FirstSaveShown)
            {
                Change(s => s.FirstSaveShown = true);
                _notifier.Show("Your first snip is safe!", "Click to see where it lives.", Forms.ToolTipIcon.None, () => Shell.Reveal(path));
            }
            else if (_settings.SavedPopup)
            {
                _notifier.Show("Saved!", Path.GetFileName(path), Forms.ToolTipIcon.None, () => Shell.Reveal(path));
            }
            OnStateChanged();
        }

        // ---- Shell ----

        public void OpenFolder(Window owner)
        {
            if (!PinWindow.Check(owner, _settings.PinHash, "Enter your PIN to open your snips.")) return;
            if (Directory.Exists(_settings.Folder)) Shell.OpenFolder(_settings.Folder);
            else _notifier.Show("Your folder vanished. Spooky.", "Click to pick a new folder.", Forms.ToolTipIcon.Warning, ShowWindow);
        }

        /// <summary>Opens the newest screenshot (the hotkey).</summary>
        private void OpenLatest()
        {
            var path = LastSavedPath;
            if (path == null || !File.Exists(path)) path = FindNewestScreenshot(_settings.Folder);
            if (path == null)
            {
                _notifier.Show("No snips yet", "Press Win+Shift+S and I'll catch the first one.", Forms.ToolTipIcon.None, null);
                return;
            }
            if (!PinWindow.Check(_window, _settings.PinHash, "Enter your PIN to open your snip.")) return;
            Shell.Open(path);
        }

        private static string FindNewestScreenshot(string folder)
        {
            try
            {
                if (!Directory.Exists(folder)) return null;
                return new DirectoryInfo(folder)
                    .EnumerateFiles("*.*", SearchOption.AllDirectories)
                    .Where(f => f.Extension.Equals(".png", StringComparison.OrdinalIgnoreCase) || f.Extension.Equals(".jpg", StringComparison.OrdinalIgnoreCase))
                    .OrderByDescending(f => f.LastWriteTimeUtc)
                    .Select(f => f.FullName)
                    .FirstOrDefault();
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                return null;
            }
        }

        // ---- Lifetime ----

        public void Quit()
        {
            if (IsQuitting) return;
            IsQuitting = true;

            if (_window != null) _window.Close();
            _showWait.Unregister(null);
            _quitWait.Unregister(null);
            _watcher.Dispose();
            _hotkey.Dispose();
            _settle.Stop();
            _resume.Stop();
            _notifier.Dispose();
            if (_tray != null) _tray.Dispose();

            // Let a save that is still running finish.
            _saveQueue.Wait(TimeSpan.FromSeconds(5));
            _wpf.Shutdown();
        }

        private void OnStateChanged()
        {
            var handler = StateChanged;
            if (handler != null) handler(this, EventArgs.Empty);
        }

        private static Icon LoadIcon()
        {
            using (var stream = typeof(SnipKeepApp).Assembly.GetManifestResourceStream("SnipKeep.ico"))
            {
                return stream != null ? new Icon(stream) : SystemIcons.Application;
            }
        }
    }
}
