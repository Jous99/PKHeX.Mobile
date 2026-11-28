using System.Threading.Tasks;
using Microsoft.Maui;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;

namespace PKHeX.Mobile.Logic
{
    /// <summary>
    /// Diálogos nativos de Android (navegables con cruceta + A/B). Sustituye a Acr.UserDialogs.
    /// </summary>
    public static class Dialogs
    {
        private static Page Top => GamepadRouter.CurrentPage ?? Application.Current?.Windows[0].Page;

        public static Task Alert(string message, string title = "PKHeX")
            => MainThread.InvokeOnMainThreadAsync(() => Top.DisplayAlertAsync(title, message, "OK"));

        public static Task<bool> Confirm(string title, string message, string accept = "Sí", string cancel = "No")
            => MainThread.InvokeOnMainThreadAsync(() => Top.DisplayAlertAsync(title, message, accept, cancel));

        /// <returns> Índice de la opción elegida, o -1 si se cancela. </returns>
        public static async Task<int> Choose(string title, params string[] options)
        {
            var result = await MainThread.InvokeOnMainThreadAsync(() => Top.DisplayActionSheetAsync(title, "Cancelar", null, options));
            return result == null ? -1 : System.Array.IndexOf(options, result);
        }

        public static Task<string> Prompt(string title, string message, string initial = "", Keyboard keyboard = null)
            => MainThread.InvokeOnMainThreadAsync(() => Top.DisplayPromptAsync(title, message, "OK", "Cancelar", null, -1, keyboard ?? Keyboard.Default, initial));
    }
}
