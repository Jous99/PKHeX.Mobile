using System.Collections.ObjectModel;
using PKHeX.Mobile.Models;

namespace PKHeX.ViewModels
{
    public class LoadableViewModel : BaseViewModel
    {
        private string status = "Pulsa \"Buscar partidas\" o abre un archivo.";
        private bool scanning;

        public ObservableCollection<LoadableSAV> Saves { get; } = new();

        public string Status
        {
            get => status;
            set => SetProperty(ref status, value);
        }

        public bool IsScanning
        {
            get => scanning;
            set => SetProperty(ref scanning, value);
        }
    }
}
