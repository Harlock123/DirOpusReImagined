using System;
using System.IO;

namespace DirOpusReImagined
{
    /// <summary>
    /// The macOS app bundle. On macOS DORI ships as DirOpusReImagined.app: the program in Contents/MacOS, and the
    /// default Configuration.xml, BOOKMARKS.MD and the Assets folder in Contents/Resources. The bundle is sealed by its
    /// signature, so nothing may be written inside it: what a portable copy keeps beside the program goes in the
    /// user's dori folder instead, and the first start copies the defaults there.
    /// </summary>
    public static class AppBundle
    {
        /// <summary>The bundle's Contents/Resources folder when <paramref name="baseDirectory"/> is a bundle's Contents/MacOS, else null.</summary>
        public static string? ResourcesFolder(string baseDirectory)
        {
            string macOs = baseDirectory.TrimEnd('/', '\\');
            string? contents = Path.GetDirectoryName(macOs);
            string? app = contents == null ? null : Path.GetDirectoryName(contents);
            if (Path.GetFileName(macOs) != "MacOS" || Path.GetFileName(contents) != "Contents"
                || app == null || !app.EndsWith(".app", StringComparison.OrdinalIgnoreCase))
                return null;
            return Path.Combine(contents!, "Resources");
        }

        /// <summary>This program's bundle resources, or null when it isn't running from an app bundle.</summary>
        public static string? Resources => ResourcesFolder(AppContext.BaseDirectory);

        /// <summary>
        /// Where files kept "beside the program" live (BOOKMARKS.MD, a portable config): the program's own folder, or,
        /// inside an app bundle, the user's dori folder.
        /// </summary>
        public static string ProgramFolder => Resources != null
            ? Path.GetDirectoryName(ConfigFile.GetWritablePath()) ?? "."
            : AppContext.BaseDirectory.TrimEnd('/', '\\');

        /// <summary>The Assets folder in the bundle's resources, or null.</summary>
        public static string? AssetsFolder => Resources is { } r ? Path.Combine(r, "Assets") : null;

        /// <summary>On the first start from an app bundle, copies the default settings and bookmarks to the user's folder.</summary>
        public static void SeedUserFiles()
        {
            if (Resources is not { } resources) return;
            try
            {
                Seed(resources, ConfigFile.Find() != null, Path.GetDirectoryName(ConfigFile.GetWritablePath())!);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // The app starts with its built-in defaults instead.
            }
        }

        /// <summary>
        /// Copies Configuration.xml (unless <paramref name="haveConfig"/>) and BOOKMARKS.MD from
        /// <paramref name="resources"/> into <paramref name="userFolder"/>, never over a file already there.
        /// Gives back how many it copied.
        /// </summary>
        public static int Seed(string resources, bool haveConfig, string userFolder)
        {
            int copied = 0;
            foreach (string name in new[] { ConfigFile.FileName, SettingsTransfer.BookmarksFile })
            {
                string from = Path.Combine(resources, name), to = Path.Combine(userFolder, name);
                if ((name == ConfigFile.FileName && haveConfig) || !File.Exists(from) || File.Exists(to)) continue;
                Directory.CreateDirectory(userFolder);
                File.Copy(from, to);
                copied++;
            }
            return copied;
        }
    }
}
