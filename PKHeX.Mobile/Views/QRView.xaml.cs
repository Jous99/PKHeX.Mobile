using System;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Devices;
using PKHeX.Core;
using PKHeX.Drawing;
using PKHeX.Mobile.Logic;

namespace PKHeX.Mobile.Views
{
    public partial class QRView : ContentPage
    {
        private readonly string _showdown;

        public QRView(PKM pkm)
        {
            InitializeComponent();

            var name = string.IsNullOrWhiteSpace(pkm.Nickname) ? "Pokémon" : pkm.Nickname;
            Header.Text = $"{name} · {pkm.GetType().Name}";
            Preview.Source = ImageSourceUtil.ToSource(pkm.Sprite(), 2);
            _showdown = ShowdownParsing.GetShowdownText(pkm);
            Desc.Text = _showdown;

            // El QR ocupa casi todo el alto disponible de la pantalla horizontal.
            var di = DeviceDisplay.Current.MainDisplayInfo;
            var minPx = Math.Min(di.Height, di.Width);
            var sizeDp = minPx / Math.Max(1, di.Density) * 0.68;
            QR.WidthRequest = QR.HeightRequest = sizeDp;
            QR.Source = ImageSourceUtil.ToSource(QRBuilder.GetQR(pkm, (int)(minPx * 0.75)), 1);
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            CompanionScreen.SetHelp("B: volver · A: copiar set Showdown");
            B_Copy.Focus();
        }

        private async void OnBack(object sender, System.EventArgs e) => await Navigation.PopAsync();

        private async void OnCopy(object sender, EventArgs e) => await DataUtil.SetClipboardText(_showdown, "Set Showdown copiado.");
    }
}
