using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Ebandeli.Services;

// Lit l'icône d'un programme, d'un fichier ou d'un raccourci, telle que Windows l'affiche.
internal static class ShellIcons
{
    // Les chemins réseau ne sont pas lus : un serveur absent bloquerait le chargement.
    public static bool CanLoad(string? path) =>
        !string.IsNullOrWhiteSpace(path) && !path.StartsWith(@"\\", StringComparison.Ordinal);

    // Lit l'emplacement d'icône d'un raccourci, de la forme « fichier,index ».
    public static (string File, int Index)? ParseIconLocation(string? location)
    {
        if (string.IsNullOrWhiteSpace(location))
            return null;
        var comma = location.LastIndexOf(',');
        if (comma <= 0 || !int.TryParse(location[(comma + 1)..], out var index))
            return null;
        var file = location[..comma].Trim().Trim('"');
        return file.Length == 0 ? null : (file, index);
    }

    // Renvoie une image figée, utilisable depuis n'importe quel fil, ou null sans icône.
    public static ImageSource? Load(string path)
    {
        var source = IconFile(path);
        if (source.Index is int index)
        {
            var large = new IntPtr[1];
            if (Native.ExtractIconEx(source.File, index, large, null, 1) > 0 && large[0] != IntPtr.Zero)
                return Freeze(large[0]);
        }

        var info = new Native.ShFileInfo();
        var result = Native.SHGetFileInfo(source.File, 0, ref info, (uint)Marshal.SizeOf<Native.ShFileInfo>(), Native.ShgfiIcon | Native.ShgfiLargeIcon);
        if (result == IntPtr.Zero || info.hIcon == IntPtr.Zero)
        {
            if (info.hIcon != IntPtr.Zero)
                Native.DestroyIcon(info.hIcon);
            return null;
        }
        return Freeze(info.hIcon);
    }

    private static ImageSource Freeze(IntPtr icon)
    {
        try
        {
            var source = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(icon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            source.Freeze();
            return source;
        }
        finally
        {
            Native.DestroyIcon(icon);
        }
    }

    // Pour un raccourci, l'icône vient de son emplacement d'icône, sinon de sa cible.
    private static (string File, int? Index) IconFile(string path)
    {
        if (!path.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
            return (path, null);
        try
        {
            var type = Type.GetTypeFromProgID("WScript.Shell");
            if (type == null)
                return (path, null);
            dynamic shell = Activator.CreateInstance(type)!;
            dynamic shortcut = shell.CreateShortcut(path);
            if (ParseIconLocation((string?)shortcut.IconLocation) is { } location && File.Exists(location.File))
                return (location.File, location.Index);

            var target = (string?)shortcut.TargetPath;
            if (!string.IsNullOrWhiteSpace(target) && (File.Exists(target) || Directory.Exists(target)))
                return (target, null);
        }
        catch
        {
            // Le raccourci reste affichable avec son icône d'origine.
        }
        return (path, null);
    }
}
