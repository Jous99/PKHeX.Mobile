using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace PKHeX.Mobile.Logic
{
    /// <summary> Raíces de almacenamiento y nombres legibles de carpetas. </summary>
    public static class FolderNames
    {
        public sealed record StorageRoot(string Name, string Path);

        /// <summary> Memoria interna y tarjetas microSD (/storage/XXXX-XXXX). </summary>
        public static IReadOnlyList<StorageRoot> GetRoots()
        {
            var roots = new List<StorageRoot> { new("Memoria interna", StorageAccess.ExternalRoot) };
            try
            {
                if (Directory.Exists("/storage"))
                {
                    roots.AddRange(Directory.GetDirectories("/storage")
                        .Where(d => !d.EndsWith("/emulated", StringComparison.Ordinal) && !d.EndsWith("/self", StringComparison.Ordinal))
                        .Select(d => new StorageRoot($"Tarjeta SD ({Path.GetFileName(d)})", d)));
                }
            }
            catch (Exception) { /* sin permiso para listar /storage */ }
            return roots;
        }

        /// <summary> "/storage/emulated/0/RetroArch/saves" → "Memoria interna › RetroArch › saves". </summary>
        public static string Friendly(string path)
        {
            if (string.IsNullOrEmpty(path))
                return string.Empty;
            foreach (var root in GetRoots())
            {
                if (path == root.Path)
                    return root.Name;
                if (path.StartsWith(root.Path + "/", StringComparison.Ordinal))
                {
                    var rest = path[(root.Path.Length + 1)..].Replace("/", " › ");
                    return $"{root.Name} › {rest}";
                }
            }
            return path;
        }
    }
}
