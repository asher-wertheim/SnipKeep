using System.ComponentModel;
using System.Windows;
using System.Windows.Media;

namespace SnipKeep.Views
{
    /// <summary>First-run window: asks where screenshots should go.</summary>
    public partial class WelcomeWindow : SnipKeepWindow
    {
        private readonly SnipKeepApp _app;
        private bool _done;

        internal WelcomeWindow(SnipKeepApp app)
        {
            _app = app;
            InitializeComponent();
            Theming.ApplyTitleBar(this);
            VersionText.Text = "SnipKeep • version " + SnipKeepApp.Version;
            SetFolder(app.Settings.Folder);
        }

        private void SetFolder(string folder)
        {
            FolderBox.Text = folder;
            var service = CloudGuard.SyncedBy(folder, CloudGuard.KnownSyncRoots());
            CloudIcon.Source = (ImageSource)FindResource(service == null ? "Image.Shield" : "Image.Warning");
            CloudText.Foreground = (Brush)FindResource(service == null ? "Brush.BrandText" : "Brush.Text");
            CloudText.Text = service == null
                ? "Not synced to the cloud. Your snips stay home."
                : "Heads up: " + service + " syncs this folder, so your snips would leave this PC.";
        }

        private void Change_Click(object sender, RoutedEventArgs e)
        {
            var picked = FolderPicker.Pick(this, FolderBox.Text);
            if (picked != null) SetFolder(picked);
        }

        private void Done_Click(object sender, RoutedEventArgs e)
        {
            if (Finish()) Close();
        }

        private bool Finish()
        {
            var error = _app.CompleteWelcome(FolderBox.Text);
            if (error != null)
            {
                MessageBox.Show(this, error, "SnipKeep", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            _done = true;
            return true;
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            // Closing without "Let's go!" keeps the folder shown, so SnipKeep is never left half set up.
            if (!_done && !_app.IsQuitting && !Finish()) e.Cancel = true;
            base.OnClosing(e);
        }
    }
}
