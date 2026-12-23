using Ebandeli.Models;
using Ebandeli.Services;

namespace Ebandeli.Tests;

public sealed class ActionsRevealTests : IDisposable
{
    private static readonly string Explorer = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
    private readonly TemporaryFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void Un_programme_s_execute_en_administrateur_avec_ses_reglages()
    {
        var link = Shortcuts.Create(Path.Combine(_folder.FullPath, "Explorateur.lnk"), Explorer, "/e", _folder.FullPath);
        var entry = Link(link);

        var info = Actions.AdminInfo(entry)!;

        Assert.True(Actions.CanAdmin(entry));
        Assert.Equal("runas", info.Verb);
        Assert.True(info.UseShellExecute);
        Assert.Equal(Explorer, info.FileName, ignoreCase: true);
        Assert.Equal("/e", info.Arguments);
        Assert.Equal(_folder.FullPath, info.WorkingDirectory, ignoreCase: true);
    }

    [Fact]
    public void L_emplacement_d_un_programme_est_selectionne()
    {
        var entry = Link(Shortcuts.Create(Path.Combine(_folder.FullPath, "Explorateur.lnk"), Explorer));

        var info = Actions.RevealInfo(entry)!;

        Assert.True(Actions.CanReveal(entry));
        Assert.Equal("explorer.exe", info.FileName);
        Assert.Equal($"/select,\"{Explorer}\"", info.Arguments, ignoreCase: true);
    }

    [Fact]
    public void Un_dossier_s_ouvre_mais_ne_s_execute_pas_en_administrateur()
    {
        var target = Directory.CreateDirectory(Path.Combine(_folder.FullPath, "Projets")).FullName;
        var entry = Link(Shortcuts.Create(Path.Combine(_folder.FullPath, "Projets.lnk"), target));

        Assert.False(Actions.CanAdmin(entry));
        Assert.Equal($"\"{target}\"", Actions.RevealInfo(entry)!.Arguments, ignoreCase: true);
    }

    [Fact]
    public void Un_document_ne_s_execute_pas_en_administrateur()
    {
        var document = _folder.AddFile("notes.txt");
        var entry = Link(Shortcuts.Create(Path.Combine(_folder.FullPath, "Notes.lnk"), document));

        Assert.False(Actions.CanAdmin(entry));
        Assert.True(Actions.CanReveal(entry));
    }

    [Fact]
    public void Un_raccourci_illisible_montre_le_raccourci_lui_meme()
    {
        var link = _folder.AddFile("abime.lnk");
        var entry = Link(link);

        Assert.False(Actions.CanAdmin(entry));
        Assert.Equal($"/select,\"{link}\"", Actions.RevealInfo(entry)!.Arguments);
    }

    [Fact]
    public void Une_entree_sans_fichier_ne_propose_rien()
    {
        var entry = new AppEntry { Key = "app:Calc!App", Name = "Calculatrice", Kind = EntryKind.App, AppUserModelId = "Calc!App" };

        Assert.False(Actions.CanAdmin(entry));
        Assert.False(Actions.CanReveal(entry));
        Assert.Throws<InvalidOperationException>(() => Actions.RunAsAdmin(entry));
    }

    [Fact]
    public void Un_emplacement_montre_son_dossier()
    {
        var entry = new AppEntry { Key = "place:x", Name = "Essai", Kind = EntryKind.Place, TargetPath = _folder.FullPath };

        Assert.True(Actions.CanReveal(entry));
        Assert.False(Actions.CanAdmin(entry));
    }

    private static AppEntry Link(string path) =>
        new() { Key = "lnk:" + path, Name = Path.GetFileNameWithoutExtension(path), Kind = EntryKind.App, LinkPath = path };
}
