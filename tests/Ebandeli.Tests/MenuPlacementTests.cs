using System.Windows;
using Ebandeli.Helpers;

namespace Ebandeli.Tests;

public class MenuPlacementTests
{
    private static readonly Rect Work = new(0, 0, 1920, 1032);
    private static readonly Size Design = new(586, 648);

    [Fact]
    public void Le_menu_s_ouvre_au_dessus_de_la_pastille()
    {
        var bounds = Placement.MenuBounds(new Point(500, 900), Design, Work);

        Assert.Equal(new Rect(490, 900 - 648 + 24, 586, 648), bounds);
    }

    [Fact]
    public void Le_menu_ne_depasse_pas_a_gauche()
    {
        var bounds = Placement.MenuBounds(new Point(5, 970), Design, Work);

        Assert.Equal(4, bounds.Left);
    }

    [Fact]
    public void Le_menu_ne_depasse_pas_a_droite()
    {
        var bounds = Placement.MenuBounds(new Point(1880, 970), Design, Work);

        Assert.Equal(1920 - 586 - 4, bounds.Left);
    }

    [Fact]
    public void Une_pastille_en_haut_de_l_ecran_garde_le_menu_dans_l_ecran()
    {
        var bounds = Placement.MenuBounds(new Point(500, 20), Design, Work);

        Assert.Equal(4, bounds.Top);
        Assert.True(bounds.Bottom <= Work.Bottom - 4);
    }

    [Fact]
    public void Sur_un_petit_ecran_le_menu_raccourcit()
    {
        var small = new Rect(0, 0, 1366, 600);

        var bounds = Placement.MenuBounds(new Point(12, 538), Design, small);

        Assert.Equal(576, bounds.Height);
        Assert.Equal(4, bounds.Top);
    }

    [Fact]
    public void Le_menu_ne_descend_pas_sous_sa_hauteur_minimale()
    {
        var tiny = new Rect(0, 0, 1024, 400);

        Assert.Equal(Placement.MenuMinHeight, Placement.MenuBounds(new Point(12, 338), Design, tiny).Height);
    }

    [Fact]
    public void Le_menu_suit_l_ecran_de_la_pastille()
    {
        var secondary = new Rect(1920, 0, 1280, 1024);

        var bounds = Placement.MenuBounds(new Point(1932, 962), Design, secondary);

        Assert.Equal(1924, bounds.Left);
        Assert.True(secondary.Contains(bounds));
    }
}
