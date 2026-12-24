using System.Globalization;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Ebandeli.Services;

// Le nom et la photo du compte Windows, affichés en tête du menu.
internal static class UserIdentity
{
    private static readonly string PhotoFolder =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Windows\AccountPictures");

    // Le nom complet du compte (format 3 : nom d'affichage), sinon le nom d'utilisateur.
    public static string DisplayName()
    {
        var buffer = new System.Text.StringBuilder(512);
        var size = (uint)buffer.Capacity;
        var name = Native.GetUserNameEx(3, buffer, ref size) != 0 && buffer.Length > 0 ? buffer.ToString() : Environment.UserName;
        return Tidy(name);
    }

    // Un nom tout en majuscules, comme BYAKOMBE, s'affiche avec une majuscule initiale.
    internal static string Tidy(string name)
    {
        name = name.Trim();
        if (name.Length > 1 && name == name.ToUpperInvariant() && name != name.ToLowerInvariant())
            return CultureInfo.CurrentCulture.TextInfo.ToTitleCase(name.ToLowerInvariant());
        return name;
    }

    // Deux initiales pour un prénom et un nom, une seule sinon.
    public static string Initials(string name)
    {
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length >= 2)
            return $"{char.ToUpperInvariant(parts[0][0])}{char.ToUpperInvariant(parts[1][0])}";
        return parts.Length == 0 ? "•" : char.ToUpperInvariant(parts[0][0]).ToString();
    }

    // La photo la plus récente du compte : une image simple, ou celle cachée dans un fichier .accountpicture-ms.
    public static byte[]? ReadPhotoBytes(string? folder = null)
    {
        folder ??= PhotoFolder;
        try
        {
            if (!Directory.Exists(folder))
                return null;

            foreach (var file in new DirectoryInfo(folder).EnumerateFiles().OrderByDescending(f => f.LastWriteTimeUtc))
            {
                var ext = file.Extension.ToLowerInvariant();
                if (ext is ".png" or ".jpg" or ".jpeg" or ".bmp")
                {
                    var plain = File.ReadAllBytes(file.FullName);
                    if (plain.Length > 32)
                        return plain;
                }
                if (ext == ".accountpicture-ms" && LargestImage(File.ReadAllBytes(file.FullName)) is { } blob)
                    return blob;
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex);
        }
        return null;
    }

    public static ImageSource? Decode(byte[] bytes)
    {
        try
        {
            using var stream = new MemoryStream(bytes);
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.StreamSource = stream;
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch
        {
            return null;
        }
    }

    // Un fichier .accountpicture-ms contient plusieurs images JPEG ou PNG ; on garde la plus grande.
    internal static byte[]? LargestImage(byte[] data)
    {
        byte[]? best = null;
        for (var i = 0; i < data.Length - 8; i++)
        {
            if (data[i] == 0xFF && data[i + 1] == 0xD8 && data[i + 2] == 0xFF)
            {
                var end = Find(data, [0xFF, 0xD9], i + 3);
                if (end > i)
                    Consider(data, i, end + 2, ref best);
            }
            else if (data[i] == 0x89 && data[i + 1] == 0x50 && data[i + 2] == 0x4E && data[i + 3] == 0x47)
            {
                var end = Find(data, [0x49, 0x45, 0x4E, 0x44, 0xAE, 0x42, 0x60, 0x82], i + 8);
                if (end > i)
                    Consider(data, i, end + 8, ref best);
            }
        }
        return best;
    }

    private static void Consider(byte[] data, int start, int end, ref byte[]? best)
    {
        var length = end - start;
        if (length < 64)
            return;
        if (best == null || length > best.Length)
            best = data[start..end];
    }

    private static int Find(byte[] data, byte[] marker, int start)
    {
        for (var i = start; i <= data.Length - marker.Length; i++)
        {
            var match = true;
            for (var j = 0; j < marker.Length; j++)
            {
                if (data[i + j] != marker[j])
                {
                    match = false;
                    break;
                }
            }
            if (match)
                return i;
        }
        return -1;
    }
}
