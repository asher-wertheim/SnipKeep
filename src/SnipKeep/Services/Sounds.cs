using System;
using System.IO;
using System.Media;

namespace SnipKeep
{
    /// <summary>The optional "happy little sound" played after a save.</summary>
    internal static class Sounds
    {
        private static SoundPlayer _saved;

        public static void PlaySaved()
        {
            try
            {
                if (_saved == null)
                {
                    var stream = typeof(Sounds).Assembly.GetManifestResourceStream("saved.wav");
                    if (stream == null) return;
                    _saved = new SoundPlayer(stream);
                    _saved.Load();
                }
                _saved.Play();
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is IOException)
            {
                // No sound device, or the sound could not load. A missing sound is not worth an error.
            }
        }
    }
}
