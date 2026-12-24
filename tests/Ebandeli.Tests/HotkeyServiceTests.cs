using System.Windows.Threading;
using Ebandeli.Services;

namespace Ebandeli.Tests;

// Sous le débogueur, le crochet clavier n'est jamais posé.
public class HotkeyServiceTests
{
    [Fact]
    public void Le_crochet_n_est_pas_pose_sous_le_debogueur() => Sta.Run(() =>
    {
        var asked = 0;
        using var hotkeys = new HotkeyService(Dispatcher.CurrentDispatcher, () => { }, () => { asked++; return true; });

        hotkeys.SetEnabled(true);

        Assert.False(hotkeys.IsInstalled);
        Assert.Equal(1, asked);
    });

    [Fact]
    public void Le_debogueur_n_est_pas_consulte_quand_l_interception_est_desactivee() => Sta.Run(() =>
    {
        var asked = 0;
        using var hotkeys = new HotkeyService(Dispatcher.CurrentDispatcher, () => { }, () => { asked++; return true; });

        hotkeys.SetEnabled(false);

        Assert.False(hotkeys.IsInstalled);
        Assert.Equal(0, asked);
    });
}
