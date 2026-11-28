using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using PKHeX.Core;
using PKHeX.Core.AutoMod;
using PKHeX.Drawing;
using PKHeX.Mobile.Logic;
using PKHeX.ViewModels;

namespace PKHeX.Mobile.Views
{
    public partial class PKMEditor : ContentPage, IGamepadAware
    {
        private readonly PKMViewModel VM;
        private readonly Button[] _tabs;
        private readonly View[] _pages;
        private int _tab;
        private bool _closed;

        /// <summary> Se lanza al salir del editor (ya con checksum recalculado). </summary>
        public event EventHandler<PKMViewModel> Closed;

        public string GamepadHelp =>
            "L1/R1: pestaña anterior/siguiente · A: editar campo · B: volver\n" +
            "Y: legalizar · X: informe de legalidad · Start: hecho";

        public PKMEditor(PKMViewModel vm)
        {
            InitializeComponent();
            VM = vm;
            BindingContext = vm;
            _tabs = new[] { T0, T1, T2, T3, T4 };
            _pages = new View[] { P0, P1, P2, P3, P4 };
            vm.LegalityUpdated += (_, _) => OnLegalityUpdated();
            ShowTab(0);
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            CompanionScreen.SetHelp(GamepadHelp);
            OnLegalityUpdated();
        }

        protected override void OnNavigatedFrom(NavigatedFromEventArgs args)
        {
            base.OnNavigatedFrom(args);
            // Solo al salir de verdad (no al abrir un selector modal o el QR encima).
            if (args.NavigationType is NavigationType.Pop or NavigationType.PopToRoot or NavigationType.Remove)
                Close();
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            // Respaldo: cuando termina la navegación, si la página ya no está en la pila, se cierra.
            Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(400), () =>
            {
                if (!_closed && !Navigation.NavigationStack.Contains(this))
                    Close();
            });
        }

        private void Close()
        {
            if (_closed)
                return;
            _closed = true;
            VM.Commit();
            Closed?.Invoke(this, VM);
        }

        private void OnLegalityUpdated()
        {
            L_Legal.TextColor = (Microsoft.Maui.Graphics.Color)Application.Current.Resources[VM.IsLegal ? "Good" : "Bad"];
            CompanionScreen.ShowPokemon($"{VM.PKMTitle} · {VM.LegalText}", VM.Data.Sprite(), VM.LegalityReport);
        }

        private void ShowTab(int index)
        {
            _tab = (index + _tabs.Length) % _tabs.Length;
            var on = (Style)Application.Current.Resources["TabOn"];
            for (int i = 0; i < _tabs.Length; i++)
            {
                _tabs[i].Style = i == _tab ? on : null;
                _pages[i].IsVisible = i == _tab;
            }
            _ = Scroller.ScrollToAsync(0, 0, false);
        }

        private void OnTab(object sender, EventArgs e) => ShowTab(Array.IndexOf(_tabs, (Button)sender));

        public bool OnGamepadButton(GamepadButton button)
        {
            switch (button)
            {
                case GamepadButton.L1:
                    ShowTab(_tab - 1);
                    _tabs[_tab].Focus();
                    return true;
                case GamepadButton.R1:
                    ShowTab(_tab + 1);
                    _tabs[_tab].Focus();
                    return true;
                case GamepadButton.Y:
                    OnLegalize(this, EventArgs.Empty);
                    return true;
                case GamepadButton.X:
                    OnReport(this, EventArgs.Empty);
                    return true;
                case GamepadButton.Start:
                    OnDone(this, EventArgs.Empty);
                    return true;
                default:
                    return false;
            }
        }

        private async void OnDone(object sender, EventArgs e) => await Navigation.PopAsync();

        private async void OnQR(object sender, EventArgs e)
        {
            VM.Data.RefreshChecksum();
            await Navigation.PushAsync(new QRView(VM.Data));
        }

        private async void OnReport(object sender, EventArgs e)
        {
            VM.Data.RefreshChecksum();
            var pk = VM.Data.Clone();
            var report = await Task.Run(() => new LegalityAnalysis(pk).Report());
            await Dialogs.Alert(report, "Informe de legalidad");
        }

        private async void OnLegalize(object sender, EventArgs e)
        {
            var pk = VM.Data.Clone();
            pk.RefreshChecksum();
            var legal = await Task.Run(() =>
            {
                try
                {
                    var l = pk.Legalize();
                    l.RefreshChecksum();
                    return new LegalityAnalysis(l).Valid ? l : null;
                }
                catch (Exception)
                {
                    return null;
                }
            });
            if (legal == null)
            {
                await Dialogs.Alert("No se pudo legalizar este Pokémon.");
                return;
            }

            // Se reabre el editor con el resultado legalizado, manteniendo el mismo destino.
            legal.Data.CopyTo(VM.Data.Data, 0);
            VM.Data.RefreshChecksum();
            var newVM = new PKMViewModel(VM.Data, VM.SAV);
            newVM.MarkModified();
            var replacement = new PKMEditor(newVM);
            replacement.Closed += (s, vm) => Closed?.Invoke(s, vm);
            _closed = true; // este editor ya no notifica: lo hace el nuevo
            VM.Commit();
            Navigation.InsertPageBefore(replacement, this);
            await Navigation.PopAsync(false);
        }

        private void OnMaxPP(object sender, EventArgs e) => VM.SetAllPPUps(3);
        private void OnClearPP(object sender, EventArgs e) => VM.SetAllPPUps(0);
        private void OnMaxIVs(object sender, EventArgs e) => VM.MaxIVs();
        private void OnClearEVs(object sender, EventArgs e) => VM.ClearEVs();
    }
}
