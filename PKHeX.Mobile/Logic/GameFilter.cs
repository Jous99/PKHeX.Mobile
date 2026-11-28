using PKHeX.Core;

namespace PKHeX.Mobile.Logic
{
    /// <summary>
    /// Limita lo que se puede añadir a una partida a lo que existe en ese juego
    /// (especie y forma presentes en sus datos, según PKHeX.Core).
    /// </summary>
    public static class GameFilter
    {
        public static bool IsAllowed(SaveFile sav, ushort species, byte form)
            => species != 0
               && species <= sav.MaxSpeciesID
               && sav.Personal.IsSpeciesInGame(species)
               && sav.Personal.IsPresentInGame(species, form);

        /// <summary> Comprueba un Pokémon que se va a importar; devuelve el motivo si no está en el juego. </summary>
        public static bool Check(SaveFile sav, PKM pk, out string reason)
        {
            reason = null;
            if (pk == null || pk.Species == 0)
                return true;
            if (IsAllowed(sav, pk.Species, pk.Form))
                return true;
            var name = (uint)pk.Species < GameInfo.Strings.specieslist.Length ? GameInfo.Strings.specieslist[pk.Species] : pk.Species.ToString();
            reason = $"{name} (forma {pk.Form}) no existe en {GameInfo.GetVersionName(sav.Version)}.";
            return false;
        }
    }
}
