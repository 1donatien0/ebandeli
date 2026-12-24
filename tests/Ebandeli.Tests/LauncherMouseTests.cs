using System.Windows;
using System.Windows.Controls;
using Ebandeli.Views;

namespace Ebandeli.Tests;

// Le pointeur qui passe entre deux lignes ou sur une marge ne doit lever aucune erreur.
public class LauncherMouseTests
{
    [Fact]
    public void Un_point_hors_des_lignes_ne_designe_aucune_ligne() => Sta.Run(() =>
    {
        using var host = new TestHost();
        var launcher = new LauncherWindow(host);

        Assert.Null(LauncherWindow.ItemAt(launcher.ProgramList, new Point(-5, -5)));
        Assert.Null(LauncherWindow.ItemAt(launcher.PlaceList, new Point(-5, -5)));
    });

    [Fact]
    public void Une_liste_vide_ne_designe_aucune_ligne() => Sta.Run(() =>
    {
        var list = new ListBox { Width = 200, Height = 100 };
        list.Measure(new Size(200, 100));
        list.Arrange(new Rect(0, 0, 200, 100));

        Assert.Null(LauncherWindow.ItemAt(list, new Point(100, 50)));
        Assert.Null(LauncherWindow.ItemAt(list, new Point(500, 500)));
    });
}
