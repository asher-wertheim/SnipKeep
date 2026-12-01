using System;
using System.Drawing;
using System.Windows.Forms;

namespace SnipKeep
{
    /// <summary>The optional tray icon with quick actions. Off by default.</summary>
    internal sealed class TrayIcon : IDisposable
    {
        private readonly SnipKeepApp _app;
        private readonly NotifyIcon _icon;
        private readonly ContextMenuStrip _menu;
        private readonly ToolStripMenuItem _status;
        private readonly ToolStripMenuItem _pause;
        private readonly ToolStripMenuItem _resume;

        public TrayIcon(SnipKeepApp app, Icon icon)
        {
            _app = app;
            _menu = new ContextMenuStrip { Font = new Font("Segoe UI", 10f), ShowImageMargin = false, Padding = new Padding(4) };
            _menu.Renderer = new ToolStripProfessionalRenderer(new SoftColors());

            _status = new ToolStripMenuItem("SnipKeep") { Enabled = false };
            _pause = new ToolStripMenuItem("Pause");
            _pause.DropDownItems.Add("For 15 minutes", null, (s, e) => _app.PauseFor(TimeSpan.FromMinutes(15)));
            _pause.DropDownItems.Add("For 1 hour", null, (s, e) => _app.PauseFor(TimeSpan.FromHours(1)));
            _pause.DropDownItems.Add("Until SnipKeep restarts", null, (s, e) => _app.PauseUntilRestart());
            _pause.DropDownItems.Add("Until I say so", null, (s, e) => _app.PauseUntilResumed());
            _resume = new ToolStripMenuItem("Resume", null, (s, e) => _app.Resume());

            _menu.Items.Add(_status);
            _menu.Items.Add(new ToolStripSeparator());
            _menu.Items.Add(_pause);
            _menu.Items.Add(_resume);
            _menu.Items.Add("Open folder", null, (s, e) => _app.OpenFolder(null));
            _menu.Items.Add("Change folder...", null, (s, e) => _app.ChangeFolderFromTray());
            _menu.Items.Add(new ToolStripSeparator());
            _menu.Items.Add("Settings", null, (s, e) => _app.ShowWindow());
            _menu.Items.Add("Quit SnipKeep", null, (s, e) => _app.Quit());
            _menu.Opening += (s, e) => Refresh();

            _icon = new NotifyIcon { Icon = icon, Text = "SnipKeep", ContextMenuStrip = _menu, Visible = true };
            _icon.MouseClick += (s, e) =>
            {
                if (e.Button == MouseButtons.Left) _app.ShowWindow();
            };
            Refresh();
        }

        public void Refresh()
        {
            var paused = _app.IsPaused;
            _status.Text = paused ? "SnipKeep is taking a break" : "SnipKeep is saving your snips";
            _pause.Visible = !paused;
            _resume.Visible = paused;
            _icon.Text = paused ? "SnipKeep (paused)" : "SnipKeep";
        }

        public void Dispose()
        {
            _icon.Visible = false;
            _icon.Dispose();
            _menu.Dispose();
        }

        private sealed class SoftColors : ProfessionalColorTable
        {
            private static readonly Color Brand = Color.FromArgb(0xE6, 0xF8, 0xF1);
            private static readonly Color Line = Color.FromArgb(0xE3, 0xE8, 0xE6);
            public override Color MenuItemSelected { get { return Brand; } }
            public override Color MenuItemBorder { get { return Brand; } }
            public override Color MenuBorder { get { return Line; } }
            public override Color ToolStripDropDownBackground { get { return Color.White; } }
            public override Color SeparatorDark { get { return Line; } }
            public override Color SeparatorLight { get { return Color.White; } }
        }
    }
}
