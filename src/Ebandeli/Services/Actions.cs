using System.Diagnostics;

namespace Ebandeli.Services;

// Les actions qui sortent d'Ebandeli : ouvrir un programme, un dossier ou un fichier.
// Chaque commande est d'abord préparée, puis lancée : les tests vérifient la préparation, sans rien lancer.
internal static class Actions
{
    public static void Launch(AppEntry entry)
    {
        if (LaunchInfo(entry) is { } info)
            Run(info);
    }

    public static void Open(string target) => Run(OpenInfo(target));

    // Le texte tapé dans la recherche, ouvert comme dans « Exécuter » de Windows.
    public static void RunCommand(string command) => Run(Shell(command, null));

    // Une application du Store n'a pas de fichier : on l'ouvre par son identifiant.
    internal static ProcessStartInfo? LaunchInfo(AppEntry entry)
    {
        if (!string.IsNullOrEmpty(entry.AppUserModelId))
            return Shell("explorer.exe", @"shell:AppsFolder\" + entry.AppUserModelId);
        if (!string.IsNullOrEmpty(entry.LinkPath))
            return Shell(entry.LinkPath, null);
        if (!string.IsNullOrEmpty(entry.TargetPath))
            return OpenInfo(entry.TargetPath);
        return null;
    }

    // Les pages des Paramètres s'ouvrent seules ; les dossiers spéciaux passent par l'Explorateur.
    internal static ProcessStartInfo OpenInfo(string target)
    {
        if (target.StartsWith("ms-", StringComparison.OrdinalIgnoreCase))
            return Shell(target, null);
        if (target.StartsWith("shell:", StringComparison.OrdinalIgnoreCase) || target.Contains("::{", StringComparison.Ordinal))
            return Shell("explorer.exe", target);
        return Shell(target, null);
    }

    private static ProcessStartInfo Shell(string file, string? arguments) => new()
    {
        FileName = file,
        Arguments = arguments ?? "",
        UseShellExecute = true
    };

    private static void Run(ProcessStartInfo info) => Process.Start(info)?.Dispose();
}
