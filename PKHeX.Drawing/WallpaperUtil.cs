using PKHeX.Core;
using SkiaSharp;
using static PKHeX.Core.GameVersion;

namespace PKHeX.Drawing
{
    /// <summary>
    /// Fondos de caja. Adaptado de WallpaperUtil (PKHeX.Drawing.Misc, kwsch/PKHeX 26.10.18, GPLv3).
    /// </summary>
    public static class WallpaperUtil
    {
        private static SKBitmap DefaultWallpaper => SpriteBuilder.Load("box_wp16xy");

        public static SKBitmap GetWallpaper(SaveFile sav, int box)
        {
            if (sav is SAV3Colosseum or SAV3XD) // fijo por caja
                return GetWallpaperBitmap(sav.Version, box);
            if (sav is SAV4BR) // fijo por caja
                return GetWallpaperBitmap(DP, box % 16);
            if (sav is SAV9ZA) // ciudad Luminalia
                return SpriteBuilder.Load("box_wp02bdsp") ?? DefaultWallpaper;
            if (sav is SAV8LA) // pradera
                return SpriteBuilder.Load("box_wp01bdsp") ?? DefaultWallpaper;
            if (sav is not IBoxDetailWallpaper wp)
                return DefaultWallpaper;
            return GetWallpaperBitmap(sav.Version, wp.GetBoxWallpaper(box));
        }

        private static SKBitmap GetWallpaperBitmap(GameVersion version, int index)
            => SpriteBuilder.Load(GetWallpaperResourceName(version, index)) ?? DefaultWallpaper;

        public static string GetWallpaperResourceName(GameVersion version, int index)
        {
            index++; // los recursos empiezan en 1
            var suffix = GetResourceSuffix(version, index);
            var variant = version switch
            {
                SL when index is 20 => "_n", // Naranja
                VL when index is 20 => "_u", // Uva
                _ => string.Empty,
            };
            return $"box_wp{index:00}{suffix}{variant}";
        }

        private static string GetResourceSuffix(GameVersion version, int index) => version.Context switch
        {
            EntityContext.Gen3 when version == E => "e",
            EntityContext.Gen3 when FRLG.Contains(version) && index > 12 => "frlg",
            EntityContext.Gen3 => "rs",
            _ when version == COLO => "colo",
            _ when version == XD => "xd",

            EntityContext.Gen4 when DP.Contains(version) || index <= 16 => "dp",
            EntityContext.Gen4 when version == Pt => "pt",
            EntityContext.Gen4 when HGSS.Contains(version) => "hgss",

            EntityContext.Gen5 => B2W2.Contains(version) && index > 16 ? "b2w2" : "bw",
            EntityContext.Gen6 => ORAS.Contains(version) && index > 16 ? "ao" : "xy",
            EntityContext.Gen7 => "xy",
            EntityContext.Gen8b => "bdsp",
            EntityContext.Gen8 => "swsh",
            EntityContext.Gen9 => "sv",
            _ => string.Empty,
        };
    }
}
