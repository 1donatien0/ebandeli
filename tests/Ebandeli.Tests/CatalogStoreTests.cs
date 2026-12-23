using System.Text.Json;
using Ebandeli.Helpers;
using Ebandeli.Models;
using Ebandeli.Services;

namespace Ebandeli.Tests;

public sealed class CatalogStoreTests : IDisposable
{
    private readonly TemporaryFolder _menu = new();

    public void Dispose() => _menu.Dispose();

    [Fact]
    public void Une_liste_d_applications_est_lue()
    {
        var found = CatalogService.ParseStartApps("""[{"Name":"Calculatrice","AppID":"Microsoft.WindowsCalculator!App"},{"Name":"Photos","AppID":"Microsoft.Windows.Photos!App"}]""");

        Assert.Equal([("Calculatrice", "Microsoft.WindowsCalculator!App"), ("Photos", "Microsoft.Windows.Photos!App")], found);
    }

    [Fact]
    public void Une_seule_application_arrive_sans_tableau()
    {
        var found = CatalogService.ParseStartApps("""{"Name":"Photos","AppId":"Photos!App"}""");

        Assert.Equal([("Photos", "Photos!App")], found);
    }

    [Fact]
    public void Le_texte_avant_la_reponse_est_ignore()
    {
        var found = CatalogService.ParseStartApps("\uFEFFAvertissement\r\n[{\"Name\":\"Photos\",\"AppID\":\"Photos!App\"}]");

        Assert.Single(found);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Aucune application")]
    public void Une_reponse_vide_ne_donne_rien(string output) =>
        Assert.Empty(CatalogService.ParseStartApps(output));

    [Fact]
    public void Les_entrees_incompletes_sont_ignorees()
    {
        var found = CatalogService.ParseStartApps("""[{"Name":"Sans id"},{"AppID":"SansNom!App"},{"Name":"","AppID":"Vide!App"},{"Name":3,"AppID":"Nombre!App"},"texte",{"Name":"Photos","AppID":"Photos!App"}]""");

        Assert.Equal([("Photos", "Photos!App")], found);
    }

    [Fact]
    public void Une_reponse_abimee_est_signalee() =>
        Assert.ThrowsAny<JsonException>(() => CatalogService.ParseStartApps("[{\"Name\":"));

    [Fact]
    public void Les_applications_vont_dans_un_dossier_trie()
    {
        var catalog = Scan();
        var added = new List<AppEntry>();

        catalog.AddStoreApps([("Photos", "Photos!App"), ("Calculatrice", "Calc!App")], added.Add);

        var folder = catalog.Find("dir:Applications")!;
        Assert.Equal(["Calculatrice", "Photos"], folder.Children.Select(c => c.Name));
        var calc = catalog.Find("app:Calc!App")!;
        Assert.Equal("Calc!App", calc.AppUserModelId);
        Assert.Same(folder, calc.Parent);
        Assert.Equal(2, added.Count);
    }

    [Fact]
    public void Une_application_deja_presente_n_est_pas_ajoutee()
    {
        _menu.AddFile("Calculatrice.lnk");
        var catalog = Scan();

        catalog.AddStoreApps([("calculatrice", "Calc!App"), ("Écran", "A!App"), ("ecran", "B!App")], _ => { });

        Assert.Equal(2, catalog.Apps.Count());
        Assert.Equal("Calculatrice.lnk", Path.GetFileName(Assert.Single(catalog.Apps, a => a.Name == "Calculatrice").LinkPath));
        Assert.Single(catalog.Apps, a => TextFold.Fold(a.Name) == "ecran");
    }

    [Theory]
    [InlineData("ms-resource:AppName", "Outil!App")]
    [InlineData("@{Microsoft.Outil}", "Outil!App")]
    [InlineData("{6D809377-6AF0-444B-8957-A3773F02200E}", "Outil!App")]
    [InlineData("Paramètres", "windows.immersivecontrolpanel_cw5n1h2txyewy!microsoft.windows.immersivecontrolpanel")]
    public void Les_entrees_techniques_sont_ignorees(string name, string id)
    {
        var catalog = Scan();

        catalog.AddStoreApps([(name, id)], _ => { });

        Assert.Empty(catalog.Apps);
        Assert.Null(catalog.Find("dir:Applications"));
    }

    [Fact]
    public async Task Windows_donne_ses_applications() =>
        Assert.NotEmpty(await CatalogService.QueryStoreAsync());

    private CatalogService Scan()
    {
        var catalog = new CatalogService([_menu.FullPath]);
        catalog.ScanLinks();
        return catalog;
    }
}
