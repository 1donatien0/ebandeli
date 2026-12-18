using System.Windows;

namespace Ebandeli;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Aucune fenêtre pour l'instant : l'application se ferme aussitôt.
        Shutdown();
    }
}
