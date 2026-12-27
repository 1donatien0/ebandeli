using System.ComponentModel;
using System.Diagnostics;

namespace Ebandeli.Services;

// Les actions qui sortent d'Ebandeli : ouvrir, montrer l'emplacement, exécuter en administrateur, alimentation,
// lancement avec Windows.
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

    public static void Sleep()
    {
        if (!Native.SetSuspendState(false, false, false))
            throw new Win32Exception("La mise en veille a été refusée.");
    }

    // Vrai si le PC prend en charge la veille prolongée et si elle est activée dans Windows.
    public static bool CanHibernate => Native.IsPwrHibernateAllowed();

    public static void Hibernate()
    {
        if (!Native.SetSuspendState(true, false, false))
            throw new Win32Exception("La mise en veille prolongée a été refusée.");
    }

    public static void Shutdown() => Run(ShutdownInfo);

    public static void Restart() => Run(RestartInfo);

    public static void SignOut() => Run(SignOutInfo);

    public static void Lock() => Native.LockWorkStation();

    // Revient à l'écran de choix de l'utilisateur ; à défaut, verrouille la session.
    public static void SwitchUser()
    {
        var session = Native.WTSGetActiveConsoleSessionId();
        if (!Native.WTSDisconnectSession(IntPtr.Zero, session, false))
            Native.LockWorkStation();
    }

    // Ouvre le menu Démarrer de Windows, en simulant un appui sur la touche Windows.
    public static void OpenWindowsStart()
    {
        Native.keybd_event((byte)Native.VkLwin, 0, 0, UIntPtr.Zero);
        Native.keybd_event((byte)Native.VkLwin, 0, Native.KeyeventfKeyup, UIntPtr.Zero);
    }

    // shutdown.exe est appelé sans fenêtre et sans délai.
    internal static ProcessStartInfo ShutdownInfo => Hidden(SystemFile("shutdown.exe"), "/s /t 0");

    internal static ProcessStartInfo RestartInfo => Hidden(SystemFile("shutdown.exe"), "/r /t 0");

    internal static ProcessStartInfo SignOutInfo => Hidden(SystemFile("shutdown.exe"), "/l");

    private static string SystemFile(string name) => Path.Combine(Environment.SystemDirectory, name);

    private static ProcessStartInfo Hidden(string file, string arguments) => new()
    {
        FileName = file,
        Arguments = arguments,
        UseShellExecute = false,
        CreateNoWindow = true
    };

    public static void SetStartup(bool enabled) =>
#if STORE
        StoreStartup.Set(enabled);
#else
        SetStartup(enabled, Environment.GetFolderPath(Environment.SpecialFolder.Startup), Environment.ProcessPath);
#endif

    // Un raccourci dans le dossier Démarrage de l'utilisateur : aucun droit d'administrateur n'est nécessaire.
    internal static void SetStartup(bool enabled, string startupFolder, string? exe)
    {
        var link = Path.Combine(startupFolder, "ebandeli.lnk");
        if (!enabled)
        {
            if (File.Exists(link))
                File.Delete(link);
            return;
        }

        if (string.IsNullOrEmpty(exe) || exe.EndsWith("dotnet.exe", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Lance Ebandeli depuis son programme, pas depuis dotnet run, pour l'ouvrir avec Windows.");

        var type = Type.GetTypeFromProgID("WScript.Shell") ?? throw new InvalidOperationException("WScript.Shell est indisponible.");
        Directory.CreateDirectory(startupFolder);
        dynamic shell = Activator.CreateInstance(type)!;
        dynamic shortcut = shell.CreateShortcut(link);
        shortcut.TargetPath = exe;
        shortcut.WorkingDirectory = Path.GetDirectoryName(exe);
        shortcut.Description = "Ebandeli";
        shortcut.Save();
    }

    private static ProcessStartInfo Shell(string file, string? arguments) => new()
    {
        FileName = file,
        Arguments = arguments ?? "",
        UseShellExecute = true
    };

    private static void Run(ProcessStartInfo info) => Process.Start(info)?.Dispose();
}
