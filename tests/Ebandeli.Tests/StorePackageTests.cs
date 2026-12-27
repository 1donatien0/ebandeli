using System.Xml.Linq;
using Ebandeli.Services;

namespace Ebandeli.Tests;

// Le paquet du Microsoft Store doit rester d'accord avec le programme qu'il contient.
public class StorePackageTests
{
    private static readonly string Folder = Path.Combine(RepositoryRoot(), "installer", "store");
    private static readonly XDocument Manifest = XDocument.Load(Path.Combine(Folder, "AppxManifest.xml"));

    [Fact]
    public void Le_paquet_lance_l_executable_d_Ebandeli()
    {
        var name = typeof(App).Assembly.GetName().Name + ".exe";

        Assert.All(Manifest.Descendants().Attributes("Executable"), a => Assert.Equal(name, a.Value));
    }

    [Fact]
    public void Le_lancement_avec_Windows_est_declare_et_desactive()
    {
        var task = Element("StartupTask");

        Assert.Equal(StoreStartup.TaskId, task.Attribute("TaskId")!.Value);
        Assert.Equal("false", task.Attribute("Enabled")!.Value);
    }

    // build.ps1 cherche ce texte exact pour y mettre la version du programme.
    [Fact]
    public void La_version_est_remplacee_a_la_construction() =>
        Assert.Contains("Version=\"0.0.0.0\"", File.ReadAllText(Path.Combine(Folder, "AppxManifest.xml")));

    [Fact]
    public void Chaque_image_citee_existe_en_deux_tailles()
    {
        var images = Manifest.Descendants().Attributes().Select(a => a.Value)
            .Append(Element("Logo").Value)
            .Where(v => v.EndsWith(".png", StringComparison.Ordinal))
            .Select(v => Path.GetFileNameWithoutExtension(v.Replace('\\', '/')))
            .ToList();

        Assert.Equal(4, images.Count);
        Assert.All(images, name => Assert.All([100, 200], scale =>
            Assert.True(File.Exists(Path.Combine(Folder, "images", $"{name}.scale-{scale}.png")), name)));
    }

    private static XElement Element(string name) => Manifest.Descendants().Single(e => e.Name.LocalName == name);

    // Les tests tournent dans tests\...\bin : le dépôt est le premier dossier parent qui contient la solution.
    private static string RepositoryRoot()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder != null && !File.Exists(Path.Combine(folder.FullName, "Ebandeli.sln")))
            folder = folder.Parent;
        return folder?.FullName ?? throw new DirectoryNotFoundException("Le dépôt est introuvable.");
    }
}
