using Ebandeli.Views;
using Forms = System.Windows.Forms;

namespace Ebandeli.Tests;

// L'icône est construite sans être montrée : rien n'apparaît près de l'horloge pendant les tests.
public class TrayIconTests
{
    [Fact]
    public void Le_menu_propose_ouvrir_les_reglages_et_quitter() => Sta.Run(() =>
    {
        using var host = new TestHost();
        using var tray = new TrayIcon(host, () => { }, () => { });

        var labels = tray.Menu.Items.Cast<Forms.ToolStripItem>().Select(i => i is Forms.ToolStripSeparator ? "—" : i.Text);

        Assert.Equal(["Ouvrir Ebandeli", "—", "Intercepter la touche Windows", "Lancer avec Windows", "—", "Actualiser les programmes", "Quitter Ebandeli"], labels);
        Assert.False(tray.IsVisible);
    });

    [Fact]
    public void Les_coches_suivent_les_reglages() => Sta.Run(() =>
    {
        using var host = new TestHost();
        host.Settings.LaunchAtStartup = true;
        host.Settings.InterceptWindowsKey = false;
        using var tray = new TrayIcon(host, () => { }, () => { });

        tray.Sync();

        Assert.True(tray.StartupItem.Checked);
        Assert.False(tray.InterceptItem.Checked);
    });

    [Fact]
    public void Desactiver_l_interception_depuis_l_icone_est_retenu() => Sta.Run(() =>
    {
        using var host = new TestHost();
        using var tray = new TrayIcon(host, () => { }, () => { });
        tray.Sync();

        tray.InterceptItem.PerformClick();

        Assert.False(host.Settings.InterceptWindowsKey);
        Assert.False(host.Hotkeys.IsInstalled);
        Assert.False(tray.InterceptItem.Checked);
    });

    [Fact]
    public void Ouvrir_actualiser_et_quitter_passent_par_l_application() => Sta.Run(() =>
    {
        using var host = new TestHost();
        var opened = 0;
        using var tray = new TrayIcon(host, () => opened++, () => { });

        tray.OpenItem.PerformClick();
        tray.RefreshItem.PerformClick();
        tray.QuitItem.PerformClick();

        Assert.Equal(1, opened);
        Assert.Equal(1, host.Rescans);
        Assert.Equal(1, host.Quits);
    });

    [Theory]
    [InlineData(16)]
    [InlineData(32)]
    [InlineData(48)]
    public void L_icone_est_dessinee_a_la_taille_demandee(int size)
    {
        using var icon = TrayIcon.Draw(size);
        using var bitmap = icon.ToBitmap();

        Assert.Equal(size, icon.Width);
        // Coin transparent, croissant cuivré en bas à gauche du disque.
        Assert.Equal(0, bitmap.GetPixel(0, 0).A);
        Assert.True(bitmap.GetPixel(size * 9 / 32, size * 22 / 32).A > 200);
    }
}
