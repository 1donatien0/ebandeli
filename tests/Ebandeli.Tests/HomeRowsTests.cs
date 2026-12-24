using Ebandeli.Models;
using Ebandeli.Services;
using Ebandeli.Views;

namespace Ebandeli.Tests;

public sealed class HomeRowsTests : IDisposable
{
    private readonly TemporaryFolder _menu = new();
    private readonly TemporaryFolder _settings = new();

    public void Dispose()
    {
        _menu.Dispose();
        _settings.Dispose();
    }

    [Fact]
    public void Sans_programme_un_message_le_dit()
    {
        var rows = Build(out _, out _);

        var row = Assert.Single(rows);
        Assert.True(row.IsHeader);
        Assert.Equal("Aucun programme pour l'instant", row.Label);
    }

    [Fact]
    public void Au_premier_lancement_huit_programmes_sont_proposes()
    {
        Add("A", "B", "C", "D", "E", "F", "G", "H", "I", "J");

        var rows = Build(out _, out _);

        Assert.Equal("Programmes", rows[0].Label);
        Assert.Equal(["A", "B", "C", "D", "E", "F", "G", "H"], Labels(rows.Skip(1)));
    }

    [Fact]
    public void Les_epingles_viennent_d_abord_puis_d_autres_suggestions()
    {
        Add("Alpha", "Bêta", "Gamma", "Delta");
        var settings = Settings();
        var catalog = Catalog();
        settings.TogglePin(Key(catalog, "Gamma"));

        var rows = HomeRows.Build(settings, catalog);

        Assert.Equal(["Épinglés", "Gamma", "Autres", "Alpha", "Bêta", "Delta"], rows.Select(r => r.Label));
        Assert.True(rows[1].IsPinned);
        Assert.True(rows[1].CanPin);
        Assert.False(rows[3].IsPinned);
    }

    [Fact]
    public void Les_recents_suivent_l_ordre_d_utilisation_sans_les_epingles()
    {
        Add("Alpha", "Bêta", "Gamma");
        var settings = Settings();
        var catalog = Catalog();
        settings.Remember(Key(catalog, "Alpha"));
        settings.Remember(Key(catalog, "Gamma"));
        settings.Remember(Key(catalog, "Bêta"));
        settings.TogglePin(Key(catalog, "Bêta"));

        var rows = HomeRows.Build(settings, catalog);

        Assert.Equal(["Épinglés", "Bêta", "Récent", "Gamma", "Alpha"], rows.Select(r => r.Label));
    }

    [Fact]
    public void Au_plus_six_recents_sont_montres()
    {
        Add("A", "B", "C", "D", "E", "F", "G", "H");
        var settings = Settings();
        var catalog = Catalog();
        foreach (var name in new[] { "A", "B", "C", "D", "E", "F", "G", "H" })
            settings.Remember(Key(catalog, name));

        var rows = HomeRows.Build(settings, catalog);

        Assert.Equal(HomeRows.MaxRecent, rows.SkipWhile(r => r.Label != "Récent").Skip(1).TakeWhile(r => r.IsEntry).Count());
        Assert.Equal(["H", "G", "F", "E", "D", "C"], Labels(rows.Skip(1).Take(6)));
    }

    [Fact]
    public void Huit_epingles_et_recents_suffisent_sans_suggestions()
    {
        Add("A", "B", "C", "D", "E", "F", "G", "H", "I");
        var settings = Settings();
        var catalog = Catalog();
        foreach (var name in new[] { "A", "B", "C", "D" })
            settings.TogglePin(Key(catalog, name));
        foreach (var name in new[] { "E", "F", "G", "H" })
            settings.Remember(Key(catalog, name));

        var rows = HomeRows.Build(settings, catalog);

        Assert.DoesNotContain(rows, r => r.Label is "Autres" or "Programmes");
        Assert.Equal(8, rows.Count(r => r.IsEntry));
    }

    [Fact]
    public void Un_programme_disparu_n_est_plus_montre()
    {
        Add("Alpha");
        var settings = Settings();
        settings.TogglePin("lnk:C:\\disparu.lnk");
        settings.Remember("lnk:C:\\ancien.lnk");

        var rows = HomeRows.Build(settings, Catalog());

        Assert.Equal(["Programmes", "Alpha"], rows.Select(r => r.Label));
    }

    private void Add(params string[] names)
    {
        foreach (var name in names)
            _menu.AddFile(name + ".lnk");
    }

    private SettingsStore Settings() => new(_settings.FullPath);

    private CatalogService Catalog()
    {
        var catalog = new CatalogService([_menu.FullPath]);
        catalog.ScanLinks();
        return catalog;
    }

    private List<Row> Build(out SettingsStore settings, out CatalogService catalog)
    {
        settings = Settings();
        catalog = Catalog();
        return HomeRows.Build(settings, catalog);
    }

    private static string Key(CatalogService catalog, string name) => catalog.Apps.Single(a => a.Name == name).Key;

    private static string[] Labels(IEnumerable<Row> rows) => [.. rows.Select(r => r.Label)];
}
