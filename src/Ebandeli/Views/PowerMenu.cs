namespace Ebandeli.Views;

// Les six commandes du bouton d'alimentation, dans l'ordre du menu.
internal static class PowerMenu
{
    public static readonly IReadOnlyList<(string Tag, string Label, Action Run)> Commands =
    [
        ("sleep", "Veille", Actions.Sleep),
        ("shutdown", "Arrêter", Actions.Shutdown),
        ("restart", "Redémarrer", Actions.Restart),
        ("lock", "Verrouiller", Actions.Lock),
        ("signout", "Fermer la session", Actions.SignOut),
        ("switch", "Changer d'utilisateur", Actions.SwitchUser)
    ];

    // Un séparateur sépare l'arrêt de la machine de ce qui ne concerne que la session.
    public const int SessionStart = 3;

    // Une case cochée devant un réglage actif ; un espace équivalent sinon, pour aligner les libellés.
    public static string Check(string label, bool on) => (on ? "✓    " : "       ") + label;
}
