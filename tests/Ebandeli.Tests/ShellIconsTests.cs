using System.Windows.Media;
using System.Windows.Media.Imaging;
using Ebandeli.Services;

namespace Ebandeli.Tests;

public class ShellIconsTests
{
    internal static readonly string Explorer = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
    private static readonly string Shell32 = Path.Combine(Environment.SystemDirectory, "shell32.dll");

    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    [InlineData(@"\\serveur\partage\outil.exe", false)]
    [InlineData(@"C:\Outils\outil.exe", true)]
    public void Les_chemins_reseau_et_vides_ne_sont_pas_lus(string? path, bool expected) =>
        Assert.Equal(expected, ShellIcons.CanLoad(path));

    [Theory]
    [InlineData(@"C:\Windows\System32\shell32.dll,3", @"C:\Windows\System32\shell32.dll", 3)]
    [InlineData(@"""C:\Program Files\Outil\outil.exe"",-101", @"C:\Program Files\Outil\outil.exe", -101)]
    [InlineData(@" C:\a,b\icone.ico , 0", @"C:\a,b\icone.ico", 0)]
    public void Un_emplacement_d_icone_est_lu(string location, string file, int index) =>
        Assert.Equal<(string, int)?>((file, index), ShellIcons.ParseIconLocation(location));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(",0")]
    [InlineData(@"C:\Outils\outil.exe")]
    [InlineData(@"C:\Outils\outil.exe,abc")]
    [InlineData(@""""",2")]
    public void Un_emplacement_d_icone_incomplet_est_ignore(string? location) =>
        Assert.Null(ShellIcons.ParseIconLocation(location));

    [Fact]
    public void L_icone_d_un_programme_est_chargee() => Sta.Run(() =>
    {
        var icon = Assert.IsAssignableFrom<BitmapSource>(ShellIcons.Load(Explorer));

        Assert.True(icon.IsFrozen);
        Assert.True(icon.PixelWidth >= 32);
    });

    [Fact]
    public void Un_fichier_absent_n_a_pas_d_icone() => Sta.Run(() =>
        Assert.Null(ShellIcons.Load(Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".exe"))));

    [Fact]
    public void Un_raccourci_prend_son_emplacement_d_icone() => Sta.Run(() =>
    {
        using var folder = new TemporaryFolder();
        var withLocation = Shortcut(folder, "avec.lnk", $"{Shell32},3");
        var withoutLocation = Shortcut(folder, "sans.lnk", null);

        var fromLocation = Assert.IsAssignableFrom<BitmapSource>(ShellIcons.Load(withLocation));
        var fromTarget = Assert.IsAssignableFrom<BitmapSource>(ShellIcons.Load(withoutLocation));

        Assert.NotEqual(Pixels(fromLocation), Pixels(fromTarget));
    });

    private static string Shortcut(TemporaryFolder folder, string name, string? iconLocation)
    {
        var path = Path.Combine(folder.FullPath, name);
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")!)!;
        dynamic shortcut = shell.CreateShortcut(path);
        shortcut.TargetPath = Explorer;
        if (iconLocation != null)
            shortcut.IconLocation = iconLocation;
        shortcut.Save();
        return path;
    }

    private static byte[] Pixels(BitmapSource image)
    {
        var stride = image.PixelWidth * 4;
        var pixels = new byte[stride * image.PixelHeight];
        new FormatConvertedBitmap(image, PixelFormats.Pbgra32, null, 0).CopyPixels(pixels, stride, 0);
        return pixels;
    }
}
