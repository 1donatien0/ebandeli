using Ebandeli.Views;

namespace Ebandeli.Tests;

public class PowerMenuTests
{
    [Fact]
    public void Les_six_commandes_sont_proposees_dans_l_ordre() =>
        Assert.Equal(["Veille", "Arrêter", "Redémarrer", "Verrouiller", "Fermer la session", "Changer d'utilisateur"],
            PowerMenu.Commands.Select(c => c.Label));

    [Fact]
    public void Chaque_commande_a_sa_propre_action()
    {
        Assert.Equal(6, PowerMenu.Commands.Select(c => c.Tag).Distinct().Count());
        Assert.Equal(6, PowerMenu.Commands.Select(c => c.Run).Distinct().Count());
    }

    [Fact]
    public void La_session_commence_au_verrouillage() =>
        Assert.Equal("Verrouiller", PowerMenu.Commands[PowerMenu.SessionStart].Label);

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
