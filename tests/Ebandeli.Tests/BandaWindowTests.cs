using System.Windows;
using System.Windows.Controls;
using Ebandeli.Views;

namespace Ebandeli.Tests;

// La fenêtre est construite sans être affichée : rien n'apparaît à l'écran pendant les tests.
public class BandaWindowTests
{
    [Fact]
    public void La_pastille_reste_discrete() => Sta.Run(() =>
    {
        var banda = new BandaWindow();

        Assert.Equal(54, banda.Width);
        Assert.Equal(54, banda.Height);
        Assert.True(banda.Topmost);
        Assert.False(banda.ShowInTaskbar);
        Assert.False(banda.ShowActivated);
        Assert.Equal(WindowStyle.None, banda.WindowStyle);
    });

    [Fact]
    public void Le_halo_suit_l_ouverture_du_menu() => Sta.Run(() =>
    {
        var banda = new BandaWindow();

        Assert.Equal(0, banda.Halo.Opacity);
        banda.SetOpen(true);
        Assert.True(banda.IsOpen);
        Assert.Equal(BandaWindow.OpenHalo, banda.Halo.Opacity);
        banda.SetOpen(false);
        Assert.False(banda.IsOpen);
        Assert.Equal(0, banda.Halo.Opacity);
    });

    [Fact]
    public void Le_clic_droit_propose_de_quitter() => Sta.Run(() =>
    {
        var banda = new BandaWindow();
        var asked = 0;
        banda.QuitRequested += () => asked++;

        var menu = Assert.IsType<ContextMenu>(banda.Root.ContextMenu);
        Assert.Same(banda.QuitItem, Assert.Single(menu.Items));
        Assert.Equal("Quitter Ebandeli", banda.QuitItem.Header);
        banda.QuitItem.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));

        Assert.Equal(1, asked);
    });

    [Fact]
    public void Le_menu_du_clic_droit_suit_le_theme() => Sta.Run(() =>
    {
        var banda = new BandaWindow();

        Assert.Same(banda.FindResource("ebandeliMenu"), banda.Root.ContextMenu.Style);
        Assert.Same(banda.FindResource("ebandeliMenuItem"), banda.QuitItem.Style);
    });

    [Fact]
    public void La_pastille_ne_se_ferme_qu_avec_l_application() => Sta.Run(() =>
    {
        Assert.False(new BandaWindow().AllowClose);
        Assert.True(new BandaWindow { AllowClose = true }.AllowClose);
    });
}
