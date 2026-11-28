using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Hosting;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Hosting;
using SkiaSharp.Views.Maui.Controls.Hosting;

namespace PKHeX.Mobile
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .UseSkiaSharp();

#if ANDROID
            // Los huecos de caja (ImageButton) deben poder recibir el foco de la cruceta.
            ImageButtonHandler.Mapper.AppendToMapping("GamepadFocus", (handler, _) =>
            {
                handler.PlatformView.Focusable = true;
                handler.PlatformView.FocusableInTouchMode = false;
            });
            // Sin subrayado de Material en los campos de texto (queda mejor sobre fondo negro).
            EntryHandler.Mapper.AppendToMapping("NoUnderline", (handler, _) =>
            {
                handler.PlatformView.BackgroundTintList = Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent);
            });
#endif
            return builder.Build();
        }
    }
}
