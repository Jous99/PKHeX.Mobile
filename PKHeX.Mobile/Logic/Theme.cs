using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using PKHeX.Core;
using static PKHeX.Core.GameVersion;

namespace PKHeX.Mobile.Logic
{
    /// <summary>
    /// Identidad visual por juego: un código corto y un color propio. El color de la partida abierta
    /// se usa como único acento de la interfaz (foco, pestaña activa, botón principal).
    /// </summary>
    public static class Theme
    {
        public static readonly Color DefaultAccent = Color.FromArgb("#E5484D");

        private static readonly Dictionary<GameVersion, string> Colors = new()
        {
            [RD] = "#C94A3E", [GN] = "#4F8A4C", [BU] = "#3F6CB5", [YW] = "#D9A92B",
            [GD] = "#B8963A", [SI] = "#9AA3AD", [C] = "#5DA9C9",
            [R] = "#B23B3B", [S] = "#2F5FA8", [E] = "#2F9E6A", [FR] = "#D0623A", [LG] = "#7DAA3A",
            [CXD] = "#7C6BB0", [COLO] = "#7C6BB0", [XD] = "#5B4F9E",
            [D] = "#4A73C0", [P] = "#C07A9E", [Pt] = "#8C8C96", [HG] = "#C9A23A", [SS] = "#A8B0BA", [BATREV] = "#6B7FA8",
            [B] = "#55555D", [W] = "#B9B9C0", [B2] = "#3F5878", [W2] = "#C9A3A0",
            [X] = "#3D6FD0", [Y] = "#C8403F", [OR] = "#C9463D", [AS] = "#3A63B5",
            [SN] = "#E38B2F", [MN] = "#5B6FC6", [US] = "#E0662F", [UM] = "#6A4FC4", [GP] = "#E2B23A", [GE] = "#A8784A",
            [SW] = "#3E8FD3", [SH] = "#C9415B", [BD] = "#4A7BD0", [SP] = "#C97AA8", [PLA] = "#6E8E73",
            [SL] = "#E2583E", [VL] = "#8B5CF6", [ZA] = "#3FBF9F",
        };

        public static Color GetGameColor(GameVersion version)
            => Colors.TryGetValue(version, out var hex) ? Color.FromArgb(hex) : DefaultAccent;

        /// <summary> Código corto del juego para la ficha (SL, BD, PLA, B2…). </summary>
        public static string GetGameCode(GameVersion version) => version switch
        {
            BATREV => "BR",
            CXD or COLO => "CO",
            Pt => "PT",
            _ => version.ToString().ToUpperInvariant() is { Length: <= 3 } s ? s : version.ToString()[..3].ToUpperInvariant(),
        };

        /// <summary> Texto legible sobre el color del juego. </summary>
        public static Color GetOnColor(Color c) => c.GetLuminosity() > 0.62f ? Color.FromArgb("#111113") : Microsoft.Maui.Graphics.Colors.White;

        /// <summary>
        /// Ajusta el acento para que se vea bien sobre negro y admita texto blanco encima.
        /// </summary>
        public static Color ToAccent(Color c)
        {
            var l = c.GetLuminosity();
            if (l < 0.45f)
                return c.WithLuminosity(0.5f);
            if (l > 0.6f)
                return c.WithLuminosity(0.55f);
            return c;
        }

        public static void ApplyGame(GameVersion version) => ApplyAccent(ToAccent(GetGameColor(version)));

        public static void Reset() => ApplyAccent(DefaultAccent);

        private static void ApplyAccent(Color accent)
        {
            var res = Application.Current?.Resources;
            if (res == null)
                return;
            res["Accent"] = accent;
            res["AccentSoft"] = accent.WithAlpha(0.22f);
        }
    }
}
