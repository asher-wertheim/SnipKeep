using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace SnipKeep.Tests
{
    public class JokeBankTests
    {
        private static List<Joke> Make(int count)
        {
            return Enumerable.Range(1, count).Select(i => new Joke { Id = "j" + i, Text = "Joke " + i }).ToList();
        }

        [Fact]
        public void NeverRepeatsUntilAllAreSeen()
        {
            var bank = new JokeBank(Make(20), null, new Random(1));
            var ids = Enumerable.Range(0, 20).Select(_ => bank.Next()).ToList();

            Assert.Equal(20, ids.Select(p => p.Joke.Id).Distinct().Count());
            Assert.All(ids, p => Assert.False(p.StartedOver));
            Assert.Equal(20, ids.Last().SeenCount);
        }

        [Fact]
        public void StartsOverWhenAllAreSeen()
        {
            var jokes = Make(3);
            var bank = new JokeBank(jokes, jokes.Select(j => j.Id), new Random(1));
            var pick = bank.Next();

            Assert.True(pick.StartedOver);
            Assert.Equal(1, pick.SeenCount);
        }

        [Fact]
        public void SkipsJokesAlreadySeenInEarlierSessions()
        {
            var jokes = Make(3);
            var bank = new JokeBank(jokes, new[] { "j1", "j2", "gone" }, new Random(1));
            Assert.Equal("j3", bank.Next().Joke.Id);
        }

        [Fact]
        public void SeenListRoundTrips()
        {
            var json = JokeBank.SerializeSeen(new[] { "j2", "j1" });
            Assert.Equal(new[] { "j1", "j2" }, JokeBank.ParseSeen(json));
            Assert.Empty(JokeBank.ParseSeen(""));
        }

        [Fact]
        public void EveryJokeGetsAComment()
        {
            Assert.Equal("Own words.", JokeBank.CommentFor(new Joke { Id = "j1", Text = "x", Comment = "Own words." }));
            var generic = JokeBank.CommentFor(new Joke { Id = "j2", Text = "x" });
            Assert.False(string.IsNullOrEmpty(generic));
            Assert.Equal(generic, JokeBank.CommentFor(new Joke { Id = "j2", Text = "y" }));
        }

        [Fact]
        public void SimilarityFindsNearDuplicates()
        {
            Assert.True(JokeBank.Similarity("Why did the PNG stay calm? It never lost quality.", "Why was the PNG so calm? It never lost its quality.") > 0.5);
            Assert.True(JokeBank.Similarity("Why did the PNG stay calm?", "My cat is named Ctrl.") < 0.2);
        }
    }

    /// <summary>Checks the real joke file that ships in the app.</summary>
    public class JokeFileTests
    {
        // The PRD promises 1000+ jokes.
        private const int MinimumJokes = 1000;
        private const double MaxSimilarity = 0.6;

        private static IList<Joke> Load()
        {
            using (var stream = typeof(JokeFileTests).Assembly.GetManifestResourceStream("jokes.json"))
            {
                return JokeBank.Parse(stream);
            }
        }

        [Fact]
        public void HasEnoughJokes()
        {
            Assert.True(Load().Count >= MinimumJokes);
        }

        [Fact]
        public void IdsAreUniqueAndTextIsPresent()
        {
            var jokes = Load();
            Assert.Equal(jokes.Count, jokes.Select(j => j.Id).Distinct().Count());
            Assert.All(jokes, j => Assert.False(string.IsNullOrWhiteSpace(j.Text)));
        }

        [Fact]
        public void FitOnTheNote()
        {
            Assert.All(Load(), j => Assert.True(j.Text.Length <= 140, j.Id + " is too long"));
            Assert.All(Load(), j => Assert.True((j.Comment ?? "").Length <= 110, j.Id + " comment is too long"));
        }

        [Fact]
        public void FollowTheWritingRules()
        {
            foreach (var j in Load())
            {
                var all = j.Text + " " + j.Comment;
                Assert.False(all.Contains("\u2014"), j.Id + " has an em dash");
                Assert.False(all.IndexOfAny(new[] { '\u201C', '\u201D', '\u2018', '\u2019' }) >= 0, j.Id + " has curly quotes");
            }
        }

        [Fact]
        public void NoNearDuplicates()
        {
            var jokes = Load();
            var problems = new List<string>();
            for (var i = 0; i < jokes.Count; i++)
                for (var k = i + 1; k < jokes.Count; k++)
                    if (JokeBank.Similarity(jokes[i].Text, jokes[k].Text) > MaxSimilarity)
                        problems.Add(jokes[i].Id + " ~ " + jokes[k].Id);
            Assert.Empty(problems);
        }
    }
}
