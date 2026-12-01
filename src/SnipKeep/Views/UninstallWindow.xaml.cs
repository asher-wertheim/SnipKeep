using System;
using System.IO;
using System.Windows;
using System.Windows.Input;

namespace SnipKeep.Views
{
    /// <summary>Shown when the user uninstalls SnipKeep from Settings > Apps.</summary>
    public partial class UninstallWindow : SnipKeepWindow
    {
        public UninstallWindow()
        {
            InitializeComponent();
            Theming.ApplyTitleBar(this);
            VersionText.Text = "SnipKeep • version " + SnipKeepApp.Version;
        }

        private void Keep_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void Uninstall_Click(object sender, RoutedEventArgs e)
        {
            var folder = SettingsStore.ForCurrentUser().Load().Folder;
            try
            {
                Mouse.OverrideCursor = Cursors.Wait;
                Installer.Uninstall(KeepToggle.IsChecked == true);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is System.ComponentModel.Win32Exception)
            {
                MessageBox.Show(this, "I couldn't remove everything. " + ex.Message, "SnipKeep", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            finally
            {
                Mouse.OverrideCursor = null;
            }

            AskPanel.Visibility = Visibility.Collapsed;
            DonePanel.Visibility = Visibility.Visible;
            DoneText.Text = "SnipKeep is gone. Your snips are still in " + folder + ".";
            Mascot.Wave();
        }
    }
}
