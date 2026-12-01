using System;
using System.Windows;
using System.Windows.Media.Animation;

namespace SnipKeep.Views
{
    /// <summary>Asks for the app PIN, or for a new one.</summary>
    public partial class PinWindow : SnipKeepWindow
    {
        private readonly bool _isNew;
        private readonly string _storedHash;

        private PinWindow(Window owner, bool isNew, string storedHash, string hint)
        {
            InitializeComponent();
            if (owner != null) Owner = owner;
            else
            {
                // Opened from the tray or the hotkey: stand on its own.
                WindowStartupLocation = WindowStartupLocation.CenterScreen;
                ShowInTaskbar = true;
                Topmost = true;
            }
            _isNew = isNew;
            _storedHash = storedHash;
            Theming.ApplyTitleBar(this);

            Heading.Text = isNew ? "Pick a PIN" : "What's the PIN?";
            Hint.Text = hint;
            RepeatBox.Visibility = isNew ? Visibility.Visible : Visibility.Collapsed;
            OkButton.Content = isNew ? "Save PIN" : "Unlock";
            ForgotText.Text = isNew
                ? "I can't recover it if you forget it. Write it down somewhere safe (not in a screenshot)."
                : "Forgot it? Delete settings.json in %APPDATA%\\SnipKeep. Your snips stay safe.";
            Loaded += (s, e) => PinBox.Focus();
        }

        /// <summary>Asks for a new PIN twice. Returns the PIN, or null if the user cancelled.</summary>
        internal static string AskNew(Window owner)
        {
            var window = new PinWindow(owner, true, null, "4 to 12 digits. I'll ask for it before opening your snips or settings.");
            return window.ShowDialog() == true ? window.PinBox.Password : null;
        }

        /// <summary>Asks for the PIN until it is right or the user cancels. Returns true when it was right.</summary>
        internal static bool Check(Window owner, string storedHash, string hint)
        {
            if (string.IsNullOrEmpty(storedHash)) return true;
            var window = new PinWindow(owner, false, storedHash, hint);
            return window.ShowDialog() == true;
        }

        private void Ok_Click(object sender, RoutedEventArgs e)
        {
            var pin = PinBox.Password;
            if (_isNew)
            {
                if (!Pin.IsValidFormat(pin)) { Fail("A PIN is 4 to 12 digits. Numbers only."); return; }
                if (pin != RepeatBox.Password) { Fail("Those two don't match. Try again?"); return; }
            }
            else if (!Pin.Verify(pin, _storedHash))
            {
                Fail("Nope, that's not it.");
                PinBox.Clear();
                return;
            }
            DialogResult = true;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        private void Fail(string message)
        {
            ErrorText.Text = message;
            ErrorText.Visibility = Visibility.Visible;

            var shake = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(360) };
            foreach (var x in new[] { -10.0, 9, -7, 5, -3, 0 }) shake.KeyFrames.Add(new LinearDoubleKeyFrame(x));
            ShakeMove.BeginAnimation(System.Windows.Media.TranslateTransform.XProperty, shake);
            PinBox.Focus();
        }
    }
}
