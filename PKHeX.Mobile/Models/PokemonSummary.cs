using System;
using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using PKHeX.Core;
using PKHeX.Drawing;
using PKHeX.Mobile.Logic;

namespace PKHeX.Mobile.Models
{
    public sealed record TypeTag(string Name, Color Color, Color TextColor);
    public sealed record InfoRow(string Label, string Value);
    public sealed record MoveRow(string Name, Color Color);
    public sealed record StatRow(string Label, string Value, double Fraction, Color Color);

    /// <summary>
    /// Datos ya formateados para la ficha de un Pokémon (panel derecho del editor de partida).
    /// </summary>
    public sealed class PokemonSummary
    {
        private static readonly string[] StatLabels = { "PS", "Ata", "Def", "AtE", "DeE", "Vel" };
        private static readonly Color StatLow = Color.FromArgb("#D9774B");
        private static readonly Color StatMid = Color.FromArgb("#D9B44B");
        private static readonly Color StatHigh = Color.FromArgb("#5CC48A");

        public bool IsEmpty { get; private init; }
        public ImageSource Sprite { get; private init; }
        public string Name { get; private init; } = string.Empty;
        public string Subtitle { get; private init; } = string.Empty;
        public IReadOnlyList<TypeTag> Types { get; private init; } = Array.Empty<TypeTag>();
        public IReadOnlyList<InfoRow> Info { get; private init; } = Array.Empty<InfoRow>();
        public IReadOnlyList<MoveRow> Moves { get; private init; } = Array.Empty<MoveRow>();
        public IReadOnlyList<StatRow> Stats { get; private init; } = Array.Empty<StatRow>();
        public bool HasMoves => Moves.Count != 0;
        public bool HasStats => Stats.Count != 0;

        public static PokemonSummary Empty { get; } = new() { IsEmpty = true, Name = "Hueco vacío", Subtitle = "Coloca aquí un Pokémon con Y" };

        public static PokemonSummary From(PKM pk)
        {
            if (pk == null || pk.Species == 0)
                return Empty;

            var s = GameInfo.Strings;
            var pi = pk.PersonalInfo;

            var gender = pk.Gender switch { 0 => " · ♂", 1 => " · ♀", _ => string.Empty };
            var subtitle = pk.IsEgg ? "Huevo" : $"Nv. {pk.CurrentLevel}{gender}{(pk.IsShiny ? " · Variocolor" : string.Empty)}";

            var types = new List<TypeTag> { MakeType(pi.Type1, s) };
            if (pi.Type2 != pi.Type1)
                types.Add(MakeType(pi.Type2, s));
            if (pk is ITeraType t && TeraTypeUtil.IsOverrideValid((byte)t.TeraType))
            {
                var tera = MakeType((byte)t.TeraType, s);
                types.Add(tera with { Name = $"Tera {tera.Name}" });
            }

            var info = new List<InfoRow>();
            if (pk.Format >= 3)
            {
                info.Add(new InfoRow("Habilidad", Get(s.abilitylist, pk.Ability)));
                info.Add(new InfoRow("Naturaleza", Get(s.natures, (int)pk.Nature)));
            }
            if (pk.Format >= 2)
            {
                var items = s.GetItemStrings(pk.Context, pk.Version);
                info.Add(new InfoRow("Objeto", pk.HeldItem > 0 ? Get(items, pk.HeldItem) : "Ninguno"));
            }
            info.Add(new InfoRow("Entrenador", $"{pk.OriginalTrainerName} · {pk.DisplayTID:D5}"));

            var moves = new List<MoveRow>();
            foreach (var m in new[] { pk.Move1, pk.Move2, pk.Move3, pk.Move4 })
            {
                if (m == 0)
                    continue;
                var type = MoveInfo.GetType(m, pk.Context);
                moves.Add(new MoveRow(Get(s.movelist, m), ToMaui(TypeColor.GetTypeSpriteColor(type))));
            }

            // Estadísticas reales (calculadas) y barras según la estadística base de la especie.
            var calc = pk.Clone();
            calc.ResetPartyStats();
            int[] values = { calc.Stat_HPMax, calc.Stat_ATK, calc.Stat_DEF, calc.Stat_SPA, calc.Stat_SPD, calc.Stat_SPE };
            int[] bases = { pi.HP, pi.ATK, pi.DEF, pi.SPA, pi.SPD, pi.SPE };
            var stats = new List<StatRow>(6);
            for (int i = 0; i < 6; i++)
            {
                var b = bases[i];
                var color = b < 60 ? StatLow : b < 100 ? StatMid : StatHigh;
                stats.Add(new StatRow(StatLabels[i], values[i].ToString(), Math.Clamp(b / 180.0, 0.03, 1), color));
            }

            return new PokemonSummary
            {
                Sprite = ImageSourceUtil.ToSource(pk.Sprite(), 2),
                Name = string.IsNullOrWhiteSpace(pk.Nickname) ? Get(s.specieslist, pk.Species) : pk.Nickname,
                Subtitle = subtitle,
                Types = types,
                Info = info,
                Moves = moves,
                Stats = stats,
            };
        }

        private static TypeTag MakeType(byte type, GameStrings s)
        {
            var c = ToMaui(TypeColor.GetTeraSpriteColor(type));
            return new TypeTag(Get(s.types, type).ToUpperInvariant(), c, Theme.GetOnColor(c));
        }

        private static string Get(IReadOnlyList<string> list, int index)
            => (uint)index < (uint)list.Count && !string.IsNullOrEmpty(list[index]) ? list[index] : "—";

        private static Color ToMaui(SkiaSharp.SKColor c) => Color.FromRgba(c.Red, c.Green, c.Blue, c.Alpha);
    }
}
