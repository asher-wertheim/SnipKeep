using System;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace SnipKeep.Views
{
    /// <summary>The 3-screen installer: welcome and privacy, a few choices, then the folder.</summary>
    public partial class SetupWindow : SnipKeepWindow
    {
        private int _page = 1;

        public SetupWindow()
        {
            InitializeComponent();
            Theming.ApplyTitleBar(this);
            VersionText.Text = "SnipKeep • version " + SnipKeepApp.Version;

            // An update keeps the earlier choices.
            var store = SettingsStore.ForCurrentUser();
            var settings = store.Load();
            if (Installer.IsInstalled && store.Exists)
            {
                WelcomeTitle.Text = "Welcome back!";
                WelcomeText.Text = "This updates SnipKeep to version " + SnipKeepApp.Version + ". Your settings and snips stay right where they are.";
                StartupToggle.IsChecked = settings.StartWithWindows;
                TrayToggle.IsChecked = settings.TrayIcon;
                DesktopToggle.IsChecked = File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "SnipKeep.lnk"));
            }
            SetFolder(settings.Folder);
            ShowPage(1);
        }

        private void ShowPage(int page)
        {
            _page = page;
            Page1.Visibility = page == 1 ? Visibility.Visible : Visibility.Collapsed;
            Page2.Visibility = page == 2 ? Visibility.Visible : Visibility.Collapsed;
            Page3.Visibility = page == 3 ? Visibility.Visible : Visibility.Collapsed;
            PageDone.Visibility = page == 4 ? Visibility.Visible : Visibility.Collapsed;

            var on = (Brush)FindResource("Brush.Brand");
            var off = (Brush)FindResource("Brush.Line");
            Dot1.Background = page >= 1 ? on : off;
            Dot2.Background = page >= 2 ? on : off;
            Dot3.Background = page >= 3 ? on : off;

            BackButton.Content = page == 1 ? "Maybe later" : "← Back";
            BackButton.Visibility = page == 4 ? Visibility.Collapsed : Visibility.Visible;
            NextButton.Content = page == 3 ? (Installer.IsInstalled ? "Update and start" : "Install and start")
                : page == 4 ? "Done"
                : page == 1 ? "Let's go →" : "Next →";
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

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            if (_page == 1) Close();
            else ShowPage(_page - 1);
        }

        private void Next_Click(object sender, RoutedEventArgs e)
        {
            if (_page < 3)
            {
                ShowPage(_page + 1);
                return;
            }
            if (_page == 4)
            {
                Close();
                return;
            }

            try
            {
                Mouse.OverrideCursor = Cursors.Wait;
                Installer.Install(new InstallOptions
                {
                    Folder = FolderBox.Text,
                    StartWithWindows = StartupToggle.IsChecked == true,
                    DesktopIcon = DesktopToggle.IsChecked == true,
                    TrayIcon = TrayToggle.IsChecked == true,
                });
                Installer.Launch();
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is System.ComponentModel.Win32Exception)
            {
                Mouse.OverrideCursor = null;
                MessageBox.Show(this, "I couldn't install myself. " + ex.Message, "SnipKeep Setup", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            finally
            {
                Mouse.OverrideCursor = null;
            }

            ShowPage(4);
            DoneMascot.Wave();
        }
    }
}
