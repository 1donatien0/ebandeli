using System.Windows;
using System.Windows.Threading;
using Ebandeli.Views;

namespace Ebandeli;

public partial class App : Application
{
    internal SettingsStore Settings { get; private set; } = null!;
    internal BandaWindow Banda { get; private set; } = null!;
    public bool IsExiting { get; private set; }

    // L'unique façon de quitter : les réglages sont déjà enregistrés à chaque changement.
    public void Quit()
    {
        if (IsExiting)
            return;
        IsExiting = true;
        if (Banda != null)
            Banda.AllowClose = true;
        Log.Info("Arrêt d'Ebandeli.");
        Shutdown();
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnUnhandledException;
        try
        {
            Boot();
        }
        catch (Exception ex)
        {
            Log.Error(ex);
            MessageBox.Show(ex.Message, "Ebandeli");
            Shutdown(1);
        }
    }

    private void Boot()
    {
        Log.Info("Démarrage d'Ebandeli.");
        Settings = new SettingsStore();
        Banda = new BandaWindow(Settings.BandaLeft, Settings.BandaTop);
        Banda.QuitRequested += Quit;
        Banda.Moved += Settings.SaveBanda;
        Banda.Show();
    }

    // Une erreur imprévue est notée dans le journal ; Ebandeli reste ouvert.
    private static void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Log.Error(e.Exception);
        e.Handled = true;
    }
}
