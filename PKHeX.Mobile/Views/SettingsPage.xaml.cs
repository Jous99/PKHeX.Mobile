using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Maui.Controls;
using PKHeX.Core;
using PKHeX.Mobile.Logic;

namespace PKHeX.Mobile.Views
{
    public partial class SettingsPage : ContentPage
    {
        private static readonly string[] LanguageNames = { "日本語", "English", "Français", "Italiano", "Deutsch", "Español", "한국어", "简体中文", "繁體中文" };
        private bool _loading;

        public SettingsPage()
        {
            InitializeComponent();
            _loading = true;

            CB_Lang.ItemsSource = AppSettings.SupportedLanguages.Select((z, i) => new ComboItem(LanguageNames[i], i)).ToList();
            CB_Lang.SelectedValue = Math.Max(0, Array.IndexOf(AppSettings.SupportedLanguages, AppSettings.GameLanguage));
            CB_Lang.ValueChanged += OnLanguageChanged;

            SW_Second.IsToggled = AppSettings.UseSecondScreen;
            SW_Illegal.IsToggled = AppSettings.FlagIllegal;
            SW_AutoScan.IsToggled = AppSettings.AutoScan;
            SW_Second.Toggled += (_, e) => { AppSettings.UseSecondScreen = e.Value; CompanionScreen.Refresh(); };
            SW_Illegal.Toggled += (_, e) => AppSettings.FlagIllegal = e.Value;
            SW_AutoScan.Toggled += (_, e) => AppSettings.AutoScan = e.Value;

            ED_Folders.Text = string.Join("\n", AppSettings.ScanFolders);
            _loading = false;
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            CompanionScreen.SetHelp("Cruceta: mover · A: cambiar · B: volver");
            CompanionScreen.ShowText("Ajustes", "Las carpetas se recorren hasta 5 niveles de profundidad buscando archivos de partida (.sav, .dsv, .srm, .dat, main…).");
            bool ok = StorageAccess.HasAllFilesAccess;
            L_Access.Text = ok ? "Concedido" : "No concedido: hace falta para leer y guardar partidas de emuladores.";
            L_Access.TextColor = (Microsoft.Maui.Graphics.Color)Application.Current.Resources[ok ? "Good" : "Bad"];
        }

        private async void OnBack(object sender, System.EventArgs e) => await Navigation.PopAsync();

        private void OnAccess(object sender, EventArgs e) => StorageAccess.RequestAllFilesAccess();

        private async void OnLanguageChanged(object sender, int index)
        {
            if (_loading || (uint)index >= AppSettings.SupportedLanguages.Length)
                return;
            var lang = AppSettings.SupportedLanguages[index];
            AppSettings.GameLanguage = lang;
            App.ApplyLanguage(lang);
            await Dialogs.Alert("Idioma cambiado. Se aplicará al abrir la próxima partida.");
        }

        private async void OnSaveFolders(object sender, EventArgs e)
        {
            var list = (ED_Folders.Text ?? string.Empty).Split('\n').Select(z => z.Trim()).Where(z => z.Length != 0).Distinct().ToList();
            AppSettings.ScanFolders = list;
            await Dialogs.Alert($"{list.Count} carpetas guardadas. Pulsa \"Buscar partidas\" en el menú principal.");
        }

        private void OnResetFolders(object sender, EventArgs e)
        {
            AppSettings.ResetScanFolders();
            ED_Folders.Text = string.Join("\n", AppSettings.ScanFolders);
        }
    }
}
