using System.Windows.Media.Imaging;
using Ebandeli.Services;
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

public class LauncherBrowseTests
{
    [Fact]
    public void Tous_les_programmes_puis_un_dossier_puis_retour() => Sta.Run(() =>
    {
        using var host = new TestHost();
        host.Menu.AddFile("Word.lnk");
        host.Menu.AddFile("Outils", "Calculette.lnk");
        host.Catalog.ScanLinks();
        var launcher = new LauncherWindow(host);

        launcher.ShowAllPrograms();
        Assert.True(launcher.IsBrowsing);
        Assert.Equal("Retour", launcher.AllLabel.Text);
        Assert.Equal(["Outils", "Word"], launcher.Programs.Select(r => r.Label));

        launcher.Open(launcher.Programs[0]);
        Assert.Equal("Outils", launcher.CurrentFolder!.Name);
        Assert.Equal(["Outils", "Calculette"], launcher.Programs.Select(r => r.Label));

        launcher.GoBack();
        Assert.Null(launcher.CurrentFolder);
        Assert.True(launcher.IsBrowsing);

        launcher.GoBack();
        Assert.False(launcher.IsBrowsing);
        Assert.Equal("Tous les programmes", launcher.AllLabel.Text);
    });

    [Fact]
    public void Epingler_place_le_programme_en_tete() => Sta.Run(() =>
    {
        using var host = new TestHost();
        host.Menu.AddFile("Alpha.lnk");
        host.Menu.AddFile("Bêta.lnk");
        host.Catalog.ScanLinks();
        var launcher = new LauncherWindow(host);
        Assert.Equal(System.Windows.Visibility.Visible, launcher.PinHint.Visibility);

        launcher.TogglePin(host.Catalog.Apps.Single(a => a.Name == "Bêta"));

        Assert.Equal(["Épinglés", "Bêta", "Autres", "Alpha"], launcher.Programs.Select(r => r.Label));
        Assert.Equal(System.Windows.Visibility.Collapsed, launcher.PinHint.Visibility);
        Assert.Single(host.Settings.Pins);
    });

    [Fact]
    public void Retirer_une_epingle_rend_le_programme_aux_suggestions() => Sta.Run(() =>
    {
        using var host = new TestHost();
        host.Menu.AddFile("Alpha.lnk");
        host.Catalog.ScanLinks();
        var launcher = new LauncherWindow(host);
        var alpha = host.Catalog.Apps.Single();

        launcher.TogglePin(alpha);
        launcher.TogglePin(alpha);

        Assert.Equal(["Programmes", "Alpha"], launcher.Programs.Select(r => r.Label));
        Assert.Empty(host.Settings.Pins);
    });
}

public class LauncherReportTests
{
    // 1223 : l'utilisateur a refusé l'autorisation de Windows.
    [Fact]
    public void Un_refus_rouvre_le_menu_avec_un_message() => Sta.Run(() =>
    {
        using var host = new TestHost();
        var launcher = new LauncherWindow(host);

        launcher.Run(() => throw new System.ComponentModel.Win32Exception(1223), "Échec.");

        Assert.True(launcher.IsVisible);
        Assert.Equal("Ouverture annulée.", launcher.Ghost.Text);
        launcher.HideMenu();
    });

    [Fact]
    public void Une_erreur_rouvre_le_menu_avec_son_message() => Sta.Run(() =>
    {
        using var host = new TestHost();
        var launcher = new LauncherWindow(host);

        launcher.Run(() => throw new InvalidOperationException(), "Échec.");

        Assert.True(launcher.IsVisible);
        Assert.Equal("Échec.", launcher.Ghost.Text);
        launcher.HideMenu();
    });

    [Fact]
    public void Une_action_reussie_laisse_le_menu_ferme() => Sta.Run(() =>
    {
        using var host = new TestHost();
        var launcher = new LauncherWindow(host);
        var done = false;

        launcher.Run(() => done = true, "Échec.");

        Assert.True(done);
        Assert.False(launcher.IsVisible);
    });
}

public class LauncherFlyoutTests
{
    [Fact]
    public void Le_bouton_d_alimentation_ouvre_les_commandes_disponibles() => Sta.Run(() =>
    {
        using var host = new TestHost();
        var launcher = new LauncherWindow(host);

        launcher.TogglePower();

        Assert.True(launcher.IsPowerOpen);
        Assert.False(launcher.IsGearOpen);
        var buttons = launcher.PowerItems.Children.OfType<System.Windows.Controls.Button>().ToList();
        Assert.Equal(PowerMenu.Available(Actions.CanHibernate).Select(c => c.Label), buttons.Select(b => (string)b.Content));
        launcher.TogglePower();
        Assert.False(launcher.IsPowerOpen);

        // Une seconde ouverture ne double pas la liste.
        launcher.TogglePower();
        Assert.Equal(buttons.Count, launcher.PowerItems.Children.OfType<System.Windows.Controls.Button>().Count());
    });

