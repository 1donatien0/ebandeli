using System.Windows;
using Ebandeli.Helpers;

namespace Ebandeli.Tests;

public class PlacementTests
{
    private static readonly Rect Work = new(0, 0, 1920, 1032);

    [Fact]
    public void La_position_enregistree_est_reprise() =>
        Assert.Equal(new Point(640, 300), Placement.BandaPosition(640, 300, Work, 54));

    [Fact]
    public void Au_premier_lancement_la_pastille_va_en_bas_a_gauche() =>
        Assert.Equal(new Point(12, 1032 - 54 - 8), Placement.BandaPosition(null, null, Work, 54));

    [Fact]
    public void Une_position_incomplete_est_ignoree()
    {
        Assert.Equal(new Point(12, 970), Placement.BandaPosition(640, null, Work, 54));
        Assert.Equal(new Point(12, 970), Placement.BandaPosition(null, 300, Work, 54));
    }

    [Theory]
    [InlineData(-500, 300)]
    [InlineData(640, -401)]
    [InlineData(12000, 300)]
    [InlineData(640, 8000)]
    [InlineData(double.NaN, 300)]
    [InlineData(640, double.PositiveInfinity)]
    public void Une_position_aberrante_est_refusee(double left, double top)
    {
        Assert.False(Placement.IsPlausible(left, top));
        Assert.Equal(new Point(12, 970), Placement.BandaPosition(left, top, Work, 54));
    }

    [Theory]
    [InlineData(-300, 200)]
    [InlineData(2500, 100)]
    public void Une_position_sur_un_autre_ecran_est_acceptee(double left, double top) =>
        Assert.Equal(new Point(left, top), Placement.BandaPosition(left, top, Work, 54));

    [Fact]
    public void La_pastille_suit_la_zone_de_travail_de_son_ecran()
    {
        // Un écran secondaire à droite, avec une barre des tâches en haut.
        var secondary = new Rect(1920, 40, 1280, 984);

        Assert.Equal(new Point(1932, 40 + 984 - 54 - 8), Placement.BandaPosition(null, null, secondary, 54));
    }
}
