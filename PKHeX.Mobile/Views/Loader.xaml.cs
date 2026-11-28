using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using PKHeX.Core;
using PKHeX.Core.AutoMod;
using PKHeX.Mobile.Logic;
using PKHeX.Mobile.Models;

namespace PKHeX.Mobile.Views
{
    public partial class Loader : ContentPage, IGamepadAware
    {
        private CancellationTokenSource _scanCts;
        private bool _busy;
        private bool _firstAppear = true;
        private bool _resumeHooked;

        public string GamepadHelp => "Cruceta: elegir partida · A: abrir · Y: buscar · Start: abrir archivo · Select: ajustes";

        public Loader()
        {
            InitializeComponent();
            L_Version.Text = $"Thor · v{AppInfo.Current.VersionString}";
            VM.Saves.CollectionChanged += (_, _) => UpdateCount();
            UpdateCount();
        }

        private void UpdateCount()
        {
            int n = VM.Saves.Count;
            L_Count.Text = n == 0 ? string.Empty : n.ToString();
            EmptyState.IsVisible = n == 0;
            LV_Saves.IsVisible = n != 0;
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            Theme.Reset(); // acento neutro fuera de una partida
            PermissionBox.IsVisible = !StorageAccess.HasAllFilesAccess;
            if (!_resumeHooked && Window != null)
            {
                // Al volver de los ajustes de Android (permiso concedido) OnAppearing no se repite.
                Window.Resumed += OnWindowResumed;
                _resumeHooked = true;
            }
            CompanionScreen.SetHelp(GamepadHelp);
            CompanionScreen.ShowText("PKHeX Thor", "Elige una partida de la lista.\n\nLas partidas se buscan en las carpetas configuradas en Ajustes (RetroArch, ROMs, melonDS, PKHeX…).");

            if (_firstAppear)
            {
                _firstAppear = false;
                if (AppSettings.AutoScan && StorageAccess.HasAllFilesAccess)
                    _ = Scan();
                LV_Saves.Focus();
            }
        }

        private void OnWindowResumed(object sender, EventArgs e)
        {
            bool wasMissing = PermissionBox.IsVisible;
            bool granted = StorageAccess.HasAllFilesAccess;
            PermissionBox.IsVisible = !granted;
            if (wasMissing && granted && VM.Saves.Count == 0 && AppSettings.AutoScan)
                _ = Scan();
        }

        public bool OnGamepadButton(GamepadButton button)
        {
            switch (button)
            {
                case GamepadButton.Y:
                    OnScan(this, EventArgs.Empty);
                    return true;
                case GamepadButton.Start:
                    OnPick(this, EventArgs.Empty);
                    return true;
                case GamepadButton.Select:
                    OnSettings(this, EventArgs.Empty);
                    return true;
                default:
                    return false;
            }
        }

        private async void OnScan(object sender, EventArgs e) => await Scan();

        private async Task Scan()
        {
            if (!StorageAccess.HasAllFilesAccess)
            {
                if (await Dialogs.Confirm("Permiso necesario", "Para buscar partidas hace falta \"Acceso a todos los archivos\". ¿Abrir los ajustes de Android?"))
                    StorageAccess.RequestAllFilesAccess();
                return;
            }

            _scanCts?.Cancel();
            var cts = _scanCts = new CancellationTokenSource();
            VM.IsScanning = true;
            VM.Status = "Buscando partidas…";
            int found = 0;
            try
            {
                await SaveIO.ScanAsync(AppSettings.ScanFolders, sav =>
                {
                    // Los objetos de la lista (y su icono) se preparan en el hilo de búsqueda.
                    var path = sav.Metadata.FilePath;
                    var item = new LoadableSAV(path, sav);
                    MainThread.BeginInvokeOnMainThread(() =>
                    {
                        if (cts.IsCancellationRequested || VM.Saves.Any(z => z.LocatedAt(path)))
                            return;
                        VM.Saves.Add(item);
                        found++;
                        VM.Status = $"Buscando… {found} encontradas";
                    });
                }, cts.Token);
                VM.Status = VM.Saves.Count == 0
                    ? "Búsqueda terminada: sin resultados."
                    : $"Búsqueda terminada · {DateTime.Now:HH:mm}";
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                VM.Status = $"Error en la búsqueda: {ex.Message}";
            }
            finally
            {
                if (ReferenceEquals(cts, _scanCts))
                    VM.IsScanning = false;
            }
        }

        private async void OnPick(object sender, EventArgs e)
        {
            if (_busy)
                return;
            _busy = true;
            try
            {
                var sav = await SaveIO.PickSaveFile();
                if (sav == null)
                    return;
                var match = VM.Saves.FirstOrDefault(z => z.LocatedAt(sav.Metadata.FilePath));
                var item = match ?? new LoadableSAV(sav.Metadata.FilePath, sav);
                if (match == null)
                    VM.Saves.Insert(0, item);
                await Open(item);
            }
            finally
            {
                _busy = false;
            }
        }

        private async void OnSaveTapped(object sender, ItemTappedEventArgs e)
        {
            if (_busy || e.Item is not LoadableSAV item)
                return;
            _busy = true;
            try
            {
                await Open(item);
            }
            finally
            {
                _busy = false;
            }
        }

        private async Task Open(LoadableSAV item)
        {
            var sav = item.File;
            if (!sav.ChecksumsValid)
            {
                if (!await Dialogs.Confirm("Checksums incorrectos", "La partida tiene checksums inválidos. ¿Abrirla de todos modos?", "Continuar", "Cancelar"))
                    return;
            }

            // Se vuelve a leer del disco para no arrastrar cambios descartados de una sesión anterior.
            var fresh = SaveIO.CanSaveInPlace(sav) ? SaveIO.TryGetSaveFile(sav.Metadata.FilePath) ?? sav : sav;
            TrainerSettings.Register(fresh);
            await Navigation.PushAsync(new SaveEditor(fresh), true);
        }

        private async void OnGrant(object sender, EventArgs e)
        {
            StorageAccess.RequestAllFilesAccess();
            await Task.CompletedTask;
        }

        private async void OnSettings(object sender, EventArgs e) => await Navigation.PushAsync(new SettingsPage());

        private async void OnAbout(object sender, EventArgs e) => await Navigation.PushAsync(new AboutPage());
    }
}
