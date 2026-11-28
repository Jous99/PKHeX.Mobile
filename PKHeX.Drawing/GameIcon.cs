using PKHeX.Core;
using SkiaSharp;

namespace PKHeX.Drawing
{
    /// <summary>
    /// Carátulas de juego para la lista de partidas. Solo existen para los juegos hasta Gen 7;
    /// para el resto se devuelve el sprite de su Poké Ball característica.
    /// </summary>
    public static class GameIcon
    {
        public static SKBitmap Get(SaveFile sav)
        {
            var byGame = SpriteBuilder.Load($"game_{(int)sav.Version}")
                         ?? SpriteBuilder.Load($"game_{sav.Version}");
            if (byGame != null)
                return byGame;

            // Sin carátula: Poké Ball (o Ball de Hisui en Leyendas: Arceus).
            byte ball = sav is SAV8LA ? (byte)Ball.LAPoke : (byte)Ball.Poke;
            return SpriteUtil.GetBallSprite(ball);
        }
    }
}
