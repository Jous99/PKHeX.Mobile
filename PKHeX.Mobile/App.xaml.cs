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
            LegalizeUtil.Configure();
        }

        protected override Window CreateWindow(IActivationState activationState)
            => new(new NavigationPage(new Loader())) { Title = "PKHeX Thor" };

        /// <summary> Idioma de los textos del juego (nombres de especies, movimientos, objetos...). </summary>
        public static void ApplyLanguage(string lang)
        {
            GameInfo.CurrentLanguage = lang;
            GameInfo.Strings = GameInfo.GetStrings(lang);
            // Desde PKHeX.Core 25+, los textos de legalidad se localizan solos (LegalityLocalizationSet):
            // ya no hace falta inicializar RibbonStrings a mano como en 21.x.
        }
    }
}
