using System.Collections.Concurrent;
using System.Reflection;
using SkiaSharp;

namespace PKHeX.Drawing
{
    public static class ResourceFetch
    {
        private static readonly Assembly A = typeof(SpriteBuilder).GetTypeInfo().Assembly;
        private const string ResourcePrefix = "PKHeX.Drawing";

        // Thread-safe: los sprites se generan en segundo plano para no bloquear la UI.
        private static readonly ConcurrentDictionary<string, SKBitmap> Dict = new();
        private static readonly SKBitmap Missing = new(1, 1);

        public static SKBitmap LoadBitmapResource(string resourceID)
        {
            var file = $"{ResourcePrefix}.Images.{resourceID}.png";
            var result = Dict.GetOrAdd(file, Load);
            return ReferenceEquals(result, Missing) ? null : result;
        }

        private static SKBitmap Load(string file)
        {
            try
            {
                using var stream = A.GetManifestResourceStream(file);
                if (stream == null)
                    return Missing;
                var bmp = SKBitmap.Decode(stream);
                if (bmp == null)
                    return Missing;

                // ImageUtil manipula los píxeles asumiendo orden BGRA. En Android el formato nativo
                // de Skia es RGBA, lo que invertía rojo/azul en sprites modificados (shiny, glow...).
                if (bmp.ColorType != SKColorType.Bgra8888)
                {
                    var converted = bmp.Copy(SKColorType.Bgra8888);
                    if (converted != null)
                    {
                        bmp.Dispose();
                        bmp = converted;
                    }
                }
                bmp.SetImmutable();
                return bmp;
            }
            catch
            {
                return Missing;
            }
        }
    }
}
