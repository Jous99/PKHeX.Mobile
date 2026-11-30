using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Maui.Storage;
using PKHeX.Core;

namespace PKHeX.Mobile.Logic
{
    /// <summary>
    /// Lectura, búsqueda y guardado de partidas.
    /// </summary>
    public static class SaveIO
    {
        private const int MaxSaveSize = 64 * 1024 * 1024;
        private const int MaxScanDepth = 5;

        // Extensiones típicas de partidas (emuladores y volcados de consola). "main" = Switch.
        private static readonly HashSet<string> SaveExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".sav", ".dsv", ".srm", ".dat", ".bin", ".gci", ".raw", ".sa1", ".sa2", ".fla", ".eep", ".gsv", ".bak",
        };

        private static readonly HashSet<string> SaveNames = new(StringComparer.OrdinalIgnoreCase) { "main", "savedata", "SaveData" };

        /// <summary> Busca partidas válidas en las carpetas configuradas (en segundo plano). </summary>
        public static Task ScanAsync(IEnumerable<string> folders, Action<SaveFile> found, CancellationToken token)
        {
            var list = folders.ToList();
            return Task.Run(() =>
            {
                var seen = new HashSet<string>(StringComparer.Ordinal);
                var backups = AppSettings.BackupFolder + "/";
                var options = new EnumerationOptions
                {
                    RecurseSubdirectories = true,
                    MaxRecursionDepth = MaxScanDepth,
                    IgnoreInaccessible = true,
                    AttributesToSkip = FileAttributes.System,
                    ReturnSpecialDirectories = false,
                };

                foreach (var folder in list)
                {
                    if (token.IsCancellationRequested)
                        return;
                    if (!Directory.Exists(folder))
                        continue;

                    IEnumerable<FileInfo> files;
                    try { files = new DirectoryInfo(folder).EnumerateFiles("*", options); }
                    catch (Exception) { continue; }

                    foreach (var fi in files)
                    {
                        if (token.IsCancellationRequested)
                            return;
                        if (fi.FullName.StartsWith(backups, StringComparison.Ordinal))
                            continue; // las copias de seguridad de la app no son partidas a editar
                        if (!IsCandidate(fi))
                            continue;
                        if (!seen.Add(fi.FullName))
                            continue;

                        var sav = TryGetSaveFile(fi.FullName);
                        if (sav != null)
                            found(sav);
                    }
                }
            }, token);
        }

        /// <summary> ¿Puede ser una partida? (extensión o nombre conocido y tamaño válido, sin leer el archivo). </summary>
        public static bool IsCandidate(FileInfo fi)
        {
            // Filtra por nombre y tamaño ANTES de leer: el original leía todos los ficheros completos.
            if (!SaveExtensions.Contains(fi.Extension) && !SaveNames.Contains(fi.Name))
                return false;
            long len;
            try { len = fi.Length; }
            catch (Exception) { return false; }
            return len is > 0 and <= MaxSaveSize && SaveUtil.IsSizeValid(len);
        }

        public static SaveFile TryGetSaveFile(string filePath)
        {
            try
            {
                var data = File.ReadAllBytes(filePath);
                if (!SaveUtil.IsSizeValid(data.Length))
                    return null;
                var sav = SaveUtil.GetSaveFile(data, filePath);
                // En PKHeX.Core 26 la ruta no se asigna sola: sin ella no hay "guardar en el sitio" ni deduplicado.
                sav?.Metadata.SetExtraInfo(filePath);
                return sav;
            }
            catch (Exception)
            {
                return null; // búsqueda en segundo plano: se ignoran errores
            }
        }

