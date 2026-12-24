using System.Windows.Media.Imaging;
using Ebandeli.Views;

namespace Ebandeli.Tests;

// Le menu est construit sans être affiché : rien n'apparaît à l'écran pendant les tests.
public class LauncherWindowTests
{
    [Fact]
    public void Le_menu_reste_cache_jusqu_a_son_ouverture() => Sta.Run(() =>
    {
        using var host = new TestHost();
        var launcher = new LauncherWindow(host);

        Assert.False(launcher.IsVisible);
        Assert.Equal(0, launcher.Opacity);
        Assert.False(launcher.ShowInTaskbar);
        Assert.False(launcher.AllowClose);
    });

    [Fact]
    public void Les_emplacements_sont_listes_avec_un_separateur() => Sta.Run(() =>
    {
        using var host = new TestHost();
        var launcher = new LauncherWindow(host);

        var places = launcher.Places;
        Assert.Equal(host.Catalog.Places.Count + 1, places.Count);
        var separator = places.Single(r => r.IsSeparator);
        Assert.Equal("place:pc", places[places.IndexOf(separator) + 1].App!.Key);
        Assert.All(places.Where(r => r.IsEntry), r => Assert.False(r.CanPin));
    });

    [Fact]
    public void Les_emplacements_recoivent_une_icone() => Sta.Run(() =>
    {
        using var host = new TestHost();
        var launcher = new LauncherWindow(host);

        Assert.All(launcher.Places.Where(r => r.IsEntry), r => Assert.NotNull(r.App!.Icon));
    });

    [Fact]
    public void L_utilisateur_est_presente_par_son_nom_et_ses_initiales() => Sta.Run(() =>
    {
        using var host = new TestHost();
        var launcher = new LauncherWindow(host);

        Assert.False(string.IsNullOrWhiteSpace(launcher.UserNameText.Text));
        Assert.IsAssignableFrom<BitmapSource>(launcher.AvatarBrush.ImageSource);
    });
}

public class LauncherHomeTests
{
    [Fact]
    public void La_colonne_de_gauche_montre_les_programmes_du_catalogue() => Sta.Run(() =>
    {
        using var host = new TestHost();
        host.Menu.AddFile("Bloc-notes.lnk");
        host.Menu.AddFile("Calculatrice.lnk");
        host.Catalog.ScanLinks();
        var launcher = new LauncherWindow(host);

        Assert.Equal(["Programmes", "Bloc-notes", "Calculatrice"], launcher.Programs.Select(r => r.Label));
    });

    [Fact]
    public void Le_menu_se_met_a_jour_quand_le_catalogue_change() => Sta.Run(() =>
    {
        using var host = new TestHost();
        var launcher = new LauncherWindow(host);
        Assert.Equal("Aucun programme pour l'instant", Assert.Single(launcher.Programs).Label);

        host.Menu.AddFile("Paint.lnk");
        host.Catalog.ScanLinks();
        launcher.RefreshView();

        Assert.Equal(["Programmes", "Paint"], launcher.Programs.Select(r => r.Label));
    });
}
