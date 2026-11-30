using System;
using System.Collections.Generic;
using System.Linq;
using PKHeX.Core;
using PKHeX.Core.AutoMod;

namespace PKHeX.Mobile.Logic
{
    /// <summary>
    /// Envoltorio seguro de AutoMod (Legalizar).
    /// </summary>
    public static class LegalizeUtil
    {
        private static readonly object Gate = new();

        private static readonly List<GameVersion> ValidVersions = Enum.GetValues<GameVersion>()
            // PKHeX.Core 26.10.18 ya lista Pokémon Winds/Waves, pero sin contexto de juego: AutoMod falla
            // (ArgumentOutOfRange "context = None") si intenta generar encuentros para ellas.
            .Where(v => v.IsValidSavedVersion() && v.Context != EntityContext.None)
            .Reverse() // de la más nueva a la más antigua
            .ToList();

        /// <summary> Configuración global de AutoMod. Llamar una vez al arrancar. </summary>
        public static void Configure()
        {
            // Si no consigue legalizar, AutoMod devuelve por defecto un Pokémon "de broma" (p. ej. un Bidoof en
            // Diamante Brillante). En una app que escribe en tu partida eso sustituiría tu Pokémon sin avisar.
            Legalizer.EnableEasterEggs = false;
            APILegality.GameVersionPriority = GameVersionPriorityType.PriorityOrder;
            APILegality.PriorityOrder = ValidVersions;
        }

        /// <summary> Primero las versiones del propio juego de la partida (p. ej. BD/SP), luego el resto. </summary>
        private static List<GameVersion> GetOrder(GameVersion version)
        {
            var group = GameUtil.GetMetLocationVersionGroup(version);
            bool Native(GameVersion v) => v == version || group.Contains(v);
            return ValidVersions.Where(Native).Concat(ValidVersions.Where(v => !Native(v))).ToList();
        }

        /// <summary>
        /// Intenta legalizar <paramref name="pk"/> para la partida <paramref name="sav"/>.
        /// Devuelve null (con el motivo) si AutoMod no lo consigue o si el resultado no es la misma especie:
        /// nunca se sustituye por otro Pokémon.
        /// </summary>
        public static PKM TryLegalize(PKM pk, SaveFile sav, out string message)
        {
            message = null;
            if (pk == null || pk.Species == 0)
            {
                message = "No hay ningún Pokémon que legalizar.";
                return null;
            }

            var copy = pk.Clone();
            copy.RefreshChecksum();
            if (new LegalityAnalysis(copy).Valid)
            {
                message = "Ya es legal.";
                return null;
            }

            try
            {
                var set = GetSet(copy);
                APILegality.AsyncLegalizationResult r;
                lock (Gate) // PriorityOrder es estático en AutoMod
                {
                    APILegality.PriorityOrder = GetOrder(sav.Version);
                    r = sav.GetLegalFromSet(set);
                }

                var result = r?.Created;
                if (r == null || r.Status != LegalizationResult.Regenerated || result == null || result.Species != pk.Species)
                {
                    message = r?.Status == LegalizationResult.Timeout
                        ? "No se pudo legalizar: AutoMod agotó el tiempo de búsqueda."
                        : "No se pudo legalizar: AutoMod no encontró un encuentro válido con estos datos.";
                    return null;
                }

                result.RefreshChecksum();
                if (!new LegalityAnalysis(result).Valid)
                {
                    message = "No se pudo legalizar: el resultado sigue sin ser legal.";
                    return null;
                }
                return result;
            }
            catch (Exception ex)
            {
                var inner = ex is AggregateException a && a.InnerExceptions.Count != 0 ? a.InnerExceptions[0] : ex;
                message = $"No se pudo legalizar: {inner.GetType().Name}: {inner.Message}";
                return null;
            }
        }

        /// <summary>
        /// Crea un Pokémon nuevo de la especie indicada para la partida. Intenta generarlo legal con AutoMod
        /// (encuentro real, movimientos válidos); si no lo consigue, crea uno básico con los datos del entrenador
        /// de la partida y <paramref name="legal"/> = false.
        /// </summary>
        public static PKM Create(SaveFile sav, ushort species, out bool legal)
        {
            legal = false;
            var name = GameInfo.GetStrings("en").specieslist[species];
            try
            {
                var set = new ShowdownSet(name);
                APILegality.AsyncLegalizationResult r;
                lock (Gate)
                {
                    APILegality.PriorityOrder = GetOrder(sav.Version);
                    r = sav.GetLegalFromSet(set);
                }
                var created = r?.Created;
                if (r != null && r.Status == LegalizationResult.Regenerated && created != null && created.Species == species)
                {
                    created.RefreshChecksum();
                    if (new LegalityAnalysis(created).Valid)
                    {
                        legal = true;
                        return created;
                    }
                }
            }
            catch (Exception) { /* se crea uno básico */ }

            var pk = sav.BlankPKM;
            EntityTemplates.TemplateFields(pk, sav);
            pk.Species = species;
            pk.Form = 0;
            pk.CurrentLevel = 5;
            pk.PID = Util.Rand32();
            pk.SetDefaultNickname();
            var moves = new ushort[4];
            pk.GetMoveSet(moves);
            pk.SetMoves(moves);
            pk.Heal();
            pk.RefreshChecksum();
            return pk;
        }

        /// <summary>
        /// Set Showdown del Pokémon. Si su habilidad no es válida para la especie/forma (típico de un Pokémon
        /// ilegal), se omite para que AutoMod elija una correcta: con "Ability: (None)" nunca encuentra encuentro.
        /// </summary>
        private static ShowdownSet GetSet(PKM pk)
        {
            var text = ShowdownParsing.GetShowdownText(pk);
            if (IsAbilityValid(pk))
                return new ShowdownSet(text);
            var lines = text.Split('\n')
                .Select(l => l.TrimEnd('\r'))
                .Where(l => !l.StartsWith("Ability:", StringComparison.Ordinal));
            return new ShowdownSet(string.Join("\n", lines));
        }

        private static bool IsAbilityValid(PKM pk)
        {
            if (pk.Ability <= 0)
                return false;
            var pi = pk.PersonalInfo;
            for (int i = 0; i < pi.AbilityCount; i++)
            {
                if (pi.GetAbilityAtIndex(i) == pk.Ability)
                    return true;
            }
            return false;
        }
    }
}
