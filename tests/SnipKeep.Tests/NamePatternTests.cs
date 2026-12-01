using System;
using System.Collections.Generic;
using System.IO;
using Xunit;

namespace SnipKeep.Tests
{
    public class NamePatternTests
    {
        private static readonly DateTime Time = new DateTime(2026, 11, 3, 14, 5, 9);

        [Fact]
        public void DefaultPatternMatchesSpec()
        {
            Assert.Equal("Screenshot YYYY-MM-DD hh.mm.ss", NamePattern.Default);
            Assert.Equal("Screenshot 2026-11-03 14.05.09", NamePattern.Format(NamePattern.Default, Time));
        }

        [Fact]
        public void CapitalMMIsMonthAndLowercaseMmIsMinutes()
        {
            Assert.Equal("11", NamePattern.Format("MM", Time));
            Assert.Equal("05", NamePattern.Format("mm", Time));
        }

        [Theory]
        [InlineData("yyyy-dd", "2026-03")]
        [InlineData("HH.SS", "14.09")]
        [InlineData("YYYYMMDD-hhmmss", "20261103-140509")]
        public void OtherPartsWorkInAnyCase(string pattern, string expected)
        {
            Assert.Equal(expected, NamePattern.Format(pattern, Time));
        }

        [Theory]
        [InlineData("Assets YYYY", "Assets 2026")]
        [InlineData("Class notes hh", "Class notes 14")]
        [InlineData("Snip", "Snip")]
        [InlineData("Mm", "Mm")]
        public void WordsThatContainPartsStayAsTheyAre(string pattern, string expected)
        {
            Assert.Equal(expected, NamePattern.Format(pattern, Time));
        }

        [Fact]
        public void RemovesCharactersWindowsDoesNotAllow()
        {
            Assert.Equal("Shot 140509", NamePattern.Format("Shot hh:mm:ss", Time));
            Assert.Equal("ab", NamePattern.Format("a<>|?*\"b", Time));
        }

        [Fact]
        public void TrimsTrailingDotsAndSpaces()
        {
            Assert.Equal("Shot", NamePattern.Format("Shot. . ", Time));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(null)]
        public void EmptyPatternUsesDefault(string pattern)
        {
            Assert.Equal("Screenshot 2026-11-03 14.05.09", NamePattern.Format(pattern, Time));
        }

        [Fact]
        public void PatternWithOnlyBadCharactersFallsBackToScreenshot()
        {
            Assert.Equal("Screenshot", NamePattern.Format("???", Time));
        }

        [Theory]
        [InlineData("Screenshot YYYY-MM-DD hh.mm.ss", true)]
        [InlineData("Snip", false)]
        public void KnowsWhetherThePatternHasDateParts(string pattern, bool expected)
        {
            Assert.Equal(expected, NamePattern.HasDateParts(pattern));
        }

        [Theory]
        [InlineData("Screenshot {yyyy-MM-dd HH.mm.ss}", "Screenshot YYYY-MM-DD hh.mm.ss")]
        [InlineData("Snip {HH.mm}", "Snip hh.mm")]
        [InlineData("{yyyyMMdd}-shot", "YYYYMMDD-shot")]
        [InlineData("No braces", "No braces")]
        public void ConvertsV1Patterns(string v1, string v2)
        {
            Assert.Equal(v2, NamePattern.FromV1(v1));
        }

        [Fact]
        public void UniquePathAddsNumberOnClash()
        {
            var folder = Path.Combine("C", "Shots");
            var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                Path.Combine(folder, "Shot.png"),
                Path.Combine(folder, "Shot (2).png"),
            };

            Assert.Equal(Path.Combine(folder, "Shot (3).png"), NamePattern.UniquePath(folder, "Shot", ".png", taken.Contains));
            Assert.Equal(Path.Combine(folder, "Shot.jpg"), NamePattern.UniquePath(folder, "Shot", ".jpg", taken.Contains));
        }
    }
}