    [Fact]
    public void Un_seul_menu_volant_a_la_fois() => Sta.Run(() =>
    {
        using var host = new TestHost();
        var launcher = new LauncherWindow(host);

        launcher.TogglePower();
        launcher.ToggleGear();

        Assert.True(launcher.IsGearOpen);
        Assert.False(launcher.IsPowerOpen);
    });

    [Fact]
    public void Les_reglages_montrent_l_etat_du_lancement_avec_windows() => Sta.Run(() =>
    {
        using var host = new TestHost();
        host.Settings.LaunchAtStartup = true;
        var launcher = new LauncherWindow(host);

        launcher.ToggleGear();

        Assert.StartsWith("✓", (string)launcher.StartupItem.Content);
    });

    [Fact]
    public void Quitter_et_actualiser_passent_par_l_application() => Sta.Run(() =>
    {
        using var host = new TestHost();
        var launcher = new LauncherWindow(host);
        launcher.ToggleGear();

        launcher.RefreshItem.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        launcher.QuitItem.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));

        Assert.Equal(1, host.Rescans);
        Assert.Equal(1, host.Quits);
        Assert.False(launcher.IsGearOpen);
        Assert.Equal("Quitter Ebandeli", launcher.QuitItem.Content);
    });
}

public class LauncherSearchTests
{
    [Fact]
    public void Taper_du_texte_affiche_les_resultats_et_selectionne_le_premier() => Sta.Run(() =>
    {
        using var host = new TestHost();
        host.Menu.AddFile("Calculatrice.lnk");
        host.Menu.AddFile("Paint.lnk");
        host.Catalog.ScanLinks();
        var launcher = new LauncherWindow(host);

        launcher.SearchBox.Text = "calc";

        Assert.True(launcher.IsSearching);
        Assert.Equal(["Programmes", "Calculatrice"], launcher.Programs.Select(r => r.Label));
        Assert.Equal(1, launcher.ProgramList.SelectedIndex);
        Assert.Equal(System.Windows.Visibility.Collapsed, launcher.Ghost.Visibility);
    });

    [Fact]
    public void Effacer_la_recherche_revient_a_l_accueil() => Sta.Run(() =>
    {
        using var host = new TestHost();
        host.Menu.AddFile("Paint.lnk");
        host.Catalog.ScanLinks();
        var launcher = new LauncherWindow(host);

        launcher.SearchBox.Text = "pai";
        launcher.SearchBox.Text = "";

        Assert.False(launcher.IsSearching);
        Assert.Equal(["Programmes", "Paint"], launcher.Programs.Select(r => r.Label));
        Assert.Equal(System.Windows.Visibility.Visible, launcher.Ghost.Visibility);
    });

    [Fact]
    public void Tous_les_programmes_efface_la_recherche() => Sta.Run(() =>
    {
        using var host = new TestHost();
        host.Menu.AddFile("Paint.lnk");
        host.Catalog.ScanLinks();
        var launcher = new LauncherWindow(host);
        launcher.SearchBox.Text = "pai";

        launcher.ShowAllPrograms();

        Assert.True(launcher.IsBrowsing);
        Assert.Equal("", launcher.SearchBox.Text);
        Assert.Equal(["Paint"], launcher.Programs.Select(r => r.Label));
    });
}

public class LauncherWindowsKeyTests
{
    [Fact]
    public void Les_reglages_proposent_la_touche_windows_et_le_vrai_menu_demarrer() => Sta.Run(() =>
    {
        using var host = new TestHost();
        var launcher = new LauncherWindow(host);

        launcher.ToggleGear();

        Assert.StartsWith("✓", (string)launcher.InterceptItem.Content);
        Assert.Equal("Menu Démarrer Windows", launcher.WindowsStartItem.Content);
    });

    [Fact]
    public void Desactiver_l_interception_est_retenu() => Sta.Run(() =>
    {
        using var host = new TestHost();
        var launcher = new LauncherWindow(host);
        launcher.ToggleGear();

        launcher.InterceptItem.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));

        Assert.False(host.Settings.InterceptWindowsKey);
        Assert.False(host.Hotkeys.IsInstalled);
        Assert.DoesNotContain("✓", (string)launcher.InterceptItem.Content);
    });
}
