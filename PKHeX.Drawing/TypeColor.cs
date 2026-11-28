using PKHeX.Core;
using SkiaSharp;
using static PKHeX.Core.MoveType;

namespace PKHeX.Drawing
{
    /// <summary> Colores por tipo (de TypeColor, kwsch/PKHeX 26.10.18, GPLv3). </summary>
    public static class TypeColor
    {
        public static SKColor Stellar => new(0xFF, 0xFF, 0xE0); // LightYellow

        public static SKColor GetTeraSpriteColor(byte elementalType)
            => elementalType == TeraTypeUtil.Stellar ? Stellar : GetTypeSpriteColor(elementalType);

        public static SKColor GetTypeSpriteColor(byte type) => (MoveType)type switch
        {
            Normal   => new SKColor(159, 161, 159),
            Fighting => new SKColor(255, 128, 000),
            Flying   => new SKColor(129, 185, 239),
            Poison   => new SKColor(143, 065, 203),
            Ground   => new SKColor(145, 081, 033),
            Rock     => new SKColor(175, 169, 129),
            Bug      => new SKColor(145, 161, 025),
            Ghost    => new SKColor(112, 065, 112),
            Steel    => new SKColor(096, 161, 184),
            Fire     => new SKColor(230, 040, 041),
            Water    => new SKColor(041, 128, 239),
            Grass    => new SKColor(063, 161, 041),
            Electric => new SKColor(250, 192, 000),
            Psychic  => new SKColor(239, 065, 121),
            Ice      => new SKColor(063, 216, 255),
            Dragon   => new SKColor(080, 097, 225),
            Dark     => new SKColor(080, 065, 063),
            Fairy    => new SKColor(239, 113, 239),
            _ => SKColors.Gray,
        };
    }
}
