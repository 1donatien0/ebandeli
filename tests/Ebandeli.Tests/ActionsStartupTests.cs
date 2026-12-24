using Ebandeli.Services;

namespace Ebandeli.Tests;

public sealed class ActionsStartupTests : IDisposable
{
    private static readonly string Exe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
    private readonly TemporaryFolder _startup = new();

    public void Dispose() => _startup.Dispose();

    private string Link => Path.Combine(_startup.FullPath, "ebandeli.lnk");

    [Fact]
    public void L_activation_cree_un_raccourci_vers_le_programme()
    {
        Actions.SetStartup(true, _startup.FullPath, Exe);

        Assert.True(File.Exists(Link));
        Assert.Equal(Exe, Shortcuts.Target(Link), ignoreCase: true);
    }

    [Fact]
    public void La_desactivation_retire_le_raccourci()
    {
        Actions.SetStartup(true, _startup.FullPath, Exe);

        Actions.SetStartup(false, _startup.FullPath, Exe);

        Assert.False(File.Exists(Link));
    }

    [Fact]
    public void Desactiver_sans_raccourci_ne_fait_rien()
    {
        Actions.SetStartup(false, _startup.FullPath, null);

        Assert.Empty(Directory.EnumerateFileSystemEntries(_startup.FullPath));
    }

    [Fact]
    public void Reactiver_remplace_le_raccourci()
    {
        var other = Path.Combine(Environment.SystemDirectory, "notepad.exe");
        Actions.SetStartup(true, _startup.FullPath, other);

        Actions.SetStartup(true, _startup.FullPath, Exe);

        Assert.Equal(Exe, Shortcuts.Target(Link), ignoreCase: true);
        Assert.Single(Directory.EnumerateFiles(_startup.FullPath));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(@"C:\Program Files\dotnet\dotnet.exe")]
    public void Sans_vrai_programme_l_activation_est_refusee(string? exe)
    {
        Assert.Throws<InvalidOperationException>(() => Actions.SetStartup(true, _startup.FullPath, exe));
        Assert.False(File.Exists(Link));
    }

    [Fact]
    public void Le_dossier_demarrage_est_cree_au_besoin()
    {
        var folder = Path.Combine(_startup.FullPath, "Démarrage");

        Actions.SetStartup(true, folder, Exe);

        Assert.True(File.Exists(Path.Combine(folder, "ebandeli.lnk")));
    }
}