        /// <summary> Selector de archivos del sistema (para partidas fuera de las carpetas escaneadas). </summary>
        public static async Task<SaveFile> PickSaveFile()
        {
            try
            {
                var file = await FilePicker.Default.PickAsync(PickOptions.Default);
                if (file == null)
                    return null;

                await using var stream = await file.OpenReadAsync();
                var len = stream.Length;
                if (len > MaxSaveSize || !SaveUtil.IsSizeValid(len))
                {
                    await Dialogs.Alert("El archivo no tiene el tamaño de una partida compatible.");
                    return null;
                }

                var data = new byte[len];
                await stream.ReadExactlyAsync(data);
                var sav = SaveUtil.GetSaveFile(data, file.FullPath);
                if (sav == null)
                {
                    await Dialogs.Alert("No se reconoce el formato de la partida.");
                    return null;
                }
                sav.Metadata.SetExtraInfo(file.FullPath);
                return sav;
            }
            catch (Exception ex)
            {
                await Dialogs.Alert($"Error al abrir el archivo:\n{ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// ¿Se puede sobrescribir el archivo original? (No si viene del selector de archivos, que entrega una copia en caché.)
        /// </summary>
        public static bool CanSaveInPlace(SaveFile sav)
        {
            var path = sav.Metadata.FilePath;
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                return false;
            var cache = StorageAccess.AppCacheDir;
            return string.IsNullOrEmpty(cache) || !path.StartsWith(cache, StringComparison.Ordinal);
        }

        /// <summary> Sobrescribe la partida original, guardando antes una copia de seguridad. </summary>
        public static async Task<bool> SaveInPlace(SaveFile sav)
        {
            if (!sav.State.Exportable)
            {
                await Dialogs.Alert("Esta partida no se puede exportar.");
                return false;
            }
            var path = sav.Metadata.FilePath;
            try
            {
                var data = sav.Write().ToArray();
                await Task.Run(() =>
                {
                    SaveBackup(sav);
                    var tmp = path + ".pkhex.tmp";
                    File.WriteAllBytes(tmp, data);
                    File.Move(tmp, path, true); // escritura atómica: evita partidas corruptas si se corta
                });
                await Dialogs.Alert($"Partida guardada en:\n{path}\n\nCopia de seguridad en:\n{AppSettings.BackupFolder}", "Guardado");
                return true;
            }
            catch (Exception ex)
            {
                await Dialogs.Alert($"No se pudo escribir en \"{path}\".\nConcede \"Acceso a todos los archivos\" en Ajustes.\n\n{ex.Message}");
                return false;
            }
        }

        /// <summary> Guarda una copia en /PKHeX/exports/fecha/. </summary>
        public static async Task<bool> ExportCopy(SaveFile sav)
        {
            if (!sav.State.Exportable)
            {
                await Dialogs.Alert("Esta partida no se puede exportar.");
                return false;
            }

            var folder = Path.Combine(AppSettings.ExportFolder, DateTime.Now.ToString("yyyy-MM-dd HH.mm.ss"));
            var name = Path.GetFileName(sav.Metadata.FilePath);
            if (string.IsNullOrWhiteSpace(name))
                name = "main";
            var path = Path.Combine(folder, name);
            try
            {
                var data = sav.Write().ToArray();
                await Task.Run(() =>
                {
                    Directory.CreateDirectory(folder);
                    SaveBackup(sav);
                    File.WriteAllBytes(path, data);
                });
                await Dialogs.Alert($"Partida exportada a:\n{path}", "Exportado");
                return true;
            }
            catch (Exception ex)
            {
                await Dialogs.Alert($"No se pudo acceder a \"{folder}\".\nConcede \"Acceso a todos los archivos\" en Ajustes.\n\n{ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Copia el archivo original del disco a /PKHeX/backups antes de escribir (una por estado original).
        /// </summary>
        private static void SaveBackup(SaveFile sav)
        {
            try
            {
                var original = sav.Metadata.FilePath;
                if (string.IsNullOrEmpty(original) || !File.Exists(original))
                    return;
                Directory.CreateDirectory(AppSettings.BackupFolder);
                var bakName = sav.Metadata.GetBackupFileName(AppSettings.BackupFolder);
                if (File.Exists(bakName))
                    return; // ya existe copia de este estado original
                File.Copy(original, bakName);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Backup failed: {ex}");
            }
        }
    }
}
