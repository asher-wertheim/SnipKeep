using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;

namespace SnipKeep
{
    internal enum SaveStatus
    {
        Saved,
        Duplicate,
        Failed,
    }

    internal sealed class SaveResult
    {
        public SaveStatus Status { get; set; }
        public string Path { get; set; }
        public Exception Error { get; set; }
    }

    /// <summary>What to save and where, captured at the moment of the snip.</summary>
    internal sealed class SaveRequest
    {
        public string Folder { get; set; }
        public string NamePattern { get; set; }
        public string FileType { get; set; }
        public bool MonthFolders { get; set; }
        public DateTime Time { get; set; }
    }

    /// <summary>Encodes screenshots and writes them to disk. Skips an image identical to the last one saved.</summary>
    internal sealed class ImageWriter
    {
        private const long JpegQuality = 92;

        private readonly object _lock = new object();
        private byte[] _lastHash;

        /// <summary>Saves the image and disposes it. Safe to call from a background thread.</summary>
        public SaveResult Save(Image image, SaveRequest request)
        {
            try
            {
                var jpg = request.FileType == FileTypes.Jpg;
                var bytes = Encode(image, jpg);

                byte[] hash;
                using (var sha = SHA256.Create()) hash = sha.ComputeHash(bytes);

                lock (_lock)
                {
                    if (_lastHash != null && _lastHash.SequenceEqual(hash)) return new SaveResult { Status = SaveStatus.Duplicate };

                    var path = Write(bytes, request, jpg ? ".jpg" : ".png");
                    _lastHash = hash;
                    return new SaveResult { Status = SaveStatus.Saved, Path = path };
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException ||
                                       ex is ArgumentException || ex is NotSupportedException ||
                                       ex is System.Runtime.InteropServices.ExternalException)
            {
                return new SaveResult { Status = SaveStatus.Failed, Error = ex };
            }
            finally
            {
                image.Dispose();
            }
        }

        private static byte[] Encode(Image image, bool jpg)
        {
            using (var stream = new MemoryStream())
            {
                if (!jpg)
                {
                    image.Save(stream, ImageFormat.Png);
                    return stream.ToArray();
                }

                var codec = ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Jpeg.Guid);
                using (var parameters = new EncoderParameters(1))
                {
                    parameters.Param[0] = new EncoderParameter(Encoder.Quality, JpegQuality);
                    image.Save(stream, codec, parameters);
                }
                return stream.ToArray();
            }
        }

        private static string Write(byte[] bytes, SaveRequest request, string extension)
        {
            // The main folder is not created here. If the user deleted it, they should hear about it.
            if (!Directory.Exists(request.Folder)) throw new DirectoryNotFoundException(request.Folder);

            var folder = request.Folder;
            if (request.MonthFolders)
            {
                folder = Path.Combine(folder, request.Time.ToString("yyyy-MM", CultureInfo.InvariantCulture));
                Directory.CreateDirectory(folder);
            }

            var baseName = SnipKeep.NamePattern.Format(request.NamePattern, request.Time);
            for (var attempt = 0; ; attempt++)
            {
                var path = SnipKeep.NamePattern.UniquePath(folder, baseName, extension, File.Exists);
                try
                {
                    using (var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    {
                        file.Write(bytes, 0, bytes.Length);
                    }
                    return path;
                }
                catch (IOException) when (attempt < 5 && File.Exists(path))
                {
                    // Another file took this name a moment ago. Pick the next free name.
                }
            }
        }
    }
}
