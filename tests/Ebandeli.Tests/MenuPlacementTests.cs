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
    public void Une_pastille_en_haut_de_l_ecran_ouvre_le_menu_en_dessous()
    {
        var bounds = Placement.MenuBounds(new Point(500, 20), Design, Work);

        Assert.Equal(20 + 54 - 24, bounds.Top);
        Assert.Equal(490, bounds.Left);
        Assert.True(bounds.Bottom <= Work.Bottom - 4);
    }

    [Fact]
    public void Sans_place_au_dessus_ni_en_dessous_le_menu_se_range_a_gauche_de_la_pastille()
    {
        var work = new Rect(0, 0, 1152, 700);
        var banda = new Point(1090, 330);

        var bounds = Placement.MenuBounds(banda, Design, work);

        Assert.Equal(1090 - 586 - 4, bounds.Left);
        Assert.False(bounds.IntersectsWith(Banda(banda)));
        Assert.True(work.Contains(bounds));
    }

    [Fact]
    public void Sans_place_a_gauche_le_menu_se_range_a_droite_de_la_pastille()
    {
        var work = new Rect(0, 0, 1152, 700);
        var banda = new Point(20, 330);

        var bounds = Placement.MenuBounds(banda, Design, work);

        Assert.Equal(20 + 54 + 4, bounds.Left);
        Assert.False(bounds.IntersectsWith(Banda(banda)));
        Assert.True(work.Contains(bounds));
    }

    [Fact]
    public void Sur_un_petit_ecran_le_menu_raccourcit()
    {
        var small = new Rect(0, 0, 1366, 600);

        var bounds = Placement.MenuBounds(new Point(12, 538), Design, small);

        Assert.Equal(576, bounds.Height);
        Assert.True(small.Contains(bounds));
        Assert.False(bounds.IntersectsWith(Banda(new Point(12, 538))));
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

    // La place occupée par la pastille, réduite d'un point pour ne pas compter le simple contact des bords.
    private static Rect Banda(Point position) => new(position.X + 1, position.Y + 1, 52, 52);
}
