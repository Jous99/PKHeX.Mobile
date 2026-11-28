using System.Runtime.InteropServices;
using PKHeX.Core;
using SkiaSharp;
using ZXing;
using ZXing.QrCode;
using ZXing.QrCode.Internal;

namespace PKHeX.Drawing
{
    /// <summary>
    /// Genera el QR de un Pokémon. El contenido lo construye PKHeX.Core (QRMessageUtil), igual que PKHeX de escritorio.
    /// </summary>
    public static class QRBuilder
    {
        public static string GetQRMessage(PKM pkm) => pkm is PK7 pk7
            ? QRMessageUtil.GetMessage(pk7, 0, 0, 1)
            : QRMessageUtil.GetMessage(pkm);

        public static SKBitmap GetQR(PKM pkm, int dim = 365)
        {
            var writer = new BarcodeWriterPixelData
            {
                Format = BarcodeFormat.QR_CODE,
                Options = new QrCodeEncodingOptions
                {
                    Width = dim,
                    Height = dim,
                    Margin = 2,
                    ErrorCorrection = ErrorCorrectionLevel.Q,
                    CharacterSet = "ISO-8859-1", // los QR de Gen7 son binarios: 1 char = 1 byte
                },
            };
            var pixelData = writer.Write(GetQRMessage(pkm));

            var bmp = new SKBitmap(new SKImageInfo(pixelData.Width, pixelData.Height, SKColorType.Bgra8888, SKAlphaType.Premul));
            Marshal.Copy(pixelData.Pixels, 0, bmp.GetPixels(), pixelData.Pixels.Length);
            return bmp;
        }
    }
}
