namespace Ebandeli.Views;

// Les commandes du bouton d'alimentation, dans l'ordre du menu.
internal static class PowerMenu
{
    public static readonly IReadOnlyList<(string Tag, string Label, Action Run)> Commands =
    [
        ("sleep", "Veille", Actions.Sleep),
        (HibernateTag, "Veille prolongée", Actions.Hibernate),
        ("shutdown", "Arrêter", Actions.Shutdown),
        ("restart", "Redémarrer", Actions.Restart),
        (SessionStart, "Verrouiller", Actions.Lock),
        ("signout", "Fermer la session", Actions.SignOut),
        ("switch", "Changer d'utilisateur", Actions.SwitchUser)
    ];

    // Un séparateur précède cette commande : les suivantes ne concernent que la session.
    public const string SessionStart = "lock";

    private const string HibernateTag = "hibernate";

    // La veille prolongée n'est proposée que si Windows la permet.
    public static IEnumerable<(string Tag, string Label, Action Run)> Available(bool canHibernate) =>
        Commands.Where(c => canHibernate || c.Tag != HibernateTag);

    // Une case cochée devant un réglage actif ; un espace équivalent sinon, pour aligner les libellés.
    public static string Check(string label, bool on) => (on ? "✓    " : "       ") + label;
}
