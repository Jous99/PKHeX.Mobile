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

        protected override void OnAppearing()
        {
            base.OnAppearing();
            CompanionScreen.SetHelp("B: volver");
        }
    }
}
