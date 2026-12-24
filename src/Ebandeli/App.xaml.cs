using System.Windows;
using System.Windows.Threading;
using Ebandeli.Views;

namespace Ebandeli;

public partial class App : Application, ILauncherHost
{
    internal SettingsStore Settings { get; private set; } = null!;
    internal CatalogService Catalog { get; private set; } = null!;
    internal IconService Icons { get; private set; } = null!;
    internal BandaWindow Banda { get; private set; } = null!;
    internal LauncherWindow Launcher { get; private set; } = null!;
    public bool IsExiting { get; private set; }

    SettingsStore ILauncherHost.Settings => Settings;
    CatalogService ILauncherHost.Catalog => Catalog;
    IconService ILauncherHost.Icons => Icons;
    BandaWindow ILauncherHost.Banda => Banda;

    // L'unique façon de quitter : les réglages sont déjà enregistrés à chaque changement.
    public void Quit()
    {
        if (IsExiting)
            return;
        IsExiting = true;
        if (Banda != null)
            Banda.AllowClose = true;
        if (Launcher != null)
            Launcher.AllowClose = true;
        Icons?.Dispose();
        Log.Info("Arrêt d'Ebandeli.");
        Shutdown();
    }

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnUnhandledException;
        try
        {
            await BootAsync().ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            Log.Error(ex);
            MessageBox.Show(ex.Message, "Ebandeli");
            Shutdown(1);
        }
    }

    private async Task BootAsync()
    {
        Log.Info("Démarrage d'Ebandeli.");
        Settings = new SettingsStore();
        Catalog = new CatalogService();
        Icons = new IconService(Dispatcher);

        Banda = new BandaWindow(Settings.BandaLeft, Settings.BandaTop);
        Banda.QuitRequested += Quit;
        Banda.Moved += Settings.SaveBanda;
        Banda.Show();

        // Le menu n'est créé qu'une fois les raccourcis lus : un clic plus tôt ne fait rien.
        await Task.Run(Catalog.ScanLinks).ConfigureAwait(true);
        Settings.PurgeUnknown(key => key.StartsWith("app:", StringComparison.OrdinalIgnoreCase) || Catalog.Contains(key));
        QueueIcons(Catalog.Root);
        Launcher = new LauncherWindow(this);
        Banda.Clicked += Launcher.Toggle;

        // Les applications du Store arrivent quelques secondes plus tard.
        Catalog.Changed += () =>
        {
            Settings.PurgeUnknown(Catalog.Contains);
            Launcher.RefreshView();
        };
        _ = Catalog.ScanStoreAsync(Dispatcher, Icons);
    }

    private void QueueIcons(AppEntry node)
    {
        foreach (var child in node.Children)
        {
            Icons.Request(child, child.IconPath ?? child.LinkPath);
            if (child.IsFolder)
                QueueIcons(child);
        }
    }

    // Une erreur imprévue est notée dans le journal ; Ebandeli reste ouvert.
    private static void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Log.Error(e.Exception);
        e.Handled = true;
    }
}
