using PKHeX.Core;
using SkiaSharp;

namespace PKHeX.Drawing
{
    /// <summary>
    /// Sprites 68x56 con objeto, huevo y estrella variocolor superpuestos.
    /// Adaptado a SkiaSharp de SpriteBuilder, SpriteBuilder5668s y SpriteBuilder5668a de kwsch/PKHeX 26.10.18 (GPLv3).
    /// Dos juegos de sprites, como en PKHeX: "b_" (clásico, hasta el nº 905) y "a_" (artwork, hasta el nº 1025).
    /// Escarlata/Púrpura y Leyendas Z-A usan primero "a_"; el resto, primero "b_". Si falta, se prueba el otro.
    /// </summary>
    public sealed class SpriteBuilder
    {
        public static bool ShowEggSpriteAsItem { get; set; } = true;

        public const int Width = 68;
        public const int Height = 56;

        private const int ItemShiftX = 2;
        private const int ItemShiftY = 2;
        private const int ItemMaxSize = 32;
        private const int EggItemShiftX = 18;
        private const int EggItemShiftY = 1;

        private const double UnknownFormTransparency = 0.5;
        private const double ShinyTransparency = 0.7;
        private const double EggUnderLayerTransparency = 0.33;

        public static SKBitmap Load(string name) => ResourceFetch.LoadBitmapResource(name);

        private char Prefix = 'b';
        private char Other => Prefix == 'a' ? 'b' : 'a';

        public SKBitmap None => Load("b_0");
        private static SKBitmap Unknown => Load("b_unknown");
        public static SKBitmap UnknownItem => Load("bitem_unk");
        public static SKBitmap ItemTM => Load("bitem_tm");
        public static SKBitmap ItemTR => Load("bitem_tr");
        public static SKBitmap ShadowLugia => Load("b_249x");

        private SKBitmap GetEggSprite(ushort species) => species == (int)Species.Manaphy
            ? Load($"{Prefix}_490_e") ?? Load("b_490_e")
            : Load($"{Prefix}_egg") ?? Load("b_egg");

        private GameVersion Version;

        public void Initialize(SaveFile sav)
        {
            Prefix = sav is SAV9SV or SAV9ZA ? 'a' : 'b';
            if (sav.Generation != 3)
                return;
            // Rojo Fuego / Verde Hoja muestran formas distintas de Deoxys.
            Version = sav.Version;
            if (Version == GameVersion.FRLG)
                Version = ReferenceEquals(sav.Personal, PersonalTable.FR) ? GameVersion.FR : GameVersion.LG;
        }

        private static byte GetDeoxysForm(GameVersion version) => version switch
        {
            GameVersion.FR => 1, // Ataque
            GameVersion.LG => 2, // Defensa
            GameVersion.E => 3, // Velocidad
            _ => 0,
        };

        private static byte GetArceusForm4(byte form) => form switch
        {
            > 9 => --form, // reajuste a los tipos de Gen5+
            9 => byte.MaxValue, // tipo ??? (Curse): sin sprite
            _ => form,
        };

        public SKBitmap GetSprite(ushort species, byte form, byte gender, uint formarg, int heldItem, bool isEgg, Shiny shiny = Shiny.Never, EntityContext context = EntityContext.None)
        {
            if (species == 0)
                return None;

            if (context == EntityContext.Gen3 && species == (int)Species.Deoxys)
                form = GetDeoxysForm(Version);
            else if (context == EntityContext.Gen4 && species == (int)Species.Arceus)
                form = GetArceusForm4(form);

            var baseImage = GetBaseImage(species, form, gender, formarg, shiny.IsShiny(), context);
            return GetSprite(baseImage, species, heldItem, isEgg, shiny, context);
        }

        public SKBitmap GetSprite(SKBitmap baseSprite, ushort species, int heldItem, bool isEgg, Shiny shiny, EntityContext context = EntityContext.None)
        {
            if (isEgg)
                baseSprite = LayerOverImageEgg(baseSprite, species, heldItem != 0);
            if (heldItem > 0)
                baseSprite = LayerOverImageItem(baseSprite, heldItem, context);
            if (shiny.IsShiny())
            {
                if (shiny == Shiny.AlwaysSquare && !context.IsSquareShinyDifferentiated)
                    shiny = Shiny.Always;
                baseSprite = LayerOverImageShiny(baseSprite, shiny);
            }
            return baseSprite;
        }

