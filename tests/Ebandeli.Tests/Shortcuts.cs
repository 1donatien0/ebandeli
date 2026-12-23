namespace Ebandeli.Tests;

// Crée de vrais raccourcis Windows pour les tests.
internal static class Shortcuts
{
    public static string Create(string path, string target, string? arguments = null, string? workDir = null)
    {
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")!)!;
        dynamic shortcut = shell.CreateShortcut(path);
        shortcut.TargetPath = target;
        if (arguments != null)
            shortcut.Arguments = arguments;
        if (workDir != null)
            shortcut.WorkingDirectory = workDir;
        shortcut.Save();
        return path;
    }

    public static string Target(string path)
    {
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")!)!;
        return (string)shell.CreateShortcut(path).TargetPath;
    }
}
