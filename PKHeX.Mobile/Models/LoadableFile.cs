using System.IO;
using Microsoft.Maui.Controls;
using PKHeX.Core;
using PKHeX.Drawing;
using PKHeX.Mobile.Logic;
using SkiaSharp;

namespace PKHeX.Mobile.Models
{
    public class LoadableSAV
    {
        private readonly SKBitmap _icon;
        private ImageSource _image;

        public LoadableSAV(string path, SaveFile file)
        {
            Path = path;
            File = file;
            Game = GameInfo.GetVersionName(file.Version);
            TrainerName = file.OT;
            PlayTime = file.PlayTimeString;
            Name = System.IO.Path.GetFileName(path);
            Folder = System.IO.Path.GetDirectoryName(path) ?? string.Empty;
            // El icono se prepara aquí (puede ejecutarse en segundo plano); el ImageSource se crea en la UI.
            _icon = SpriteBuilder.GetGameIcon((GameVersion)file.Game) ?? SpriteBuilder.GetGameIcon(file.Version);
        }

        public string Path { get; }
        public SaveFile File { get; }
        public string Name { get; }
        public string Folder { get; }
        public string Game { get; }
        public string TrainerName { get; }
        public string PlayTime { get; }
        public string Summary => $"{TrainerName} · {PlayTime} · {File.GetType().Name}";

        public ImageSource ImageUrl => _image ??= ImageSourceUtil.ToSource(_icon, 2);

        public bool LocatedAt(string path) => path == Path;

        public bool IsSameFolder(string folder) => Directory.Exists(folder) && Folder.StartsWith(folder, System.StringComparison.Ordinal);
    }
}
