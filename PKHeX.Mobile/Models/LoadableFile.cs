using Microsoft.Maui.Graphics;
using PKHeX.Core;
using PKHeX.Mobile.Logic;

namespace PKHeX.Mobile.Models
{
    public class LoadableSAV
    {
        public LoadableSAV(string path, SaveFile file)
        {
            Path = path;
            File = file;
            Game = GameInfo.GetVersionName(file.Version);
            TrainerName = file.OT;
            PlayTime = file.PlayTimeString;
            Name = System.IO.Path.GetFileName(path);
            GameCode = Theme.GetGameCode(file.Version);
            GameColor = Theme.GetGameColor(file.Version);
            GameCodeColor = Theme.GetOnColor(GameColor);
        }

        public string Path { get; }
        public SaveFile File { get; }
        public string Name { get; }
        public string Game { get; }
        public string TrainerName { get; }
        public string PlayTime { get; }

        public string GameCode { get; }
        public Color GameColor { get; }
        public Color GameCodeColor { get; }

        /// <summary> "JOUS · 112:04 · Gen 9" </summary>
        public string Summary => $"{TrainerName} · {PlayTime} · Gen {File.Generation}";

        public bool LocatedAt(string path) => path == Path;
    }
}
