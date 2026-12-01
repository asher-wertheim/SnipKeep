using System;
using System.Collections.Generic;
using System.Linq;

namespace SnipKeep
{
    internal enum ClipSource
    {
        NotAnImage,
        SnipTool,
        PrintScreen,
        OtherApp,
    }

    /// <summary>
    /// Decides whether a clipboard update is a real screenshot, from the program that owns the
    /// clipboard and the formats it holds.
    /// </summary>
    /// <remarks>
    /// Seen on Windows 10 22H2 (capture log, Nov 30, 2026): Windows hands both kinds of screenshot to a
    /// system service (svchost), so the owner alone cannot tell them apart. The formats can:
    /// Win+Shift+S gives "Preferred DropEffect, Bitmap, PNG";
    /// Print Screen gives "Bitmap, PNG, CanUploadToCloudClipboard, CanIncludeInClipboardHistory".
    /// On other setups the snip tool owns the clipboard itself, which is checked first.
    /// </remarks>
    internal static class CaptureRule
    {
        private static readonly string[] SnipToolProcesses =
        {
            "ScreenClippingHost", // Win+Shift+S on Windows 10 and 11
            "ScreenSketch",       // Snip & Sketch app on Windows 10
            "SnippingTool",       // Snipping Tool app on Windows 11
        };

        // Windows itself: no owner window, or the clipboard service that runs inside svchost.
        private static readonly string[] SystemOwners = { "", "svchost" };

        // Browsers, Office and File Explorer add these when you copy an image or a file.
        private static readonly string[] CopiedContentFormats =
        {
            "HTML Format", "FileDrop", "FileName", "FileNameW", "Shell IDList Array", "Rich Text Format",
            "Art::GVML ClipFormat", "Office Drawing Shape Format", "Embed Source", "Object Descriptor", "Link Source",
        };

        // Only the snip tool adds this next to a bare image (no FileDrop, so it is not a file copy).
        private const string SnipMarker = "Preferred DropEffect";

        private static readonly string[] ImageFormats = { "Bitmap", "DeviceIndependentBitmap", "Format17", "PNG" };

        // Apps such as password managers set this to ask clipboard tools to skip the content.
        private const string ExcludeFromMonitoring = "ExcludeClipboardContentFromMonitorProcessing";

        /// <param name="formats">The clipboard formats, as reported by the clipboard.</param>
        /// <param name="ownerProcess">Process name of the clipboard owner window, without ".exe", or null when there is no owner.</param>
        public static ClipSource Classify(IEnumerable<string> formats, string ownerProcess)
        {
            var set = new HashSet<string>(formats ?? Enumerable.Empty<string>(), StringComparer.OrdinalIgnoreCase);
            if (set.Contains(ExcludeFromMonitoring) || !ImageFormats.Any(set.Contains)) return ClipSource.NotAnImage;

            var owner = (ownerProcess ?? "").Trim();
            if (owner.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) owner = owner.Substring(0, owner.Length - 4);

            if (SnipToolProcesses.Any(p => string.Equals(p, owner, StringComparison.OrdinalIgnoreCase))) return ClipSource.SnipTool;

            var fromWindows = SystemOwners.Any(p => string.Equals(p, owner, StringComparison.OrdinalIgnoreCase));
            if (!fromWindows || CopiedContentFormats.Any(set.Contains)) return ClipSource.OtherApp;

            return set.Contains(SnipMarker) ? ClipSource.SnipTool : ClipSource.PrintScreen;
        }

        public static bool ShouldSave(ClipSource source, string captureSource)
        {
            switch (source)
            {
                case ClipSource.SnipTool:
                    return captureSource != CaptureSources.PrintScreen;
                case ClipSource.PrintScreen:
                    return captureSource != CaptureSources.SnipTool;
                default:
                    return false;
            }
        }
    }
}
