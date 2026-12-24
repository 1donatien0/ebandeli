namespace Ebandeli.Views;

// Ce dont le menu principal a besoin. L'application le fournit ; les tests en fournissent une version d'essai.
internal interface ILauncherHost
{
    SettingsStore Settings { get; }
    CatalogService Catalog { get; }
    IconService Icons { get; }
    BandaWindow Banda { get; }
    HotkeyService Hotkeys { get; }

    // Relit les raccourcis et les applications du Store.
    Task RescanAsync();

    void Quit();
}
