using System;
using System.Linq;
using System.Security.Cryptography;

namespace SnipKeep
{
    /// <summary>Stores the optional app PIN as a salted hash. The PIN itself is never saved.</summary>
    internal static class Pin
    {
        private const int Iterations = 100000;

        public static bool IsValidFormat(string pin)
        {
            return pin != null && pin.Length >= 4 && pin.Length <= 12 && pin.All(char.IsDigit);
        }

        public static string Hash(string pin)
        {
            var salt = new byte[16];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(salt);
            return "v1:" + Convert.ToBase64String(salt) + ":" + Convert.ToBase64String(Derive(pin, salt));
        }

        public static bool Verify(string pin, string stored)
        {
            if (string.IsNullOrEmpty(pin) || string.IsNullOrEmpty(stored)) return false;
            var parts = stored.Split(':');
            if (parts.Length != 3 || parts[0] != "v1") return false;
            try
            {
                var expected = Convert.FromBase64String(parts[2]);
                var actual = Derive(pin, Convert.FromBase64String(parts[1]));
                // Compare every byte, so the time taken does not hint at how much matched.
                var diff = expected.Length ^ actual.Length;
                for (var i = 0; i < Math.Min(expected.Length, actual.Length); i++) diff |= expected[i] ^ actual[i];
                return diff == 0;
            }
            catch (FormatException)
            {
                return false;
            }
        }

        private static byte[] Derive(string pin, byte[] salt)
        {
            using (var kdf = new Rfc2898DeriveBytes(pin, salt, Iterations))
            {
                return kdf.GetBytes(32);
            }
        }
    }
}
