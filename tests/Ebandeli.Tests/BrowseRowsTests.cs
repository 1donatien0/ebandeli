using Ebandeli.Models;
using Ebandeli.Services;
using Ebandeli.Views;

namespace Ebandeli.Tests;

public sealed class BrowseRowsTests : IDisposable
{
    private readonly TemporaryFolder _menu = new();
    private readonly TemporaryFolder _settings = new();

    public void Dispose()
    {
        _menu.Dispose();
        _settings.Dispose();
    }

    [Fact]
    public void La_racine_montre_dossiers_et_programmes_sans_titre()
    {
        _menu.AddFile("Word.lnk");
        _menu.AddFile("Outils", "Calculette.lnk");

        var rows = BrowseRows.Build(null, Catalog(), Settings());

        Assert.Equal(["Outils", "Word"], rows.Select(r => r.Label));
        Assert.False(rows[0].CanPin);
        Assert.True(rows[1].CanPin);
    }

    [Fact]
    public void Un_dossier_porte_son_nom_en_titre()
    {
        _menu.AddFile("Outils", "Calculette.lnk");
        var catalog = Catalog();

        var rows = BrowseRows.Build(catalog.Find("dir:Outils"), catalog, Settings());

        Assert.Equal(["Outils", "Calculette"], rows.Select(r => r.Label));
        Assert.True(rows[0].IsHeader);
    }

    [Fact]
    public void Un_programme_epingle_est_signale()
    {
        _menu.AddFile("Word.lnk");
        var catalog = Catalog();
        var settings = Settings();
        settings.TogglePin(catalog.Apps.Single().Key);

        var row = Assert.Single(BrowseRows.Build(null, catalog, settings));

        Assert.True(row.IsPinned);
    }

    [Fact]
    public void Un_catalogue_vide_le_dit()
    {
        var row = Assert.Single(BrowseRows.Build(null, Catalog(), Settings()));

        Assert.Equal("Dossier vide", row.Label);
    }

    private SettingsStore Settings() => new(_settings.FullPath);

    private CatalogService Catalog()
    {
        var catalog = new CatalogService([_menu.FullPath]);
        catalog.ScanLinks();
        return catalog;
    }
}
