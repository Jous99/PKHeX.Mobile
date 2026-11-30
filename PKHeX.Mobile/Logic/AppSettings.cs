using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Microsoft.Maui.Storage;

namespace PKHeX.Mobile.Logic
{
    /// <summary>
    /// Preferencias persistentes de la app.
    /// </summary>
    public static class AppSettings
    {
        public const string GitHubLink = "https://git.joustech.space/Jous/PKHeX.Mobile";
        public const string UpstreamLink = "https://github.com/kwsch/PKHeX.Mobile";

        public static readonly string[] SupportedLanguages = { "ja", "en", "fr", "it", "de", "es", "ko", "zh", "zh2" };

        private const string KeyFolders = "scan_folders";
        private const string KeyLanguage = "game_language";
        private const string KeySecondScreen = "second_screen";
        private const string KeyFlagIllegal = "flag_illegal";
        private const string KeyAutoScan = "auto_scan";

        public static string Root => StorageAccess.ExternalRoot;
        public static string WorkFolder => Path.Combine(Root, "PKHeX");
        public static string BackupFolder => Path.Combine(WorkFolder, "backups");
        public static string ExportFolder => Path.Combine(WorkFolder, "exports");

        /// <summary>
        /// Carpetas habituales de partidas en handhelds Android (memoria interna y microSD).
        /// </summary>
        public static IEnumerable<string> DefaultFolders()
        {
            var roots = new List<string> { Root };
            try
            {
                // Tarjetas microSD: /storage/XXXX-XXXX
                if (Directory.Exists("/storage"))
                {
                    roots.AddRange(Directory.GetDirectories("/storage")
                        .Where(d => !d.EndsWith("/emulated", StringComparison.Ordinal) && !d.EndsWith("/self", StringComparison.Ordinal)));
                }
            }
            catch (Exception) { /* sin permiso para listar /storage */ }

            foreach (var r in roots)
            {
                yield return Path.Combine(r, "PKHeX");
                yield return Path.Combine(r, "RetroArch", "saves");
                yield return Path.Combine(r, "ROMs");
                yield return Path.Combine(r, "Roms");
                yield return Path.Combine(r, "melonDS");
                yield return Path.Combine(r, "Saves");
            }
            yield return Path.Combine(Root, "Download");
        }

        public static List<string> ScanFolders
        {
            get
            {
                // Sin configurar → carpetas por defecto. Configurada (aunque esté vacía) → lo que eligió el usuario.
                if (!Preferences.Default.ContainsKey(KeyFolders))
                    return DefaultFolders().Distinct().ToList();
                var raw = Preferences.Default.Get(KeyFolders, string.Empty);
                return raw.Split('\n').Select(z => z.Trim()).Where(z => z.Length != 0).Distinct().ToList();
            }
            set => Preferences.Default.Set(KeyFolders, string.Join("\n", value ?? new List<string>()));
        }

        public static void ResetScanFolders() => Preferences.Default.Remove(KeyFolders);

        /// <summary> Idioma de los datos del juego (especies, movimientos...). Por defecto, el del sistema. </summary>
        public static string GameLanguage
        {
            get
            {
                var saved = Preferences.Default.Get(KeyLanguage, string.Empty);
                if (SupportedLanguages.Contains(saved))
                    return saved;
                var sys = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
                return SupportedLanguages.Contains(sys) ? sys : "en";
            }
            set => Preferences.Default.Set(KeyLanguage, value);
        }

        public static bool UseSecondScreen
        {
            get => Preferences.Default.Get(KeySecondScreen, true);
            set => Preferences.Default.Set(KeySecondScreen, value);
        }

        /// <summary> Marcar en la caja los Pokémon ilegales (hace un análisis de legalidad por hueco). </summary>
        public static bool FlagIllegal
        {
            get => Preferences.Default.Get(KeyFlagIllegal, true);
            set => Preferences.Default.Set(KeyFlagIllegal, value);
        }

        public static bool AutoScan
        {
            get => Preferences.Default.Get(KeyAutoScan, true);
            set => Preferences.Default.Set(KeyAutoScan, value);
        }
    }
}
