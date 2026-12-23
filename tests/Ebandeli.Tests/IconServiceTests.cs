using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Ebandeli.Models;
using Ebandeli.Services;

namespace Ebandeli.Tests;

public class IconServiceTests
{
    [Fact]
    public void Une_entree_recoit_d_abord_l_initiale_puis_la_vraie_icone() => Sta.Run(() =>
    {
        using var icons = new IconService(Dispatcher.CurrentDispatcher);
        var entry = Entry("Explorateur");

        icons.Request(entry, ShellIconsTests.Explorer);
        var placeholder = entry.Icon;
        Pump(() => !ReferenceEquals(entry.Icon, placeholder), TimeSpan.FromSeconds(10));

        Assert.Same(icons.Placeholders.Monogram("Explorateur"), placeholder);
        Assert.NotSame(placeholder, entry.Icon);
        Assert.IsAssignableFrom<BitmapSource>(entry.Icon);
    });

    [Fact]
    public void Les_parametres_recoivent_l_engrenage() => Sta.Run(() =>
    {
        using var icons = new IconService(Dispatcher.CurrentDispatcher);
        var entry = Entry("Paramètres", "place:settings");

        icons.Request(entry, null);

        Assert.Same(icons.Placeholders.Gear(), entry.Icon);
    });

    [Fact]
    public void Un_chemin_reseau_garde_l_initiale() => Sta.Run(() =>
    {
        using var icons = new IconService(Dispatcher.CurrentDispatcher);
        var entry = Entry("Partage");

        icons.Request(entry, @"\\serveur\partage\outil.exe");
        Pump(() => false, TimeSpan.FromMilliseconds(300));

        Assert.Same(icons.Placeholders.Monogram("Partage"), entry.Icon);
    });

    [Fact]
    public void Une_demande_apres_la_fermeture_est_ignoree() => Sta.Run(() =>
    {
        var icons = new IconService(Dispatcher.CurrentDispatcher);
        icons.Dispose();
        var entry = Entry("Tard");

        icons.Request(entry, ShellIconsTests.Explorer);

        Assert.Same(icons.Placeholders.Monogram("Tard"), entry.Icon);
    });

    private static AppEntry Entry(string name, string? key = null) =>
        new() { Key = key ?? "app:" + name, Name = name, Kind = EntryKind.App };

    // Fait tourner la file du fil d'interface jusqu'à la condition, ou jusqu'au délai.
    private static void Pump(Func<bool> done, TimeSpan max)
    {
        var frame = new DispatcherFrame();
        var deadline = DateTime.UtcNow + max;
        var timer = new DispatcherTimer(TimeSpan.FromMilliseconds(20), DispatcherPriority.Normal, (_, _) =>
        {
            if (done() || DateTime.UtcNow > deadline)
                frame.Continue = false;
        }, Dispatcher.CurrentDispatcher);
        Dispatcher.PushFrame(frame);
        timer.Stop();
    }
}
