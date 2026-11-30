using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Maui;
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

            RenderFolders();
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

        /// <summary> Lista de carpetas: nombre legible, ruta completa y botón Quitar (navegable con el mando). </summary>
        private void RenderFolders()
        {
            var res = Application.Current.Resources;
            FolderList.Children.Clear();
            var folders = AppSettings.ScanFolders;
            for (int i = 0; i < folders.Count; i++)
            {
                var path = folders[i];
                bool exists = System.IO.Directory.Exists(path);
                var name = new Label { Text = FolderNames.Friendly(path), FontSize = 14, LineBreakMode = LineBreakMode.TailTruncation };
                var detail = new Label
                {
                    Text = exists ? path : $"{path} · no existe",
                    Style = (Style)res["Mono"],
                    FontSize = 11,
                    TextColor = (Microsoft.Maui.Graphics.Color)res[exists ? "TextTertiary" : "Bad"],
                    LineBreakMode = LineBreakMode.HeadTruncation,
                };
                var remove = new Button { Text = "Quitar", Style = (Style)res["Ghost"], VerticalOptions = LayoutOptions.Center };
                remove.Clicked += (_, _) => RemoveFolder(path);

                var row = new Grid
                {
                    ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
                    ColumnSpacing = 8,
                    Padding = new Microsoft.Maui.Thickness(0, 8),
                };
                row.Add(new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center, Children = { name, detail } }, 0);
                row.Add(remove, 1);
                if (i > 0)
                    FolderList.Add(new BoxView { HeightRequest = 1, Color = (Microsoft.Maui.Graphics.Color)res["Hairline"] });
                FolderList.Add(row);
            }
            if (folders.Count == 0)
                FolderList.Add(new Label { Text = "No hay carpetas. Añade al menos una.", Style = (Style)res["Secondary"], Margin = new Microsoft.Maui.Thickness(0, 8) });
        }

        private async void OnAddFolder(object sender, EventArgs e)
        {
            var picker = new Controls.FolderPickerPage(AppSettings.ScanFolders.LastOrDefault(System.IO.Directory.Exists));
            await Navigation.PushAsync(picker, false);
            var path = await picker.Result;
            if (string.IsNullOrEmpty(path))
                return;
            var list = AppSettings.ScanFolders;
            if (list.Contains(path))
            {
                await Dialogs.Alert("Esa carpeta ya está en la lista.");
                return;
            }
            // Si ya se revisa una carpeta que la contiene, avisar: sería redundante.
            var parent = list.FirstOrDefault(f => path.StartsWith(f + "/", StringComparison.Ordinal));
            if (parent != null && !await Dialogs.Confirm("Carpeta ya incluida", $"Ya se busca dentro de {FolderNames.Friendly(parent)}. ¿Añadirla igualmente?", "Añadir", "Cancelar"))
                return;
            list.Add(path);
            AppSettings.ScanFolders = list;
            RenderFolders();
            // Esperar a que Ajustes vuelva a estar en pantalla y la lista se haya medido.
            await System.Threading.Tasks.Task.Delay(250);
            await FolderScroll.ScrollToAsync(0, Math.Max(0, FolderScroll.ContentSize.Height - FolderScroll.Height), true);
        }

        private void RemoveFolder(string path)
        {
            var list = AppSettings.ScanFolders;
            list.Remove(path);
            AppSettings.ScanFolders = list;
            RenderFolders();
        }

        private async void OnResetFolders(object sender, EventArgs e)
        {
            if (!await Dialogs.Confirm("Restablecer carpetas", "¿Volver a la lista de carpetas por defecto?", "Restablecer", "Cancelar"))
                return;
            AppSettings.ResetScanFolders();
            RenderFolders();
        }
    }
}
