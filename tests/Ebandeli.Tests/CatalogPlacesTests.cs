using Ebandeli.Models;
using Ebandeli.Services;

namespace Ebandeli.Tests;

public class CatalogPlacesTests
{
    [Fact]
    public void Les_pages_de_windows_sont_toujours_proposees()
    {
        var places = CatalogService.BuildPlaces();

        Assert.Equal("ms-settings:", places.Single(p => p.Key == "place:settings").TargetPath);
        Assert.Equal("shell:MyComputerFolder", places.Single(p => p.Key == "place:pc").TargetPath);
        Assert.Contains(places, p => p.Key == "place:net");
        Assert.Contains(places, p => p.Key == "place:cpl");
        Assert.Equal("Paramètres", places[^1].Name);
    }

    [Fact]
    public void Les_emplacements_sont_uniques_et_bien_formes()
    {
        var places = CatalogService.BuildPlaces();

        Assert.Equal(places.Count, places.Select(p => p.Key).Distinct().Count());
        Assert.All(places, p =>
        {
            Assert.Equal(EntryKind.Place, p.Kind);
            Assert.StartsWith("place:", p.Key);
            Assert.False(string.IsNullOrWhiteSpace(p.TargetPath));
        });
    }

    [Fact]
    public void Les_dossiers_proposes_existent()
    {
        var folders = CatalogService.BuildPlaces()
            .Where(p => !p.TargetPath!.StartsWith("shell:", StringComparison.Ordinal) && !p.TargetPath.StartsWith("ms-settings:", StringComparison.Ordinal))
            .ToList();

        Assert.Contains(folders, p => p.Key == "place:docs");
        Assert.Contains(folders, p => p.Key == "place:down");
        Assert.All(folders, p => Assert.True(Directory.Exists(p.TargetPath), p.TargetPath));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Un_dossier_inconnu_n_est_pas_propose(string? path)
    {
        var list = new List<AppEntry>();

        CatalogService.AddFolder(list, "Inconnu", "place:x", path);

        Assert.Empty(list);
    }

    [Fact]
    public void Un_dossier_absent_n_est_pas_propose()
    {
        var list = new List<AppEntry>();

        CatalogService.AddFolder(list, "Absent", "place:x", Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString()));

        Assert.Empty(list);
    }

    [Fact]
    public void Un_dossier_present_est_propose_avec_son_icone()
    {
        using var folder = new TemporaryFolder();
        var list = new List<AppEntry>();

        CatalogService.AddFolder(list, "Essai", "place:x", folder.FullPath);

        var place = Assert.Single(list);
        Assert.Equal(folder.FullPath, place.TargetPath);
        Assert.Equal(folder.FullPath, place.IconPath);
    }

    [Fact]
    public void Le_catalogue_offre_les_emplacements() =>
        Assert.Contains(new CatalogService([]).Places, p => p.Key == "place:settings");
}
