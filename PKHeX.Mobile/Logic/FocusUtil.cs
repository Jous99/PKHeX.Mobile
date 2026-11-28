using Microsoft.Maui.Controls;

namespace PKHeX.Mobile.Logic
{
    public static class FocusUtil
    {
        /// <summary>
        /// Da el foco a un control aunque Android esté en modo táctil (por ejemplo, si la partida se abrió
        /// tocando la pantalla). Así la siguiente pulsación del mando actúa sobre ese control.
        /// </summary>
        public static void Focus(VisualElement element)
        {
            if (element == null)
                return;
#if ANDROID
            if (element.Handler?.PlatformView is Android.Views.View view)
            {
                view.RequestFocusFromTouch();
                view.RequestFocus();
                return;
            }
#endif
            element.Focus();
        }
    }
}
