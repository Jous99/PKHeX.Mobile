using Microsoft.Maui.Controls;
using PKHeX.Mobile.Logic;

namespace PKHeX.Mobile.Views
{
    public partial class AboutPage : ContentPage
    {
        public AboutPage()
        {
            InitializeComponent();
        }

        private async void OnBack(object sender, System.EventArgs e) => await Navigation.PopAsync();

        protected override void OnAppearing()
        {
            base.OnAppearing();
            CompanionScreen.SetHelp("B: volver");
        }
    }
}
