using System.Windows.Threading;
using Ebandeli.Services;
using Ebandeli.Views;

namespace Ebandeli.Tests;

// Un hôte d'essai pour le menu principal : réglages et menu Démarrer dans des dossiers temporaires.
// À créer sur un fil STA, comme les fenêtres.
internal sealed class TestHost : ILauncherHost, IDisposable
{
    private readonly TemporaryFolder _settings = new();

    public TestHost()
    {
        Settings = new SettingsStore(_settings.FullPath);
        Catalog = new CatalogService([Menu.FullPath]);
        Icons = new IconService(Dispatcher.CurrentDispatcher);
        Banda = new BandaWindow();
    }

    public TemporaryFolder Menu { get; } = new();

    public SettingsStore Settings { get; }
    public CatalogService Catalog { get; }
    public IconService Icons { get; }
    public BandaWindow Banda { get; }

    public void Dispose()
    {
        Icons.Dispose();
        Menu.Dispose();
        _settings.Dispose();
    }
}
