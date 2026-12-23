using Ebandeli.Models;
using Ebandeli.Services;

namespace Ebandeli.Tests;

public sealed class CatalogServiceTests : IDisposable
{
    // Un faux menu Démarrer : celui de tous les utilisateurs, puis celui de l'utilisateur.
    private readonly TemporaryFolder _common = new();
    private readonly TemporaryFolder _user = new();

    public void Dispose()
    {
        _common.Dispose();
        _user.Dispose();
    }

    [Fact]
    public void Les_raccourcis_forment_un_arbre_de_dossiers()
    {
        var word = _common.AddFile("Word.lnk");
        var calc = _common.AddFile("Outils", "Calculette.lnk");
        _common.AddFile("Outils", "Avancés", "Profondeur.lnk");

        var catalog = Scan();

        Assert.Equal(["Outils", "Word"], Names(catalog.Root));
        var tools = catalog.Root.Children[0];
        Assert.True(tools.IsFolder);
        Assert.Equal(["Avancés", "Calculette"], Names(tools));
        Assert.Same(tools, tools.Children[0].Parent);
        Assert.Same(tools, catalog.Find("lnk:" + calc)!.Parent);
        Assert.Null(catalog.Find("lnk:" + word)!.Parent);
        Assert.Equal(word, catalog.Find("lnk:" + word)!.LinkPath);
        Assert.Equal(3, catalog.Apps.Count());
    }

    [Fact]
    public void Les_deux_menus_partagent_leurs_dossiers()
    {
        _common.AddFile("Outils", "Alpha.lnk");
        _user.AddFile("Outils", "Bêta.lnk");

        var catalog = Scan();

        var tools = Assert.Single(catalog.Root.Children);
        Assert.Equal(["Alpha", "Bêta"], Names(tools));
        Assert.True(catalog.Contains("dir:Outils"));
    }

    [Fact]
    public void Le_raccourci_de_l_utilisateur_remplace_celui_de_tous()
    {
        var common = _common.AddFile("Outils", "Notes.lnk");
        var user = _user.AddFile("Outils", "notes.lnk");

        var catalog = Scan();

        var app = Assert.Single(catalog.Apps);
        Assert.Equal(user, app.LinkPath);
        Assert.False(catalog.Contains("lnk:" + common));
    }

    [Fact]
    public void Seuls_les_raccourcis_sont_retenus()
    {
        _common.AddFile("Lisez-moi.txt");
        _common.AddFile("desktop.ini");
        _common.AddFile("Site.url");
        _common.AddFile("Outil.LNK");

        var catalog = Scan();

        Assert.Equal(["Outil"], Names(catalog.Root));
    }

    [Theory]
    [InlineData("Startup")]
    [InlineData("Démarrage")]
    public void Le_dossier_de_demarrage_est_ignore(string folder)
    {
        _common.AddFile(folder, "Synchro.lnk");
        _common.AddFile("Outil.lnk");

        var catalog = Scan();

        Assert.Equal(["Outil"], Names(catalog.Root));
    }

    [Fact]
    public void Le_lanceur_ne_se_propose_pas_lui_meme()
    {
        _user.AddFile("Ebandeli.lnk");
        _user.AddFile("Outil.lnk");

        Assert.Equal(["Outil"], Names(Scan().Root));
    }

    [Fact]
    public void Les_dossiers_vides_sont_retires()
    {
        Directory.CreateDirectory(Path.Combine(_common.FullPath, "Vide"));
        _common.AddFile("Sans programme", "Sous-dossier", "aide.txt");
        _common.AddFile("Outil.lnk");

        var catalog = Scan();

        Assert.Equal(["Outil"], Names(catalog.Root));
        Assert.False(catalog.Contains("dir:Sans programme"));
    }

    [Fact]
    public void Dossiers_et_programmes_sont_tries_par_nom()
    {
        _common.AddFile("zèbre.lnk");
        _common.AddFile("Alpha.lnk");
        _common.AddFile("bureau", "x.lnk");
        _user.AddFile("Émeraude.lnk");

        Assert.Equal(["Alpha", "bureau", "Émeraude", "zèbre"], Names(Scan().Root));
    }

    [Fact]
    public void Un_menu_absent_donne_un_catalogue_vide()
    {
        var catalog = new CatalogService([Path.Combine(_common.FullPath, "absent")]);

        catalog.ScanLinks();

        Assert.Empty(catalog.Root.Children);
        Assert.Empty(catalog.Apps);
        Assert.Null(catalog.Find("lnk:absent"));
    }

    private CatalogService Scan()
    {
        var catalog = new CatalogService([_common.FullPath, _user.FullPath]);
        catalog.ScanLinks();
        return catalog;
    }

    private static string[] Names(AppEntry folder) => [.. folder.Children.Select(c => c.Name)];
}
