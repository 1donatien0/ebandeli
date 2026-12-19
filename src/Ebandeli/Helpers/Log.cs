namespace Ebandeli.Helpers;

internal static class Log
{
    // Dossier du journal. Sans dossier, rien n'est écrit : les tests s'en servent.
    public static string? Folder { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ebandeli");

    public static void Info(string message) => Write(message);

    public static void Error(Exception ex) => Write(ex.ToString());

    private static void Write(string message)
    {
        if (Folder is not { } folder)
            return;
        try
        {
            Directory.CreateDirectory(folder);
            File.AppendAllText(
                Path.Combine(folder, "ebandeli.log"),
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}{Environment.NewLine}");
        }
        catch
        {
            // Le journal ne doit jamais empêcher le lanceur de s'ouvrir.
        }
    }
}
