using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace SnipKeep
{
    /// <summary>
    /// File name patterns like "Screenshot YYYY-MM-DD hh.mm.ss".
    /// Date parts are in capitals and time parts in lowercase, so MM (month) and mm (minutes) never mix up.
    /// </summary>
    /// <remarks>
    /// A run of letters is only read as date parts when the whole run is made of them.
    /// So "YYYYMMDD" becomes a date, but "Assets" stays "Assets" even though it holds "ss".
    /// </remarks>
    internal static class NamePattern
    {
        public const string Default = "Screenshot YYYY-MM-DD hh.mm.ss";
        private const string Fallback = "Screenshot";

        private static readonly char[] Invalid = Path.GetInvalidFileNameChars()
            .Concat(new[] { '<', '>', ':', '"', '/', '\\', '|', '?', '*' }).Distinct().ToArray();

        private sealed class Part
        {
            public Part(string text, bool caseSensitive, Func<DateTime, string> value)
            {
                Text = text;
                CaseSensitive = caseSensitive;
                Value = value;
            }

            public string Text { get; private set; }
            public bool CaseSensitive { get; private set; }
            public Func<DateTime, string> Value { get; private set; }

            public bool Matches(string run, int index)
            {
                if (index + Text.Length > run.Length) return false;
                var comparison = CaseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
                return string.Compare(run, index, Text, 0, Text.Length, comparison) == 0;
            }
        }

        private static string Two(int value)
        {
            return value.ToString("00", CultureInfo.InvariantCulture);
        }

        // Longest parts first. Only MM and mm depend on case.
        private static readonly Part[] Parts =
        {
            new Part("YYYY", false, t => t.Year.ToString("0000", CultureInfo.InvariantCulture)),
            new Part("MM", true, t => Two(t.Month)),
            new Part("mm", true, t => Two(t.Minute)),
            new Part("DD", false, t => Two(t.Day)),
            new Part("hh", false, t => Two(t.Hour)),
            new Part("ss", false, t => Two(t.Second)),
        };

        /// <summary>Returns the file name without extension. Never returns an empty name.</summary>
        public static string Format(string pattern, DateTime time)
        {
            if (string.IsNullOrWhiteSpace(pattern)) pattern = Default;

            var output = new StringBuilder(pattern.Length + 8);
            var i = 0;
            while (i < pattern.Length)
            {
                if (!char.IsLetter(pattern[i]))
                {
                    output.Append(pattern[i]);
                    i++;
                    continue;
                }

                var end = i;
                while (end < pattern.Length && char.IsLetter(pattern[end])) end++;
                var run = pattern.Substring(i, end - i);
                output.Append(TryExpand(run, time) ?? run);
                i = end;
            }

            return Clean(output.ToString());
        }

        /// <summary>True when the pattern contains at least one date or time part.</summary>
        public static bool HasDateParts(string pattern)
        {
            if (string.IsNullOrEmpty(pattern)) return false;
            var a = Format(pattern, new DateTime(2001, 2, 3, 4, 5, 6));
            var b = Format(pattern, new DateTime(2002, 3, 4, 5, 6, 7));
            return a != b;
        }

        private static string TryExpand(string run, DateTime time)
        {
            var output = new StringBuilder();
            var i = 0;
            while (i < run.Length)
            {
                var part = Parts.FirstOrDefault(p => p.Matches(run, i));
                if (part == null) return null;
                output.Append(part.Value(time));
                i += part.Text.Length;
            }
            return output.ToString();
        }

        private static string Clean(string name)
        {
            var clean = new StringBuilder(name.Length);
            foreach (var c in name)
            {
                if (Array.IndexOf(Invalid, c) < 0 && !char.IsControl(c)) clean.Append(c);
            }

            // Windows does not allow names that end with a space or a dot.
            var result = clean.ToString().TrimStart().TrimEnd(' ', '.');
            return result.Length == 0 ? Fallback : result;
        }

        /// <summary>Returns a path in the folder that does not exist yet: "name.png", "name (2).png" and so on.</summary>
        public static string UniquePath(string folder, string baseName, string extension, Func<string, bool> exists)
        {
            var path = Path.Combine(folder, baseName + extension);
            for (var i = 2; exists(path); i++)
            {
                path = Path.Combine(folder, baseName + " (" + i.ToString(CultureInfo.InvariantCulture) + ")" + extension);
            }
            return path;
        }

        /// <summary>
        /// Converts a v1 pattern, which used .NET date formats inside braces, to the v2 style.
        /// Patterns without braces are returned as they are.
        /// </summary>
        public static string FromV1(string pattern)
        {
            if (string.IsNullOrEmpty(pattern) || pattern.IndexOf('{') < 0) return pattern;
            if (pattern == "Screenshot {yyyy-MM-dd HH.mm.ss}") return Default;

            var map = new KeyValuePair<string, string>[]
            {
                new KeyValuePair<string, string>("yyyy", "YYYY"),
                new KeyValuePair<string, string>("MM", "MM"),
                new KeyValuePair<string, string>("dd", "DD"),
                new KeyValuePair<string, string>("HH", "hh"),
                new KeyValuePair<string, string>("hh", "hh"),
                new KeyValuePair<string, string>("mm", "mm"),
                new KeyValuePair<string, string>("ss", "ss"),
            };

            var output = new StringBuilder();
            var inside = false;
            for (var i = 0; i < pattern.Length; i++)
            {
                var c = pattern[i];
                if (c == '{') { inside = true; continue; }
                if (c == '}') { inside = false; continue; }
                if (!inside) { output.Append(c); continue; }

                var match = map.FirstOrDefault(m => string.CompareOrdinal(pattern, i, m.Key, 0, m.Key.Length) == 0);
                if (match.Key != null)
                {
                    output.Append(match.Value);
                    i += match.Key.Length - 1;
                }
                else if (!char.IsLetter(c))
                {
                    output.Append(c);
                }
            }
            return output.ToString();
        }
    }
}
