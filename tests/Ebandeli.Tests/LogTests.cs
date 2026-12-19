using Ebandeli.Helpers;

namespace Ebandeli.Tests;

public sealed class LogTests : IDisposable
{
    private readonly TemporaryFolder _folder = new();

    public void Dispose()
    {
        Log.Folder = null;
        _folder.Dispose();
    }

    [Fact]
    public void Une_erreur_est_notee_dans_le_journal()
    {
        Log.Folder = _folder.FullPath;

        Log.Error(new InvalidOperationException("essai"));

        Assert.Contains("essai", File.ReadAllText(Path.Combine(_folder.FullPath, "ebandeli.log")));
    }

    [Fact]
    public void Un_journal_inaccessible_n_arrete_pas_l_application()
    {
        // Un fichier occupe la place du dossier : le journal ne peut pas être créé.
        Log.Folder = _folder.AddFile("occupe");

        Assert.Null(Record.Exception(() => Log.Info("essai")));
    }

    [Fact]
    public void Sans_dossier_rien_n_est_ecrit()
    {
        Log.Folder = null;

        Assert.Null(Record.Exception(() => Log.Info("essai")));
    }
}
