namespace Ebandeli.Services;

// Cherche des fichiers et des dossiers par leur nom, dans le Bureau, les Documents et les Téléchargements.
// La recherche reste volontairement courte : quelques niveaux, quelques milliers d'éléments, huit résultats.
internal static class FileSearch
{
    public const int MaxResults = 8;
    public const int MaxDepth = 3;
    public const int MaxVisited = 4000;
    public const int MinQueryLength = 2;

    public static List<AppEntry> Find(string query, CancellationToken token) => Find(query, DefaultRoots(), token);

    public static List<AppEntry> Find(string query, IEnumerable<string> roots, CancellationToken token)
    {
        var folded = TextFold.Fold(query);
        var hits = new List<AppEntry>();
        if (folded.Length < MinQueryLength)
            return hits;

        var stack = new Stack<(string Dir, int Depth)>();
        foreach (var root in roots.Where(r => !string.IsNullOrEmpty(r) && Directory.Exists(r)).Distinct(StringComparer.OrdinalIgnoreCase).Reverse())
            stack.Push((root, 0));

        var seen = 0;
        while (stack.Count > 0 && hits.Count < MaxResults && seen < MaxVisited)
        {
            token.ThrowIfCancellationRequested();
            var (dir, depth) = stack.Pop();
            IEnumerable<string> entries;
            try
            {
                entries = Directory.EnumerateFileSystemEntries(dir);
            }
            catch
            {
                continue;
            }

            foreach (var entry in entries)
            {
                token.ThrowIfCancellationRequested();
                if (++seen > MaxVisited || hits.Count >= MaxResults)
                    break;

                FileAttributes attributes;
                try
                {
                    attributes = File.GetAttributes(entry);
                }
                catch
                {
                    continue;
                }

                // Les liens, les éléments cachés et ceux du système ne sont ni proposés ni parcourus.
                if ((attributes & (FileAttributes.ReparsePoint | FileAttributes.Hidden | FileAttributes.System)) != 0)
                    continue;

                var name = Path.GetFileName(entry);
                var isDirectory = (attributes & FileAttributes.Directory) != 0;
                if (isDirectory && depth < MaxDepth && !SkipDirectory(name))
                    stack.Push((entry, depth + 1));

                if (!TextFold.Fold(name).Contains(folded, StringComparison.Ordinal))
                    continue;

                hits.Add(new AppEntry
                {
                    Key = "file:" + entry,
                    Name = name,
                    Kind = EntryKind.File,
                    TargetPath = entry,
                    IconPath = entry,
                    Subtitle = isDirectory ? "Dossier" : Path.GetDirectoryName(entry)
                });
            }
        }

        return hits;
    }

    private static string[] DefaultRoots() =>
    [
        Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        Native.KnownFolder(new Guid("374DE290-123F-4565-9164-39C4925E467B")) ?? ""
    ];

    // Dossiers de développement ou de données d'applications : volumineux et sans intérêt pour l'utilisateur.
    internal static bool SkipDirectory(string name) =>
        TextFold.Fold(name) is "node_modules" or "bin" or "obj" or ".git" or ".vs" or "appdata" or "packages";
}
