using System.Text.RegularExpressions;
namespace Ebandeli.Tests;

// Le script d'installation doit rester d'accord avec le programme qu'il installe.
public class InstallerScriptTests
{
    private static readonly string Script = File.ReadAllText(Path.Combine(RepositoryRoot(), "installer", "ebandeli.iss"));

    [Fact]
    public void Le_nom_du_programme_installe_est_celui_de_l_executable()
    {
        var name = typeof(App).Assembly.GetName().Name;

        Assert.Equal(name + ".exe", Define("MyAppExeName"));
    }

    [Fact]
    public void La_version_installee_est_celle_du_programme()
    {
        var version = typeof(App).Assembly.GetName().Version!;

        Assert.Equal($"{version.Major}.{version.Minor}.{version.Build}", Define("MyAppVersion"));
    }

    // Un verrou AppMutex arrêterait la désinstallation tant qu'Ebandeli est ouvert : il est fermé à la place.
    [Fact]
    public void L_installateur_ferme_un_Ebandeli_ouvert()
    {
        Assert.DoesNotContain("AppMutex=", Script);
        Assert.Contains("taskkill.exe", Script);
        Assert.Contains("/IM {#MyAppExeName}", Script);
        Assert.Contains("function PrepareToInstall(", Script);
        Assert.Contains("function InitializeUninstall(", Script);
    }

    [Fact]
    public void L_installation_ne_demande_pas_de_droits_d_administrateur()
    {
        Assert.Equal("lowest", Setting("PrivilegesRequired"));
        Assert.StartsWith("{localappdata}", Setting("DefaultDirName"));
    }

    [Fact]
    public void La_desinstallation_retire_le_raccourci_de_demarrage()
    {
        Assert.Contains(@"Name: ""{userstartup}\ebandeli.lnk""", Script);
    }

    [Fact]
    public void Les_fichiers_cites_par_le_script_existent()
    {
        var installer = Path.Combine(RepositoryRoot(), "installer");

        Assert.True(File.Exists(Path.GetFullPath(Path.Combine(installer, Setting("SetupIconFile")))));
        Assert.True(File.Exists(Path.GetFullPath(Path.Combine(installer, Setting("LicenseFile")))));
    }

    private static string Define(string name) =>
        Regex.Match(Script, $@"^#define {name} ""([^""]*)""", RegexOptions.Multiline) is { Success: true } m
            ? m.Groups[1].Value
            : throw new InvalidOperationException(name + " est absent du script.");

    private static string Setting(string name) =>
        Regex.Match(Script, $@"^{name}=(.*?)\r?$", RegexOptions.Multiline) is { Success: true } m
            ? m.Groups[1].Value.Replace('\\', Path.DirectorySeparatorChar)
            : throw new InvalidOperationException(name + " est absent du script.");

    // Les tests tournent dans tests\...\bin : le dépôt est le premier dossier parent qui contient la solution.
    private static string RepositoryRoot()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder != null && !File.Exists(Path.Combine(folder.FullName, "Ebandeli.sln")))
            folder = folder.Parent;
        return folder?.FullName ?? throw new DirectoryNotFoundException("Le dépôt est introuvable.");
    }
}
