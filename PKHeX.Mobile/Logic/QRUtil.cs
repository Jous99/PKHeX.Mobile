using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Microsoft.Maui.Storage;
using PKHeX.Core;
using SkiaSharp;
using ZXing;
using ZXing.Common;

namespace PKHeX.Mobile.Logic
{
    /// <summary>
    /// Lectura y escritura de mensajes QR de Pokémon.
    /// La Thor no tiene cámara: el QR se lee desde una imagen o captura de pantalla.
    /// </summary>
    public static class QRUtil
    {
        private const string QR6PathBad = "null/#";

        public static PKM GetPKMFromQRMessage(string message, int format)
        {
            var pkdata = GetPKMDataFromQRResult(message);
            if (pkdata == null)
                return null;
            return PKMConverter.GetPKMfromBytes(pkdata, format);
        }

        /// <summary> Elige una imagen, decodifica el QR y lo convierte al formato de la partida. </summary>
        public static async Task<PKM> ImportFromImage(SaveFile sav)
        {
            FileResult file;
            try
            {
                file = await FilePicker.Default.PickAsync(new PickOptions { PickerTitle = "Imagen con código QR", FileTypes = FilePickerFileType.Images });
            }
            catch (Exception ex)
            {
                await Dialogs.Alert($"No se pudo abrir el selector: {ex.Message}");
                return null;
            }
            if (file == null)
                return null;

            string text;
            await using (var stream = await file.OpenReadAsync())
                text = await Task.Run(() => Decode(stream));

            if (text == null)
            {
                await Dialogs.Alert("No se encontró ningún código QR en la imagen.");
                return null;
            }

            var pk = GetPKMFromQRMessage(text, sav.Generation);
            if (pk == null)
            {
                await Dialogs.Alert("El QR no contiene un Pokémon válido.");
                return null;
            }

            var pkm = PKMConverter.ConvertToType(pk, sav.PKMType, out var c);
            if (pkm == null)
            {
                await Dialogs.Alert($"Formato no compatible con esta partida.\nRecibido: {pk.GetType().Name}\n{c}");
                return null;
            }
            return pkm;
        }

        private static string Decode(Stream stream)
        {
            using var decoded = SKBitmap.Decode(stream);
            if (decoded == null)
                return null;
            using var bmp = decoded.ColorType == SKColorType.Bgra8888 ? decoded.Copy() : decoded.Copy(SKColorType.Bgra8888);

            var bytes = new byte[bmp.Width * bmp.Height * 4];
            Marshal.Copy(bmp.GetPixels(), bytes, 0, bytes.Length);
            var source = new RGBLuminanceSource(bytes, bmp.Width, bmp.Height, RGBLuminanceSource.BitmapFormat.BGRA32);

            var reader = new BarcodeReaderGeneric
            {
                AutoRotate = true,
                Options = new DecodingOptions
                {
                    TryHarder = true,
                    PossibleFormats = new[] { BarcodeFormat.QR_CODE },
                    CharacterSet = "ISO-8859-1",
                },
            };
            return reader.Decode(source)?.Text;
        }

        private static byte[] GetPKMDataFromQRResult(string message)
        {
            if (message.Length < 32) // todos los formatos válidos son más largos
                return null;
            if (message.StartsWith(QR6PathBad, StringComparison.Ordinal))
                return GetDataFromURLQR(message);
            if (message.StartsWith("http", StringComparison.Ordinal))
                return GetDataFromURLQR(message);
            if (message.StartsWith("POKE", StringComparison.Ordinal) && message.Length > 0x30 + 0xE8) // Gen7
                return GetBytesFromMessage(message, 0x30, 0xE8);
            return null;
        }

        private static byte[] GetDataFromURLQR(string url)
        {
            try
            {
                int payloadBegin = url.IndexOf('#');
                if (payloadBegin < 0)
                    return null;
                return Convert.FromBase64String(url[(payloadBegin + 1)..]);
            }
            catch (System.FormatException)
            {
                return null;
            }
        }

        private static byte[] GetBytesFromMessage(string seed, int skip, int take)
        {
            var data = new byte[take];
            for (int i = 0; i < take; i++)
                data[i] = (byte)seed[i + skip];
            return data;
        }
    }
}
