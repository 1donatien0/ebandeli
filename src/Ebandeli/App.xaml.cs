using System.Windows;
using System.Windows.Threading;
using Ebandeli.Views;

namespace Ebandeli;

public partial class App : Application, ILauncherHost
{
    internal SettingsStore Settings { get; private set; } = null!;
    internal CatalogService Catalog { get; private set; } = null!;
    internal IconService Icons { get; private set; } = null!;
    internal HotkeyService Hotkeys { get; private set; } = null!;
    internal BandaWindow Banda { get; private set; } = null!;
    internal LauncherWindow Launcher { get; private set; } = null!;
    internal TrayIcon? Tray { get; private set; }
    public bool IsExiting { get; private set; }

    private SingleInstance? _instance;

    SettingsStore ILauncherHost.Settings => Settings;
    CatalogService ILauncherHost.Catalog => Catalog;
    IconService ILauncherHost.Icons => Icons;
    BandaWindow ILauncherHost.Banda => Banda;
    HotkeyService ILauncherHost.Hotkeys => Hotkeys;

    // Un catalogue neuf remplace l'ancien une fois lu ; le menu se recharge alors.
    public async Task RescanAsync()
    {
        var fresh = new CatalogService();
        await Task.Run(fresh.ScanLinks).ConfigureAwait(true);
        Catalog = fresh;
        QueueIcons(fresh.Root);
        Launcher.RefreshView();
        WatchStore(fresh);
    }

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
        Tray?.Dispose();
        Hotkeys?.Dispose();
        Icons?.Dispose();
        _instance?.Dispose();
        Log.Info("Arrêt d'Ebandeli.");
        Shutdown();
    }

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnUnhandledException;

        // Ebandeli tourne déjà : son menu s'ouvre, et ce second lancement s'arrête là.
        _instance = SingleInstance.Acquire();
        if (!_instance.IsFirst)
        {
            _instance.Dispose();
            _instance = null;
            Shutdown();
            return;
        }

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
        Hotkeys = new HotkeyService(Dispatcher, () => Launcher?.Toggle());

        Banda = new BandaWindow(Settings.BandaLeft, Settings.BandaTop);
        Banda.QuitRequested += Quit;
        Banda.Moved += Settings.SaveBanda;
        Banda.Show();

        // Le menu n'est créé qu'une fois les raccourcis lus : un clic plus tôt ne fait rien.
        await Task.Run(Catalog.ScanLinks).ConfigureAwait(true);
        Settings.PurgeUnknown(key => key.StartsWith("app:", StringComparison.OrdinalIgnoreCase) || Catalog.Contains(key));
        QueueIcons(Catalog.Root);
        Launcher = new LauncherWindow(this);
#if STORE
        if (!Settings.WindowsKeyAsked)
            Settings.AnswerWindowsKey(AskWindowsKey());
#endif
        Banda.Clicked += Launcher.Toggle;
        Hotkeys.SetEnabled(Settings.InterceptWindowsKey);
        Tray = new TrayIcon(this, () => Launcher.OpenMenu(), () => Launcher.Toggle());
        Tray.Show();
        _instance?.Listen(() => Dispatcher.BeginInvoke(() => Launcher.OpenMenu()));
        WatchStore(Catalog);

#if STORE
        // Le réglage suit celui de Windows, que l'utilisateur a pu changer sans passer par Ebandeli.
        try
        {
            Settings.LaunchAtStartup = StoreStartup.IsEnabled();
        }
        catch (Exception ex)
        {
            Log.Error(ex);
        }
#else
        // Le raccourci du dossier Démarrage est recréé s'il a disparu, par exemple après un déplacement d'Ebandeli.
        if (Settings.LaunchAtStartup)
        {
            try
            {
                Actions.SetStartup(true);
            }
            catch (Exception ex)
            {
                Log.Error(ex);
            }
        }
#endif
    }

#if STORE
    // Le Microsoft Store exige un accord clair avant de changer l'effet d'une touche de Windows : « Non » est proposé d'abord.
    private static bool AskWindowsKey() => MessageBox.Show(
        "Ouvrir Ebandeli avec la touche Windows, à la place du menu Démarrer ?\n\n"
        + "Les combinaisons comme Windows + E gardent leur effet. Ce choix se change à tout moment dans les réglages d'Ebandeli.",
        "Ebandeli", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes;
#endif

    // Les applications du Store arrivent quelques secondes plus tard ; un catalogue remplacé entre-temps est ignoré.
    private void WatchStore(CatalogService catalog)
    {
        catalog.Changed += () =>
        {
            if (!ReferenceEquals(Catalog, catalog))
                return;
            Settings.PurgeUnknown(Catalog.Contains);
            Launcher.RefreshView();
        };
        _ = catalog.ScanStoreAsync(Dispatcher, Icons);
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
