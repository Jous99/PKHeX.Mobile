using System;
using System.Text;
using PKHeX.Core;
using static PKHeX.Core.Species;

namespace PKHeX.Drawing
{
    /// <summary>
    /// Nombres de recurso de los sprites. Adaptado de PKHeX.Drawing.PokeSprite (kwsch/PKHeX 26.10.18, GPLv3).
    /// </summary>
    public static class SpriteName
    {
        /// <summary> Usar los sprites variocolor dedicados cuando existan (Big Shiny Sprites). </summary>
        public static bool AllowShinySprite { get; set; } = true;

        private const char Separator = '_';
        private const char Cosplay = 'c';
        private const char Shiny = 's';
        private const char GGStarter = 'p';

        public static string GetResourceStringBall(byte ball) => $"_ball{ball}";

        public static string GetResourceStringSprite(ushort species, byte form, byte gender, uint formarg, EntityContext context = Latest.Context, bool shiny = false)
        {
            if (SpeciesDefaultFormSprite.Contains(species))
                form = 0;

            // En Leyendas Z-A, Xerneas siempre se muestra en su forma activa.
            if (species == (ushort)Xerneas && context == EntityContext.Gen9a)
                form = 1;

            var sb = new StringBuilder(12);
            sb.Append(Separator).Append(species);

            if (form != 0)
            {
                sb.Append(Separator).Append(form);

                if (species == (ushort)Pikachu)
                {
                    if (context == EntityContext.Gen6)
                        sb.Append(Cosplay);
                    else if (form == 8)
                        sb.Append(GGStarter);
                }
                else if (species == (ushort)Eevee && form == 1)
                {
                    sb.Append(GGStarter);
                }
            }
            if (gender == 1 && SpeciesGenderedSprite.Contains(species))
                sb.Append('f');

            if (species == (ushort)Alcremie)
            {
                if (form == 0)
                    sb.Append(Separator).Append(form);
                sb.Append(Separator).Append(formarg);
            }

            if (shiny && AllowShinySprite)
                sb.Append(Shiny);
            return sb.ToString();
        }

        private static ReadOnlySpan<ushort> SpeciesDefaultFormSprite =>
        [
            (ushort)Mothim, (ushort)Scatterbug, (ushort)Spewpa, (ushort)Rockruff, (ushort)Mimikyu,
            (ushort)Sinistea, (ushort)Polteageist, (ushort)Urshifu, (ushort)Dudunsparce,
            (ushort)Poltchageist, (ushort)Sinistcha,
        ];

        private static ReadOnlySpan<ushort> SpeciesGenderedSprite =>
        [
            (ushort)Hippopotas, (ushort)Hippowdon, (ushort)Unfezant, (ushort)Frillish, (ushort)Jellicent, (ushort)Pyroar,
        ];
    }
}
