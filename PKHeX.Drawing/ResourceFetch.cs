using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Reflection;
using SkiaSharp;

namespace PKHeX.Drawing
{
    /// <summary>
    /// Carga (y cachea) las imágenes incrustadas por su nombre, p. ej. "b_25", "bitem_1", "_ball4", "box_wp01sv".
    /// </summary>
    public static class ResourceFetch
    {
        private static readonly Assembly A = typeof(ResourceFetch).GetTypeInfo().Assembly;

        // Thread-safe: los sprites se generan en segundo plano para no bloquear la UI.
        private static readonly ConcurrentDictionary<string, SKBitmap> Dict = new();
        private static readonly SKBitmap Missing = new(1, 1);

        public static SKBitmap LoadBitmapResource(string name)
        {
            var result = Dict.GetOrAdd(name, Load);
            return ReferenceEquals(result, Missing) ? null : result;
        }

        // Los archivos se llaman "b_869-0-0.png" pero el código pide "b_869_0_0", igual que el .resx de PKHeX
        // (que convierte '-' en '_'). Se indexan una vez con el nombre normalizado.
        private static readonly Dictionary<string, string> Names = BuildIndex();

        private static Dictionary<string, string> BuildIndex()
        {
            var dict = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var res in A.GetManifestResourceNames())
                dict[res.Replace('-', '_')] = res;
            return dict;
        }

        private static SKBitmap Load(string name)
        {
            try
            {
                if (!Names.TryGetValue(name.Replace('-', '_'), out var actual))
                    return Missing;
                using var stream = A.GetManifestResourceStream(actual);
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
