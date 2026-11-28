using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Views;
using Microsoft.Maui;
using PKHeX.Mobile.Logic;

namespace PKHeX.Mobile
{
    [Activity(
        Label = "PKHeX Thor",
        Theme = "@style/Maui.SplashTheme",
        MainLauncher = true,
        LaunchMode = LaunchMode.SingleTop,
        // La Thor se usa en horizontal (pantalla superior 1920x1080).
        ScreenOrientation = ScreenOrientation.SensorLandscape,
        ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode |
                               ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density |
                               ConfigChanges.Keyboard | ConfigChanges.KeyboardHidden | ConfigChanges.Navigation)]
    public class MainActivity : MauiAppCompatActivity
    {
        protected override void OnCreate(Bundle savedInstanceState)
        {
            base.OnCreate(savedInstanceState);
            Window?.AddFlags(WindowManagerFlags.KeepScreenOn);
            // El modo inmersivo se aplica en OnWindowFocusChanged: tocar InsetsController aquí
            // crea la ventana antes que AppCompat y la app se cierra al arrancar.
        }

        public override void OnWindowFocusChanged(bool hasFocus)
        {
            base.OnWindowFocusChanged(hasFocus);
            if (hasFocus)
                EnterImmersive();
        }

        /// <summary>
        /// Pantalla completa, como una app de consola: sin barra de estado ni de navegación
        /// (reaparecen temporalmente deslizando desde el borde).
        /// </summary>
        private void EnterImmersive()
        {
            if (Build.VERSION.SdkInt < BuildVersionCodes.R || Window?.InsetsController is not { } controller)
                return;
            controller.Hide(WindowInsets.Type.SystemBars());
            controller.SystemBarsBehavior = (int)WindowInsetsControllerBehavior.ShowTransientBarsBySwipe;
        }

        protected override void OnStart()
        {
            base.OnStart();
            CompanionScreen.Attach(this);
        }

        protected override void OnStop()
        {
            CompanionScreen.Detach();
            base.OnStop();
        }

        /// <summary>
        /// Botones del mando que no tienen significado nativo en Android (L1/R1/L2/R2/Start/Select/X/Y)
        /// se envían a la página activa. A (confirmar), B (atrás) y la cruceta siguen el flujo nativo.
        /// </summary>
        public override bool DispatchKeyEvent(KeyEvent e)
        {
            var button = Map(e.KeyCode);
            if (button != GamepadButton.None)
            {
                if (e.Action == KeyEventActions.Down && e.RepeatCount == 0 && GamepadRouter.Dispatch(button))
                    return true;
                if (e.Action == KeyEventActions.Up && GamepadRouter.IsHandled(button))
                    return true;
            }
            return base.DispatchKeyEvent(e);
        }

        private static GamepadButton Map(Keycode code) => code switch
        {
            Keycode.ButtonL1 => GamepadButton.L1,
            Keycode.ButtonR1 => GamepadButton.R1,
            Keycode.ButtonL2 => GamepadButton.L2,
            Keycode.ButtonR2 => GamepadButton.R2,
            Keycode.ButtonStart => GamepadButton.Start,
            Keycode.ButtonSelect => GamepadButton.Select,
            Keycode.ButtonX => GamepadButton.X,
            Keycode.ButtonY => GamepadButton.Y,
            _ => GamepadButton.None,
        };
    }
}
