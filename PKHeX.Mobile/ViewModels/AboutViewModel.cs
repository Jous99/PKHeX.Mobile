using System.Windows.Input;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using PKHeX.Mobile.Logic;

namespace PKHeX.ViewModels
{
    public class AboutViewModel : BaseViewModel
    {
        public AboutViewModel()
        {
            Title = "Acerca de PKHeX Thor";
            OpenRepoCommand = new Command(async () => await Launcher.Default.OpenAsync(AppSettings.GitHubLink));
            OpenUpstreamCommand = new Command(async () => await Launcher.Default.OpenAsync(AppSettings.UpstreamLink));
        }

        public string Version => $"Versión {AppInfo.Current.VersionString} (build {AppInfo.Current.BuildString})";

        public ICommand OpenRepoCommand { get; }
        public ICommand OpenUpstreamCommand { get; }
    }
}
