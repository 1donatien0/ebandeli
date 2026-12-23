using System.Diagnostics;
using Ebandeli.Services;

namespace Ebandeli.Tests;

// Les commandes sont seulement préparées : aucune n'est lancée pendant les tests.
public class ActionsPowerTests
{
    private static readonly string ShutdownExe = Path.Combine(Environment.SystemDirectory, "shutdown.exe");

    public static TheoryData<string, string> Commands => new()
    {
        { "arrêter", "/s /t 0" },
        { "redémarrer", "/r /t 0" },
        { "fermer la session", "/l" }
    };

    [Theory]
    [MemberData(nameof(Commands))]
    public void Chaque_commande_appelle_shutdown_sans_fenetre(string command, string arguments)
    {
        var info = Info(command);

        Assert.Equal(ShutdownExe, info.FileName);
        Assert.Equal(arguments, info.Arguments);
        Assert.False(info.UseShellExecute);
        Assert.True(info.CreateNoWindow);
    }

    [Fact]
    public void Shutdown_est_present_dans_windows() =>
        Assert.True(File.Exists(ShutdownExe));

    [Fact]
    public void Chaque_appel_prepare_une_commande_neuve() =>
        Assert.NotSame(Actions.ShutdownInfo, Actions.ShutdownInfo);

    private static ProcessStartInfo Info(string command) => command switch
    {
        "arrêter" => Actions.ShutdownInfo,
        "redémarrer" => Actions.RestartInfo,
        _ => Actions.SignOutInfo
    };
}
