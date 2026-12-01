using Xunit;

namespace SnipKeep.Tests
{
    public class CaptureRuleTests
    {
        private static readonly string[] Snip = { "Bitmap", "DeviceIndependentBitmap", "Format17", "PNG" };
        private static readonly string[] Browser = { "HTML Format", "Bitmap", "DeviceIndependentBitmap", "Format17" };
        private static readonly string[] Word = { "Art::GVML ClipFormat", "Office Drawing Shape Format", "Bitmap", "PNG" };
        private static readonly string[] Text = { "UnicodeText", "Text", "Locale" };

        [Theory]
        [InlineData("ScreenClippingHost")]
        [InlineData("ScreenClippingHost.exe")]
        [InlineData("screensketch")]
        [InlineData("SnippingTool")]
        public void SnipToolIsRecognized(string owner)
        {
            Assert.Equal(ClipSource.SnipTool, CaptureRule.Classify(Snip, owner));
        }

        // Real formats from the capture log on Windows 10 22H2, where svchost owns both kinds of screenshot.
        private static readonly string[] Win10Snip = { "Preferred DropEffect", "Bitmap", "PNG" };
        private static readonly string[] Win10PrintScreen = { "Bitmap", "PNG", "CanUploadToCloudClipboard", "CanIncludeInClipboardHistory" };

        [Fact]
        public void Windows10SnipThroughSvchostIsSnipTool()
        {
            Assert.Equal(ClipSource.SnipTool, CaptureRule.Classify(Win10Snip, "svchost"));
        }

        [Fact]
        public void Windows10PrintScreenThroughSvchostIsPrintScreen()
        {
            Assert.Equal(ClipSource.PrintScreen, CaptureRule.Classify(Win10PrintScreen, "svchost"));
        }

        [Fact]
        public void TextCopiedInABrowserIsNotAnImage()
        {
            var formats = new[] { "HTML Format", "UnicodeText", "Chromium internal source URL", "Locale", "Text", "OEMText" };
            Assert.Equal(ClipSource.NotAnImage, CaptureRule.Classify(formats, "claude"));
        }

        [Fact]
        public void FileCopiedInExplorerIsNotAScreenshot()
        {
            var formats = new[] { "Shell IDList Array", "Preferred DropEffect", "FileDrop", "FileNameW", "Bitmap" };
            Assert.Equal(ClipSource.OtherApp, CaptureRule.Classify(formats, "svchost"));
        }

        [Fact]
        public void ImageWithNoOwnerIsPrintScreen()
        {
            Assert.Equal(ClipSource.PrintScreen, CaptureRule.Classify(new[] { "Bitmap", "DeviceIndependentBitmap" }, null));
        }

        [Theory]
        [InlineData("chrome")]
        [InlineData("WINWORD")]
        [InlineData("mspaint")]
        public void ImagesFromOtherAppsAreNotSaved(string owner)
        {
            Assert.Equal(ClipSource.OtherApp, CaptureRule.Classify(Snip, owner));
        }

        [Fact]
        public void CopiedContentWithNoOwnerIsNotPrintScreen()
        {
            Assert.Equal(ClipSource.OtherApp, CaptureRule.Classify(Browser, null));
            Assert.Equal(ClipSource.OtherApp, CaptureRule.Classify(Word, ""));
        }

        [Fact]
        public void TextAndExcludedContentAreNotImages()
        {
            Assert.Equal(ClipSource.NotAnImage, CaptureRule.Classify(Text, "ScreenClippingHost"));
            Assert.Equal(ClipSource.NotAnImage, CaptureRule.Classify(new[] { "Bitmap", "ExcludeClipboardContentFromMonitorProcessing" }, null));
            Assert.Equal(ClipSource.NotAnImage, CaptureRule.Classify(null, null));
        }

        [Theory]
        [InlineData(ClipSource.SnipTool, CaptureSources.Both, true)]
        [InlineData(ClipSource.PrintScreen, CaptureSources.Both, true)]
        [InlineData(ClipSource.SnipTool, CaptureSources.SnipTool, true)]
        [InlineData(ClipSource.PrintScreen, CaptureSources.SnipTool, false)]
        [InlineData(ClipSource.SnipTool, CaptureSources.PrintScreen, false)]
        [InlineData(ClipSource.PrintScreen, CaptureSources.PrintScreen, true)]
        [InlineData(ClipSource.OtherApp, CaptureSources.Both, false)]
        [InlineData(ClipSource.NotAnImage, CaptureSources.Both, false)]
        public void FollowsTheCaptureSourceSetting(object source, string setting, bool expected)
        {
            Assert.Equal(expected, CaptureRule.ShouldSave((ClipSource)source, setting));
        }
    }
}
