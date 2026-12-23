using System.Diagnostics;
using System.Text.Json;
using System.Windows.Threading;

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
        Places = BuildPlaces();
    }

    // Les dossiers et pages de Windows proposés à côté des programmes.
    public IReadOnlyList<AppEntry> Places { get; }

    public AppEntry Root => _root;

    // Signale que des programmes ont été ajoutés après la première lecture.
    public event Action? Changed;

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

    // Les applications du Microsoft Store n'ont pas de raccourci : Windows les donne à part.
    // La demande prend quelques secondes ; elle se fait hors du fil d'interface.
    public async Task ScanStoreAsync(Dispatcher ui, IconService icons)
    {
        List<(string Name, string Id)> found;
        try
        {
            found = await QueryStoreAsync().ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            Log.Error(ex);
            return;
        }

        _ = ui.BeginInvoke(() =>
        {
            AddStoreApps(found, app => icons.Request(app, null));
            Changed?.Invoke();
        });
    }

    // Les applications déjà présentes par un raccourci ne sont pas ajoutées une seconde fois.
    internal void AddStoreApps(IEnumerable<(string Name, string Id)> found, Action<AppEntry> added)
    {
        var knownNames = new HashSet<string>(Apps.Select(a => TextFold.Fold(a.Name)), StringComparer.Ordinal);
        AppEntry? bucket = null;

        foreach (var (name, id) in found.OrderBy(f => f.Name, NameOrder))
        {
            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(id))
                continue;
            // Noms non traduits, comme « ms-resource:… », et page des Paramètres, déjà dans les emplacements.
            if (name.Contains("ms-resource", StringComparison.OrdinalIgnoreCase) || name.StartsWith('@') || name.StartsWith('{'))
                continue;
            if (id.Contains("ImmersiveControlPanel", StringComparison.OrdinalIgnoreCase))
                continue;
            if (!knownNames.Add(TextFold.Fold(name)))
                continue;

            bucket ??= EnsureFolder("Applications");
            var app = new AppEntry
            {
                Key = "app:" + id,
                Name = name,
                Kind = EntryKind.App,
                AppUserModelId = id,
                Parent = bucket
            };
            bucket.Children.Add(app);
            _byKey[app.Key] = app;
            added(app);
        }

        bucket?.Children.Sort((a, b) => NameOrder.Compare(a.Name, b.Name));
    }

    // Lit la réponse de Get-StartApps : un tableau, ou un seul objet quand il n'y a qu'une application.
    internal static List<(string Name, string Id)> ParseStartApps(string output)
    {
        var start = output.IndexOfAny(['[', '{']);
        if (start < 0)
            return [];

        using var doc = JsonDocument.Parse(output[start..]);
        var list = new List<(string, string)>();
        if (doc.RootElement.ValueKind == JsonValueKind.Array)
        {
            foreach (var element in doc.RootElement.EnumerateArray())
                Add(element);
        }
        else if (doc.RootElement.ValueKind == JsonValueKind.Object)
        {
            Add(doc.RootElement);
        }
        return list;

        void Add(JsonElement element)
        {
            if (element.ValueKind != JsonValueKind.Object)
                return;
            var name = Text(element, "Name");
            var id = Text(element, "AppID") ?? Text(element, "AppId");
            if (!string.IsNullOrWhiteSpace(name) && !string.IsNullOrWhiteSpace(id))
                list.Add((name, id));
        }

        static string? Text(JsonElement element, string property) =>
            element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
    }

    internal static async Task<List<(string Name, string Id)>> QueryStoreAsync()
    {
        var psi = new ProcessStartInfo
        {
            FileName = "powershell.exe",
            Arguments = "-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"[Console]::OutputEncoding=[System.Text.Encoding]::UTF8; Get-StartApps | Select-Object Name,AppID | ConvertTo-Json -Compress\"",
            RedirectStandardOutput = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = System.Text.Encoding.UTF8
        };

        using var process = Process.Start(psi) ?? throw new InvalidOperationException("PowerShell n'a pas démarré.");
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        string output;
        try
        {
            output = await process.StandardOutput.ReadToEndAsync(timeout.Token).ConfigureAwait(false);
            await process.WaitForExitAsync(timeout.Token).ConfigureAwait(false);
        }
        catch
        {
            try { process.Kill(entireProcessTree: true); } catch { /* déjà terminé */ }
            throw;
        }
        return ParseStartApps(output);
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

    internal static List<AppEntry> BuildPlaces()
    {
        var list = new List<AppEntry>();
        AddFolder(list, "Documents", "place:docs", Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));
        AddFolder(list, "Images", "place:pics", Environment.GetFolderPath(Environment.SpecialFolder.MyPictures));
        AddFolder(list, "Musique", "place:music", Environment.GetFolderPath(Environment.SpecialFolder.MyMusic));
        AddFolder(list, "Vidéos", "place:videos", Environment.GetFolderPath(Environment.SpecialFolder.MyVideos));
        // Téléchargements n'a pas de SpecialFolder : on le demande au shell par son identifiant.
        AddFolder(list, "Téléchargements", "place:down", Native.KnownFolder(new Guid("374DE290-123F-4565-9164-39C4925E467B")));
        AddFolder(list, "Bureau", "place:desk", Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory));
        list.Add(Place("Ordinateur", "place:pc", "shell:MyComputerFolder", "::{20D04FE0-3AEA-1069-A2D8-08002B30309D}"));
        list.Add(Place("Réseau", "place:net", "shell:NetworkPlacesFolder", "::{F02C1A0D-BE21-4350-88B0-7367FC96EF3C}"));
        list.Add(Place("Panneau de configuration", "place:cpl", "shell:ControlPanelFolder", "::{26EE0668-A00A-44D7-9371-BEB064C98683}"));
        list.Add(Place("Paramètres", "place:settings", "ms-settings:", null));
        return list;
    }

    // Un dossier absent, par exemple déplacé ou supprimé, n'est pas proposé.
    internal static void AddFolder(List<AppEntry> list, string name, string key, string? path)
    {
        if (!string.IsNullOrEmpty(path) && Directory.Exists(path))
            list.Add(Place(name, key, path, path));
    }

    private static AppEntry Place(string name, string key, string target, string? icon) => new()
    {
        Key = key,
        Name = name,
        Kind = EntryKind.Place,
        TargetPath = target,
        IconPath = icon
    };
}
