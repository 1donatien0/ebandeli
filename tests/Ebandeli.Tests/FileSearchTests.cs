using Ebandeli.Services;

namespace Ebandeli.Tests;

public sealed class FileSearchTests : IDisposable
{
    private readonly TemporaryFolder _root = new();

    public void Dispose() => _root.Dispose();

    [Theory]
    [InlineData("")]
    [InlineData("r")]
    [InlineData("  é ")]
    public void Une_recherche_trop_courte_ne_cherche_rien(string query)
    {
        _root.AddFile("rapport.docx");

        Assert.Empty(Find(query));
    }

    [Fact]
    public void Un_fichier_est_trouve_sans_tenir_compte_des_accents()
    {
        var file = _root.AddFile("Factures", "Récapitulatif été.xlsx");

        var hit = Assert.Single(Find("recapitulatif ete"));

        Assert.Equal("Récapitulatif été.xlsx", hit.Name);
        Assert.Equal(file, hit.TargetPath);
        Assert.Equal(Path.GetDirectoryName(file), hit.Subtitle);
        Assert.Equal(EntryKindFile, hit.Kind);
    }

    [Fact]
    public void Un_dossier_est_signale_comme_dossier()
    {
        Directory.CreateDirectory(Path.Combine(_root.FullPath, "Projets"));

        Assert.Equal("Dossier", Assert.Single(Find("projets")).Subtitle);
    }

    [Fact]
    public void La_recherche_descend_de_trois_niveaux_au_plus()
    {
        _root.AddFile("a", "b", "c", "trouve-moi.txt");
        _root.AddFile("a", "b", "c", "d", "trop-loin-trouve-moi.txt");

        Assert.Equal(["trouve-moi.txt"], Find("trouve-moi").Select(h => h.Name));
    }

    [Theory]
    [InlineData("node_modules")]
    [InlineData("bin")]
    [InlineData("obj")]
    [InlineData(".git")]
    [InlineData("AppData")]
    public void Les_dossiers_techniques_ne_sont_pas_parcourus(string folder)
    {
        _root.AddFile(folder, "notes-cachees.txt");

        Assert.True(FileSearch.SkipDirectory(folder));
        Assert.Empty(Find("notes-cachees"));
    }

    [Fact]
    public void Les_fichiers_caches_sont_ignores()
    {
        var hidden = _root.AddFile("secret-notes.txt");
        File.SetAttributes(hidden, FileAttributes.Hidden);
        _root.AddFile("notes.txt");

        Assert.Equal(["notes.txt"], Find("notes").Select(h => h.Name));
    }

    [Fact]
    public void Huit_resultats_au_plus()
    {
        for (var i = 1; i <= 12; i++)
            _root.AddFile($"photo-{i:00}.jpg");

        Assert.Equal(FileSearch.MaxResults, Find("photo").Count);
    }

    [Fact]
    public void Les_dossiers_absents_ou_en_double_sont_sans_effet()
    {
        _root.AddFile("budget.xlsx");
        var missing = Path.Combine(_root.FullPath, "absent");

        var hits = FileSearch.Find("budget", [missing, _root.FullPath, _root.FullPath.ToUpperInvariant(), ""], CancellationToken.None);

        Assert.Single(hits);
    }

    [Fact]
    public void Une_recherche_annulee_s_arrete()
    {
        _root.AddFile("budget.xlsx");
        using var cancel = new CancellationTokenSource();
        cancel.Cancel();

        Assert.Throws<OperationCanceledException>(() => FileSearch.Find("budget", [_root.FullPath], cancel.Token));
    }

    private const Ebandeli.Models.EntryKind EntryKindFile = Ebandeli.Models.EntryKind.File;

    private List<Ebandeli.Models.AppEntry> Find(string query) => FileSearch.Find(query, [_root.FullPath], CancellationToken.None);
}
