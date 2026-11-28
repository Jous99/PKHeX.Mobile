using System.Collections.Concurrent;
using Microsoft.Maui.Controls;
using SkiaSharp;
using SkiaSharp.Views.Maui.Controls;

namespace PKHeX.Mobile.Logic
{
    /// <summary>
    /// Iconos propios (trazados vectoriales en una rejilla de 24x24) rasterizados con SkiaSharp.
    /// Se usan como ImageSource de botones normales, así siguen siendo navegables con la cruceta.
    /// </summary>
    public static class Icons
    {
        private const int Size = 72; // 24 dp a ~3x de densidad
        private static readonly ConcurrentDictionary<string, ImageSource> Cache = new();

        private const string PSearch = "M10.5 4a6.5 6.5 0 1 0 4.04 11.6l4.43 4.43 1.06-1.06-4.43-4.43A6.5 6.5 0 0 0 10.5 4zm0 1.5a5 5 0 1 1 0 10 5 5 0 0 1 0-10z";
        private const string PFolder = "M3 6.5A1.5 1.5 0 0 1 4.5 5h4.4l2 2h8.6A1.5 1.5 0 0 1 21 8.5v9a1.5 1.5 0 0 1-1.5 1.5h-15A1.5 1.5 0 0 1 3 17.5zm1.5 0v11h15v-9h-9.2l-2-2z";
        private const string PSliders = "M4 6.75h8v1.5H4zm11 0h5v1.5h-5zM12.25 4.5h1.5v6h-1.5zM4 15.75h3v1.5H4zm6 0h10v1.5H10zM7.25 13.5h1.5v6h-1.5z";
        private const string PInfo = "M12 3a9 9 0 1 0 0 18 9 9 0 0 0 0-18zm0 1.5a7.5 7.5 0 1 1 0 15 7.5 7.5 0 0 1 0-15zM11.25 10.5h1.5V17h-1.5zm0-3h1.5V9h-1.5z";
        private const string PBack = "M10.6 5.4l1.06 1.06-4.29 4.29H20v1.5H7.37l4.29 4.29-1.06 1.06L4.5 11.5z";
        private const string PSave = "M11.25 4h1.5v9.19l3.22-3.22 1.06 1.06L12 16.06l-5.03-5.03 1.06-1.06 3.22 3.22zM5 18.5h14V20H5z";
        private const string PLeft = "M14.5 6l1.06 1.06L10.62 12l4.94 4.94L14.5 18l-6-6z";
        private const string PRight = "M9.5 6l6 6-6 6-1.06-1.06L13.38 12 8.44 7.06z";
        private const string PEdit = "M15.3 4.2l4.5 4.5L9.5 19H5v-4.5zm0 2.12L6.5 15.12v2.38h2.38l8.8-8.8z";
        private const string PShield = "M12 3l7 2.8V11c0 4.4-2.9 8.3-7 10-4.1-1.7-7-5.6-7-10V5.8zm3.4 5.9l-4.4 4.4-2.4-2.4-1.06 1.06 3.46 3.46 5.46-5.46z";
        private const string PDown = "M6 9.5l1.06-1.06L12 13.38l4.94-4.94L18 9.5l-6 6z";
        private const string PQr = "M4 4h7v7H4zm1.5 1.5v4h4v-4zM13 4h7v7h-7zm1.5 1.5v4h4v-4zM4 13h7v7H4zm1.5 1.5v4h4v-4zM13 13h2v2h-2zm2 2h2v2h-2zm2-2h3v2h-3zm-4 4h2v3h-2zm4 0h3v3h-3z";
        private const string PCheck = "M9.5 15.6l-4-4 1.06-1.06 2.94 2.94 7.94-7.94L18.5 6.6z";
        private const string PList = "M5 6.25h14v1.5H5zm0 5h14v1.5H5zm0 5h9v1.5H5z";

        private static readonly SKColor Light = new(0xF4, 0xF4, 0xF5);

        public static ImageSource Search => Get(nameof(Search), PSearch);
        public static ImageSource Folder => Get(nameof(Folder), PFolder);
        public static ImageSource Settings => Get(nameof(Settings), PSliders);
        public static ImageSource Info => Get(nameof(Info), PInfo);
        public static ImageSource Back => Get(nameof(Back), PBack);
        public static ImageSource Save => Get(nameof(Save), PSave);
        public static ImageSource Left => Get(nameof(Left), PLeft);
        public static ImageSource Right => Get(nameof(Right), PRight);
        public static ImageSource Edit => Get(nameof(Edit), PEdit);
        public static ImageSource Legalize => Get(nameof(Legalize), PShield);
        public static ImageSource Report => Get(nameof(Report), PList);
        public static ImageSource Down => Get(nameof(Down), PDown);
        public static ImageSource Qr => Get(nameof(Qr), PQr);
        public static ImageSource Check => Get(nameof(Check), PCheck);

        private static ImageSource Get(string key, string data) => Cache.GetOrAdd(key, _ => Render(data, Light));

        private static ImageSource Render(string data, SKColor color)
        {
            using var path = SKPath.ParseSvgPathData(data);
            path.FillType = SKPathFillType.EvenOdd;
            var bmp = new SKBitmap(Size, Size, SKColorType.Bgra8888, SKAlphaType.Premul);
            using (var canvas = new SKCanvas(bmp))
            using (var paint = new SKPaint { Color = color, IsAntialias = true, Style = SKPaintStyle.Fill })
            {
                canvas.Clear(SKColors.Transparent);
                canvas.Scale(Size / 24f);
                canvas.DrawPath(path, paint);
            }
            return new SKBitmapImageSource { Bitmap = bmp };
        }
    }
}
