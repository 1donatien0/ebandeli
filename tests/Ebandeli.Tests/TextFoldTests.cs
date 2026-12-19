using Ebandeli.Helpers;

namespace Ebandeli.Tests;

public class TextFoldTests
{
    [Theory]
    [InlineData("Téléchargements", "telechargements")]
    [InlineData("  ÉDITEUR  ", "editeur")]
    [InlineData("Garçon", "garcon")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void Fold_retire_les_accents_et_la_casse(string? value, string expected) =>
        Assert.Equal(expected, TextFold.Fold(value));
}
