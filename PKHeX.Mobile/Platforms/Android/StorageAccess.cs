using System;
using Android.Content;
using Android.Provider;
using Microsoft.Maui.ApplicationModel;

namespace PKHeX.Mobile.Logic
{
    /// <summary>
    /// "Acceso a todos los archivos" (Android 11+): necesario para leer y sobrescribir las partidas
    /// de los emuladores en su ubicación original.
    /// </summary>
    public static partial class StorageAccess
    {
        public static bool HasAllFilesAccess => Android.OS.Environment.IsExternalStorageManager;

        public static void RequestAllFilesAccess()
        {
            var activity = Platform.CurrentActivity;
            if (activity == null)
                return;
            try
            {
                var intent = new Intent(Settings.ActionManageAppAllFilesAccessPermission);
                intent.SetData(Android.Net.Uri.Parse("package:" + activity.PackageName));
                activity.StartActivity(intent);
            }
            catch (Exception)
            {
                activity.StartActivity(new Intent(Settings.ActionManageAllFilesAccessPermission));
            }
        }

        public static string ExternalRoot => Android.OS.Environment.ExternalStorageDirectory?.AbsolutePath ?? "/storage/emulated/0";

        public static string AppCacheDir => Platform.AppContext.CacheDir?.AbsolutePath ?? string.Empty;
    }
}
