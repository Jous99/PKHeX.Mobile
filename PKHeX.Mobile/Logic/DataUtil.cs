using System;
using System.Threading.Tasks;
using Microsoft.Maui.ApplicationModel.DataTransfer;

namespace PKHeX.Mobile.Logic
{
    public static class DataUtil
    {
        public static async Task<string> GetClipboardText()
        {
            try
            {
                if (!Clipboard.Default.HasText)
                {
                    await Dialogs.Alert("El portapapeles está vacío.");
                    return null;
                }

                var txt = await Clipboard.Default.GetTextAsync();
                if (string.IsNullOrWhiteSpace(txt))
                {
                    await Dialogs.Alert("El portapapeles no contiene datos.");
                    return null;
                }
                return txt;
            }
            catch (Exception)
            {
                await Dialogs.Alert("No se pudo leer el portapapeles.");
                return null;
            }
        }

        public static async Task SetClipboardText(string text, string successMessage)
        {
            try
            {
                await Clipboard.Default.SetTextAsync(text);
                await Dialogs.Alert(successMessage);
            }
            catch (Exception)
            {
                await Dialogs.Alert("No se pudo copiar al portapapeles.");
            }
        }
    }
}
