using Ebandeli.Models;
using Ebandeli.Views;

namespace Ebandeli.Tests;

public class RowCursorTests
{
    // 0 : titre ; 1, 2 : entrées ; 3 : séparateur ; 4 : titre ; 5 : entrée.
    private static readonly Row[] Rows =
    [
        Row.Header("Épinglés"), Entry("Word"), Entry("Excel"), Row.Separator(), Row.Header("Récent"), Entry("Paint")
    ];

    [Theory]
    [InlineData(1, 1, 2)]
    [InlineData(2, 1, 5)]
    [InlineData(5, 1, 5)]
    [InlineData(5, -1, 2)]
    [InlineData(1, -1, 1)]
    public void Les_fleches_sautent_titres_et_separateurs(int current, int delta, int expected) =>
        Assert.Equal(expected, RowCursor.Step(Rows, current, delta));

    [Fact]
    public void Sans_selection_la_fleche_du_bas_va_a_la_premiere_entree() =>
        Assert.Equal(1, RowCursor.Step(Rows, -1, 1));

    [Fact]
    public void Sans_selection_la_fleche_du_haut_va_a_la_derniere_entree() =>
        Assert.Equal(5, RowCursor.Step(Rows, -1, -1));

    [Fact]
    public void Debut_et_fin_vont_aux_entrees_extremes()
    {
        Assert.Equal(1, RowCursor.First(Rows));
        Assert.Equal(5, RowCursor.Last(Rows));
    }

    [Fact]
    public void Une_liste_sans_entree_ne_selectionne_rien()
    {
        Row[] headers = [Row.Header("Dossier vide")];

        Assert.Equal(-1, RowCursor.Step(headers, -1, 1));
        Assert.Equal(-1, RowCursor.First(headers));
        Assert.Equal(-1, RowCursor.Last([]));
    }

    private static Row Entry(string name) =>
        Row.For(new AppEntry { Key = "app:" + name, Name = name, Kind = EntryKind.App }, true, false);
}
