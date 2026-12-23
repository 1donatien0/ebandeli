using System.Diagnostics;

namespace Ebandeli.Services;

// Les actions qui sortent d'Ebandeli : ouvrir, montrer l'emplacement, exécuter en administrateur.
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

    public static void RunAsAdmin(AppEntry entry) =>
        Run(AdminInfo(entry) ?? throw new InvalidOperationException("Cible introuvable."));

    public static void Reveal(AppEntry entry)
    {
        if (RevealInfo(entry) is { } info)
            Run(info);
    }

    // Seul un vrai programme peut être exécuté en administrateur.
    public static bool CanAdmin(AppEntry entry) => AdminInfo(entry) != null;

    public static bool CanReveal(AppEntry entry) => RevealInfo(entry) != null;

    // Windows demande l'autorisation de l'utilisateur pour le verbe « runas ».
    internal static ProcessStartInfo? AdminInfo(AppEntry entry)
    {
        entry.EnsureTarget();
        var target = entry.TargetPath;
        if (string.IsNullOrEmpty(target) || !target.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || !File.Exists(target))
            return null;
        return new ProcessStartInfo
        {
            FileName = target,
            Arguments = entry.Arguments ?? "",
            WorkingDirectory = entry.WorkDir ?? "",
            UseShellExecute = true,
            Verb = "runas"
        };
    }

    // L'Explorateur s'ouvre sur la cible ; à défaut, sur le raccourci lui-même.
    internal static ProcessStartInfo? RevealInfo(AppEntry entry)
    {
        entry.EnsureTarget();
        var target = entry.TargetPath;
        if (!string.IsNullOrEmpty(target) && File.Exists(target))
            return Shell("explorer.exe", $"/select,\"{target}\"");
        if (!string.IsNullOrEmpty(target) && Directory.Exists(target))
            return Shell("explorer.exe", $"\"{target}\"");
        if (!string.IsNullOrEmpty(entry.LinkPath) && File.Exists(entry.LinkPath))
            return Shell("explorer.exe", $"/select,\"{entry.LinkPath}\"");
        return null;
    }

    private static ProcessStartInfo Shell(string file, string? arguments) => new()
    {
        FileName = file,
        Arguments = arguments ?? "",
        UseShellExecute = true
    };

    private static void Run(ProcessStartInfo info) => Process.Start(info)?.Dispose();
}
