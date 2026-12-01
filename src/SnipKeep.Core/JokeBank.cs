using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;

namespace SnipKeep
{
    [DataContract]
    internal sealed class Joke
    {
        [DataMember(Name = "id", Order = 1)]
        public string Id { get; set; }

        [DataMember(Name = "text", Order = 2)]
        public string Text { get; set; }

        /// <summary>A short, self-aware comment from the AI that wrote the joke. Optional.</summary>
        [DataMember(Name = "comment", Order = 3, EmitDefaultValue = false)]
        public string Comment { get; set; }
    }

    internal sealed class JokePick
    {
        public Joke Joke { get; set; }

        /// <summary>True when every joke had been seen, so the list just started over.</summary>
        public bool StartedOver { get; set; }

        public int SeenCount { get; set; }
        public int Total { get; set; }
    }

    /// <summary>
    /// Picks a random joke the user has not seen yet. When all jokes are seen, the list starts over.
    /// </summary>
    internal sealed class JokeBank
    {
        private readonly IList<Joke> _jokes;
        private readonly HashSet<string> _seen;
        private readonly Random _random;

        public JokeBank(IList<Joke> jokes, IEnumerable<string> seen, Random random)
        {
            _jokes = jokes;
            var ids = new HashSet<string>(jokes.Select(j => j.Id));
            _seen = new HashSet<string>((seen ?? Enumerable.Empty<string>()).Where(ids.Contains));
            _random = random ?? new Random();
        }

        public int Total
        {
            get { return _jokes.Count; }
        }

        public IEnumerable<string> SeenIds
        {
            get { return _seen; }
        }

        public JokePick Next()
        {
            if (_jokes.Count == 0) return null;

            var startedOver = false;
            var unseen = _jokes.Where(j => !_seen.Contains(j.Id)).ToList();
            if (unseen.Count == 0)
            {
                _seen.Clear();
                startedOver = true;
                unseen = _jokes.ToList();
            }

            var joke = unseen[_random.Next(unseen.Count)];
            _seen.Add(joke.Id);
            return new JokePick { Joke = joke, StartedOver = startedOver, SeenCount = _seen.Count, Total = _jokes.Count };
        }

        public static IList<Joke> Parse(Stream json)
        {
            return (List<Joke>)new DataContractJsonSerializer(typeof(List<Joke>)).ReadObject(json);
        }

        public static IList<string> ParseSeen(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return new List<string>();
            using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
            {
                return (List<string>)new DataContractJsonSerializer(typeof(List<string>)).ReadObject(stream);
            }
        }

        public static string SerializeSeen(IEnumerable<string> seen)
        {
            using (var stream = new MemoryStream())
            {
                new DataContractJsonSerializer(typeof(List<string>)).WriteObject(stream, seen.OrderBy(s => s, StringComparer.Ordinal).ToList());
                return Encoding.UTF8.GetString(stream.ToArray());
            }
        }

        // Used when a joke has no comment of its own, so the AI that wrote it can still apologize.
        private static readonly string[] GenericComments =
        {
            "Written by an AI. Rated by you. Be gentle.",
            "I'm an AI. I had every joke on the internet to learn from, and I still wrote this.",
            "Statistically, someone will laugh. Maybe not you. Maybe not today.",
            "No humans were consulted before this joke. It shows.",
            "I don't have a face, but imagine me winking.",
            "This one tested well with zero people.",
            "If you groaned, it counts as a laugh. Those are the rules.",
            "I generated this in a millisecond. You can tell.",
            "My training data made me do it.",
            "Fun fact: I can't laugh. Lucky me.",
            "Click again. The next one is probably better. Probably.",
            "I'm told this is what dads find funny. I'm trusting the data.",
        };

        /// <summary>The joke's own comment, or a generic one that always goes with the same joke.</summary>
        public static string CommentFor(Joke joke)
        {
            if (joke == null) return "";
            if (!string.IsNullOrEmpty(joke.Comment)) return joke.Comment;
            var hash = 0;
            foreach (var c in joke.Id ?? "") hash = unchecked(hash * 31 + c);
            return GenericComments[(hash & 0x7fffffff) % GenericComments.Length];
        }

        /// <summary>
        /// Words of a joke, lowercased and without punctuation, for the near-duplicate check.
        /// </summary>
        public static HashSet<string> Words(string text)
        {
            var words = new StringBuilder();
            foreach (var c in (text ?? "").ToLowerInvariant()) words.Append(char.IsLetterOrDigit(c) ? c : ' ');
            return new HashSet<string>(words.ToString().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Where(w => w.Length > 2));
        }

        /// <summary>Jaccard similarity of the two jokes' words, from 0 (nothing shared) to 1 (same words).</summary>
        public static double Similarity(string a, string b)
        {
            var x = Words(a);
            var y = Words(b);
            if (x.Count == 0 || y.Count == 0) return 0;
            var shared = x.Count(y.Contains);
            return (double)shared / (x.Count + y.Count - shared);
        }
    }
}
