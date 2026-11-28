using PKHeX.Core;
using SkiaSharp;

namespace PKHeX.Drawing
{
    /// <summary>
    /// Sprites de Pokémon, Poké Balls y huecos de caja.
    /// Adaptado a SkiaSharp de SpriteUtil de kwsch/PKHeX 26.10.18 (GPLv3).
    /// </summary>
    public static class SpriteUtil
    {
        public static readonly SpriteBuilder Spriter = new();

        private const int MaxSlotCount = 30; // huecos por caja
        private const int SpriteWidth = SpriteBuilder.Width;
        private const int SpriteHeight = SpriteBuilder.Height;
        private const int PartyMarkShiftX = SpriteWidth - 16;
        private const int SlotLockShiftX = SpriteWidth - 14;
        private const int SlotTeamShiftX = SpriteWidth - 19;
        private const int FlagIllegalShiftY = SpriteHeight - 16;

        /// <summary> Franja superior con el color del teratipo (Escarlata/Púrpura). </summary>
        public static bool ShowTeraType { get; set; } = true;
        private const int TeraStripeThickness = 4;
        private const byte TeraStripeOpacity = 0xC0;

        public static void Initialize(SaveFile sav) => Spriter.Initialize(sav);

        public static SKBitmap GetBallSprite(byte ball)
            => SpriteBuilder.Load(SpriteName.GetResourceStringBall(ball)) ?? SpriteBuilder.Load("_ball4"); // Poké Ball por defecto

        public static SKBitmap GetSprite(ushort species, byte form, byte gender, uint formarg, int item, bool isegg, Shiny shiny, EntityContext context = EntityContext.None)
            => Spriter.GetSprite(species, form, gender, formarg, item, isegg, shiny, context);

        private static SKBitmap GetSprite(PKM pk)
        {
            var formarg = pk is IFormArgument f ? f.FormArgument : 0;
            var shiny = ShinyExtensions.GetType(pk);

            var img = GetSprite(pk.Species, pk.Form, pk.Gender, formarg, pk.SpriteItem, pk.IsEgg, shiny, pk.Context);
            if (pk is IShadowCapture { IsShadow: true })
            {
                const ushort Lugia = (int)Species.Lugia;
                if (pk.Species is Lugia) // sprite oscuro de XD
                    img = Spriter.GetSprite(SpriteBuilder.ShadowLugia, Lugia, pk.SpriteItem, pk.IsEgg, shiny, pk.Context);

                GetSpriteGlow(pk, 75, 0, 130, out var pixels, out var baseSprite, true);
                var glowImg = ImageUtil.GetBitmap(pixels, baseSprite.Width, baseSprite.Height);
                return ImageUtil.LayerImage(glowImg, img, 0, 0);
            }
            if (pk is IGigantamaxReadOnly { CanGigantamax: true })
            {
                var gm = SpriteBuilder.Load("dyna");
                return ImageUtil.LayerImage(img, gm, (img.Width - gm.Width) / 2, 0);
            }
            if (pk is IAlphaReadOnly { IsAlpha: true })
                return ImageUtil.LayerImage(img, SpriteBuilder.Load("alpha_alt"), SlotTeamShiftX, 0);
            return img;
        }

        /// <summary>
        /// Sprite de un hueco: marca de ilegal, franja de teratipo y marcas de caja (bloqueado, equipo...).
        /// </summary>
        private static SKBitmap GetSprite(PKM pk, SaveFile sav, int box, int slot, bool flagIllegal)
        {
            bool inBox = (uint)slot < MaxSlotCount && box >= 0;
            bool empty = pk.Species == 0;
            var sprite = empty ? Spriter.None : pk.Sprite();

            if (!empty)
            {
                if (ShowTeraType && pk is ITeraType t && TeraTypeUtil.IsOverrideValid((byte)t.TeraType))
                    sprite = ImageUtil.WithTopStripe(sprite, TypeColor.GetTeraSpriteColor((byte)t.TeraType), TeraStripeThickness, TeraStripeOpacity);

                if (flagIllegal)
                {
                    var storage = inBox ? StorageSlotType.Box : StorageSlotType.Party;
                    var la = pk.GetType() == sav.PKMType
                        ? new LegalityAnalysis(pk, sav.Personal, storage)
                        : new LegalityAnalysis(pk, pk.PersonalInfo, storage);
                    if (!la.Valid)
                        sprite = ImageUtil.LayerImage(sprite, SpriteBuilder.Load("warn"), 0, FlagIllegalShiftY);
                    else if (pk.Format >= 8 && MoveInfo.IsDummiedMoveAny(pk))
                        sprite = ImageUtil.LayerImage(sprite, SpriteBuilder.Load("hint"), 0, FlagIllegalShiftY);
                }
            }

            if (inBox)
            {
                var flags = sav.GetBoxSlotFlags(box, slot);
                if (flags.IsBattleTeam() >= 0)
                    sprite = ImageUtil.LayerImage(sprite, SpriteBuilder.Load("team"), SlotTeamShiftX, 0);
                if (flags.HasFlag(StorageSlotSource.Locked))
                    sprite = ImageUtil.LayerImage(sprite, SpriteBuilder.Load("locked"), SlotLockShiftX, 0);
                int party = flags.IsParty();
                if (party >= 0)
                    sprite = ImageUtil.LayerImage(sprite, SpriteBuilder.Load($"party{party + 1}"), PartyMarkShiftX, 0);
                if (flags.HasFlag(StorageSlotSource.Starter))
                    sprite = ImageUtil.LayerImage(sprite, SpriteBuilder.Load("starter"), 0, 0);
            }
            return sprite;
        }

        public static void GetSpriteGlow(PKM pk, byte blue, byte green, byte red, out byte[] pixels, out SKBitmap baseSprite, bool forceHollow = false)
        {
            bool egg = pk.IsEgg;
            var formarg = pk is IFormArgument f ? f.FormArgument : 0;
            var shiny = pk.IsShiny ? Shiny.Always : Shiny.Never;
            baseSprite = GetSprite(pk.Species, pk.Form, pk.Gender, formarg, 0, egg, shiny, pk.Context);
            GetSpriteGlow(baseSprite, blue, green, red, out pixels, forceHollow || egg);
        }

        public static void GetSpriteGlow(SKBitmap baseSprite, byte blue, byte green, byte red, out byte[] pixels, bool forceHollow = false)
        {
            pixels = ImageUtil.GetBitmapData(baseSprite);
            if (!forceHollow)
            {
                ImageUtil.GlowEdges(pixels, blue, green, red, baseSprite.Width);
                return;
            }
            // Solo el halo: se quitan los píxeles opacos del sprite original.
            var original = (byte[])pixels.Clone();
            ImageUtil.SetAllUsedPixelsOpaque(pixels);
            ImageUtil.GlowEdges(pixels, blue, green, red, baseSprite.Width);
            ImageUtil.RemovePixels(pixels, original);
        }

        // Métodos de extensión
        public static SKBitmap Sprite(this PKM pk) => GetSprite(pk);

        public static SKBitmap Sprite(this PKM pk, SaveFile sav, int box, int slot, bool flagIllegal = false)
            => GetSprite(pk, sav, box, slot, flagIllegal);

        public static SKBitmap WallpaperSKBitmap(this SaveFile sav, int box) => WallpaperUtil.GetWallpaper(sav, box);
    }
}
