namespace Ebandeli.Views;

// Le contenu de « Tous les programmes » : la racine du catalogue ou l'un de ses dossiers.
internal static class BrowseRows
{
    public static List<Row> Build(AppEntry? folder, CatalogService catalog, SettingsStore settings)
    {
        var rows = new List<Row>();
        var nodes = folder?.Children ?? catalog.Root.Children;
        if (folder != null)
            rows.Add(Row.Header(folder.Name));
        if (nodes.Count == 0)
            rows.Add(Row.Header("Dossier vide"));
        foreach (var node in nodes)
        {
            var isApp = node.Kind == EntryKind.App;
            rows.Add(Row.For(node, isApp, isApp && settings.IsPinned(node.Key)));
        }
        return rows;
    }
}
