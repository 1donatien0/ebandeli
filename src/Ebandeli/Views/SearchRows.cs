namespace Ebandeli.Views;

// Les résultats d'une recherche : emplacements, programmes, puis fichiers.
// Sans aucun résultat, Ebandeli propose d'exécuter le texte tapé, comme « Exécuter » de Windows.
internal static class SearchRows
{
    public const int MaxApps = 18;

    public static List<Row> Build(string query, CatalogService catalog, SettingsStore settings, IReadOnlyList<AppEntry> files, bool filesReady)
    {
        var rows = new List<Row>();
        query = query.Trim();
        var folded = TextFold.Fold(query);
        if (folded.Length == 0)
            return rows;

        var places = catalog.Places.Where(p => TextFold.Fold(p.Name).Contains(folded, StringComparison.Ordinal)).ToList();
        var apps = catalog.SearchApps(query, MaxApps);

        if (places.Count > 0)
        {
            rows.Add(Row.Header("Dossiers"));
            rows.AddRange(places.Select(place => Row.For(place, false, false)));
        }

        if (apps.Count > 0)
        {
            rows.Add(Row.Header("Programmes"));
            rows.AddRange(apps.Select(app => Row.For(app, true, settings.IsPinned(app.Key), app.Parent?.Name)));
        }

        if (files.Count > 0)
        {
            rows.Add(Row.Header("Fichiers"));
            rows.AddRange(files.Select(file => Row.For(file, false, false)));
        }

        if (rows.Count == 0 && !filesReady)
            rows.Add(Row.Header("Recherche…"));

        if (places.Count == 0 && apps.Count == 0 && filesReady)
        {
            rows.Add(Row.For(new AppEntry
            {
                Key = "cmd:" + query,
                Name = "Exécuter « " + query + " »",
                Kind = EntryKind.Command,
                TargetPath = query
            }, false, false));
        }

        return rows;
    }
}
