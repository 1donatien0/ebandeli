using Ebandeli.Views;

namespace Ebandeli.Tests;

public class PowerMenuTests
{
    [Fact]
    public void Les_sept_commandes_sont_proposees_dans_l_ordre() =>
        Assert.Equal(["Veille", "Veille prolongée", "Arrêter", "Redémarrer", "Verrouiller", "Fermer la session", "Changer d'utilisateur"],
            PowerMenu.Available(canHibernate: true).Select(c => c.Label));

    [Fact]
    public void La_veille_prolongee_disparait_si_windows_ne_la_permet_pas() =>
        Assert.Equal(["Veille", "Arrêter", "Redémarrer", "Verrouiller", "Fermer la session", "Changer d'utilisateur"],
            PowerMenu.Available(canHibernate: false).Select(c => c.Label));

    [Fact]
    public void Chaque_commande_a_sa_propre_action()
    {
        Assert.Equal(7, PowerMenu.Commands.Select(c => c.Tag).Distinct().Count());
        Assert.Equal(7, PowerMenu.Commands.Select(c => c.Run).Distinct().Count());
    }

    [Fact]
    public void La_session_commence_au_verrouillage() =>
        Assert.Equal("Verrouiller", PowerMenu.Commands.Single(c => c.Tag == PowerMenu.SessionStart).Label);

    [Fact]
    public void Un_reglage_actif_est_coche_et_les_libelles_restent_alignes()
    {
        var on = PowerMenu.Check("Lancer avec Windows", true);
        var off = PowerMenu.Check("Lancer avec Windows", false);

        Assert.StartsWith("✓", on);
        Assert.DoesNotContain("✓", off);
        Assert.Equal(on.IndexOf('L'), off.IndexOf('L') - 2);
    }
}
