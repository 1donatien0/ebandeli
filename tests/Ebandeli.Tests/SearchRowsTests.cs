using Ebandeli.Models;
using Ebandeli.Services;
using Ebandeli.Views;

namespace Ebandeli.Tests;

public sealed class SearchRowsTests : IDisposable
{
    private readonly TemporaryFolder _menu = new();
    private readonly TemporaryFolder _settings = new();

    public void Dispose()
    {
        _menu.Dispose();
        _settings.Dispose();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Une_recherche_vide_ne_donne_aucune_ligne(string query) =>
        Assert.Empty(Build(query, [], true));

    [Fact]
    public void Les_programmes_trouves_portent_le_nom_de_leur_dossier()
    {
        _menu.AddFile("Accessoires", "Calculatrice.lnk");

        var rows = Build("calc", [], false);

        Assert.Equal(["Programmes", "Calculatrice"], rows.Select(r => r.Label));
        Assert.Equal("Accessoires", rows[1].Subtitle);
        Assert.True(rows[1].CanPin);
    }

    [Fact]
    public void Les_emplacements_viennent_avant_les_programmes()
    {
        _menu.AddFile("Paramètres avancés.lnk");

        var rows = Build("paramet", [], false);

        Assert.Equal(["Dossiers", "Paramètres", "Programmes", "Paramètres avancés"], rows.Select(r => r.Label));
        Assert.False(rows[1].CanPin);
    }

    [Fact]
    public void Les_fichiers_viennent_en_dernier()
    {
        _menu.AddFile("Budget.lnk");
        var file = new AppEntry { Key = "file:C:\\budget.xlsx", Name = "budget.xlsx", Kind = EntryKind.File, TargetPath = "C:\\budget.xlsx" };

        var rows = Build("budget", [file], true);

        Assert.Equal(["Programmes", "Budget", "Fichiers", "budget.xlsx"], rows.Select(r => r.Label));
    }

    [Fact]
    public void Pendant_la_recherche_des_fichiers_un_message_patiente() =>
        Assert.Equal("Recherche…", Assert.Single(Build("zzqx", [], false)).Label);

    [Fact]
    public void Sans_resultat_le_texte_tape_peut_etre_execute()
    {
        var row = Assert.Single(Build("  notepad  ", [], true));

        Assert.Equal("Exécuter « notepad »", row.Label);
        Assert.Equal(EntryKind.Command, row.App!.Kind);
        Assert.Equal("notepad", row.App.TargetPath);
    }

    [Fact]
    public void Des_fichiers_seuls_laissent_aussi_executer_le_texte()
    {
        var file = new AppEntry { Key = "file:C:\\cmd-notes.txt", Name = "cmd-notes.txt", Kind = EntryKind.File, TargetPath = "C:\\cmd-notes.txt" };

        var rows = Build("cmd", [file], true);

        Assert.Equal(["Fichiers", "cmd-notes.txt", "Exécuter « cmd »"], rows.Select(r => r.Label));
    }

    [Fact]
    public void Un_programme_trouve_n_ouvre_pas_l_execution()
    {
        _menu.AddFile("Notepad++.lnk");

        Assert.DoesNotContain(Build("notepad", [], true), r => r.App?.Kind == EntryKind.Command);
    }

    [Fact]
    public void Un_programme_epingle_est_signale()
    {
        _menu.AddFile("Word.lnk");
        var settings = new SettingsStore(_settings.FullPath);
        var catalog = Catalog();
        settings.TogglePin(catalog.Apps.Single().Key);

        var rows = SearchRows.Build("word", catalog, settings, [], true);

        Assert.True(rows[1].IsPinned);
    }

    private List<Row> Build(string query, IReadOnlyList<AppEntry> files, bool filesReady) =>
        SearchRows.Build(query, Catalog(), new SettingsStore(_settings.FullPath), files, filesReady);

    private CatalogService Catalog()
    {
        var catalog = new CatalogService([_menu.FullPath]);
        catalog.ScanLinks();
        return catalog;
    }
}
