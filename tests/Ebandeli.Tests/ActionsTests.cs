using Ebandeli.Models;
using Ebandeli.Services;

namespace Ebandeli.Tests;

public class ActionsTests
{
    [Fact]
    public void Une_application_du_store_s_ouvre_par_son_identifiant()
    {
        var info = Actions.LaunchInfo(Entry(id: "Microsoft.WindowsCalculator_8wekyb3d8bbwe!App", link: @"C:\menu\Calculatrice.lnk"))!;

        Assert.Equal("explorer.exe", info.FileName);
        Assert.Equal(@"shell:AppsFolder\Microsoft.WindowsCalculator_8wekyb3d8bbwe!App", info.Arguments);
        Assert.True(info.UseShellExecute);
    }

    [Fact]
    public void Un_raccourci_s_ouvre_tel_quel()
    {
        var info = Actions.LaunchInfo(Entry(link: @"C:\menu\Word.lnk", target: @"C:\Office\winword.exe"))!;

        Assert.Equal(@"C:\menu\Word.lnk", info.FileName);
        Assert.Equal("", info.Arguments);
        Assert.True(info.UseShellExecute);
    }

    [Fact]
    public void Un_emplacement_s_ouvre_par_sa_cible()
    {
        var info = Actions.LaunchInfo(Entry(target: "shell:MyComputerFolder"))!;

        Assert.Equal("explorer.exe", info.FileName);
        Assert.Equal("shell:MyComputerFolder", info.Arguments);
    }

    [Fact]
    public void Une_entree_sans_cible_ne_lance_rien() =>
        Assert.Null(Actions.LaunchInfo(Entry()));

    [Theory]
    [InlineData("ms-settings:", "ms-settings:", "")]
    [InlineData("MS-SETTINGS:display", "MS-SETTINGS:display", "")]
    [InlineData("shell:Downloads", "explorer.exe", "shell:Downloads")]
    [InlineData("::{20D04FE0-3AEA-1069-A2D8-08002B30309D}", "explorer.exe", "::{20D04FE0-3AEA-1069-A2D8-08002B30309D}")]
    [InlineData(@"C:\Users\moi\Documents", @"C:\Users\moi\Documents", "")]
    [InlineData(@"C:\Users\moi\rapport.docx", @"C:\Users\moi\rapport.docx", "")]
    public void Chaque_cible_s_ouvre_par_le_bon_programme(string target, string file, string arguments)
    {
        var info = Actions.OpenInfo(target);

        Assert.Equal(file, info.FileName);
        Assert.Equal(arguments, info.Arguments);
        Assert.True(info.UseShellExecute);
    }

    private static AppEntry Entry(string? id = null, string? link = null, string? target = null) => new()
    {
        Key = "essai",
        Name = "Essai",
        Kind = EntryKind.App,
        AppUserModelId = id,
        LinkPath = link,
        TargetPath = target
    };
}
