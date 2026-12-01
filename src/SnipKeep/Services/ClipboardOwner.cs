using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace SnipKeep
{
    /// <summary>Finds which program put the current content on the clipboard.</summary>
    internal static class ClipboardOwner
    {
        /// <summary>Process name without ".exe", or null when the clipboard has no owner window.</summary>
        public static string ProcessName()
        {
            var hwnd = GetClipboardOwner();
            if (hwnd == IntPtr.Zero) return null;

            uint pid;
            GetWindowThreadProcessId(hwnd, out pid);
            if (pid == 0) return null;

            try
            {
                using (var process = Process.GetProcessById((int)pid))
                {
                    return process.ProcessName;
                }
            }
            catch (ArgumentException)
            {
                return null; // The owner already exited.
            }
            catch (InvalidOperationException)
            {
                return null;
            }
        }

        [DllImport("user32.dll")]
        private static extern IntPtr GetClipboardOwner();

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint processId);
    }
}