        private SKBitmap GetBaseImage(ushort species, byte form, byte gender, uint formarg, bool shiny, EntityContext context)
        {
            var img = FormInfo.IsTotemForm(species, form, context)
                ? GetBaseImageTotem(species, form, gender, formarg, shiny, context)
                : GetBaseImageDefault(species, form, gender, formarg, shiny, context);
            return img ?? GetBaseImageFallback(species, form, gender, formarg, shiny, context);
        }

        private SKBitmap GetBaseImageTotem(ushort species, byte form, byte gender, uint formarg, bool shiny, EntityContext context)
        {
            var baseform = FormInfo.GetTotemBaseForm(species, form);
            var b = GetBaseImageDefault(species, baseform, gender, formarg, shiny, context);
            if (b == null)
                return null;
            SpriteUtil.GetSpriteGlow(b, 0, 165, 255, out var pixels, true);
            var layer = ImageUtil.GetBitmap(pixels, b.Width, b.Height);
            return ImageUtil.LayerImage(b, layer, 0, 0);
        }

        private SKBitmap GetBaseImageDefault(ushort species, byte form, byte gender, uint formarg, bool shiny, EntityContext context)
        {
            var name = SpriteName.GetResourceStringSprite(species, form, gender, formarg, context, shiny);
            return Load(Prefix + name) ?? Load(Other + name);
        }

        private SKBitmap GetBaseImageFallback(ushort species, byte form, byte gender, uint formarg, bool shiny, EntityContext context)
        {
            if (shiny) // sin sprite variocolor: el normal (la estrella se añade aparte)
            {
                var img = GetBaseImageDefault(species, form, gender, formarg, false, context);
                if (img != null)
                    return img;
            }

            // Forma sin sprite: especie base semitransparente con "?" encima.
            var baseImage = Load($"{Prefix}_{species}") ?? Load($"{Other}_{species}");
            if (baseImage == null)
                return Unknown;
            return ImageUtil.LayerImage(baseImage, Unknown, 0, 0, UnknownFormTransparency);
        }

        private SKBitmap LayerOverImageItem(SKBitmap baseImage, int item, EntityContext context)
        {
            var itemimg = GetItemSprite(item, context);
            if (itemimg == null)
                return baseImage;
            // Esquina inferior derecha, sin pegarlo al borde.
            int x = baseImage.Width - itemimg.Width - ((ItemMaxSize - itemimg.Width) / 4) - ItemShiftX;
            int y = baseImage.Height - itemimg.Height - ItemShiftY;
            return ImageUtil.LayerImage(baseImage, itemimg, x, y);
        }

        public SKBitmap GetItemSprite(int item, EntityContext context)
        {
            var lump = HeldItemLumpUtil.GetIsLump(item, context);
            return lump switch
            {
                HeldItemLumpImage.TechnicalMachine => Load($"{Prefix}item_tm") ?? ItemTM,
                HeldItemLumpImage.TechnicalRecord => ItemTR,
                _ => Load($"{Prefix}item_{item}") ?? Load($"{Other}item_{item}") ?? UnknownItem,
            };
        }

        private static SKBitmap LayerOverImageShiny(SKBitmap baseImage, Shiny shiny)
        {
            var rare = shiny is Shiny.AlwaysSquare ? Load("rare_icon_alt_2") : Load("rare_icon_alt");
            return ImageUtil.LayerImage(baseImage, rare, 0, 0, ShinyTransparency);
        }

        private SKBitmap LayerOverImageEgg(SKBitmap baseImage, ushort species, bool hasItem)
        {
            var egg = GetEggSprite(species);
            if (ShowEggSpriteAsItem && !hasItem)
                return ImageUtil.LayerImage(baseImage, egg, EggItemShiftX, EggItemShiftY);

            // Especie semitransparente con el huevo encima.
            var faded = ImageUtil.ChangeOpacity(baseImage, EggUnderLayerTransparency);
            return ImageUtil.LayerImage(faded, egg, 0, 0);
        }
    }
}
