using System.Reflection;
using Ebandeli.Models;

namespace Ebandeli.Tests;

// Le nom du produit s'écrit avec une majuscule partout où l'utilisateur le lit.
public class ProductNameTests
{
    private static readonly AppEntry Notepad = new() { Key = "lnk:notepad", Name = "Bloc-notes", Kind = EntryKind.App };

    [Fact]
    public void L_infobulle_d_epingle_ecrit_Ebandeli_avec_une_majuscule()
    {
        Assert.Equal("Épingler à Ebandeli", new Row().PinTip);
        Assert.Equal("Épingler à Ebandeli", Row.For(Notepad, canPin: true, pinned: false).PinTip);
        Assert.Equal("Retirer d'Ebandeli", Row.For(Notepad, canPin: true, pinned: true).PinTip);
    }

    [Fact]
    public void Les_proprietes_du_programme_portent_le_nom_et_l_auteur()
    {
        var assembly = typeof(App).Assembly;

        Assert.Equal("Ebandeli", assembly.GetCustomAttribute<AssemblyTitleAttribute>()?.Title);
        Assert.Equal("Ebandeli", assembly.GetCustomAttribute<AssemblyProductAttribute>()?.Product);
        Assert.Equal("Dona By", assembly.GetCustomAttribute<AssemblyCompanyAttribute>()?.Company);
        Assert.Equal("Lanceur personnel pour Windows.", assembly.GetCustomAttribute<AssemblyDescriptionAttribute>()?.Description);
    }
}
