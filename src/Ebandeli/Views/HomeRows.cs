namespace Ebandeli.Views;

// Le contenu de la colonne de gauche à l'ouverture du menu : épinglés, récents, puis suggestions.
internal static class HomeRows
{
    // Au plus six récents ; les suggestions complètent jusqu'à huit programmes.
    public const int MaxRecent = 6;
    public const int Target = 8;

    public static List<Row> Build(SettingsStore settings, CatalogService catalog)
    {
        var rows = new List<Row>();
        var pins = settings.Pins.Select(catalog.Find).OfType<AppEntry>().Where(a => a.Kind == EntryKind.App).ToList();
        var recent = settings.Recent
            .Select(item => catalog.Find(item.Key))
            .OfType<AppEntry>()
            .Where(a => a.Kind == EntryKind.App && pins.All(p => p.Key != a.Key))
            .Take(MaxRecent)
            .ToList();

        if (pins.Count > 0)
        {
            rows.Add(Row.Header("Épinglés"));
            rows.AddRange(pins.Select(app => Row.For(app, true, true)));
        }

        if (recent.Count > 0)
        {
            rows.Add(Row.Header("Récent"));
            rows.AddRange(recent.Select(app => Row.For(app, true, false)));
        }

        var used = pins.Count + recent.Count;
        if (used < Target)
        {
            var extra = catalog.Suggestions(20)
                .Where(a => pins.All(p => p.Key != a.Key) && recent.All(r => r.Key != a.Key))
                .Take(Target - used)
                .ToList();
            if (extra.Count > 0)
            {
                rows.Add(Row.Header(used == 0 ? "Programmes" : "Autres"));
                rows.AddRange(extra.Select(app => Row.For(app, true, false)));
            }
        }

        if (rows.Count == 0)
            rows.Add(Row.Header("Aucun programme pour l'instant"));
        return rows;
    }
}
