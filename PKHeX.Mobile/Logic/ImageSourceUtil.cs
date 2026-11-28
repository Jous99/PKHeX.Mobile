using Microsoft.Maui.Controls;
using PKHeX.Drawing;
using SkiaSharp;
using SkiaSharp.Views.Maui.Controls;

namespace PKHeX.Mobile.Logic
{
    public static class ImageSourceUtil
    {
        /// <summary>
        /// Convierte un sprite a ImageSource escalándolo por vecino más cercano: los sprites de 68x56
        /// se ven nítidos (no borrosos) en la pantalla 1080p de la Thor.
        /// </summary>
        public static ImageSource ToSource(SKBitmap bmp, int scale = 2)
        {
            if (bmp == null)
                return null;
            return new SKBitmapImageSource { Bitmap = ImageUtil.ScaleNearest(bmp, scale) };
        }
    }
}
