namespace Ebandeli.Helpers;

internal static class Log
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ebandeli", "ebandeli.log");

    public static void Info(string message) => Write(message);

    public static void Error(Exception ex) => Write(ex.ToString());

    private static void Write(string message)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.AppendAllText(FilePath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}{Environment.NewLine}");
        }
        catch
        {
            // Le journal ne doit jamais empêcher le lanceur de s'ouvrir.
        }
    }
}
