using System.Windows;
using Ebandeli.Helpers;

namespace Ebandeli.Tests;

public class DragTrackerTests
{
    [Fact]
    public void Un_petit_mouvement_reste_un_clic()
    {
        var drag = Start();

        Assert.Null(drag.Move(new Point(502, 301), 1));
        Assert.False(drag.IsDragging);
        Assert.False(drag.End());
    }

    [Fact]
    public void Au_dela_du_seuil_le_geste_devient_un_glisser()
    {
        var drag = Start();

        Assert.Equal(new Point(130, 220), drag.Move(new Point(530, 320), 1));
        Assert.True(drag.IsDragging);
        Assert.True(drag.End());
        Assert.False(drag.IsActive);
    }

    [Fact]
    public void Une_fois_commence_le_glisser_suit_meme_les_petits_mouvements()
    {
        var drag = Start();
        drag.Move(new Point(520, 300), 1);

        Assert.Equal(new Point(101, 200), drag.Move(new Point(501, 300), 1));
    }

    [Fact]
    public void Le_deplacement_tient_compte_de_l_agrandissement_de_l_ecran()
    {
        var drag = Start();

        // À 150 %, 30 pixels d'écran valent 20 unités WPF.
        Assert.Equal(new Point(120, 180), drag.Move(new Point(530, 270), 1.5));
    }

    [Fact]
    public void Le_seuil_se_mesure_en_unites_wpf()
    {
        var drag = Start();

        // 5 pixels à 150 % ne font que 3,3 unités : c'est encore un clic.
        Assert.Null(drag.Move(new Point(505, 300), 1.5));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    public void Un_agrandissement_inconnu_compte_pour_100_pourcent(double scale) =>
        Assert.Equal(new Point(110, 200), Start().Move(new Point(510, 300), scale));

    [Fact]
    public void Sans_geste_commence_rien_ne_bouge()
    {
        var drag = new DragTracker();

        Assert.Null(drag.Move(new Point(900, 900), 1));
        Assert.False(drag.End());
    }

    private static DragTracker Start()
    {
        var drag = new DragTracker();
        drag.Begin(new Point(500, 300), 100, 200);
        return drag;
    }
}
