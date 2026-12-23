namespace Ebandeli.Services;

// Le catalogue des programmes : les raccourcis du menu Démarrer, rangés en dossiers.
internal sealed class CatalogService
{
    private static readonly StringComparer NameOrder = StringComparer.CurrentCultureIgnoreCase;

    private readonly IReadOnlyList<string> _programRoots;
    private readonly Dictionary<string, AppEntry> _byKey = new(StringComparer.OrdinalIgnoreCase);
    private readonly AppEntry _root = new()
    {
        Key = "dir:",
        Name = "Programmes",
        Kind = EntryKind.Folder
    };

    // Par défaut, le menu Démarrer de tous les utilisateurs, puis celui de l'utilisateur,
    // qui l'emporte pour un raccourci de même nom.
    public CatalogService(IReadOnlyList<string>? programRoots = null)
    {
        _programRoots = programRoots ??
        [
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu), "Programs"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.StartMenu), "Programs")
        ];
    }

    public AppEntry Root => _root;

    public IEnumerable<AppEntry> Apps => _byKey.Values.Where(a => a.Kind == EntryKind.App);

    public AppEntry? Find(string key) => _byKey.TryGetValue(key, out var entry) ? entry : null;

    public bool Contains(string key) => _byKey.ContainsKey(key);

    public void ScanLinks()
    {
        foreach (var root in _programRoots)
        {
            if (Directory.Exists(root))
                Walk(root, root);
        }
        Prune(_root);
        Sort(_root);
    }

    // Les programmes proposés à l'ouverture du menu : ceux de la racine d'abord,
    // puis ceux des dossiers, sans doublon de nom ni entrée parasite.
    public List<AppEntry> Suggestions(int take)
    {
        var list = new List<AppEntry>();

        void Take(IEnumerable<AppEntry> source)
        {
            foreach (var app in source.Where(a => a.Kind == EntryKind.App && !IsNoise(a.Name)).OrderBy(a => a.Name, NameOrder))
            {
                if (list.Count >= take)
                    return;
                if (!list.Any(x => x.Name.Equals(app.Name, StringComparison.CurrentCultureIgnoreCase)))
                    list.Add(app);
            }
        }

        Take(_root.Children);
        foreach (var folder in _root.Children.Where(c => c.IsFolder))
            Take(folder.Children);
        if (list.Count < take)
            Take(Apps);
        return list;
    }

    // Recherche sans tenir compte des accents ni de la casse, les meilleurs résultats d'abord.
    public List<AppEntry> SearchApps(string query, int take)
    {
        var folded = TextFold.Fold(query);
        if (folded.Length == 0)
            return [];

        return Apps
            .Select(app => (app, score: Score(app, folded)))
            .Where(x => x.score < NoMatch)
            .OrderBy(x => x.score)
            .ThenBy(x => x.app.Name, NameOrder)
            .Select(x => x.app)
            .DistinctBy(a => TextFold.Fold(a.Name))
            .Take(take)
            .ToList();
    }

    // Désinstalleurs et fichiers « lisez-moi » ne sont pas des programmes à proposer.
    public static bool IsNoise(string name)
    {
        var n = TextFold.Fold(name);
        return n.Contains("uninstall", StringComparison.Ordinal)
            || n.Contains("desinstall", StringComparison.Ordinal)
            || n.Contains("readme", StringComparison.Ordinal)
            || n.Contains("lisez-moi", StringComparison.Ordinal)
            || n.Contains("lisezmoi", StringComparison.Ordinal);
    }

    private const int NoMatch = 10;

    // Le nom du programme compte plus que le nom du fichier raccourci.
    private static int Score(AppEntry app, string query)
    {
        var best = Rank(TextFold.Fold(app.Name), query);
        var file = TextFold.Fold(Path.GetFileNameWithoutExtension(app.LinkPath ?? ""));
        if (file.Length > 0)
            best = Math.Min(best, Rank(file, query) + 1);
        return best;
    }

    // 0 : nom exact ; 1 : début du nom ; 2 : début d'un mot ; 3 : ailleurs dans le nom.
    internal static int Rank(string name, string query)
    {
        if (name.Length == 0 || !name.Contains(query, StringComparison.Ordinal))
            return NoMatch;
        if (name.Equals(query, StringComparison.Ordinal))
            return 0;
        if (name.StartsWith(query, StringComparison.Ordinal))
            return 1;
        if (name.Split(' ', StringSplitOptions.RemoveEmptyEntries).Any(w => w.StartsWith(query, StringComparison.Ordinal)))
            return 2;
        return 3;
    }

    private void Walk(string programsRoot, string directory)
    {
        IEnumerable<string> entries;
        try
        {
            entries = Directory.EnumerateFileSystemEntries(directory);
        }
        catch
        {
            return;
        }

        foreach (var entry in entries)
        {
            try
            {
                if (Directory.Exists(entry))
                {
                    if (!SkipFolder(Path.GetFileName(entry)))
                        Walk(programsRoot, entry);
                    continue;
                }
                if (entry.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
                    AddLink(programsRoot, entry);
            }
            catch (Exception ex)
            {
                Log.Error(ex);
            }
        }
    }

    private void AddLink(string programsRoot, string link)
    {
        var name = Path.GetFileNameWithoutExtension(link);
        // Le lanceur ne se propose pas lui-même.
        if (name.Equals("ebandeli", StringComparison.OrdinalIgnoreCase))
            return;

        var folder = Path.GetDirectoryName(Path.GetRelativePath(programsRoot, link)) ?? "";
        var parent = EnsureFolder(folder, folder.Length == 0 ? null : Path.GetDirectoryName(link));
        var previous = parent.Children.FirstOrDefault(c =>
            c.Kind == EntryKind.App && c.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        if (previous != null)
        {
            parent.Children.Remove(previous);
            _byKey.Remove(previous.Key);
        }

        var app = new AppEntry
        {
            Key = "lnk:" + link,
            Name = name,
            Kind = EntryKind.App,
            LinkPath = link,
            IconPath = link,
            Parent = parent == _root ? null : parent
        };
        parent.Children.Add(app);
        _byKey[app.Key] = app;
    }

    // Un dossier est identifié par son chemin relatif : les deux menus partagent donc leurs dossiers.
    private AppEntry EnsureFolder(string relative, string? fullPath = null)
    {
        if (string.IsNullOrEmpty(relative) || relative == ".")
            return _root;

        var key = "dir:" + relative;
        if (_byKey.TryGetValue(key, out var existing))
            return existing;

        var parentRelative = Path.GetDirectoryName(relative) ?? "";
        var parentFull = string.IsNullOrEmpty(fullPath) || parentRelative.Length == 0 ? null : Path.GetDirectoryName(fullPath);
        var parent = EnsureFolder(parentRelative, parentFull);
        var node = new AppEntry
        {
            Key = key,
            Name = Path.GetFileName(relative),
            Kind = EntryKind.Folder,
            IconPath = fullPath,
            Parent = parent == _root ? null : parent
        };
        parent.Children.Add(node);
        _byKey[key] = node;
        return node;
    }

    private static void Sort(AppEntry node)
    {
        node.Children.Sort((a, b) => NameOrder.Compare(a.Name, b.Name));
        foreach (var child in node.Children.Where(c => c.IsFolder))
            Sort(child);
    }

    private void Prune(AppEntry node)
    {
        foreach (var child in node.Children.Where(c => c.IsFolder).ToList())
            Prune(child);
        foreach (var empty in node.Children.Where(c => c.IsFolder && c.Children.Count == 0).ToList())
        {
            node.Children.Remove(empty);
            _byKey.Remove(empty.Key);
        }
    }

    // Le dossier de démarrage automatique ne contient pas des programmes à lancer.
    private static bool SkipFolder(string name) =>
        name.Equals("Startup", StringComparison.OrdinalIgnoreCase)
        || name.Equals("Démarrage", StringComparison.OrdinalIgnoreCase);
}
