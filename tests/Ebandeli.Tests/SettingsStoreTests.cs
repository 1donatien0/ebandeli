using Ebandeli.Services;

namespace Ebandeli.Tests;

public class SettingsStoreTests
{
    [Fact]
    public void Les_reglages_sont_relus_apres_enregistrement()
    {
        using var folder = new TemporaryFolder();
        var settings = new SettingsStore(folder.FullPath) { InterceptWindowsKey = false };
        settings.SaveBanda(120, 340);
        settings.TogglePin("lnk:word");

        var reloaded = new SettingsStore(folder.FullPath);

        Assert.False(reloaded.InterceptWindowsKey);
        Assert.Equal(120, reloaded.BandaLeft);
        Assert.Equal(340, reloaded.BandaTop);
        Assert.True(reloaded.IsPinned("LNK:WORD"));
    }

    [Fact]
    public void Le_premier_lancement_utilise_les_reglages_par_defaut()
    {
        using var folder = new TemporaryFolder();

        var settings = new SettingsStore(folder.FullPath);

        Assert.True(settings.InterceptWindowsKey);
        Assert.False(settings.LaunchAtStartup);
        Assert.Null(settings.BandaLeft);
        Assert.Null(settings.BandaTop);
        Assert.Empty(settings.Pins);
        Assert.Empty(settings.Recent);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void La_reponse_sur_la_touche_Windows_est_retenue(bool accepted)
    {
        using var folder = new TemporaryFolder();
        var settings = new SettingsStore(folder.FullPath);
        Assert.False(settings.WindowsKeyAsked);

        settings.AnswerWindowsKey(accepted);

        var reloaded = new SettingsStore(folder.FullPath);
        Assert.True(reloaded.WindowsKeyAsked);
        Assert.Equal(accepted, reloaded.InterceptWindowsKey);
    }

    [Fact]
    public void TogglePin_retire_un_programme_deja_epingle()
    {
        using var folder = new TemporaryFolder();
        var settings = new SettingsStore(folder.FullPath);

        settings.TogglePin("lnk:word");
        settings.TogglePin("lnk:word");

        Assert.Empty(settings.Pins);
    }

    [Fact]
    public void Remember_garde_les_huit_programmes_les_plus_recents_sans_doublon()
    {
        using var folder = new TemporaryFolder();
        var settings = new SettingsStore(folder.FullPath);

        for (var i = 0; i < 10; i++)
            settings.Remember($"lnk:{i}");
        settings.Remember("lnk:5");

        Assert.Equal(8, settings.Recent.Count);
        Assert.Equal("lnk:5", settings.Recent[0].Key);
        Assert.Single(settings.Recent, r => r.Key == "lnk:5");
    }

    [Fact]
    public void PurgeUnknown_retire_les_programmes_desinstalles()
    {
        using var folder = new TemporaryFolder();
        var settings = new SettingsStore(folder.FullPath);
        settings.TogglePin("lnk:word");
        settings.TogglePin("lnk:excel");

        settings.PurgeUnknown(key => key == "lnk:word");

        Assert.Equal(["lnk:word"], settings.Pins);
    }

    [Fact]
    public void Un_fichier_illisible_redonne_les_reglages_par_defaut()
    {
        using var folder = new TemporaryFolder();
        File.WriteAllText(Path.Combine(folder.FullPath, "settings.json"), "{ illisible");

        Assert.True(new SettingsStore(folder.FullPath).InterceptWindowsKey);
    }

    [Fact]
    public void Une_copie_du_fichier_illisible_est_conservee()
    {
        using var folder = new TemporaryFolder();
        var file = Path.Combine(folder.FullPath, "settings.json");
        File.WriteAllText(file, "{ illisible");

        new SettingsStore(folder.FullPath).TogglePin("lnk:word");

        Assert.Equal("{ illisible", File.ReadAllText(file + ".bak"));
        Assert.True(new SettingsStore(folder.FullPath).IsPinned("lnk:word"));
    }

    [Fact]
    public void Un_fichier_occupe_n_est_pas_ecrase()
    {
        using var folder = new TemporaryFolder();
        new SettingsStore(folder.FullPath).TogglePin("lnk:word");

        SettingsStore settings;
        using (Lock(folder))
            settings = new SettingsStore(folder.FullPath, pause: () => { });
        settings.TogglePin("lnk:excel");

        Assert.Equal(["lnk:word"], new SettingsStore(folder.FullPath).Pins);
    }

    [Fact]
    public void Un_fichier_occupe_un_instant_est_relu()
    {
        using var folder = new TemporaryFolder();
        new SettingsStore(folder.FullPath).TogglePin("lnk:word");
        var file = Lock(folder);

        var settings = new SettingsStore(folder.FullPath, pause: file.Dispose);

        Assert.True(settings.IsPinned("lnk:word"));
    }

    [Theory]
    [InlineData("""{ "pins": null, "recent": null }""")]
    [InlineData("""{ "pins": [null], "recent": [null, { "key": null }] }""")]
    public void Des_listes_incompletes_sont_acceptees(string json)
    {
        using var folder = new TemporaryFolder();
        File.WriteAllText(Path.Combine(folder.FullPath, "settings.json"), json);

        var settings = new SettingsStore(folder.FullPath);
        settings.PurgeUnknown(_ => true);
        settings.TogglePin("lnk:word");
        settings.Remember("lnk:word");

        Assert.Equal(["lnk:word"], settings.Pins);
        Assert.Equal("lnk:word", Assert.Single(settings.Recent).Key);
    }

    private static FileStream Lock(TemporaryFolder folder) =>
        new(Path.Combine(folder.FullPath, "settings.json"), FileMode.Open, FileAccess.ReadWrite, FileShare.None);
}
