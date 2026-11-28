using Microsoft.Maui;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using PKHeX.Core;
using PKHeX.Mobile.Logic;
using PKHeX.Mobile.Views;

namespace PKHeX
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();
            UserAppTheme = AppTheme.Dark;
            ApplyLanguage(AppSettings.GameLanguage);
        }

        protected override Window CreateWindow(IActivationState activationState)
            => new(new NavigationPage(new Loader())) { Title = "PKHeX Thor" };

        /// <summary> Idioma de los textos del juego (nombres de especies, movimientos, objetos...). </summary>
        public static void ApplyLanguage(string lang)
        {
            GameInfo.CurrentLanguage = lang;
            GameInfo.Strings = GameInfo.GetStrings(lang);
            // Igual que PKHeX de escritorio: sin esto, el análisis de cintas lanza KeyNotFoundException
            // y "Legalizar" (AutoMod) fallaba siempre (también en el PKHeX.Mobile original).
            RibbonStrings.ResetDictionary(GameInfo.Strings.ribbons);
            ParseSettings.ChangeLocalizationStrings(GameInfo.Strings.movelist, GameInfo.Strings.specieslist);
        }
    }
}
