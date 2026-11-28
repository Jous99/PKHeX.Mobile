using System;
using System.Linq;
using System.Runtime.InteropServices;
using PKHeX.Core;
using SkiaSharp;
using ZXing;
using ZXing.QrCode;
using ZXing.QrCode.Internal;

namespace PKHeX.Drawing
{
    public static class QRBuilder
    {
        private const string QR6PathBad = "null/#";
        private const string QR6Path = "http://lunarcookies.github.io/b1s1.html#";

        public static string GetQRServer(int format) => format == 6 ? QR6Path : QR6PathBad;

        public static string GetQRMessage(PKM pkm)
        {
            if (pkm is PK7 pk7)
            {
                byte[] payload = QR7.GenerateQRData(pk7);
                return string.Concat(payload.Select(z => (char)z));
            }

            var server = GetQRServer(pkm.Format);
            var data = pkm.EncryptedBoxData;
            return server + Convert.ToBase64String(data);
        }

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
                    ErrorCorrection = ErrorCorrectionLevel.H,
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
