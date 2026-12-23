using Ebandeli.Models;
using Ebandeli.Services;

namespace Ebandeli.Tests;

public sealed class CatalogSearchTests : IDisposable
{
    private readonly TemporaryFolder _menu = new();

    public void Dispose() => _menu.Dispose();

    [Theory]
    [InlineData("word", "word", 0)]
    [InlineData("wordpad", "word", 1)]
    [InlineData("microsoft word", "word", 2)]
    [InlineData("passwords", "word", 3)]
    [InlineData("excel", "word", 10)]
    [InlineData("", "word", 10)]
    public void Le_rang_suit_la_place_du_texte_dans_le_nom(string name, string query, int expected) =>
        Assert.Equal(expected, CatalogService.Rank(name, query));

    [Fact]
    public void Les_meilleurs_resultats_viennent_d_abord()
    {
        _menu.AddFile("Passwords.lnk");
        _menu.AddFile("Microsoft", "Microsoft Word.lnk");
        _menu.AddFile("WordPad.lnk");
        _menu.AddFile("Word.lnk");
        _menu.AddFile("Excel.lnk");

        Assert.Equal(["Word", "WordPad", "Microsoft Word", "Passwords"], Names(Scan().SearchApps("word", 10)));
    }

    [Fact]
    public void La_recherche_ignore_accents_et_casse()
    {
        _menu.AddFile("Éditeur d'images.lnk");
        _menu.AddFile("Bloc-notes.lnk");

        var catalog = Scan();

        Assert.Equal(["Éditeur d'images"], Names(catalog.SearchApps("  EDIT", 10)));
        Assert.Equal(["Éditeur d'images"], Names(catalog.SearchApps("images", 10)));
    }

    [Fact]
    public void Le_nom_du_fichier_raccourci_compte_aussi()
    {
        // Le raccourci « vlc.lnk » se cherche par son nom de fichier.
        _menu.AddFile("VideoLAN", "vlc.lnk");

        var app = Assert.Single(Scan().SearchApps("vlc", 10));
        Assert.Equal("vlc", app.Name);
    }

    [Fact]
    public void Un_meme_nom_n_apparait_qu_une_fois()
    {
        _menu.AddFile("Outils", "Notes.lnk");
        _menu.AddFile("Autres", "Notes.lnk");

        Assert.Single(Scan().SearchApps("notes", 10));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Une_recherche_vide_ne_donne_rien(string query)
    {
        _menu.AddFile("Word.lnk");

        Assert.Empty(Scan().SearchApps(query, 10));
    }

    [Fact]
    public void Le_nombre_de_resultats_est_limite()
    {
        foreach (var name in new[] { "Note 1", "Note 2", "Note 3", "Note 4" })
            _menu.AddFile(name + ".lnk");

        Assert.Equal(["Note 1", "Note 2"], Names(Scan().SearchApps("note", 2)));
    }

    [Theory]
    [InlineData("Uninstall Outil", true)]
    [InlineData("Désinstaller Outil", true)]
    [InlineData("README", true)]
    [InlineData("Lisez-moi", true)]
    [InlineData("LisezMoi", true)]
    [InlineData("Outil", false)]
    public void Les_entrees_parasites_sont_reconnues(string name, bool expected) =>
        Assert.Equal(expected, CatalogService.IsNoise(name));

    [Fact]
    public void Les_suggestions_prennent_la_racine_puis_les_dossiers()
    {
        _menu.AddFile("Zoom.lnk");
        _menu.AddFile("Accessoires", "Bloc-notes.lnk");
        _menu.AddFile("Accessoires", "Désinstaller.lnk");
        _menu.AddFile("Accessoires", "Profond", "Caché.lnk");
        _menu.AddFile("Agenda.lnk");

        var catalog = Scan();

        Assert.Equal(["Agenda", "Zoom", "Bloc-notes"], Names(catalog.Suggestions(3)));
        Assert.Equal(["Agenda", "Zoom", "Bloc-notes", "Caché"], Names(catalog.Suggestions(10)));
    }

    [Fact]
    public void Les_suggestions_evitent_les_doublons_de_nom()
    {
        _menu.AddFile("Notes.lnk");
        _menu.AddFile("Outils", "notes.lnk");

        Assert.Equal(["Notes"], Names(Scan().Suggestions(5)));
    }

    private CatalogService Scan()
    {
        var catalog = new CatalogService([_menu.FullPath]);
        catalog.ScanLinks();
        return catalog;
    }

    private static string[] Names(IEnumerable<AppEntry> apps) => [.. apps.Select(a => a.Name)];
}
