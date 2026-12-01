using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SnipKeep
{
    /// <summary>Listens for a global hotkey, by default Ctrl+Alt+S.</summary>
    internal sealed class HotkeyListener : NativeWindow, IDisposable
    {
        private const int WM_HOTKEY = 0x0312;
        private const int Id = 0x534B; // "SK"
        private const uint MOD_ALT = 0x1, MOD_CONTROL = 0x2, MOD_SHIFT = 0x4, MOD_WIN = 0x8, MOD_NOREPEAT = 0x4000;

        private bool _registered;

        public event EventHandler Pressed;

        public HotkeyListener()
        {
            CreateHandle(new CreateParams { Caption = "SnipKeep hotkey", Parent = new IntPtr(-3) });
        }

        /// <summary>Registers a hotkey like "Ctrl+Alt+S". Returns false when it is taken by another app or not valid.</summary>
        public bool Register(string hotkey)
        {
            Unregister();
            uint modifiers;
            Keys key;
            if (!TryParse(hotkey, out modifiers, out key)) return false;
            _registered = RegisterHotKey(Handle, Id, modifiers | MOD_NOREPEAT, (uint)key);
            return _registered;
        }

        public void Unregister()
        {
            if (_registered) UnregisterHotKey(Handle, Id);
            _registered = false;
        }

        internal static bool TryParse(string text, out uint modifiers, out Keys key)
        {
            modifiers = 0;
            key = Keys.None;
            if (string.IsNullOrWhiteSpace(text)) return false;

            foreach (var raw in text.Split('+'))
            {
                var part = raw.Trim();
                switch (part.ToLowerInvariant())
                {
                    case "ctrl": case "control": modifiers |= MOD_CONTROL; break;
                    case "alt": modifiers |= MOD_ALT; break;
                    case "shift": modifiers |= MOD_SHIFT; break;
                    case "win": modifiers |= MOD_WIN; break;
                    default:
                        Keys parsed;
                        if (!Enum.TryParse(part, true, out parsed)) return false;
                        key = parsed;
                        break;
                }
            }
            return key != Keys.None && modifiers != 0;
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_HOTKEY && m.WParam.ToInt32() == Id)
            {
                var handler = Pressed;
                if (handler != null) handler(this, EventArgs.Empty);
                return;
            }
            base.WndProc(ref m);
        }

        public void Dispose()
        {
            Unregister();
            if (Handle != IntPtr.Zero) DestroyHandle();
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterHotKey(IntPtr hwnd, int id, uint modifiers, uint key);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnregisterHotKey(IntPtr hwnd, int id);
    }
}
